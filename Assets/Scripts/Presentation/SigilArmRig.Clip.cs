using UnityEngine;
using LastGamble.Core;

namespace LastGamble.Presentation
{
    // Samples of the Blender pose sheet expressed along wrist->knuckles, palm and radial axes.
    // Convert once per rig. No hand-specific FBX Euler axes or animated tip targets are shared.
    internal sealed partial class SigilArmRig
    {
        [System.Serializable] private sealed class ClipFile { public HandKey[] poses = null; }
        [System.Serializable] private sealed class HandKey { public string name = null; public float[] directions = null; }
        private static ClipFile library;
        private Quaternion[,] _clips;
        private Quaternion _knuckleBasis;
        private float _span;
        private bool _firstPerson;
        private Vector3 _bendMemory;
        private Quaternion _wristMemory;
        private int _lastFrame=-100;
#if UNITY_EDITOR
        internal static System.Action<string> ReachAudit;
#endif
        internal bool HasClip => _clips != null;

        private void BindClips(OpponentId? role)
        {
            if (library == null)
            {
                var file = Resources.Load<TextAsset>("HandPoses174");
                if (file == null) return;
                library = JsonUtility.FromJson<ClipFile>(file.text);
            }
            int count = (int)SigilGripKey.SharedProp + 1;
            if (library?.poses == null || library.poses.Length < count) return;
            _firstPerson = !role.HasValue;
            var forward = Find("Middle1").position - Hand.position;
            _span = forward.magnitude;
            forward.Normalize();
            var across = Vector3.ProjectOnPlane(Find("Index1").position - Find("Pinky1").position,forward).normalized;
            if (across.sqrMagnitude < .9f || _span < .01f) return;
            _knuckleBasis = Quaternion.LookRotation(forward,across);
            // Unity and Blender have opposite handedness. Mirror the anatomical frame only once.
            var palm = Vector3.Cross(forward,across) * Side;
            var poses = new Quaternion[count,15];
            for (int k=0; k<count; ++k)
            {
                var key = library.poses[k];
                if (key.name != ((SigilGripKey)k).ToString() || key.directions?.Length != 45) return;
                for (int d=0; d<5; ++d)
                {
                    var parentDelta = Quaternion.identity;
                    for (int j=0; j<3; ++j)
                    {
                        int index = d*3+j, a = index*3;
                        var joint = _digitJoints[d,j];
                        var end = j==2 ? Find(Digits[d]+"Tip") : _digitJoints[d,j+1];
                        var delta = parentDelta * (end.position-joint.position);
                        if (delta.sqrMagnitude < 1e-9f) return;
                        var target = forward*key.directions[a] + palm*key.directions[a+1] + across*key.directions[a+2];
                        var swing = Quaternion.FromToRotation(delta,target);
                        var parentFrame = parentDelta * joint.parent.rotation;
                        poses[k,index] = Quaternion.Inverse(parentFrame) * swing * parentFrame * _fingerBind[d,j];
                        parentDelta = swing * parentDelta;
                    }
                }
            }
            _clips = poses;
        }

        private void SampleClip(SigilGripKey from,SigilGripKey to,float blend,float reach,float close)
        {
            for (int i=0;i<15;i++)
            {
                var start = _firstPerson ? _clips[0,i] : _fingerBind[i/3,i%3];
                var ready = Quaternion.Slerp(start,_clips[1,i],reach);
                var key = Quaternion.Slerp(_clips[(int)from,i],_clips[(int)to,i],blend);
                _digitJoints[i/3,i%3].localRotation = Quaternion.Slerp(ready,key,close);
            }
        }

