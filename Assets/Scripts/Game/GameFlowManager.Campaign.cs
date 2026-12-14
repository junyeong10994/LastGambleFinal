using System.Collections;
using LastGamble.AI;
using LastGamble.Core;
using LastGamble.Data;
using LastGamble.Presentation;
using LastGamble.UI;
using UnityEngine;

namespace LastGamble.Game
{
    public sealed partial class GameFlowManager
    {

        private SigilUI PrepareSigilUI(bool automaticCards = false)
        {
            matchController.DealerSubtitlesOnly = true;
            matchController.BeginSigilAudio();
            choicePanel.StyleSigil();
            FindFirstObjectByType<PauseMenu>()?.StyleSigil();
            SigilPresentation.Apply(LaunchOptions.SigilHeight);
            if (!automaticCards)
                cameraDirector?.FrameSigilDealer(true);
            _sigilArt = new SigilCardArt();
            Canvas canvas = fader.GetComponentInParent<Canvas>();
            var ui = SigilUI.Create(canvas, fader.transform.GetSiblingIndex());
            ui.CardPickSound = () => matchController.Audio?.PlaySigil(SigilCue.CardPick);
            ui.gameObject.SetActive(false);
            fader.SetColor(Color.black);
            fader.SetAlpha(1f);
            betting.Hide();
            choicePanel.Hide();
            hud.Clear();
            return ui;
        }

        private IEnumerator RunSigilCampaign()
        {
            bool finalExchange = true;
            bool automaticCards = true;
            matchController.UseAutomaticSigilCards = true;
            matchController.UseSigilPropPolish = true;
            var ui = PrepareSigilUI(automaticCards);
            if (matchController.CurrentStage) ui.BindTableArt(_sigilArt);
            var seeds = new GameRandom(Seed ^ 0x06AFD829);
            var evaluator = new SigilHandEvaluator();
            int matchSeed = Seed;
            yield return Intro(Gauntlet[0], prototype: true, campaign: true);
            if (!automaticCards)
                yield return matchController.SayDealer(SigilStory.Dealer("rules", "패를 겨뤄라. 이긴 자가 쏜다."), 2.15f);

            for (int index = 0; index < Gauntlet.Length; index++)
            {
                var role = Gauntlet[index];
                string name = OpponentInfo.ShortName(role);
                bool boss = role == OpponentId.Reaper;

                if (index != 0)
                    yield return ResetSigilEncounter(role, entering: true);

                string welcome = boss ? SigilStory.Dealer("boss", "이제 내 차례군.")
                    : index == 0 ? SigilStory.Dealer("first", "시작하지.") : SigilStory.Dealer("next", "새 상대다.");
                ui.SetCampaignRound(index, finalExchange);
                ui.SetStatus(boss ? "최종 대결" : "대결 시작");
                ui.gameObject.SetActive(true);
                if (matchController.CurrentStage)
                {
                    ui.gameObject.SetActive(false);
                    yield return Speak1921("seat"+index,boss,!boss);
                    yield return Speak1921("echo"+index);
                }
                else if (!automaticCards || boss)
                    yield return matchController.SayDealer(welcome, 1.15f * matchController.Pace);

                // One set per opponent, including retries. Never interrupt a card choice.
                int pressure=0;
                matchController.BetweenHands194 = !boss && matchController.CurrentStage ? React : null;
                IEnumerator React(int hp,int max)
                {
                    int next=hp*10<=max*3?2:hp*10<=max*6?1:0;
                    if(next<=pressure)yield break;
                    pressure=next;
                    yield return Speak1921((next==1?"hurt":"edge")+index,false,true);
                    subtitle.PositionForSigilPlay(true);
                }
                while (true)
                {
                    PrototypeMatch = new SigilMatch(matchSeed, role);
                    ui.SetCampaignRound(index, PrototypeMatch.FinalExchangeEnabled);
                    var opponent = SigilStrategies.Create(evaluator, matchSeed, role);
                    var player = _auto ? SigilStrategies.CreatePlayer(evaluator, matchSeed) : null;
                    ui.gameObject.SetActive(true);
                    State = GameFlowState.Match;
                    FlowStep?.Invoke("SigilEncounterReady");
                    yield return matchController.PlaySigilMatch(PrototypeMatch, evaluator, opponent, player, ui, _sigilArt, true);
                    ui.gameObject.SetActive(false);

                    var outcome = PrototypeMatch.Outcome;
                    bool won = outcome == MatchOutcome.PlayerWon;
                    State = won ? GameFlowState.Transition : GameFlowState.GameOver;
                    matchController.Audio?.FinishSigilAudio(won);
                    if (won) _defeated.Add(role);
                    MatchFinished?.Invoke(role, outcome);
                    Debug.Log($"[Last Gamble 2.0] {name} · {outcome} · {PrototypeMatch.HandNumber}판");
                    matchSeed = seeds.Next(int.MaxValue);

                    if (won)
                    {
                        if (boss)
                        {
                            yield return Ending(campaign: true);
                            yield break;
                        }

                        break;
                    }

                    if (matchController.CanSpeakSigilLine)
                        yield return matchController.SayDealer(SigilStory.Dealer("loss", "여기까지다."), 1.15f);
                    int retry = 0;
                    yield return choicePanel.Show("패배", "HP가 0이 되었습니다.\n\n아직 끝난 것은 아닙니다. 마지막으로 마주한 상대에게 다시 도전할 수 있습니다.",
                        new[] { "다시 도전", "타이틀로" }, choice => retry = choice, _auto ? .25f : -1f);
                    if (retry == 1)
                    {
                        State = GameFlowState.Finished;
                        PauseMenu.GoToTitle();
                        yield break;
                    }
                    yield return ResetSigilEncounter(role, entering: false);
                }
            }
        }

        private IEnumerator ResetSigilEncounter(OpponentId role, bool entering)
        {
            State = GameFlowState.Transition;
            if (entering) FlowStep?.Invoke("SigilOpponentTransition");
            fader.SetColor(Color.black);
            bool continuous=entering && matchController.CurrentStage;
            if(continuous) yield return matchController.Sweep194();
            else yield return fader.FadeTo(1f, .6f);

            PrototypeMatch = null;
            if(matchController.CurrentStage)
                matchController.Table.GetComponent<FateStage>()?.ClearEncounter();
            subtitle.HideImmediate();
            if (role == OpponentId.Reaper)
                cameraDirector?.FrameSigilDealer(false);
            if(!continuous) cameraDirector?.ReturnToSeat();
            matchController.PrepareTable(role, prototype: true, campaign: true);
            if(continuous) yield return matchController.Arrive194();
            FlowStep?.Invoke(entering ? "SigilOpponentSeated" : "SigilRetryPrepared");
            if(!continuous) yield return fader.FadeTo(0f, .8f);
            if(matchController.CurrentStage) yield return matchController.Table.FormWax();
        }
    }
}


