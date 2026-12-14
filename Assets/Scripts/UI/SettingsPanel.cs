using LastGamble.Data;
using LastGamble.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace LastGamble.UI
{
    public sealed class SettingsPanel : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Text masterValue;
        [SerializeField] private Text musicValue;
        [SerializeField] private Text sfxValue;
        [SerializeField] private Button closeButton;
        [Tooltip("효과음 크기를 들려줄 소리 (없으면 생략)")]
        [SerializeField] private AudioDirector audioDirector;

        private bool _syncing;
        private float _lastPreview;

        public bool IsOpen => root != null && root.activeSelf;

        public event System.Action Closed;

        private void Awake()
        {
            masterSlider.onValueChanged.AddListener(value => OnChanged(() => SoundSettings.Master = value));
            musicSlider.onValueChanged.AddListener(value => OnChanged(() => SoundSettings.Music = value));
            sfxSlider.onValueChanged.AddListener(value =>
            {
                OnChanged(() => SoundSettings.Sfx = value);
                if (audioDirector != null && !_syncing && Time.unscaledTime - _lastPreview > 0.15f)
                {
                    _lastPreview = Time.unscaledTime;
                    audioDirector.PlayPreview();
                }
            });
            closeButton.onClick.AddListener(Close);
            TableMenuStyle.Settings(root,masterSlider,musicSlider,sfxSlider);
            foreach (string hint in new[] { "MusicHint", "SfxHint" })
            {
                var label = root.transform.Find(hint);
                if (label != null) label.gameObject.SetActive(false);
            }
            MoveAudioRow("Music", 32f);
            MoveAudioRow("Sfx", -56f);
            if (closeButton.transform is RectTransform close)
                close.anchoredPosition = new Vector2(close.anchoredPosition.x, -220f);
            root.SetActive(false);
        }

        private void MoveAudioRow(string key, float y)
        {
            foreach (string suffix in new[] { "Label", "Slider", "Value" })
                if (root.transform.Find(key + suffix) is RectTransform row)
                    row.anchoredPosition = new Vector2(row.anchoredPosition.x, y);
        }

        public void Open()
        {
            _syncing = true;
            masterSlider.value = SoundSettings.Master;
            musicSlider.value = SoundSettings.Music;
            sfxSlider.value = SoundSettings.Sfx;
            _syncing = false;
            RefreshLabels();
            root.SetActive(true);
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            root.SetActive(false);
            Closed?.Invoke();
        }

        private void OnChanged(System.Action apply)
        {
            if (_syncing)
            {
                return;
            }

            apply();
            RefreshLabels();
        }

        private void RefreshLabels()
        {
            masterValue.text = Percent(SoundSettings.Master);
            musicValue.text = Percent(SoundSettings.Music);
            sfxValue.text = Percent(SoundSettings.Sfx);
        }

        private static string Percent(float value)
        {
            return Mathf.RoundToInt(value * 100f) + "%";
        }
    }
}
