using System;
using System.Collections;
using System.Collections.Generic;
using LastGamble.Core;
using LastGamble.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace LastGamble.UI
{
    public sealed partial class SigilUI : MonoBehaviour
    {
        private static readonly Color Ink = new Color(0.95f, 0.89f, 0.78f);
        private static readonly Color Gold = new Color(0.99f, 0.75f, 0.39f);
        private static readonly Color Backplate = new Color(0.07f, 0.052f, 0.043f, 0.94f);

        private Text _count;
        private Text _status;
        private Text _result;
        private Text _otherResult;
        private Text _verdict;
        private Text _playerRank;
        private Text _opponentRank;
        private Text _playerSum;
        private Text _opponentSum;
        private Text _prompt;
        private Text _confirmLabel;
        private RectTransform _leftResult;
        private RectTransform _rightResult;
        private bool _omenActive;
        private RectTransform _selection;
        private Button _confirm;
        private Button _fire;
        private readonly List<SigilHandFanCard> _fan = new List<SigilHandFanCard>();
        private RectTransform _fanRow;
        private int _selected = -1;
        private int? _confirmed;
        private bool _fireRequested;
        private Action<int> _highlight;

        public static SigilUI Create(Canvas canvas, int sibling)
        {
            var host = new GameObject("SigilUI", typeof(RectTransform));
            var ui = host.AddComponent<SigilUI>();
            ui.Build(canvas, sibling);
            return ui;
        }

        private void Build(Canvas canvas, int sibling)
        {
            var root = (RectTransform)transform;
            root.SetParent(canvas.transform, false);
            root.SetSiblingIndex(sibling);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;

            _roundPlate = HudPlate(root, "RoundPlate", new Vector2(0, 1), new Vector2(173, -51), new Vector2(294, 50));
            _ammoPlate = HudPlate(root, "AmmoPlate", new Vector2(1, 1), new Vector2(-135, -48), new Vector2(214, 44));
            _count = Label("Ammo", root, new Vector2(1, 1), new Vector2(-135, -48), new Vector2(194, 40), 24, TextAnchor.MiddleCenter);
            _status = Label("RoundStatus", root, new Vector2(0, 1), new Vector2(173, -51), new Vector2(268, 48), 23, TextAnchor.MiddleLeft);
            _status.resizeTextForBestFit = true;
            _status.resizeTextMinSize = 16;
            _status.resizeTextMaxSize = 23;
            BuildComparison(root);

            BuildPhaseTwo(root);
            Vector2 bottom = new Vector2(0.5f, 0);
            _selection = Rect("DiscardSelection", root, bottom, new Vector2(0, 125), new Vector2(1050, 208));
            _fanRow = Rect("HandFan", _selection, bottom, new Vector2(0, 334), new Vector2(810, 292));
            _prompt = Label("Prompt", _selection, bottom, new Vector2(0, 522),
                new Vector2(850, 42), 27, TextAnchor.MiddleCenter);
            _confirm = AddButton("ConfirmDiscard", _selection, bottom, new Vector2(0, 89), new Vector2(208, 48), Confirm);
            _confirmLabel = Label("Label", _confirm.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(202, 38), 24, TextAnchor.MiddleCenter);
            BuildTrade(root, bottom);
            BuildItems(root);
            BuildCurrentTable(root,bottom);
            BuildStagedActions(bottom);

            _fire = AddButton("ConfirmFire", root, bottom, new Vector2(0, 64), new Vector2(220, 66), RequestFire);
            Label("Label", _fire.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(214, 60), 30, TextAnchor.MiddleCenter).text =
                "발사";
            _selection.gameObject.SetActive(false);
            _fire.gameObject.SetActive(false);
        }

        private int _shownCurse;
        private float _riseUntil;
        public void SetAmmo(int live, int blank)
        {
            if(_fate==null){_count.text=$"남은 탄 {live + blank}발";return;}
            if(_fate.CurseStage>_shownCurse)_riseUntil=Time.time+1.2f;
            _shownCurse=_fate.CurseStage;
            _count.text=$"잔탄 {_fate.Remaining} / 6   ·   저주 {_shownCurse}   ×{_fate.Multiplier/10f:0.0}";
        }

        public void SetStatus(string status)
        {
            if (!_currentTable) _status.text = status;
        }

        public void ClearResult()
        {
            _result.text = _otherResult.text = _verdict.text = string.Empty;
            _leftResult.gameObject.SetActive(false);
            _rightResult.gameObject.SetActive(false);
        }

        public void ShowResult(SigilMatch match)
        {
            SigilHandValue player = match.GetValue(Seat.Player);
            SigilHandValue opponent = match.GetValue(Seat.Opponent);
            bool compareSum = player.Rank == opponent.Rank;
            bool playerWon = match.Winner == Seat.Player;
            bool opponentWon = match.Winner == Seat.Opponent;
            SetComparison(_playerRank, _playerSum, player, playerWon, compareSum);
            SetComparison(_opponentRank, _opponentSum, opponent, opponentWon, compareSum);
            if (_tableArt != null)
            {
                DrawOutcome(match);
                return;
            }
            _result.text = SeatResult(match, Seat.Player, player);
            _otherResult.text = SeatResult(match, Seat.Opponent, opponent);

            string reason;
            if (!match.Winner.HasValue)
                reason = $"무승부 · {player.RankName}, 숫자 합 {player.Sum} 동점";
            else if (compareSum)
                reason = $"같은 족보 · 숫자 합 {player.Sum} {(playerWon ? "＞" : "＜")} {opponent.Sum}";
            else
                reason = $"족보 순위 · {(playerWon ? player.RankName : opponent.RankName)} 승";

            string award = _omenActive
                ? playerWon ? "승리 · 다음 공용 카드 문양 확인" : opponentWon ? "패배 · 상대가 예고 획득" : "예고 보상 없음"
                : playerWon ? "승리 · 발사권 획득" : opponentWon ? "패배 · 상대가 발사권 획득" : "발사권 없음";
            _verdict.rectTransform.anchoredPosition = new Vector2(0, match.StagedRules ? -219 : _omenActive ? -156 : -129);
            _verdict.color = _omenActive ? OmenBlue : Ink;
            _verdict.text = (_omenActive ? "사신의 예고" : match.StagedRules ? $"{match.ShowdownCards}장 쇼다운" : "쇼다운") + "\n" + reason + "\n" + award;
            _leftResult.gameObject.SetActive(true);
            _rightResult.gameObject.SetActive(true);
        }

        private static void SetComparison(Text rank, Text sum, SigilHandValue value, bool won, bool compareSum)
        {
            var fadedInk = new Color(0.82f, 0.76f, 0.67f);
            rank.text = value.RankName;
            rank.color = won ? Gold : Ink;
            sum.text = $"합 {value.Sum}";
            sum.color = compareSum ? (won ? Gold : Ink) : fadedInk;
            sum.fontStyle = compareSum ? FontStyle.Bold : FontStyle.Normal;
        }

        private static string SeatResult(SigilMatch match, Seat seat, SigilHandValue value)
        {
            string result = FinalCards(new SigilShowdown(match, seat));
            var wilds = new List<string>(2);
            IReadOnlyList<SigilCard> cards = match.GetCards(seat);
            int keptIndex = 0;
            for (int i = 0; i < cards.Count; i++)
            {
                keptIndex++;
                if (cards[i].IsReaper)
                    wilds.Add($"개인 {keptIndex}번 사신 → {value.ResolvedFace(cards[i]).Label}");
            }

            if (match.IsCommunityOpen && match.Community.IsReaper)
                wilds.Add("공용 사신 → " + value.ResolvedFace(match.Community).Label);
            if (wilds.Count > 0)
                result += "\n" + string.Join("\n", wilds);
            if (match.TradedThisHand(seat))
                result += "\n가면의 거래 사용";
            return result;
        }

        public IEnumerator WaitForFire(SigilMatch match=null,Action<bool> invoke=null)
        {
            _fireRequested = false;
            bool ready=match?.CanInvoke(Seat.Player)==true;
            _specialChoice=false;
            var anchor=_fire.GetComponent<RectTransform>();
            if(ready)
            {
                _giftUnlock=0;
                ReviewGift(false);
                anchor.anchoredPosition=new Vector2(-163,64);
                _fire.GetComponentInChildren<Text>().fontSize=23;
                
                _giftButton.gameObject.SetActive(true);
            }
            _fire.interactable = true;
            _fire.gameObject.SetActive(true);
            while (!_fireRequested || Time.timeScale == 0f)
                yield return null;
            invoke?.Invoke(_specialChoice);
            if(ready)
            {
                ReviewGift(false);
                _giftButton.gameObject.SetActive(false);
                anchor.anchoredPosition=new Vector2(0,64);
                _fire.GetComponentInChildren<Text>().text="발사";
            }
            _fire.gameObject.SetActive(false);
        }

        internal Action CardPickSound { private get; set; }

        private void Select(int slot)
        {
            if (InRanks || _openingItem.HasValue || !_selection.gameObject.activeSelf || _confirmed.HasValue || _tradeDecided || Time.timeScale == 0f
                || (uint)slot >= _previewCards.Count || (_itemPending.HasValue && (_fate!=null || _itemPending != SigilItemKind.TonicBottle)))
                return;

            if (_currentTable && (_stageChoice.HasValue || (_stagedPrompt != StagedPrompt.Exchange
                && _stagedPrompt != StagedPrompt.FinalExchange && _itemPending != SigilItemKind.TonicBottle)))
                return;

            if (_selected != slot) CardPickSound?.Invoke();
            _selected = slot;
            RefreshFanSelection();
            if (_stagedPrompt != StagedPrompt.None)
            {
                if (!_currentTable && (_stagedPrompt != StagedPrompt.Item || _itemPending != SigilItemKind.TonicBottle))
                    ShowStagedDetails();
                RefreshItemConfirmation();
                _confirm.interactable = !_itemPending.HasValue && (_stagedPrompt == StagedPrompt.Exchange || _stagedPrompt == StagedPrompt.FinalExchange);
                _cancelFinal.gameObject.SetActive(!_itemPending.HasValue && _stagedPrompt == StagedPrompt.FinalExchange);
                _highlight?.Invoke(slot);
                return;
            }
            if (_tradeEditing)
                ShowTradeRanks(slot);
            else if (_itemPending != SigilItemKind.TonicBottle)
                ShowDiscardGuide(slot);
            RefreshItemConfirmation();
            _confirm.interactable = !_itemPending.HasValue && (!_tradeEditing || slot != _tradeOriginal);
            _highlight?.Invoke(slot);
        }

        private void Confirm()
        {
            if (!InRanks && _selection.gameObject.activeSelf && !_itemPending.HasValue && !_openingItem.HasValue && !_openingItemPass
                && !_confirmed.HasValue && !_stageChoice.HasValue && _selected >= 0 && Time.timeScale > 0f)
            {
                if (_tradeEditing)
                {
                    if (_selected != _tradeOriginal)
                        FinishTrade(_selected);
                    return;
                }
                _confirmed = _selected;
                _confirm.interactable = false;
            }
        }

        private void RequestFire()
        {
            if (_fire.gameObject.activeSelf && !_fireRequested && Time.timeScale > 0f)
            {
                if(_reviewGift && !_specialChoice){ReviewGift(false);_giftUnlock=Time.unscaledTime+.24f;return;}
                if(_giftButton && _giftButton.gameObject.activeSelf && Time.unscaledTime<_giftUnlock)return;
                _fireRequested = true;
                _fire.interactable = false;
            }
        }

        private static RectTransform HudPlate(Transform parent,string name,Vector2 anchor,Vector2 at,Vector2 size)
        {
            var image = Rect(name,parent,anchor,at,size).gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            TableMenuStyle.Panel(image);
            return image.rectTransform;
        }

        private static Button AddButton(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Action action)
        {
            RectTransform rect = Rect(name, parent, anchor, position, size);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = Backplate;
            var outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.72f, 0.50f, 0.29f, 0.8f);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1f, 0.91f, 0.77f);
            colors.disabledColor = new Color(0.58f, 0.58f, 0.58f, 0.8f);
            button.colors = colors;
            TableMenuStyle.Control(button);
            button.onClick.AddListener(() => {
                if (Time.timeScale<=0 || !button.isActiveAndEnabled || !button.IsInteractable())return;
                if(LastGamble.Game.LaunchOptions.CurrentStage)FindFirstObjectByType<AudioDirector>()?.PlayMenuSelect();
                action();
            });
            return button;
        }

        private static Text Label(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, int fontSize, TextAnchor alignment)
        {
            RectTransform rect = Rect(name, parent, anchor, position, size);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = UIFonts.Korean;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Ink;
            text.raycastTarget = false;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            rect.gameObject.AddComponent<Shadow>().effectColor = Color.black;
            return text;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var child = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)child.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }
    }
}



