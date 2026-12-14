using System;
using LastGamble.Core;

namespace LastGamble.AI
{
    public sealed partial class SigilDiscardAI
    {
        // Policy preferences only. Index follows SigilStrategy.
        private readonly struct Style
        {
            internal readonly float Settle, Guard, Hunger, Reserve, GiftFloor, WickFloor;
            internal readonly int HealAt;
            internal Style(float settle,float guard,float hunger,float reserve,int heal,float gift,float wick)
            {
                Settle=settle;Guard=guard;Hunger=hunger;Reserve=reserve;
                HealAt=heal;GiftFloor=gift;WickFloor=wick;
            }
        }
        private static readonly Style[] TableStyles={
            new Style(.055f,1.25f,.78f,.19f,10,13,.25f),
            new Style(-.063f,.78f,1.32f,.045f,15,15,.04f),
            new Style(.002f,1.06f,1.02f,.125f,14,17,.16f),
            new Style(-.071f,1.10f,1.23f,.065f,15,16,.10f)
        };
        private Style Mind=>TableStyles[(int)_strategy];

        // Uniform prior over permitted counts. Omitted special outcomes are marginalized.
        public static float Chance(FateView v)
        {
            int h=v.SeenHits,b=v.SeenMisses;
            double weighted=0,total=0;
            for(int n=v.Boss?2:3;n<=5;n++)
            {
                if(h>n || b>6-n)continue;
                double w=1;
                for(int j=0;j<h;j++)w*=n-j;
                for(int j=0;j<b;j++)w*=6-n-j;
                total+=w;weighted+=w*(n-h);
            }
            return total==0 || h+b>=6 ? .5f : (float)(weighted/(total*(6-h-b)));
        }
        public bool SpendGift(int sum,FateView v)
        {
            int sure=FateRules.Damage(sum,FateRules.SpecialTenths);
            int basic=FateRules.Damage(sum,v.Rate);
            float chance=Chance(v);
            if(sure>=v.Target)return basic<v.Target || chance<.995f;
            if(basic>=v.Target && chance>.54f && v.Rate>17)return false;
            float gain=sure-Math.Min(v.Target,basic)*chance;
            float save=Mind.GiftFloor;
            // At full strength preserve a low-value guarantee; the finisher above takes priority.
            if(v.Target>=40 && v.HP>v.Max*.68f && sum<18)save+=3;
            if(v.HP<=FateRules.Damage(15,v.Rate))save*=.57f;
            if(v.Remaining==1 && v.Rate<17)save-=1.2f;
            if(v.Target-sure<=6)save-=2;
            return gain>save && sum>=7;
        }
        public SigilItemChoice? SelectItem(FateView v)
        {
            if(_strategy==SigilStrategy.Reaper || !(v.Tonic||v.Match||v.Smoke))return null;
            var now=_evaluator.EvaluateHand(v.Own,v.Board);
            bool strong=now.Rank>=SigilRank.Three || (!v.Board.HasValue && now.Rank>=SigilRank.Pair);
            bool last=v.Own.Count==3;
            float risk=Chance(v)*v.Rate/10f;
            int recover=Math.Min(v.Max-v.HP,FateRules.Heal);
            bool exposed=v.HP<=FateRules.Damage(last?24:17,v.Rate);
            if(v.Tonic && recover>=Math.Max(8,Mind.HealAt-(exposed?4:0)-(risk>1?2:0))
               && (exposed || !strong || recover==15 || v.HP<v.Max*.65f))
                return new SigilItemChoice(SigilItemKind.TonicBottle);
            if(v.Match && v.Wax<=1 && (!strong || v.Wax==0))
            {
                bool canWait=v.HP>FateRules.Damage(12,v.Rate) && v.Target>12;
                bool opportunity=last || (v.Board.HasValue && risk<1.15f && canWait);
                bool cautious=_strategy==SigilStrategy.Housewife;
                bool reserve=canWait && (v.OtherWax<=1 || cautious && v.Board.HasValue);
                if(opportunity && (v.Wax==0 || reserve && v.HP>=v.Max*.32f || last && now.Rank<=SigilRank.Pair))
                    return new SigilItemChoice(SigilItemKind.MatchBox);
            }
            if(!v.Smoke || strong || v.Clue.HasValue)return null;
            // Estimate uncertainty before deciding whether a revealed card can change a decision.
            int[] pool=BuildPool(v.Own,v.Board,v.Excluded,null,v.Own.Count);
            int wins=0;
            for(int i=0;i<36;i++){
                Sample(pool,3,_itemRandom);
                int score=last?FinalScore(pool[0],pool[1],pool[2],v.Board.Value.Id)
                    :_evaluator.EvaluateShortIds(pool[0],pool[1],v.Board?.Id??-1).Score;
                wins+=Points(now.Score,score);
            }
            float edge=wins/72f;
            float uncertainty=1-Math.Abs(2*edge-1);
            float value=uncertainty+(exposed?.19f:0)+(v.Board.HasValue?.14f:0)+Math.Min(.13f,risk*.10f);
            float threshold=_strategy==SigilStrategy.Housewife?.72f:_strategy==SigilStrategy.Gangster?.86f:.83f;
            if(value>threshold && (v.Board.HasValue || now.Sum>=8 || exposed))
                return new SigilItemChoice(SigilItemKind.CigaretteSet);
            return null;
        }

