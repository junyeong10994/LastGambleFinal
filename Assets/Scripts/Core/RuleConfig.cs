using System;

namespace LastGamble.Core
{
    public sealed class RuleConfig
    {
        public const int DefaultPlayerCandles = 4;
        public const int DefaultOpponentCandles = 4;
        public const int DefaultReaperCandles = 5;
        public const int DefaultStartingBullets = 2;
        public const int DefaultBulletsPerHand = 3;
        public const int DefaultBulletsAfterFold = 2;
        public const int DefaultMaxRaisesPerRound = 3;
        public const int DefaultFoldShotMaxLoad = 2;
        public const int DefaultMaxConsecutiveFolds = 2;

        public const int ChamberCount = 6;

        public const int RaiseAmount = 1;

        public RuleConfig(
            int playerCandles = DefaultPlayerCandles,
            int opponentCandles = DefaultOpponentCandles,
            int reaperCandles = DefaultReaperCandles,
            int startingBullets = DefaultStartingBullets,
            int bulletsPerHand = DefaultBulletsPerHand,
            int bulletsAfterFold = DefaultBulletsAfterFold,
            int maxRaisesPerRound = DefaultMaxRaisesPerRound,
            int foldShotMaxLoad = DefaultFoldShotMaxLoad,
            int maxConsecutiveFolds = DefaultMaxConsecutiveFolds)
        {
            if (maxConsecutiveFolds < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxConsecutiveFolds));
            }

            MaxConsecutiveFolds = maxConsecutiveFolds;
            if (foldShotMaxLoad < 0 || foldShotMaxLoad > ChamberCount)
            {
                throw new ArgumentOutOfRangeException(nameof(foldShotMaxLoad), "포기한 상대에게 넣을 수 있는 총알은 0~6발.");
            }

            FoldShotMaxLoad = foldShotMaxLoad;
            if (playerCandles < 1 || opponentCandles < 1 || reaperCandles < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(playerCandles), "시작 촛불은 1개 이상이어야 한다.");
            }

            if (startingBullets < 0 || bulletsPerHand < 0 || bulletsAfterFold < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(startingBullets), "총알 수는 0 이상이어야 한다.");
            }

            if (maxRaisesPerRound < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxRaisesPerRound));
            }

            PlayerCandles = playerCandles;
            OpponentCandles = opponentCandles;
            ReaperCandles = reaperCandles;
            StartingBullets = startingBullets;
            BulletsPerHand = bulletsPerHand;
            BulletsAfterFold = bulletsAfterFold;
            MaxRaisesPerRound = maxRaisesPerRound;
        }

        public int FoldShotMaxLoad { get; }

        public int MaxConsecutiveFolds { get; }

        public static RuleConfig Default => new RuleConfig();

        public int PlayerCandles { get; }

        public int OpponentCandles { get; }

        public int ReaperCandles { get; }

        public int StartingBullets { get; }

        public int BulletsPerHand { get; }

        public int BulletsAfterFold { get; }

        public int MaxRaisesPerRound { get; }

        public int GetOpponentCandles(OpponentId opponent)
        {
            return opponent == OpponentId.Reaper ? ReaperCandles : OpponentCandles;
        }

        public override string ToString()
        {
            return "촛불 " + PlayerCandles + "/" + OpponentCandles + "/" + ReaperCandles + ", 총알 시작 " + StartingBullets + " 판마다 +" + BulletsPerHand
                + " (포기 +" + BulletsAfterFold + "), 레이즈 " + MaxRaisesPerRound + "회, 포기한 상대에게 최대 " + FoldShotMaxLoad + "발, 포기는 " + MaxConsecutiveFolds + "판 연속까지";
        }
    }
}
