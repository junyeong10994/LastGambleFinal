using System;
using System.Collections;
using System.Collections.Generic;
using LastGamble.AI;
using LastGamble.Core;
using LastGamble.Data;
using LastGamble.Presentation;
using LastGamble.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LastGamble.Game
{
    public enum GameFlowState
    {
        Starting,
        Intro,
        Match,

        Transition,
        GameOver,
        Ending,
        Finished,
    }

    public sealed partial class GameFlowManager : MonoBehaviour
    {
        public static readonly OpponentId[] Gauntlet = { OpponentId.Player2, OpponentId.Player3, OpponentId.Player4, OpponentId.Reaper };

        [SerializeField] private MatchController matchController;
        [SerializeField] private BettingUI betting;
        [SerializeField] private HUD hud;
        [SerializeField] private SubtitleUI subtitle;
        [SerializeField] private ScreenFader fader;
        [SerializeField] private ChoicePanel choicePanel;
        [SerializeField] private CameraDirector cameraDirector;
        [Tooltip("엔딩 마지막 정지 장면의 카메라 위치")]
        [SerializeField] private Transform endingAnchor;
        [SerializeField] private float endingFogDensity = 0.12f;
        [Tooltip("켜면 주인공도 AI가 대신 둔다 (테스트용)")]
        [SerializeField] private bool autoPlay;
        private readonly List<OpponentId> _defeated = new List<OpponentId>();
        private bool _auto;

        public MatchController MatchController => matchController;

        public GameFlowState State { get; private set; } = GameFlowState.Starting;

        public bool IsFinished => State == GameFlowState.Finished;

        public IReadOnlyList<OpponentId> Defeated => _defeated;

        public int Seed { get; private set; }

        public event Action<OpponentId, MatchOutcome> MatchFinished;

        public event Action<string> FlowStep;

        private IEnumerator Start()
        {
            Seed = LaunchOptions.Seed ?? Environment.TickCount;
            Debug.Log("[GameFlow] 시드 " + Seed);

            _auto = autoPlay || LaunchOptions.AutoPlay;
            SaveData.Enabled = !LaunchOptions.AutoPlay;
            if (LaunchOptions.AutoPlay)
            {
                Time.timeScale = LaunchOptions.TimeScale;
            }

            yield return RunSigilCampaign();
        }

        private IEnumerator Intro(OpponentId first, bool prototype = false, bool campaign = false)
        {
            State = GameFlowState.Intro;
            matchController.PrepareTable(first, prototype, campaign);
            if (prototype)
                Environment82Preview.ApplyDefault(this, !matchController.UseAutomaticSigilCards);
            bool awakening = campaign && matchController.CurrentStage;
            if (awakening) matchController.AwaitFirstWinner();
            hud.SetVisible(false);
            if (cameraDirector != null)
            {
                cameraDirector.PrepareWakeUp();
            }

            if (awakening) MemorySound();
            var opening = SigilStory.Script.GetAll("intro");
            foreach (string line in opening)
                yield return subtitle.Say(line, prototype ? 2.15f : 2.8f);

            if (awakening && cameraDirector != null)
            {
                StartCoroutine(fader.FadeTo(0f,.65f));
                yield return cameraDirector.RegainFocus();
            }
            else
            {
            StartCoroutine(fader.FadeTo(0f, 2.2f));
            if (cameraDirector != null)
            {
                yield return cameraDirector.WakeUp(3.4f);
            }
            else
            {
                yield return new WaitForSeconds(2.2f);
            }

            }
            FlowStep?.Invoke("IntroAwake");
            if (awakening) yield return matchController.Table.FormWax();
            if (prototype && !matchController.UseAutomaticSigilCards)
                matchController.Audio?.PlaySigil(SigilCue.DealerPresence,-.24f);

            if (prototype && SigilStory.Script.Has("wake"))
                yield return subtitle.Say(SigilStory.Script.Get("wake", string.Empty), 1.65f);
            if (awakening)
            {
                matchController.Audio?.PlaySigil(SigilCue.DealerPresence,-.18f);
                yield return Speak1921("wake",true);
            }
            hud.SetVisible(!prototype);
        }

        private IEnumerator Ending(bool campaign = false)
        {
            State = GameFlowState.Ending;
            yield return LastChoice();
        }
    }
}
