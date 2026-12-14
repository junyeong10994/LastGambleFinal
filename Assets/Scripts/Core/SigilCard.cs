using System;

namespace LastGamble.Core
{
    public enum CardSuit { Candle, Chain, Eye, Mask, Reaper }

    public readonly struct SigilCard
    {
        public const int NumberCount = 8;
        public const int NormalCount = 32;
        public const int Count = 34;

        public SigilCard(int id)
        {
            if (id < 0 || id >= Count)
                throw new ArgumentOutOfRangeException(nameof(id));
            Id = id;
        }

        public int Id { get; }
        public bool IsReaper => Id >= NormalCount;
        public int Number => IsReaper ? 0 : Id % NumberCount + 1;
        public CardSuit Suit => IsReaper ? CardSuit.Reaper : (CardSuit)(Id / NumberCount);
        public string Label => IsReaper ? "사신" : SuitName + " " + Number;

        public string SuitName => Suit switch
        {
            CardSuit.Candle => "촛불",
            CardSuit.Chain => "사슬",
            CardSuit.Eye => "눈",
            CardSuit.Mask => "가면",
            _ => "사신"
        };

        public static SigilCard Of(CardSuit suit, int number)
        {
            if ((int)suit < 0 || (int)suit >= (int)CardSuit.Reaper)
                throw new ArgumentOutOfRangeException(nameof(suit));
            if (number < 1 || number > NumberCount)
                throw new ArgumentOutOfRangeException(nameof(number));
            return new SigilCard((int)suit * NumberCount + number - 1);
        }

        public override string ToString() => Label;
    }
}

