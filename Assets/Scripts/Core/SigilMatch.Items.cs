using System;

namespace LastGamble.Core
{
    public enum SigilItemKind { CigaretteSet, MatchBox, TonicBottle }

    public readonly struct SigilItemChoice
    {
        public SigilItemChoice(SigilItemKind kind, int slot = -1) { Kind = kind; Slot = slot; }
        public SigilItemKind Kind { get; }
        public int Slot { get; }
    }

    public sealed partial class SigilMatch
    {
        private readonly int[] _itemStock = new int[2];
        private readonly SigilCard?[] _itemClue = new SigilCard?[2];
        private readonly IRandom _itemRandom;
        public bool ItemsEnabled => true;
        public bool FlexibleItems => true;
        private int _spentItems;
        public bool UsedItemThisHand(Seat seat) => (_spentItems & (1 << (int)seat)) != 0;
        private bool AtItemDecision => Stage == SigilStage.Items || Stage == SigilStage.FirstReveal
            || Stage == SigilStage.SecondReveal || Stage == SigilStage.FinalExchange || Stage == SigilStage.FinalReveal;
        public bool ItemWindowOpen => HandNumber > 0 && !IsRevealed && AtItemDecision
            && Outcome == MatchOutcome.InProgress && _spentItems != 3;

        public bool HasItem(Seat seat, SigilItemKind item) =>
            (uint)item <= (uint)SigilItemKind.TonicBottle && (_itemStock[(int)seat] & (1 << (int)item)) != 0;

        public bool CanUseItem(Seat seat, SigilItemKind item) => ItemWindowOpen && !UsedItemThisHand(seat) && HasItem(seat,item)
            && (!Fate || item!=SigilItemKind.TonicBottle || HP(seat)>0 && HP(seat)<MaxHP(seat))
            && (item != SigilItemKind.MatchBox || ((Fate || Candles.Get(seat) > 0) && Candles.CanRelight(seat)));

        public SigilCard? GetItemClue(Seat seat) => !IsRevealed ? _itemClue[(int)seat] : null;

        private void ResetItemWindow()
        {
            _spentItems = 0;
            Array.Clear(_itemClue,0,_itemClue.Length);
        }

        // Validate both sealed decisions before changing any public or private state.
        public bool TryResolveItems(SigilItemChoice? player, SigilItemChoice? opponent)
        {
            if (!ItemWindowOpen || !ValidItemChoice(Seat.Player,player) || !ValidItemChoice(Seat.Opponent,opponent))
                return false;

            for (int order = (int)SigilItemKind.TonicBottle; order >= (int)SigilItemKind.CigaretteSet; order--)
            {
                var kind = (SigilItemKind)order;
                if (player.HasValue && player.Value.Kind == kind) UseItem(Seat.Player,player.Value);
                if (opponent.HasValue && opponent.Value.Kind == kind) UseItem(Seat.Opponent,opponent.Value);
            }
            if (StagedRules && Stage == SigilStage.Items) Stage = SigilStage.FirstReveal;
            return true;
        }

        private bool ValidItemChoice(Seat seat, SigilItemChoice? choice) => !choice.HasValue
            || (CanUseItem(seat,choice.Value.Kind) && choice.Value.Slot == -1);

        private void UseItem(Seat seat, SigilItemChoice choice)
        {
            int side = (int)seat;
            _spentItems |= 1 << side;
            switch (choice.Kind)
            {
                case SigilItemKind.TonicBottle:
                    _health[side] = Math.Min(MaxHP(seat), HP(seat) + FateRules.Heal);
                    break;
                case SigilItemKind.MatchBox:
                    Candles.Relight(seat);
                    break;
                case SigilItemKind.CigaretteSet:
                    _itemClue[side] = _dealt[(int)seat.Other()][_itemRandom.Next(_stagedCount)];
                    break;
            }
            _itemStock[side] &= ~(1 << (int)choice.Kind);
        }
    }
}
