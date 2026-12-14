using System;
using System.Collections;
using System.Collections.Generic;
using LastGamble.Core;
using UnityEngine;

namespace LastGamble.Presentation
{
    [DefaultExecutionOrder(-20), DisallowMultipleComponent]
    internal sealed class SigilOpponentDiscard : MonoBehaviour
    {
        internal enum Gesture { Idle, Reach, Hold, Return }

        private readonly struct Profile
        {
            public readonly float Duration, Contact, Release, Lean, Draw, Lift, Fingers, Look;

            public Profile(float duration, float contact, float release, float lean, float draw, float lift, float fingers, float look)
            {
                Duration = duration;
                Contact = contact;
                Release = release;
                Lean = lean;
                Draw = draw;
                Lift = lift;
                Fingers = fingers;
                Look = look;
            }
        }

        private sealed class Arm
        {
            public readonly string Side;
            public readonly Transform[] Joints;
            public readonly Transform Wrist;
            public readonly Transform[] Controlled;
            public readonly Transform[] Sleeves;
            public readonly float Length;

            public Arm(string side, Transform[] joints, Transform[] sleeves)
            {
                Side = side;
                Joints = joints;
                Wrist = joints[2];
                Length = Vector3.Distance(joints[0].position, joints[1].position) + Vector3.Distance(joints[1].position, Wrist.position);
                Controlled = new Transform[18 + sleeves.Length];
                int count = 0;
                for (int i = 0; i < joints.Length; i++)
                    if (i < 3 || (i - 3) % 4 != 3)
                        Controlled[count++] = joints[i];
                sleeves.CopyTo(Controlled,count);
                Sleeves = sleeves;
            }
        }

        private Transform _seat, _spine, _chest, _neck, _head;
        private SigilHousewifeMotion _seated;
        private Animator _animator;
        private Arm _left, _right, _activeArm;
        private SigilArmRig _solver;
        private Profile _profile;
        private OpponentId _role;
        private Transform[] _controlled;
        private (Vector3 position, Quaternion rotation)[] _basePose;
        private Pose _heldPose;
        private Vector3 _forward, _aim, _handSide;
        private float _weight, _grip;
        private bool _applied;
        private SigilPropInteraction _prop;
        private SigilItemMotion _item;
        private SigilArmRig _itemLeft, _itemRight;
        internal Transform ItemHead => _head;

        internal Gesture Phase { get; private set; }
        internal CardView MovingCard { get; private set; }
        internal Vector3 IndexTip => _solver.Find("IndexTip").position;
        internal Vector3 ThumbTip => _solver.Find("ThumbTip").position;
        internal Vector3 IndexGoal { get; private set; }
        internal Vector3 ThumbGoal { get; private set; }
        internal Transform Wrist => _activeArm.Wrist;
        internal Transform Elbow => _activeArm.Joints[1];
        internal Transform Shoulder => _activeArm.Joints[0];
        internal float Duration => _profile.Duration;
        internal float Elapsed { get; private set; }
        internal string Hand => _activeArm?.Side;
        internal bool Usable => isActiveAndEnabled && _animator != null && (_take.Active || _animator.isActiveAndEnabled)
            && _animator.runtimeAnimatorController != null && _animator.avatar != null && _animator.avatar.isValid;

