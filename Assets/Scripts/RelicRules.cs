using System;
namespace EmberArena
{
    public enum RelicKind { Veil, Haste, Gravity }
    public enum PerkKind { Strider, Resonance, Focus, Quickfire, Capacitor, Ward, Bloodchain, Echo, Counterpulse, Breakwater, Salt }
    public sealed class BossDebutQueue
    {
        public bool Pending {get;private set;}
        public bool Request(bool bossActive){if(!bossActive)return true;Pending=true;return false;}
        public bool Release(bool bossActive){if(!Pending||bossActive)return false;Pending=false;return true;}
        public void Reset(){Pending=false;}
    }
    public sealed class RelicRules
    {
        public const int Count=(int)PerkKind.Salt+1;
        readonly int[] ranks=new int[Count];
        readonly PerkKind[] eligible=new PerkKind[Count];
        int casts;
        public int Rerolls {get; private set;}
        public float Primed {get; private set;}
        public void StartRun(int sigil){
            Reset();Rerolls=sigil==1?2:1;
        }
        public void Prime(){Primed=1.65f;}
        // One proc per whole volley, independent of pellet count and frame rate.
        public int ExtraKnives(){
            int bonus=Primed>0?4:0;Primed=0;
            if(Rank(PerkKind.Echo)>0&&++casts%3==0)bonus+=6;
            return bonus;
        }
        public int ChainHealing(int combo)=>combo>0&&combo%3==0?6*Rank(PerkKind.Bloodchain):0;
        public bool CanReroll{
            get{
                if(!ChoicePending||Rerolls<=0)return false;
                for(int i=0;i<Count;i++)if(CanChoose((PerkKind)i)&&!IsOffered((PerkKind)i))return true;
                return false;
            }
        }
        public bool Reroll(ArenaRandom rng){
            if(rng==null||!CanReroll)return false;
            int n=0;
            for(int i=0;i<Count;i++)if(CanChoose((PerkKind)i)&&!IsOffered((PerkKind)i))eligible[n++]=(PerkKind)i;
            int changes=Math.Min(n,offeredCount);
            for(int i=0;i<changes;i++){
                int k=rng.Range(i,n);offered[i]=eligible[k];eligible[k]=eligible[i];
            }
            Rerolls--;return true;
        }
        readonly float[] remaining=new float[3];
        readonly PerkKind[] offered=new PerkKind[Count];
        float wardGrace;
        int lastWave=1,offeredCount;
        public int OfferedCount=>offeredCount;
        public PerkKind OfferedAt(int index)=>index>=0&&index<offeredCount?offered[index]:(PerkKind)(-1);
        public bool IsOffered(PerkKind kind)
        {
            if(!ChoicePending)return false;
            for(int i=0;i<offeredCount;i++)if(offered[i]==kind)return true;
            return false;
        }
        public float FireRate=>1+.15f*Rank(PerkKind.Quickfire);
        public bool WardReady=>Rank(PerkKind.Ward)>0;
        public bool Refunds=>Rank(PerkKind.Capacitor)>0;
        public bool CanChoose(PerkKind kind)
        {
            if((uint)kind>=ranks.Length)return false;
            if(kind>=PerkKind.Bloodchain)return Rank(kind)<(kind==PerkKind.Bloodchain?2:1);
            return Rank(kind)<(kind==PerkKind.Ward||kind==PerkKind.Capacitor?1:kind==PerkKind.Quickfire?2:3);
        }
        public bool WaveOffer(int wave)=>WaveOffer(wave,null);
        public bool WaveOffer(int wave,ArenaRandom random)
        {
            if(wave<=lastWave||ChoicePending)return false;
            lastWave=wave;
            if(wave%2!=0)return false;
            Offer(random);return ChoicePending;
        }
        public int Picks {get;private set;}
        public bool ChoicePending {get;private set;}
        public int Rank(PerkKind kind)=>(uint)kind<ranks.Length?ranks[(int)kind]:0;
        public float Remaining(RelicKind kind)=>(uint)kind<remaining.Length?remaining[(int)kind]:0f;
        public float SpeedMultiplier=>1f+.10f*Rank(PerkKind.Strider)+(Remaining(RelicKind.Haste)>0?.25f:0);
        public float MagnetRadius=>10f+2f*Rank(PerkKind.Resonance)+(Remaining(RelicKind.Gravity)>0?5f:0);
        public float MagnetAcceleration=>1f+.16f*Rank(PerkKind.Resonance)+(Remaining(RelicKind.Gravity)>0?.5f:0);
        public float AccuracyMultiplier=>Math.Max(.64f,1f-.12f*Rank(PerkKind.Focus));
        public void Offer()
        {
            offeredCount=0;
            for(int i=0;i<ranks.Length;i++)if(CanChoose((PerkKind)i))offered[offeredCount++%offered.Length]=(PerkKind)i;
            ChoicePending=offeredCount>0;
        }
        public void Offer(ArenaRandom random)
        {
            if(random==null){Offer();return;}
            int count=0;
            for(int i=0;i<ranks.Length;i++)if(CanChoose((PerkKind)i))eligible[count++]=(PerkKind)i;
            for(int i=count-1;i>0;i--)
            {
                int j=random.Range(0,i+1);var swap=eligible[i];eligible[i]=eligible[j];eligible[j]=swap;
            }
            offeredCount=Math.Min(3,count);
            for(int i=0;i<offeredCount;i++)offered[i]=eligible[i];
            ChoicePending=offeredCount>0;
        }
        public bool Choose(PerkKind kind)
        {
            if(!ChoicePending||!CanChoose(kind)||!IsOffered(kind))return false;
            ranks[(int)kind]++;Picks++;ChoicePending=false;return true;
        }
        public void Activate(RelicKind kind){
            if((uint)kind>=remaining.Length)return;
            remaining[(int)kind]=kind==RelicKind.Veil?14:kind==RelicKind.Haste?10:12;
        }
        public void GrantStartWard(){ranks[(int)PerkKind.Ward]=1;}
        public bool AbsorbContact()
        {
            if(wardGrace>0)return true;
            // Spend the timed relic before the permanent reserve.
            if(Remaining(RelicKind.Veil)>0)remaining[(int)RelicKind.Veil]=0;
            else if(WardReady)ranks[(int)PerkKind.Ward]=0;
            else return false;
            wardGrace=1.1f;return true;
        }
        public void Tick(float dt){
            if(float.IsNaN(dt)||float.IsInfinity(dt)||dt<0)dt=0;
            for(int i=0;i<remaining.Length;i++)remaining[i]=Math.Max(0,remaining[i]-dt);
            wardGrace=Math.Max(0,wardGrace-dt);Primed=Math.Max(0,Primed-dt);
        }
        public void Reset(){Array.Clear(ranks,0,ranks.Length);Array.Clear(remaining,0,remaining.Length);Array.Clear(offered,0,offered.Length);Primed=wardGrace=0;casts=Rerolls=0;lastWave=1;offeredCount=Picks=0;ChoicePending=false;}
    }
}
