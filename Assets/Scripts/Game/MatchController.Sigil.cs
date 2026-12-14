using LastGamble.Data;
using System.Collections;
using System.Collections.Generic;
using LastGamble.AI;
using LastGamble.Core;
using LastGamble.Presentation;
using LastGamble.UI;
using UnityEngine;

namespace LastGamble.Game
{
    public sealed partial class MatchController
    {
        private static readonly Color HousewifeLamp = new Color(1f, 0.82f, 0.62f);
        private Environment82Preview.Environment83Look _sigilExitLook;

        internal bool UseAutomaticSigilCards { get; set; }
        internal bool UseSigilPropPolish { get; set; }
        internal bool CurrentStage => UseAutomaticSigilCards && UseSigilPropPolish && LaunchOptions.CurrentStage;

        internal void AwaitFirstWinner()
        {
            if (!CurrentStage || table.Revolver == null) return;
            if (table.Revolver.TryGetComponent(out SigilSilverProp prop)) prop.AwaitFirstWinner();
            else table.Revolver.gameObject.SetActive(false);
        }

        private IEnumerator FirstWinner(SigilMatch match, SigilUI ui)
        {
            yield return Wait(.88f);
            Step?.Invoke("SigilFirstWinner");
            table.Revolver.gameObject.SetActive(true);
            if (table.Revolver.TryGetComponent(out SigilSilverProp prop)) yield return prop.PresentFirstWinner();
            ui.SetAmmo(match.LiveRemaining,match.BlankRemaining);
            ui.ShowAmmo(true);
            Step?.Invoke("SigilPropArrived");
            yield return subtitle.Say("승자의 차례다. 방아쇠를 당겨라.",1.85f,true);
        }

        internal bool CanSpeakSigilLine => !UseAutomaticSigilCards || _opponent == OpponentId.Reaper;

        internal void BeginSigilAudio() => audioDirector?.BeginSigilAudio(table);

        private SigilMatch _fate;
        private FateStage _stageFX;
        private bool _invoke;
        public IEnumerator PlaySigilMatch(SigilMatch match, SigilHandEvaluator evaluator,
            SigilDiscardAI opponent, SigilDiscardAI automaticPlayer, SigilUI ui, SigilCardArt art, bool reactToCommunity = true)
        {
            IsRunning = true;
            _fate=match.Fate ? match : null;
            ui.BindFate(_fate);
            _stageFX=table.GetComponent<FateStage>();
            if(match.Fate)
            {
                if(!_stageFX) _stageFX=table.gameObject.AddComponent<FateStage>();
                _stageFX.Bind(table,match);
                Step?.Invoke("MonitorForming");
                yield return _stageFX.Assemble();
                Step?.Invoke("MonitorReady");
            }
            subtitle.PositionForSigilPlay(true);
            audioDirector?.SetSigilOpponent(opponentView.Current ?? _opponent);
            opponentView.Face?.SetCandles(match.Vitality(Seat.Opponent));
            {
                var injuries = table.GetComponent<SigilInjuryView>() ?? table.gameObject.AddComponent<SigilInjuryView>();
                injuries.Begin(table,opponentView,match.Candles,match.Fate);
            }
            IEnumerator arrivals=null;
            if (CurrentStage && match.StagedRules)
                arrivals=SyncSigilItemDisplay(match);
            else yield return SyncSigilItemDisplay(match);
            int ordinaryShots = 0;
            _reloadPresented=false;
            if (CurrentStage)
            {
                match.Reload();
                ui.ShowAmmo(false);
                Step?.Invoke("SigilReloaded");
            }
            else yield return ReloadSigil(match, ui);
            while (match.Outcome == MatchOutcome.InProgress)
            {
                if (match.NeedsReload)
                    yield return ReloadSigil(match, ui);

                ui.ClearResult();
                match.Deal();
                yield return PlayStagedSigilCards(match,evaluator,opponent,automaticPlayer,ui,art,reactToCommunity,arrivals);
                arrivals=null;
                if (match.ShotPending)
                {
                    if (CurrentStage && ordinaryShots == 0) yield return FirstWinner(match,ui);
                    _invoke=false;
                    var side=match.Winner.Value;
                    if(match.CanInvoke(side) && (side!=Seat.Player || automaticPlayer!=null))
                        _invoke=(side==Seat.Player ? automaticPlayer : opponent).SpendGift(match.GetValue(side).Sum,match.ObserveFate(side));
                    yield return FireSigil(match, match.Winner.Value, ui, automaticPlayer == null, ordinaryShots++ == 0);
                }
                else
                    yield return Wait(SigilFinish.Enabled && match.HandNumber > 1 ? 1.05f : 1.5f);

                yield return table.CollectCards(SigilFinish.Enabled && match.HandNumber > 1 ? .84f : 1f);
                if(match.Fate && match.Outcome==MatchOutcome.InProgress && BetweenHands194!=null)
                    yield return BetweenHands194(match.HP(Seat.Opponent),match.MaxHP(Seat.Opponent));
            }

            opponentView.CancelCommunityReaction();
            yield return PresentDefeatExit(match,ui);
            subtitle.PositionForSigilPlay(false);
            IsRunning = false;
        }

