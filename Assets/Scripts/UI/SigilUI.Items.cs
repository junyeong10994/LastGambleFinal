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
        private readonly Button[] _itemButtons = new Button[3];
        private readonly Text[] _itemLabels = new Text[3];
        private RectTransform _itemPanel;
        private Text _sealStock;
        private RawImage _sealIcon;
        private Text _itemDetail, _itemItemTitle, _itemClue, _itemFeedback;
        private RectTransform _itemActions;
        private readonly RawImage[] _itemImages = new RawImage[3];
        private bool _itemOptions;
        private int _beforeItemSelection = -1;
        private SigilCard? _itemBoardClue, _itemRemoved;
        private Button _itemConfirm, _itemCancel, _itemPass;
        private SigilItemKind? _itemPending;
        private SigilItemChoice? _openingItem;
        private bool _openingItemPass;
        private SigilMatch _itemMatch;

        internal static string ItemName(SigilItemKind kind) => kind switch
        {
            SigilItemKind.CigaretteSet => "담배",
            SigilItemKind.MatchBox => "성냥",
            _ => "각성제"
        };

        private string ItemDescription(SigilItemKind kind) => kind switch
        {
            SigilItemKind.CigaretteSet => "상대 개인 카드 한 장을 확인합니다.",
            SigilItemKind.MatchBox => _itemMatch?.Fate==true ? "촛불 연장권 하나를 복구합니다." : "꺼진 촛불 하나를 되살립니다.",
            _ => _itemMatch?.Fate==true ? $"HP를 최대 {FateRules.Heal} 회복합니다." : _itemMatch?.StagedRules == true ? "내 카드 한 장을 추가로 교체합니다." : "내 카드 한 장을 새로운 카드로 교환합니다."
        };

        private void BuildItems(RectTransform root)
        {
            Vector2 right = new Vector2(1, .5f);
            Vector2 center = new Vector2(.5f, .5f);
            _itemPanel = Rect("SigilItemInventory", root, right, new Vector2(-132, 0), new Vector2(208, 438));
            Label("Heading", _itemPanel, center, new Vector2(0, 199), new Vector2(195, 34), 22,
                TextAnchor.MiddleCenter).text = "보유 아이템";
            for (int i = 0; i < _itemButtons.Length; i++)
            {
                var kind = (SigilItemKind)i;
                Button button = AddButton("Item" + kind, _itemPanel, center, Vector2.zero,
                    new Vector2(207, 107), () => ChooseItem(kind));
                _itemButtons[i] = button;
                _itemImages[i] = SigilIllustrations.Image(button.transform, "ItemArt", SigilIllustrations.Prop(kind.ToString()),
                    new Vector2(-47, 0), new Vector2(102, 102));
                _itemLabels[i] = Label("Stock", button.transform, center, new Vector2(47, 0),
                    new Vector2(99, 74), 19, TextAnchor.MiddleCenter);
            }

            var seal=HudPlate(_itemPanel,"SpecialReserve",center,new Vector2(0,-134),new Vector2(207,76));
            _sealIcon=SigilIllustrations.Image(seal,"Seal",Resources.Load<Texture2D>("Fate1821/Sigil"),new Vector2(-67,0),new Vector2(43,69));
            _sealStock=Label("Reserve",seal,center,new Vector2(25,0),new Vector2(145,68),19,TextAnchor.MiddleCenter);
            seal.gameObject.SetActive(false);
            _itemActions = Rect("ItemConfirmation", _itemPanel, center, new Vector2(-74, -251), new Vector2(356, 158));
            var back = _itemActions.gameObject.AddComponent<Image>();
            back.color = SigilIllustrations.Panel;
            back.raycastTarget = false;
            TableMenuStyle.Panel(back);
            _itemItemTitle = Label("ItemTitle", _itemActions, center, new Vector2(0, 52), new Vector2(316, 32),
                24, TextAnchor.MiddleCenter);
            _itemItemTitle.color = Gold;
            _itemDetail = Label("ItemDetail", _itemActions, center, new Vector2(0, 12), new Vector2(310, 53),
                19, TextAnchor.MiddleCenter);
            _itemConfirm = LabeledButton("ConfirmItem", _itemActions, center, new Vector2(-68, -47), new Vector2(128, 39), "사용", CommitItem);
            _itemCancel = LabeledButton("CancelItem", _itemActions, center, new Vector2(68, -47), new Vector2(128, 39), "취소", CancelItemSelection);
            _itemPass = LabeledButton("PassItem", _itemPanel, center, new Vector2(0, -217), new Vector2(207, 40), "그대로 진행", PassItem);
            var topRight = new Vector2(1, 1);
            _itemClue = Label("PrivateItemClue", root, topRight, new Vector2(-216, -160),
                new Vector2(386, 56), 21, TextAnchor.UpperRight);
            _itemFeedback = Label("SigilItemFeedback", root, topRight, new Vector2(-216, -224),
                new Vector2(386, 51), 19, TextAnchor.UpperRight);
            _itemClue.color = Gold;
            _itemPanel.gameObject.SetActive(false);
            _itemClue.gameObject.SetActive(false);
            _itemFeedback.gameObject.SetActive(false);
        }

        private void SetInventory(SigilMatch match, bool allow)
        {
            _itemMatch = match;
            _itemOptions = allow;
            if (match != null)
                RenderItemOffer();
            else
                _itemPanel.gameObject.SetActive(false);
        }

        private void RenderItemOffer()
        {
            int visible = 0;
            bool fate=_itemMatch.Fate;
            _itemPanel.anchoredPosition=new Vector2(-132,fate?-26:0);
            _sealStock.transform.parent.gameObject.SetActive(fate && !_itemPending.HasValue);
            if(fate){
                bool saved=_itemMatch.HasGift(Seat.Player);
                _sealStock.text="사신의 총알\n"+(saved?"승리 후 선택":"사용 완료");
                _sealStock.color=saved ? new Color(1,.74f,.62f):Ink*.68f;
                _sealIcon.color=saved?Color.white:Color.gray;
            }
            for (int i = 0; i < _itemButtons.Length; i++)
            {
                var kind = (SigilItemKind)i;
                bool owned = _itemMatch.HasItem(Seat.Player, kind);
                var button = _itemButtons[i];
                button.gameObject.SetActive(owned || fate);
                if (!owned && !fate) continue;
                if(fate){
                    ((RectTransform)button.transform).sizeDelta=new Vector2(207,87);
                    _itemImages[i].rectTransform.sizeDelta=new Vector2(83,83);
                }
                bool enabled = owned && _itemOptions && _itemMatch.CanUseItem(Seat.Player, kind);
                button.interactable = enabled;
                ((RectTransform)button.transform).anchoredPosition = new Vector2(0, (fate?128:120) - visible++ * (fate?94:116));
                _itemImages[i].color = enabled ? Color.white : new Color(.56f, .56f, .56f);
                _itemLabels[i].color = _itemPending == kind ? Gold : Ink;
                string why = !owned ? "사용 완료" : _itemMatch.UsedItemThisHand(Seat.Player) || !_itemMatch.ItemWindowOpen || !_itemOptions ? "사용 제한"
                    : kind == SigilItemKind.MatchBox ? "연장권 가득" : _itemMatch.Fate && kind==SigilItemKind.TonicBottle ? "HP 가득 참" : "사용 불가";
                _itemLabels[i].text = ItemName(kind) + (enabled ? "" : "\n" + why);
                if(!owned){_itemLabels[i].color=Ink*.69f;_itemImages[i].color=Color.white*.34f;}
            }
            _itemPanel.gameObject.SetActive(visible > 0);
            _itemActions.gameObject.SetActive(_itemPending.HasValue);
            _itemPass.gameObject.SetActive(!InlineItems && _itemOptions && !_itemPending.HasValue);
            _itemCancel.interactable = _itemPending.HasValue;
            if (_itemPending.HasValue)
            {
                _itemItemTitle.text = ItemName(_itemPending.Value);
                _itemDetail.text = ItemDescription(_itemPending.Value);
            }
            RefreshItemConfirmation();
        }

        private void ChooseItem(SigilItemKind kind)
        {
            if (InRanks || _stageChoice.HasValue || _itemMatch == null || _confirmed.HasValue || _openingItem.HasValue || _openingItemPass || Time.timeScale == 0f
                || !_itemOptions || !_itemMatch.CanUseItem(Seat.Player,kind)) return;
            if (!_itemPending.HasValue) _beforeItemSelection = _selected;
            if (_itemPending != kind)
            {
                _selected = -1;
                RefreshFanSelection();
                _highlight?.Invoke(-1);
            }
            _itemPending = kind;
            SetUnderlyingActions(false);
            _confirm.interactable = false;
            _previewPanel.gameObject.SetActive(false);
            if (!_itemMatch.Fate && kind == SigilItemKind.TonicBottle)
            {
                _previewPanel.gameObject.SetActive(false);
                _prompt.text = "교환할 카드 한 장을 선택하세요.";
            }
            else _prompt.text = "아이템 사용을 확정하거나 취소하세요.";
            RenderItemOffer();
        }

        private void RefreshItemConfirmation()
        {
            if (_itemMatch != null)
                _itemConfirm.interactable = _itemPending.HasValue
                    && (_itemMatch.Fate || _itemPending != SigilItemKind.TonicBottle || _selected >= 0);
        }

        private void CommitItem()
        {
            if (InRanks || _stageChoice.HasValue || _itemMatch == null || !_itemPending.HasValue || _openingItem.HasValue || _confirmed.HasValue || Time.timeScale == 0f)
                return;
            var kind = _itemPending.Value;
            if (!_itemMatch.CanUseItem(Seat.Player,kind) || (!_itemMatch.Fate && kind == SigilItemKind.TonicBottle && _selected < 0))
                return;
            _openingItem = new SigilItemChoice(kind,!_itemMatch.Fate && kind == SigilItemKind.TonicBottle ? _selected : -1);
            _itemConfirm.interactable = false;
            _itemCancel.interactable = false;
        }

        private void CancelItemSelection()
        {
            if (InRanks || _itemMatch == null || _openingItem.HasValue || Time.timeScale == 0f) return;
            _itemPending = null;
            SetUnderlyingActions(true);
            _prompt.text = InlineItems ? _decisionTitle : _itemMatch.StagedRules ? "아이템 사용 여부를 결정하세요." : "카드 한 장을 버리십시오.";
            _selected = -1;
            if (_beforeItemSelection >= 0) Select(_beforeItemSelection);
            else
            {
                RefreshFanSelection();
                _highlight?.Invoke(-1);
                if (_stagedPrompt == StagedPrompt.Item && !_currentTable) ShowStagedDetails();
            }
            RenderItemOffer();
        }

        private void PassItem()
        {
            if (InRanks || InlineItems || _itemMatch == null || _itemPending.HasValue || _openingItem.HasValue || _confirmed.HasValue
                || Time.timeScale == 0f) return;
            _openingItemPass = true;
            _confirm.interactable = false;
        }

        internal void ShowItemClue(SigilCard? card,SigilCard? removed = null)
        {
            _itemBoardClue = card;
            _itemRemoved = removed;
            _itemClue.gameObject.SetActive(card.HasValue);
            _itemClue.text = card.HasValue
                ? $"담배 · 나만 보는 정보\n{(card.Value.IsReaper ? "사신 카드" : card.Value.Label)} · {(_stagedClue ? "확인 당시 카드" : "상대가 버릴 수 있습니다.")}"
                : string.Empty;
        }

        internal void ShowItemFeedback(string text)
        {
            _itemFeedback.text = text;
            _itemFeedback.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }
    }
}