        internal static SigilOpponentDiscard Attach(Transform actor, Transform seat, OpponentId opponent)
        {
            if (!TryProfile(opponent, out Profile profile))
                return null;

            var motion = actor.GetComponentInChildren<SigilHousewifeMotion>();
            var boss = opponent == OpponentId.Reaper ? actor.GetComponent<ReaperMotion>() : null;
            Animator animator = motion != null && motion.IsReady ? motion.GetComponent<Animator>() : boss?.Animator;
            if (animator == null || !animator.isActiveAndEnabled || animator.avatar == null || !animator.avatar.isValid
                || animator.runtimeAnimatorController == null)
                return null;

            var component = actor.GetComponent<SigilOpponentDiscard>();
            if (component != null)
                return component.Usable ? component : null;

            // The three Humanoid rigs and the Generic boss intentionally share these source bone names.
            var nodes = new Dictionary<string,Transform>();
            foreach (Transform node in animator.GetComponentsInChildren<Transform>())
                nodes.TryAdd(node.name,node);

            if (!nodes.TryGetValue("Spine",out Transform spine) || !nodes.TryGetValue("Chest",out Transform chest)
                || !nodes.TryGetValue("Neck",out Transform neck) || !nodes.TryGetValue("Head",out Transform head)
                || !HasHand(nodes,"Left") || !HasHand(nodes,"Right"))
                return null;

            component = actor.gameObject.AddComponent<SigilOpponentDiscard>();
            component._animator = animator;
            component._seated = motion;
            component._seat = seat;
            component._spine = spine;
            component._chest = chest;
            component._neck = neck;
            component._head = head;
            component._profile = profile;
            component._role = opponent;
            component._left = BuildArm(nodes,"Left",opponent);
            component._right = BuildArm(nodes,"Right",opponent);
            return component;
        }

        private static bool TryProfile(OpponentId opponent, out Profile profile)
        {
            switch (opponent)
            {
                case OpponentId.Player2:
                    profile = new Profile(1.08f,.34f,.69f,29f,.076f,.014f,.26f,8f);
                    return true;
                case OpponentId.Player3:
                    profile = new Profile(.88f,.30f,.64f,27f,-.052f,.008f,.15f,6f);
                    return true;
                case OpponentId.Player4:
                    profile = new Profile(1.02f,.36f,.70f,25f,.060f,.011f,.23f,8f);
                    return true;
                case OpponentId.Reaper:
                    profile = new Profile(1.12f,.36f,.71f,19f,.095f,.020f,.28f,6f);
                    return true;
                default:
                    profile = default;
                    return false;
            }
        }

        private static bool HasHand(Dictionary<string, Transform> nodes, string side)
        {
            if (!nodes.ContainsKey(side + "UpperArm") || !nodes.ContainsKey(side + "LowerArm") || !nodes.ContainsKey(side + "Hand"))
                return false;
            foreach (string digit in SigilArmRig.Digits)
                for (int segment = 1; segment <= 3; segment++)
                    if (!nodes.ContainsKey(side + digit + segment))
                        return false;
            return true;
        }

        private static Arm BuildArm(Dictionary<string, Transform> nodes, string side, OpponentId opponent)
        {
            var joints = new List<Transform>(23) { nodes[side + "UpperArm"], nodes[side + "LowerArm"], nodes[side + "Hand"] };
            Vector3 reaperTips = new Vector3(1.178f,.675f,.910f);
            for (int i = 0; i < SigilArmRig.Digits.Length; i++)
            {
                string prefix = side + SigilArmRig.Digits[i];
                Transform first = nodes[prefix + "1"], second = nodes[prefix + "2"], last = nodes[prefix + "3"];
                var tip = new GameObject(prefix + "Tip").transform;
                tip.SetParent(last,false);
                float ratio = opponent == OpponentId.Reaper ? (i < 3 ? reaperTips[i] : i == 3 ? 1f : .569f) : .83f;
                tip.position = last.position + (last.position - second.position) * ratio;
                joints.Add(first);
                joints.Add(second);
                joints.Add(last);
                joints.Add(tip);
            }
            var sleeves = new List<Transform>(2);
            if (nodes.TryGetValue(side + "SleeveUpper",out Transform upper))
                sleeves.Add(upper);
            if (nodes.TryGetValue(side + "SleeveLower",out Transform lower))
                sleeves.Add(lower);
            return new Arm(side,joints.ToArray(),sleeves.ToArray());
        }

