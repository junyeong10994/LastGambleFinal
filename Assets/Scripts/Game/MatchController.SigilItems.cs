using System.Collections;
using LastGamble.AI;
using LastGamble.Core;
using LastGamble.Presentation;
using LastGamble.UI;
using UnityEngine;

namespace LastGamble.Game
{
    public sealed partial class MatchController
    {
        private Environment82Preview _sigilItemRoom;
        private SigilItemDisplay _sigilItemDisplay;

        private IEnumerator SyncSigilItemDisplay(SigilMatch match)
        {
            if (!match.ItemsEnabled) yield break;
            _sigilItemRoom = FindFirstObjectByType<Environment82Preview>();
            if (_sigilItemRoom == null || !_sigilItemRoom.Applied || _sigilItemRoom.Stage == null) yield break;
            var stage = _sigilItemRoom.Stage;
            _sigilItemDisplay = stage.GetComponent<SigilItemDisplay>() ?? stage.AddComponent<SigilItemDisplay>();
            yield return _sigilItemDisplay.Sync(match,Resources.Load<SigilStageAssets>(SigilStageAssets.ResourceName),
                UseAutomaticSigilCards && UseSigilPropPolish && SigilAshEffect.Enabled,step => Step?.Invoke(step),_stageFX);
        }

        private static SigilItemChoice? ChooseSigilItem(SigilMatch match,Seat seat,SigilDiscardAI ai)
        {
            if (match.FlexibleItems && match.UsedItemThisHand(seat)) return null;
            return ai.SelectItem(match.ObserveFate(seat));
        }

        private IEnumerator PlaySigilOpeningItems(SigilMatch match,SigilUI ui,SigilCardArt art,SigilHandEvaluator evaluator,
            SigilDiscardAI opponent,SigilDiscardAI automaticPlayer)
        {
            SigilItemChoice? npc = ChooseSigilItem(match,Seat.Opponent,opponent);
            SigilItemChoice? player = null;
            if (automaticPlayer != null)
                player = ChooseSigilItem(match,Seat.Player,automaticPlayer);
            else
            {
                if (match.CanUseItem(Seat.Player,SigilItemKind.CigaretteSet) || match.CanUseItem(Seat.Player,SigilItemKind.MatchBox)
                    || match.CanUseItem(Seat.Player,SigilItemKind.TonicBottle))
                    yield return ui.WaitForStagedItem(match,art,evaluator,i => table.HighlightSigil(i,2),item => player = item);
            }
            yield return ResolveDecisionItems(match,ui,art,evaluator,player,npc,automaticPlayer == null);
            ui.SetStatus($"{match.HandNumber}판 · 공개 결정 준비");
        }

        private IEnumerator DealDecisionItems(SigilMatch match,SigilUI ui,SigilCardArt art,SigilHandEvaluator evaluator,
            SigilDiscardAI opponent,SigilDiscardAI automaticPlayer)
        {
            if (!match.FlexibleItems || !match.ItemWindowOpen) yield break;
            var npc = ChooseSigilItem(match,Seat.Opponent,opponent);
            var player = automaticPlayer == null ? null : ChooseSigilItem(match,Seat.Player,automaticPlayer);
            if (player.HasValue || npc.HasValue)
                yield return ResolveDecisionItems(match,ui,art,evaluator,player,npc,automaticPlayer == null);
        }

        private IEnumerator ResolveDecisionItems(SigilMatch match,SigilUI ui,SigilCardArt art,SigilHandEvaluator evaluator,
            SigilItemChoice? player,SigilItemChoice? npc,bool human)
        {
            bool resolved = match.TryResolveItems(player,npc);
            if (resolved)
            {
                for (int i = (int)SigilItemKind.TonicBottle; i >= (int)SigilItemKind.CigaretteSet; i--)
                {
                    var kind = (SigilItemKind)i;
                    if (player.HasValue && player.Value.Kind == kind)
                        yield return PresentSigilItem(match,Seat.Player,player.Value,ui,art,human);
                    if (npc.HasValue && npc.Value.Kind == kind)
                        yield return PresentSigilItem(match,Seat.Opponent,npc.Value,ui,art,human);
                }
            }
            if (match.FinalExchangeEnabled)
            {
                ui.UpdateCurrentHand(match,evaluator);
                if (human && player?.Kind == SigilItemKind.CigaretteSet && match.GetItemClue(Seat.Player) is SigilCard observed)
                    yield return ui.ShowObservedCard(observed,art);
            }
            else
            {
                ui.ShowItemClue(match.GetItemClue(Seat.Player));
                string ours = resolved && player.HasValue ? $"나 · {SigilUI.ItemName(player.Value.Kind)} 사용 완료" : string.Empty;
                string theirs = resolved && npc.HasValue ? $"상대 · {SigilUI.ItemName(npc.Value.Kind)} 사용 완료" : string.Empty;
                ui.ShowItemFeedback(ours + (ours.Length > 0 && theirs.Length > 0 ? "\n" : string.Empty) + theirs);
            }

        }

