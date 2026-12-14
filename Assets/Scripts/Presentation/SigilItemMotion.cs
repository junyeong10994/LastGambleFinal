using System;
using System.Collections.Generic;
using LastGamble.Core;
using UnityEngine;

namespace LastGamble.Presentation
{
    [DefaultExecutionOrder(-40), DisallowMultipleComponent]
    internal sealed partial class SigilItemMotion : MonoBehaviour
    {
        internal enum Item { CigaretteSet, MatchBox, TonicBottle }

        internal readonly struct HandCue
        {
            internal enum Grip { Pinch, Edge, Bottle }

            internal readonly Vector3 Point, SurfaceNormal, Axis;
            internal readonly float Weight, Pinch, HalfWidth;
            internal readonly Grip Shape;
            internal readonly bool Authored;
            internal readonly SigilGripKey From, To;
            internal readonly float Blend, Fingertips;
            internal readonly GripContacts Contacts;

            internal HandCue(Vector3 point, float weight, float pinch,
                Grip shape = Grip.Edge, Vector3 surfaceNormal = default, float halfWidth = 0f, Vector3 axis = default)
            {
                Point = point;
                Weight = weight;
                Pinch = pinch;
                Shape = shape;
                SurfaceNormal = surfaceNormal;
                HalfWidth = halfWidth;
                Axis = axis;
                Authored = false;
                From = To = SigilGripKey.Rest;
                Blend = Fingertips = 0f;
                Contacts = default;
            }

            internal HandCue(Vector3 point, Vector3 normal, Vector3 axis, float reach,
                float closure, SigilGripKey from, SigilGripKey to, float blend, float tips = 0f, float width = 0f,
                GripContacts contacts = default)
                : this(point,reach,closure,Grip.Edge,normal,width,axis)
            {
                Authored = true;
                From = from;
                To = to;
                Blend = blend;
                Fingertips = tips;
                Contacts = contacts;
            }
        }

        private struct RestPose
        {
            internal readonly Transform Node;
            internal readonly Pose Local;
            internal readonly bool Active;

            internal RestPose(Transform node)
            {
                Node = node;
                Local = new Pose(node.localPosition,node.localRotation);
                Active = node.gameObject.activeSelf;
            }

            internal void Restore()
            {
                if (Node == null)
                    return;
                Node.SetLocalPositionAndRotation(Local.position,Local.rotation);
                Node.gameObject.SetActive(Active);
            }
        }

        private readonly List<RestPose> _rest = new List<RestPose>(5);
        private Transform _root, _piece, _other, _hinge, _tip, _sparkPoint;
        private Renderer _filter;
        private Pose _rootRest, _work, _pieceLocal, _otherLocal, _hingeLocal;
        private SigilDiscardHands _player;
        private SigilOpponentDiscard _opponent;
        private SigilFaceMotion _face;
        private SigilInjuryView _injuries;
        private CandleView _candle;
        private ParticleSystem _smoke;
        private Transform _spark, _ember;
        private Light _bounce, _candleGlow, _feltBounce;
        private bool _handsWereVisible;
        private float _side, _away, _height, _nextSmoke;
        private Vector3 _baseMouth;

        internal bool Active { get; private set; }
        internal Item Current { get; private set; }
        internal Seat Actor { get; private set; }
        internal float Elapsed { get; private set; }
        internal float Duration { get; private set; }
        private float _gestureLength;
        internal bool UseTake => _consuming;
        // Same relight target as the existing game. Only the animation varies.
        internal string TakeName
        {
            get
            {
                if (Current!=Item.MatchBox || !_candle) return Current.ToString();
                float x=Mathf.Abs(_candle.transform.position.x);
                return x>.4625f ? "MatchBoxFar" : x>.4175f ? "MatchBoxNear" : "MatchBox";
            }
        }
        internal bool AwaitingAsh { get; private set; }
        private bool _consuming, _empty;
        private float _endGesture;
        private Vector3 _endPoint;
        private static HandCue LowerCue(HandCue key,Vector3 d,float u)
        {
            var c=key.Contacts;
            if(c.Bound)c=new GripContacts(c.Thumb+d,c.Index+d,c.Middle+d,c.Ring+d,c.Little+d);
            return new HandCue(key.Point+d,key.SurfaceNormal,key.Axis,key.Weight,
                key.Pinch*(1-Ease(u,.62f,1)),key.From,key.To,key.Blend,key.Fingertips,key.HalfWidth,c);
        }
        private HandCue _heldMain,_heldSupport;
        private float _heldLook;
        internal void ReleaseEmptyHands()
        {
            if (!AwaitingAsh) return;
            AwaitingAsh=false;
            _empty=true;
            if (_stage==null)
            {
                _endGesture+=1.26f;
                Elapsed=_endGesture;
                _heldMain=Main;
                _heldSupport=Support;
                _heldLook=Look;
            }
            if (_root!=null) _root.gameObject.SetActive(false);
        }
        private static HandCue Release(HandCue key,float t)
        {
            float open=Ease(t,0,.46f);
            float travel=Ease(t,.085f,1f);
            var lift = Vector3.up * (.038f*4f*travel*(1-travel));
            return new HandCue(key.Point+lift,key.SurfaceNormal,key.Axis,key.Weight*(1-travel),
                key.Pinch*(1-open),key.From,key.To,key.Blend,key.Fingertips,key.HalfWidth,key.Contacts);
        }
        private float SampleTime(float elapsed)
        {
            // The object is stationary at the 96% marker. Preserve contact cues, then give
            // the authored release and the elbow's return their own time, even on shorter clips.
            float dock = _gestureLength * .96f;
            if (elapsed <= dock || Duration == _gestureLength) return elapsed / _gestureLength;
            return Mathf.Lerp(.96f,1f,Mathf.InverseLerp(dock,Duration,elapsed));
        }
        internal float Look { get; private set; }
        internal bool IgnitionReached { get; private set; }
        internal bool CandleLit { get; private set; }
        internal HandCue Main { get; private set; }
        internal HandCue Support { get; private set; }
        internal bool Polished { get; private set; }
        internal bool UseAuthoredGrip => Polished && SigilGripPose.Enabled;
        internal Transform MovingPart => _piece;
        internal CandleView Candle => _candle;
        internal event Action<CandleView> PreviewIgnition;
        private Action<CandleView> _actualIgnition;
        private Action<SigilCue> _audio;

