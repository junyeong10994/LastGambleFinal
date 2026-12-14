using System.Collections;
using System.Collections.Generic;
using LastGamble.Core;
using UnityEngine;

namespace LastGamble.Presentation
{
    public sealed partial class TableView
    {
        private CardView _sigilBoard;
        private SigilDiscardHands _discardHands;
        private bool _discardHandsChecked;

        internal bool UseSigilPropPolish { get; private set; }

        internal void EnableSigilPropPolish()
        {
            if (UseSigilPropPolish) return;
            UseSigilPropPolish = true;
            var rest = layout.RevolverRest;
            if (rest != null)
            {
                rest.position += new Vector3(.09f,0f,0f);
                Revolver.SetRest(rest.position,rest.rotation);
            }
        }

        public void ShowSigilHands()
        {
            if (!_discardHandsChecked)
            {
                _discardHandsChecked = true;
                var stage = Resources.Load<SigilStageAssets>(SigilStageAssets.ResourceName);
                if (stage != null && stage.FirstPersonArms != null && Camera.main != null)
                    _discardHands = SigilDiscardHands.Create(stage.FirstPersonArms, this, Camera.main);
            }
            if (_discardHands != null)
                _discardHands.gameObject.SetActive(true);
        }

        internal SigilDiscardHands GetSigilPropHands()
        {
            ShowSigilHands();
            return _discardHands;
        }

        internal SigilDiscardHands GetSigilItemHands(out bool wasVisible)
        {
            wasVisible = _discardHands != null && _discardHands.gameObject.activeSelf;
            ShowSigilHands();
            return _discardHands;
        }

        internal CandleView GetSigilPreviewCandle(Seat actor)
        {
            CandleView selected = null;
            foreach (CandleView candle in _candles[(int)actor])
                if (candle != null && (selected == null
                    || (!candle.Lit && selected.Lit)
                    || (candle.Lit == selected.Lit && Mathf.Abs(candle.transform.position.x) < Mathf.Abs(selected.transform.position.x))))
                    selected = candle;
            return selected;
        }

        internal void CancelSigilItem()
        {
            if (TryGetComponent(out SigilItemMotion motion))
                motion.Cancel();
        }

        public void HideSigilHands()
        {
            if (_discardHands != null)
                _discardHands.gameObject.SetActive(false);
        }
        private Material _sigilBack;
        private readonly CardView[] _sigilParked = new CardView[2];
        private static readonly Color SigilGold = new Color(0.97f, 0.73f, 0.33f);
        private static readonly Color SigilBlue = new Color(0.51f, 0.81f, 0.96f);
        private readonly CardView[,] _sigilRow = new CardView[2, SigilMatch.PrivateCards];

        internal SigilDealerDeal SigilDealer { get; set; }

        internal IEnumerator DealSigilHands(IReadOnlyList<SigilCard> player, IReadOnlyList<SigilCard> opponent,
            SigilCardArt art, bool animate, bool pilot,bool repeat = false, IEnumerator arrivals = null)
        {
            if (UseAutomaticSigilCards)
            {
                if (UseStock) yield return AssembleStock(art,arrivals!=null);
                if (arrivals!=null) yield return arrivals;
                var deals = new List<SigilDelivery>(player.Count + opponent.Count);
                for (int slot = 0; slot < Mathf.Max(player.Count, opponent.Count); slot++)
                {
                    if (slot < player.Count) deals.Add(PrivateDelivery(Seat.Player, slot, player.Count, player[slot]));
                    if (slot < opponent.Count) deals.Add(PrivateDelivery(Seat.Opponent, slot, opponent.Count, opponent[slot]));
                }
                yield return DeliverAutomaticCards(deals, art);
                yield break;
            }

            SigilDealerDeal dealer = animate ? SigilDealer : null;
            var inFlight = new List<CardView>(1);
            if (dealer != null && dealer.Ready)
                yield return dealer.Approach(layout.Deck,repeat);
            int playerCount = Mathf.Min(player.Count,_sigilRow.GetLength(1));
            int opponentCount = Mathf.Min(opponent.Count,_sigilRow.GetLength(1));
            for (int i = 0; i < Mathf.Max(playerCount,opponentCount); i++)
            {
                if (i < playerCount)
                    yield return DealSigil(Seat.Player, i, playerCount, player[i], art, !pilot || i == 0 ? dealer : null, inFlight);
                if (i < opponentCount)
                    yield return DealSigil(Seat.Opponent, i, opponentCount, opponent[i], art, pilot ? null : dealer, inFlight);
                if (i == 0 && pilot && dealer != null && dealer.Ready)
                    yield return dealer.Retreat(repeat);
            }
            if (!pilot && dealer != null && dealer.Ready)
                yield return dealer.Retreat(repeat);
            while (inFlight.Count != 0)
                yield return null;
        }

