using System;
using System.Collections;
using System.Collections.Generic;
using LastGamble.Core;
using UnityEngine;

namespace LastGamble.Presentation
{
    public sealed partial class TableView
    {
        private const float MaterializeSeconds = .30f;
        private const float SlideSeconds = .65f;
        private const float StaggerSeconds = .40f;
        private const float ShowFaceSeconds = .18f;

        private readonly List<CardView> _sigilReturns = new List<CardView>(6);
        private Transform _sigilOrigin, _sigilReturnAnchor;
        private SigilShadowVeil _sigilVeil;
        private bool _automaticSigilCards;

        internal bool UseAutomaticSigilCards
        {
            get => _automaticSigilCards;
            set
            {
                _automaticSigilCards = value;
                if (!value || _sigilOrigin != null) return;
                Vector3 surface = layout.Community.position;
                _sigilOrigin = CreateCardAnchor("SigilCardOrigin", surface + new Vector3(-.665f, 0f, .140f), 12f);
                _sigilReturnAnchor = CreateCardAnchor("SigilCardReturns", surface + new Vector3(.620f, 0f, .048f), 83f);
            }
        }

        internal Transform SigilCardOrigin => _sigilOrigin;
        internal event Action<string> AutomaticSigilBeat;

        private Transform CreateCardAnchor(string label, Vector3 worldPosition, float yaw)
        {
            var anchor = new GameObject(label).transform;
            anchor.SetParent(layout.transform, false);
            anchor.SetPositionAndRotation(worldPosition, Quaternion.Euler(0f,yaw,0f));
            return anchor;
        }

        private readonly struct SigilDelivery
        {
            public readonly SigilCard Card;
            public readonly Seat Seat;
            public readonly int Slot;
            public readonly Vector3 Position;
            public readonly Quaternion Orientation;
            public bool Community => Slot < 0;
            public bool ShowFace => Community || Seat == Seat.Player;

            internal SigilDelivery(SigilCard card, Seat seat, int slot, Vector3 position, Quaternion orientation)
            {
                Card = card;
                Seat = seat;
                Slot = slot;
                Position = position;
                Orientation = orientation;
            }
        }

        private SigilDelivery PrivateDelivery(Seat seat,int slot,int handSize,SigilCard card)
        {
            var target = SigilSlot(seat,slot,handSize);
            return new SigilDelivery(card,seat,slot,target.position,target.rotation);
        }

        private SigilDelivery CommunityDelivery(SigilCard card) =>
            new SigilDelivery(card,Seat.Player,-1,CardView.RestPosition(layout.Community) + new Vector3(-.435f,0f,-.122f),
                layout.Community.rotation * Quaternion.Euler(0f,90f,0f));

        private CardView _extra;
        internal IEnumerator DealExtra(SigilCard card,SigilCardArt art)
        {
            var first=CommunityDelivery(card);
            yield return DeliverAutomaticCards(new[]{new SigilDelivery(card,Seat.Player,-2,
                first.Position+new Vector3(0,0,.148f),first.Orientation)},art);
        }

        private IEnumerator DeliverAutomaticCards(IReadOnlyList<SigilDelivery> deals, SigilCardArt art)
        {
            var moving = new List<CardView>(2);
            for (int i = 0; i < deals.Count; i++)
            {
                var delivery = deals[i];
                var view = SpawnSigil(delivery.Card, art);
                view.ShowFaceArtwork(false);
                view.gameObject.SetActive(false);
                view.transform.SetPositionAndRotation(CardView.RestPosition(_sigilOrigin),
                    CardView.Orientation(_sigilOrigin.rotation,false));
                if(delivery.Slot==-2) _extra=view;
                else if (delivery.Community) _sigilBoard = view;
                else _sigilRow[(int)delivery.Seat,delivery.Slot] = view;
                if (UseStock && _stock != null && VisibleStock > 0) TakeTop(view);
                else yield return MaterializeCard(view);
                moving.Add(view);
                StartCoroutine(DeliverAutomaticCard(view,delivery,moving));
                if (i + 1 < deals.Count) yield return new WaitForSeconds(UseStock ? .45f : UseSigilPropPolish && SigilAshEffect.Enabled ? .24f : StaggerSeconds);
            }
            while (moving.Count > 0) yield return null;
        }

