using System;
using System.Collections.Generic;

namespace LastGamble.Core
{
    public enum SigilRank
    {
        Isolated, Pair, TwoPair, Three, Straight, Flush, FullHouse, StraightFlush, Four
    }

    public static class SigilRankNames
    {
        public static string KoreanName(this SigilRank rank) => rank switch
        {
            SigilRank.Four => "사신의 패",
            SigilRank.StraightFlush => "운명의 행렬",
            SigilRank.FullHouse => "풀하우스",
            SigilRank.Flush => "플러시",
            SigilRank.Straight => "스트레이트",
            SigilRank.Three => "트리플",
            SigilRank.TwoPair => "투 페어",
            SigilRank.Pair => "페어",
            _ => "하이 카드"
        };
    }

    public readonly struct SigilHandValue : IComparable<SigilHandValue>
    {
        private readonly int _firstReaperFace;
        private readonly int _secondReaperFace;

        internal SigilHandValue(int score, int firstReaperFace, int secondReaperFace)
        {
            Score = score;
            _firstReaperFace = firstReaperFace;
            _secondReaperFace = secondReaperFace;
        }

        public int Score { get; }
        public SigilRank Rank => (SigilRank)(Score / 64);
        public int Sum => Score % 64;

        public string RankName => Rank.KoreanName();

        public SigilCard ResolvedFace(SigilCard card)
        {
            if (!card.IsReaper)
                return card;
            return new SigilCard(card.Id == SigilCard.NormalCount ? _firstReaperFace : _secondReaperFace);
        }

        public int CompareTo(SigilHandValue other) => Score.CompareTo(other.Score);
    }

    public sealed partial class SigilHandEvaluator
    {
        public const int CombinationCount = 46376;
        private static readonly int[,] s_choose = BuildCombinationTable();
        private readonly SigilHandValue[] _cache = new SigilHandValue[CombinationCount];

        public SigilHandValue Evaluate(SigilCard a, SigilCard b, SigilCard c, SigilCard d)
        {
            return EvaluateIds(a.Id, b.Id, c.Id, d.Id);
        }

        public SigilHandValue EvaluateDiscard(IReadOnlyList<SigilCard> own, int discard, SigilCard board) =>
            Evaluate(own[discard == 0 ? 1 : 0], own[discard <= 1 ? 2 : 1], own[discard <= 2 ? 3 : 2], board);

        // The evaluator and its cache belong to one match or simulation thread.
        internal SigilHandValue EvaluateIds(int a, int b, int c, int d)
        {
            Sort(ref a, ref b, ref c, ref d);
            if (a == b || b == c || c == d)
                throw new ArgumentException("같은 실물 카드를 한 패에 두 번 사용할 수 없습니다.");

            int key = a + s_choose[b, 2] + s_choose[c, 3] + s_choose[d, 4];
            SigilHandValue result = _cache[key];
            if (result.Score != 0)
                return result;

            if (d < SigilCard.NormalCount)
            {
                result = new SigilHandValue(Score(a, b, c, d), -1, -1);
            }
            else if (c < SigilCard.NormalCount)
            {
                int bestScore = 0;
                int bestFace = -1;
                for (int face = 0; face < SigilCard.NormalCount; face++)
                {
                    if (face == a || face == b || face == c)
                        continue;
                    int score = Score(a, b, c, face);
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestFace = face;
                    }
                }

                result = d == SigilCard.NormalCount
                    ? new SigilHandValue(bestScore, bestFace, -1)
                    : new SigilHandValue(bestScore, -1, bestFace);
            }
            else
            {
                int bestScore = 0;
                int first = -1;
                int second = -1;
                // Reaper IDs are sorted, so tied face pairs resolve in ascending face-ID order.
                for (int x = 0; x < SigilCard.NormalCount; x++)
                {
                    if (x == a || x == b)
                        continue;
                    for (int y = x + 1; y < SigilCard.NormalCount; y++)
                    {
                        if (y == a || y == b)
                            continue;
                        int score = Score(a, b, x, y);
                        if (score > bestScore)
                        {
                            bestScore = score;
                            first = x;
                            second = y;
                        }
                    }
                }

                result = new SigilHandValue(bestScore, first, second);
            }

            _cache[key] = result;
            return result;
        }

        private static int Score(int a, int b, int c, int d)
        {
            bool flush = (a / 8 == b / 8) && (a / 8 == c / 8) && (a / 8 == d / 8);
            a %= 8;
            b %= 8;
            c %= 8;
            d %= 8;
            Sort(ref a, ref b, ref c, ref d);
            bool straight = b == a + 1 && c == b + 1 && d == c + 1;
            SigilRank rank;
            if (a == d)
                rank = SigilRank.Four;
            else if (flush)
                rank = straight ? SigilRank.StraightFlush : SigilRank.Flush;
            else if (straight)
                rank = SigilRank.Straight;
            else if (a == c || b == d)
                rank = SigilRank.Three;
            else if (a == b && c == d)
                rank = SigilRank.TwoPair;
            else if (a == b || b == c || c == d)
                rank = SigilRank.Pair;
            else
                rank = SigilRank.Isolated;
            return 64 * (int)rank + a + b + c + d + 4;
        }

        private static void Sort(ref int a, ref int b, ref int c, ref int d)
        {
            SortPair(ref a, ref b);
            SortPair(ref c, ref d);
            SortPair(ref a, ref c);
            SortPair(ref b, ref d);
            SortPair(ref b, ref c);
        }

        private static void SortPair(ref int a, ref int b)
        {
            if (a > b)
                (a, b) = (b, a);
        }

        private static int[,] BuildCombinationTable()
        {
            var table = new int[SigilCard.Count, 5];
            for (int n = 0; n < SigilCard.Count; n++)
            {
                table[n, 0] = 1;
                for (int k = 1; k <= Math.Min(n, 4); k++)
                    table[n, k] = table[n - 1, k - 1] + table[n - 1, k];
            }

            return table;
        }
    }
}

