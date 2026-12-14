using UnityEngine;

namespace LastGamble.Presentation
{
    [DisallowMultipleComponent, RequireComponent(typeof(Animator))]
    public sealed class SigilHousewifeMotion : MonoBehaviour
    {
        public const string ResourcePath = "SigilHousewife/SigilHousewife";

        private Animator _animator;
        private Transform _seat;
        private Transform _neck;
        private Transform _head;
        private Quaternion _look = Quaternion.identity;
        private Quaternion _slump = Quaternion.identity;
        private Quaternion _baseHead;
        private Quaternion _baseNeck;
        private bool _posed;
        private Quaternion _impact = Quaternion.identity;
        private float _tighten, _release;
        private Transform[] _upper;
        private Quaternion[] _upperBase;
        private bool _upperPosed;

        public Transform Head => _head;
        public bool IsReady => _head != null && _neck != null && _animator.runtimeAnimatorController != null;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            if (!_animator.isHuman)
                return;
            _head = _animator.GetBoneTransform(HumanBodyBones.Head);
            _neck = _animator.GetBoneTransform(HumanBodyBones.Neck);
            var joints = new[] { HumanBodyBones.Chest, HumanBodyBones.LeftShoulder, HumanBodyBones.RightShoulder,
                HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm, HumanBodyBones.LeftLowerArm,
                HumanBodyBones.RightLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.RightHand };
            _upper = System.Array.ConvertAll(joints,_animator.GetBoneTransform);
            _upperBase = new Quaternion[_upper.Length];
        }

        public void ResetSeatedPose(Transform seat)
        {
            _seat = seat;
            role194=LastGamble.Game.LaunchOptions.CurrentStage?seat.GetComponent<OpponentView>()?.Current:null;
            openUntil=0;
            settle194=role194==LastGamble.Core.OpponentId.Player3?1:0;
            RestoreAnimatedPose();
            _look = Quaternion.identity;
            _slump = Quaternion.identity;
            Impact(Quaternion.identity,0f,0f);
            _animator.speed = 1f;
            _animator.Play("Seated", 0, 0f);
        }

        public void Look(Quaternion offset) => _look = offset;

        internal void Impact(Quaternion offset,float tighten,float release)
        {
            _impact = offset;
            _tighten = tighten;
            _release = release;
        }

        public void Slump(Quaternion offset)
        {
            _slump = offset;
            _animator.speed = 0f;
        }

        private LastGamble.Core.OpponentId? role194;
        private float settle194;
        // Local space rotations exported from the six arm joints of Gangster_Fold.blend.
        private static readonly int[] FoldJoints={3,5,7,4,6,8};
        private static readonly Quaternion[] FoldPose={
            new Quaternion(-0.65739191f,-0.23639934f,-0.21495475f,0.68245566f),
            new Quaternion(-0.67841816f,-0.09736844f,0.07572273f,0.72424740f),
            new Quaternion(-0.17778030f,0.52091932f,-0.13166445f,0.82444024f),
            new Quaternion(-0.65210736f,0.09245358f,0.09174713f,0.74685401f),
            new Quaternion(-0.69703043f,0.13278209f,-0.11882658f,0.69454849f),
            new Quaternion(-0.01778891f,-0.68274611f,0.23876230f,0.69031441f)
        };
        private float openUntil;
        internal System.Collections.IEnumerator Unfold()
        {
            if(role194!=LastGamble.Core.OpponentId.Player3 || _taking || !isActiveAndEnabled)yield break;
            openUntil=Time.time+.68f;
            while (settle194>0 && !_taking && isActiveAndEnabled && Time.time<openUntil)
                yield return null;
        }
        private void FoldArms(float weight)
        {
            for(int i=0;i<FoldJoints.Length;i++)
            {
                var joint=_upper[FoldJoints[i]];
                if(!joint)continue;
                // Let the outer arm clear the inner one before the elbows open.
                float t=i<3 ? Mathf.InverseLerp(0,.84f,weight) : Mathf.InverseLerp(.16f,1,weight);
                joint.localRotation=Quaternion.Slerp(joint.localRotation,FoldPose[i],Mathf.SmoothStep(0,1,t));
            }
        }
        private bool _taking, _wasEnabled, _keptState;
        internal void OwnTake(bool active)
        {
            if (_taking == active || !_animator) return;
            _taking=active;
            settle194=0;
            if (active)
            {
                RestoreAnimatedPose();
                _wasEnabled=_animator.enabled;
                _keptState=_animator.keepAnimatorStateOnDisable;
                _animator.keepAnimatorStateOnDisable=true;
                _animator.enabled=false;
            }
            else
            {
                _animator.enabled=_wasEnabled;
                _animator.keepAnimatorStateOnDisable=_keptState;
            }
        }
        private void Update() { if(!_taking) RestoreAnimatedPose(); }