        private IEnumerator MaterializeCard(CardView view)
        {
            AutomaticSigilBeat?.Invoke("CardMaterializing");
            if (UseSigilPropPolish && SigilAshEffect.Enabled)
            {
                view.gameObject.SetActive(true);
                DealSound();
                bool signaled = false;
                yield return SigilAshEffect.For(this).Play(view.transform,SigilAshEffect.Profile.Card,true,.43f,t =>
                {
                    if (t < .58f || signaled) return;
                    signaled = true;
                    AutomaticSigilBeat?.Invoke("CardVisibleInVeil");
                });
                yield break;
            }
            var origin = view.transform.position;
            _sigilVeil ??= SigilShadowVeil.Create(transform,UseSigilPropPolish);
            float elapsed = 0f;
            try
            {
                while (elapsed < MaterializeSeconds)
                {
                    elapsed += UnpausedCardDelta;
                    float progress = Mathf.Clamp01(elapsed / MaterializeSeconds);
                    _sigilVeil.Sample(origin,progress,false);
                    if (progress >= .47f && !view.gameObject.activeSelf)
                    {
                        view.gameObject.SetActive(true);
                        DealSound();
                        AutomaticSigilBeat?.Invoke("CardVisibleInVeil");
                    }
                    yield return null;
                }
            }
            finally
            {
                _sigilVeil.Hide();
            }
            view.gameObject.SetActive(true);
        }

        private IEnumerator DeliverAutomaticCard(CardView view, SigilDelivery delivery, List<CardView> moving)
        {
            try
            {
                AutomaticSigilBeat?.Invoke("CardSliding");
                Vector3 start = view.transform.position;
                Vector3 first = start + new Vector3(.20f, 0f, delivery.ShowFace ? .012f : .10f);
                Vector3 second = delivery.Position + new Vector3(-.16f, 0f, delivery.Community ? .045f : 0f);
                if (UseStock && LastGamble.Game.LaunchOptions.CurrentStage && delivery.Seat == Seat.Player && !delivery.Community)
                {
                    // Approach from the centre so the face-down card skirts the left inventory lane.
                    second = delivery.Position + new Vector3(-.035f,0f,.205f);
                }
                yield return SlideCard(view,delivery.Position,CardView.Orientation(delivery.Orientation,false),
                    first,second,SlideSeconds,UseStock ? .021f : .005f,() => AutomaticSigilBeat?.Invoke("CardInTransit"));
                yield return ShowDeliveredFace(view,delivery);
                AutomaticSigilBeat?.Invoke("CardArrived");
            }
            finally
            {
                moving.Remove(view);
            }
        }

        private IEnumerator ShowDeliveredFace(CardView view, SigilDelivery delivery)
        {
            Sound(a => a.PlaySigil(SigilCue.Felt,delivery.Position.x));
            if (delivery.ShowFace)
            {
                view.ShowFaceArtwork(true);
                yield return MoveAutomaticCard(view,delivery.Position,CardView.Orientation(delivery.Orientation,true),
                    ShowFaceSeconds,CardView.Width * SigilPresentation.TableCardScale * .53f);
            }
        }

        private IEnumerator ExchangeAutomaticCards(SigilReplacement? player, SigilReplacement? opponent,
            SigilCardArt art, int privateCount)
        {
            var deals = new List<SigilDelivery>(2);
            if (player.HasValue)
            {
                var swap = player.Value;
                yield return ReturnAutomaticCard(Seat.Player,swap.Slot);
                deals.Add(PrivateDelivery(Seat.Player,swap.Slot,privateCount,swap.NewCard));
            }
            if (opponent.HasValue)
            {
                var swap = opponent.Value;
                yield return ReturnAutomaticCard(Seat.Opponent,swap.Slot);
                deals.Add(PrivateDelivery(Seat.Opponent,swap.Slot,privateCount,swap.NewCard));
            }
            yield return DeliverAutomaticCards(deals,art);
        }

