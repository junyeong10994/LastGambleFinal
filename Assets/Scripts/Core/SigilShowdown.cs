using System.Collections.Generic;

namespace LastGamble.Core
{
    public sealed class SigilShowdown
    {
        private readonly SigilCard[] _cards;
        private readonly SigilHandValue _value;

        public SigilShowdown(SigilMatch match, Seat seat)
        {
            _value = match.GetValue(seat);
            HasCommunity = match.IsCommunityOpen;
            _cards = new SigilCard[match.ShowdownCards];
            int kept = 0;
            IReadOnlyList<SigilCard> source = match.GetCards(seat);
            for (int i = 0; i < source.Count; i++)
            {
                _cards[kept++] = source[i];
            }
            if (HasCommunity) _cards[kept++] = match.Community;
            if(match.ExtraBoard.HasValue) _cards[kept]=match.ExtraBoard.Value;
        }

        public int Count => _cards.Length;
        public bool HasCommunity { get; }

        public SigilCard Original(int index) => _cards[index];
        public SigilCard Face(int index) => _value.ResolvedFace(Original(index));

        // Zero is an unaccented card. Two pairs get two stable groups ordered by number.
        public int Group(int index)
        {
            switch (_value.Rank)
            {
                case SigilRank.Four:
                case SigilRank.StraightFlush:
                case SigilRank.Flush:
                case SigilRank.Straight:
                    return 1;
                case SigilRank.Isolated:
                    return 0;
            }

            int number = Face(index).Number;
            int count = 0;
            int lowest = number;
            for (int i = 0; i < _cards.Length; i++)
            {
                int other = Face(i).Number;
                if (other == number)
                    count++;
                if (other < lowest)
                    lowest = other;
            }

            if(_value.Rank==SigilRank.FullHouse) return count==3?1:2;
            if(count==1) return 0;
            if (_value.Rank == SigilRank.TwoPair)
                return number == lowest ? 1 : 2;
            return count >= (_value.Rank == SigilRank.Three ? 3 : 2) ? 1 : 0;
        }
    }
}

