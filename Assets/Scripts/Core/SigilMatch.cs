using System;
using System.Collections.Generic;

namespace LastGamble.Core
{
    public readonly struct SharedShot
    {
        internal SharedShot(Seat shooter, int chamber, bool live)
        {
            Shooter = shooter;
            Chamber = chamber;
            IsLive = live;
        }

        public Seat Shooter { get; }
        public Seat Target => Shooter.Other();
        public int Chamber { get; }
        public bool IsLive { get; }
    }

    public sealed partial class SigilMatch
    {
        public const int InitialCandles = 4;
        public const int ReaperCandles = 5;
        public const int PrivateCards = 4;

        private readonly IRandom _cards;
        private readonly IRandom _cylinder;
        private readonly bool[] _rounds = new bool[Revolver.Chambers];
        private readonly SigilCard[][] _dealt = { new SigilCard[PrivateCards], new SigilCard[PrivateCards] };
        private readonly SigilHandValue[] _values = new SigilHandValue[2];
        private SigilCard _community;
        private int _next = Revolver.Chambers;
        public SigilMatch(int seed, OpponentId rival)
        {
            var seeder = new GameRandom(seed);
            _cards = new GameRandom(seeder.Next(int.MaxValue));
            _cylinder = new GameRandom(seeder.Next(int.MaxValue));
            _itemRandom = new GameRandom(seeder.Next(int.MaxValue));
            _itemStock[(int)Seat.Player] = (1 << ((int)SigilItemKind.TonicBottle + 1)) - 1;
            _itemStock[(int)Seat.Opponent] = rival == OpponentId.Reaper ? 0 : _itemStock[(int)Seat.Player];
            EnableFate(rival);
        }

        public CandleLedger Candles { get; private set; }
        public int HandNumber { get; private set; }
        public bool IsRevealed { get; private set; }
        public Seat? Winner { get; private set; }
        public bool ShotPending { get; private set; }
        public int Remaining => Revolver.Chambers - _next;
        public int LiveRemaining => -1;
        public int BlankRemaining => -1;
        public MatchOutcome Outcome => HP(Seat.Player) == 0 ? MatchOutcome.PlayerLost
            : HP(Seat.Opponent) == 0 ? MatchOutcome.PlayerWon : MatchOutcome.InProgress;

        public SigilCard Community => IsCommunityOpen ? _community : throw new InvalidOperationException("공용 카드 공개 전입니다.");

        public IReadOnlyList<SigilCard> GetCards(Seat seat) =>
            new ArraySegment<SigilCard>(_dealt[(int)seat], 0, _stagedCount);
        public SigilHandValue GetValue(Seat seat) => IsRevealed ? _values[(int)seat]
            : throw new InvalidOperationException("족보 공개 전입니다.");

        public void Reload()
        {
            if (!NeedsReload || ShotPending || Outcome != MatchOutcome.InProgress)
                throw new InvalidOperationException("대결 중 탄을 모두 소모했을 때만 장전합니다.");

            int live = _cylinder.Next(MinimumLiveRounds,6);
            for (int i = 0; i < _rounds.Length; i++)
                _rounds[i] = i < live;
            Deck.Shuffle(_rounds, _cylinder);

            _next = 0;
            if(Fate) { _loads++; _publicHits=_publicMisses=0; }
        }

        public void Deal()
        {
            if (Outcome != MatchOutcome.InProgress || NeedsReload || ShotPending || (HandNumber > 0 && !IsRevealed))
                throw new InvalidOperationException("이전 판의 판정과 발사, 필요한 재장전을 먼저 마치십시오.");

            var deck = new SigilCard[SigilCard.Count];
            for (int i = 0; i < deck.Length; i++)
                deck[i] = new SigilCard(i);
            Deck.Shuffle(deck, _cards);

            BeginStagedHand(deck);
        }

        private void CompleteShowdown()
        {
            int comparison = _values[0].CompareTo(_values[1]);
            Winner = comparison == 0 ? (Seat?)null : comparison > 0 ? Seat.Player : Seat.Opponent;
            ShotPending = Winner.HasValue;
            IsRevealed = true;
        }

        public SharedShot Fire(Seat shooter)=>Fire(shooter,false);
        public SharedShot Fire(Seat shooter,bool special)
        {
            if (!ShotPending || Winner != shooter || Remaining == 0 || Outcome != MatchOutcome.InProgress)
                throw new InvalidOperationException("현재 판의 승자만 한 번 발사할 수 있습니다.");

            if(special && !CanInvoke(shooter)) throw new InvalidOperationException();
            int chamber = _next++;
            bool live = _rounds[chamber];
            if (Fate)
            {
                LastSpecial=special;
                // Masked outcomes are never evidence, even retrospectively.
                if(!special){if(live)_publicHits++;else _publicMisses++;}
                if(special) _gift[(int)shooter]=false;
                live |= special;
                LastDamage=live ? FateRules.Damage(GetValue(shooter).Sum,special ? FateRules.SpecialTenths : Multiplier) : 0;
                _health[(int)shooter.Other()]=Math.Max(0,HP(shooter.Other())-LastDamage);
            }

            ShotPending = false;
            return new SharedShot(shooter, chamber, live);
        }
    }
}