        private IEnumerator ReturnAutomaticCard(Seat seat, int slot)
        {
            CardView view = _sigilRow[(int)seat,slot];
            _sigilRow[(int)seat,slot] = null;
            if (view == null) yield break;

            bool player = seat == Seat.Player;
            AutomaticSigilBeat?.Invoke("CardReturning");
            if (view.IsFaceUp())
            {
                Quaternion backside = CardView.Orientation(view.transform.rotation,false);
                yield return MoveAutomaticCard(view,view.transform.position + new Vector3(.022f,0f,player ? .025f : -.025f),
                    backside,.16f,CardView.Width * SigilPresentation.TableCardScale * .53f);
            }
            view.ShowFaceArtwork(false);

            var slotPose = ReturnPose(_sigilReturns.Count);
            var first = view.transform.position + new Vector3(.13f,0f,player ? .12f : -.14f);
            var second = slotPose.position + new Vector3(-.09f,0f,player ? -.045f : .20f);
            yield return SlideCard(view,slotPose.position,slotPose.rotation,first,second,.45f,.005f);
            _sigilReturns.Add(view);
            Sound(a => a.PlaySigil(SigilCue.Discard,.27f));
            AutomaticSigilBeat?.Invoke("CardStacked");
        }

        private IEnumerator RestoreAutomaticCards(SigilReplacement? player, SigilReplacement? opponent, SigilCardArt art)
        {
            Sound(a => a.PlaySigil(SigilCue.Trade));
            if (player.HasValue) yield return RestoreAutomaticCard(Seat.Player,player.Value,art);
            if (opponent.HasValue) yield return RestoreAutomaticCard(Seat.Opponent,opponent.Value,art);
        }

        private IEnumerator RestoreAutomaticCard(Seat seat, SigilReplacement swap, SigilCardArt art)
        {
            AutomaticSigilBeat?.Invoke("CardRestoreStarted");
            int index = _sigilReturns.FindIndex(view => view != null && view.SigilId == swap.OldCard.Id);
            CardView restoring = index >= 0 ? _sigilReturns[index] : SpawnSigil(swap.OldCard,art);
            restoring.ShowFaceArtwork(false);
            if (index >= 0)
            {
                // A lower card leaves horizontally at its own height before the cards above settle.
                if (index < _sigilReturns.Count - 1)
                    yield return MoveAutomaticCard(restoring,restoring.transform.position + Vector3.left * .18f,
                        restoring.transform.rotation,.23f,0f);
                _sigilReturns.RemoveAt(index);
                SettleReturnStack();
            }
            else
            {
                restoring.transform.SetPositionAndRotation(CardView.RestPosition(_sigilReturnAnchor),
                    CardView.Orientation(_sigilReturnAnchor.rotation,false));
            }
            var delivery = PrivateDelivery(seat,swap.Slot,SigilMatch.OpeningCards,swap.OldCard);
            // Stage the returning card in a spare central lane while the outgoing card takes the right-hand lane.
            Vector3 wait = new Vector3(.405f,delivery.Position.y,seat == Seat.Player ? .144f : -.204f);
            yield return MoveAutomaticCard(restoring,wait,restoring.transform.rotation,.25f,.005f);
            yield return ReturnAutomaticCard(seat,swap.Slot);
            _sigilRow[(int)seat,swap.Slot] = restoring;
            yield return SlideCard(restoring,delivery.Position,CardView.Orientation(delivery.Orientation,false),
                wait + Vector3.left * .13f, delivery.Position + Vector3.right * .10f,.46f,.005f);
            yield return ShowDeliveredFace(restoring,delivery);
            AutomaticSigilBeat?.Invoke("CardRestored");
        }

        private const float ReturnLayer = CardView.Thickness + .00015f;