        // Compare paired futures using the same unknown rival hand in both branches.
        // Rank decides the winner. Only the winning sum is used for utility.
        private float Utility(SigilHandValue ours,SigilHandValue other,FateView v,float chance)
        {
            int sign=ours.CompareTo(other);
            if(sign==0)return 0;
            bool ahead=sign>0;
            int cap=ahead?v.Target:v.HP;
            int hit=FateRules.Damage(ahead?ours.Sum:other.Sum,v.Rate);
            float motive=ahead?Mind.Hunger:Mind.Guard;
            float severity=Math.Min(hit,cap)/22f+(hit>=cap?.92f:0);
            return (ahead?1:-1)*(.48f+chance*motive*severity);
        }
        public bool Offer(FateView v)
        {
            var own=v.Own;var board=v.Board;
            int[] pool=BuildPool(own,board,v.Excluded,v.Clue);
            int a=own[0].Id,b=own[1].Id,c=board?.Id??-1;
            var now=_evaluator.EvaluateShortIds(a,b,c);
            float gain=0,chance=Chance(v);
            for(int j=0;j<_samples;j++)
            {
                Sample(pool,4,_random);
                int x=v.Clue?.Id??pool[0],y=pool[1];
                var rival=_evaluator.EvaluateShortIds(x,y,c);
                SigilHandValue next,other;
                if(c<0){
                    next=_evaluator.EvaluateShortIds(a,b,pool[2]);other=_evaluator.EvaluateShortIds(x,y,pool[2]);
                }else{
                    next=_evaluator.Evaluate(own[0],own[1],new SigilCard(pool[2]),board.Value);
                    other=_evaluator.Evaluate(new SigilCard(x),new SigilCard(y),new SigilCard(pool[3]),board.Value);
                }
                gain+=Utility(next,other,v,chance)-Utility(now,rival,v,chance);
            }
            float settle=Mind.Settle;
            if(_strategy==SigilStrategy.Housewife && (now.Rank>=SigilRank.Pair || v.HP<24))settle+=.055f;
            if(_strategy==SigilStrategy.Gangster && now.Sum<13 && v.Target>16)settle-=.04f;
            if(v.Wax>0 && v.OtherWax==0 && board.HasValue)settle-=.035f;
            return gain/_samples<=settle;
        }
        public bool SpendWax(FateView v)
        {
            if(v.Wax<=0)return false;
            var cards=v.Own;var board=v.Board.Value;
            int[] pool=BuildPool(cards,board,v.Excluded,v.Clue,3);
            var now=_evaluator.EvaluateHand(cards,board);
            float chance=Chance(v),delta=0;
            int improved=0,worse=0,decisive=0;
            int trials=Math.Max(1,_samples/2);
            for(int k=0;k<trials;k++)
            {
                Sample(pool,4,_itemRandom);
                var a=v.Clue??new SigilCard(pool[0]);var b=new SigilCard(pool[1]);
                var c=new SigilCard(pool[2]);var extra=new SigilCard(pool[3]);
                var rival=_evaluator.Evaluate(a,b,c,board);
                var next=_evaluator.EvaluateFive(cards[0],cards[1],cards[2],board,extra);
                var other=_evaluator.EvaluateFive(a,b,c,board,extra);
                delta+=Utility(next,other,v,chance)-Utility(now,rival,v,chance);
                if(next.Rank>now.Rank)improved++;
                if(other.Rank>rival.Rank)worse++;
                if(now.CompareTo(rival)>0 && FateRules.Damage(now.Sum,v.Rate)>=v.Target)decisive++;
            }
            float cost=Mind.Reserve/v.Wax;
            if(v.OtherWax>0)cost+=.016f;
            if(v.HP<=FateRules.Damage(18,v.Rate))cost*=.54f;
            if(decisive>.7f*trials)return false;
            float swing=(improved-worse)/(float)trials;
            if(_strategy==SigilStrategy.Gangster && improved>.22f*trials && decisive==0)cost-=.07f;
            if(_strategy==SigilStrategy.Housewife && now.Rank>=SigilRank.TwoPair)cost+=.09f;
            return delta/trials+swing*Mind.WickFloor>cost;
        }
    }
}
