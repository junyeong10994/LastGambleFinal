using System;
using System.Collections;
using LastGamble.Core;
using UnityEngine;

namespace LastGamble.Presentation
{
    public sealed class SigilDiscardHands : MonoBehaviour
    {
        [SerializeField, Min(.1f)] private float duration = 1.66f;
        [SerializeField, Range(.15f, .44f)] private float contactTime = .36f;
        [SerializeField, Range(.55f, .90f)] private float releaseTime = .74f;
        [SerializeField, Range(0f, 1f)] private float gripWeight = 1f;

        private SigilArmRig _left;
        private SigilArmRig _right;
        private TableView _table;
        private Camera _camera;
        private SigilPropInteraction _prop;
        private SigilItemMotion _item;
        private float _injuryRemaining, _injuryDuration;
        private bool _injuryWasVisible;
        internal bool InjuryPoseActive => _injuryRemaining > 0f;
        internal bool ExtendedSleeves { get; private set; }

        public enum Gesture { Rest, Reach, Carry, Return }
        public Gesture Phase { get; private set; }
        public CardView MovingCard { get; private set; }
        public float Elapsed { get; private set; }
        public Vector3 RightThumb => _right.Find("ThumbTip").position;
        public Vector3 RightIndex => _right.Find("IndexTip").position;
        public Vector3 CardGrip { get; private set; }

        internal static SigilDiscardHands Create(GameObject prefab, TableView table, Camera camera)
        {
            var model = Instantiate(prefab, table.transform);
            model.name = "SigilFirstPersonHands";
            model.SetActive(false);
            var hands = model.AddComponent<SigilDiscardHands>();
            try
            {
                var bones = model.GetComponentsInChildren<Transform>(true);
                hands._left = new SigilArmRig(bones, "Left");
                hands._right = new SigilArmRig(bones, "Right");
                if (table.UseSigilPropPolish)
                {
                    hands._left.ConfigurePropPose(null);
                    hands._right.ConfigurePropPose(null);
                }
            }
            catch (InvalidOperationException exception)
            {
                Debug.LogWarning("First-person discard will use the original card motion. " + exception.Message, table);
                Destroy(model);
                return null;
            }
            foreach (var animator in model.GetComponentsInChildren<Animator>(true))
                animator.enabled = false;
            hands.ExtendedSleeves = SigilFinish.ApplySleeves(model,table.UseSigilPropPolish && table.UseAutomaticSigilCards);
            hands._table = table;
            hands._camera = camera;
            hands.PlaceIdle();
            return hands;
        }

        internal IEnumerator Discard(CardView card, Vector3 discard, Quaternion faceUp)
        {
            if (MovingCard != null || !isActiveAndEnabled)
            {
                yield return card.MoveTo(discard, CardView.Orientation(faceUp, false), .32f, .06f);
                yield break;
            }

            MovingCard = card;
            Elapsed = 0f;
            var from = new Pose(card.transform.position, card.transform.rotation);
            float height = _table.Layout.GetCardSlot(Seat.Player, 0).position.y;
            var setDown = new Pose(new Vector3(-.38f, height + .031f, _camera.transform.position.z + .72f),
                Quaternion.Euler(-5f, 19f, -6f));
            var parked = new Pose(discard, CardView.Orientation(faceUp, false));
            try
            {
                while (Elapsed < duration && card != null && isActiveAndEnabled)
                {
                    float progress = Elapsed / duration;
                    if (progress < contactTime)
                    {
                        Phase = Gesture.Reach;
                        float reach = Smooth(Mathf.InverseLerp(.04f,contactTime,progress));
                        float close = Smooth(Mathf.InverseLerp(.67f,1f,reach));
                        PoseHand(from, card.transform.localScale, reach, close);
                    }
                    else if (progress < releaseTime)
                    {
                        Phase = Gesture.Carry;
                        float carry = Smooth((progress - contactTime) / (releaseTime - contactTime));
                        Pose pose = Move(from, setDown, carry, .084f);
                        PoseHand(pose, card.transform.localScale, 1f, 1f);
                        card.transform.SetPositionAndRotation(pose.position, pose.rotation);
                    }
                    else
                    {
                        Phase = Gesture.Return;
                        float t = Mathf.InverseLerp(releaseTime,1f,progress);
                        float withdraw = Smooth(Mathf.InverseLerp(.06f,1f,t));
                        float open = Smooth(Mathf.InverseLerp(0f,.27f,t));
                        PoseHand(setDown, card.transform.localScale, 1f - withdraw, 1f - open);
                        Pose slip = Move(setDown, parked, Smooth(Mathf.InverseLerp(.19f,1f,t)), .035f);
                        card.transform.SetPositionAndRotation(slip.position, slip.rotation);
                    }
                    yield return null;
                    if (Time.timeScale > 0f)
                        Elapsed += Time.deltaTime;
                }
                if (card != null)
                    card.transform.SetPositionAndRotation(parked.position, parked.rotation);
            }
            finally
            {
                Phase = Gesture.Rest;
                MovingCard = null;
                if (this != null && _camera != null)
                    PlaceIdle();
            }
        }