        internal System.Func<int,int,IEnumerator> BetweenHands194;
        internal IEnumerator Sweep194()
        {
            var targets=new System.Collections.Generic.List<(Transform,SigilAshEffect.Profile)>();
            if(_sigilItemDisplay)_sigilItemDisplay.Depart194(targets);
            var stage=table.GetComponent<FateStage>();
            if(stage)stage.Depart194(targets);
            yield return table.CloseWax(targets);
        }
        internal IEnumerator DismissReaper()
        {
            if(CurrentStage && opponentView.Current==OpponentId.Reaper)
                yield return opponentView.AshenPassage(false);
        }

        internal IEnumerator Arrive194()
        {
            if(opponentView.Current==OpponentId.Reaper)
            {
                yield return opponentView.AshenPassage(true);
                yield break;
            }
            audioDirector?.SigilExit("SigilChairScrapeCue");
            yield return opponentView.EmergeFromDarkness(2.28f,true);
        }

        private IEnumerator PresentDefeatExit(SigilMatch match, SigilUI ui)
        {
            if (opponentView.Current == OpponentId.Reaper || _sigilExitLook != null || match.Outcome != MatchOutcome.PlayerWon
                || !match.Fate && (match.Candles.Get(Seat.Opponent) != 0 || table.GetLitCandleCount(Seat.Opponent) != 0)
                || !opponentView.IsDefeatedPose || table.Revolver == null || !table.Revolver.IsAtRest
                || (table.Revolver.TryGetComponent(out SigilPropInteraction hands)
                    && hands.Current != SigilPropInteraction.Beat.Idle))
                yield break;

            var room = FindFirstObjectByType<Environment82Preview>();
            if (room == null || !room.Applied || room.Opponent != opponentView || room.Look83 == null)
                yield break;
            var exit = room.Look83.TryBeginDefeatExit();
            if (exit == null)
                yield break;

            _sigilExitLook = room.Look83;
            table.CancelSigilItem();
            ui.ClearResult();
            yield return opponentView.DragAway(exit,step =>
            {
                if (CanSpeakSigilLine && step == "SigilDefeatExitComplete") SayDealerAsync(SigilStory.Dealer("exit", "다음."), 1.1f);
                Step?.Invoke(step);
                audioDirector?.SigilExit(step);
            });
        }

        private bool _reloadPresented;
        private void ReloadAudio(SigilSilverProp.Phase phase)
        {
            Step?.Invoke("SigilReloadVeil" + phase);
            if (phase == SigilSilverProp.Phase.Disappear) audioDirector?.PlayCylinderSpin();
            else audioDirector?.PlayBulletLoad();
        }

