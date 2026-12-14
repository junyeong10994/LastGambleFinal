using System;
using System.Collections;
using LastGamble.AI;
using LastGamble.Core;
using LastGamble.Data;
using LastGamble.Presentation;
using LastGamble.UI;
using UnityEngine;

namespace LastGamble.Game
{
    public sealed partial class MatchController
    {
        private IEnumerator PlayStagedSigilCards(SigilMatch match,SigilHandEvaluator evaluator,
            SigilDiscardAI opponent,SigilDiscardAI automaticPlayer,SigilUI ui,SigilCardArt art,bool reactToCommunity, IEnumerator arrivals=null)
        {
            bool human = automaticPlayer == null;
            bool dealer = !UseAutomaticSigilCards && human && opponentView.Current != OpponentId.Reaper;
            bool animateHands = !UseAutomaticSigilCards && human;
            SigilOpponentDiscard otherHands = !UseAutomaticSigilCards && human
                ? opponentView.GetSigilDiscardMotion() : null;
            Action<int> highlight = i => table.HighlightSigil(i,SigilMatch.OpeningCards);
            string title = match.HandNumber + "판";
            bool first = match.HandNumber == 1;
            ui.DecisionItem = match.FlexibleItems && human
                ? item => ResolveDecisionItems(match,ui,art,evaluator,item,null,true) : null;
            ui.DecisionHighlight = slot => table.HighlightSigil(slot,match.GetCards(Seat.Player).Count);
            ui.BeginCurrentHand();
            ui.ShowItemFeedback(string.Empty);
            ui.ShowItemClue(null);
            ui.SetStatus(title + " · 두 장 배분");
            if (first && CanSpeakSigilLine) SayDealerAsync("두 장이다.",1.05f);
            if (!UseAutomaticSigilCards) audioDirector?.PlayShuffle();
            yield return table.DealSigilHands(match.GetCards(Seat.Player),match.GetCards(Seat.Opponent),
                art,dealer,false,!first,arrivals);
            ui.UpdateCurrentHand(match,evaluator);
            Step?.Invoke("SigilOpeningDealt");
            if (animateHands || (human && UseAutomaticSigilCards)) table.ShowSigilHands();

            ui.SetStatus(title + " · 카드 교체");
            if (first && CanSpeakSigilLine) SayDealerAsync("바꿀 패가 있나.",1.05f);
            int? otherSwap = opponent.ChooseExchange(match.GetCards(Seat.Opponent));
            int? playerSwap = automaticPlayer?.ChooseExchange(match.GetCards(Seat.Player));
            if (human) yield return ui.WaitForExchange(match,art,evaluator,highlight,slot => playerSwap = slot);
            match.ResolveExchange(playerSwap,otherSwap);
            yield return table.ExchangeStagedPair(match.GetReplacement(Seat.Player,SigilReplacementKind.Basic),
                match.GetReplacement(Seat.Opponent,SigilReplacementKind.Basic),art,animateHands,otherHands,dealer);
            ui.UpdateCurrentHand(match,evaluator);
            Step?.Invoke("SigilExchangeResolved");
            if (SpectatorActing) OnStage($"exchange player={playerSwap.HasValue}");

            if (match.ItemWindowOpen)
            {
                ui.SetStatus(title + " · 아이템 사용");
                yield return PlaySigilOpeningItems(match,ui,art,evaluator,opponent,automaticPlayer);
            }

            ui.SetStatus(title + " · 첫 공개 결정");
            if (first && CanSpeakSigilLine) SayDealerAsync("여기서 끝낼 텐가.",1.05f);
            bool otherReveal = ChooseStagedReveal(match,Seat.Opponent,opponent,false);
            bool playerReveal = !human && ChooseStagedReveal(match,Seat.Player,automaticPlayer,false);
            if (human) yield return ui.WaitForStagedReveal(match,art,evaluator,choice => playerReveal = choice);
            match.ResolveReveal(playerReveal,otherReveal,evaluator);
            Step?.Invoke("SigilFirstRevealResolved");
            yield return ReportRevealDecline(playerReveal,otherReveal,match,ui);

            if (match.Stage == SigilStage.CommunityDeal)
            {
                if (first && CanSpeakSigilLine) SayDealerAsync("한 장 더 주지.",1.05f);
                ui.SetStatus(title + " · 공용 카드 배분");
                match.DealCommunity();
                yield return table.DealStagedCommunity(match.Community,art,dealer);
                ui.UpdateCurrentHand(match,evaluator);
                Step?.Invoke("SigilCommunityDealt");
                if (reactToCommunity && opponentView.TryReactToCommunityCard(table.RevealedSigilCardPosition,CameraPosition()))
                    Step?.Invoke("SigilCommunityReactionStarted");

                bool otherRestore = ChooseStagedRestore(match,Seat.Opponent,opponent);
                bool playerRestore = false;
                if (match.CanRestore(Seat.Player))
                {
                    ui.SetStatus(title + " · 가면의 거래");
                    if (human) yield return ui.WaitForRestore(match,art,evaluator,choice => playerRestore = choice);
                    else playerRestore = ChooseStagedRestore(match,Seat.Player,automaticPlayer);
                }
                match.ResolveRestore(playerRestore,otherRestore);
                yield return table.RestoreStagedPair(playerRestore ? match.LatestReplacement(Seat.Player) : null,
                    otherRestore ? match.LatestReplacement(Seat.Opponent) : null,animateHands,otherHands,art);
                ui.UpdateCurrentHand(match,evaluator);
                if (otherRestore || playerRestore) Step?.Invoke("SigilRestoreResolved");

                ui.SetStatus(title + " · 두 번째 공개 결정");
                if (first && CanSpeakSigilLine) SayDealerAsync("아직 부족한가.",1.05f);
                yield return DealDecisionItems(match,ui,art,evaluator,opponent,automaticPlayer);
                otherReveal = ChooseStagedReveal(match,Seat.Opponent,opponent,playerRestore);
                playerReveal = !human && ChooseStagedReveal(match,Seat.Player,automaticPlayer,otherRestore);
                if (human) yield return ui.WaitForStagedReveal(match,art,evaluator,choice => playerReveal = choice);
                match.ResolveReveal(playerReveal,otherReveal,evaluator);
                Step?.Invoke("SigilSecondRevealResolved");
                yield return ReportRevealDecline(playerReveal,otherReveal,match,ui);

                if (match.Stage == SigilStage.FinalDeal)
                {
                    ui.SetStatus(title + " · 추가 개인 카드");
                    if (first && CanSpeakSigilLine) SayDealerAsync("이게 마지막이다.",1.05f);
                    match.DealFinalCards();
                    yield return table.DealStagedFinal(match.GetCards(Seat.Player)[2],match.GetCards(Seat.Opponent)[2],art,dealer);
                    ui.UpdateCurrentHand(match,evaluator);
                    Step?.Invoke("SigilFinalDealt");
                    if (match.FinalExchangeEnabled)
                        yield return PlayFinalSigilExchange(match,evaluator,opponent,automaticPlayer,ui,art,
                            animateHands,otherHands,dealer,playerRestore,otherRestore);
                    if(!match.IsRevealed) match.FinishFinalShowdown(evaluator);
                }
            }

            ui.DecisionItem = null;
            ui.DecisionHighlight = null;
            ui.ShowItemClue(null);
            ui.ShowItemFeedback(string.Empty);
            if (first && CanSpeakSigilLine) SayDealerAsync(SigilStory.Dealer("showdown","패를 보여라."),1.1f);
            yield return table.RevealSigilOpponent(match.GetCards(Seat.Opponent).Count);
            table.HideSigilHands();
            table.ShowSigilCombinations(match);
            ui.SetStatus($"{title} · {match.ShowdownCards}장 쇼다운");
            ui.ShowResult(match);
            Step?.Invoke("SigilShowdown" + match.ShowdownCards);
            if (SpectatorActing) OnStage($"showdown cards={match.ShowdownCards}");
        }

