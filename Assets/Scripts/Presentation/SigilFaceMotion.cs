using System.Collections.Generic;
using LastGamble.Core;
using UnityEngine;

namespace LastGamble.Presentation
{
    [DefaultExecutionOrder(95)]
    internal sealed class SigilFaceMotion : MonoBehaviour
    {
        internal enum Expression { Neutral, Focus, Anxiety, Fear, Pain, Scream, Defeated }

        private static readonly string[] Channels =
        {
            "Blink", "GazeLeft", "GazeRight", "GazeUp", "GazeDown", "BrowKnit", "BrowLift",
            "LidWide", "LipPress", "JawEase", "Alarm"
        };

        private static readonly Vector4[] Upper =
        {
            Vector4.zero, new(.62f,.08f,0f,0f), new(.22f,.57f,0f,0f),
            new(.16f,.91f,.82f,0f), new(1f,.07f,0f,.67f), new(.13f,.75f,.64f,0f), new(0f,0f,0f,.79f)
        };
        private static readonly Vector3[] Lower =
        {
            Vector3.zero, new(.48f,0f,0f), new(.58f,.11f,0f), new(.06f,.64f,.56f),
            new(.23f,.22f,.61f), new(0f,1f,.97f), new(0f,.49f,0f)
        };

        private readonly int[] _channels = new int[Channels.Length];
        private readonly float[] _smoothed = new float[Channels.Length];
        private readonly float[] _target = new float[Channels.Length];
        private SkinnedMeshRenderer _renderer;
        private Transform _head;
        private Transform _reference;
        private Vector3 _lip;
        private Vector3? _focus, _itemGaze;
        private Expression? _preview;
        private float _previewWeight = 1f, _previewBlend = .11f;
        private float _itemMouth, _itemPress, _pain, _blinkTimer, _nextBlink, _time;
        private float _style;
        private int _candles = 4;
        private bool _defeated;
        private System.Random _idleRandom;

        internal Expression Current { get; private set; }
        internal bool Ready => _renderer != null;
        // World-up offsets measured against each live Face96 surface. Only the cigarette uses this contact.
        private float _filterHeight;
        internal Vector3 FilterContact => Mouth + Vector3.up * _filterHeight;
        internal Vector3 Mouth => _head.TransformPoint(_lip);
        internal float Blink => _smoothed[0];

        internal static SigilFaceMotion Attach(Transform actor, Transform reference, OpponentId role)
        {
            string name = role switch
            {
                OpponentId.Player2 => "Housewife",
                OpponentId.Player3 => "Gangster",
                OpponentId.Player4 => "Businessman",
                _ => null
            };
            return name == null ? null : Attach(actor, reference, name);
        }

        internal static SigilFaceMotion Attach(Transform actor, Transform reference, string name)
        {
            if (actor.TryGetComponent(out SigilFaceMotion existing))
                return existing;
            var asset = Resources.Load<GameObject>("SigilFaces96/" + name + "_Face");
            var source = asset != null ? asset.GetComponentInChildren<SkinnedMeshRenderer>(true) : null;
            var target = actor.GetComponentInChildren<SkinnedMeshRenderer>(true);
            var animator = actor.GetComponentInChildren<Animator>(true);
            if (source == null || target == null || animator == null || animator.avatar == null || !animator.avatar.isHuman)
                return null;

            Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
            Transform sourceHead = null, lip = null;
            foreach (var bone in asset.GetComponentsInChildren<Transform>(true))
            {
                if (bone.name == "Head") sourceHead = bone;
                if (bone.name == "Face96_Lip") lip = bone;
            }
            if (head == null || sourceHead == null || lip == null || !MapBones(source, target, out var bones, out var root))
                return null;

            var mesh = source.sharedMesh;
            foreach (string channel in Channels)
                if (mesh.GetBlendShapeIndex("Face96_" + channel) < 0)
                    return null;

            target.sharedMesh = mesh;
            target.bones = bones;
            target.rootBone = root;
            var face = actor.gameObject.AddComponent<SigilFaceMotion>();
            face._renderer = target;
            face._head = head;
            face._reference = reference;
            face._filterHeight = name=="Businessman" ? .0105f : name=="Gangster" ? .002f : 0f;
            face._lip = sourceHead.InverseTransformPoint(lip.position);
            face._style = name == "Businessman" ? .67f : name == "Gangster" ? .86f : 1f;
            face._idleRandom = new System.Random(actor.GetInstanceID());
            for (int i = 0; i < Channels.Length; i++)
                face._channels[i] = mesh.GetBlendShapeIndex("Face96_" + Channels[i]);
            face.ResetFace();
            return face;
        }

        private static bool MapBones(SkinnedMeshRenderer source, SkinnedMeshRenderer target,
            out Transform[] bones, out Transform root)
        {
            bones = null;
            root = null;
            var a = source.sharedMesh;
            var b = target.sharedMesh;
            if (a == null || b == null || a.subMeshCount != b.subMeshCount || (b.isReadable && !a.isReadable))
                return false;
            for (int i = 0; i < a.subMeshCount; i++)
                if (a.GetIndexCount(i) != b.GetIndexCount(i))
                    return false;

            var original = target.bones;
            var candidate = source.bones;
            var originalBind = b.bindposes;
            var candidateBind = a.bindposes;
            if (original.Length != originalBind.Length || candidate.Length != candidateBind.Length
                || original.Length != candidate.Length || source.rootBone == null || target.rootBone == null)
                return false;
            var indices = new Dictionary<string,int>(original.Length);
            for (int i = 0; i < original.Length; i++)
                if (original[i] == null || !indices.TryAdd(original[i].name,i))
                    return false;

            bones = new Transform[candidate.Length];
            for (int i = 0; i < candidate.Length; i++)
            {
                if (candidate[i] == null || !indices.TryGetValue(candidate[i].name,out int j))
                    return false;
                var expected = originalBind[j];
                var actual = candidateBind[i];
                for (int element = 0; element < 16; element++)
                    if (Mathf.Abs(expected[element] - actual[element]) > .004f)
                        return false;
                bones[i] = original[j];
            }
            root = source.rootBone.name == target.rootBone.name ? target.rootBone
                : indices.TryGetValue(source.rootBone.name,out int rootIndex) ? original[rootIndex] : null;
            return root != null;
        }

