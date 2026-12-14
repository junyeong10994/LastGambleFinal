using System;

namespace LastGamble.Core
{
    public interface IRandom
    {
        int Next(int maxExclusive);

        int Next(int minInclusive, int maxExclusive);

        double NextDouble();
    }

    public sealed class GameRandom : IRandom
    {
        private readonly Random _random;

        public GameRandom() : this(Environment.TickCount)
        {
        }

        public GameRandom(int seed)
        {
            Seed = seed;
            _random = new Random(seed);
        }

        public int Seed { get; }

        public int Next(int maxExclusive)
        {
            return _random.Next(maxExclusive);
        }

        public int Next(int minInclusive, int maxExclusive)
        {
            return _random.Next(minInclusive, maxExclusive);
        }

        public double NextDouble()
        {
            return _random.NextDouble();
        }
    }
}