        private IEnumerator ReloadSigil(SigilMatch match, SigilUI ui)
        {
            ui.ClearResult();
            ui.SetStatus(UseSigilPropPolish ? "재장전" : "사신이 새 탄을 준비합니다");
            ui.SetAmmo(0, 0);
            table.DipLamp(0.42f);
            if (_reloadPresented) _reloadPresented=false;
            else if (UseSigilPropPolish && table.Revolver.TryGetComponent(out SigilSilverProp visual))
                yield return visual.PresentReload(ReloadAudio);
            else
            {
                if (!UseSigilPropPolish && CanSpeakSigilLine)
                    SayDealerAsync(match.StagedRules ? "다시 시작하지." : SigilStory.Dealer("reload", "다시 장전하지."), 1.25f);
                for (int i = 0; i < 3; i++)
                {
                    audioDirector?.PlayBulletLoad();
                    yield return new WaitForSeconds(0.22f);
                }
                audioDirector?.PlayCylinderSpin();
                yield return table.Revolver.Spin(0.62f, 0);
            }
            match.Reload();
            ui.SetAmmo(match.LiveRemaining, match.BlankRemaining);
            Step?.Invoke("SigilReloaded");
        }

        // A real-time spectator sees the same takes as a mouse player.
        private bool SpectatorActing => CurrentStage && LaunchOptions.AutoPlay && Mathf.Approximately(LaunchOptions.TimeScale,1f);
        private void OnStage(string cue)
        {
            if(SpectatorActing) Debug.Log($"[Stage] {Time.realtimeSinceStartup:F3} {opponentView.Current} {cue}");
        }

        private IEnumerator FireSigil(SigilMatch match, Seat shooter, SigilUI ui, bool human, bool first)
        {
            bool player = shooter == Seat.Player;
            bool lastCandle = !match.Fate && match.Candles.Get(shooter.Other()) == 1;
            bool perform=human || SpectatorActing;
            bool staged = perform && SigilFinish.Enabled;
            var timing = staged
                ? (aim: 1.43f, cock: .26f, ready: lastCandle ? .83f : .65f, auto: .34f, blank: .26f, lower: .97f, hit: .62f)
                : (aim: .50f, cock: .15f, ready: lastCandle ? .43f : .22f, auto: .46f, blank: .40f, lower: .34f, hit: .65f);

            string turn = player ? "발사권 획득" : "상대가 발사권을 얻었습니다";
            ui.SetStatus(lastCandle ? "마지막 촛불 · " + turn : turn);
            if (!CurrentStage && first && CanSpeakSigilLine)
                SayDealerAsync(SigilStory.Dealer("turn", "승자의 차례다."), 1.25f);
            if (player && human)
                yield return ui.WaitForFire(match,v=>_invoke=v);
            else
                yield return Wait(timing.auto);

            OnStage($"result {shooter} special={_invoke}");
            if (!player) yield return opponentView.ReleaseFold();
            if(match.Fate && _invoke)
            {
                ui.AnnounceGift(player);
                _stageFX.Black();
                yield return Wait(.65f);
            }
            opponentView.CancelCommunityReaction();
            table.CancelSigilItem();
            RevolverView weapon = table.Revolver;
            Vector3 from = player ? table.Layout.PlayerAim.position : table.Layout.OpponentAim.position;
            Vector3 target = player ? table.Layout.OpponentHead.position : CameraPosition() + new Vector3(0.2f, -0.05f, 0f);
            SigilPropInteraction visual = perform
                ? SigilPropInteraction.Begin(weapon,table,opponentView,shooter,audioDirector) : null;
            try
            {
                if (visual != null)
                    yield return visual.Raise(from,target,timing.aim);
                else
                {
                    audioDirector?.PlaySigil(SigilCue.PickUp,player ? -.10f : .14f);
                    yield return weapon.RaiseAndAim(from,target,timing.aim,player ? 1f : 1.6f);
                }
                yield return ResolveSigilShot(match,shooter,ui,weapon,visual,timing.cock,timing.ready,
                    timing.blank,timing.lower,timing.hit,lastCandle);
            }
            finally
            {
                if (visual != null)
                    visual.End();
                if(match.Fate && _stageFX) _stageFX.Restore();
                if(cameraDirector) cameraDirector.ImpactGain=1f;
            }
        }

