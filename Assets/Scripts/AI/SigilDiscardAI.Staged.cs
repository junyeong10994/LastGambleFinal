using System;
using System.Collections.Generic;
using LastGamble.Core;

namespace LastGamble.AI
{
    public sealed partial class SigilDiscardAI
    {
        public int? ChooseExchange(IReadOnlyList<SigilCard> own,ulong excluded = 0)
        {
            var gain = ExchangeGain(own,excluded,_random);
            float threshold = _strategy == SigilStrategy.Gangster ? .01f : .028f;
            return gain.improvement > threshold ? gain.slot : (int?)null;
        }

        public int? ChooseFinalExchange(IReadOnlyList<SigilCard> own, SigilCard board, ulong excluded,
            SigilCard? clue, int remaining)
        {
            if (remaining <= 0) return null;
            int[] pool = BuildPool(own, board, excluded, clue, SigilMatch.FinalPrivateCards);
            int a = own[0].Id, b = own[1].Id, c = own[2].Id;
            int current = FinalScore(a, b, c, board.Id);
            int keep = 0;
            var exchange = new int[SigilMatch.FinalPrivateCards];
            for (int i = 0; i < _samples; i++)
            {
                Sample(pool, 4, _tradeRandom);
                int other = FinalScore(clue?.Id ?? pool[0], pool[1], pool[2], board.Id);
                int candidate = pool[3];
                keep += Points(current, other);
                exchange[0] += Points(FinalScore(candidate, b, c, board.Id), other);
                exchange[1] += Points(FinalScore(a, candidate, c, board.Id), other);
                exchange[2] += Points(FinalScore(a, b, candidate, board.Id), other);
            }

            int best = 0;
            for (int slot = 1; slot < exchange.Length; slot++)
                if (exchange[slot] > exchange[best]) best = slot;
            float threshold = _strategy switch
            {
                SigilStrategy.Gangster => .035f,
                SigilStrategy.Businessman => .055f,
                SigilStrategy.Reaper => .05f,
                _ => .065f
            };
            if (remaining == 1) threshold += .025f;
            return (exchange[best] - keep) / (2f * _samples) > threshold ? best : (int?)null;
        }

        public bool ChooseRestore(IReadOnlyList<SigilCard> own,SigilCard board,SigilReplacement swap,
            ulong excluded,SigilCard? clue)
        {
            int[] pool = BuildPool(own,board,excluded | (1UL << swap.OldCard.Id),clue);
            int a = own[0].Id, b = own[1].Id;
            int restoredA = swap.Slot == 0 ? swap.OldCard.Id : a;
            int restoredB = swap.Slot == 1 ? swap.OldCard.Id : b;
            int current = _evaluator.EvaluateShortIds(a,b,board.Id).Score;
            int restored = _evaluator.EvaluateShortIds(restoredA,restoredB,board.Id).Score;
            int swing = 0;
            for (int i = 0; i < _samples; i++)
            {
                Sample(pool,4,_tradeRandom);
                int otherA = clue?.Id ?? pool[0], otherB = pool[1];
                int immediate = _evaluator.EvaluateShortIds(otherA,otherB,board.Id).Score;
                int later = FinalScore(otherA,otherB,pool[3],board.Id);
                swing += Points(restored,immediate) - Points(current,immediate);
                swing += Points(FinalScore(restoredA,restoredB,pool[2],board.Id),later)
                    - Points(FinalScore(a,b,pool[2],board.Id),later);
            }
            float threshold = _strategy == SigilStrategy.Businessman ? .06f : .12f;
            return swing / (4f * _samples) >= threshold;
        }

        private (int slot,float improvement) ExchangeGain(IReadOnlyList<SigilCard> own,ulong excluded,IRandom random)
        {
            int[] pool = BuildPool(own,null,excluded,null);
            int a = own[0].Id, b = own[1].Id;
            int keep = 0, swapA = 0, swapB = 0;
            int samples = Math.Max(24,_samples / 2);
            for (int i = 0; i < samples; i++)
            {
                Sample(pool,6,random);
                int other = _evaluator.EvaluateShortIds(pool[0],pool[1]).Score;
                int board = pool[3];
                int otherFinal = FinalScore(pool[0],pool[1],pool[5],board);
                keep += ExchangeScore(a,b,other,otherFinal,board,pool[4]);
                swapA += ExchangeScore(pool[2],b,other,otherFinal,board,pool[4]);
                swapB += ExchangeScore(a,pool[2],other,otherFinal,board,pool[4]);
            }
            int futureWeight = _strategy == SigilStrategy.Gangster ? 3 : 2;
            return (swapA >= swapB ? 0 : 1,(Math.Max(swapA,swapB) - keep) / (2f * samples * (3 + futureWeight)));
        }

        private int ExchangeScore(int a,int b,int opponent,int final,int board,int extra)
        {
            int futureWeight = _strategy == SigilStrategy.Gangster ? 3 : 2;
            return 3 * Points(_evaluator.EvaluateShortIds(a,b).Score,opponent)
                + futureWeight * Points(FinalScore(a,b,extra,board),final);
        }

        private int FinalScore(int a,int b,int extra,int board) => _evaluator.Evaluate(
            new SigilCard(a),new SigilCard(b),new SigilCard(extra),new SigilCard(board)).Score;

        private static int Points(int ours,int theirs) => ours > theirs ? 2 : ours == theirs ? 1 : 0;

        private static int[] BuildPool(IReadOnlyList<SigilCard> own,SigilCard? board,ulong excluded,SigilCard? clue, int count = SigilMatch.OpeningCards)
        {
            if (own == null || own.Count != count)
                throw new ArgumentException("현재 단계에 맞는 개인 카드가 필요합니다.",nameof(own));
            foreach (var card in own) excluded |= 1UL << card.Id;
            if (board.HasValue) excluded |= 1UL << board.Value.Id;
            if (clue.HasValue) excluded |= 1UL << clue.Value.Id;
            var available = new List<int>(SigilCard.Count);
            for (int id = 0; id < SigilCard.Count; id++)
                if ((excluded & (1UL << id)) == 0) available.Add(id);
            return available.ToArray();
        }

        private static void Sample(int[] pool,int count,IRandom random)
        {
            for (int i = 0; i < count; i++)
            {
                int index = random.Next(i,pool.Length);
                (pool[i],pool[index]) = (pool[index],pool[i]);
            }
        }
    }
}
