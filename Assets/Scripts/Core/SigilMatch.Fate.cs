using System;

namespace LastGamble.Core
{
    public static class FateRules
    {
        public const int PlayerHP=80, Tokens=3, BossTokens=4, Heal=15, SpecialTenths=17;
        public static readonly int[] EnemyHP={60,70,80,100};
        public static readonly bool[] EnemyGift={true,true,true,false};
        public static readonly bool PlayerGift=true;
        public static readonly int[] Curse={10,13,15,17,20};
        public static int Damage(int sum,int tenths)=>(sum*tenths+5)/10;
    }

    public sealed partial class SigilMatch
    {
        public bool Fate {get; private set;}
        public OpponentId Rival {get; private set;}
        private readonly int[] _health=new int[2];
        private readonly bool[] _gift=new bool[2];
        private int _loads;
        public int CurseStage=>Math.Min(Math.Max(0,_loads-1),FateRules.Curse.Length-1);
        public int Multiplier=>FateRules.Curse[CurseStage];
        public int LastDamage {get; private set;}
        public bool LastSpecial {get; private set;}
        public SigilCard? ExtraBoard {get; private set;}
        public int HP(Seat s)=>_health[(int)s];
        public int MaxHP(Seat s)=>s==Seat.Player ? FateRules.PlayerHP : FateRules.EnemyHP[(int)Rival];
        public int Vitality(Seat s)=>Fate ? (HP(s)*4+MaxHP(s)-1)/MaxHP(s) : Candles.Get(s);
        public bool HasGift(Seat s)=>_gift[(int)s];
        public bool CanInvoke(Seat s)=>HasGift(s) && ShotPending && Winner==s;
        public bool CanExtend(Seat s)=>Fate && Stage==SigilStage.FinalReveal && Candles.Get(s)>0;

        private void EnableFate(OpponentId rival)
        {
            if(Fate || Remaining!=0) throw new InvalidOperationException();
            Fate=true;
            Rival=rival;
            Candles=new CandleLedger(FateRules.Tokens,rival==OpponentId.Reaper ? FateRules.BossTokens : FateRules.Tokens);
            _health[0]=MaxHP(Seat.Player);
            _health[1]=MaxHP(Seat.Opponent);
            _gift[0]=FateRules.PlayerGift;
            _gift[1]=FateRules.EnemyGift[(int)rival];
        }

        public void ResolveExtension(bool player,bool opponent,SigilHandEvaluator evaluator)
        {
            RequireStage(SigilStage.FinalReveal);
            if(!Fate || evaluator==null || player && !CanExtend(Seat.Player) || opponent && !CanExtend(Seat.Opponent))
                throw new InvalidOperationException("연장할 수 없습니다.");
            if(!player && !opponent) { FinishFinalShowdown(evaluator); return; }
            if(player) Candles.Extinguish(Seat.Player);
            if(opponent) Candles.Extinguish(Seat.Opponent);
            ExtraBoard=DrawStagedCard();
            for(int i=0;i<2;i++)
                _values[i]=evaluator.EvaluateFive(_dealt[i][0],_dealt[i][1],_dealt[i][2],Community,ExtraBoard.Value);
            Stage=SigilStage.Showdown;
            CompleteShowdown();
        }
    }
}
