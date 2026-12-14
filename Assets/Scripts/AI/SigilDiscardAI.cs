using System;
using LastGamble.Core;

namespace LastGamble.AI
{
    public sealed partial class SigilDiscardAI
    {
        public const int DefaultSamples = 96;
        private readonly SigilHandEvaluator _evaluator;
        private readonly IRandom _random;
        private readonly int _samples;
        private readonly SigilStrategy _strategy;
        private readonly IRandom _tradeRandom;
        private readonly IRandom _itemRandom;

        public SigilDiscardAI(SigilHandEvaluator evaluator, IRandom random, int samples = DefaultSamples,
            IRandom tradeRandom = null, IRandom itemRandom = null, SigilStrategy strategy = SigilStrategy.Housewife)
        {
            _evaluator = evaluator ?? throw new ArgumentNullException(nameof(evaluator));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            if (samples <= 0)
                throw new ArgumentOutOfRangeException(nameof(samples));
            _samples = samples;
            _strategy = strategy;
            _tradeRandom = tradeRandom ?? new GameRandom(48137);
            _itemRandom = itemRandom ?? new GameRandom(80131);
        }
    }
}
