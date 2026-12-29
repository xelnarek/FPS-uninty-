using System;
namespace EmberArena
{
    public enum RelicKind { Veil, Haste, Gravity }
    public enum PerkKind { Strider, Resonance, Focus }
    public sealed class BossDebutQueue
    {
        public bool Pending {get;private set;}
        public bool Request(bool bossActive){if(!bossActive)return true;Pending=true;return false;}
        public bool Release(bool bossActive){if(!Pending||bossActive)return false;Pending=false;return true;}
        public void Reset(){Pending=false;}
    }
    public sealed class RelicRules
    {
        readonly int[] ranks=new int[3];
        readonly float[] remaining=new float[3];
        float wardGrace;
        public int Picks {get;private set;}
        public bool ChoicePending {get;private set;}
        public int Rank(PerkKind kind)=>ranks[(int)kind];
        public float Remaining(RelicKind kind)=>remaining[(int)kind];
        public float SpeedMultiplier=>1f+.10f*Rank(PerkKind.Strider)+(Remaining(RelicKind.Haste)>0?.25f:0);
        public float MagnetRadius=>10f+2f*Rank(PerkKind.Resonance)+(Remaining(RelicKind.Gravity)>0?5f:0);
        public float MagnetAcceleration=>1f+.16f*Rank(PerkKind.Resonance)+(Remaining(RelicKind.Gravity)>0?.5f:0);
        public float AccuracyMultiplier=>Math.Max(.64f,1f-.12f*Rank(PerkKind.Focus));
        public void Offer(){ChoicePending=true;}
        public bool Choose(PerkKind kind){if(!ChoicePending||(int)kind<0||(int)kind>=ranks.Length)return false;ranks[(int)kind]++;Picks++;ChoicePending=false;return true;}
        public void Activate(RelicKind kind){remaining[(int)kind]=kind==RelicKind.Veil?14:kind==RelicKind.Haste?10:12;}
        public bool AbsorbContact()
        {
            if(wardGrace>0)return true;
            if(Remaining(RelicKind.Veil)<=0)return false;
            remaining[(int)RelicKind.Veil]=0;wardGrace=1.1f;return true;
        }
        public void Tick(float dt){for(int i=0;i<remaining.Length;i++)remaining[i]=Math.Max(0,remaining[i]-dt);wardGrace=Math.Max(0,wardGrace-dt);}
        public void Reset(){Array.Clear(ranks,0,ranks.Length);Array.Clear(remaining,0,remaining.Length);wardGrace=0;Picks=0;ChoicePending=false;}
    }
}
