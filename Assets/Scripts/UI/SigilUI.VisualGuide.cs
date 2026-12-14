using System.Collections.Generic;
using System.Linq;
using LastGamble.Core;
using LastGamble.Presentation;
using UnityEngine;

namespace LastGamble.UI
{
    public sealed partial class SigilUI
    {
        private SigilCardArt _previewArt;
        private RectTransform _visualGuide;

        private void DiscardExamples(int discard)
        {
            SigilCard[] kept = _previewCards.Where((_, index) => index != discard).ToArray();
            if (kept.Length != 3)
            {
                ShowVisualGuide("남길 카드", kept, null, false, false);
                return;
            }

            var groups = SigilDiscardGuide.Analyze(_previewEvaluator, _previewCards, discard, _previewSuit,
                _itemBoardClue, _itemRemoved);
            if (groups.Count == 0)
            {
                ShowVisualGuide("남길 카드", kept, null, false, true);
                return;
            }
            SigilRank minimum = groups.Keys.Last();
            string label = "최소 확보 · " + minimum.KoreanName();
            ShowVisualGuide(label, kept, groups, true, true, discard);
        }

        private void TradeExample(int discard)
        {
            if (_previewCards.Count != 4) return;
            SigilHandValue before = _previewEvaluator.EvaluateDiscard(_previewCards, _tradeOriginal, _tradeBoard);
            SigilHandValue after = _previewEvaluator.EvaluateDiscard(_previewCards, discard, _tradeBoard);
            var chosen = _previewCards.Where((_, index) => index != discard).Append(_tradeBoard).ToArray();
            string heading = $"현재 패  {before.RankName} · 합 {before.Sum}\n"
                + (discard != _tradeOriginal ? $"교체 후  {after.RankName} · 합 {after.Sum}" : "공용 카드를 포함한 현재 조합");
            ShowVisualGuide(heading, chosen.Select(card => after.ResolvedFace(card)).ToArray(), null, false, false);
        }

        private void ShowVisualGuide(string heading, SigilCard[] known, SortedDictionary<SigilRank,List<SigilCard>> examples,
            bool hasDetails, bool future, int discard = -1)
        {
            foreach (Transform child in _visualGuide)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }

            _preview.text = heading;
            _previewDetails.gameObject.SetActive(hasDetails);
            _previewDetails.GetComponentInChildren<UnityEngine.UI.Text>().text = _detailsOpen ? "접기" : "상세 보기";
            bool detailed = _detailsOpen && examples != null;
            int columns = 2;
            int rows = detailed ? Mathf.CeilToInt(examples.Count / (float)columns) : 0;
            _previewPanel.rectTransform.sizeDelta = new Vector2(438, rows == 0 ? 178 : 212 + rows * 83);
            SigilIllustrations.Cards(_visualGuide, _previewArt, known, new Vector2(0, -91), 62,
                !future ? known.Length - 1 : -1, future);
            if (detailed)
            {
                SigilIllustrations.Text(_visualGuide, "ExampleExplanation", "청색 테두리 · 추가 카드 예시", new Vector2(0, -166),
                    new Vector2(408, 25), 19);
                int i = 0;
                foreach (var group in examples)
                {
                    SigilCard board = group.Value[0];
                    SigilHandValue value = _previewEvaluator.EvaluateDiscard(_previewCards, discard, board);
                    SigilCard[] resolved = known.Append(board).Select(card => value.ResolvedFace(card)).ToArray();
                    float x = i % columns == 0 ? -105 : 105;
                    float y = -206 - i / columns * 83;
                    SigilIllustrations.Cards(_visualGuide, _previewArt, resolved, new Vector2(x, y), 32, 3);
                    string wild = resolved.Where((card, index) => index < known.Length ? known[index].IsReaper : board.IsReaper).Any()
                        ? " · 사신 대체" : string.Empty;
                    SigilIllustrations.Text(_visualGuide, "ExampleRank", group.Key.KoreanName() + wild,
                        new Vector2(x, y - 36), new Vector2(202, 25), 17);
                    i++;
                }
            }
            _previewPanel.gameObject.SetActive(true);
        }
    }
}