        private void LateUpdate()
        {
            if (_taking || !IsReady || _seat == null)
                return;

            _baseHead = _head.localRotation;
            _baseNeck = _neck.localRotation;
            _posed = true;

            Quaternion total = _slump * _impact * _look;
            Quaternion basis = _seat.rotation;
            RotateInSeat(_neck, basis, Quaternion.Slerp(Quaternion.identity, total, 0.42f));
            RotateInSeat(_head, basis, Quaternion.Slerp(Quaternion.identity, total, 0.58f));
            if(role194.HasValue && Time.timeScale>0)
                {
                bool fold=role194==LastGamble.Core.OpponentId.Player3;
                bool relax=_animator.speed>0 && _tighten==0 && _release==0 && (!fold || Time.time>=openUntil);
                float rate=!fold ? 3.4f : relax ? 1.65f : _animator.speed<=0 || _tighten>0 ? 5.8f : 2.2f;
                settle194=Mathf.MoveTowards(settle194,relax?1:0,Time.deltaTime*rate);
            }
            if (_tighten != 0f || _release != 0f || settle194>0)
            {
                for (int i = 0; i < _upper.Length; i++)
                    if (_upper[i] != null) _upperBase[i] = _upper[i].localRotation;
                _upperPosed = true;
                if(settle194>0)
                {
                    float w=Mathf.SmoothStep(0,1,settle194);
                    switch(role194){
                        case LastGamble.Core.OpponentId.Player2:
                            RotateUpper(0,basis,3.3f*w,0);
                            RotateUpper(1,basis,-3*w,-5*w);RotateUpper(2,basis,-3*w,5*w);
                            RotateUpper(3,basis,2*w,5*w);RotateUpper(4,basis,2*w,-5*w);
                            break;
                        case LastGamble.Core.OpponentId.Player3:
                            RotateUpper(0,basis,-2*w,1.4f*w);
                            FoldArms(settle194);
                            break;
                        case LastGamble.Core.OpponentId.Player4:
                            RotateUpper(0,basis,-3*w,0);
                            RotateUpper(3,basis,3*w,2*w);RotateUpper(4,basis,1*w,-2*w);
                            break;
                    }
                }
                RotateUpper(0,basis,-3.5f * _tighten + 5f * _release,0f);
                for (int side = 0; side < 2; side++)
                {
                    float sign = side == 0 ? 1f : -1f;
                    RotateUpper(1+side,basis,-_tighten * 3f,sign * (6f * _tighten - 3f * _release));
                    RotateUpper(3+side,basis,-_tighten * 6f + 5f * _release,sign * (-3f * _tighten + 4f * _release));
                    RotateUpper(5+side,basis,-_tighten * 8f + 9f * _release,sign * 2f * _release);
                    RotateUpper(7+side,basis,-4f * _tighten + 10f * _release,sign * 5f * _release);
                }
            }
        }

        private void RotateUpper(int index, Quaternion basis,float pitch,float roll)
        {
            if (_upper[index] != null)
                RotateInSeat(_upper[index],basis,Quaternion.Euler(pitch,0f,roll));
        }

        private static void RotateInSeat(Transform bone, Quaternion basis, Quaternion offset)
            => bone.rotation = basis * offset * Quaternion.Inverse(basis) * bone.rotation;

        private void RestoreAnimatedPose()
        {
            if (!_posed)
                return;
            _head.localRotation = _baseHead;
            _neck.localRotation = _baseNeck;
            if (_upperPosed)
            {
                for (int i = 0; i < _upper.Length; i++)
                    if (_upper[i] != null) _upper[i].localRotation = _upperBase[i];
                _upperPosed = false;
            }
            _posed = false;
        }

        private void OnDisable() => RestoreAnimatedPose();
    }
}
