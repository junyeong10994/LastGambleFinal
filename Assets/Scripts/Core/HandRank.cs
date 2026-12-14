using System;

namespace LastGamble.Core
{
    public enum HandRank
    {
        None = 0,

        Pair = 1,

        Flush = 2,

        Straight = 3,

        StraightFlush = 4,

        Trips = 5,
    }

    public static class HandRankExtensions
    {
        public static string ToKoreanName(this HandRank rank)
        {
            switch (rank)
            {
                case HandRank.Trips:
                    return "사신의 패";
                case HandRank.StraightFlush:
                    return "촛불 행렬";
                case HandRank.Straight:
                    return "행렬";
                case HandRank.Flush:
                    return "동색";
                case HandRank.Pair:
                    return "쌍";
                case HandRank.None:
                    return "없음";
                default:
                    throw new ArgumentOutOfRangeException(nameof(rank), rank, null);
            }
        }
    }
}