        internal bool TryPlay(Item item, Seat actor, TableView table, Environment82Preview room,
            Transform inventoryProp = null, Action<CandleView> actualIgnition = null, Action<SigilCue> audio = null, bool consumeInPlace = false)
        {
            var shot = table.Revolver.GetComponent<SigilPropInteraction>();
            if (Active || !isActiveAndEnabled || Time.timeScale == 0f || room == null || !room.Applied
                || room.Stage == null || !room.Stage.activeInHierarchy
                || (shot != null && shot.Current != SigilPropInteraction.Beat.Idle))
                return false;

            _root = inventoryProp != null ? inventoryProp : room.Stage.transform.Find(item + "82");
            if (_root == null || !FindParts(item))
                return false;

            _candle = item == Item.MatchBox && actualIgnition != null
                ? table.NextSigilCandleToRelight(actor) : table.GetSigilPreviewCandle(actor);
            if (_candle == null || _candle.FlameVisual == null || Camera.main == null)
                return false;

            Actor = actor;
            Polished = table.UseSigilPropPolish;
            Current = item;
            _consuming = consumeInPlace && PoseSheet && inventoryProp != null;
            _empty = AwaitingAsh = false;
            if (UseAuthoredGrip) BindGripSurface();
            bool player = actor == Seat.Player;
            if (player)
            {
                _player = table.GetSigilItemHands(out _handsWereVisible);
                if (_player == null || !_player.BeginItem(this))
                {
                    if (_player != null && !_handsWereVisible)
                        _player.gameObject.SetActive(false);
                    _player = null;
                    return false;
                }
            }
            else
            {
                if (room.Opponent.Current is not (OpponentId.Player2 or OpponentId.Player3 or OpponentId.Player4))
                    return false;
                _opponent = room.Opponent.GetSigilDiscardMotion();
                if (_opponent == null || !_opponent.BeginItem(this))
                {
                    _opponent = null;
                    return false;
                }
            }

            _face = player ? null : room.Opponent.Face;
            _actualIgnition = actualIgnition;
            _audio = audio;
            if (item == Item.MatchBox && _actualIgnition == null)
                table.TryGetComponent(out _injuries);
            _away = player ? 1f : -1f;
            _side = player && item == Item.MatchBox ? -1f : 1f;
            _height = table.Layout.GetCardSlot(actor,0).position.y;
            _baseMouth = player ? Camera.main.transform.position + new Vector3(.098f,-.158f,.282f)
                : _opponent.ItemHead.position + new Vector3(.010f,-.014f,-.116f);
            _rootRest = new Pose(new Vector3(_side * .37f,_height,player ? -.435f : .475f),
                Quaternion.Euler(0f,item == Item.MatchBox ? (player ? 180f : 0f) : 165f,0f));
            _work = new Pose(new Vector3(_side * (item == Item.TonicBottle ? .14f : item == Item.MatchBox ? .047f : .034f),
                _height + .134f, player ? -.550f : .545f),_rootRest.rotation);
            if (PoseSheet && item == Item.CigaretteSet)
            {
                // Leave a free corridor for the second hand to reach the lid and return.
                _work.position += new Vector3(-.085f,.017f,player ? .003f : 0f);
                _work.rotation = Quaternion.AngleAxis(-11f,Vector3.up)*_work.rotation;
            }
            if (_consuming)
            {
                // Keep the supporting hand on its own side. Maintain room between
                // the two forearms during the handoff and cap removal.
                float workingSide = item == Item.CigaretteSet ? -.119f : item==Item.MatchBox ? -.112f*_side : .155f;
                _work.position = new Vector3(workingSide,_height+(item==Item.MatchBox ? .126f : .151f),
                    player ? -.535f : .571f);
                if (!player && item==Item.MatchBox) _work.rotation=Quaternion.Euler(0,0,0);
            }
            if (inventoryProp != null)
                _rootRest = new Pose(_root.position,_root.rotation);
            _rest.Add(new RestPose(_root));
            _rest.Add(new RestPose(_piece));
            _pieceLocal = Local(_piece);
            if (_other != null)
            {
                _rest.Add(new RestPose(_other));
                _otherLocal = Local(_other);
            }
            if (_hinge != null)
            {
                _rest.Add(new RestPose(_hinge));
                _hingeLocal = Local(_hinge);
            }
            _root.gameObject.SetActive(true);
            Set(_root,_rootRest);
            Duration = item == Item.TonicBottle ? 3.56f : item == Item.MatchBox ? 4.12f : 4.76f;
            if (!player && room.Opponent.Current == OpponentId.Player3)
                Duration *= .94f;
            else if (!player && room.Opponent.Current == OpponentId.Player4)
                Duration *= .96f;
            _gestureLength = Duration;
            if (PoseSheet) Duration += player ? .32f : .38f;
            if (_consuming)
            {
                _endGesture=(item==Item.CigaretteSet ? .895f : item==Item.MatchBox ? .812f : .825f)*_gestureLength;
                Duration=_endGesture+1.26f+(player ? .54f : .62f);
            }
            LoadStage();
            Elapsed = _nextSmoke = 0f;
            IgnitionReached = CandleLit = false;
            Active = true;
            if (item != Item.TonicBottle)
                MakeEffects(table);
            if (item == Item.MatchBox && _actualIgnition == null)
                _candle.SetPreviewLight(false);
            // A soft reflection from the near edge of the felt. Never change the scene lights.
            if (player && _player.CurrentTake!=null && item!=Item.MatchBox)
            {
                _feltBounce=MakeLight("Felt reflection");
                _feltBounce.transform.position=new Vector3(item==Item.TonicBottle ? .045f : -.048f,1.115f,-.858f);
                _feltBounce.range=.50f;
                _feltBounce.color=new Color(1f,.776f,.573f);
                _feltBounce.intensity=0;
                _feltBounce.gameObject.SetActive(true);
            }
            Apply(0f);
            return true;
        }

