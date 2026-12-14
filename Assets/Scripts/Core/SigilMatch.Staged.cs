using System;

namespace LastGamble.Core
{
    public enum SigilStage { None, Exchange, Items, FirstReveal, CommunityDeal, Trade, SecondReveal, FinalDeal, Showdown, FinalExchange, FinalReveal }
    public enum SigilReplacementKind { Basic, Tonic, Final }

    public readonly struct SigilReplacement
    {
        internal SigilReplacement(int slot, SigilCard oldCard, SigilCard newCard, SigilReplacementKind kind)
        {
            Slot = slot;
            OldCard = oldCard;
            NewCard = newCard;
            Kind = kind;
        }

        public int Slot { get; }
        public SigilCard OldCard { get; }
        public SigilCard NewCard { get; }
        public SigilReplacementKind Kind { get; }
    }

    public sealed partial class SigilMatch
    {
        public const int OpeningCards = 2;
        public const int FinalPrivateCards = 3;
        public const int FinalExchangeAllowance = 2;
        private readonly SigilReplacement?[,] _replacement = new SigilReplacement?[2,3];
        private readonly int[] _finalExchanges = { FinalExchangeAllowance, FinalExchangeAllowance };
        private readonly ulong[] _knownExcluded = new ulong[2];
        private SigilCard[] _stagedDeck;
        private int _stagedCount;
        private int _stagedDraw;

        public bool StagedRules => true;
        public bool FinalExchangeEnabled => true;
        private int MinimumLiveRounds => Rival == OpponentId.Reaper ? 2 : 3;
        public SigilStage Stage { get; private set; }
        public bool NeedsReload => Remaining == 0 && Outcome == MatchOutcome.InProgress;
        public int ShowdownCards => IsRevealed ? _stagedCount + (ExtraBoard.HasValue ? 1 : 0) + (IsCommunityOpen ? 1 : 0) : 0;

        public SigilReplacement? GetReplacement(Seat seat,SigilReplacementKind kind) => _replacement[(int)seat,(int)kind];
        public SigilReplacement? LatestReplacement(Seat seat) =>
            GetReplacement(seat,SigilReplacementKind.Tonic) ?? GetReplacement(seat,SigilReplacementKind.Basic);
        public ulong KnownExcludedCards(Seat seat) => _knownExcluded[(int)seat];
        public bool CanRestore(Seat seat) => Stage == SigilStage.Trade && HasTrade(seat) && LatestReplacement(seat).HasValue;

        public int FinalExchangesRemaining(Seat seat) => FinalExchangeEnabled ? _finalExchanges[(int)seat] : 0;

        public bool CanUseFinalExchange(Seat seat) =>
            Stage == SigilStage.FinalExchange && FinalExchangesRemaining(seat) > 0;

        private void BeginStagedHand(SigilCard[] deck)
        {
            _stagedDeck = deck;
            ExtraBoard=null;
            LastDamage=0;
            LastSpecial=false;
            _stagedDraw = 0;
            _stagedCount = OpeningCards;
            Array.Clear(_replacement,0,_replacement.Length);
            Array.Clear(_knownExcluded,0,_knownExcluded.Length);
            Array.Clear(_tradedThisHand,0,_tradedThisHand.Length);
            IsRevealed = IsCommunityOpen = false;
            Winner = null;
            ResetItemWindow();
            for (int slot = 0; slot < OpeningCards; slot++)
            {
                _dealt[(int)Seat.Player][slot] = DrawStagedCard();
                _dealt[(int)Seat.Opponent][slot] = DrawStagedCard();
            }
            HandNumber++;
            Stage = SigilStage.Exchange;
        }

        public void ResolveExchange(int? playerSlot,int? opponentSlot)
        {
            RequireStage(SigilStage.Exchange);
            ValidateExchangeSlot(playerSlot);
            ValidateExchangeSlot(opponentSlot);
            if (playerSlot.HasValue) SwapStagedCard(Seat.Player,playerSlot.Value,SigilReplacementKind.Basic);
            if (opponentSlot.HasValue) SwapStagedCard(Seat.Opponent,opponentSlot.Value,SigilReplacementKind.Basic);
            Stage = ItemsEnabled ? SigilStage.Items : SigilStage.FirstReveal;
        }

        public void ResolveReveal(bool player,bool opponent,SigilHandEvaluator evaluator)
        {
            if (evaluator == null) throw new ArgumentNullException(nameof(evaluator));
            bool first = Stage == SigilStage.FirstReveal;
            RequireStage(first ? SigilStage.FirstReveal : SigilStage.SecondReveal);
            if (player && opponent)
                ResolveStagedShowdown(evaluator);
            else
                Stage = first ? SigilStage.CommunityDeal : SigilStage.FinalDeal;
        }

