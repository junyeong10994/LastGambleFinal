using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LastGamble.UI
{
    public sealed class PauseMenu : MonoBehaviour
    {
        public const string TitleSceneName = "Title";

        [SerializeField] private GameObject root;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button titleButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private SettingsPanel settingsPanel;

        private float _previousTimeScale = 1f;

        public bool IsOpen => root != null && root.activeSelf;

        private void Awake()
        {
            resumeButton.onClick.AddListener(Close);
            titleButton.onClick.AddListener(GoToTitle);
            quitButton.onClick.AddListener(TitleScreen.QuitGame);
            if (settingsButton != null && settingsPanel != null)
            {
                settingsButton.onClick.AddListener(() =>
                {
                    root.SetActive(false);
                    settingsPanel.Open();
                });
                settingsPanel.Closed += () =>
                {
                    if (Time.timeScale == 0f)
                    {
                        root.SetActive(true);
                    }
                };
            }

            root.SetActive(false);
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private void OnApplicationFocus(bool focused)
        {
            Debug.Log($"[Pause] Focus={focused}, keyboard={Keyboard.current != null}, open={IsOpen}");
        }
#endif

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame)
            {
                return;
            }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            Debug.Log($"[Pause] Escape in game, focused={Application.isFocused}, open={IsOpen}");
#endif
            if (settingsPanel != null && settingsPanel.IsOpen)
            {
                settingsPanel.Close();
            }
            else if (IsOpen)
            {
                Close();
            }
            else
            {
                if (LastGamble.Game.LaunchOptions.CurrentStage)
                {
                    var table=FindFirstObjectByType<SigilUI>();
                    if(table && table.DismissDetails()) return;
                }
                Open();
            }
        }

        internal void StyleSigil() => TableMenuStyle.Controls(root);

        public void Open()
        {
            if (IsOpen || (settingsPanel && settingsPanel.IsOpen) || Time.timeScale<=0f)
            {
                return;
            }

            _previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            root.SetActive(true);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            Debug.Log("[Pause] Paused");
#endif
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            Time.timeScale = _previousTimeScale;
            root.SetActive(false);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            Debug.Log("[Pause] Resumed");
#endif
        }

        public static void GoToTitle()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(TitleSceneName);
        }
    }
}
