using System;

namespace LastGamble.Core
{
    public sealed partial class SigilMatch
    {
        private readonly bool[] _tradeUsed = new bool[2];
        private readonly bool[] _tradedThisHand = new bool[2];
        public bool TradeEnabled => true;
        public bool IsCommunityOpen { get; private set; }
        public bool HasTrade(Seat seat) => TradeEnabled && !_tradeUsed[(int)seat];
        public bool TradedThisHand(Seat seat) => IsRevealed && _tradedThisHand[(int)seat];
    }
}
