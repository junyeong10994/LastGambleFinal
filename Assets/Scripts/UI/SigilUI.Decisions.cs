using System;
using System.Collections;
using LastGamble.Core;
using UnityEngine;
using UnityEngine.UI;

namespace LastGamble.UI
{
    public sealed partial class SigilUI
    {
        internal Func<SigilItemChoice,IEnumerator> DecisionItem;
        internal Action<int> DecisionHighlight;
        private string _decisionTitle;
        private RectTransform _ranks;
        private Button _rankButton;
        private bool InRanks => _ranks != null && _ranks.gameObject.activeSelf;
        private bool InlineItems => _stagedMatch?.FlexibleItems == true && DecisionItem != null &&
            (_stagedPrompt == StagedPrompt.Reveal || _stagedPrompt == StagedPrompt.FinalExchange ||
             _stagedPrompt == StagedPrompt.FinalReveal);

        private IEnumerator ResolveInline()
        {
            var selected = _openingItem.Value;
            _openingItem = null;
            _itemPending = null;
            _highlight?.Invoke(-1);
            CloseStaged();
            yield return DecisionItem(selected);
        }

        private void SetUnderlyingActions(bool enabled)
        {
            if (!InlineItems) return;
            _stagePrimary.interactable=enabled;
            _stageSecondary.interactable=enabled && (_stagedPrompt!=StagedPrompt.FinalReveal || !_stagedMatch.Fate || _stagedMatch.CanExtend(Seat.Player));
            if (!enabled) _cancelFinal.gameObject.SetActive(false);
            _finalBudget.transform.parent.gameObject.SetActive(enabled &&
                (_stagedPrompt == StagedPrompt.FinalExchange || _stagedPrompt == StagedPrompt.FinalReveal));
        }

        private void AddRankButton()
        {
            _rankButton = LabeledButton("HandDetails",_currentHand,Middle,new Vector2(0,-95),
                new Vector2(244,36),"족보 상세보기",OpenRanks);
            _rankButton.GetComponentInChildren<Text>().fontSize=20;
            _rankButton.interactable=false;
        }

        internal static int Minimum(SigilRank rank) => rank switch
        {
            SigilRank.FullHouse => 5,
            SigilRank.Four or SigilRank.TwoPair => 4,
            SigilRank.Pair or SigilRank.Isolated => 2,
            _ => 3
        };

        internal static SigilCard[] RankSample(SigilRank rank,int count)
        {
            if(rank==SigilRank.FullHouse) return System.Array.ConvertAll(new[]{2,10,18,5,13},x=>new SigilCard(x));
            var ids = GuidePanel.RankExamples[(rank>SigilRank.FullHouse?8:7)-(int)rank];
            var cards = new SigilCard[Math.Min(4,Math.Max(count,Minimum(rank)))];
            for(int i=0;i<cards.Length;i++) cards[i]=new SigilCard(ids[i]);
            return cards;
        }

        private void OpenRanks()
        {
            if (_itemPending.HasValue || InRanks || _stagedMatch == null || _stagedPrompt == StagedPrompt.None || Time.timeScale==0 ||
                _stageChoice.HasValue || _confirmed.HasValue || _openingItem.HasValue || _openingItemPass) return;
            var mine = _stagedMatch.GetCards(Seat.Player);
            SigilCard? board = _stagedMatch.IsCommunityOpen ? _stagedMatch.Community : (SigilCard?)null;
            var current = _previewEvaluator.EvaluateHand(mine,board);
            int count = mine.Count + (board.HasValue ? 1 : 0);
            _ranks = Rect("HandRankSheet",_currentHand.parent,Middle,Vector2.zero,Vector2.zero);
            _ranks.anchorMin=Vector2.zero;
            _ranks.anchorMax=Vector2.one;
            var shade=_ranks.gameObject.AddComponent<Image>();
            shade.color=new Color(.012f,.007f,.005f,.82f);
            shade.raycastTarget=true;
            var body=HudPlate(_ranks,"Ranks",Middle,Vector2.zero,new Vector2(1170,802));
            Label("Title",body,Middle,new Vector2(0,347),new Vector2(1040,52),34,TextAnchor.MiddleCenter).text =
                $"족보 순위   ·   현재 {count}장   {current.RankName}   합 {current.Sum}";
            Label("Hint",body,Middle,new Vector2(0,298),new Vector2(1060,38),23,TextAnchor.MiddleCenter).text =
                current.Rank==SigilRank.Four ? "가장 높은 족보입니다. 같은 족보에서는 숫자 합으로 승부합니다." :
                "4장에서 촛불을 쓰면 공용 1장 추가 후 즉시 공개합니다. 같은 족보는 전체 합으로 겨룹니다.";
            for (int i=0;i<9;i++)
            {
                var rank=(SigilRank)(8-i);
                bool possible=count>=Minimum(rank), selected=current.Rank==rank;
                var row=Rect("Rank"+i,body,Middle,new Vector2(i<5 ? -278 : 278,209-112*(i<5?i:i-5)),new Vector2(540,106));
                var color=selected ? new Color(.36f,.225f,.085f,.92f) : new Color(.026f,.019f,.014f,.87f);
                row.gameObject.AddComponent<Image>().color=color;
                if(selected) row.gameObject.AddComponent<Outline>().effectColor=Gold;
                row.gameObject.AddComponent<CanvasGroup>().alpha=!possible ? .59f : rank<current.Rank ? .72f : 1;
                Label("RankTitle",row,Middle,new Vector2(-151,20),new Vector2(222,39),26,TextAnchor.MiddleCenter).text =
                    $"{i+1}   {rank.KoreanName()}";
                var tag=Label("RankState",row,Middle,new Vector2(-151,-22),new Vector2(196,36),22,TextAnchor.MiddleCenter);
                tag.text=selected ? "◆ 현재 족보" : rank==SigilRank.FullHouse ? "5장 전용" : $"{Minimum(rank)}장부터";
                tag.color=possible && rank>=current.Rank ? Gold : Ink;
                SigilIllustrations.Cards(row,_tableArt,RankSample(rank,count),new Vector2(106,0),rank==SigilRank.FullHouse ? 53 : 65);
            }
            var key=Label("RankKey",body,Middle,new Vector2(278,-238),new Vector2(530,90),22,TextAnchor.MiddleCenter);
            key.text="금색은 지금 완성한 족보입니다.\n흐린 줄은 카드 수가 부족한 족보입니다.";
            key.color=Gold;
            LabeledButton("CloseHandDetails",body,Middle,new Vector2(0,-341),new Vector2(216,49),"닫기",CloseRanks);
            _ranks.SetAsLastSibling();
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
        }

        internal bool DismissDetails()
        {
            if (!InRanks) return false;
            CloseRanks();
            return true;
        }

        private void CloseRanks()
        {
            if (_ranks==null) return;
            _ranks.gameObject.SetActive(false);
            Destroy(_ranks.gameObject);
            _ranks=null;
        }
    }
}