        private IEnumerator PresentSigilItem(SigilMatch match,Seat seat,SigilItemChoice item,SigilUI ui,SigilCardArt art,bool animate)
        {
            string label = SigilUI.ItemName(item.Kind);
            string who = seat == Seat.Player ? "나" : "상대";
            ui.SetStatus($"{who} · {label} 사용");
            Step?.Invoke($"SigilItemStarted_{seat}_{item.Kind}");
            bool healing = item.Kind == SigilItemKind.MatchBox;
            bool relit = false;
            void Relight(CandleView candle)
            {
                if (!healing || relit || table == null) return;
                relit = true;
                table.RelightSigilCandle(seat,candle);
                if (!match.Fate && table.TryGetComponent(out SigilInjuryView injuries))
                    injuries.PresentRecovery(seat,match.Candles.Get(seat));
                if (!match.Fate && seat == Seat.Opponent) opponentView.Face?.SetCandles(match.Candles.Get(seat));
                Step?.Invoke($"SigilItemRelit_{seat}");
                audioDirector?.PlaySigil(SigilCue.Recovery,seat == Seat.Player ? -.18f : .20f);
            }

            var prop = _sigilItemDisplay != null ? _sigilItemDisplay.Get(seat,item.Kind) : null;
            bool consumedOnStage=false;
            animate |= SpectatorActing;
            if (animate && CurrentStage && seat == Seat.Opponent)
                yield return opponentView.FinishGlanceBeforeItem();
            OnStage($"use {seat} {item.Kind}");
            if (animate && prop != null)
            {
                var motion = table.GetComponent<SigilItemMotion>() ?? table.gameObject.AddComponent<SigilItemMotion>();
                if (motion.TryPlay((SigilItemMotion.Item)item.Kind,seat,table,_sigilItemRoom,prop,Relight,
                    cue => audioDirector?.PlaySigil(cue,seat == Seat.Player ? -.13f : .18f), match.FlexibleItems))
                {
                    while (motion != null && motion.Active && !motion.AwaitingAsh) yield return null;
                    if (motion != null && motion.AwaitingAsh)
                    {
                        consumedOnStage=true;
                        yield return _sigilItemDisplay.Remove(seat,item.Kind,SigilAshEffect.Enabled,step => Step?.Invoke(step));
                        motion.ReleaseEmptyHands();
                        while (motion != null && motion.Active) yield return null;
                    }
                }
            }
            if (healing) Relight(null);
            bool useAsh = UseAutomaticSigilCards && UseSigilPropPolish && SigilAshEffect.Enabled;
            if (!consumedOnStage && _sigilItemDisplay != null && useAsh)
                yield return _sigilItemDisplay.Remove(seat,item.Kind,true,step => Step?.Invoke(step));
            if (item.Kind == SigilItemKind.TonicBottle && match.Fate)
            {
                table.GetComponent<SigilInjuryView>()?.PresentRecovery(seat,match.Vitality(seat));
                if(seat==Seat.Opponent) opponentView.Face?.SetCandles(match.Vitality(seat));
                audioDirector?.PlaySigil(SigilCue.Recovery,0f);
            }
            else if (item.Kind == SigilItemKind.TonicBottle)
            {
                if (match.StagedRules)
                    yield return table.ExchangeStagedCards(match.GetReplacement(seat,SigilReplacementKind.Tonic),
                        seat,art,animate && !UseAutomaticSigilCards,
                        animate && !UseAutomaticSigilCards ? opponentView.GetSigilDiscardMotion() : null,
                        animate && !UseAutomaticSigilCards && opponentView.Current != OpponentId.Reaper,
                        match.GetCards(seat).Count);
                else
                    yield return table.ReplaceSigilCard(seat,item.Slot,match.GetCards(seat)[item.Slot],art,animate);
            }
            if (!consumedOnStage && _sigilItemDisplay != null && !useAsh)
                yield return _sigilItemDisplay.Remove(seat,item.Kind,false,null);
            OnStage($"end {seat} {item.Kind} {consumedOnStage}");
            Step?.Invoke($"SigilItemCompleted_{seat}_{item.Kind}");
        }
    }
}