        internal IEnumerator Discard(CardView card, Vector3 destination, Quaternion deckRotation)
        {
            Quaternion faceDown = CardView.Orientation(deckRotation,false);
            if (!Usable || MovingCard != null)
            {
                yield return card.MoveTo(destination,faceDown,.32f,.06f);
                yield break;
            }

            card.ShowFaceArtwork(false);
            Pose start = new Pose(card.transform.position,card.transform.rotation);
            var end = new Pose(destination,faceDown);
            _forward = Vector3.ProjectOnPlane(_seat.forward,Vector3.up).normalized;
            _activeArm = Vector3.Distance(_left.Wrist.position,start.position) <= Vector3.Distance(_right.Wrist.position,start.position) ? _left : _right;
            _solver = new SigilArmRig(_activeArm.Joints,_activeArm.Side);
            _handSide = Vector3.ProjectOnPlane(_activeArm.Joints[0].position - _chest.position,Vector3.up).normalized;
            Vector3 sideways = Vector3.ProjectOnPlane(destination - start.position,_forward);
            sideways.y = 0f;
            sideways.Normalize();
            Vector3 pull = -_forward * (_profile.Draw * .72f) + sideways * (Mathf.Abs(_profile.Draw) * .46f);
            var release = new Pose(start.position + pull + Vector3.up * .012f,
                Quaternion.AngleAxis(_solver.Side * 6f,Vector3.up) * start.rotation);
            _aim = (_forward + (_profile.Draw < 0f ? sideways * .24f : sideways * .12f)).normalized;
            RememberControlledBones();

            MovingCard = card;
            Elapsed = 0f;
            try
            {
                while (Elapsed < _profile.Duration && card != null && Usable && MovingCard == card)
                {
                    float progress = Elapsed / _profile.Duration;
                    if (progress < _profile.Contact)
                    {
                        Phase = Gesture.Reach;
                        _heldPose = start;
                        _weight = Smooth(Mathf.InverseLerp(.045f,_profile.Contact,progress));
                        _grip = Smooth(Mathf.InverseLerp(.66f,1f,_weight));
                    }
                    else if (progress < _profile.Release)
                    {
                        Phase = Gesture.Hold;
                        _weight = _grip = 1f;
                        _heldPose = Move(start,release,Smooth(Mathf.InverseLerp(_profile.Contact,_profile.Release,progress)),_profile.Lift);
                        card.transform.SetPositionAndRotation(_heldPose.position,_heldPose.rotation);
                    }
                    else
                    {
                        Phase = Gesture.Return;
                        float t = Mathf.InverseLerp(_profile.Release,1f,progress);
                        _heldPose = release;
                        _weight = 1f - Smooth(Mathf.InverseLerp(.05f,1f,t));
                        _grip = 1f - Smooth(Mathf.InverseLerp(0f,.32f,t));
                        Pose slide = Move(release,end,Smooth(Mathf.InverseLerp(.19f,1f,t)),.038f);
                        card.transform.SetPositionAndRotation(slide.position,slide.rotation);
                    }
                    yield return null;
                    if (Time.timeScale > 0f)
                        Elapsed += Time.deltaTime;
                }
            }
            finally
            {
                if (this != null && MovingCard == card)
                    Cancel();
            }

            if (card == null)
                yield break;
            if (Elapsed < _profile.Duration)
                yield return card.MoveTo(destination,faceDown,.32f,.06f);
            else
                card.transform.SetPositionAndRotation(destination,faceDown);
        }

        private void Update() => RestorePose();

