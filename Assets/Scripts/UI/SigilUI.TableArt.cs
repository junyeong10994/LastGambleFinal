using System.Collections.Generic;
using LastGamble.Core;
using LastGamble.Presentation;
using UnityEngine;
using UnityEngine.UI;

namespace LastGamble.UI
{
    public sealed partial class SigilUI
    {
        private SigilCardArt _tableArt;
        private RectTransform _ammoPlate;
        private IllustratedRow _heldFaces, _ourFaces, _theirFaces;
        private static readonly Vector2 Middle = new Vector2(.5f,.5f);

        internal void ShowAmmo(bool visible)
        {
            _ammoPlate.gameObject.SetActive(visible);
            _count.gameObject.SetActive(visible);
            if (_tableArt != null)
                _currentHand.anchoredPosition=new Vector2(-173,visible ? -198 : -144);
        }

        internal void BindTableArt(SigilCardArt art)
        {
            if (_tableArt!=null) return;
            _tableArt = art;
            _currentHand.sizeDelta = new Vector2(298,242);
            ((RectTransform)_currentHand.Find("Heading")).anchoredPosition=new Vector2(0,100);
            _currentRank.rectTransform.anchoredPosition=new Vector2(-51,-54);
            _currentRank.rectTransform.sizeDelta=new Vector2(171,36);
            _currentRank.fontSize=24;
            _currentSum.rectTransform.anchoredPosition=new Vector2(86,-54);
            _currentSum.rectTransform.sizeDelta=new Vector2(104,32);
            _currentSum.fontSize=20;
            AddRankButton();
            _heldFaces=new IllustratedRow(_currentHand,true);
            _ourFaces=new IllustratedRow(_leftResult,false);
            _theirFaces=new IllustratedRow(_rightResult,false);
            _leftResult.anchoredPosition=new Vector2(-564,-311);
            _rightResult.anchoredPosition=new Vector2(564,-311);
            _verdict.rectTransform.anchoredPosition=new Vector2(0,-127);
            _verdict.fontSize=27;
            ShowAmmo(false);
        }

        private void DrawOutcome(SigilMatch match)
        {
            // Only called from ShowResult, after the physical opponent reveal has finished.
            var a = new SigilShowdown(match,Seat.Player);
            var b = new SigilShowdown(match,Seat.Opponent);
            _ourFaces.Show(_tableArt,null,null,a);
            _theirFaces.Show(_tableArt,null,null,b);
            _observed.gameObject.SetActive(false);
            _currentHand.gameObject.SetActive(false);
            _leftResult.gameObject.SetActive(true);
            _rightResult.gameObject.SetActive(true);
            var left = match.GetValue(Seat.Player);
            var right = match.GetValue(Seat.Opponent);
            bool win=match.Winner==Seat.Player;
            string verdict = !match.Winner.HasValue ? "무승부" : win ? "당신의 승리" : "상대의 승리";
            string detail = !match.Winner.HasValue ? "족보와 숫자 합이 같습니다" :
                left.Rank==right.Rank ? "숫자 합으로 승부" : (win ? left.RankName : right.RankName);
            _verdict.text=verdict+"  ·  "+detail;
            _verdict.color=win ? Gold : Ink;
        }

        private sealed class IllustratedRow
        {
            private readonly Image[] borders = new Image[5];
            private readonly RawImage[] faces = new RawImage[5], wild = new RawImage[5];
            private readonly Text[] labels = new Text[5];
            private readonly bool compact;
            private readonly RectTransform parent;
            internal IllustratedRow(RectTransform parent,bool compact)
            {
                this.compact=compact;
                this.parent=parent;
                float w = compact ? 61 : 83;
                float h = w*18/13;
                if (!compact) parent.sizeDelta=new Vector2(399,242);
                for (int i=0;i<5;i++)
                {
                    var at = Rect("Illustration"+i,parent,Middle,Vector2.zero,new Vector2(w+5,h+5));
                    var rim = borders[i]=at.gameObject.AddComponent<Image>();
                    rim.raycastTarget=false;
                    faces[i]=SigilIllustrations.Image(at,"Original",null,Vector2.zero,new Vector2(w,h));
                    labels[i]=Label("Shared",at,Middle,new Vector2(0,-h*.5f-(compact?11:14)),new Vector2(w,24),
                        compact ? 15 : 18,TextAnchor.MiddleCenter);
                    labels[i].text="공용";
                    labels[i].color=Gold;
                    if (!compact)
                    {
                        // Preserve the physical face; nest the evaluated portrait in its own second row.
                        wild[i]=SigilIllustrations.Image(at,"Resolved",null,new Vector2(0,-116),new Vector2(57,57*18f/13f));
                        Label("As",wild[i].transform,Middle,new Vector2(0,57),new Vector2(70,24),17,TextAnchor.MiddleCenter).text="대체";
                    }
                    at.gameObject.SetActive(false);
                }
            }

            internal void Show(SigilCardArt art,IReadOnlyList<SigilCard> privateCards,SigilCard? shared,SigilShowdown result)
            {
                int count = result!=null ? result.Count : privateCards.Count+(shared.HasValue?1:0);
                bool board = result!=null ? result.HasCommunity : shared.HasValue;
                bool substituted=false;
                for (int i=0;i<borders.Length;i++)
                {
                    var rim=borders[i];
                    rim.gameObject.SetActive(i<count);
                    if (i>=count) { faces[i].texture=null; if(wild[i]!=null) wild[i].texture=null; continue; }
                    bool common=board && i>=System.Math.Min(count-1,3);
                    var original=result!=null ? result.Original(i) : common ? shared.Value : privateCards[i];
                    faces[i].texture=art.Face(original);
                    rim.color=common ? Gold : new Color(.31f,.23f,.15f,.85f);
                    labels[i].gameObject.SetActive(common);
                    if (result!=null)
                    {
                        substituted|=original.IsReaper;
                        wild[i].gameObject.SetActive(original.IsReaper);
                        wild[i].texture=original.IsReaper ? art.Face(result.Face(i)) : null;
                        wild[i].rectTransform.anchoredPosition=new Vector2(0,-149);
                    }
                }
                if (!compact) parent.sizeDelta=new Vector2(count==5 ? 492 : 399,substituted ? 350 : 242);
                for (int i=0;i<count;i++)
                    borders[i].rectTransform.anchoredPosition=new Vector2((i-(count-1)*.5f)*(compact?70:95),
                        compact ? 37 : parent.sizeDelta.y*.5f-147);
            }
        }
    }
}
