using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using LastGamble.Core;
using LastGamble.Data;
using LastGamble.Presentation;
using LastGamble.UI;
using UnityEngine;

namespace LastGamble.Game
{
    public sealed partial class MatchController : MonoBehaviour
    {
        [SerializeField] private TableView table;
        [SerializeField] private HUD hud;
        [SerializeField] private SubtitleUI subtitle;
        [SerializeField] private OpponentView opponentView;
        [SerializeField] private DealerView dealer;
        [SerializeField] private AudioDirector audioDirector;
        [Tooltip("맞았을 때 흔들림·쓰러짐 연출")]
        [SerializeField] private CameraDirector cameraDirector;
        [Tooltip("맞았을 때 하얗게 번쩍, 쓰러진 뒤 암전")]
        [SerializeField] private ScreenFader fader;
        [Tooltip("연출 대기 시간 배율 (작을수록 빠르다). 플레이테스트에서 너무 빠르다는 의견으로 1 → 1.6")]
        [SerializeField] private float pace = 1.6f;

        private OpponentId _opponent;
        public TableView Table => table;

        public float Pace
        {
            get => pace;
            set => pace = Mathf.Max(0.01f, value);
        }

        public OpponentId Opponent => _opponent;

        public AudioDirector Audio => audioDirector;

        public bool DealerSubtitlesOnly { get; set; }

        public IEnumerator SayDealer(string line, float hold)
        {
            if (!DealerSubtitlesOnly && audioDirector != null)
                audioDirector.PlayDealerVoice();

            return subtitle.Say(line, hold,CurrentStage);
        }

        private void SayDealerAsync(string line, float hold)
        {
            if (!DealerSubtitlesOnly && audioDirector != null)
                audioDirector.PlayDealerVoice();

            subtitle.SayAsync(line, hold,CurrentStage);
        }

        public bool IsRunning { get; private set; }


        public event Action<string> Step;

        private RuleConfig CurrentRules => RuleConfig.Default;

        public void PrepareTable(OpponentId opponent, bool prototype = false, bool campaign = false)
        {
            _sigilExitLook?.ResetDefeatExit();
            _sigilExitLook = null;
            table.CancelSigilItem();
            if (_sigilItemDisplay != null && UseAutomaticSigilCards && UseSigilPropPolish && SigilAshEffect.Enabled)
                _sigilItemDisplay.ClearAshInventory();
            table.HideSigilHands();
            if (table.TryGetComponent(out SigilInjuryView injuries))
                injuries.Clear();
            _opponent = opponent;
            MatchConfig config = MatchConfig.For(opponent, CurrentRules);
            bool useRiggedHousewife = prototype;
            if (campaign)
                opponentView.ShowSigilOpponent(opponent, useRiggedHousewife);
            else
                opponentView.Show(opponent, useRiggedHousewife);
            dealer.SetVisible(opponent != OpponentId.Reaper && !UseAutomaticSigilCards);
            table.Layout.UseReaperDeck(opponent == OpponentId.Reaper, !UseAutomaticSigilCards);
            table.UseAutomaticSigilCards = UseAutomaticSigilCards;
            if (UseSigilPropPolish) table.EnableSigilPropPolish();
            table.DestroyCards();
            if (prototype)
            {
                int starting = campaign && opponent == OpponentId.Reaper
                    ? SigilMatch.ReaperCandles : SigilMatch.InitialCandles;
                _fate=null;
                if(campaign && CurrentStage) table.SetupCandles(FateRules.Tokens,opponent==OpponentId.Reaper ? FateRules.BossTokens : FateRules.Tokens);
                else table.SetupCandles(SigilMatch.InitialCandles, starting);
                if (campaign && CurrentStage) table.ConcealWax();
                table.DestroyBullets();
            }
            else
            {
                table.SetupCandles(config.PlayerStartingCandles, config.OpponentStartingCandles);
                table.SetupBullets(config.Rules.StartingBullets, config.Rules.StartingBullets);
            }
            if (table.Revolver != null)
            {
                if (table.Revolver.TryGetComponent(out SigilSilverProp visual)) visual.ResetPresentation();
                table.Revolver.SnapToRest();
                if (campaign) AwaitFirstWinner();
            }

            table.SyncItems(null);
            ApplyAtmosphere(opponent, prototype ? SigilMatch.InitialCandles : config.PlayerStartingCandles);
            hud.Clear();
            hud.SetOpponent(OpponentInfo.DisplayName(opponent));
            hud.SetCounts(0, config.PlayerStartingCandles, config.OpponentStartingCandles, config.Rules.StartingBullets, config.Rules.StartingBullets);
        }

