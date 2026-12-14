using UnityEngine;

namespace LastGamble.Presentation
{
    internal sealed partial class SigilArmRig
    {
        private readonly Transform[,] _digitJoints = new Transform[5,3];
        private readonly Vector3[,] _bendAxes = new Vector3[5,3];
        private readonly Vector3[] _spreadAxes = new Vector3[5];
        private Vector3 _palmAnchor;

        private void BindGripAxes()
        {
            Vector3 palm = Hand.rotation * _palmLocal;
            _palmAnchor = Hand.InverseTransformPoint(Vector3.Lerp(Hand.position,Find("Middle1").position,.73f));
            for (int digit = 0; digit < Digits.Length; digit++)
            {
                for (int bone = 0; bone < 3; bone++)
                {
                    string name = Digits[digit];
                    Transform joint = Find(name + (bone + 1));
                    Transform next = Find(name + (bone == 2 ? "Tip" : (bone + 2).ToString()));
                    Vector3 direction = next.position - joint.position;
                    Vector3 hinge = Vector3.Cross(direction,palm);
                    if (hinge.sqrMagnitude < 1e-8f)
                        hinge = Vector3.Cross(direction,_handBasis * Vector3.up);
                    _digitJoints[digit,bone] = joint;
                    _bendAxes[digit,bone] = joint.InverseTransformDirection(hinge.normalized);
                    if (bone == 0)
                        _spreadAxes[digit] = joint.InverseTransformDirection(palm * -Side);
                }
            }
        }

        internal void ApplyGrip(SigilGripKey key, SigilGripKey next, float between, float reach, float closure)
        {
            if (HasClip)
            {
                SampleClip(key,next,between,reach,closure);
                return;
            }
            var rest = SigilGripPose.Get(SigilGripKey.Rest);
            var open = SigilGripPose.Get(SigilGripKey.Reach);
            var a = SigilGripPose.Get(key);
            var b = SigilGripPose.Get(next);
            for (int digit = 0; digit < Digits.Length; digit++)
            {
                var start = rest[digit];
                var ready = open[digit];
                var first = a[digit];
                var second = b[digit];
                Vector3 flex = Vector3.Lerp(Vector3.Lerp(start.Flex,ready.Flex,reach),
                    Vector3.Lerp(first.Flex,second.Flex,between),closure);
                float spread = Mathf.Lerp(Mathf.Lerp(start.Spread,ready.Spread,reach),
                    Mathf.Lerp(first.Spread,second.Spread,between),closure);
                for (int bone = 0; bone < 3; bone++)
                {
                    Quaternion splay = bone == 0 ? Quaternion.AngleAxis(spread,_spreadAxes[digit]) : Quaternion.identity;
                    _digitJoints[digit,bone].localRotation =
                        _fingerBind[digit,bone] * splay * Quaternion.AngleAxis(flex[bone],_bendAxes[digit,bone]);
                }
            }
        }

        private void PlaceAuthoredItem(SigilItemMotion.HandCue cue, Vector3 shoulder, Vector3 restWrist,
            Vector3 pole, Vector3 restForward, Vector3 reach, Vector3 restThumb)
        {
            float activation = cue.Weight;
            float hold = activation * cue.Pinch;
            Vector3 normal = cue.SurfaceNormal;
            float tipGrip = cue.Fingertips;
            Vector3 aim = Vector3.ProjectOnPlane(cue.Axis,normal);
            if (aim.sqrMagnitude < .0001f) aim = Vector3.ProjectOnPlane(reach,normal);
            if (aim.sqrMagnitude < .0001f)
                aim = Vector3.Cross(normal,Mathf.Abs(normal.y) < .8f ? Vector3.up : Vector3.forward);
            aim.Normalize();
            if (Vector3.Dot(aim,reach) < -.68f) aim = -aim;
            Vector3 posedThumb = Vector3.Cross(aim,normal).normalized * -Side;
            Vector3 forward = Vector3.Slerp(restForward,aim,activation);
            Vector3 thumb = Vector3.Slerp(restThumb,posedThumb,activation);

            float span = Vector3.Distance(Hand.position,Find("Middle1").position);
            Vector3 contact = cue.Point + normal * Mathf.Lerp(.008f,.012f,tipGrip);
            Vector3 goalWrist = contact - aim * span * Mathf.Lerp(.70f,1.27f,tipGrip) + normal * (.016f * tipGrip);
            Vector3 wrist = Vector3.Lerp(restWrist,goalWrist,activation);
            Place(shoulder,wrist,pole,forward,thumb);
            ApplyGrip(cue.From,cue.To,cue.Blend,activation,hold);

            // Translate the arm toward the selected contact and keep the keyed joint relationship.
            Vector3 palm = Hand.TransformPoint(_palmAnchor) + Hand.rotation * _palmLocal * .006f;
            Vector3 tipCenter = (Find("IndexTip").position + Find("ThumbTip").position)*.5f;
            Vector3 measured = Vector3.Lerp(palm,tipCenter,tipGrip);
            Vector3 correction = Vector3.ClampMagnitude(contact - measured,Mathf.Lerp(.034f,.042f,tipGrip)) * hold;
            Place(shoulder,wrist + correction,pole,forward,thumb);
            ApplyGrip(cue.From,cue.To,cue.Blend,activation,hold);
            if (cue.Contacts.Bound && hold > .001f)
            {
                var contacts = cue.Contacts;
                NudgeTip("Thumb",contacts.Thumb,21f * hold);
                NudgeTip("Index",contacts.Index,16f * hold);
                NudgeTip("Middle",contacts.Middle,19f * hold);
                NudgeTip("Ring",contacts.Ring,18f * hold);
                NudgeTip("Pinky",contacts.Little,16f * hold);
            }
            else if (tipGrip * hold > .001f)
            {
                Vector3 pinch = Vector3.ProjectOnPlane(posedThumb,aim).normalized * cue.HalfWidth;
                NudgeTip("Index",cue.Point - pinch,12f * hold * tipGrip);
                NudgeTip("Thumb",cue.Point + pinch,14f * hold * tipGrip);
            }
        }
    }
}