        private (Vector3 position, Quaternion rotation) ReturnPose(int level)
        {
            Vector3 seat = CardView.RestPosition(_sigilReturnAnchor,level * ReturnLayer);
            var offset = new Vector3((level % 3 - 1) * .0035f,0f, (level % 2 == 0 ? -1f : 1f) * .004f);
            var angle = _sigilReturnAnchor.rotation * Quaternion.Euler(0f,(level % 4 - 1.5f) * 2f,0f);
            return (seat + offset, CardView.Orientation(angle,false));
        }

        private void SettleReturnStack()
        {
            for (int i = 0; i < _sigilReturns.Count; i++)
            {
                var pose = ReturnPose(i);
                _sigilReturns[i].transform.SetPositionAndRotation(pose.position,pose.rotation);
            }
        }

        private IEnumerator CollectAutomaticCards()
        {
            if (UseSigilPropPolish && SigilAshEffect.Enabled)
            {
                var targets = new List<(Transform, SigilAshEffect.Profile)>(_cards.Count);
                foreach (var card in _cards)
                    if (card != null && card.gameObject.activeSelf)
                        targets.Add((card.transform,_sigilReturns.Contains(card)
                            ? SigilAshEffect.Profile.ReturnPile : SigilAshEffect.Profile.Card));
                if (_stock != null && VisibleStock>0) targets.Add((_stock.transform,SigilAshEffect.Profile.Stock));
                if (targets.Count > 0)
                {
                    AutomaticSigilBeat?.Invoke("AshCardCleanupStarted");
                    bool signaled = false;
                    yield return SigilAshEffect.For(this).Play(targets,false,.65f,t =>
                    {
                        if (t < .41f || signaled) return;
                        signaled = true;
                        AutomaticSigilBeat?.Invoke("AshCardCleanupMid");
                    },hideAtEnd:true);
                    AutomaticSigilBeat?.Invoke("AshCardCleanupEnded");
                }
                DestroyCards();
                yield break;
            }
            if (_sigilReturns.Count > 0)
            {
                _sigilVeil ??= SigilShadowVeil.Create(transform,UseSigilPropPolish);
                Vector3 position = CardView.RestPosition(_sigilReturnAnchor);
                for (float elapsed = 0f; elapsed < .22f; elapsed += UnpausedCardDelta)
                {
                    _sigilVeil.Sample(position,elapsed / .22f,true);
                    if (elapsed >= .12f)
                        foreach (var view in _sigilReturns) view.gameObject.SetActive(false);
                    yield return null;
                }
            }
            DestroyCards();
        }

        private static float UnpausedCardDelta => Time.timeScale > 0f ? Time.deltaTime : 0f;

        private static IEnumerator MoveAutomaticCard(CardView view,Vector3 target,Quaternion orientation,
            float duration,float clearance)
        {
            var from = view.transform.position;
            return SlideCard(view,target,orientation,Vector3.Lerp(from,target,1f/3f),
                Vector3.Lerp(from,target,2f/3f),duration,clearance);
        }

        private static IEnumerator SlideCard(CardView view,Vector3 target,Quaternion orientation,
            Vector3 first,Vector3 second,float duration,float clearance,Action midpoint = null)
        {
            Vector3 from = view.transform.position;
            Quaternion start = view.transform.rotation;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (Time.timeScale <= 0f)
                {
                    yield return null;
                    continue;
                }
                elapsed = Mathf.Min(duration,elapsed + UnpausedCardDelta);
                float k = elapsed / duration;
                float t = k * k * (3f - 2f * k);
                float u = 1f - t;
                Vector3 at = u*u*u*from + 3f*u*u*t*first + 3f*u*t*t*second + t*t*t*target;
                at.y = Mathf.Lerp(from.y,target.y,t) + Mathf.Sin(Mathf.PI*t) * clearance;
                view.transform.SetPositionAndRotation(at,Quaternion.Slerp(start,orientation,t));
                if (midpoint != null && k >= .46f)
                {
                    midpoint();
                    midpoint = null;
                }
                yield return null;
            }
            while (Time.timeScale <= 0f) yield return null;
            view.transform.SetPositionAndRotation(target,orientation);
        }

    }
}

