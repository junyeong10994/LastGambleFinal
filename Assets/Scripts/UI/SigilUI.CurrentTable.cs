using System.Collections;
using LastGamble.Core;
using LastGamble.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace LastGamble.UI
{
    public sealed partial class SigilUI
    {
        private bool _currentTable;
        private RectTransform _roundPlate, _currentHand, _observed, _observedReveal, _restoreCard;
        private Text _currentRank, _currentSum, _finalBudget, _declined;
        private RawImage _observedFace, _observedRevealFace, _restoreFace;
        private Button _cancelFinal;
        private float _declineUntil;

        private void BuildCurrentTable(RectTransform root, Vector2 bottom)
        {
            _currentHand = HudPlate(root, "CurrentHand", Vector2.one, new Vector2(-135, -132), new Vector2(214, 108));
            var middle = new Vector2(.5f, .5f);
            Label("Heading", _currentHand, middle, new Vector2(0, 33), new Vector2(194, 25), 19,
                TextAnchor.MiddleCenter).text = "현재 패";
            _currentRank = Label("CurrentRank", _currentHand, middle, new Vector2(0, 1), new Vector2(194, 36),
                27, TextAnchor.MiddleCenter);
            _currentRank.color = Gold;
            _currentSum = Label("CurrentSum", _currentHand, middle, new Vector2(0, -33), new Vector2(194, 28),
                21, TextAnchor.MiddleCenter);
            _currentHand.gameObject.SetActive(false);

            _observed = HudPlate(root, "ObservedOpponentCard", new Vector2(0, .5f), new Vector2(105, 10),
                new Vector2(150, 219));
            Label("Heading", _observed, middle, new Vector2(0, 88), new Vector2(142, 30), 22,
                TextAnchor.MiddleCenter).text = "상대 카드";
            _observedFace = SigilIllustrations.Image(_observed, "Face", null, new Vector2(0, -16),
                new Vector2(114, 114 * 18f / 13f));
            _observedReveal = HudPlate(root, "ObservedCardReveal", middle, new Vector2(0, 12), new Vector2(244, 352));
            Label("Heading", _observedReveal, middle, new Vector2(0, 151), new Vector2(222, 36), 26,
                TextAnchor.MiddleCenter).text = "상대 카드";
            _observedRevealFace = SigilIllustrations.Image(_observedReveal, "Face", null, new Vector2(0, -16),
                new Vector2(208, 208 * 18f / 13f));
            _observed.gameObject.SetActive(false);
            _observedReveal.gameObject.SetActive(false);

            _restoreCard = HudPlate(_fanRow, "RestoreCard", middle, new Vector2(-338, -15), new Vector2(152, 233));
            _restoreFace = SigilIllustrations.Image(_restoreCard, "Face", null, new Vector2(0, 12),
                new Vector2(144, 144 * 18f / 13f));
            Label("Heading", _restoreCard, new Vector2(.5f, 0), new Vector2(0, 13), new Vector2(152, 26),
                20, TextAnchor.MiddleCenter).text = "되찾을 카드";
            _restoreCard.gameObject.SetActive(false);

            var finalBudget = HudPlate(_selection, "FinalBudgetPlate", bottom, new Vector2(0, 145), new Vector2(238, 35));
            _finalBudget = Label("FinalExchangeBudget", finalBudget, middle, Vector2.zero,
                new Vector2(224, 32), 23, TextAnchor.MiddleCenter);
            _finalBudget.transform.parent.gameObject.SetActive(false);
            _cancelFinal = LabeledButton("CancelFinalExchangeSelection", _selection, bottom, new Vector2(354, 89),
                new Vector2(208, 48), "선택 취소", ClearFinalExchangeSelection);
            _cancelFinal.gameObject.SetActive(false);

            _declined = Label("OpponentDeclinedReveal", root, new Vector2(.5f, 0), new Vector2(0, 148),
                new Vector2(680, 40), 27, TextAnchor.MiddleCenter);
            _declined.text = "상대가 패 공개에 동의하지 않았습니다.";
            _declined.gameObject.SetActive(false);
        }

        internal void SetCampaignRound(int index, bool currentTable)
        {
            _currentTable = currentTable;
            if (_tableArt != null)
            {
                ShowAmmo(false);
                ClearResult();
            }
            _roundPlate.anchoredPosition = new Vector2(currentTable ? 128 : 173, -51);
            _roundPlate.sizeDelta = new Vector2(currentTable ? 204 : 294, 50);
            _status.rectTransform.anchoredPosition = _roundPlate.anchoredPosition;
            _status.rectTransform.sizeDelta = new Vector2(currentTable ? 182 : 268, 48);
            _status.alignment = currentTable ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            if (currentTable) _status.text = index == 3 ? "파이널 라운드" : $"{index + 1}라운드";
            BeginCurrentHand();
        }

        internal void BeginCurrentHand()
        {
            _currentHand.gameObject.SetActive(false);
            _observed.gameObject.SetActive(false);
            _observedReveal.gameObject.SetActive(false);
            _declined.gameObject.SetActive(false);
        }

        internal void UpdateCurrentHand(SigilMatch match, SigilHandEvaluator evaluator)
        {
            if (!_currentTable) return;
            SigilCard? board = match.IsCommunityOpen ? match.Community : (SigilCard?)null;
            var value = evaluator.EvaluateHand(match.GetCards(Seat.Player), board);
            _currentRank.text = value.RankName;
            _currentSum.text = $"숫자 합 {value.Sum}";
            if(match.Fate)
            {
                _currentRank.fontSize=21;
                _currentRank.rectTransform.anchoredPosition=new Vector2(-51,-42);
                _currentSum.rectTransform.anchoredPosition=new Vector2(86,-42);
                _forecast.text=$"실탄 시 {FateRules.Damage(value.Sum,match.Multiplier)} 피해"+
                    (match.HasGift(Seat.Player)?$"   ·   특수 {FateRules.Damage(value.Sum,FateRules.SpecialTenths)}":"");
            }
            if (_tableArt != null)
                _heldFaces.Show(_tableArt,match.GetCards(Seat.Player),board,null);
            _currentHand.gameObject.SetActive(true);
        }

        internal IEnumerator ShowObservedCard(SigilCard card, SigilCardArt art)
        {
            _observedFace.texture = _observedRevealFace.texture = art.Face(card);
            _observedReveal.gameObject.SetActive(true);
            yield return new WaitForSeconds(.9f);
            _observedReveal.gameObject.SetActive(false);
            _observed.gameObject.SetActive(true);
        }

        internal void ShowOpponentDeclinedReveal()
        {
            _declineUntil = Time.time + 1.25f;
            _declined.gameObject.SetActive(true);
        }

        private void LateUpdate()
        {
            RefreshLife();
            if (_declined != null && _declined.gameObject.activeSelf && Time.time >= _declineUntil)
                _declined.gameObject.SetActive(false);
        }

        private void ShowCurrentRestore(SigilMatch match, SigilCardArt art)
        {
            _restoreFace.texture = art.Face(match.LatestReplacement(Seat.Player).Value.OldCard);
            _restoreCard.gameObject.SetActive(true);
        }

        internal IEnumerator WaitForFinalExchange(SigilMatch match, SigilCardArt art, SigilHandEvaluator evaluator,
            System.Action<int> highlight, System.Action<int?> done)
        {
            OpenStaged(match, art, evaluator, StagedPrompt.FinalExchange, "마지막으로 교체할 개인 카드를 고르세요.");
            _highlight = highlight;
            ShowFinalBudget(match);
            _confirmLabel.text = "카드 교체";
            _confirm.name = "ConfirmFinalExchange";
            _confirm.GetComponent<RectTransform>().anchoredPosition = new Vector2(-118, 89);
            _confirm.gameObject.SetActive(true);
            SetStageButton(_stageSecondary, "KeepFinalExchange", "패 유지");
            while ((!_confirmed.HasValue && !_stageChoice.HasValue && !_openingItem.HasValue) || Time.timeScale == 0f) yield return null;
            if (_openingItem.HasValue)
            {
                yield return ResolveInline();
                yield return WaitForFinalExchange(match,art,evaluator,highlight,done);
                yield break;
            }
            int? decision = _confirmed;
            highlight(-1);
            CloseStaged();
            done(decision);
        }

        private void ClearFinalExchangeSelection()
        {
            if (InRanks || _itemPending.HasValue || _stagedPrompt != StagedPrompt.FinalExchange || _confirmed.HasValue || _stageChoice.HasValue
                || Time.timeScale == 0f) return;
            _selected = -1;
            RefreshFanSelection();
            _highlight?.Invoke(-1);
            _confirm.interactable = false;
            _cancelFinal.gameObject.SetActive(false);
        }

        internal IEnumerator WaitForFinalReveal(SigilMatch match, SigilCardArt art, SigilHandEvaluator evaluator,System.Action<bool> extend=null)
        {
            OpenStaged(match, art, evaluator, StagedPrompt.FinalReveal, match.Fate ? (match.CanExtend(Seat.Player)?"4장 공개 또는 촛불 하나로 5장 승부":match.CanExtend(Seat.Opponent)?"내 촛불이 없습니다. 상대만 연장할 수 있습니다.":"양쪽 모두 촛불이 없습니다. 4장으로 겨룹니다.") : "최종 승부 · 양쪽의 패를 공개합니다.");
            ShowFinalBudget(match);
            _stagePrimary.GetComponent<RectTransform>().anchoredPosition = new Vector2(match.Fate && match.CanExtend(Seat.Player) ? -118 : 0, 89);
            if(match.Fate)
            {
                SetStageButton(_stageSecondary,"ExtendFate","5장 연장");
                _stageSecondary.gameObject.SetActive(match.CanExtend(Seat.Player));
                _finalBudget.text=$"남은 촛불 {match.Candles.Get(Seat.Player)}개";
                _stageSecondary.interactable=match.CanExtend(Seat.Player);
            }
            SetStageButton(_stagePrimary, "RevealFinalHand", "패 공개");
            while ((!_stageChoice.HasValue && !_openingItem.HasValue) || Time.timeScale == 0f) yield return null;
            if (_openingItem.HasValue)
            {
                yield return ResolveInline();
                yield return WaitForFinalReveal(match,art,evaluator,extend);
                yield break;
            }
            extend?.Invoke(_stageChoice==false);
            _stagePrimary.GetComponent<RectTransform>().anchoredPosition = new Vector2(-118, 89);
            CloseStaged();
        }

        private void ShowFinalBudget(SigilMatch match)
        {
            _finalBudget.text = $"남은 교체 기회 {match.FinalExchangesRemaining(Seat.Player)}회";
            _finalBudget.transform.parent.gameObject.SetActive(true);
        }
    }
}

