using System;
using System.Collections.Generic;

namespace LastGamble.Core
{
    public sealed partial class SigilHandEvaluator
    {
        private readonly SigilHandValue[] _pairs = new SigilHandValue[561];
        private readonly SigilHandValue[] _triples = new SigilHandValue[5984];

        public SigilHandValue EvaluateHand(IReadOnlyList<SigilCard> own,SigilCard? board = null)
        {
            if (own == null) throw new ArgumentNullException(nameof(own));
            if (own.Count == 5 && !board.HasValue) return EvaluateFive(own[0],own[1],own[2],own[3],own[4]);
            if (own.Count == 2) return EvaluateShort(own[0],own[1],board);
            if (own.Count == 3 && board.HasValue) return Evaluate(own[0],own[1],own[2],board.Value);
            if (own.Count == 3) return EvaluateShort(own[0],own[1],own[2]);
            if (own.Count == 4 && !board.HasValue) return Evaluate(own[0],own[1],own[2],own[3]);
            throw new ArgumentException("판정할 패에는 2~5장이 필요합니다.",nameof(own));
        }

        public SigilHandValue EvaluateShort(SigilCard first,SigilCard second,SigilCard? third = null)
            => EvaluateShortIds(first.Id,second.Id,third?.Id ?? -1);

        public SigilHandValue EvaluateShortIds(int a,int b,int c = -1)
        {
            if ((uint)a >= SigilCard.Count || (uint)b >= SigilCard.Count || c < -1 || c >= SigilCard.Count)
                throw new ArgumentOutOfRangeException(nameof(a),"유효한 카드 ID가 필요합니다.");
            bool three = c >= 0;
            SortPair(ref a,ref b);
            if (three)
            {
                SortPair(ref b,ref c);
                SortPair(ref a,ref b);
            }
            if (a == b || b == c)
                throw new ArgumentException("같은 실물 카드를 한 패에 두 번 사용할 수 없습니다.");

            int key = a + s_choose[b,2] + (three ? s_choose[c,3] : 0);
            var cache = three ? _triples : _pairs;
            if (cache[key].Score != 0) return cache[key];
            if ((three ? c : b) < SigilCard.NormalCount)
                return cache[key] = new SigilHandValue(ScoreShort(a,b,c),-1,-1);

            int wild = b >= SigilCard.NormalCount && three ? 2 : a >= SigilCard.NormalCount ? 2 : 1;
            int best = 0, xFace = -1, yFace = -1;
            for (int x = 0; x < SigilCard.NormalCount; x++)
            {
                if (x == a || x == b) continue;
                if (wild == 1)
                {
                    int score = three ? ScoreShort(a,b,x) : ScoreShort(a,x,-1);
                    if (score > best) { best = score; xFace = x; }
                    continue;
                }
                for (int y = x + 1; y < SigilCard.NormalCount; y++)
                {
                    if (y == a) continue;
                    int score = three ? ScoreShort(a,x,y) : ScoreShort(x,y,-1);
                    if (score > best) { best = score; xFace = x; yFace = y; }
                }
            }
            if (wild == 1 && (three ? c : b) > SigilCard.NormalCount)
                return cache[key] = new SigilHandValue(best,-1,xFace);
            return cache[key] = new SigilHandValue(best,xFace,yFace);
        }

        private static int ScoreShort(int a,int b,int c)
        {
            bool three = c >= 0;
            bool flush = three && a / 8 == b / 8 && b / 8 == c / 8;
            a %= 8;
            b %= 8;
            if (!three) return (a == b ? 64 * (int)SigilRank.Pair : 0) + a + b + 2;
            c %= 8;
            SortPair(ref a,ref b);
            SortPair(ref b,ref c);
            SortPair(ref a,ref b);
            bool straight = b == a + 1 && c == b + 1;
            SigilRank rank = flush ? (straight ? SigilRank.StraightFlush : SigilRank.Flush)
                : straight ? SigilRank.Straight : a == c ? SigilRank.Three
                : a == b || b == c ? SigilRank.Pair : SigilRank.Isolated;
            return 64 * (int)rank + a + b + c + 3;
        }
    }
}
