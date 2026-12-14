using System.Collections.Generic;
using LastGamble.Core;
using LastGamble.Presentation;
using UnityEngine;

namespace LastGamble.UI
{
    public sealed partial class GuidePanel
    {
        private readonly List<string> _lessonArt = new List<string>();
        private readonly Dictionary<string, GameObject> _lessons = new Dictionary<string, GameObject>();
        private SigilCardArt _guideArt;
        private TextLayout _legacyBody;

        private struct TextLayout
        {
            public Vector2 Position, Size;
            public int Font;
            public TextAnchor Alignment;
        }

        private void ShowCampaignArt(string theme)
        {
            if (_guideArt == null)
            {
                _guideArt = new SigilCardArt();
                _legacyBody = new TextLayout
                {
                    Position = bodyText.rectTransform.anchoredPosition, Size = bodyText.rectTransform.sizeDelta,
                    Font = bodyText.fontSize, Alignment = bodyText.alignment
                };
            }
            bodyText.rectTransform.anchoredPosition = new Vector2(0, -219);
            bodyText.rectTransform.sizeDelta = new Vector2(1350, 180);
            bodyText.fontSize = 26;
            bodyText.alignment = TextAnchor.MiddleCenter;
            if (!_lessons.ContainsKey(theme)) _lessons.Add(theme, BuildLesson(theme));
            foreach (var entry in _lessons) entry.Value.SetActive(entry.Key == theme);
        }

        private void RestoreGuideArt()
        {
            if (_guideArt == null) return;
            foreach (var entry in _lessons.Values) entry.SetActive(false);
            bodyText.rectTransform.anchoredPosition = _legacyBody.Position;
            bodyText.rectTransform.sizeDelta = _legacyBody.Size;
            bodyText.fontSize = _legacyBody.Font;
            bodyText.alignment = _legacyBody.Alignment;
        }