        public void DealCommunity()
        {
            RequireStage(SigilStage.CommunityDeal);
            _community = DrawStagedCard();
            IsCommunityOpen = true;
            Stage = SigilStage.Trade;
        }

        public void ResolveRestore(bool player,bool opponent)
        {
            RequireStage(SigilStage.Trade);
            if ((player && !CanRestore(Seat.Player)) || (opponent && !CanRestore(Seat.Opponent)))
                throw new InvalidOperationException("해당 판에 되찾을 카드와 거래 기회가 필요합니다.");

            if (player) RestoreStagedCard(Seat.Player);
            if (opponent) RestoreStagedCard(Seat.Opponent);
            Stage = SigilStage.SecondReveal;
        }

        public void DealFinalCards()
        {
            RequireStage(SigilStage.FinalDeal);
            if (_stagedCount != OpeningCards)
                throw new InvalidOperationException("추가 개인 카드는 한 번만 배분합니다.");
            _dealt[(int)Seat.Player][OpeningCards] = DrawStagedCard();
            _dealt[(int)Seat.Opponent][OpeningCards] = DrawStagedCard();
            _stagedCount = FinalPrivateCards;
            if (FinalExchangeEnabled) Stage = SigilStage.FinalExchange;
        }

        public void ResolveFinalExchange(int? playerSlot, int? opponentSlot)
        {
            RequireStage(SigilStage.FinalExchange);
            ValidateFinalExchange(Seat.Player, playerSlot);
            ValidateFinalExchange(Seat.Opponent, opponentSlot);
            ApplyFinalExchange(Seat.Player, playerSlot);
            ApplyFinalExchange(Seat.Opponent, opponentSlot);
            Stage = SigilStage.FinalReveal;
        }

        private void ValidateFinalExchange(Seat seat, int? slot)
        {
            if (!slot.HasValue) return;
            if ((uint)slot.Value >= FinalPrivateCards)
                throw new ArgumentOutOfRangeException(nameof(slot));
            if (!CanUseFinalExchange(seat))
                throw new InvalidOperationException("마지막 교체 기회가 없습니다.");
        }

        private void ApplyFinalExchange(Seat seat, int? slot)
        {
            if (!slot.HasValue) return;
            ExpireInspection(seat);
            SwapStagedCard(seat, slot.Value, SigilReplacementKind.Final);
            _finalExchanges[(int)seat]--;
        }

        public void FinishFinalShowdown(SigilHandEvaluator evaluator)
        {
            RequireStage(FinalExchangeEnabled ? SigilStage.FinalReveal : SigilStage.FinalDeal);
            if (_stagedCount != FinalPrivateCards)
                throw new InvalidOperationException("추가 카드 배분이 필요합니다.");
            ResolveStagedShowdown(evaluator ?? throw new ArgumentNullException(nameof(evaluator)));
        }

        private void ResolveStagedShowdown(SigilHandEvaluator evaluator)
        {
            SigilCard? board = IsCommunityOpen ? _community : (SigilCard?)null;
            _values[0] = evaluator.EvaluateHand(GetCards(Seat.Player),board);
            _values[1] = evaluator.EvaluateHand(GetCards(Seat.Opponent),board);
            Stage = SigilStage.Showdown;
            CompleteShowdown();
        }

        private void SwapStagedCard(Seat seat,int slot,SigilReplacementKind kind)
        {
            int side = (int)seat;
            var old = _dealt[side][slot];
            var next = DrawStagedCard();
            _replacement[side,(int)kind] = new SigilReplacement(slot,old,next,kind);
            _knownExcluded[side] |= 1UL << old.Id;
            _dealt[side][slot] = next;
        }

        private void RestoreStagedCard(Seat seat)
        {
            int side = (int)seat;
            var replacement = LatestReplacement(seat).Value;
            _knownExcluded[side] &= ~(1UL << replacement.OldCard.Id);
            _knownExcluded[side] |= 1UL << replacement.NewCard.Id;
            _dealt[side][replacement.Slot] = replacement.OldCard;
            _tradeUsed[side] = _tradedThisHand[side] = true;
            ExpireInspection(seat);
            // The clue described the card at the time of inspection. Keep it private,
            // but do not let the other seat's private card change invalidate it in its UI.
        }

        private SigilCard DrawStagedCard() => _stagedDeck[_stagedDraw++];

        private void RequireStage(SigilStage required)
        {
            if (!StagedRules || Stage != required)
                throw new InvalidOperationException($"현재 승부 단계는 {Stage}입니다.");
        }

        private static void ValidateExchangeSlot(int? slot)
        {
            if (slot.HasValue && (uint)slot.Value >= OpeningCards)
                throw new ArgumentOutOfRangeException(nameof(slot));
        }
    }
}