        private IEnumerator DealSigil(Seat seat, int index, int count, SigilCard card, SigilCardArt art,
            SigilDealerDeal dealer, List<CardView> inFlight)
        {
            CardView view = SpawnSigil(card, art);
            _sigilRow[(int)seat, index] = view;
            var slot = SigilSlot(seat, index, count);
            Quaternion rotation = CardView.Orientation(slot.rotation, seat == Seat.Player);
            yield return MoveSigilFromDeck(view,slot.position,rotation,seat == Seat.Player,dealer,inFlight);
        }

        private IEnumerator MoveSigilFromDeck(CardView view,Vector3 position,Quaternion rotation,
            bool faceUp,SigilDealerDeal dealer,List<CardView> inFlight)
        {
            view.ShowFaceArtwork(false);
            if (dealer != null && dealer.Ready)
            {
                yield return dealer.HandOff(view,position);
                if (dealer != null && dealer.Ready)
                {
                    DealSound();
                    inFlight.Add(view);
                    StartCoroutine(DeliverSigil(view,position,rotation,faceUp,inFlight));
                    yield return dealer.FollowThrough();
                    yield break;
                }
            }
            DealSound();
            yield return view.MoveTo(position,rotation,cardFlightTime * .64f,.06f);
            Sound(a => a.PlaySigil(SigilCue.Felt,faceUp ? -.09f : .12f));
            if (faceUp)
                view.ShowFaceArtwork(true);
        }

        private void DealSound()
        {
            Sound(a =>
            {
                if (!a.PlaySigil(SigilCue.Deal,-.18f)) a.PlayCard();
            });
        }

        private IEnumerator DeliverSigil(CardView view, Vector3 slot, Quaternion rotation,
            bool faceUp, List<CardView> inFlight)
        {
            try
            {
                Vector3 from = view.transform.position;
                Quaternion initial = view.transform.rotation;
                if (faceUp)
                    view.ShowFaceArtwork(true);
                float time = 0f;
                while (time < SigilDealerDeal.DeliverySeconds && view != null)
                {
                    yield return null;
                    if (view == null || Time.timeScale <= 0f)
                        continue;
                    time += Time.deltaTime;
                    float progress = Mathf.Clamp01(time / SigilDealerDeal.DeliverySeconds);
                    float eased = progress * progress * (3f - 2f * progress);
                    Vector3 position = Vector3.Lerp(from, slot, eased) + Vector3.up * (Mathf.Sin(Mathf.PI * eased) * .025f);
                    view.transform.SetPositionAndRotation(position, Quaternion.Slerp(initial, rotation, eased));
                }
                if (view != null)
                {
                    view.ShowFaceArtwork(faceUp);
                    Sound(a => a.PlaySigil(SigilCue.Felt,faceUp ? -.09f : .12f));
                }
            }
            finally
            {
                inFlight.Remove(view);
            }
        }

        internal CandleView NextSigilCandleToRelight(Seat seat) =>
            _candles[(int)seat].Find(candle => candle != null && !candle.Lit);

        internal void RelightSigilCandle(Seat seat,CandleView target)
        {
            var next = NextSigilCandleToRelight(seat);
            if (next == null) return;
            if (target != next) target = next;
            target.Relight();
            Sound(a => a.PlayRelight());
            UpdateGlow();
        }

        internal IEnumerator ReplaceSigilCard(Seat seat,int index,SigilCard replacement,SigilCardArt art,bool animate)
        {
            int side = (int)seat;
            var old = _sigilRow[side,index];
            if (old != null)
            {
                old.ShowFaceArtwork(false);
                if (animate)
                    yield return old.MoveTo(layout.Deck.position,CardView.Orientation(layout.Deck.rotation,false),.18f,.04f);
                _cards.Remove(old);
                old.gameObject.SetActive(false);
                Destroy(old.gameObject);
            }
            yield return DealSigil(seat,index,SigilMatch.PrivateCards,replacement,art,null,null);
        }