        internal void ResetFace()
        {
            _focus = _itemGaze = null;
            _preview = null;
            _itemMouth = _itemPress = _pain = _blinkTimer = _time = 0f;
            _defeated = false;
            _candles = 4;
            _nextBlink = NextBlink();
            Current = Expression.Neutral;
            for (int i = 0; i < _channels.Length; i++)
            {
                _smoothed[i] = 0f;
                _renderer.SetBlendShapeWeight(_channels[i],0f);
            }
        }

        internal void SetCandles(int visible) => _candles = visible;
        internal void SetFocus(Vector3? point) => _focus = point;
        internal void Hit() { if (!_defeated) _pain = .48f; }
        internal void Defeat()
        {
            _defeated = true;
            _focus = _itemGaze = null;
            _blinkTimer = 0f;
        }

        internal void SetItem(Vector3? gaze, float mouth = 0f, float press = 0f)
        {
            _itemGaze = gaze;
            _itemMouth = mouth;
            _itemPress = press;
        }

        internal void Preview(Expression? expression, float weight = 1f, float blend = .11f)
        {
            _preview = expression;
            _previewWeight = Mathf.Clamp01(weight);
            _previewBlend = Mathf.Max(.02f,blend);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (!Ready || dt <= 0f)
                return;
            _time += dt;
            _pain = Mathf.Max(0f,_pain - dt);
            Current = _defeated ? Expression.Defeated : _pain > 0f ? Expression.Pain : _preview ??
                (_itemGaze.HasValue || _focus.HasValue ? Expression.Focus :
                _candles == 1 ? Expression.Fear : _candles <= 3 ? Expression.Anxiety : Expression.Neutral);
            int index = (int)Current;
            Vector4 upper = Upper[index];
            Vector3 lower = Lower[index];
            if (_style == .86f && Current is Expression.Anxiety or Expression.Fear)
                upper.x += .28f;
            float intensity = (Current == Expression.Pain || Current == Expression.Defeated ? 1f : _style)
                * (_preview == Current ? _previewWeight : 1f);
            if (Current == Expression.Anxiety && _candles == 3 && _preview == null)
                intensity *= .56f;
            Vector2 gaze = Gaze();
            _target[0] = Mathf.Max(upper.w * intensity,BlinkPulse(dt));
            _target[1] = Mathf.Max(0f,-gaze.x);
            _target[2] = Mathf.Max(0f,gaze.x);
            _target[3] = Mathf.Max(0f,gaze.y);
            _target[4] = Mathf.Max(0f,-gaze.y);
            _target[5] = upper.x * intensity;
            _target[6] = upper.y * intensity;
            _target[7] = upper.z * intensity * (1f - _target[0]);
            bool showItem = Current == Expression.Focus && _itemGaze.HasValue;
            _target[8] = Mathf.Max(lower.x * intensity,showItem ? _itemPress : 0f);
            _target[9] = Mathf.Max(lower.y * intensity,showItem ? _itemMouth : 0f);
            _target[10] = lower.z * intensity;
            float blend = Current == Expression.Pain ? .07f : Current == Expression.Defeated ? .20f :
                _preview.HasValue ? _previewBlend : .15f;
            for (int i = 0; i < _channels.Length; i++)
            {
                float prior = _smoothed[i];
                _smoothed[i] = Mathf.MoveTowards(_smoothed[i],Mathf.Clamp01(_target[i]),dt / (i == 0 ? .052f : blend));
                if (prior != _smoothed[i] || !_appliedWeights) _renderer.SetBlendShapeWeight(_channels[i],100f * _smoothed[i]);
            }
            _appliedWeights = true;
        }
        private bool _appliedWeights;

        private Vector2 Gaze()
        {
            if (Current is Expression.Pain or Expression.Defeated)
                return Vector2.zero;
            if ((_itemGaze ?? _focus) is Vector3 point)
            {
                Vector3 aim = _reference.InverseTransformDirection(point - _head.position).normalized;
                return new Vector2(Mathf.Clamp(aim.x * 1.6f,-1f,1f),Mathf.Clamp(aim.y * 1.25f,-1f,1f));
            }
            float motion = Current == Expression.Fear ? .36f : .19f;
            return new Vector2(Mathf.Sin(_time * .83f) * motion,Mathf.Sin(_time * .51f) * .12f);
        }

        private float BlinkPulse(float dt)
        {
            if (Current is Expression.Pain or Expression.Defeated or Expression.Scream)
                return 0f;
            _nextBlink -= dt;
            if (_nextBlink <= 0f)
            {
                _blinkTimer = .154f;
                _nextBlink = NextBlink();
            }
            _blinkTimer = Mathf.Max(0f,_blinkTimer - dt);
            return Mathf.Clamp01(Mathf.Min((.154f - _blinkTimer) / .054f,_blinkTimer / .077f));
        }

        private float NextBlink() => 2.2f + (float)_idleRandom.NextDouble() * 3.7f;
    }
}