        private readonly SigilActingClip _take=new SigilActingClip();
        internal string CurrentTake => _take.Playing;
        private void LateUpdate()
        {
            if (_take.Active)
            {
                _take.Sample(_item!=null ? _item.Elapsed : _prop.AnimationClock);
                if(_item==null && _prop)_prop.FollowAccent(_take,_right.Hand);
                return;
            }
            if (_item != null)
            {
                PoseItem(_left);
                PoseItem(_right);
            }
            else if (_prop != null)
                PoseProp();
            else if (Phase == Gesture.Rest && InjuryPoseActive)
            {
                float tension = Mathf.SmoothStep(0f,1f,_injuryRemaining / _injuryDuration);
                PoseRest(_left,.011f,.024f * tension,tension);
                PoseRest(_right,0f,.014f * tension,.83f * tension);
                _injuryRemaining = Mathf.Max(0f,_injuryRemaining - Time.deltaTime);
                if (_injuryRemaining <= 0f && !_injuryWasVisible)
                    gameObject.SetActive(false);
            }
            else if (Phase == Gesture.Rest)
                PlaceIdle();
        }

        internal bool BeginProp(SigilPropInteraction motion)
        {
            if (!isActiveAndEnabled || MovingCard != null || _camera == null || _item != null)
                return false;
            _prop = motion;
            if (motion.UseAuthoredGrip) _take.Begin(transform,null,"SharedProp");
            if (_take.Active) return true;
            return true;
        }

        internal void EndProp(SigilPropInteraction motion)
        {
            if (_prop != motion)
                return;
            _take.Stop();
            _prop = null;
            if (_camera != null && _table != null)
                PlaceIdle();
            if (_table == null || !_table.UseSigilPropPolish)
                gameObject.SetActive(false);
        }

        internal bool BeginItem(SigilItemMotion item)
        {
            if (!isActiveAndEnabled || MovingCard != null || _camera == null || _prop != null || _item != null)
                return false;
            _item = item;
            if (item.UseTake) _take.Begin(transform,null,item.TakeName);
            return true;
        }

        internal void EndItem(SigilItemMotion item, bool keepVisible)
        {
            if (_item != item)
                return;
            _take.Stop();
            _item = null;
            if (_camera != null && _table != null)
                PlaceIdle();
            if (!keepVisible)
                gameObject.SetActive(false);
        }

        internal void PulseInjury(bool wasVisible, bool final)
        {
            if (!isActiveAndEnabled || _item != null || _prop != null || MovingCard != null || _camera == null)
                return;
            _injuryWasVisible = wasVisible;
            _injuryDuration = _injuryRemaining = final ? .49f : .36f;
        }

        private void OnDisable()
        {
            _take.Stop();
            _injuryRemaining = 0f;
            _item?.Cancel();
        }