        private IEnumerator ReportRevealDecline(bool playerReveal, bool opponentReveal, SigilMatch match, SigilUI ui)
        {
            if (!match.FinalExchangeEnabled || !playerReveal || opponentReveal) yield break;
            Step?.Invoke("SigilOpponentDeclinedReveal");
            ui.ShowOpponentDeclinedReveal();
            if (UseAutomaticSigilCards)
                yield return opponentView.PresentRevealRefusal(CameraPosition(), step => Step?.Invoke(step));
        }

        private IEnumerator PlayFinalSigilExchange(SigilMatch match, SigilHandEvaluator evaluator,
            SigilDiscardAI opponent, SigilDiscardAI automaticPlayer, SigilUI ui, SigilCardArt art,
            bool animateHands, SigilOpponentDiscard otherHands, bool dealer, bool playerRestored, bool opponentRestored)
        {
            yield return DealDecisionItems(match,ui,art,evaluator,opponent,automaticPlayer);
            int? opponentSlot = ChooseFinalSigilExchange(match, Seat.Opponent, opponent, playerRestored);
            int? playerSlot = automaticPlayer == null ? null
                : ChooseFinalSigilExchange(match, Seat.Player, automaticPlayer, opponentRestored);
            Step?.Invoke("SigilFinalExchangeReady");
            if (automaticPlayer == null && match.CanUseFinalExchange(Seat.Player))
                yield return ui.WaitForFinalExchange(match, art, evaluator,
                    slot => table.HighlightSigil(slot, SigilMatch.FinalPrivateCards), choice => playerSlot = choice);
            match.ResolveFinalExchange(playerSlot, opponentSlot);
            Step?.Invoke("SigilFinalExchangeCommitted");
            yield return table.ExchangeStagedPair(match.GetReplacement(Seat.Player, SigilReplacementKind.Final),
                match.GetReplacement(Seat.Opponent, SigilReplacementKind.Final), art, animateHands, otherHands,
                dealer, SigilMatch.FinalPrivateCards);
            ui.UpdateCurrentHand(match, evaluator);
            // A player saving an item through the final exchange may still use it.
            // Only reconsider AI value when its own hand has actually changed.
            if (match.FlexibleItems && match.ItemWindowOpen)
            {
                var lateNpc=opponentSlot.HasValue ? ChooseSigilItem(match,Seat.Opponent,opponent) : null;
                var latePlayer=automaticPlayer!=null && playerSlot.HasValue ? ChooseSigilItem(match,Seat.Player,automaticPlayer) : null;
                if(lateNpc.HasValue || latePlayer.HasValue)
                    yield return ResolveDecisionItems(match,ui,art,evaluator,latePlayer,lateNpc,automaticPlayer==null);
            }
            Step?.Invoke("SigilFinalRevealReady");
            bool Extend(Seat seat,SigilDiscardAI ai)=>match.CanExtend(seat) && ai.SpendWax(match.ObserveFate(seat));
            bool other=Extend(Seat.Opponent,opponent);
            bool mine=automaticPlayer!=null && Extend(Seat.Player,automaticPlayer);
            if (automaticPlayer == null) yield return ui.WaitForFinalReveal(match, art, evaluator,v=>mine=v);
            if(match.Fate)
            {
                int left=match.Candles.Get(Seat.Player),right=match.Candles.Get(Seat.Opponent);
                match.ResolveExtension(mine,other,evaluator);
                mine=left>match.Candles.Get(Seat.Player);
                other=right>match.Candles.Get(Seat.Opponent);
                if(match.ExtraBoard.HasValue)
                {
                    Step?.Invoke("FateExtended");
                    ui.ExtensionNotice(mine,other);
                    if (SpectatorActing) OnStage($"wax player={mine} opponent={other}");
                    if(mine) yield return table.ExtinguishCandle(Seat.Player,true);
                    if(other) yield return table.ExtinguishCandle(Seat.Opponent,true);
                    yield return table.DealExtra(match.ExtraBoard.Value,art);
                    ui.ClearResult();
                }
            }
            Step?.Invoke("SigilFinalRevealConfirmed");
        }

        private static int? ChooseFinalSigilExchange(SigilMatch match, Seat seat, SigilDiscardAI ai, bool clueMayBeStale) =>
            ai.ChooseFinalExchange(match.GetCards(seat), match.Community, match.KnownExcludedCards(seat),
                match.Fate ? match.ObserveFate(seat).Clue : clueMayBeStale ? null : match.GetItemClue(seat), match.FinalExchangesRemaining(seat));

        private static bool ChooseStagedReveal(SigilMatch match,Seat seat,SigilDiscardAI ai,bool clueMayBeStale) =>
            ai.Offer(match.ObserveFate(seat));

        private static bool ChooseStagedRestore(SigilMatch match,Seat seat,SigilDiscardAI ai) =>
            match.CanRestore(seat) && ai.ChooseRestore(match.GetCards(seat),match.Community,
                match.LatestReplacement(seat).Value,match.KnownExcludedCards(seat),match.GetItemClue(seat));
    }
}
