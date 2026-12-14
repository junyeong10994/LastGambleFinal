using System.Linq;
using LastGamble.Core;
using UnityEngine;

namespace LastGamble.Presentation
{
    internal sealed class SigilDefeatExit
    {
        private readonly Transform _seat;
        private readonly Transform _chair;
        private readonly Transform _actor;
        private readonly Transform _harness;
        private readonly Transform _harnessParent;
        private readonly SigilInjuryView _injuries;
        private readonly Vector3 _seatPosition;
        private readonly Quaternion _seatRotation;
        private readonly Vector3 _harnessPosition;
        private readonly Quaternion _harnessRotation;
        private readonly Vector3 _harnessScale;
        private bool _restored;

        internal float Distance { get; }
        internal float RearWallDistance { get; }
        internal float RearClearance { get; }
        internal float Tension { get; private set; }
        internal float Darkness { get; private set; }
        internal bool Concealed { get; private set; }
        internal bool Completed { get; private set; }

        private SigilDefeatExit(Transform seat, Transform chair, Transform actor, Transform harness,
            float distance, float rearWallDistance, float rearClearance, SigilInjuryView injuries)
        {
            _seat = seat;
            _chair = chair;
            _actor = actor;
            _harness = harness;
            _harnessParent = harness.parent;
            _injuries = injuries;
            _seatPosition = seat.position;
            _seatRotation = seat.rotation;
            _harnessPosition = harness.localPosition;
            _harnessRotation = harness.localRotation;
            _harnessScale = harness.localScale;
            Distance = distance;
            RearWallDistance = rearWallDistance;
            RearClearance = rearClearance;
            _harness.SetParent(_seat,true);
        }

        internal static SigilDefeatExit Create(OpponentView view, Transform chair, GameObject harness, Transform room,
            SigilInjuryView injuries)
        {
            Transform actor = view.SeatedBody;
            if (view.Current is not (OpponentId.Player2 or OpponentId.Player3 or OpponentId.Player4)
                || !view.IsDefeatedPose || view.IsMoving || chair == null || actor == null || room == null
                || harness == null || !harness.activeInHierarchy || !chair.gameObject.activeInHierarchy)
                return null;

            Transform seat = view.transform;
            Vector3 back = -seat.forward;
            float rear = room.GetComponentsInChildren<BoxCollider>()
                .Where(wall => wall.enabled && wall.name.StartsWith("RearWall",System.StringComparison.Ordinal))
                .Select(wall => Vector3.Dot(wall.bounds.center - seat.position,back) - Extent(wall.bounds,back))
                .DefaultIfEmpty(0f).Min();
            float tail = seat.GetComponentsInChildren<Renderer>()
                .Where(renderer => renderer.enabled)
                .Select(renderer => Vector3.Dot(renderer.bounds.center - seat.position,back) + Extent(renderer.bounds,back))
                .DefaultIfEmpty(.45f).Max();
            float distance = Mathf.Min(3.28f,rear - tail - .33f);
            return distance < 1.4f ? null : new SigilDefeatExit(seat,chair,actor,harness.transform,distance,rear,
                rear - tail - distance,injuries);
        }

        private static float Extent(Bounds bounds, Vector3 axis)
            => Vector3.Dot(bounds.extents,new Vector3(Mathf.Abs(axis.x),Mathf.Abs(axis.y),Mathf.Abs(axis.z)));

        internal void SetTension(float weight) => Tension = weight;

        internal void SetTravel(float progress)
        {
            Darkness = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.15f,.94f,progress));
            Tension = Mathf.Lerp(.93f,.65f,progress);
            if (_injuries != null)
                _injuries.SetExitDarkness(Darkness);
        }

        internal void Conceal()
        {
            SetActive(_actor,false);
            SetActive(_chair,false);
            SetActive(_harness,false);
            Concealed = true;
        }

        internal void Complete() => Completed = true;

        internal void Restore()
        {
            if (_restored)
                return;
            _restored = true;
            Concealed = false;
            Darkness = Tension = 0f;
            if (_injuries != null)
                _injuries.SetExitDarkness(0f);
            if (_seat != null)
                _seat.SetPositionAndRotation(_seatPosition,_seatRotation);
            if (_harness != null && _harnessParent != null)
            {
                _harness.SetParent(_harnessParent,false);
                _harness.SetLocalPositionAndRotation(_harnessPosition,_harnessRotation);
                _harness.localScale = _harnessScale;
            }
            SetActive(_actor,true);
            SetActive(_chair,true);
            SetActive(_harness,true);
        }

        private static void SetActive(Transform target, bool visible)
        {
            if (target != null)
                target.gameObject.SetActive(visible);
        }
    }
}