        private void PoseItem(SigilArmRig arm)
        {
            SigilItemMotion.HandCue cue = _item.Cue(arm);
            float side = arm.Side;
            float height = _table.Layout.GetCardSlot(Seat.Player,0).position.y;
            Vector3 eye = _camera.transform.position;
            Vector3 idle = new Vector3(side * .265f,height + .064f,eye.z + .416f);
            if (cue.Weight < .001f)
            {
                PoseRest(arm,.011f,0f);
                return;
            }
            float reach = Mathf.InverseLerp(eye.z + .40f,eye.z + .62f,cue.Point.z);
            float drop = ExtendedSleeves ? .026f * reach : 0f;
            var shoulder = new Vector3(side * (.238f + .072f * reach),height - .024f - drop,eye.z - .041f + .202f * reach);
            var pole = new Vector3(side * .46f,height - .044f,eye.z + .30f);
            Vector3 aim = new Vector3(-side * .20f,-.09f,1f).normalized;
            if (arm.HasClip)
            {
                // Move the shoulder with a small torso lean. Do not extrapolate a
                // separate arm root from the object's lateral position.
                var neutral=new Vector3(side*.21f,height-.047f,eye.z-.036f);
                var lean=new Vector3(side*.014f,.046f,.074f+.110f*reach);
                shoulder=neutral+lean*cue.Weight;
                pole=shoulder+new Vector3(side*.196f,-.124f,.235f);
                pole=Vector3.Lerp(new Vector3(side*.43f,height-.145f,eye.z+.25f),pole,cue.Weight);
            }
            arm.ItemPose(cue,shoulder,idle,pole,new Vector3(-side * .15f,-.13f,1f),aim,
                arm.HasClip ? new Vector3(-side,-.12f,0f) : new Vector3(-side,-.40f,-.10f));
        }

        internal Vector3 PropKnuckle => _right.Find("Middle1").position;

        private void PoseProp()
        {
            PoseRest(_left,.011f,0f);
            float weight = _prop.Weight;
            float height = _table.Layout.GetCardSlot(Seat.Player,0).position.y;
            Vector3 eye = _camera.transform.position;
            var idle = new Vector3(.265f,height + .064f,eye.z + .416f);
            Vector3 wrist = Vector3.Lerp(idle,_prop.WristFor(_right),weight);
            var startShoulder = new Vector3(.21f,height - .047f,eye.z - (_right.HasClip ? .036f : .082f));
            float overTable = Mathf.InverseLerp(-.55f,-.11f,wrist.z);
            var reachShoulder = new Vector3(Mathf.Lerp(Mathf.Max(.24f,wrist.x + .11f),.705f,overTable),
                height + Mathf.Lerp(-.010f,.084f,overTable),Mathf.Max(eye.z + .11f,wrist.z - .352f));
            Vector3 shoulder = Vector3.Lerp(startShoulder,reachShoulder,weight);
            if (_right.StablePropPose)
            {
                reachShoulder.x = Mathf.Clamp(wrist.x + .045f,.25f,.49f);
                reachShoulder.y = height + Mathf.Lerp(-.024f,.050f,overTable);
                if (_right.HasClip)
                {
                    var delta=_prop.WristFor(_right)-startShoulder;
                    reachShoulder=startShoulder+delta.normalized*Mathf.Max(0,delta.magnitude-.462f);
                    reachShoulder.y=Mathf.Clamp(reachShoulder.y,height-.047f,height+.04f);
                }
                shoulder = Vector3.Lerp(startShoulder,reachShoulder,weight);
            }
            Vector3 pole = shoulder + new Vector3(.18f,
                Mathf.Lerp(-.085f,_right.StablePropPose ? -.012f : .068f,overTable),.25f);
            Vector3 forward = Vector3.Slerp(new Vector3(-.15f,-.13f,1f),_prop.FingerLine,weight);
            Vector3 thumb = Vector3.Slerp(new Vector3(-1f,-.12f,0f),_prop.ContactThumb(_right),weight);
            _right.Place(shoulder,wrist,pole,forward,thumb);
            _prop.CloseHand(_right);
        }

        private void PlaceIdle()
        {
            float left = Mathf.Sin(Time.time * 1.71f) * .0027f;
            float right = Mathf.Sin(Time.time * 1.71f - .66f) * .0019f;
            PoseRest(_left, .014f, left);
            PoseRest(_right, 0f, right);
        }

