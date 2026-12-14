using System;
using System.Collections;
using System.Collections.Generic;
using LastGamble.Core;
using LastGamble.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace LastGamble.UI
{
    public sealed partial class SigilUI
    {
        private static readonly Color Brass = new Color(0.65f, 0.47f, 0.29f, 0.82f);
        private RectTransform _tradeActions;
        private Button _tradeCancel;
        private Button _previewDetails;
        private bool _detailsOpen;
        private bool _tradeDecided;
        private bool _tradeEditing;
        private int? _tradeNewDiscard;
        private int _tradeOriginal = -1;
        private SigilCard _tradeBoard;

        private void BuildComparison(RectTransform root)
        {
            _leftResult = ResultPanel("PlayerHand", root, new Vector2(0.5f, 1f), new Vector2(SigilFinish.Enabled ? -540 : -454, -166),
                "당신", "HandResult", out _playerRank, out _playerSum, out _result);
            _rightResult = ResultPanel("OpponentHand", root, new Vector2(0.5f, 1f), new Vector2(SigilFinish.Enabled ? 540 : 454, -166),
                "상대", "OpponentResult", out _opponentRank, out _opponentSum, out _otherResult);
            _verdict = Label("HandVerdict", root, new Vector2(0.5f, 1f), new Vector2(0, SigilFinish.Enabled ? -86 : -118),
                new Vector2(448, 122), 26, TextAnchor.UpperCenter);
            _verdict.rectTransform.pivot = new Vector2(0.5f, 1f);
            ClearResult();
        }

        private static RectTransform ResultPanel(string name, RectTransform root, Vector2 anchor, Vector2 position,
            string seat, string cardsName, out Text rank, out Text sum, out Text cards)
        {
            var panel = Rect(name, root, anchor, position, new Vector2(340, 216));
            panel.pivot = new Vector2(0.5f, 1f);
            var backdrop = panel.gameObject.AddComponent<Image>();
            backdrop.color = Backplate;
            backdrop.raycastTarget = false;
            TableMenuStyle.Panel(backdrop);
            Accent(panel, new Vector2(0.5f, 1f), Vector2.zero, panel.sizeDelta.x);
            Vector2 top = new Vector2(0.5f, 1f);
            Label("Seat", panel, top, new Vector2(0, -24), new Vector2(304, 30), 21, TextAnchor.MiddleLeft).text = seat;
            rank = Label("Rank", panel, top, new Vector2(-52, -57), new Vector2(200, 42), 32, TextAnchor.MiddleLeft);
            rank.fontStyle = FontStyle.Bold;
            sum = Label("Sum", panel, top, new Vector2(110, -57), new Vector2(86, 40), 24, TextAnchor.MiddleRight);
            cards = Label(cardsName, panel, top, new Vector2(0, -84), new Vector2(304, 128), 20, TextAnchor.UpperLeft);
            cards.rectTransform.pivot = new Vector2(0.5f, 1f);
            return panel;
        }

        private void BuildTrade(RectTransform root, Vector2 bottom)
        {
            _tradeActions = Rect("TradeActions", root, bottom, new Vector2(0, 87), new Vector2(900, 148));
            var image = _tradeActions.gameObject.AddComponent<Image>();
            image.color = Backplate;
            image.raycastTarget = false;
            TableMenuStyle.Panel(image);
            Accent(_tradeActions, new Vector2(0.5f, 1f), Vector2.zero, _tradeActions.sizeDelta.x);
            Label("TradeRule", _tradeActions, bottom, new Vector2(0, 93), new Vector2(880, 63),
                23, TextAnchor.MiddleCenter).text = "버렸던 카드를 되찾아 패를 다시 구성합니다.\n대결당 한 번 사용할 수 있습니다.";
            LabeledButton("OpenTrade", _tradeActions, bottom, new Vector2(-125, 28), new Vector2(224, 42), "가면의 거래", BeginTrade);
            LabeledButton("KeepHand", _tradeActions, bottom, new Vector2(125, 28), new Vector2(224, 42),
                "그대로 진행", () => FinishTrade(null));
            _tradeCancel = LabeledButton("CancelTrade", _selection, bottom, new Vector2(182, 89), new Vector2(124, 42), "취소", CancelTrade);
            _tradeActions.gameObject.SetActive(false);
        }

        private void BeginTrade()
        {
            if (Time.timeScale == 0f || !_tradeActions.gameObject.activeSelf || _tradeDecided)
                return;
            _tradeEditing = true;
            _tradeActions.gameObject.SetActive(false);
            _prompt.text = "되찾은 카드 대신 버릴 카드를 선택하세요.";
            _confirmLabel.text = "교체 확정";
            _selection.gameObject.SetActive(true);
            _tradeCancel.gameObject.SetActive(true);
            Select(_tradeOriginal);
        }

        private void CancelTrade()
        {
            if (Time.timeScale == 0f || !_tradeEditing || _tradeDecided)
                return;
            _tradeEditing = false;
            _selection.gameObject.SetActive(false);
            _previewPanel.gameObject.SetActive(false);
            _tradeActions.gameObject.SetActive(true);
        }

        private void FinishTrade(int? discard)
        {
            if (Time.timeScale == 0f || _tradeDecided ||
                (discard.HasValue ? !_tradeEditing : !_tradeActions.gameObject.activeSelf))
                return;
            _tradeNewDiscard = discard;
            _tradeDecided = true;
            _confirm.interactable = false;
        }

        private void ShowTradeRanks(int discard) => TradeExample(discard);

        private void PrepareSelection(IReadOnlyList<SigilCard> cards, SigilCardArt art, SigilHandEvaluator evaluator)
        {
            _selected = -1;
            _confirmed = null;
            _tradeDecided = false;
            _detailsOpen = false;
            _previewEvaluator = evaluator;
            _previewCards = cards;
            _previewArt = art;
            _previewPanel.gameObject.SetActive(false);
            while (_fan.Count < cards.Count)
            {
                int slot = _fan.Count;
                Button button = AddButton("Card" + (slot + 1), _fanRow, new Vector2(.5f, .5f),
                    Vector2.zero, Vector2.zero, () => Select(slot));
                button.transition = Selectable.Transition.None;
                var view = button.gameObject.AddComponent<SigilHandFanCard>();
                view.Button = button;
                view.Face = SigilIllustrations.Image(button.transform, "Face", null, Vector2.zero, Vector2.zero);
                view.Badge = Label("Recovered", button.transform, new Vector2(.5f, 1f), new Vector2(0,-22),
                    new Vector2(175, 41), 22, TextAnchor.MiddleCenter);
                view.Badge.text = "되찾은 카드";
                view.Badge.color = OmenBlue;
                _fan.Add(view);
            }
            float width = Mathf.Min(68f * SigilPresentation.SelectionCardScale, 834f / Mathf.Max(1, cards.Count) - 13f);
            for (int i = 0; i < _fan.Count; i++)
            {
                var view = _fan[i];
                view.gameObject.SetActive(i < cards.Count);
                if (i >= cards.Count) continue;
                float normalized = cards.Count > 1 ? i * 2f / (cards.Count - 1) - 1f : 0f;
                float offset = i - (cards.Count - 1) * .5f;
                float edge = Mathf.Abs(normalized);
                float drop = cards.Count > 2 ? width * .28f * edge * edge : 0f;
                float angle = -normalized * (cards.Count > 2 ? 8f + 6f * edge : 9f);
                view.Layout(new Vector2(offset * width * .91f, -drop), angle, width, art.Face(cards[i]));
            }
            ArrangeFanLayers();
            _confirm.interactable = false;
        }

        private void RefreshFanSelection()
        {
            for (int i = 0; i < _previewCards.Count; i++)
                _fan[i].SetSelection(i == _selected, _tradeEditing && i == _tradeOriginal);
            ArrangeFanLayers();
        }

        private void ArrangeFanLayers()
        {
            int count = _previewCards.Count;
            // Draw the cards nearest the middle over the lower inside corners of the outer cards.
            for (int left = 0, right = count - 1; left <= right; left++, right--)
            {
                _fan[left].transform.SetAsLastSibling();
                if (right != left) _fan[right].transform.SetAsLastSibling();
            }
            if (_selected >= 0) _fan[_selected].transform.SetAsLastSibling();
        }

        private void ClearSelection()
        {
            _selection.gameObject.SetActive(false);
            _highlight = null;
            _previewCards = null;
            _previewPanel.gameObject.SetActive(false);
        }

        private void ToggleDetails()
        {
            if (Time.timeScale == 0f || _confirmed.HasValue || _stageChoice.HasValue || _tradeEditing)
                return;
            if (_stagedPrompt != StagedPrompt.None)
            {
                _detailsOpen = !_detailsOpen;
                ShowStagedDetails();
                return;
            }
            if (_selected < 0) return;
            _detailsOpen = !_detailsOpen;
            ShowDiscardGuide(_selected);
        }

        private static Button LabeledButton(string name, Transform parent, Vector2 anchor, Vector2 position,
            Vector2 size, string text, Action action)
        {
            Button button = AddButton(name, parent, anchor, position, size, action);
            Label("Label", button.transform, new Vector2(0.5f, 0.5f), Vector2.zero, size, 22, TextAnchor.MiddleCenter).text = text;
            return button;
        }

        private static void Accent(Transform parent, Vector2 anchor, Vector2 position, float width)
        {
            var rule = Rect("BrassRule", parent, anchor, position, new Vector2(width, 2f)).gameObject.AddComponent<Image>();
            rule.raycastTarget = false;
            rule.color = Brass;
        }

    }
}

