using System;
using System.Collections.Generic;

namespace LastGamble.Core
{
    public enum ItemType
    {
        Lighter = 0,

        Cigarette = 1,

        Stimulant = 2,
    }

    public static class ItemTypeExtensions
    {
        public static readonly ItemType[] All = { ItemType.Lighter, ItemType.Cigarette, ItemType.Stimulant };

        public static string ToKoreanName(this ItemType item)
        {
            switch (item)
            {
                case ItemType.Lighter:
                    return "라이터";
                case ItemType.Cigarette:
                    return "담배";
                default:
                    return "각성제";
            }
        }

        public static string Describe(this ItemType item)
        {
            switch (item)
            {
                case ItemType.Lighter:
                    return "꺼진 촛불 1개를 다시 켠다";
                case ItemType.Cigarette:
                    return "상대 카드 1장을 몰래 본다";
                default:
                    return "이겨서 쏠 때 방아쇠를 한 번 더 당긴다";
            }
        }

        public static bool IsBettingItem(this ItemType item)
        {
            return item != ItemType.Stimulant;
        }
    }

    public sealed class ItemConfig
    {
        public const int Unlimited = 0;

        public const int DefaultMaxHeld = 3;

        public ItemConfig(double cigaretteWeight, double stimulantWeight, double lighterWeight, int maxHeld = DefaultMaxHeld)
        {
            if (cigaretteWeight < 0 || stimulantWeight < 0 || lighterWeight < 0 || cigaretteWeight + stimulantWeight + lighterWeight <= 0)
            {
                throw new ArgumentException("아이템 확률은 0 이상이고 합이 0보다 커야 한다.");
            }

            if (maxHeld < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxHeld));
            }

            double total = cigaretteWeight + stimulantWeight + lighterWeight;
            CigaretteChance = cigaretteWeight / total;
            StimulantChance = stimulantWeight / total;
            LighterChance = lighterWeight / total;
            MaxHeld = maxHeld;
        }

        public static ItemConfig Default => new ItemConfig(0.3, 0.5, 0.2);

        public double CigaretteChance { get; }

        public double StimulantChance { get; }

        public double LighterChance { get; }

        public int MaxHeld { get; }

        public ItemType Roll(IRandom random)
        {
            double roll = random.NextDouble();
            if (roll < CigaretteChance)
            {
                return ItemType.Cigarette;
            }

            return roll < CigaretteChance + StimulantChance ? ItemType.Stimulant : ItemType.Lighter;
        }
    }

    public readonly struct ItemGrant
    {
        public ItemGrant(Seat seat, ItemType item, bool kept)
        {
            Seat = seat;
            Item = item;
            Kept = kept;
        }

        public Seat Seat { get; }

        public ItemType Item { get; }

        public bool Kept { get; }
    }

    public readonly struct ItemUse
    {
        public ItemUse(Seat seat, ItemType item, Card peekedCard, int peekedIndex)
        {
            Seat = seat;
            Item = item;
            PeekedCard = peekedCard;
            PeekedIndex = peekedIndex;
        }

        public Seat Seat { get; }

        public ItemType Item { get; }

        public Card PeekedCard { get; }

        public int PeekedIndex { get; }
    }

    public sealed class ItemInventory
    {
        private readonly List<ItemType>[] _held = { new List<ItemType>(), new List<ItemType>() };

        public ItemInventory(int maxHeld = ItemConfig.DefaultMaxHeld)
        {
            if (maxHeld < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxHeld));
            }

            MaxHeld = maxHeld;
        }

        public int MaxHeld { get; }

        public IReadOnlyList<ItemType> Get(Seat seat)
        {
            return _held[(int)seat];
        }

        public bool Contains(Seat seat, ItemType item)
        {
            return _held[(int)seat].Contains(item);
        }

        public int Count(Seat seat, ItemType item)
        {
            int count = 0;
            foreach (ItemType held in _held[(int)seat])
            {
                if (held == item)
                {
                    count++;
                }
            }

            return count;
        }

        public bool TryAdd(Seat seat, ItemType item)
        {
            List<ItemType> held = _held[(int)seat];
            if (MaxHeld > 0 && held.Count >= MaxHeld)
            {
                return false;
            }

            held.Add(item);
            return true;
        }

        public bool Remove(Seat seat, ItemType item)
        {
            return _held[(int)seat].Remove(item);
        }

        public bool IsFull(Seat seat)
        {
            return MaxHeld > 0 && _held[(int)seat].Count >= MaxHeld;
        }

        public bool Replace(Seat seat, ItemType discard, ItemType take)
        {
            List<ItemType> held = _held[(int)seat];
            int index = held.IndexOf(discard);
            if (index < 0)
            {
                return false;
            }

            held[index] = take;
            return true;
        }
    }
}
