using System;
using System.Collections;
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
        private enum StagedPrompt { None, Exchange, Item, Reveal, Restore, FinalExchange, FinalReveal }

        private StagedPrompt _stagedPrompt;
        private SigilMatch _stagedMatch;
        private bool? _stageChoice;
        private bool _stagedClue;
        private Button _stagePrimary, _stageSecondary;
        private RectTransform _publicCard;
        private RawImage _publicFace;

        private void BuildStagedActions(Vector2 bottom)
        {
            _stagePrimary = LabeledButton("StageAccept",_selection,bottom,new Vector2(-118,89),new Vector2(214,48),
                string.Empty,() => ChooseStage(true));
            _stageSecondary = LabeledButton("StageDecline",_selection,bottom,new Vector2(118,89),new Vector2(214,48),
                string.Empty,() => ChooseStage(false));
            _publicCard = Rect("StagedPublicCard",_fanRow,new Vector2(.5f,.5f),new Vector2(338,-15),new Vector2(152,233));
            var edge = _publicCard.gameObject.AddComponent<Image>();
            edge.color = SigilIllustrations.Sample;
            edge.raycastTarget = false;
            _publicFace = SigilIllustrations.Image(_publicCard,"Face",null,Vector2.zero,new Vector2(144,199));
            Label("Label",_publicCard,new Vector2(.5f,0),new Vector2(0,13),new Vector2(152,25),20,
                TextAnchor.MiddleCenter).text = "공용 카드";
            _stagePrimary.gameObject.SetActive(false);
            _stageSecondary.gameObject.SetActive(false);
            _publicCard.gameObject.SetActive(false);
        }

        internal IEnumerator WaitForExchange(SigilMatch match,SigilCardArt art,SigilHandEvaluator evaluator,
            Action<int> highlight,Action<int?> done)
        {
            OpenStaged(match,art,evaluator,StagedPrompt.Exchange,"한 장을 교체하거나 패를 유지하세요.");
            _highlight = highlight;
            _confirmLabel.text = "카드 교체";
            _confirm.name = "ConfirmExchange";
            _confirm.GetComponent<RectTransform>().anchoredPosition = new Vector2(-118,89);
            _confirm.gameObject.SetActive(true);
            SetStageButton(_stageSecondary,"KeepExchange","패 유지");
            while ((!_confirmed.HasValue && !_stageChoice.HasValue) || Time.timeScale == 0f) yield return null;
            int? decision = _confirmed;
            highlight(-1);
            CloseStaged();
            done(decision);
        }

        internal IEnumerator WaitForStagedItem(SigilMatch match,SigilCardArt art,SigilHandEvaluator evaluator,
            Action<int> highlight,Action<SigilItemChoice?> done)
        {
            _openingItem = null;
            _openingItemPass = false;
            _itemPending = null;
            _beforeItemSelection = -1;
            OpenStaged(match,art,evaluator,StagedPrompt.Item,"아이템 사용 여부를 결정하세요.");
            _highlight = highlight;
            SetInventory(match,true);
            while ((!_openingItem.HasValue && !_openingItemPass) || Time.timeScale == 0f) yield return null;
            SigilItemChoice? choice = _openingItem;
            _openingItem = null;
            _openingItemPass = false;
            _itemPending = null;
            highlight(-1);
            CloseStaged();
            done(choice);
        }

        internal IEnumerator WaitForStagedReveal(SigilMatch match,SigilCardArt art,SigilHandEvaluator evaluator,Action<bool> done)
        {
            string prompt = _currentTable ? "두 사람 모두 동의하면 패를 공개합니다." : match.IsCommunityOpen ? "3장으로 겨루거나 개인 카드 한 장을 더 받습니다."
                : "개인 카드 2장으로 겨루거나 공용 카드 한 장을 받습니다.";
            OpenStaged(match,art,evaluator,StagedPrompt.Reveal,prompt);
            SetStageButton(_stagePrimary,"RevealHand","패 공개");
            SetStageButton(_stageSecondary,"ContinueHand","계속 진행");
            while ((!_stageChoice.HasValue && !_openingItem.HasValue) || Time.timeScale == 0f) yield return null;
            if (_openingItem.HasValue)
            {
                yield return ResolveInline();
                yield return WaitForStagedReveal(match,art,evaluator,done);
                yield break;
            }
            bool decision = _stageChoice.Value;
            CloseStaged();
            done(decision);
        }

        internal IEnumerator WaitForRestore(SigilMatch match,SigilCardArt art,SigilHandEvaluator evaluator,Action<bool> done)
        {
            OpenStaged(match,art,evaluator,StagedPrompt.Restore,"가장 최근에 교체한 카드를 되찾을 수 있습니다.");
            SetStageButton(_stagePrimary,"ConfirmRestore","가면의 거래");
            SetStageButton(_stageSecondary,"CancelRestore","패 유지");
            while (!_stageChoice.HasValue || Time.timeScale == 0f) yield return null;
            bool decision = _stageChoice.Value;
            CloseStaged();
            done(decision);
        }

        private void OpenStaged(SigilMatch match,SigilCardArt art,SigilHandEvaluator evaluator,StagedPrompt prompt,string label)
        {
            PrepareSelection(match.GetCards(Seat.Player),art,evaluator);
            _stagedPrompt = prompt;
            _stagedMatch = match;
            _stagedClue = true;
            _stageChoice = null;
            _tradeEditing = false;
            _tradeCancel.gameObject.SetActive(false);
            _confirm.gameObject.SetActive(false);
            _decisionTitle = label;
            if (_rankButton != null) _rankButton.interactable = true;
            if (InlineItems)
            {
                _highlight = DecisionHighlight;
                _openingItem = null;
                _itemPending = null;
                _openingItemPass = false;
                _beforeItemSelection = -1;
                SetInventory(match,true);
            }
            _prompt.text = label;
            if (match.IsCommunityOpen) _publicFace.texture = art.Face(match.Community);
            _publicCard.anchoredPosition = new Vector2(
                _currentTable && _previewCards.Count == SigilMatch.FinalPrivateCards ? 399 : 338, -15);
            if(match.Fate && match.IsCommunityOpen)
            {
                // Leave the right-hand instrument and tabletop seal clear of the enlarged fan.
                float left=_previewCards.Count==SigilMatch.FinalPrivateCards ? -399 : -317;
                _publicCard.anchoredPosition=new Vector2(left,22);
                if(prompt==StagedPrompt.Restore)_restoreCard.anchoredPosition=new Vector2(-485,22);
            }
            _publicCard.gameObject.SetActive(match.IsCommunityOpen);
            _selection.gameObject.SetActive(true);
            if (_currentTable)
            {
                _previewPanel.gameObject.SetActive(false);
                if (prompt == StagedPrompt.Restore)
                    ShowCurrentRestore(match, art);
            }
            else ShowStagedDetails();
        }

        private void CloseStaged()
        {
            CloseRanks();
            if (_rankButton != null) _rankButton.interactable = false;
            SetInventory(null,false);
            ClearSelection();
            _stagedPrompt = StagedPrompt.None;
            _stagedMatch = null;
            _stageChoice = null;
            _finalBudget.transform.parent.gameObject.SetActive(false);
            _cancelFinal.gameObject.SetActive(false);
            _restoreCard.gameObject.SetActive(false);
            _stagePrimary.gameObject.SetActive(false);
            _stageSecondary.gameObject.SetActive(false);
            _publicCard.gameObject.SetActive(false);
            _confirm.GetComponent<RectTransform>().anchoredPosition = new Vector2(0,89);
            _confirm.name = "ConfirmDiscard";
            _confirm.gameObject.SetActive(true);
        }

        private void ChooseStage(bool choice)
        {
            if (InRanks || _itemPending.HasValue || _openingItem.HasValue || !_selection.gameObject.activeSelf || _stagedPrompt == StagedPrompt.None || _stageChoice.HasValue
                || _confirmed.HasValue || Time.timeScale == 0f) return;
            if(!choice && _stagedPrompt==StagedPrompt.FinalReveal && _stagedMatch.Fate && !_stagedMatch.CanExtend(Seat.Player))return;
            _stageChoice = choice;
            _stagePrimary.interactable = _stageSecondary.interactable = _confirm.interactable = false;
        }

        private static void SetStageButton(Button button,string name,string text)
        {
            button.name = name;
            button.GetComponentInChildren<Text>().text = text;
            button.interactable = true;
            button.gameObject.SetActive(true);
        }

        private void ShowStagedDetails()
        {
            foreach (Transform child in _visualGuide)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            SigilCard? board = _stagedMatch.IsCommunityOpen ? _stagedMatch.Community : (SigilCard?)null;
            var hand = _previewCards.ToArray();
            var current = _previewEvaluator.EvaluateHand(hand,board);
            SigilCard[] known = board.HasValue ? hand.Append(board.Value).ToArray() : hand;
            _preview.text = $"현재 · {current.RankName} · 합 {current.Sum}";
            SigilIllustrations.Cards(_visualGuide,_previewArt,known,new Vector2(0,-86),58,board.HasValue ? known.Length - 1 : -1);
            var wilds = known.Where(card => card.IsReaper).Select(card => current.ResolvedFace(card).Label).ToArray();
            if (wilds.Length > 0)
                SigilIllustrations.Text(_visualGuide,"WildResolution","사신 대체 · " + string.Join(" · ",wilds),
                    new Vector2(0,-137),new Vector2(411,26),17);

            bool restore = _stagedPrompt == StagedPrompt.Restore;
            _previewDetails.gameObject.SetActive(!restore);
            _previewDetails.GetComponentInChildren<Text>().text = _detailsOpen ? "접기" : "상세 보기";
            _previewPanel.rectTransform.sizeDelta = new Vector2(438,178);
            if (restore)
            {
                var swap = _stagedMatch.LatestReplacement(Seat.Player).Value;
                hand[swap.Slot] = swap.OldCard;
                var revised = _previewEvaluator.EvaluateHand(hand,board);
                _previewPanel.rectTransform.sizeDelta = new Vector2(438,290);
                SigilIllustrations.Text(_visualGuide,"RestoreRank",$"거래 후 · {revised.RankName} · 합 {revised.Sum}",
                    new Vector2(0,-173),new Vector2(410,27),20);
                SigilIllustrations.Cards(_visualGuide,_previewArt,hand.Append(board.Value).ToArray(),
                    new Vector2(0,-232),57,swap.Slot);
            }
            else if (_detailsOpen)
            {
                bool exchange = _stagedPrompt == StagedPrompt.Exchange && _selected >= 0;
                var examples = BuildStagedExamples(hand,board,exchange);
                _previewPanel.rectTransform.sizeDelta = new Vector2(438,210 + Mathf.Ceil(examples.Count * .5f) * 74f);
                SigilIllustrations.Text(_visualGuide,"PossibleLabel",exchange ? "교체 후 가능한 예시" : "카드 추가 후 가능한 예시",
                    new Vector2(0,-161),new Vector2(407,27),19);
                int i = 0;
                foreach (var entry in examples.OrderByDescending(x => x.Key))
                {
                    float x = i % 2 == 0 ? -104f : 104f, y = -211f - (i / 2) * 74f;
                    SigilIllustrations.Cards(_visualGuide,_previewArt,entry.Value,new Vector2(x,y),30,
                        exchange ? _selected : entry.Value.Length - 1);
                    SigilIllustrations.Text(_visualGuide,"PossibleRank",entry.Key.KoreanName(),
                        new Vector2(x,y - 30),new Vector2(190,25),16);
                    i++;
                }
            }
            _previewPanel.gameObject.SetActive(true);
        }

        private Dictionary<SigilRank,SigilCard[]> BuildStagedExamples(SigilCard[] hand,SigilCard? board,bool exchange)
        {
            var result = new Dictionary<SigilRank,SigilCard[]>();
            ulong excluded = _stagedMatch.KnownExcludedCards(Seat.Player);
            foreach (var card in hand) excluded |= 1UL << card.Id;
            if (board.HasValue) excluded |= 1UL << board.Value.Id;
            if (_stagedMatch.GetItemClue(Seat.Player) is SigilCard clue)
                excluded |= 1UL << clue.Id;
            for (int id = 0; id < SigilCard.Count; id++)
            {
                if ((excluded & (1UL << id)) != 0) continue;
                var next = new SigilCard(id);
                var cards = exchange ? (SigilCard[])hand.Clone() : board.HasValue
                    ? hand.Append(board.Value).Append(next).ToArray() : hand.Append(next).ToArray();
                if (exchange) cards[_selected] = next;
                var rank = _previewEvaluator.EvaluateHand(cards).Rank;
                if (!result.ContainsKey(rank)) result.Add(rank,cards);
            }
            return result;
        }
    }
}
