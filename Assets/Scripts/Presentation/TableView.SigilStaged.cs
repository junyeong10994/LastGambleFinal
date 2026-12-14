using System.Collections;
using System.Collections.Generic;
using LastGamble.Core;
using UnityEngine;

namespace LastGamble.Presentation
{
    public sealed partial class TableView
    {
        internal IEnumerator ExchangeStagedCards(SigilReplacement? swap,Seat seat,SigilCardArt art,
            bool animate,SigilOpponentDiscard motion,bool animateDealer,int count = SigilMatch.OpeningCards) =>
            ExchangeStagedPair(seat == Seat.Player ? swap : null,seat == Seat.Opponent ? swap : null,
                art,animate,motion,animateDealer,count);

        internal IEnumerator ExchangeStagedPair(SigilReplacement? player,SigilReplacement? opponent,
            SigilCardArt art,bool animate,SigilOpponentDiscard motion,bool animateDealer,
            int privateCount = SigilMatch.OpeningCards)
        {
            if (!player.HasValue && !opponent.HasValue) yield break;
            if (UseAutomaticSigilCards)
            {
                yield return ExchangeAutomaticCards(player, opponent, art, privateCount);
                yield break;
            }
            var parks = new List<IEnumerator>(2);
            if (player.HasValue) parks.Add(ParkSigil(Seat.Player,player.Value.Slot,animate));
            if (opponent.HasValue) parks.Add(ParkSigil(Seat.Opponent,opponent.Value.Slot,opponentMotion:motion));
            yield return Tween.All(this,parks);
            var pending = new List<CardView>(2);
            var dealer = animateDealer ? SigilDealer : null;
            if (dealer != null && dealer.Ready) yield return dealer.Approach(layout.Deck,true);
            if (player.HasValue)
                yield return DealSigil(Seat.Player,player.Value.Slot,privateCount,player.Value.NewCard,art,dealer,pending);
            if (opponent.HasValue)
                yield return DealSigil(Seat.Opponent,opponent.Value.Slot,privateCount,opponent.Value.NewCard,art,dealer,pending);
            if (dealer != null && dealer.Ready) yield return dealer.Retreat(true);
            while (pending.Count > 0) yield return null;
        }

        internal IEnumerator RestoreStagedPair(SigilReplacement? player,SigilReplacement? opponent,
            bool animate,SigilOpponentDiscard motion,SigilCardArt art)
        {
            if (!player.HasValue && !opponent.HasValue) yield break;
            if (UseAutomaticSigilCards)
            {
                yield return RestoreAutomaticCards(player, opponent, art);
                yield break;
            }
            Sound(a => { if (!a.PlaySigil(SigilCue.Trade)) a.PlayCard(); });
            var moves = new List<IEnumerator>(2);
            if (player.HasValue) moves.Add(RestoreStaged(Seat.Player,player.Value.Slot,animate,null));
            if (opponent.HasValue) moves.Add(RestoreStaged(Seat.Opponent,opponent.Value.Slot,false,motion));
            yield return Tween.All(this,moves);
        }

        private IEnumerator RestoreStaged(Seat seat,int index,bool animate,SigilOpponentDiscard motion)
        {
            int side = (int)seat;
            CardView returning = _sigilParked[side];
            yield return ParkSigil(seat,index,animate,motion);
            _sigilRow[side,index] = returning;
            returning.gameObject.SetActive(true);
            var slot = SigilSlot(seat,index,SigilMatch.OpeningCards);
            returning.ShowFaceArtwork(seat == Seat.Player);
            yield return returning.MoveTo(slot.position,CardView.Orientation(slot.rotation,seat == Seat.Player),.32f,.055f);
        }

        internal IEnumerator DealStagedCommunity(SigilCard card,SigilCardArt art,bool animateDealer)
        {
            if (UseAutomaticSigilCards)
            {
                yield return DeliverAutomaticCards(new[] { CommunityDelivery(card) }, art);
                yield break;
            }
            var dealer = animateDealer ? SigilDealer : null;
            if (dealer == null || !dealer.Ready)
            {
                yield return RevealSigilCommunity(card,art);
                yield break;
            }
            yield return dealer.Approach(layout.Deck,true);
            _sigilBoard = SpawnSigil(card,art);
            var slot = layout.Community;
            Vector3 position = CardView.RestPosition(slot) + new Vector3(-.435f,0f,-.122f);
            Quaternion horizontal = slot.rotation * Quaternion.Euler(0,90f,0);
            var pending = new List<CardView>(1);
            yield return MoveSigilFromDeck(_sigilBoard,position,CardView.Orientation(horizontal,false),false,dealer,pending);
            while (pending.Count > 0) yield return null;
            Sound(a => { if (!a.PlaySigil(SigilCue.Flip)) a.PlayFlip(); });
            _sigilBoard.ShowFaceArtwork(true);
            yield return Tween.All(this,_sigilBoard.Flip(true,flipTime),dealer.Retreat(true));
        }

        internal IEnumerator DealStagedFinal(SigilCard player,SigilCard opponent,SigilCardArt art,bool animateDealer)
        {
            var slides = new List<IEnumerator>(4);
            foreach (Seat seat in new[] { Seat.Player,Seat.Opponent })
            {
                for (int i = 0; i < SigilMatch.OpeningCards; i++)
                {
                    var slot = SigilSlot(seat,i,SigilMatch.FinalPrivateCards);
                    var card = _sigilRow[(int)seat,i];
                    Quaternion orientation = CardView.Orientation(slot.rotation,seat == Seat.Player);
                    slides.Add(UseAutomaticSigilCards ? MoveAutomaticCard(card,slot.position,orientation,.23f,0f)
                        : card.MoveTo(slot.position,orientation,.23f,0f));
                }
            }
            yield return Tween.All(this,slides);
            if (UseAutomaticSigilCards)
            {
                yield return DeliverAutomaticCards(new[]
                {
                    PrivateDelivery(Seat.Player, 2, SigilMatch.FinalPrivateCards, player),
                    PrivateDelivery(Seat.Opponent, 2, SigilMatch.FinalPrivateCards, opponent)
                }, art);
                yield break;
            }
            var dealer = animateDealer ? SigilDealer : null;
            var pending = new List<CardView>(2);
            if (dealer != null && dealer.Ready) yield return dealer.Approach(layout.Deck,true);
            yield return DealSigil(Seat.Player,2,3,player,art,dealer,pending);
            yield return DealSigil(Seat.Opponent,2,3,opponent,art,dealer,pending);
            if (dealer != null && dealer.Ready) yield return dealer.Retreat(true);
            while (pending.Count > 0) yield return null;
        }

    }
}