        public IEnumerator DiscardSigils(int player, int opponent, bool animatePlayer = false)
            => DiscardSigils(player, opponent, animatePlayer, null);

        internal IEnumerator DiscardSigils(int player, int opponent, bool animatePlayer, SigilOpponentDiscard opponentMotion)
        {
            yield return Tween.All(this, ParkSigil(Seat.Player, player, animatePlayer),
                ParkSigil(Seat.Opponent, opponent, opponentMotion: opponentMotion));
            yield return SlideSigilRows();
        }

        private IEnumerator ExchangeSigil(Seat seat, int newDiscard)
        {
            if (newDiscard < 0)
                yield break;
            int side = (int)seat;
            CardView returning = _sigilParked[side];
            for (int index = 0; index < SigilMatch.PrivateCards; index++)
            {
                if (_sigilRow[side, index] != null)
                    continue;
                _sigilRow[side, index] = returning;
                break;
            }
            returning.gameObject.SetActive(true);
            yield return ParkSigil(seat, newDiscard);
        }

        private IEnumerator SlideSigilRows()
        {
            var slides = new List<IEnumerator>();
            foreach (Seat seat in new[] { Seat.Player, Seat.Opponent })
            {
                int kept = 0;
                for (int i = 0; i < SigilMatch.PrivateCards; i++)
                {
                    CardView view = _sigilRow[(int)seat, i];
                    if (view == null)
                        continue;
                    var slot = SigilSlot(seat, kept++, SigilMatch.PrivateCards - 1);
                    slides.Add(view.MoveTo(slot.position, CardView.Orientation(slot.rotation, seat == Seat.Player), 0.23f, 0f));
                }
            }

            yield return Tween.All(this, slides);
        }

        internal Vector3 RevealedSigilCardPosition => _sigilBoard.transform.position;

        public IEnumerator RevealSigilCommunity(SigilCard community, SigilCardArt art)
        {
            CardView board = SpawnSigil(community, art);
            _sigilBoard = board;
            Transform slot = layout.Community;
            Vector3 position = CardView.RestPosition(slot) + new Vector3(-.435f, 0f, -.122f);
            Quaternion horizontal = slot.rotation * Quaternion.Euler(0, 90f, 0);
            DealSound();
            yield return board.MoveTo(position, CardView.Orientation(horizontal, false), cardFlightTime, 0.08f);
            Sound(a => { if (!a.PlaySigil(SigilCue.Flip)) a.PlayFlip(); });
            yield return board.Flip(true, flipTime);
        }

        public IEnumerator RevealSigilOpponent(int count = SigilMatch.PrivateCards - 1)
        {
            var turns = new List<IEnumerator>();
            int kept = 0;
            for (int i = 0; i < SigilMatch.PrivateCards; i++)
            {
                CardView view = _sigilRow[(int)Seat.Opponent, i];
                if (view == null)
                    continue;
                var slot = SigilSlot(Seat.Opponent, kept++, count);
                view.ShowFaceArtwork(true);
                float lift = Mathf.Sin(revealTilt * Mathf.Deg2Rad) * CardView.Height * SigilPresentation.TableCardScale * 0.5f;
                Vector3 position = slot.position + Vector3.back * 0.06f + Vector3.up * lift;
                Quaternion rotation = Quaternion.Euler(-revealTilt, 0f, 0f);
                turns.Add(view.MoveTo(position, rotation, flipTime, 0.055f));
            }

            Sound(a => { if (!a.PlaySigil(SigilCue.Showdown)) a.PlayFlip(); });
            yield return Tween.All(this, turns);
        }