        private void PoseRest(SigilArmRig arm, float depth, float breath, float tension = 0f)
        {
            float x = arm.Side;
            float height = _table.Layout.GetCardSlot(Seat.Player, 0).position.y;
            Vector3 eye = _camera.transform.position;
            var wrist = new Vector3(x * (.265f + depth + .022f * tension),height + (arm.StablePropPose ? .058f : .064f) + breath,
                eye.z + .416f + depth - .041f * tension);
            arm.Place(new Vector3(x * .21f, height - .047f, eye.z - (arm.HasClip ? .036f : .082f)), wrist,
                new Vector3(x * .43f, height - .145f, eye.z + .25f),
                new Vector3(-x * .15f, -.13f, 1f), new Vector3(-x, -.12f, 0f));
            if (arm.StablePropPose && SigilGripPose.Enabled)
                arm.ApplyGrip(SigilGripKey.Reach,SigilGripKey.Reach,0f,0f,tension);
            else
                foreach (var digit in SigilArmRig.Digits)
                    arm.Curl(digit,(arm.StablePropPose ? .20f : .23f) + depth + .42f * tension);
        }

        private void PoseHand(Pose card, Vector3 cardScale, float reach, float close)
        {
            if (reach < .001f)
            {
                PoseRest(_right, 0f, 0f);
                return;
            }

            float height = _table.Layout.GetCardSlot(Seat.Player, 0).position.y;
            Vector3 eye = _camera.transform.position;
            Vector3 edge = card.position + card.rotation * new Vector3(CardView.Width * cardScale.x * .35f, 0f,
                -CardView.Height * cardScale.z * .48f);
            CardGrip = edge;
            float grip = close * gripWeight;
            bool finish = SigilFinish.Enabled;
            Vector3 index = edge + card.rotation * new Vector3(.004f, finish ? .004f : .006f, finish ? .008f : .010f);
            Vector3 thumb = edge + card.rotation * new Vector3(finish ? -.006f : -.010f, finish ? -.002f : .003f, finish ? -.006f : -.009f);
            Vector3 idleWrist = new Vector3(.265f, height + .064f, eye.z + .416f);
            Vector3 wrist = Vector3.Lerp(idleWrist, edge + new Vector3(-.010f, .066f, -.098f), reach)
                + Vector3.up * (.027f * 4f * reach * (1f - reach));
            Vector3 idleShoulder = new Vector3(.21f, height - .047f, eye.z - .082f);
            Vector3 shoulder = Vector3.Lerp(idleShoulder,
                new Vector3(Mathf.Lerp(.265f, wrist.x, .60f), height - .071f, eye.z + .16f), reach);
            Vector3 pole = new Vector3(.43f, height - .115f, eye.z + .29f);
            Vector3 forward = Vector3.Lerp(new Vector3(-.15f, -.13f, 1f), new Vector3(.22f, -.43f, 1f), reach);
            Vector3 towardThumb = Vector3.Lerp(new Vector3(-1f, -.12f, 0f), new Vector3(-.86f, -.30f, .29f), reach);

            for (int pass = 0; pass < 6; pass++)
            {
                _right.Place(shoulder, wrist, pole, forward, towardThumb);
                foreach (var digit in SigilArmRig.Digits)
                    _right.Curl(digit, .23f + (digit == "Index" ? .42f : digit == "Thumb" ? .32f : .54f) * grip);
                _right.NudgeTip("Index", Vector3.Lerp(RightIndex, index, grip), 61f);
                _right.NudgeTip("Thumb", Vector3.Lerp(RightThumb, thumb, grip), 76f);
                Vector3 error = ((index - RightIndex) + (thumb - RightThumb)) * .5f;
                wrist += Vector3.ClampMagnitude(error, .028f) * (.83f * grip);
                var adjust = Quaternion.FromToRotation(RightThumb - RightIndex, thumb - index);
                var turn = Quaternion.RotateTowards(Quaternion.identity, adjust, 4f * grip);
                forward = turn * forward;
                towardThumb = turn * towardThumb;
            }
        }

        private static float Smooth(float x) => Mathf.SmoothStep(0f, 1f, x);

        private static Pose Move(Pose from, Pose to, float t, float arc) => new Pose(
            Vector3.Lerp(from.position, to.position, t) + Vector3.up * (arc * 4f * t * (1f - t)),
            Quaternion.Slerp(from.rotation, to.rotation, t));
    }
}
