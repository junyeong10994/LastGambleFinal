using System.Collections.Generic;
using LastGamble.Data;
using LastGamble.Game;
using UnityEngine;
using UnityEngine.UI;

namespace LastGamble.UI
{
    public sealed partial class GuidePanel : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private Text titleText;
        [SerializeField] private Text bodyText;
        [SerializeField] private Text pageText;
        [SerializeField] private GameObject[] pageIllustrations = System.Array.Empty<GameObject>();
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button closeButton;

        private readonly List<(string title, string body)> _pages = new List<(string, string)>();
        private int _page;
        private bool _campaign;

        internal void UseCampaignGuide(bool enabled)
        {
            if (_campaign == enabled) return;
            _campaign = enabled;
            Load();
        }

        public bool IsOpen => root != null && root.activeSelf;

        public int PageCount => _pages.Count;

        public event System.Action Closed;

        private void Awake()
        {
            Load();
            TableMenuStyle.Controls(root);
            previousButton.onClick.AddListener(() => ShowPage(_page - 1));
            nextButton.onClick.AddListener(() => ShowPage(_page + 1));
            closeButton.onClick.AddListener(Close);
            root.SetActive(false);
        }

        public void Open()
        {
            if (_pages.Count == 0)
            {
                Load();
            }

            root.SetActive(true);
            ShowPage(0);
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

        private void Load()
        {
            _pages.Clear();
            _lessonArt.Clear();
            const string campaignGuide = "SigilGuide194";
            StoryText story = StoryText.From(Resources.Load<TextAsset>(campaignGuide));
            for (int i = 1; i <= 30; i++)
            {
                string key = "p" + i;
                if (!story.Has(key + "_title"))
                {
                    continue;
                }

                _pages.Add((story.Get(key + "_title", string.Empty), string.Join("\n", story.GetAll(key))));
                _lessonArt.Add(story.Get(key + "_art", string.Empty));
            }

            if (_pages.Count == 0)
            {
                _pages.Add(("게임 설명", "Assets/Data/Story/Guide.txt를 찾을 수 없다."));
            }
        }

        public void ShowPage(int index)
        {
            _page = Mathf.Clamp(index, 0, _pages.Count - 1);
            titleText.text = _pages[_page].title;
            bodyText.text = _pages[_page].body.Replace("{HP}",LastGamble.Core.FateRules.PlayerHP.ToString())
                .Replace("{HEAL}",LastGamble.Core.FateRules.Heal.ToString());
            pageText.text = (_page + 1) + " / " + _pages.Count;
            for (int i = 0; i < pageIllustrations.Length; i++)
            {
                pageIllustrations[i].SetActive(!_campaign && i == _page);
            }

            if (_campaign && _page < _lessonArt.Count) ShowCampaignArt(_lessonArt[_page]);
            else RestoreGuideArt();

            previousButton.interactable = _page > 0;
            nextButton.interactable = _page < _pages.Count - 1;
        }
    }
}