        internal bool IsMainHand(SigilArmRig arm) =>
            arm.Side * _away == _side;

        internal HandCue Cue(SigilArmRig arm) => IsMainHand(arm) ? Main : Support;

        private bool FindParts(Item item)
        {
            _hinge = _other = _tip = _sparkPoint = null;
            switch (item)
            {
                case Item.CigaretteSet:
                    _piece = Find(_root,"LooseCigarette");
                    _other = Find(_root,"LooseLighter");
                    _hinge = Find(_root,"LidHinge");
                    _tip = Find(_piece,"SmokeSocket");
                    _sparkPoint = Find(_other,"IgnitionSocket");
                    _filter = Find(_piece,"Filter")?.GetComponent<Renderer>();
                    return _piece && _other && _hinge && _tip && _sparkPoint && _filter;
                case Item.MatchBox:
                    _piece = Find(_root,"LooseMatch");
                    _hinge = Find(_root,"SlidingDrawer");
                    _tip = Find(_piece,"FlameSocket");
                    return _piece && _hinge && _tip;
                case Item.TonicBottle:
                    _piece = Find(_root,"BottleCapPivot");
                    _tip = Find(_root,"DrinkSocket");
                    return _piece && _tip;
                default:
                    return false;
            }
        }

        private void Update()
        {
            if (!Active)
                return;
            if (_feltBounce)
                _feltBounce.intensity=.023f*Gate(Elapsed,.25f,1.02f,_endGesture,Duration);
            if (_root == null || (!_empty && !AwaitingAsh && !_root.gameObject.activeInHierarchy) || _candle == null || _piece == null || _tip == null
                || (Actor == Seat.Player ? _player == null : _opponent == null))
            {
                Cancel();
                return;
            }
            if (Time.deltaTime == 0f || (Polished && Time.timeScale == 0f))
                return;
            if (_stage!=null && Elapsed>=_endGesture)
            {
                Elapsed=Mathf.Min(Elapsed+Time.deltaTime,Duration);
                if(!_empty)
                {
                    PlaceAuthored();
                    if (Elapsed>=_endGesture+.055f) AwaitingAsh=true;
                }
                else if (Elapsed>=Duration) Cancel();
                return;
            }
            if (AwaitingAsh)
            {
                // Other human rigs retain their own clips and grip constraints. Translate the
                // still attached inventory and its contact cues together during disintegration.
                float u = Mathf.Clamp01((Elapsed - _endGesture + Time.deltaTime) / 1.26f);
                Elapsed = Mathf.Min(_endGesture + 1.26f, Elapsed + Time.deltaTime);
                Vector3 delta = new Vector3(0,-.084f,.085f) * (u * (1.76f - .76f*u));
                _root.position = _endPoint + delta;
                Main = LowerCue(_heldMain,delta,u);
                Support = LowerCue(_heldSupport,delta,u);
                Look = _heldLook * (1-u);
                return;
            }
            if (_consuming)
            {
                if (_empty)
                {
                    Elapsed=Mathf.Min(Elapsed+Time.deltaTime,Duration);
                    float t=Mathf.InverseLerp(_endGesture,Duration,Elapsed);
                    Main=Release(_heldMain,t);
                    Support=Release(_heldSupport,t);
                    Look=_heldLook*(1-Ease(t,0,1));
                    if (Elapsed>=Duration) Cancel();
                    return;
                }
                float prior=Elapsed/_gestureLength;
                Elapsed=Mathf.Min(Elapsed+Time.deltaTime,_endGesture);
                float phase=Elapsed/_gestureLength;
                if (_audio!=null) PlayAudio(prior,phase);
                Apply(phase);
                if (Elapsed>=_endGesture)
                {
                    _heldLook=Look;
                    _heldMain=Main;
                    _heldSupport=Support;
                    AwaitingAsh=_stage==null;
                    if (AwaitingAsh) _endPoint=_root.position;
                    _face?.SetItem(null);
                    if (_ember!=null) _ember.gameObject.SetActive(false);
                    if (_smoke!=null && !StagedSmoke) _smoke.Stop();
                }
                return;
            }
            float previous = SampleTime(Elapsed);
            Elapsed = Mathf.Min(Elapsed + Time.deltaTime,Duration);
            float current = SampleTime(Elapsed);
            if (_audio != null) PlayAudio(previous,current);
            Apply(current);
            if (Elapsed >= Duration)
                Cancel();
        }

