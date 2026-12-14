using System;
using System.Collections.Generic;

namespace LastGamble.Core
{
    // Values only. The policy cannot navigate from this snapshot to a deck, inventory or opponent hand.
    public readonly struct FateView
    {
        public readonly IReadOnlyList<SigilCard> Own;
        public readonly SigilCard? Board, Clue;
        public readonly ulong Excluded;
        public readonly int HP, Max, Target, Wax, OtherWax, Rate, Remaining, SeenHits, SeenMisses;
        public readonly bool Boss, Smoke, Match, Tonic;
        internal FateView(SigilMatch m,Seat side,int hits,int misses,bool stale)
        {
            Own=Array.AsReadOnly(new List<SigilCard>(m.GetCards(side)).ToArray());
            Board=m.IsCommunityOpen?m.Community:(SigilCard?)null;
            Clue=stale?null:m.GetItemClue(side);
            Excluded=m.KnownExcludedCards(side);
            HP=m.HP(side);Max=m.MaxHP(side);Target=m.HP(side.Other());
            Wax=m.Candles.Get(side);OtherWax=m.Candles.Get(side.Other());
            Rate=m.Multiplier;Remaining=m.Remaining;SeenHits=hits;SeenMisses=misses;
            Boss=m.Rival==OpponentId.Reaper;
            Smoke=m.Stage!=SigilStage.FinalReveal && m.CanUseItem(side,SigilItemKind.CigaretteSet);
            Match=m.CanUseItem(side,SigilItemKind.MatchBox);
            Tonic=m.CanUseItem(side,SigilItemKind.TonicBottle);
        }
    }

    public sealed partial class SigilMatch
    {
        private int _publicHits,_publicMisses;
        private readonly int[] _expiredHand={-1,-1};
        private void ExpireInspection(Seat changed)
        {
            // A public exchange makes the old clue unreliable regardless of which slot changed.
            Seat viewer=changed.Other();
            if(Fate && GetItemClue(viewer).HasValue)_expiredHand[(int)viewer]=HandNumber;
        }
        public FateView ObserveFate(Seat seat)
        {
            if(!Fate)throw new InvalidOperationException();
            return new FateView(this,seat,_publicHits,_publicMisses,_expiredHand[(int)seat]==HandNumber);
        }
    }
}
