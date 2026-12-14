using System.Collections.Generic;
using UnityEngine;

namespace LastGamble.Presentation
{
    internal sealed partial class SigilArmRig
    {
        internal static readonly string[] Digits = { "Thumb", "Index", "Middle", "Ring", "Pinky" };
        private readonly Dictionary<string, Transform> _nodes = new Dictionary<string, Transform>();
        private readonly string _label;
        private readonly Transform _upper;
        private readonly Transform _forearm;
        private readonly Quaternion _upperBind;
        private readonly Quaternion _forearmBind;
        private readonly Quaternion _handBind;
        private readonly Vector3 _upperAxis;
        private readonly Vector3 _lowerAxis;
        private readonly Vector3 _palmLocal;
        private readonly Quaternion _handBasis;
        private readonly Quaternion[,] _fingerBind = new Quaternion[5, 3];
        private readonly float _upperLength;
        private readonly float _lowerLength;
        internal Transform Hand { get; }
        internal float Side { get; }

        internal SigilArmRig(Transform[] nodes, string label)
        {
            _label = label;
            foreach (Transform node in nodes)
                if (node.name.StartsWith(label, System.StringComparison.Ordinal))
                    _nodes.TryAdd(node.name, node);
            Side = label == "Left" ? -1f : 1f;
            _upper = Find("UpperArm");
            _forearm = Find("LowerArm");
            Hand = Find("Hand");
            _upperBind = _upper.rotation;
            _forearmBind = _forearm.rotation;
            _handBind = Hand.rotation;
            _upperAxis = (_forearm.position - _upper.position).normalized;
            _lowerAxis = (Hand.position - _forearm.position).normalized;
            _upperLength = Vector3.Distance(_upper.position, _forearm.position);
            _lowerLength = Vector3.Distance(_forearm.position, Hand.position);
            Vector3 direction = (Find("Middle1").position - Hand.position).normalized;
            Vector3 towardThumb = Find("Thumb1").position - Find("Pinky1").position;
            _handBasis = Quaternion.LookRotation(direction, towardThumb);
            _palmLocal = Quaternion.Inverse(_handBind) * (Vector3.Cross(direction, towardThumb).normalized * -Side);
            for (int d = 0; d < Digits.Length; d++)
                for (int j = 0; j < 3; j++)
                    _fingerBind[d, j] = Find(Digits[d] + (j + 1)).localRotation;
            BindGripAxes();
        }

        internal Transform Find(string suffix) => _nodes.TryGetValue(_label + suffix, out var joint)
            ? joint : throw new System.InvalidOperationException("Missing first-person joint " + _label + suffix);

        internal void Place(Vector3 shoulder, Vector3 wrist, Vector3 pole, Vector3 forward, Vector3 thumb)
        {
            if (StablePropPose)
            {
                PlaceStable(shoulder,wrist,pole,forward,thumb);
                return;
            }

            Vector3 target = wrist - shoulder;
            Vector3 axis = target.normalized;
            float span = Mathf.Clamp(target.magnitude, Mathf.Abs(_upperLength - _lowerLength) + .001f,
                _upperLength + _lowerLength - .001f);
            wrist = shoulder + axis * span;
            float projection = (_upperLength * _upperLength - _lowerLength * _lowerLength + span * span) / (2f * span);
            Vector3 bend = Vector3.ProjectOnPlane(pole - shoulder, axis).normalized;
            Vector3 elbow = shoulder + axis * projection + bend * Mathf.Sqrt(Mathf.Max(0f, _upperLength * _upperLength - projection * projection));
            Quaternion hand = Quaternion.LookRotation(forward, thumb) * Quaternion.Inverse(_handBasis) * _handBind;

            _upper.SetPositionAndRotation(shoulder, Quaternion.FromToRotation(_upperAxis, elbow - shoulder) * _upperBind);
            Quaternion wristRoll = hand * Quaternion.Inverse(_handBind);
            Quaternion halfRoll = Quaternion.Slerp(Quaternion.identity, wristRoll, .72f);
            Quaternion lower = Quaternion.FromToRotation(halfRoll * _lowerAxis, wrist - elbow) * halfRoll * _forearmBind;
            _forearm.SetPositionAndRotation(elbow, lower);
            Hand.SetPositionAndRotation(wrist, hand);
            ResetDigits();
        }

        private void ResetDigits()
        {
            for (int d = 0; d < Digits.Length; d++)
                for (int j = 0; j < 3; j++)
                    Find(Digits[d] + (j + 1)).localRotation = _fingerBind[d, j];
        }