        private IEnumerator ResolveSigilShot(SigilMatch match, Seat shooter, SigilUI ui, RevolverView weapon,
            SigilPropInteraction visual, float cock, float ready, float blank, float lower, float hit, bool lastCandle)
        {
            bool player = shooter == Seat.Player;
            audioDirector?.PlayHammer();
            yield return weapon.Cock(cock);
            table.DipLamp(lastCandle ? 0.30f : 0.12f);
            if (lastCandle)
                StartCoroutine(table.Flash(table.Layout.GetCandleRow(shooter.Other()).position + Vector3.up * 0.13f,
                    HousewifeLamp, 0.40f, 0.45f));
            if(CurrentStage && visual!=null) visual.PrepareDetail(ready*pace);
            yield return Wait(ready);

            SharedShot shot = match.Fire(shooter,_invoke);
            if(match.Fate)
            {
                ui.FateResult(shooter);
                if(shot.IsLive) _stageFX.Pulse();
                if(cameraDirector) cameraDirector.ImpactGain=shot.IsLive ? (_invoke?1.32f:1f+.065f*match.CurseStage) : 1f;
            }
            if (CurrentStage && visual!=null && visual.AshReady)
            {
                visual.ResultDetail(shot.IsLive);
                bool ending=match.Outcome!=MatchOutcome.InProgress;
                _reloadPresented=!ending && match.NeedsReload;
                visual.ConfigureReturn(ending,_reloadPresented ? ReloadAudio : null);
            }
            Step?.Invoke("SigilFired");
            OnStage($"impact {shooter} damage={shot.IsLive}");
            ui.SetAmmo(match.LiveRemaining, match.BlankRemaining);
            if (shot.IsLive)
            {
                if (!match.Fate && match.Candles.Get(shot.Target) == 1 && CanSpeakSigilLine)
                    SayDealerAsync(SigilStory.Dealer("last", "하나 남았군."), 1.25f);
                opponentView.Face?.SetCandles(match.Vitality(Seat.Opponent));
                if(!match.Fate) ui.SetStatus(player ? "실탄 — 상대 촛불 1개 소멸" : "실탄 — 내 촛불 1개 소멸");
                audioDirector?.PlayGunshot();
                bool finishing = match.Outcome != MatchOutcome.InProgress;
                audioDirector?.PlaySigil(SigilCue.Recoil);
                audioDirector?.SigilReaction(shot.Target,true,finishing);
                bool enhanced = table.TryGetComponent(out SigilInjuryView injuries)
                    && injuries.PresentLiveImpact(shot.Target,match.Vitality(shot.Target));
                if (enhanced && finishing)
                    Step?.Invoke("SigilDefeatVoiceCue");
                bool softerFlash = SigilFinish.Enabled;
                Coroutine recoil = StartCoroutine(SigilShotEffect(weapon,shot,visual,lower,softerFlash));
                if (finishing && match.Fate && player && opponentView.Current==OpponentId.Reaper)
                {
                    // Outcome was committed by Fire. Keep the seated idle for the farewell.
                    Step?.Invoke("OpponentDown");
                    yield return Wait(.6f);
                }
                else if (!finishing)
                    yield return Hit(shot.Target,hit,enhanced,softerFlash);
                else
                    yield return Die(shot.Target,visual == null && shot.Target != Seat.Opponent,enhanced,softerFlash);
                yield return recoil;
                if (finishing && visual == null && shot.Target == Seat.Opponent)
                {
                    yield return weapon.Lower(lower);
                    audioDirector?.PlaySigil(SigilCue.Lower);
                }
                audioDirector?.SetPlayerCandles(match.Vitality(Seat.Player));
            }
            else
            {
                ui.SetStatus("공포탄 — 피해 없음");
                audioDirector?.PlayDryFire();
                audioDirector?.SigilReaction(shot.Target,false);
                if (shot.Target == Seat.Opponent)
                    opponentView.StartBlankFlinch();
                yield return weapon.Fire(false, shot.Chamber);
                yield return Wait(blank);
            }

            table.SyncCandles(match.Candles);
            if (match.Outcome == MatchOutcome.InProgress && (!shot.IsLive || visual == null))
            {
                if (visual != null)
                    yield return visual.Return(lower);
                else
                {
                    yield return weapon.Lower(lower);
                    audioDirector?.PlaySigil(SigilCue.Lower);
                }
            }
        }

        private static IEnumerator SigilShotEffect(RevolverView weapon, SharedShot shot, SigilPropInteraction visual, float lower,bool softerFlash)
        {
            yield return weapon.Fire(true,shot.Chamber,softerFlash);
            if (visual != null)
                yield return visual.Return(lower);
        }
    }
}

