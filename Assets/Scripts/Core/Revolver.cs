using System;
using System.Collections.Generic;

namespace LastGamble.Core
{
    public static class Revolver
    {
        public const int Chambers = RuleConfig.ChamberCount;

        public static bool[] Load(int loaded, IRandom random)
        {
            if (loaded < 0 || loaded > Chambers)
            {
                throw new ArgumentOutOfRangeException(nameof(loaded), loaded, "장전은 0~" + Chambers + "발.");
            }

            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            var order = new int[Chambers];
            for (int i = 0; i < Chambers; i++)
            {
                order[i] = i;
            }

            for (int i = Chambers - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }

            var chambers = new bool[Chambers];
            for (int i = 0; i < loaded; i++)
            {
                chambers[order[i]] = true;
            }

            return chambers;
        }

        public static double HitChance(int loaded, int pulls = 1)
        {
            if (loaded <= 0 || pulls <= 0)
            {
                return 0d;
            }

            loaded = Math.Min(loaded, Chambers);
            pulls = Math.Min(pulls, Chambers);
            return 1d - Choose(Chambers - loaded, pulls) / Choose(Chambers, pulls);
        }

        public static double AllHitChance(int loaded, int pulls)
        {
            if (loaded <= 0 || pulls <= 0)
            {
                return 0d;
            }

            loaded = Math.Min(loaded, Chambers);
            pulls = Math.Min(pulls, Chambers);
            return Choose(loaded, pulls) / Choose(Chambers, pulls);
        }

        public static double ExpectedHits(int loaded, int pulls = 1)
        {
            if (loaded <= 0 || pulls <= 0)
            {
                return 0d;
            }

            return Math.Min(pulls, Chambers) * Math.Min(loaded, Chambers) / (double)Chambers;
        }

        private static double Choose(int n, int k)
        {
            if (k < 0 || k > n)
            {
                return 0d;
            }

            double result = 1d;
            for (int i = 1; i <= k; i++)
            {
                result = result * (n - k + i) / i;
            }

            return result;
        }
    }

    public sealed class ShotResult
    {
        private readonly List<bool> _pulls;

        internal ShotResult(Seat shooter, int loaded, bool[] chambers, int startChamber, List<bool> pulls, int candlesLost, bool usedStimulant)
        {
            Shooter = shooter;
            Loaded = loaded;
            Chambers = chambers;
            StartChamber = startChamber;
            _pulls = pulls;
            CandlesLost = candlesLost;
            UsedStimulant = usedStimulant;
        }

        public Seat Shooter { get; }

        public Seat Target => Shooter.Other();

        public int Loaded { get; }

        public IReadOnlyList<bool> Chambers { get; }

        public int StartChamber { get; }

        public IReadOnlyList<bool> Pulls => _pulls;

        public int Hits
        {
            get
            {
                int hits = 0;
                foreach (bool pull in _pulls)
                {
                    if (pull)
                    {
                        hits++;
                    }
                }

                return hits;
            }
        }

        public int CandlesLost { get; }

        public bool UsedStimulant { get; }

        public override string ToString()
        {
            var text = new System.Text.StringBuilder();
            text.Append(Shooter).Append(" → ").Append(Target).Append(' ').Append(Loaded).Append("발 장전, ");
            for (int i = 0; i < _pulls.Count; i++)
            {
                text.Append(i == 0 ? string.Empty : " / ").Append(_pulls[i] ? "탕" : "딸깍");
            }

            return text.ToString();
        }
    }
}