        private readonly SigilActingClip _take=new SigilActingClip();
        internal string CurrentTake => _take.Playing;
        // Adjust a freshly sampled opponent only. Use the original elbow plane and
        // wrist pose, rotating segments instead of scaling or translating bones.
        private void RefineReach194()
        {
            float clock=_item!=null?_item.Elapsed:_prop.AnimationClock;
            float duration=_item!=null?_item.Duration:2.76f;
            float blend=Mathf.SmoothStep(0,1,Mathf.Min(clock,duration-clock)/.36f);
            if(blend<=0)return;
            var axis=_seat.right;
            if(_item==null){
                float tilt=_role==OpponentId.Reaper?7:_role==OpponentId.Player3?13:10;
                float ease=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.66f,clock));
                Turn(_neck,axis,-tilt*.56f*blend*ease);
                Turn(_head,axis,-tilt*.44f*blend*ease);
            }
            float Reach(Arm a)=>Vector3.Distance(a.Joints[0].position,a.Wrist.position)/a.Length;
            float extend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.81f,.99f,Mathf.Max(Reach(_left),Reach(_right))));
            if(extend<=0 || _role==OpponentId.Reaper)return;
            var left=new Pose(_left.Wrist.position,_left.Wrist.rotation);
            var right=new Pose(_right.Wrist.position,_right.Wrist.rotation);
            float lean=blend*extend*(_role==OpponentId.Player2?3.6f:_role==OpponentId.Player3?4.4f:3.1f);
            Turn(_spine,axis,lean);
            Turn(_neck,axis,-lean*.85f);
            void Fold(Arm a,Pose goal){
                var upper=a.Joints[0];var lower=a.Joints[1];
                Vector3 direction=goal.position-upper.position;
                float u=Vector3.Distance(upper.position,lower.position),v=Vector3.Distance(lower.position,a.Wrist.position);
                float d=Mathf.Clamp(direction.magnitude,Mathf.Abs(u-v)+.0001f,u+v-.0001f);
                float along=(d*d+u*u-v*v)/(2*d);
                var pole=Vector3.ProjectOnPlane(lower.position-upper.position,direction);
                if(pole.sqrMagnitude<.000001f)pole=Vector3.ProjectOnPlane(Vector3.down,direction);
                var mid=direction.normalized*along+pole.normalized*Mathf.Sqrt(Mathf.Max(0,u*u-along*along));
                upper.rotation=Quaternion.FromToRotation(lower.position-upper.position,mid)*upper.rotation;
                lower.rotation=Quaternion.FromToRotation(a.Wrist.position-lower.position,goal.position-lower.position)*lower.rotation;
                a.Wrist.rotation=goal.rotation;
            }
            Fold(_left,left);Fold(_right,right);
        }

        private void LateUpdate()
        {
            if (_take.Active)
            {
                _take.Sample(_item!=null ? _item.Elapsed : _prop.AnimationClock);
                if(_item==null && _prop)_prop.FollowAccent(_take,_left.Wrist);
                RefineReach194();
                return;
            }
            if (_item != null)
            {
                if (Usable)
                    PoseItem();
                else
                    Cancel();
                return;
            }
            if (_prop != null)
            {
                if (Usable)
                    PoseProp();
                return;
            }
            if (MovingCard == null || !Usable || _weight <= 0f)
                return;
            SavePose();

            float lead = Phase == Gesture.Reach ? Mathf.Max(_weight, Smooth(Mathf.InverseLerp(0f,.30f,Elapsed / _profile.Duration)) * .45f) : _weight;
            float lean = _profile.Lean * lead;
            Vector3 pitch = Vector3.Cross(Vector3.up,_forward);
            Turn(_spine,pitch,lean * .70f);
            Turn(_chest,pitch,lean * .30f);
            float yaw = Vector3.SignedAngle(_forward,Vector3.ProjectOnPlane(_heldPose.position - _head.position,Vector3.up),Vector3.up);
            float glanceYaw = Mathf.Clamp(yaw,-11f,11f) * _weight;
            float glancePitch = _profile.Look * _weight;
            if (_seated != null)
                _seated.Look(Quaternion.Euler(glancePitch,glanceYaw,0f));
            else
            {
                Turn(_neck,pitch,glancePitch * .52f);
                Turn(_head,Vector3.up,glanceYaw);
            }

            Vector3 wrist = _activeArm.Wrist.position;
            Vector3 idleDirection = (_solver.Find("Middle1").position - wrist).normalized;
            Vector3 idleThumb = (_solver.Find("Thumb1").position - _solver.Find("Pinky1").position).normalized;
            Vector3 along = _heldPose.rotation * Vector3.forward;
            if (Vector3.Dot(along,_forward) < 0f) along = -along;
            Vector3 edge = _heldPose.position - along * (CardView.Height * MovingCard.transform.localScale.z * .43f)
                + _handSide * .012f;
            IndexGoal = edge + _aim * .008f + Vector3.up * .006f;
            ThumbGoal = edge - _handSide * .016f + Vector3.up * .002f;
            Vector3 aim = _aim + Vector3.down * .40f;
            float palmSpan = Vector3.Distance(_solver.Find("Middle1").position,wrist);
            Vector3 target = IndexGoal - _aim * (palmSpan + .043f) + Vector3.up * .060f;
            if (Phase == Gesture.Return)
                target += Vector3.up * ((1f - _weight) * .04f);
            Vector3 toward = Vector3.Lerp(wrist,target,_weight);
            Vector3 fingers = Vector3.Slerp(idleDirection,aim,_weight);
            Vector3 thumb = Vector3.Slerp(idleThumb,-_handSide,_weight);
            Vector3 pole = Vector3.Lerp(Elbow.position,Shoulder.position + _handSide * .39f + Vector3.down * .14f - _forward * .17f,_weight);
            Grip(toward,pole,fingers,thumb);
            Vector3 correction = .76f * (IndexGoal - IndexTip) + .24f * (ThumbGoal - ThumbTip);
            correction.y = Mathf.Clamp(correction.y,-.028f,.028f);
            Grip(toward + Vector3.ClampMagnitude(correction,.075f) * _grip,pole,fingers,thumb);

            foreach (Transform sleeve in _activeArm.Sleeves)
                sleeve.rotation = Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(sleeve.up,Vector3.down + _handSide * .18f),_weight) * sleeve.rotation;
        }

        internal bool BeginProp(SigilPropInteraction motion)
        {
            if (!Usable || MovingCard != null || _prop != null || _item != null)
                return false;
            _prop = motion;
            if (motion.UseAuthoredGrip) _take.Begin(_animator.transform,_seated,"SharedProp",_role);
            if (_take.Active) return true;
            _activeArm = _left;
            _solver = new SigilArmRig(_activeArm.Joints,_activeArm.Side);
            if (motion.Polished) _solver.ConfigurePropPose(_role);
            _forward = Vector3.ProjectOnPlane(_seat.forward,Vector3.up).normalized;
            _handSide = Vector3.ProjectOnPlane(Shoulder.position - _chest.position,Vector3.up).normalized;
            RememberControlledBones();
            return true;
        }

        internal void EndProp(SigilPropInteraction motion)
        {
            if (_prop == motion)
                Cancel();
        }

        internal bool BeginItem(SigilItemMotion item)
        {
            if (!Usable || MovingCard != null || _prop != null || _item != null || _seated == null)
                return false;
            _itemLeft = new SigilArmRig(_left.Joints,_left.Side);
            _itemRight = new SigilArmRig(_right.Joints,_right.Side);
            if (item.Polished)
            {
                _itemLeft.ConfigurePropPose(_role);
                _itemRight.ConfigurePropPose(_role);
            }
            _forward = Vector3.ProjectOnPlane(_seat.forward,Vector3.up).normalized;
            var controlled = new List<Transform>(_left.Controlled);
            controlled.AddRange(_right.Controlled);
            controlled.Add(_spine);
            controlled.Add(_chest);
            _controlled = controlled.ToArray();
            _basePose = new (Vector3,Quaternion)[_controlled.Length];
            _item = item;
            if (item.UseTake) _take.Begin(_animator.transform,_seated,item.TakeName,_role);
            return true;
        }

        internal void EndItem(SigilItemMotion item)
        {
            if (_item == item)
                Cancel();
        }

        private void PoseItem()
        {
            SavePose();
            Vector3 pitch = Vector3.Cross(Vector3.up,_forward);
            float lean = Mathf.Max(0f,_item.Look) * .85f;
            if (_item.Polished)
            {
                float weight = Mathf.Max(_item.Main.Weight,_item.Support.Weight);
                float softReach = _role == OpponentId.Player3 ? 7f : _role == OpponentId.Player4 ? 4.5f : 6f;
                if (_itemLeft.HasClip)
                {
                    float ahead=Mathf.Max(Vector3.Dot(_item.Main.Point-_head.position,_forward)*_item.Main.Weight,
                        Vector3.Dot(_item.Support.Point-_head.position,_forward)*_item.Support.Weight);
                    // The short seated rig needs the torso, not the forearm, to follow the wick.
                    if (_role==OpponentId.Player2 && _item.Current==SigilItemMotion.Item.MatchBox)
                    {
                        float lateral=Vector3.Dot(_item.Main.Point-_head.position,Vector3.right);
                        float assist=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.13f,.34f,lateral))*_item.Main.Weight;
                        Turn(_spine,Vector3.up,-8f*assist);
                        lean+=14f*assist;
                    }
                    lean += softReach * weight * Mathf.SmoothStep(.24f,1.26f,Mathf.InverseLerp(.12f,.52f,ahead));
                }
                else lean += softReach * weight;
            }
            Turn(_spine,pitch,lean * .66f);
            Turn(_chest,pitch,lean * .34f);
            _seated.Look(Quaternion.Euler(_item.Look,3f,0f));
            PoseItemArm(_itemLeft);
            PoseItemArm(_itemRight);
        }

        private void PoseItemArm(SigilArmRig arm)
        {
            SigilItemMotion.HandCue cue = _item.Cue(arm);
            if (cue.Weight < .001f)
                return;
            Vector3 shoulder = arm.Find("UpperArm").position;
            Vector3 wrist = arm.Hand.position;
            Vector3 elbow = arm.Find("LowerArm").position;
            Vector3 outward = Vector3.Cross(Vector3.up,_forward) * arm.Side;
            if (arm.StablePropPose)
            {
                var reach = Vector3.ProjectOnPlane(cue.Point-shoulder,Vector3.up);
                shoulder += Vector3.ClampMagnitude(reach,arm.HasClip ? .012f : .026f) * cue.Weight;
            }
            Vector3 pole = Vector3.Lerp(elbow,shoulder + outward * .28f - Vector3.up *
                (arm.StablePropPose && _role == OpponentId.Player3 ? .065f : .08f),cue.Weight);
            Vector3 idle = (arm.Find("Middle1").position - wrist).normalized;
            Vector3 aim = (_forward - outward * .20f - Vector3.up * .12f).normalized;
            Vector3 thumb = Vector3.Slerp(arm.Find("Thumb1").position - arm.Find("Pinky1").position,
                -outward - Vector3.up * .40f,cue.Weight);
            arm.ItemPose(cue,shoulder,wrist,pole,idle,aim,thumb);
        }

        internal Vector3 PropKnuckle => _solver.Find("Middle1").position;

        private void RememberControlledBones()
        {
            var controlled = new List<Transform>(_activeArm.Controlled) { _spine, _chest };
            if (_seated == null)
            {
                controlled.Add(_neck);
                controlled.Add(_head);
            }
            _controlled = controlled.ToArray();
            _basePose = new (Vector3,Quaternion)[_controlled.Length];
        }

        private void SavePose()
        {
            for (int i = 0; i < _controlled.Length; i++)
                _basePose[i] = (_controlled[i].localPosition,_controlled[i].localRotation);
            _applied = true;
        }

        private void PoseProp()
        {
            float weight = _prop.Weight;
            if (weight <= 0f)
                return;
            SavePose();
            Vector3 pitch = Vector3.Cross(Vector3.up,_forward);
            float distance = _seat.InverseTransformPoint(_prop.Palm).z;
            if (_solver.HasClip)
                distance=Mathf.SmoothStep(.40f,.72f,Mathf.InverseLerp(.31f,.55f,distance));
            float lean = Mathf.Lerp(12f,_prop.BodyLean,Mathf.InverseLerp(.40f,.72f,distance)) * weight;
            Turn(_spine,pitch,lean * .75f);
            Turn(_chest,pitch,lean * .25f);

            float glance = Mathf.Lerp(-5f,11f,Mathf.InverseLerp(.45f,.70f,distance)) * weight;
            if (_seated != null)
                _seated.Look(Quaternion.Euler(glance,-5f * weight,0f));
            else
                Turn(_neck,pitch,glance);

            Vector3 wrist = Vector3.Lerp(Wrist.position,_prop.WristFor(_solver),weight);
            Vector3 fingers = Vector3.Slerp((_solver.Find("Middle1").position - Wrist.position).normalized,
                _prop.FingerLine,weight);
            Vector3 thumb = Vector3.Slerp((_solver.Find("Thumb1").position - _solver.Find("Pinky1").position).normalized,
                _prop.ContactThumb(_solver),weight);
            Vector3 pole = Vector3.Lerp(Elbow.position,
                Shoulder.position + _handSide * .28f - Vector3.up * _prop.ElbowDrop,weight);
            _solver.Place(Shoulder.position,wrist,pole,fingers,thumb);
            _prop.CloseHand(_solver);
            foreach (Transform sleeve in _activeArm.Sleeves)
                sleeve.rotation = Quaternion.Slerp(Quaternion.identity,
                    Quaternion.FromToRotation(sleeve.up,Vector3.down + _handSide * .18f),weight * .65f) * sleeve.rotation;
        }

        private void Grip(Vector3 wrist, Vector3 pole, Vector3 fingers, Vector3 thumb)
        {
            _solver.Place(Shoulder.position,wrist,pole,fingers,thumb);
            foreach (string digit in SigilArmRig.Digits)
                _solver.Curl(digit,_profile.Fingers * _weight);
            _solver.NudgeTip("Index",IndexGoal,61f * _grip);
            _solver.NudgeTip("Thumb",ThumbGoal,70f * _grip);
        }

        private void RestorePose()
        {
            if (!_applied)
                return;
            for (int i = 0; i < _controlled.Length; i++)
                if (_controlled[i] != null)
                    _controlled[i].SetLocalPositionAndRotation(_basePose[i].position,_basePose[i].rotation);
            _applied = false;
        }

        internal void Cancel()
        {
            _take.Stop();
            SigilItemMotion item = _item;
            _item = null;
            if ((Phase != Gesture.Idle || _prop != null || item != null) && _seated != null)
                _seated.Look(Quaternion.identity);
            _prop = null;
            MovingCard = null;
            Phase = Gesture.Idle;
            _weight = _grip = 0f;
            RestorePose();
            item?.Cancel();
        }

        private void OnDisable() => Cancel();

        private static float Smooth(float value) => value * value * (3f - 2f * value);

        private static void Turn(Transform bone, Vector3 axis, float degrees) =>
            bone.rotation = Quaternion.AngleAxis(degrees,axis) * bone.rotation;

        private static Pose Move(Pose from, Pose to, float progress, float lift) =>
            new Pose(Vector3.Lerp(from.position,to.position,progress) + Vector3.up * (Mathf.Sin(progress * Mathf.PI) * lift),
                Quaternion.Slerp(from.rotation,to.rotation,progress));
    }
}
