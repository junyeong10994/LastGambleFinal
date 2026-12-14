using LastGamble.Core;
using UnityEngine;

namespace LastGamble.Presentation
{
    internal sealed partial class SigilArmRig
    {
        private float _wristFlex, _rollLimit, _forearmShare;
        private int _twistFrame = -1;
        private float _lastTwist, _shortfall;
        internal bool StablePropPose => _wristFlex > 0f;

        internal void ConfigurePropPose(OpponentId? role)
        {
            if (LastGamble.Game.LaunchOptions.CurrentStage && _clips == null) BindClips(role);
            (_wristFlex,_rollLimit,_forearmShare) = role switch
            {
                OpponentId.Player2 => (59f, 73f, .59f),
                OpponentId.Player3 => (63f, 80f, .63f),
                OpponentId.Player4 => (58f, 72f, .56f),
                OpponentId.Reaper => (61f, 71f, .56f),
                _ => (62f, 76f, .62f)
            };
        }

        private Vector3 StableBend(Vector3 shoulder,Vector3 pole,Vector3 axis)
        {
            Vector3 direction = Vector3.ProjectOnPlane(pole - shoulder,axis);
            if (direction.sqrMagnitude < .000001f)
                direction = Vector3.ProjectOnPlane(_upperAxis,axis);
            if (direction.sqrMagnitude < .000001f)
                direction = Vector3.Cross(axis,Mathf.Abs(axis.y) < .8f ? Vector3.up : Vector3.right);
            var next=direction.normalized;
            if (HasClip)
            {
                var prior=Vector3.ProjectOnPlane(_bendMemory,axis);
                if(Time.frameCount-_lastFrame<=1 && prior.sqrMagnitude>.02f)
                    next=Vector3.RotateTowards(prior.normalized,next,Time.deltaTime*5.6f,0f).normalized;
                _bendMemory=next;
            }
            return next;
        }

        private void PlaceStable(Vector3 shoulder,Vector3 wrist,Vector3 pole,Vector3 desiredForward,Vector3 desiredThumb)
        {
            Vector3 reach = wrist - shoulder;
            Vector3 axis = reach.sqrMagnitude > .000001f ? reach.normalized : _upperAxis;
            float span = Mathf.Clamp(reach.magnitude,
                Mathf.Abs(_upperLength - _lowerLength)+.002f,_upperLength+_lowerLength-(HasClip ? .012f : .006f));
            _shortfall=Mathf.Abs(reach.magnitude-span);
            wrist = shoulder + axis * span;
            float middle = (_upperLength*_upperLength - _lowerLength*_lowerLength + span*span) / (2f*span);
            var elbow = shoulder + axis*middle + StableBend(shoulder,pole,axis)
                * Mathf.Sqrt(Mathf.Max(0f,_upperLength*_upperLength-middle*middle));
            if (HasClip)
            {
                SolveClipArm(shoulder,elbow,wrist,desiredForward,desiredThumb);
                return;
            }
            Vector3 lower = (wrist - elbow).normalized;
            Vector3 finger = desiredForward.sqrMagnitude > .000001f ? desiredForward.normalized : lower;
            finger = Vector3.RotateTowards(lower,finger,_wristFlex*Mathf.Deg2Rad,0f).normalized;
            Vector3 nativeForward = _handBasis * Vector3.forward;
            Vector3 nativeThumb = _handBasis * Vector3.up;
            Vector3 natural = Quaternion.FromToRotation(nativeForward,finger) * nativeThumb;
            Vector3 thumb = Vector3.ProjectOnPlane(desiredThumb,finger);
            if (thumb.sqrMagnitude < .000001f) thumb = natural;
            float desired = Vector3.SignedAngle(natural,thumb,finger);
            if (_twistFrame != Time.frameCount)
            {
                float continuous = _twistFrame < 0 ? desired : _lastTwist + Mathf.DeltaAngle(_lastTwist,desired);
                continuous = Mathf.Clamp(continuous,-_rollLimit,_rollLimit);
                _lastTwist = _twistFrame < 0 ? continuous
                    : Mathf.MoveTowards(_lastTwist,continuous,Time.timeScale > 0f ? Time.deltaTime*440f : 0f);
                _twistFrame = Time.frameCount;
            }
            float twist = _lastTwist;
            Vector3 targetThumb = Quaternion.AngleAxis(twist,finger) * natural;

            Quaternion forearm = Quaternion.AngleAxis(twist*_forearmShare,lower)
                * Quaternion.FromToRotation(_lowerAxis,lower) * _forearmBind;
            Quaternion hand = Quaternion.LookRotation(finger,targetThumb) * Quaternion.Inverse(_handBasis) * _handBind;
            _upper.SetPositionAndRotation(shoulder,Quaternion.FromToRotation(_upperAxis,elbow-shoulder)*_upperBind);
            _forearm.SetPositionAndRotation(elbow,forearm);
            Hand.SetPositionAndRotation(wrist,hand);
            ResetDigits();
        }
    }
}

