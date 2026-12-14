using System.Collections.Generic;
using System.Linq;
using LastGamble.Core;
using LastGamble.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace LastGamble.UI
{
    public sealed partial class SigilUI
    {
        private static readonly Color OmenBlue = new Color(0.64f, 0.86f, 0.95f);
        private Text _preview;
        private Image _previewPanel;
        private Text _notice;
        private RawImage _eye;
        private IReadOnlyList<SigilCard> _previewCards;
        private SigilHandEvaluator _previewEvaluator;
        private CardSuit? _previewSuit;

        private void BuildPhaseTwo(RectTransform root)
        {
            var topRight = new Vector2(1, 1);
            var panel = Rect("DiscardGuide", root, new Vector2(0, 1), new Vector2(237, -377), new Vector2(438, 178));
            panel.pivot = new Vector2(.5f, 1f);
            _previewPanel = panel.gameObject.AddComponent<Image>();
            _previewPanel.color = SigilIllustrations.Panel;
            _previewPanel.raycastTarget = false;
            TableMenuStyle.Panel(_previewPanel);
            Vector2 top = new Vector2(.5f, 1f);
            Accent(panel, top, Vector2.zero, 438);
            _preview = Label("Options", panel, top, new Vector2(0, -24),
                new Vector2(418, 49), 22, TextAnchor.MiddleCenter);
            _visualGuide = Rect("GuideArtwork", panel, top, Vector2.zero, Vector2.zero);
            _previewDetails = LabeledButton("GuideDetails", panel, new Vector2(.5f, 0f), new Vector2(0, 18),
                new Vector2(140, 33), "상세 보기", ToggleDetails);
            panel.gameObject.SetActive(false);

            _notice = Label("OmenNotice", root, topRight, new Vector2(-352, -103), new Vector2(646, 66),
                22, TextAnchor.UpperRight);
            _notice.color = OmenBlue;
            _eye = Rect("OmenEye", root, new Vector2(0.5f, 1f), new Vector2(0, -108),
                new Vector2(80, 57)).gameObject.AddComponent<RawImage>();
            _eye.color = OmenBlue;
            _eye.raycastTarget = false;
            _eye.gameObject.SetActive(false);
        }

        public void SetOmenHand(bool active, Texture2D eye = null)
        {
            _omenActive = active;
            _status.color = active ? OmenBlue : Ink;
            _eye.texture = eye;
            _eye.gameObject.SetActive(active);
        }

        public void ShowNotice(string text) => _notice.text = text;

        private void ShowDiscardGuide(int discard) => DiscardExamples(discard);

        private static string FinalCards(SigilShowdown showdown)
        {
            var labels = new List<string>(4);
            for (int i = 0; i < showdown.Count; i++)
            {
                SigilCard original = showdown.Original(i);
                string label = (showdown.HasCommunity && i == showdown.Count - 1 ? "공용 " : "") + original.Label;
                int group = showdown.Group(i);
                if (group != 0)
                    label = "<color=" + (group == 1 ? "#efc884" : "#9ed5eb") + ">" + label + "</color>";
                labels.Add(label);
            }
            return showdown.HasCommunity
                ? string.Join("  ·  ", labels.Take(labels.Count - 1)) + "\n" + labels[labels.Count - 1]
                : string.Join("  ·  ",labels);
        }
    }
}


