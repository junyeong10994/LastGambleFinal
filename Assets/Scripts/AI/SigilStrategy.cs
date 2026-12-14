using LastGamble.Core;

namespace LastGamble.AI
{
    public enum SigilStrategy
    {
        Housewife,
        Gangster,
        Businessman,
        Reaper
    }

    public static class SigilStrategies
    {
        public static SigilDiscardAI Create(SigilHandEvaluator evaluator, int seed, OpponentId role)
        {
            var strategy = role == OpponentId.Player3 ? SigilStrategy.Gangster
                : role == OpponentId.Player4 ? SigilStrategy.Businessman
                : role == OpponentId.Reaper ? SigilStrategy.Reaper : SigilStrategy.Housewife;
            int samples = strategy == SigilStrategy.Businessman ? 144
                : strategy == SigilStrategy.Reaper ? 256 : SigilDiscardAI.DefaultSamples;
            return new SigilDiscardAI(evaluator, new GameRandom(seed ^ 0x37C62B21), samples,
                new GameRandom(seed ^ 0x1B736A31), new GameRandom(seed ^ 0x69493821), strategy);
        }

        public static SigilDiscardAI CreatePlayer(SigilHandEvaluator evaluator, int seed) =>
            new SigilDiscardAI(evaluator, new GameRandom(seed ^ 0x12D4AC30),
                tradeRandom: new GameRandom(seed ^ 0x516B2D48), itemRandom: new GameRandom(seed ^ 0x17DF81C3));
    }
}