        private GameObject BuildLesson(string theme)
        {
            RectTransform page = SigilIllustrations.Place(root.transform, "Lesson_" + theme, new Vector2(0, 71), new Vector2(1390, 420));
            switch (theme)
            {
                case "nine194":
                    for(int n=0;n<9;n++){
                        var hand=(SigilRank)(8-n);
                        int count=SigilUI.Minimum(hand);
                        float dx=(n%3-1)*455, dy=(1-n/3)*135;
                        SigilIllustrations.Cards(page,_guideArt,SigilUI.RankSample(hand,Mathf.Max(count,4)),new Vector2(dx,dy+19),63);
                        SigilIllustrations.Text(page,"Order",(n+1)+". "+hand.KoreanName()+"   ·   "+count+"장"+(count==5?"":"부터"),
                            new Vector2(dx,dy-47),new Vector2(428,34),24);
                    }
                    break;
                case "high191":
                case "low191":
                    bool top=theme=="high191";
                    for(int r=0;r<(top?4:5);r++){
                        int index=r+(top?0:4);
                        var rank=(SigilRank)(8-index);
                        int min=SigilUI.Minimum(rank);
                        float x=top ? (r%2==0?-340:340) : r<3 ? (r-1)*450 : (r==3?-230:230);
                        float y=(top?r<2:r<3)?107:-100;
                        SigilIllustrations.Cards(page,_guideArt,SigilUI.RankSample(rank,Mathf.Max(min,4)),new Vector2(x,y+15),top?94:83);
                        SigilIllustrations.Text(page,"Rank",(index+1)+". "+rank.KoreanName()+"   ·   "+(min==5?"5장 전용":min+"장부터"),
                            new Vector2(x,y-74),new Vector2(428,36),25);
                    }
                    break;
                case "extension191":
                    Example(page,"개인 카드 3장",-285,0,132,1,9,17);
                    Example(page,"공용 카드 2장",276,0,132,4,12);
                    SigilIllustrations.Text(page,"Plus","+",new Vector2(21,12),new Vector2(60,60),42);
                    break;
                case "seal191":
                    SigilIllustrations.Image(page,"Seal",Resources.Load<Texture2D>("Fate1821/Sigil"),new Vector2(0,10),new Vector2(202,330));
                    break;
                case "curse191":
                    for(int j=0;j<FateRules.Curse.Length;j++){
                        float x=(j-2)*232;
                        SigilIllustrations.Text(page,"Step",j==0?"기본":"저주 "+j,new Vector2(x,52),new Vector2(198,48),30);
                        SigilIllustrations.Text(page,"Rate","×"+(FateRules.Curse[j]/10f).ToString("0.0"),new Vector2(x,-19),new Vector2(185,79),56);
                        if(j<4)SigilIllustrations.Text(page,"Next","→",new Vector2(x+116,-15),new Vector2(68,54),31);
                    }
                    break;
                case "suits":
                    Example(page, "촛불", -465, 0, 155, 2);
                    Example(page, "사슬", -155, 0, 155, 12);
                    Example(page, "눈", 155, 0, 155, 21);
                    Example(page, "가면", 465, 0, 155, 31);
                    break;
                case "ranks_high":
                case "ranks_low":
                    var evaluator = new SigilHandEvaluator();
                    int first = theme == "ranks_high" ? 0 : 4;
                    for (int i = 0; i < 4; i++)
                    {
                        int[] ids = RankExamples[first + i];
                        SigilCard[] cards = System.Array.ConvertAll(ids, id => new SigilCard(id));
                        var value = evaluator.Evaluate(cards[0], cards[1], cards[2], cards[3]);
                        Example(page, (first + i + 1) + ". " + value.RankName,
                            i % 2 == 0 ? -340 : 340, i < 2 ? 106 : -100, 103, ids);
                    }
                    break;
                case "exchange":
                    Example(page, "처음 받은 두 장", -360, 0, 140, 2, 12);
                    Example(page, "한 장 교체 예시", 360, 0, 140, 2, 10);
                    break;
                case "decisions":
                    Example(page, "첫 공개 · 개인 2장", -455, 0, 95, 2, 10);
                    Example(page, "두 번째 · 공용 추가", 0, 0, 95, 2, 10, 18);
                    Example(page, "최종 · 개인 추가", 455, 0, 95, 2, 10, 18, 26);
                    break;
                case "final_decisions":
                    DecisionExample(page, -450, "1 · 개인 2장", "계속하면 공용 카드 추가", -1, 2, 10);
                    DecisionExample(page, 0, "2 · 개인 2장 + 공용 1장", "계속하면 개인 카드 추가", 2, 2, 10, 18);
                    DecisionExample(page, 450, "3 · 개인 3장 + 공용 1장", LastGamble.Game.LaunchOptions.CurrentStage ? "교체 후 공개 또는 촛불 연장" : "교체 또는 유지 → 패 공개", 3, 2, 10, 26, 18);
                    break;
                case "short_ranks":
                    Example(page, "2장 · 페어", -470, 104, 83, 2, 10);
                    Example(page, "3장 · 트리플", 0, 104, 83, 2, 10, 18);
                    Example(page, "3장 · 스트레이트", 470, 104, 83, 1, 10, 19);
                    Example(page, "3장 · 플러시", -235, -91, 83, 24, 27, 31);
                    Example(page, "3장 · 운명의 행렬", 235, -91, 83, 9, 10, 11);
                    break;
                case "restore":
                    Example(page, "현재 패", -360, 0, 108, 2, 10, 18);
                    Example(page, "교체 전 카드 되찾기", 360, 0, 108, 2, 12, 18);
                    break;
                case "selection":
                    Example(page, "처음 받은 카드", -335, 0, 133, 2, 10, 12, 18);
                    Example(page, "남긴 조합 + 공용 카드", 335, 0, 133, 2, 10, 18, 26);
                    break;
                case "wild":
                    Example(page, "사신을 포함한 패", -335, 0, 133, 2, 10, 18, 32);
                    Example(page, "대체 예시 · 사신의 패", 335, 0, 133, 2, 10, 18, 26);
                    break;
                case "ammo":
                    for (int i = 0; i < 6; i++)
                        SigilIllustrations.Image(page, "Round", SigilIllustrations.Prop("RedRound"),
                            new Vector2((i - 2.5f) * 138f, 12), new Vector2(148, 213));
                    break;
                case "life":
                    for (int i = 0; i < 4; i++)
                    {
                        var icon = SigilIllustrations.Image(page, "Candle", SigilIllustrations.Prop("WaxCandle"),
                            new Vector2((i - 1.5f) * 188f, 12), new Vector2(198, 240));
                        if (i == 3) icon.color = new Color(.36f, .34f, .33f);
                    }
                    break;
                case "trade":
                    Example(page, "버렸던 카드", -460, 0, 152, 26);
                    Example(page, "대신 버릴 카드", 460, 0, 152, 12);
                    SigilIllustrations.Text(page, "Swap", "↔", Vector2.zero, new Vector2(100, 80), 58);
                    break;
                case "omen":
                    SigilIllustrations.Image(page, "Omen", _guideArt.OmenEye(), new Vector2(-185, 12), new Vector2(200, 144));
                    SigilIllustrations.Image(page, "UnknownBoard", _guideArt.Back, new Vector2(150, 12), new Vector2(153, 212));
                    break;
                case "four194":
                    Prop(page,"CigaretteSet","담배",-485);
                    Prop(page,"MatchBox","성냥",-162);
                    Prop(page,"TonicBottle","각성제",162);
                    SigilIllustrations.Image(page,"Seal",Resources.Load<Texture2D>("Fate1821/Sigil"),new Vector2(485,22),new Vector2(134,218));
                    SigilIllustrations.Text(page,"SealName","사신의 총알",new Vector2(485,-109),new Vector2(300,40),27);
                    break;
                case "items":
                    Prop(page, "CigaretteSet", "담배", -400);
                    Prop(page, "MatchBox", "성냥", 0);
                    Prop(page, "TonicBottle", "각성제", 400);
                    break;
            }
            return page.gameObject;
        }

