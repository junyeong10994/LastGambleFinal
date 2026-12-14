using System;
using System.Collections;
using LastGamble.Core;
using UnityEngine;

namespace LastGamble.Presentation
{
    [DefaultExecutionOrder(-50)]
    internal sealed partial class SigilPropInteraction : MonoBehaviour
    {
        internal enum Beat { Idle, Approach, Held, SetDown, Withdraw }

        private RevolverView _view;
        private AudioDirector _audio;
        private Transform _prop;
        private Transform _palm;
        private SigilSilverProp _visual;
        private SigilDiscardHands _player;
        private SigilOpponentDiscard _opponent;
        private Pose _rest, _pickup;
        private float _approach;
        internal float BodyLean { get; private set; }
        internal float ElbowDrop { get; private set; }
        private Vector3 _propPosition;
        private Quaternion _propRotation;

        internal Beat Current { get; private set; }
        internal float TakeTime {get;private set;}
        private float _reachTime,_liftTime,_liftStart;
        internal float AnimationClock => Current == Beat.Held
            ? (Raised ? DetailFrame/30f : Mathf.Lerp(_reachTime,37f/30f,Mathf.Clamp01((Time.time-_liftStart)/_liftTime)))
            : TakeTime;
        internal float Weight { get; private set; }
        internal float Closing { get; private set; }
        internal bool IsHeld => Current == Beat.Held || Current == Beat.SetDown;
        internal bool Raised { get; private set; }
        internal Vector3 Palm => _palm.position;
        internal Transform Appearance => _prop;
        internal bool Polished { get; private set; }
        internal bool PlayerHolding => _player != null;
        internal bool UseAuthoredGrip => _visual != null && _visual.UsesApprovedModel && SigilGripPose.Enabled;

        internal static SigilPropInteraction Begin(RevolverView view, TableView table, OpponentView opponent, Seat shooter,
            AudioDirector audio = null)
        {
            Transform prop = view.transform.Find("RevolverProp82");
            if (prop == null || !prop.gameObject.activeInHierarchy)
                return null;
            var silver = table.UseSigilPropPolish ? view.GetComponent<SigilSilverProp>() : null;
            Transform palm = silver != null ? silver.Grip
                : Array.Find(prop.GetComponentsInChildren<Transform>(), joint => joint.name == "PalmSocket");
            if (palm == null)
                return null;

            var motion = view.GetComponent<SigilPropInteraction>() ?? view.gameObject.AddComponent<SigilPropInteraction>();
            motion._view = view;
            motion._visual = silver;
            motion.Polished = silver != null;
            motion._audio = audio;
            motion._prop = prop;
            motion._palm = palm;
            motion._propPosition = prop.localPosition;
            motion._propRotation = prop.localRotation;
            motion._rest = new Pose(view.transform.position,view.transform.rotation);
            motion._pickup = motion._rest;

            if (shooter == Seat.Player)
            {
                motion._player = table.GetSigilPropHands();
                if (motion._player == null || !motion._player.BeginProp(motion))
                    return null;
                motion._approach = .50f;
                if (LastGamble.Game.LaunchOptions.CurrentStage)
                    motion._pickup.position += new Vector3(.025f,0,-.132f);
            }
            else
            {
                (motion._approach, motion.BodyLean, motion.ElbowDrop) = opponent.Current switch
                {
                    OpponentId.Player2 => (.61f,43f,.15f),
                    OpponentId.Player3 => (.44f,39f,.035f),
                    OpponentId.Player4 => (.54f,37f,.15f),
                    OpponentId.Reaper => (.66f,34f,.15f),
                    _ => (.54f,40f,.15f)
                };
                motion._opponent = opponent.GetSigilDiscardMotion();
                if (motion._opponent == null || !motion._opponent.BeginProp(motion))
                {
                    motion._opponent = null;
                    return null;
                }
                // This presentation slides the shared prop to a reachable part of the felt.
                // The seat, rest anchor, and logical revolver never move.
                var offset = motion.Polished ? new Vector3(.016f,0f,.174f) : new Vector3(.135f,0f,.199f);
                if (LastGamble.Game.LaunchOptions.CurrentStage)
                {
                    offset=new Vector3(-.104f,0f,opponent.Current==OpponentId.Player2 ? .304f : .277f);
                    motion._approach+=.135f;
                }
                var turn = motion.Polished ? -61f : -90f;
                motion._pickup = new Pose(motion._rest.position + offset,
                    Quaternion.AngleAxis(turn,Vector3.up) * motion._rest.rotation);
            }

            motion.LoadSurfaceTrack();
            motion.TakeTime=0;
            motion.Raised = false;
            motion.Current = Beat.Approach;
            return motion;
        }

