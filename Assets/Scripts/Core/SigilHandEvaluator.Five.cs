using System;

namespace LastGamble.Core
{
    public sealed partial class SigilHandEvaluator
    {
        // Resolve the two physical wilds once, before looking at subsets.
        public SigilHandValue EvaluateFive(SigilCard a,SigilCard b,SigilCard c,SigilCard d,SigilCard e)
        {
            int[] ids = {a.Id,b.Id,c.Id,d.Id,e.Id};
            Array.Sort(ids);
            ulong used=0;
            foreach(int id in ids)
            {
                if ((used & (1UL<<id))!=0) throw new ArgumentException("중복 카드");
                used|=1UL<<id;
            }
            int wild=ids[3]>=32 ? 2 : ids[4]>=32 ? 1 : 0;
            if(wild==0) return new SigilHandValue(FiveScore(ids),-1,-1);
            bool first=ids[4]==32;
            int best=-1,left=-1,right=-1;
            for(int x=0;x<32;x++)
            {
                if((used&(1UL<<x))!=0) continue;
                ids[5-wild]=x;
                for(int y=wild==2 ? x+1 : 32;y< (wild==2 ? 32 : 33);y++)
                {
                    if(wild==2)
                    {
                        if((used&(1UL<<y))!=0) continue;
                        ids[4]=y;
                    }
                    int score=FiveScore(ids);
                    if(score<=best) continue;
                    best=score;
                    left=wild==2 || first ? x : -1;
                    right=wild==2 ? y : first ? -1 : x;
                }
            }
            return new SigilHandValue(best,left,right);
        }

        private static int FiveScore(int[] ids)
        {
            int sum=0,rank=0;
            bool pair=false,triple=false;
            for(int i=0;i<5;i++)
            {
                int value=ids[i]%8;
                sum+=value+1;
                int n=0;
                for(int k=0;k<5;k++) if(ids[k]%8==value) n++;
                pair |= n==2;
                triple |= n==3;
                int a=ids[(i+1)%5],b=ids[(i+2)%5],c=ids[(i+3)%5],d=ids[(i+4)%5];
                rank=Math.Max(rank,Score(a,b,c,d)/64);
                // Each triple is represented by a pair of omitted indices.
                rank=Math.Max(rank,ScoreShort(a,b,c)/64);
                rank=Math.Max(rank,ScoreShort(a,c,d)/64);
            }
            if(pair && triple) rank=(int)SigilRank.FullHouse;
            return rank*64+sum;
        }
    }
}
