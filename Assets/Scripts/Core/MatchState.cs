using System;
using System.Collections.Generic;

namespace LastGamble.Core
{
    public enum OpponentId
    {
        Player2 = 0,
        Player3 = 1,
        Player4 = 2,
        Reaper = 3,
    }

    public enum MatchOutcome
    {
        InProgress,
        PlayerWon,
        PlayerLost,
    }

    public sealed class MatchConfig
    {
        public MatchConfig(int playerStartingCandles, int opponentStartingCandles, bool communityAfterSecondBetting, bool itemsEnabled = true, RuleConfig rules = null)
        {
            ItemsEnabled = itemsEnabled;
            if (playerStartingCandles < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(playerStartingCandles), playerStartingCandles, "시작 촛불은 1개 이상이어야 한다.");
            }

            if (opponentStartingCandles < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(opponentStartingCandles), opponentStartingCandles, "시작 촛불은 1개 이상이어야 한다.");
            }

            PlayerStartingCandles = playerStartingCandles;
            OpponentStartingCandles = opponentStartingCandles;
            CommunityAfterSecondBetting = communityAfterSecondBetting;
            Rules = rules ?? RuleConfig.Default;
        }

        public int PlayerStartingCandles { get; }

        public int OpponentStartingCandles { get; }

        public bool CommunityAfterSecondBetting { get; }

        public bool ItemsEnabled { get; }

        public RuleConfig Rules { get; }

        public static MatchConfig For(OpponentId opponent, RuleConfig rules = null)
        {
            rules = rules ?? RuleConfig.Default;
            return new MatchConfig(rules.PlayerCandles, rules.GetOpponentCandles(opponent), opponent == OpponentId.Reaper, true, rules);
        }
    }
}