        internal void Cancel()
        {
            if (!Active)
                return;
            Active = false;
            _stage=null;
            _injuries?.EndHealing();
            _injuries = null;
            _actualIgnition = null;
            _audio = null;
            _face?.SetItem(null);
            _face = null;
            if (_player != null)
                _player.EndItem(this,_handsWereVisible);
            if (_opponent != null)
                _opponent.EndItem(this);
            if (_candle != null && Current == Item.MatchBox)
                _candle.SetPreviewLight(null);
            for (int i = _rest.Count - 1; i >= 0; i--)
                if (!_empty || _rest[i].Node!=_root) _rest[i].Restore();
            AwaitingAsh=false;
            _rest.Clear();
            ClearEffect(_spark);
            ClearEffect(_ember);
            ClearEffect(_bounce);
            ClearEffect(_candleGlow);
            ClearEffect(_feltBounce);
            _feltBounce=null;
            ClearEffect(_smoke);
            if (_softSmoke) Destroy(_softSmoke);
            _softSmoke=null;
            _spark = _ember = null;
            _bounce = _candleGlow = null;
            _smoke = null;
            _opponent = null;
            _player = null;
        }

        private void OnDisable() => Cancel();

        private static void ClearEffect(Component effect)
        {
            if (effect == null)
                return;
            effect.gameObject.SetActive(false);
            Destroy(effect.gameObject);
        }

        private static Transform Find(Transform parent, string name) => parent == null ? null :
            Array.Find(parent.GetComponentsInChildren<Transform>(true),
                node => node.name == name || node.name.StartsWith(name + ".",StringComparison.Ordinal));
        private static Pose Local(Transform node) => new Pose(node.localPosition,node.localRotation);
        private static Pose World(Transform node) => new Pose(node.position,node.rotation);
        private static void Set(Transform node, Pose pose) => node.SetPositionAndRotation(pose.position,pose.rotation);
        private static void SetLocal(Transform node, Pose pose) => node.SetLocalPositionAndRotation(pose.position,pose.rotation);
        private static float Ease(float t, float start, float end) =>
            Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(start,end,t));
        private static float Gate(float t, float start, float peak, float release, float end) =>
            Ease(t,start,peak) * (1f - Ease(t,release,end));
        private static Pose Mix(Pose a, Pose b, float t, float arc = 0f) => new Pose(
            Vector3.Lerp(a.position,b.position,t) + Vector3.up * (arc * 4f * t * (1f - t)),
            Quaternion.Slerp(a.rotation,b.rotation,t));
    }
}

