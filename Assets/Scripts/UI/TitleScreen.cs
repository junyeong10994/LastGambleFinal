using System.Collections;
using LastGamble.Game;
using LastGamble.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LastGamble.UI
{
    public sealed class TitleScreen : MonoBehaviour
    {
        public const string GameSceneName = "Game";

        [SerializeField] private Button startButton;
        [SerializeField] private Button guideButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;
        [Tooltip("메뉴 버튼 묶음 (창을 열면 숨긴다)")]
        [SerializeField] private GameObject menuRoot;
        [SerializeField] private ScreenFader fader;
        [SerializeField] private GuidePanel guidePanel;
        [SerializeField] private SettingsPanel settingsPanel;

        private AudioDirector _audio;
        private bool _loading;

        private void Awake()
        {
            Time.timeScale = 1f;
            _audio = FindFirstObjectByType<AudioDirector>();
            TableMenuStyle.Controls(menuRoot);
            if(LaunchOptions.CurrentStage){
                TableMenuStyle.Control(startButton,true);
                startButton.GetComponentInChildren<Text>(true).text="게임 시작";
                guideButton.GetComponentInChildren<Text>(true).text="게임 규칙";
            }
            guidePanel?.UseCampaignGuide(true);
            startButton.onClick.AddListener(StartGame);
            quitButton.onClick.AddListener(QuitGame);
            if (guideButton != null)
            {
                guideButton.onClick.AddListener(OpenGuide);
            }

            if (settingsButton != null)
            {
                settingsButton.onClick.AddListener(OpenSettings);
            }

            if (guidePanel != null)
            {
                guidePanel.Closed += ShowMenu;
            }

            if (settingsPanel != null)
            {
                settingsPanel.Closed += ShowMenu;
            }
        }

        private IEnumerator Start()
        {
            fader.SetAlpha(1f);
            yield return fader.FadeTo(0f, 1.4f);
            if (LaunchOptions.AutoPlay)
            {
                StartGame();
            }
        }

        public void StartGame()
        {
            if (!_loading)
            {
                _loading = true;
                _audio?.PlayMenuSelect();
                _audio?.FadeOut();
                StartCoroutine(LoadGame());
            }
        }

        public void OpenGuide()
        {
            _audio?.PlayMenuSelect();
            HideMenu();
            guidePanel.Open();
        }

        public void OpenSettings()
        {
            _audio?.PlayMenuSelect();
            HideMenu();
            settingsPanel.Open();
        }

        public static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void HideMenu()
        {
            if (menuRoot != null)
            {
                menuRoot.SetActive(false);
            }
        }

        private void ShowMenu()
        {
            if (menuRoot != null)
            {
                menuRoot.SetActive(true);
            }
        }

        private IEnumerator LoadGame()
        {
            yield return fader.FadeTo(1f, 1f);
            SceneManager.LoadScene(GameSceneName);
        }
    }
}