        private IEnumerator Hit(Seat target, float resultHoldScale = 1f, bool enhanced = false,bool softerFlash = false)
        {
            table.CancelSigilItem();
            if (target == Seat.Player)
            {
                if (!enhanced && !softerFlash)
                    StartCoroutine(WhiteFlash());
                if (cameraDirector != null && CurrentStage)
                    cameraDirector.StartImpact();
                else if (cameraDirector != null)
                    StartCoroutine(cameraDirector.Shake(enhanced ? .36f : 1.1f,enhanced ? .013f : .035f));

                if (audioDirector != null)
                {
                    audioDirector.Muffle(3.2f);
                }

                yield return new WaitForSeconds(0.35f);
                if(_fate==null) yield return table.ExtinguishCandle(Seat.Player);
                audioDirector?.SetPlayerCandles(table.GetLitCandleCount(Seat.Player));
                yield return Wait(1.2f * resultHoldScale);
            }
            else
            {
                audioDirector?.PlayOpponentHit();
                StartCoroutine(table.Flash(table.Layout.OpponentHead.position + Vector3.back * 0.2f,
                    new Color(1f,.8f,.5f),softerFlash ? .63f : 3f,softerFlash ? .15f : .35f));
                StartCoroutine(opponentView.Recoil(enhanced));
                yield return new WaitForSeconds(0.25f);
                if(_fate==null) yield return table.ExtinguishCandle(Seat.Opponent);
                audioDirector?.SetPlayerCandles(table.GetLitCandleCount(Seat.Player));
                yield return Wait(0.8f * resultHoldScale);
            }
        }

        private IEnumerator Die(Seat loser, bool lowerProp = true, bool enhanced = false,bool softerFlash = false)
        {
            table.CancelSigilItem();
            if (loser == Seat.Player)
            {
                Step?.Invoke("PlayerDown");
                hud.SetVisible(false);
                if(_fate==null) StartCoroutine(table.ExtinguishCandle(Seat.Player));
                if (audioDirector != null)
                {
                    audioDirector.SetPlayerCandles(0);
                    audioDirector.Muffle(4.5f);
                }

                if (fader != null)
                {
                    fader.SetColor(softerFlash ? new Color(.94f,.81f,.67f) : Color.white);
                    fader.SetAlpha(softerFlash ? .14f : enhanced ? .38f : .85f);
                }

                if (cameraDirector != null)
                {
                    StartCoroutine(cameraDirector.FallOnTable(0.55f));
                }

                if (fader != null)
                {
                    yield return fader.FadeTo(0f, 0.12f);
                    fader.SetColor(Color.black);
                    yield return new WaitForSeconds(0.5f);
                    yield return fader.FadeTo(1f, 0.9f);
                }
                else
                {
                    yield return new WaitForSeconds(1.5f);
                }

                yield return new WaitForSeconds(0.4f);
            }
            else
            {
                Step?.Invoke("OpponentDown");
                audioDirector?.PlayOpponentHit();
                StartCoroutine(table.Flash(table.Layout.OpponentHead.position + Vector3.back * 0.2f,
                    new Color(1f,.8f,.5f),softerFlash ? .63f : 3f,softerFlash ? .15f : .35f));
                if(_fate==null) StartCoroutine(table.ExtinguishCandle(Seat.Opponent));
                yield return opponentView.Slump(enhanced);
                audioDirector?.SetPlayerCandles(table.GetLitCandleCount(Seat.Player));
                if (lowerProp)
                    StartCoroutine(table.Revolver.Lower(0.6f));
                yield return Wait(0.6f);
            }
        }

        private IEnumerator WhiteFlash()
        {
            if (fader == null)
            {
                yield break;
            }

            fader.SetColor(Color.white);
            fader.SetAlpha(1f);
            yield return new WaitForSeconds(0.1f);
            const float duration = 1.5f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float k = Mathf.Clamp01(elapsed / duration);
                float flicker = Mathf.Sin(elapsed * 43f) > 0.25f ? 1f : 0.45f;
                fader.SetAlpha((1f - k) * (1f - k) * flicker);
                yield return null;
            }

            fader.SetAlpha(0f);
            fader.SetColor(Color.black);
        }

        private Vector3 CameraPosition()
        {
            if (cameraDirector != null)
            {
                return cameraDirector.transform.position;
            }

            Camera main = Camera.main;
            return main != null ? main.transform.position : new Vector3(0f, 1.17f, -0.98f);
        }

        private void ApplyAtmosphere(OpponentId opponent, int playerCandles)
        {
            audioDirector?.PrepareMatch(opponent, playerCandles);

            switch (opponent)
            {
                case OpponentId.Player2:
                    table.SetAtmosphere(1f, HousewifeLamp);
                    break;
                case OpponentId.Player3:
                    table.SetAtmosphere(0.9f, new Color(1f, 0.77f, 0.57f));
                    break;
                case OpponentId.Player4:
                    table.SetAtmosphere(0.8f, new Color(1f, 0.72f, 0.54f));
                    break;
                default:
                    table.SetAtmosphere(0.7f, new Color(1f, 0.58f, 0.48f));
                    break;
            }
        }

        private WaitForSeconds Wait(float seconds)
        {
            return new WaitForSeconds(seconds * pace);
        }
    }
}
