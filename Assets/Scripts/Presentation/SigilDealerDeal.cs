using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LastGamble.Presentation
{
    [DisallowMultipleComponent]
    internal sealed class SigilDealerDeal : MonoBehaviour
    {
        internal enum Beat { Idle, Approach, Ready, Reach, Carry, Release, Retreat }

        private const float ApproachSeconds = 1.22f;
        private const float RetreatSeconds = .86f;
        private const float ReachSeconds = .215f;
        private const float CarrySeconds = .252f;
        private const float FollowThroughSeconds = .095f;
        internal const float DeliverySeconds = .19f;
        private static readonly float[] ReaperTipLengthRatios = { 1.178f, .675f, .910f, 1f, .569f };

        private readonly Dictionary<string, Transform> _bones = new Dictionary<string, Transform>();
        private (Transform node, Vector3 at, Quaternion rotation)[] _neutral;
        private ReaperMotion _motion;
        private SigilArmRig _left, _right;
        private Leg _leftLeg, _rightLeg;
        private (Transform node, float lift)[] _hem;
        private Vector3 _home, _initialForward, _travel, _dealForward, _restLeft, _restRight;
        private Vector3 _pickup, _pass;
        private Quaternion _homeRotation;
        private Vector3 _gripOffset;
        private float _facingAngle, _travelAmount, _lean, _gestureTime, _curl, _idleTime;
        private Vector3 _wrist, _fingerLine, _reachFromWrist;
        private bool _initialized;

        internal Beat Current { get; private set; }
        internal CardView ActiveCard { get; private set; }
        internal Vector3 Grip { get; private set; }
        internal Transform IndexTip => _right.Find("IndexTip");
        internal Transform ThumbTip => _right.Find("ThumbTip");
        internal Transform Wrist => _right.Hand;
        internal Vector3 TransferPoint => _pass;
        internal Vector3 DeckPoint => _pickup;
        internal float InitialLeftDistance { get; private set; }
        internal float InitialRightDistance { get; private set; }
        internal float RightReach { get; private set; }
        internal bool Ready => _initialized && isActiveAndEnabled;

        internal static SigilDealerDeal Attach(ReaperMotion motion, Transform deck, bool originalPose)
        {
            if (motion == null || !motion.IsReady || deck == null || originalPose)
                return null;

            var gesture = motion.gameObject.AddComponent<SigilDealerDeal>();
            gesture._motion = motion;
            var nodes = motion.GetComponentsInChildren<Transform>(true);
            foreach (Transform node in nodes)
                gesture._bones.TryAdd(node.name, node);
            if (!gesture.HasRig())
            {
                Destroy(gesture);
                return null;
            }

            gesture.Initialize(deck);
            return gesture;
        }

        private bool HasRig()
        {
            foreach (string name in new[] { "Hips", "Spine", "Chest", "Neck", "Head" })
                if (!_bones.ContainsKey(name))
                    return false;

            foreach (string side in new[] { "Left", "Right" })
            {
                foreach (string name in new[] { "UpperArm", "LowerArm", "Hand", "UpperLeg", "LowerLeg", "Foot", "Toes", "SleeveUpper", "SleeveLower" })
                    if (!_bones.ContainsKey(side + name))
                        return false;
                foreach (string digit in SigilArmRig.Digits)
                    for (int joint = 1; joint <= 3; joint++)
                        if (!_bones.ContainsKey(side + digit + joint))
                            return false;
            }
            return true;
        }

        private void Initialize(Transform deck)
        {
            _motion.ResetIdle();
            _motion.Animator.enabled = false;
            _home = transform.localPosition;
            _homeRotation = transform.localRotation;
            _initialForward = Vector3.ProjectOnPlane(
                Bone("LeftToes").position + Bone("RightToes").position - Bone("LeftFoot").position - Bone("RightFoot").position,
                Vector3.up).normalized;
            _restLeft = LocalIdleWrist("Left");
            _restRight = LocalIdleWrist("Right");
            _left = new SigilArmRig(AddFingerEnds("Left"), "Left");
            _right = new SigilArmRig(AddFingerEnds("Right"), "Right");
            _leftLeg = new Leg(this, "Left");
            _rightLeg = new Leg(this, "Right");
            var baseNodes = new List<(Transform, Vector3, Quaternion)>();
            var hems = new List<(Transform, float)>();
            foreach (var node in _bones.Values)
            {
                baseNodes.Add((node, node.localPosition, node.localRotation));
                if (node.name.Contains("Robe") && node.name.Length > 0 && char.IsDigit(node.name[node.name.Length - 1]))
                {
                    float fraction = Mathf.InverseLerp(.95f, .08f, transform.InverseTransformPoint(node.position).y);
                    hems.Add((node, .243f * fraction));
                }
            }
            hems.Sort((one,two) => string.CompareOrdinal(one.Item1.name,two.Item1.name));
            _hem = hems.ToArray();
            baseNodes.RemoveAll(item => item.Item1 == transform);
            _neutral = baseNodes.ToArray();
            InitialLeftDistance = Vector3.Distance(_left.Hand.position, deck.position);
            InitialRightDistance = Vector3.Distance(_right.Hand.position, deck.position);
            RightReach = Vector3.Distance(_right.Find("UpperArm").position, _right.Find("LowerArm").position)
                + Vector3.Distance(_right.Find("LowerArm").position, _right.Hand.position);
            _initialized = true;
            SetIdle();
        }

        private Vector3 LocalIdleWrist(string side)
        {
            Vector3 sideward = Vector3.ProjectOnPlane(Bone(side + "UpperArm").position - Bone("Chest").position, Vector3.up).normalized;
            Vector3 wrist = Bone(side + "UpperArm").position + sideward * .075f + _initialForward * .07f + Vector3.down * .51f;
            return transform.InverseTransformPoint(wrist);
        }

        private Transform[] AddFingerEnds(string side)
        {
            var nodes = new List<Transform>(_bones.Values);
            for (int i = 0; i < SigilArmRig.Digits.Length; i++)
            {
                string digit = SigilArmRig.Digits[i];
                Transform end = Bone(side + digit + "3");
                var tip = new GameObject(side + digit + "Tip").transform;
                tip.SetParent(end, false);
                tip.position = end.position + (end.position - end.parent.position) * ReaperTipLengthRatios[i];
                nodes.Add(tip);
            }
            return nodes.ToArray();
        }

        private Transform Bone(string name) => _bones[name];

        internal IEnumerator Approach(Transform deck,bool repeat = false)
        {
            _pickup = deck.position;
            // Walk along the back-left side of the oval before leaning into reach.
            Vector3 contactStance = _pickup + new Vector3(-.275f, 0f, .405f);
            contactStance.y = transform.parent.TransformPoint(_home).y;
            _travel = contactStance - transform.parent.TransformPoint(_home);
            _dealForward = Vector3.ProjectOnPlane(_pickup - contactStance, Vector3.up).normalized;
            _facingAngle = Vector3.SignedAngle(_initialForward, _dealForward, Vector3.up);
            Current = Beat.Approach;
            yield return Over(SigilFinish.Enabled && repeat ? 1.12f : ApproachSeconds, progress =>
            {
                _travelAmount = progress;
                _lean = LeanAt(progress);
            });
            Current = Beat.Ready;
        }

        internal IEnumerator HandOff(CardView card, Vector3 slot)
        {
            _pickup = card.transform.position;
            // Each outbound slide starts in the same reachable area. Hold direction follows the target lane.
            Vector3 direction = Vector3.ProjectOnPlane(slot - _pickup, Vector3.up).normalized;
            _pass = _pickup + direction * .135f + Vector3.up * .013f;
            _fingerLine = Vector3.ProjectOnPlane(_dealForward + direction * .35f, Vector3.up).normalized;
            _gripOffset = -_fingerLine * (CardView.Height * SigilPresentation.TableCardScale * .34f);
            _reachFromWrist = Wrist.position;
            ActiveCard = card;
            Current = Beat.Reach;
            yield return Over(ReachSeconds, progress => _gestureTime = Smooth(progress));
            Current = Beat.Carry;
            yield return Over(CarrySeconds, progress => _gestureTime = Smooth(progress));
            if (card != null)
                card.transform.position = _pass;
            ActiveCard = null;
            Current = Beat.Release;
            _gestureTime = 0f;
        }

        internal IEnumerator FollowThrough()
        {
            yield return Over(FollowThroughSeconds, progress => _gestureTime = Smooth(progress) * .48f);
        }

        internal IEnumerator Retreat(bool repeat = false)
        {
            Current = Beat.Retreat;
            yield return Over(SigilFinish.Enabled && repeat ? .75f : RetreatSeconds, progress =>
            {
                _travelAmount = 1f - progress;
                _lean = LeanAt(_travelAmount);
            });
            SetIdle();
        }

        private IEnumerator Over(float length, System.Action<float> step)
        {
            float time = 0f;
            step(0f);
            while (time < length && Ready)
            {
                yield return null;
                if (Time.timeScale <= 0f)
                    continue;
                time += Time.deltaTime;
                step(Mathf.Clamp01(time / length));
            }
        }

        private static float Smooth(float value) => value * value * (3f - 2f * value);
        private static float LeanAt(float travel) => Smooth(Mathf.InverseLerp(.15f, .87f, travel));

        private void SetIdle()
        {
            Current = Beat.Idle;
            _travelAmount = 0f;
            _lean = 0f;
            ActiveCard = null;
            ApplyPose();
        }

        private void LateUpdate()
        {
            if (!_initialized || Time.timeScale <= 0f)
                return;
            _idleTime += Time.deltaTime;
            if (Current != Beat.Idle)
                ApplyPose();
            Bone("Head").localRotation = _headPose * Quaternion.Euler(0f, Mathf.Sin(_idleTime * .73f) * .65f, 0f);
        }

        private Quaternion _headPose;

        private void OnDisable()
        {
            if (!_initialized || !gameObject.activeInHierarchy || _motion == null || _motion.Animator == null)
                return;
            SetIdle();
            _motion.Animator.enabled = true;
        }

        private void ApplyPose()
        {
            float pace = Smooth(_travelAmount);
            Quaternion yaw = Quaternion.AngleAxis(_facingAngle * Smooth(Mathf.InverseLerp(.12f, .84f, _travelAmount)), Vector3.up);
            transform.SetPositionAndRotation(transform.parent.TransformPoint(_home) + _travel * pace,
                yaw * transform.parent.rotation * _homeRotation);
            foreach (var (node, at, rotation) in _neutral)
                node.SetLocalPositionAndRotation(at, rotation);

            Vector3 forward = yaw * _initialForward;
            Vector3 pitch = Vector3.Cross(Vector3.up, forward);
            Bone("Hips").position += Vector3.down * (_lean * .275f);
            Rotate("Hips", pitch, 12f * _lean);
            Rotate("Spine", pitch, 25f * _lean);
            Rotate("Chest", pitch, 20f * _lean);
            float look = Smooth(Mathf.InverseLerp(.02f,.48f,_travelAmount));
            Rotate("Neck", pitch, -32f * _lean + 5f * look);
            Rotate("Head", pitch, -13f * _lean + 8f * look);
            _headPose = Bone("Head").localRotation;
            // Fold the lower robe upward as the hips crouch, keeping the hem near floor height.
            float parentLift = 0f;
            foreach (var (node, lift) in _hem)
            {
                if (!node.parent.name.Contains("Robe"))
                    parentLift = 0f;
                node.position += Vector3.up * ((lift - parentLift) * _lean);
                parentLift = lift;
            }

            Vector3 right = Vector3.ProjectOnPlane(Bone("RightUpperArm").position - Bone("LeftUpperArm").position, Vector3.up).normalized;
            _leftLeg.Place(_travelAmount, yaw, -right, forward);
            _rightLeg.Place(_travelAmount, yaw, right, forward);
            Vector3 leftWrist = transform.TransformPoint(_restLeft) + Vector3.down * (_lean * .13f) + forward * (_lean * .15f);
            Arm(_left, leftWrist, -right, Vector3.down + forward * .3f, right, forward, .20f);

            Vector3 rest = transform.TransformPoint(_restRight) + Vector3.down * (_lean * .13f) + forward * (_lean * .20f);
            _wrist = rest;
            _curl = .24f;
            Vector3 thumb = -right;
            Vector3 handForward = Vector3.down + forward * .3f;
            if (Current == Beat.Reach || Current == Beat.Carry || Current == Beat.Release)
            {
                bool carry = Current == Beat.Carry;
                float weight = carry ? 1f : Current == Beat.Reach ? _gestureTime : 1f - _gestureTime;
                Vector3 cardCenter = Current == Beat.Reach ? _pickup : Current == Beat.Release ? _pass :
                    Vector3.LerpUnclamped(_pickup, _pass, _gestureTime) + Vector3.up * (Mathf.Sin(_gestureTime * Mathf.PI) * .021f);
                Grip = cardCenter + _gripOffset + Vector3.up * .002f;
                Vector3 target = Grip - _fingerLine * .155f + Vector3.up * .088f;
                _wrist = Vector3.Lerp(Current == Beat.Reach ? _reachFromWrist : rest, target, weight);
                if (Current == Beat.Reach)
                    _wrist += Vector3.up * (.026f * 4f * weight * (1f - weight));
                handForward = Vector3.Slerp(handForward, _fingerLine + Vector3.down * .26f, weight);
                thumb = Vector3.Slerp(thumb, Vector3.Cross(Vector3.up, _fingerLine), weight);
                _curl = Mathf.Lerp(.24f, .44f, weight);
                Vector3 indexGoal = Grip + Vector3.up * .004f;
                bool finish = SigilFinish.Enabled;
                Vector3 thumbGoal = Grip - Vector3.up * .006f + (finish ? Vector3.Cross(Vector3.up,_fingerLine)*.006f : Vector3.zero);
                int passes = finish ? 3 : 2;
                for (int pass = 0; pass < passes; pass++)
                {
                    PlaceGrip(_wrist,right,handForward,thumb,forward,weight,indexGoal,thumbGoal);
                    Vector3 residual = .62f*(indexGoal-IndexTip.position) + .38f*(thumbGoal-ThumbTip.position);
                    if (pass + 1 < passes) _wrist += Vector3.ClampMagnitude(residual,.041f) * weight;
                }
                if (carry && ActiveCard != null)
                    ActiveCard.transform.position = cardCenter;
            }
            else
                Arm(_right, _wrist, right, handForward, thumb, forward, _curl);
        }

        private void Rotate(string bone, Vector3 axis, float angle)
        {
            Transform joint = Bone(bone);
            joint.rotation = Quaternion.AngleAxis(angle, axis) * joint.rotation;
        }

        private void PlaceGrip(Vector3 wrist, Vector3 side, Vector3 fingers, Vector3 thumb, Vector3 forward,
            float weight, Vector3 indexGoal, Vector3 thumbGoal)
        {
            Arm(_right, wrist, side, fingers, thumb, forward, _curl);
            _right.NudgeTip("Index", indexGoal, 52f * weight);
            _right.NudgeTip("Thumb", thumbGoal, 64f * weight);
        }

        private void Arm(SigilArmRig rig, Vector3 wrist, Vector3 outside, Vector3 fingers, Vector3 thumb,
            Vector3 forward, float curl)
        {
            Vector3 shoulder = rig.Find("UpperArm").position;
            Vector3 pole = shoulder + outside * .46f - forward * .34f + Vector3.down * .20f;
            rig.Place(shoulder, wrist, pole, fingers, thumb);
            foreach (string digit in SigilArmRig.Digits)
                rig.Curl(digit, curl);
            Hang(rig.Find("SleeveUpper"), outside, .23f);
            Hang(rig.Find("SleeveLower"), outside, .28f);
        }

        private static void Hang(Transform sleeve, Vector3 outside, float spread)
        {
            // The imported sleeve bone's local Y axis lies down the main fabric fold.
            Vector3 down = Vector3.down + outside * spread;
            sleeve.rotation = Quaternion.FromToRotation(sleeve.up, down) * sleeve.rotation;
        }

        private sealed class Leg
        {
            private readonly SigilDealerDeal _owner;
            private readonly Transform _thigh, _shin, _foot;
            private readonly Vector3 _homeFoot;
            private readonly Quaternion _homeRotation;
            private readonly float _upper, _lower;
            private readonly bool _right;

            internal Leg(SigilDealerDeal owner, string side)
            {
                _owner = owner;
                _right = side == "Right";
                _thigh = owner.Bone(side + "UpperLeg");
                _shin = owner.Bone(side + "LowerLeg");
                _foot = owner.Bone(side + "Foot");
                _homeFoot = owner.transform.InverseTransformPoint(_foot.position);
                _homeRotation = Quaternion.Inverse(owner.transform.rotation) * _foot.rotation;
                _upper = Vector3.Distance(_thigh.position, _shin.position);
                _lower = Vector3.Distance(_shin.position, _foot.position);
            }

            internal void Place(float walk, Quaternion yaw, Vector3 outside, Vector3 forward)
            {
                if (walk <= 0f && _owner._lean == 0f)
                    return;

                // Alternate feet across four short steps, keeping the stationary foot planted.
                float step = Mathf.Clamp01((walk * 4f - (_right ? 0f : 1f))) * .5f
                    + Mathf.Clamp01(walk * 4f - (_right ? 2f : 3f)) * .5f;
                float cycle = step * 2f % 1f;
                float plant = Mathf.Floor(step * 2f) * .5f + Smooth(cycle) * .5f;
                Vector3 baseFoot = _owner._homeRotation * _homeFoot;
                Vector3 foot = _owner.transform.parent.TransformPoint(_owner._home + baseFoot) + _owner._travel * plant;
                foot += (yaw * baseFoot - baseFoot) * plant + Vector3.up * (Mathf.Sin(cycle * Mathf.PI) * .105f);
                Vector3 hip = _thigh.position;
                Vector3 axis = (foot - hip).normalized;
                float span = Mathf.Clamp(Vector3.Distance(hip, foot), Mathf.Abs(_upper - _lower) + .002f, _upper + _lower - .002f);
                float along = (_upper * _upper - _lower * _lower + span * span) / (2f * span);
                Vector3 pole = Vector3.ProjectOnPlane(forward + outside * .23f, axis).normalized;
                Vector3 knee = hip + axis * along + pole * Mathf.Sqrt(Mathf.Max(0f, _upper * _upper - along * along));
                _thigh.rotation = Quaternion.FromToRotation(_shin.position - hip, knee - hip) * _thigh.rotation;
                _shin.rotation = Quaternion.FromToRotation(_foot.position - _shin.position, hip + axis * span - _shin.position) * _shin.rotation;
                _foot.rotation = yaw * _owner.transform.parent.rotation * _owner._homeRotation * _homeRotation;
            }
        }
    }
}