        internal IEnumerator Raise(Vector3 position, Vector3 target, float seconds)
        {
            // The presentation transform glides before the existing actor take starts.
            if (LastGamble.Game.LaunchOptions.CurrentStage)
                yield return Travel(1.24f,t => Place(_rest,_pickup,Ease(t),0));
            float reachSeconds = Mathf.Min(_approach, seconds * .68f);
            _reachTime=(_player ? 15f : 23f)/30f;
            yield return Travel(reachSeconds, t =>
            {
                TakeTime=t*_reachTime;
                Weight = Ease(Mathf.InverseLerp(.07f,1f,t));
                Closing = Ease(Mathf.InverseLerp(.72f,1f,t));
                if (!LastGamble.Game.LaunchOptions.CurrentStage && _opponent != null)
                    Place(_rest,_pickup,Ease(Mathf.InverseLerp(
                        LastGamble.Game.LaunchOptions.CurrentStage ? .035f : .48f,
                        LastGamble.Game.LaunchOptions.CurrentStage ? .71f : 1f,t)),.003f);
            });
            _liftTime=Mathf.Max(.001f,seconds-reachSeconds);
            _liftStart=Time.time;
            Current = Beat.Held;
            _audio?.PlaySigil(SigilCue.PickUp,_opponent == null ? -.10f : .14f);
            Weight = Closing = 1f;
            yield return _view.RaiseAndAim(position,target,seconds - reachSeconds,1f,staged: true);
            Raised = true;
        }

        internal IEnumerator Return(float seconds)
        {
            if (_track!=null)
            {
                yield return AshReturn();
                yield break;
            }
            Raised = false;
            Current = Beat.SetDown;
            Pose from = new Pose(transform.position,transform.rotation);
            float lower = seconds * (LastGamble.Game.LaunchOptions.CurrentStage ? .55f : .63f);
            yield return Travel(lower, t =>
            {
                TakeTime=Mathf.Lerp(55,69,t)/30f;
                float pose = Ease(t);
                Place(from,_pickup,pose,.025f);
                _visual?.FollowHeldPose(1f-pose);
            });

            Current = Beat.Withdraw;
            _audio?.PlaySigil(SigilCue.Lower,_opponent == null ? -.10f : .14f);
            // Let the empty first-person sleeve finish its keyed arc before the table glide.
            float release=seconds-lower;
            if (LastGamble.Game.LaunchOptions.CurrentStage && ((_player && _player.CurrentTake!=null) ||
                (_opponent && _opponent.CurrentTake!=null)))
                release=Mathf.Max(release,_player ? .60f : .57f);
            yield return Travel(release, t =>
            {
                TakeTime=Mathf.Lerp(69,84,t)/30f;
                Weight = 1f - Ease(Mathf.InverseLerp(.08f,1f,t));
                Closing = 1f - Ease(Mathf.InverseLerp(0f,.30f,t));
                if (!LastGamble.Game.LaunchOptions.CurrentStage && _opponent != null)
                    Place(_pickup,_rest,Ease(Mathf.InverseLerp(LastGamble.Game.LaunchOptions.CurrentStage ? .44f : .32f,1f,t)),.002f);
            });
            if (LastGamble.Game.LaunchOptions.CurrentStage)
                yield return Travel(.86f,t => Place(_pickup,_rest,Ease(t),0));
            yield return _view.Lower(0f);
            End();
        }

        private void Place(Pose from, Pose to, float t, float rise)
        {
            Vector3 position = Vector3.Lerp(from.position,to.position,t) + Vector3.up * (rise * 4f * t * (1f - t));
            transform.SetPositionAndRotation(position,Quaternion.Slerp(from.rotation,to.rotation,t));
        }

        private void LateUpdate()
        {
            if (_track!=null && Current==Beat.Approach && TakeTime>0)
                CaptureTablePose();
            SampleDetail();
            if (!IsHeld || _prop == null)
                return;
            Transform animatedVisual = _view.RecoilVisual;
            _prop.SetLocalPositionAndRotation(_propPosition + animatedVisual.localPosition,
                animatedVisual.localRotation * _propRotation);
            if (_track!=null && Current==Beat.Held && !Raised) FollowSurfaceTrack();
        }