        private void DecisionExample(Transform parent, float x, string title, string next, int board, params int[] ids)
        {
            SigilIllustrations.Text(parent, "Stage", title, new Vector2(x, 110), new Vector2(396, 42), 28);
            SigilIllustrations.Cards(parent, _guideArt, System.Array.ConvertAll(ids, id => new SigilCard(id)),
                new Vector2(x, 5), 83, board);
            SigilIllustrations.Text(parent, "Next", next, new Vector2(x, -93), new Vector2(420, 38), 24);
        }

        private void Example(Transform parent, string label, float x, float y, float size, params int[] ids)
        {
            var cards = System.Array.ConvertAll(ids, id => new SigilCard(id));
            SigilIllustrations.Cards(parent, _guideArt, cards, new Vector2(x, y + 12), size);
            SigilIllustrations.Text(parent, "Group", label, new Vector2(x, y - size * 9f / 13f - 14),
                new Vector2(600, 34), 25);
        }

        private static void Prop(Transform parent, string icon, string label, float x)
        {
            SigilIllustrations.Image(parent, icon, SigilIllustrations.Prop(icon), new Vector2(x, 22), new Vector2(225, 225));
            SigilIllustrations.Text(parent, "ItemName", label, new Vector2(x, -109), new Vector2(300, 40), 27);
        }

        internal static readonly int[][] RankExamples =
        {
            new[] {5, 13, 21, 29}, new[] {9, 10, 11, 12}, new[] {24, 26, 29, 31}, new[] {1, 10, 19, 28},
            new[] {4, 12, 20, 30}, new[] {1, 9, 22, 30}, new[] {3, 11, 17, 30}, new[] {0, 10, 21, 31}
        };
    }
}