        internal void ItemPose(SigilItemMotion.HandCue cue, Vector3 shoulder, Vector3 restWrist,
            Vector3 pole, Vector3 restForward, Vector3 aim, Vector3 thumb)
        {
            if (cue.Authored && HasClip)
            {
                PlaceClip(cue,shoulder,restWrist,pole,restForward,thumb);
                return;
            }
            if (cue.Authored)
            {
                PlaceAuthoredItem(cue,shoulder,restWrist,pole,restForward,aim,thumb);
                return;
            }

            float weight = cue.Weight;
            bool bottle = cue.Shape == SigilItemMotion.HandCue.Grip.Bottle;
            bool pinch = cue.Shape == SigilItemMotion.HandCue.Grip.Pinch;
            float narrow = StablePropPose && !bottle && cue.HalfWidth > 0f
                ? 1f - Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.005f,.016f,cue.HalfWidth))
                : pinch ? 1f : 0f;
            Vector3 outward = cue.SurfaceNormal;
            if (bottle)
            {
                aim = Vector3.Slerp(aim,-outward,.40f).normalized;
                if (StablePropPose)
                {
                    Vector3 along = Vector3.ProjectOnPlane(cue.Axis,aim).normalized;
                    if (Vector3.Dot(along,thumb) < 0f) along = -along;
                    if (along.sqrMagnitude > .001f) thumb = Vector3.Slerp(thumb,along,.26f);
                }
                else thumb = Vector3.Slerp(thumb,-cue.Axis,.55f);
            }
            Vector3 forward = Vector3.Slerp(restForward,aim,weight);
            Vector3 lateral = Vector3.ProjectOnPlane(thumb,aim).normalized;
            float grip = weight * cue.Pinch;
            Vector3 wrist = cue.Point - aim * Mathf.Lerp(.054f,.073f,narrow) + Vector3.up * (bottle ? -.004f : .015f);
            wrist += outward * (bottle ? .014f : Mathf.Lerp(.020f,.028f,narrow));
            wrist = Vector3.Lerp(restWrist,wrist,weight);
            float width = cue.HalfWidth > 0f ? cue.HalfWidth : .010f;
            Vector3 index = cue.Point + aim * (pinch ? .004f : .010f) - lateral * width;
            Vector3 thumbTip = cue.Point - aim * (pinch ? .002f : .006f) + lateral * width;
            if (bottle)
            {
                Vector3 tangent = Vector3.Cross(cue.Axis,outward).normalized;
                if (Vector3.Dot(tangent,aim) < 0f) tangent = -tangent;
                index = cue.Point + cue.Axis * .014f + tangent * .017f - outward * .005f;
                thumbTip = cue.Point - cue.Axis * .010f - tangent * .016f - outward * .005f;
            }
            for (int pass = 0; pass < 4; pass++)
            {
                Place(shoulder,wrist,pole,forward,thumb);
                foreach (string digit in Digits)
                {
                    float curl = digit == "Index" || digit == "Thumb" ? (bottle ? .80f : pinch ? .53f : .63f)
                        : bottle ? .98f : pinch ? .87f : .74f;
                    Curl(digit,Mathf.Lerp(.23f,curl,grip));
                }
                NudgeTip("Index",index,(pinch || bottle ? 55f : 39f) * grip);
                NudgeTip("Thumb",thumbTip,(pinch || bottle ? 60f : 45f) * grip);
                Vector3 error = Vector3.Lerp(thumbTip - Find("ThumbTip").position,
                    index - Find("IndexTip").position,.56f);
                float inward = Mathf.Min(0f,Vector3.Dot(error,outward));
                if (outward != Vector3.zero)
                    error -= outward * (inward * (bottle ? .26f : .66f));
                wrist += Vector3.ClampMagnitude(error, StablePropPose ? .019f : .030f) * grip;
            }
        }

        internal void Curl(string digit, float amount)
        {
            Vector3 palm = Hand.rotation * _palmLocal;
            for (int index = 1; index <= 3; index++)
            {
                Transform joint = Find(digit + index);
                Transform next = Find(digit + (index == 3 ? "Tip" : (index + 1).ToString()));
                Vector3 axis = Vector3.Cross(next.position - joint.position, palm);
                float angle = digit == "Thumb" ? (index == 2 ? 28f : 20f) : (index == 2 ? 44f : 33f);
                if (axis.sqrMagnitude > .0000001f)
                    joint.rotation = Quaternion.AngleAxis(angle * amount, axis) * joint.rotation;
            }
        }

        internal void NudgeTip(string digit, Vector3 target, float maxCorrection)
        {
            Transform tip = Find(digit + "Tip");
            for (int pass = 0; pass < 3; pass++)
                for (int i = 3; i >= 1; i--)
                {
                    Transform joint = Find(digit + i);
                    Quaternion turn = Quaternion.FromToRotation(tip.position - joint.position, target - joint.position);
                    if (StablePropPose) maxCorrection = Mathf.Min(maxCorrection,44f);
                    joint.rotation = Quaternion.RotateTowards(Quaternion.identity, turn, maxCorrection / 3f) * joint.rotation;
                }
        }
    }
}