        internal void End()
        {
            if (Current == Beat.Idle)
                return;
            if(_ashActive && _visual)
            {
                _visual.ResetPresentation();
                _view.SnapToRest();
            }
            ClearDetail();
            _track=null;
            _onReload=null;
            _ashActive=false;
            Current = Beat.Idle;
            Closing = Weight = 0f;
            if (_prop != null)
                _prop.SetLocalPositionAndRotation(_propPosition,_propRotation);
            _visual?.FollowHeldPose(0f);
            if (_player != null)
                _player.EndProp(this);
            if (_opponent != null)
                _opponent.EndProp(this);
            _player = null;
            _opponent = null;
            _audio = null;
            _visual = null;
        }

        private void OnDisable() => End();

        private static IEnumerator Travel(float seconds, Action<float> step)
        {
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                step(Mathf.Clamp01(elapsed / seconds));
                yield return null;
                if (Time.timeScale > 0f) elapsed += Time.deltaTime;
            }
            step(1f);
        }

        private static float Ease(float value) => LastGamble.Game.LaunchOptions.CurrentStage
            ? value*value*value*(10f+value*(6f*value-15f)) : value * value * (3f - 2f * value);

        private Transform ContactBasis => _visual != null && _visual.UsesApprovedModel ? _palm : Appearance;

        internal Vector3 Up => ContactBasis.up;
        internal Vector3 Forward => ContactBasis.forward;

        internal Vector3 WristFor(SigilArmRig arm)
        {
            float palmSpan = Vector3.Distance(arm.Hand.position,arm.Find("Middle1").position);
            if (UseAuthoredGrip && arm.HasClip)
                return arm.SocketWrist(Palm,OuterSide(arm),FingerLine,SigilGripKey.SharedProp);
            return Palm - FingerLine * (palmSpan * (Polished ? .70f : .53f))
                + OuterSide(arm) * (UseAuthoredGrip ? .019f : _visual != null && _visual.UsesApprovedModel ? .026f : Polished ? .030f : .024f)
                - Up * .015f;
        }

        internal Vector3 FingerLine => (Forward * .81f + Up * .48f).normalized;

        internal Vector3 ContactThumb(SigilArmRig arm)
        {
            if (UseAuthoredGrip)
            {
                if (arm.HasClip) return Vector3.Cross(FingerLine,OuterSide(arm)).normalized * arm.Side;
                Vector3 across = Vector3.Cross(FingerLine,OuterSide(arm)).normalized * -arm.Side;
                return Vector3.Slerp(Up,across,.82f);
            }
            return Polished ? Vector3.Slerp(Up,-OuterSide(arm),.22f) : Up;
        }

        internal Vector3 OuterSide(SigilArmRig arm)
        {
            Vector3 side = ContactBasis.right * arm.Side;
            float resting = Mathf.InverseLerp(-.14f,-.82f,Vector3.Dot(side,Vector3.up));
            return Vector3.Slerp(side,Vector3.up,Ease(resting));
        }

        internal void CloseHand(SigilArmRig arm)
        {
            float t = Closing;
            if (UseAuthoredGrip)
            {
                arm.ApplyGrip(SigilGripKey.SharedProp,SigilGripKey.SharedProp,0f,Weight,t);
                if (arm.HasClip) return;
                // Decorative contacts around the existing handle socket, scaled by each actor's hand.
                float span = Vector3.Distance(arm.Hand.position,arm.Find("Middle1").position);
                Vector3 across = OuterSide(arm);
                Vector3 cluster = Palm + Forward * (span * .06f) + across * .006f;
                arm.NudgeTip("Thumb",cluster - Forward * (span * .21f) + Up * (span * .37f),25f*t);
                arm.NudgeTip("Index",cluster + Up * (span * .23f),26f*t);
                arm.NudgeTip("Middle",cluster + Up * (span * .055f),31f*t);
                arm.NudgeTip("Ring",cluster - Up * (span * .14f),32f*t);
                arm.NudgeTip("Pinky",cluster - Up * (span * .29f),31f*t);
                return;
            }
            foreach (string finger in SigilArmRig.Digits)
                arm.Curl(finger, Mathf.Lerp(.23f,finger == "Index" ? .54f : .76f,t));
            Vector3 side = OuterSide(arm);
            Vector3 index = Polished ? Palm + Forward*.020f + Up*.027f - side*.006f
                : Palm + Forward*.041f + Up*.036f - side*.008f;
            arm.NudgeTip("Index",index,48f*t);
            arm.NudgeTip("Thumb",Palm - Forward * .012f + Up * .029f - side * .016f,52f * t);
        }
    }
}