        // The elbow is solved first. Transport the wrist frame with the forearm instead
        // of limiting roll against a world-space T pose, which flips at opposite headings.
        private void SolveClipArm(Vector3 shoulder,Vector3 elbow,Vector3 wrist,Vector3 forward,Vector3 radial)
        {
            var lower = (wrist-elbow).normalized;
            var aim = Vector3.RotateTowards(lower,forward.normalized,_wristFlex*Mathf.Deg2Rad,0).normalized;
            var across = Vector3.ProjectOnPlane(radial,aim);
            if (across.sqrMagnitude < .0001f)
                across = Vector3.ProjectOnPlane(Hand.rotation * Quaternion.Inverse(_handBind) * _knuckleBasis * Vector3.up,aim);
            var rotation=Quaternion.LookRotation(aim,across);
            // The projected radial may cross zero during a turn. Transport the prior
            // orientation through the singularity instead of flipping in a single sample.
            int gap=Time.frameCount-_lastFrame;
            if (gap<=1 && gap>=0)
            {
                var smooth=Quaternion.RotateTowards(_wristMemory,rotation,Time.deltaTime*490f);
                var constrained=Vector3.RotateTowards(lower,smooth*Vector3.forward,_wristFlex*Mathf.Deg2Rad,0);
                rotation=Quaternion.LookRotation(constrained,smooth*Vector3.up);
            }
            _wristMemory=rotation;
            _lastFrame=Time.frameCount;
            var turn = rotation * Quaternion.Inverse(_knuckleBasis);
            var forearm = Quaternion.FromToRotation(turn*_lowerAxis,lower) * turn * _forearmBind;
            _upper.SetPositionAndRotation(shoulder,Quaternion.FromToRotation(_upperAxis,elbow-shoulder)*_upperBind);
            _forearm.SetPositionAndRotation(elbow,forearm);
            Hand.SetPositionAndRotation(wrist,turn*_handBind);
#if UNITY_EDITOR
            if(ReachAudit!=null)
                ReachAudit(System.FormattableString.Invariant($"{Time.frameCount},{_label},{_upperLength:F6},{_lowerLength:F6},{Vector3.Distance(_upper.position,_forearm.position):F6},{Vector3.Distance(_forearm.position,Hand.position):F6},{shoulder.x:F4},{shoulder.y:F4},{shoulder.z:F4},{elbow.x:F4},{elbow.y:F4},{elbow.z:F4},{wrist.x:F4},{wrist.y:F4},{wrist.z:F4},{_shortfall:F5},{Vector3.Angle(lower,rotation*Vector3.forward):F2}"));
#endif
            ResetDigits();
        }

        // Geometry centres in the authored hand frame. Scale the palm reach only.
        internal Vector3 SocketWrist(Vector3 center,Vector3 outside,Vector3 aim,SigilGripKey key)
        {
            var local = key switch
            {
                SigilGripKey.Pack => new Vector3(.088f,.054f,-.006f),
                SigilGripKey.Box => new Vector3(.087f,.041f,-.004f),
                SigilGripKey.Bottle => new Vector3(.087f,.045f,-.005f),
                SigilGripKey.Cap => new Vector3(.103f,.036f,.024f),
                SigilGripKey.Lighter => new Vector3(.099f,.032f,.003f),
                SigilGripKey.SharedProp => new Vector3(.085f,.039f,-.003f),
                _ => new Vector3(.114f,.045f,.027f)
            };
            var f = Vector3.ProjectOnPlane(aim,outside).normalized;
            var thumb = Vector3.Cross(f,outside).normalized * Side;
            return center - f*(local.x*_span/.098f) + outside.normalized*(local.y+(_span-.098f)*.12f) - thumb*local.z;
        }

        private void PlaceClip(SigilItemMotion.HandCue cue,Vector3 shoulder,Vector3 wrist,Vector3 pole,
            Vector3 idle,Vector3 radial)
        {
            var n = cue.SurfaceNormal.normalized;
            var f = Vector3.ProjectOnPlane(cue.Axis,n).normalized;
            if (f.sqrMagnitude<.1f) f = Vector3.ProjectOnPlane(idle,n).normalized;
            var hand = Quaternion.Slerp(Quaternion.LookRotation(idle,radial),
                Quaternion.LookRotation(f,Vector3.Cross(f,n)*Side),cue.Weight);
            var goal = Vector3.Lerp(SocketWrist(cue.Point,n,f,cue.From),SocketWrist(cue.Point,n,f,cue.To),cue.Blend);
            wrist = Vector3.Lerp(wrist,goal,cue.Weight);
            // Follow reach with the shoulder, without stretching either arm segment.
            var offset = wrist-shoulder;
            var length = _upperLength+_lowerLength-.018f;
            if (offset.magnitude>length)
                shoulder += Vector3.ClampMagnitude(offset-offset.normalized*length,_firstPerson ? .047f : .019f)*cue.Weight;
            var axis=(wrist-shoulder).normalized;
            var elbowDirection=Vector3.ProjectOnPlane(-(hand*Vector3.forward),axis);
            float leverage=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.46f,elbowDirection.magnitude));
            pole=Vector3.Lerp(pole,shoulder+elbowDirection.normalized*.30f,cue.Weight*.24f*leverage);
            Place(shoulder,wrist,pole,hand*Vector3.forward,hand*Vector3.up);
            SampleClip(cue.From,cue.To,cue.Blend,cue.Weight,cue.Pinch*cue.Weight);
        }
    }
}
