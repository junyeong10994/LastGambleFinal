using System;
using System.Collections.Generic;

namespace LastGamble.Core
{
    public enum CardColor
    {
        White = 0,
        Black = 1,
    }

    public readonly struct CardFace : IEquatable<CardFace>
    {
        public CardFace(int number, CardColor color)
        {
            if (number < Card.MinNumber || number > Card.MaxNumber)
            {
                throw new ArgumentOutOfRangeException(nameof(number), number, "카드 숫자는 1~10이어야 한다.");
            }

            Number = number;
            Color = color;
        }

        public int Number { get; }

        public CardColor Color { get; }

        public bool Equals(CardFace other)
        {
            return Number == other.Number && Color == other.Color;
        }

        public override bool Equals(object obj)
        {
            return obj is CardFace other && Equals(other);
        }

        public override int GetHashCode()
        {
            return Number * 2 + (int)Color;
        }

        public static bool operator ==(CardFace a, CardFace b)
        {
            return a.Equals(b);
        }

        public static bool operator !=(CardFace a, CardFace b)
        {
            return !a.Equals(b);
        }

        public override string ToString()
        {
            return (Color == CardColor.White ? "W" : "B") + Number;
        }
    }

    public sealed class Card : IEquatable<Card>
    {
        public const int MinNumber = 1;
        public const int MaxNumber = 10;
        public const int ReaperCount = 2;
        public const int TotalCount = MaxNumber * 2 + ReaperCount;

        private const int FirstReaperId = MaxNumber * 2;

        private static readonly Card[] s_all = CreateAll();

        private Card(int id)
        {
            Id = id;
            IsReaper = id >= FirstReaperId;
            Number = IsReaper ? 0 : id % MaxNumber + 1;
            Color = IsReaper || id < MaxNumber ? CardColor.White : CardColor.Black;
        }

        public int Id { get; }

        public bool IsReaper { get; }

        public int Number { get; }

        public CardColor Color { get; }

        public CardFace Face
        {
            get
            {
                if (IsReaper)
                {
                    throw new InvalidOperationException("사신 카드에는 정해진 앞면이 없다.");
                }

                return new CardFace(Number, Color);
            }
        }

        public string DisplayName
        {
            get
            {
                if (IsReaper)
                {
                    return "사신";
                }

                return (Color == CardColor.White ? "흰 " : "검 ") + Number;
            }
        }

        public static IReadOnlyList<Card> All => s_all;

        public static Card Of(int number, CardColor color)
        {
            if (number < MinNumber || number > MaxNumber)
            {
                throw new ArgumentOutOfRangeException(nameof(number), number, "카드 숫자는 1~10이어야 한다.");
            }

            return s_all[(int)color * MaxNumber + number - 1];
        }

        public static Card White(int number)
        {
            return Of(number, CardColor.White);
        }

        public static Card Black(int number)
        {
            return Of(number, CardColor.Black);
        }

        public static Card Reaper(int index = 0)
        {
            if (index < 0 || index >= ReaperCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "사신 카드 index는 0 또는 1이어야 한다.");
            }

            return s_all[FirstReaperId + index];
        }

        public static Card FromId(int id)
        {
            if (id < 0 || id >= TotalCount)
            {
                throw new ArgumentOutOfRangeException(nameof(id), id, "카드 Id는 0~21이어야 한다.");
            }

            return s_all[id];
        }

        public bool Equals(Card other)
        {
            return other != null && other.Id == Id;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as Card);
        }

        public override int GetHashCode()
        {
            return Id;
        }

        public override string ToString()
        {
            if (IsReaper)
            {
                return "R" + (Id - FirstReaperId + 1);
            }

            return Face.ToString();
        }

        private static Card[] CreateAll()
        {
            var cards = new Card[TotalCount];
            for (int id = 0; id < TotalCount; id++)
            {
                cards[id] = new Card(id);
            }

            return cards;
        }
    }
}