        public void ShowSigilCombinations(SigilMatch match)
        {
            int boardGroup = 0;
            foreach (Seat seat in new[] { Seat.Player, Seat.Opponent })
            {
                var showdown = new SigilShowdown(match, seat);
                int kept = 0;
                for (int i = 0; i < SigilMatch.PrivateCards; i++)
                {
                    CardView view = _sigilRow[(int)seat, i];
                    if (view == null)
                        continue;
                    int group = showdown.Group(kept++);
                    if (group != 0)
                        view.MarkCombination(Tint(group == 1 ? SigilGold : SigilBlue, 0f));
                }

                if(match.ExtraBoard.HasValue && _extra && showdown.Group(4)!=0) _extra.MarkCombination(Tint(SigilGold,0f));
                int contribution = showdown.HasCommunity ? showdown.Group(match.GetCards(seat).Count > 3 ? 3 : match.GetCards(seat).Count) : 0;
                if (boardGroup == 0)
                    boardGroup = contribution;
                else if (contribution != 0 && contribution != boardGroup)
                    boardGroup = 3;
            }

            if (boardGroup != 0)
                _sigilBoard.MarkCombination(Tint(boardGroup == 1 ? SigilGold : boardGroup == 2 ? SigilBlue : Color.white, 0f));
        }

        public void HighlightSigil(int index) => HighlightSigil(index,SigilMatch.PrivateCards);

        internal void HighlightSigil(int index,int count)
        {
            for (int i = 0; i < SigilMatch.PrivateCards; i++)
            {
                CardView view = _sigilRow[(int)Seat.Player, i];
                if (view == null)
                    continue;
                var slot = SigilSlot(Seat.Player, i, count);
                view.transform.position = slot.position + Vector3.up * (i == index ? 0.035f : 0f);
            }
        }

        private IEnumerator ParkSigil(Seat seat, int index, bool animate = false, SigilOpponentDiscard opponentMotion = null)
        {
            CardView view = _sigilRow[(int)seat, index];
            _sigilRow[(int)seat, index] = null;
            _sigilParked[(int)seat] = view;
            Vector3 discardPosition = layout.Deck.position + Vector3.right * (seat == Seat.Player ? -0.08f : 0.08f);
            if (animate && _discardHands != null && _discardHands.isActiveAndEnabled)
                yield return _discardHands.Discard(view, discardPosition, layout.Deck.rotation);
            else if (opponentMotion != null && opponentMotion.Usable)
                yield return opponentMotion.Discard(view, discardPosition, layout.Deck.rotation);
            else
                yield return view.MoveTo(discardPosition, CardView.Orientation(layout.Deck.rotation, false), 0.32f, 0.06f);
            Sound(a => a.PlaySigil(SigilCue.Discard,seat == Seat.Player ? -.13f : .17f));
            view.gameObject.SetActive(false);
        }

        private CardView SpawnSigil(SigilCard card, SigilCardArt art)
        {
            int key = Card.TotalCount + card.Id;
            if (!_faceMaterials.TryGetValue(key, out Material face))
            {
                face = CreateCardMaterial(art.Face(card), card.Label);
                face.SetColor("_BaseColor", new Color(0.64f, 0.64f, 0.64f));
                face.SetColor("_EmissionColor", new Color(0.17f, 0.17f, 0.17f));
                face.SetFloat("_Smoothness", 0.04f);
                _faceMaterials.Add(key, face);
            }

            if (_sigilBack == null && art.Back != null)
                _sigilBack = CreateCardMaterial(art.Back, "Sigil back");
            var view = CardView.CreateWithLabel(_objects, card.Label, face, _sigilBack != null ? _sigilBack : GetBackMaterial(), cardEdgeMaterial);
            view.SigilId = card.Id;
            view.transform.SetPositionAndRotation(layout.Deck.position, CardView.Orientation(layout.Deck.rotation, false));
            float scale = SigilPresentation.TableCardScale;
            view.transform.localScale = new Vector3(CardView.Height * 13f / (18f * CardView.Width) * scale, 1f, scale);
            _cards.Add(view);
            return view;
        }

        private (Vector3 position, Quaternion rotation) SigilSlot(Seat seat, int index, int count)
        {
            Transform first = layout.GetCardSlot(seat, 0);
            Transform second = layout.GetCardSlot(seat, 1);
            Vector3 center = Vector3.Lerp(first.position, second.position, 0.5f);
            float scale = SigilPresentation.TableCardScale;
            Vector3 position = center + Vector3.right * ((index - (count - 1) * 0.5f) * 0.116f * scale);
            position += Vector3.up * (CardView.Thickness * 0.5f + 0.0006f);
            if (seat == Seat.Player)
                position += Vector3.back * .055f;
            return (position, Quaternion.Euler(0f, seat == Seat.Player ? 0f : 180f, 0f));
        }
    }
}

