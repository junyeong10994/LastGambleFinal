using System;
using System.Collections.Generic;

namespace LastGamble.Core
{
    public static class SigilDiscardGuide
    {
        public static IReadOnlyList<SigilCard> BoardCandidates(IReadOnlyList<SigilCard> known, CardSuit? omenSuit = null,
            SigilCard? opponentClue = null, SigilCard? removed = null)
        {
            var candidates = new List<SigilCard>(SigilCard.Count - known.Count);
            ulong held = 0;
            foreach (SigilCard card in known)
                held |= 1UL << card.Id;
            if (opponentClue.HasValue) held |= 1UL << opponentClue.Value.Id;
            if (removed.HasValue) held |= 1UL << removed.Value.Id;

            for (int id = 0; id < SigilCard.Count; id++)
            {
                var card = new SigilCard(id);
                if ((held & (1UL << id)) == 0 && (!omenSuit.HasValue || card.Suit == omenSuit.Value))
                    candidates.Add(card);
            }

            return candidates;
        }

        public static SortedDictionary<SigilRank, List<SigilCard>> Analyze(SigilHandEvaluator evaluator,
            IReadOnlyList<SigilCard> known, int discard, CardSuit? omenSuit = null,
            SigilCard? opponentClue = null, SigilCard? removed = null)
        {
            if (known.Count != SigilMatch.PrivateCards || discard < 0 || discard >= known.Count)
                throw new ArgumentException("개인 카드 네 장 중 하나를 지정하십시오.");

            var groups = new SortedDictionary<SigilRank, List<SigilCard>>(
                Comparer<SigilRank>.Create((a, b) => b.CompareTo(a)));
            foreach (SigilCard board in BoardCandidates(known, omenSuit, opponentClue, removed))
            {
                SigilRank rank = evaluator.EvaluateDiscard(known, discard, board).Rank;
                if (!groups.TryGetValue(rank, out List<SigilCard> cards))
                {
                    cards = new List<SigilCard>();
                    groups.Add(rank, cards);
                }

                cards.Add(board);
            }

            return groups;
        }
    }
}

