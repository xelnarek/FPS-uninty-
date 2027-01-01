using System;

namespace EmberArena
{
    // Pure domain rules: independent of the Editor and input device.
    public sealed class ArenaRules
    {
        public const float Radius = 24f, VoidY = -6.5f;
        public int Level { get; private set; } = 1;
        public int Gems { get; private set; }
        public int Charges { get; private set; }
        public int SprayRate => Level < 3 ? 20 : Level == 3 ? 40 : 100;
        public int BurstCount => Level == 1 ? 10 : Level == 2 ? 20 : Level == 3 ? 40 : 60;
        public bool HomingEnabled => Level >= 3;public bool HomingReady => HomingEnabled && Charges>0;
        public bool Collect()
        {
            int before = Level; Gems++;
            if (Level == 1 && Gems >= 10) Level = 2;
            if (Level == 2 && Gems >= 70) { Level = 3; Charges = 0; }
            else if (Level >= 3)
            {
                Charges++;
                if (Level == 3 && Charges >= 150) { Level = 4; Charges = 0; }
            }
            return before != Level;
        }
        // A refund replaces a spent charge, never a gem or a tier milestone.
        public bool RefundHoming(bool guidedKill,bool capacitor)
        {
            if(!guidedKill||!capacitor||!HomingEnabled||(Level==3&&Charges>=149))return false;
            Charges++;return true;
        }
        public int GrantEventCharges(int count){if(!HomingEnabled||count<=0)return 0;int granted=(int)Math.Min(count,(long)(Level==3?149:int.MaxValue)-Charges);Charges+=granted;return granted;}
        public bool SpendHoming()
        {
            if (!HomingReady) return false;
            Charges--; return true;
        }
        public void Reset() { Level = 1; Gems = 0; Charges = 0; }
        public static float ClampFrame(float dt)
        {
            if(float.IsNaN(dt))return 0f;
            return Math.Max(0f,Math.Min(dt,.05f));
        }
        public static bool AtFloor(float x, float z) => x*x + z*z <= Radius*Radius;
        public static bool Magnet(bool firing, float quiet, bool alive) => alive && !firing && quiet <= 0f;
        public static bool FallDeath(float y) => y < VoidY;
    }
    // Platform-neutral presentation/control rules adapted from the companion Android design.
    public static class MobileAssistRules
    {
        public static bool AutoShot(bool enabled,bool manual,bool alternate,float alignment,float distance,float sight){
            if(!enabled||manual||alternate||!(distance>.01f&&distance<=sight))return false;
            return alignment>=(distance<3f?.985f:.9975f);
        }
        public const float SafeRadius=22.9f;
        public static bool Clamp(ref float x,ref float z){
            float sq=x*x+z*z;
            if(float.IsNaN(sq)||float.IsInfinity(sq)){x=z=0;return true;}
            if(sq<=SafeRadius*SafeRadius)return false;
            float m=SafeRadius/(float)Math.Sqrt(sq);x*=m;z*=m;return true;
        }
        public static bool Recover(ref float x,ref float y,ref float z){
            bool invalidY=float.IsNaN(y)||float.IsInfinity(y)||y<-.7f;
            bool outside=Clamp(ref x,ref z);
            if(invalidY){x*=.94f;z*=.94f;y=.15f;}
            return outside||invalidY;
        }
        public static float Stick(float magnitude){
            if(!(magnitude>.10f))return 0;
            float t=Math.Min(1,(magnitude-.10f)/.90f);
            return t*(.60f+.40f*t);
        }
        public static float ProjectileSpeed(FocusMode mode,bool guided)=>guided?34f:
            mode==FocusMode.Lance?68f:mode==FocusMode.StormOrb?24f:mode==FocusMode.EmberStar?54f:mode==FocusMode.Daggers?56f:51f;
        public static float LeadTime(float distance,FocusMode mode,bool guided)=>
            Math.Min(.24f,Math.Max(0,distance-.5f)/ProjectileSpeed(mode,guided));
        public static float Cone(int level,bool locked)=>level==1?(locked?.90f:.95f):
            level==2?(locked?.79f:.865f):(locked?.72f:.76f);
        public static float AimScore(float distance,float alignment,bool locked){
            if(float.IsNaN(distance)||float.IsNaN(alignment)||distance<=0||distance>30||alignment<.72f)return float.NegativeInfinity;
            return alignment*2-distance*.018f+(locked?.08f:0);
        }
    }
    public sealed class MobileRenderGovernor
    {
        int count,fastWindows;float total;
        public int Step{get;private set;}
        public void Reset(){Step=count=fastWindows=0;total=0;}
        public int Height(int quality,int screenHeight,bool premium=false){
            int target=premium&&quality>=2?1440:VisualDepthRules.MobileTarget(quality);
            float factor=Step==0?1:Step==1?.85f:Step==2?.70f:.58f;
            int value=(int)Math.Round(target*factor/2)*2;
            return Math.Max(2,Math.Min(Math.Max(2,screenHeight/2*2),Math.Max(360,value)));
        }
        public bool Sample(float frame,int quality,int targetFps=60){
            if(quality==0||float.IsNaN(frame)||float.IsInfinity(frame)||frame<=0)return false;
            total+=Math.Min(.1f,frame);count++;
            if(count<90)return false;
            float average=total/count;count=0;total=0;targetFps=Math.Max(30,Math.Min(120,targetFps));
            if(average>1f/(targetFps*(43f/60f))){fastWindows=0;if(Step<3){Step++;return true;}}
            else if(average<1f/(targetFps*(57f/60f))){if(++fastWindows>=3&&Step>0){Step--;fastWindows=0;return true;}}
            else fastWindows=0;
            return false;
        }
    }
    // Android PowerManager thermal statuses are 0..6. Preserve the requested
    // cap on unsupported/unknown hardware. Only severe heat reduces it.
    public sealed class MobileThermalPolicy {
        int coolSamples;public int Tier{get;private set;}
        public int Sample(int status,int requested){
            requested=Math.Max(24,Math.Min(360,requested));
            if(status>=0&&status<=6){
                int next=status>=4?2:status>=3?1:0;
                if(next>Tier){Tier=next;coolSamples=0;}
                else if(next<Tier&&status<=1){if(++coolSamples>=4){Tier=next;coolSamples=0;}}
                else coolSamples=0;
            }
            return Tier==2?Math.Min(requested,30):Tier==1?Math.Min(requested,60):requested;
        }
    }
    // Independent render benchmark statistics. No sorting/allocations during
    // capture; sorting happens once after the measured interval.
    // Calibrated for URP's linear HDR prefilter and our single ACES transform.
    public static class EmberOptics {
        public static float Threshold(float impact,bool hdr,bool mobile){
            if(!hdr)return .86f;
            return Math.Max(.68f,1.10f-Math.Max(0,Math.Min(1.4f,impact))*(mobile?.12f:.24f));
        }
        public static float Bloom(int quality,bool mobile,float heat,float hit,float fire){
            if(quality<1)return 0;
            float energy=.44f+.14f*Math.Max(0,Math.Min(1,heat))+.24f*hit+.16f*fire;
            float budget=mobile?(quality==2?.50f:.32f):(quality==2?.88f:.60f);
            return Math.Min(mobile?.32f:.64f,Math.Max(0,energy*budget));
        }
    }

    public static class RenderBenchmarkRules {
        public static int StressCount(int count)=>count==32||count==48?count:22;
        public static bool Valid(double milliseconds)=>!double.IsNaN(milliseconds)&&!double.IsInfinity(milliseconds)&&milliseconds>0&&milliseconds<=10000;
        public static double Percentile(double[] sorted,int count,double p){
            if(sorted==null||count<1||count>sorted.Length||double.IsNaN(p)||p<0||p>1)return 0;
            return sorted[Math.Max(0,Math.Min(count-1,(int)Math.Ceiling(count*p)-1))];
        }
        public static bool Summarize(double[] samples,int count,out double mean,out double p95,out double p99){
            mean=p95=p99=0;if(samples==null||count<1||count>samples.Length)return false;
            double sum=0;for(int i=0;i<count;i++){if(!Valid(samples[i]))return false;sum+=samples[i];}
            Array.Sort(samples,0,count);mean=sum/count;p95=Percentile(samples,count,.95);p99=Percentile(samples,count,.99);return true;
        }
    }
    public enum ExpeditionPhase { Hunt,Boss,Portal,Complete }
    public enum ExpeditionRoute { Safe,Peril,Extract }
    // Run-local act controller; monotonic counters, one portal decision per boss.
    public sealed class ExpeditionFlow
    {
        public const int ActCount=3;
        static readonly int[] Times={15,25,35},Kills={8,14,20},Scenes={0,2,1};
        static readonly EnemyKind[] Bosses={EnemyKind.VeilBoss,EnemyKind.TideLord,EnemyKind.OracleBoss};
        public bool Enabled{get;private set;}
        public int Act{get;private set;}=1;
        public ExpeditionPhase Phase{get;private set;}
        public bool Risky{get;private set;}
        float actStart,lastTime;int killStart,lastKills,lastBosses,bossGate;
        public int Scene=>Scenes[Act-1];public EnemyKind Boss=>Bosses[Act-1];
        public bool FinalAct=>Act==ActCount;
        public float ActAge=>Math.Max(0,lastTime-actStart);
        public int SecondsLeft=>Math.Max(0,(int)Math.Ceiling(Times[Act-1]-ActAge));
        public int KillsLeft=>Math.Max(0,Kills[Act-1]-(lastKills-killStart));
        public int Incoming(int amount)=>amount<=0?0:Risky?(int)Math.Min(int.MaxValue,Math.Round(amount*1.15d,MidpointRounding.AwayFromZero)):amount;
        public void Reset(bool enabled){Enabled=enabled;Act=1;Phase=ExpeditionPhase.Hunt;Risky=false;actStart=lastTime=0;killStart=lastKills=lastBosses=bossGate=0;}
        public bool Advance(float time,int kills,int bosses){
            if(!Enabled||Phase==ExpeditionPhase.Complete||Phase==ExpeditionPhase.Portal||float.IsNaN(time)||float.IsInfinity(time)||time<lastTime||kills<lastKills||bosses<lastBosses)return false;
            lastTime=time;lastKills=kills;lastBosses=bosses;
            if(Phase==ExpeditionPhase.Hunt&&SecondsLeft==0&&KillsLeft==0){Phase=ExpeditionPhase.Boss;bossGate=bosses;return true;}
            if(Phase==ExpeditionPhase.Boss&&bosses>bossGate){Phase=ExpeditionPhase.Portal;return true;}
            return false;
        }
        public bool TryChoose(ExpeditionRoute route,out int heal,out int xp){
            heal=xp=0;if(!Enabled||Phase!=ExpeditionPhase.Portal)return false;
            if(FinalAct){if(route!=ExpeditionRoute.Extract)return false;Phase=ExpeditionPhase.Complete;xp=60;return true;}
            if(route!=ExpeditionRoute.Safe&&route!=ExpeditionRoute.Peril)return false;
            Risky=route==ExpeditionRoute.Peril;heal=Risky?0:20;xp=Risky?40:10;
            Act++;Phase=ExpeditionPhase.Hunt;actStart=lastTime;killStart=lastKills;bossGate=lastBosses;return true;
        }
    }

    public sealed class ArenaStages
    {
        public int Stage{get;private set;}=1;
        public bool Advance(float time,int bosses,int mode=0){
            bool complete=mode==RunOptions.Rush?Stage<5&&bosses>=Stage:Stage==1?time>=30:Stage==2?bosses>=1:Stage==3?bosses>=2:Stage==4?time>=150:false;
            if(complete)Stage++;
            return complete;
        }
        public void Reset(){Stage=1;}
    }
    // Finite run-local seals. No extra life, mid-run save or profile field; each seal pays once.
    public sealed class RunCheckpoints
    {
        static readonly int[] Times={15,45,90,120,180,240},Kills={4,12,24,36,55,80},Bosses={0,0,1,1,2,3};
        static readonly int[] Rewards={18,24,30,36,45,60},Heals={8,10,12,14,16,20};
        public const int Count=6;
        public int Completed{get;private set;}
        public bool Final=>Completed>=Count;
        public int Reward=>Completed>0?Rewards[Completed-1]:0;
        public int Healing=>Completed>0?Heals[Completed-1]:0;
        public int TimeLeft(float t)=>Final?0:Math.Max(0,Times[Completed]-(int)Math.Max(0,t));
        public int KillsLeft(int kills)=>Final?0:Math.Max(0,Kills[Completed]-Math.Max(0,kills));
        public int BossesLeft(int bosses,int mode)=>Final?0:Math.Max(0,(mode==RunOptions.Rush?Completed+1:Bosses[Completed])-Math.Max(0,bosses));
        public bool Advance(float time,int kills,int bosses,int mode){
            if(Final||float.IsNaN(time)||float.IsInfinity(time)||time<0)return false;
            if(BossesLeft(bosses,mode)>0||mode!=RunOptions.Rush&&(time<Times[Completed]||KillsLeft(kills)>0))return false;
            Completed++;return true;
        }
        public void Reset(){Completed=0;}
    }
    // Separate narrative randomness: drawing a whisper never changes a wave, gift or daily seed.
    public sealed class LoreClock
    {
        public const int Count=12,All=(1<<Count)-1;
        public static bool CanInterrupt(bool lorePlaying,int cue)=>lorePlaying&&cue>=0&&cue<7;
        readonly int[] candidates=new int[Count];ArenaRandom rng;float next;int heard,last;
        public LoreClock(int seed){Reset(seed);}
        public void Reset(int seed){rng=new ArenaRandom(seed);next=22;heard=0;last=-1;}
        public int Next(float time,bool allowed,int known){
            if(!allowed||float.IsNaN(time)||float.IsInfinity(time)||time<next)return -1;
            if(heard==All)heard=0;
            int mask=(~heard)&All,unseen=mask&~known;
            if(unseen!=0)mask=unseen;
            if(last>=0&&(mask&~(1<<last))!=0)mask&=~(1<<last);
            int n=0;for(int i=0;i<Count;i++)if((mask&(1<<i))!=0)candidates[n++]=i;
            if(n==0)return -1;
            last=candidates[rng.Range(0,n)];heard|=1<<last;next=time+rng.Range(38f,51f);return last;
        }
    }
    // A presentation choice only: the floor, enemy spawn rules and rankings stay identical.
    public static class LibraryGeometryRules
    {
        public const int Instances=8,MaxVertices=6000,MaxIndices=12000;
        public const float Radius=31f;
        static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        public static bool ValidVertex(float x,float y,float z)=>Finite(x)&&Finite(y)&&Finite(z)&&Math.Abs(x)<=5&&y>=0&&y<=13&&Math.Abs(z)<=2.5f;
        public static bool SafeWorld(float x,float z)=>Finite(x)&&Finite(z)&&x*x+z*z>=(ArenaRules.Radius+1.5f)*(ArenaRules.Radius+1.5f);
    }
    public sealed class LibraryClock
    {
        public const float RuneRadius=2.2f,HoldSeconds=1.25f,WarningSeconds=3f,ActiveSeconds=9f;
        ArenaRandom rng;float now,deadline;
        public ArenaEventPhase Phase{get;private set;}
        public int Sector{get;private set;}=-1;
        public float X=>Sector<0?0:(float)Math.Cos(Sector*Math.PI/4)*10f;
        public float Z=>Sector<0?0:(float)Math.Sin(Sector*Math.PI/4)*10f;
        public float Remaining=>Math.Max(0,deadline-now);
        public float Dwell{get;private set;}
        public bool Rewarded{get;private set;}
        public void Reset(int seed,float time){rng=new ArenaRandom(seed);now=Math.Max(0,time);deadline=now+18;Phase=ArenaEventPhase.Idle;Sector=-1;Dwell=0;Rewarded=false;}
        public ArenaEventTransition Advance(float time){
            if(rng==null||float.IsNaN(time)||float.IsInfinity(time)||time<now)return ArenaEventTransition.None;
            now=time;if(now<deadline)return ArenaEventTransition.None;
            if(Phase==ArenaEventPhase.Idle){int n=rng.Range(0,7);Sector=Sector<0?rng.Range(0,8):n>=Sector?n+1:n;Phase=ArenaEventPhase.Warning;deadline=now+WarningSeconds;Dwell=0;Rewarded=false;return ArenaEventTransition.Warning;}
            if(Phase==ArenaEventPhase.Warning){Phase=ArenaEventPhase.Active;deadline=now+ActiveSeconds;return ArenaEventTransition.Started;}
            Phase=ArenaEventPhase.Idle;Dwell=0;deadline=now+rng.Range(20f,30f);return ArenaEventTransition.Ended;
        }
        public bool Contains(float x,float z){float dx=x-X,dz=z-Z;return Sector>=0&&dx*dx+dz*dz<=RuneRadius*RuneRadius;}
        public bool Hold(bool inside,float dt){
            if(Phase!=ArenaEventPhase.Active||Rewarded||float.IsNaN(dt)||float.IsInfinity(dt)||dt<=0)return false;
            if(!inside){Dwell=0;return false;}
            Dwell=Math.Min(HoldSeconds,Dwell+Math.Min(.1f,dt));
            if(Dwell<HoldSeconds-.0001f)return false;Dwell=HoldSeconds;Rewarded=true;return true;
        }
    }

    public static class OpenArenaRules
    {
        public static int Mode(int value)=>Math.Max(0,Math.Min(3,value));public static int Next(int value)=>(Mode(value)+1)%4;
        public static bool OpenDuringRun(int mode,bool mainMenu,bool prologue)=>Mode(mode)>0&&!mainMenu&&!prologue;
        public static bool MarkInside(float radius,float halfWidth)=>!float.IsNaN(radius)&&!float.IsNaN(halfWidth)&&radius>=0&&halfWidth>0&&radius+halfWidth<=ArenaRules.Radius-.08f;
    }
    public static class ArenaControlRules
    {
        public const int LayoutCount=4;
        public static int Layout(int value)=>Math.Max(0,Math.Min(LayoutCount-1,value));
        public static float Fov(float value)=>FiniteClamp(value,86f,70f,110f);
        public static float Opacity(float value)=>FiniteClamp(value,.78f,.35f,1f);
        public static float Sensitivity(float value)=>FiniteClamp(value,1f,.7f,1.35f);
        public static float Volume(float value,float fallback)=>FiniteClamp(value,fallback,0f,1f);
        static float FiniteClamp(float value,float fallback,float min,float max)
        {
            if(float.IsNaN(value)||float.IsInfinity(value))value=fallback;
            return Math.Max(min,Math.Min(max,value));
        }
        public static float ButtonScale(int layout)=>Layout(layout)==2?.8f:Layout(layout)==3?1.12f:1f;
        public static float TouchX(float x,int layout)=>Layout(layout)==1?1-x:x;
        public static float EdgeDanger(float x,float z)=>Math.Max(0f,Math.Min(1f,((float)Math.Sqrt(x*x+z*z)-20f)/4f));
    }
    public sealed class RunScore
    {
        public int Kills{get;private set;}
        public int Combo{get;private set;}
        public int PeakCombo{get;private set;}
        public float Remaining{get;private set;}
        public const int OverdriveThreshold=5;
        public bool Overdrive=>Combo>=OverdriveThreshold;
        public float DamageScale=>Overdrive?1.25f:1;
        public void Kill(){Kills++;Combo++;PeakCombo=Math.Max(PeakCombo,Combo);Remaining=2.8f;}
        public void Tick(float dt){Remaining=Math.Max(0f,Remaining-Math.Max(0f,dt));if(Remaining==0)Combo=0;}
        public void Reset(){Kills=Combo=PeakCombo=0;Remaining=0;}
    }
    public static class TacticalRules
    {
        public const float WardRadius=4f,BlastRadius=3.2f;
        public static float Guard(float forward,bool weak,bool open)=>!weak&&!open&&forward>.45f?.24f:1f;
        public static float Ward(float distance,bool weak,bool boss)=>!weak&&!boss&&distance>=0&&distance<=WardRadius?.65f:1f;
        public static int Blast(float distance)=>distance>=0&&distance<=BlastRadius?(distance<=1.5f?45:28):0;
    }
    // Same enemy IDs and pools: stronger silhouettes and distinct, predictable phase changes.
    public static class BossEncounterRules
    {
        public static float Health(EnemyKind kind)=>kind==EnemyKind.VeilBoss?42:kind==EnemyKind.OracleBoss?58:kind==EnemyKind.TideLord?108:kind==EnemyKind.TideWarden?26:kind==EnemyKind.Undertow?6:1;
        public static float Scale(EnemyKind kind)=>kind==EnemyKind.VeilBoss?1.38f:kind==EnemyKind.OracleBoss?1.58f:kind==EnemyKind.TideLord?2.36f:kind==EnemyKind.TideWarden?1.80f:1.01f;
        // 0 exposed recovery, 1 visible wind-up, 2 committed charge. Rage is sampled at cycle start.
        public static int VeilPhase(float time,bool enraged)=>time<.75f?1:time<1.65f?2:enraged&&time>=2.75f&&time<3.45f?1:enraged&&time>=3.45f&&time<4.25f?2:0;
        public const float OracleFirstBolt=2.2f,OracleSecondBolt=5.4f,OracleCycle=6.5f,OracleTell=.65f;
        public static bool OracleBolt(float before,float after,bool enraged)=>before<OracleFirstBolt&&after>=OracleFirstBolt||enraged&&before<OracleSecondBolt&&after>=OracleSecondBolt;
        public static bool OracleWarning(float time,bool enraged)=>time>=OracleFirstBolt-OracleTell&&time<OracleFirstBolt||enraged&&time>=OracleSecondBolt-OracleTell&&time<OracleSecondBolt;
        public static float SealRadius(int rings)=>rings>=3?2.6f:rings==2?2.35f:2.15f;
        public static float SealSpacing(int rings)=>rings>=3?4.7f:rings==2?4.3f:4f;
        public static int SealDamage(int rings)=>rings>=3?48:rings==2?35:28;
    }
    public static class TideRules {
        public static int Rings(EnemyKind kind)=>kind==EnemyKind.TideLord?3:kind==EnemyKind.TideWarden?2:1;
        public static bool InSeal(float x,float z,float radius)=>x*x+z*z<radius*radius;
        public static float Warning(int count,bool enraged)=>enraged?.95f:1.55f-.12f*count;
    }
    public enum EnemyKind { Squid, SkullI, SkullII, Centipede, Spider, SpiderEgg, Spiderling, VeilBoss, OracleBoss, Wraith, Maw, RiftMoth, BellPriest, Shatterling, AbyssKnight, Undertow, TideWarden, TideLord, EchoStalker, RuinHarbinger, AbyssStitcher, RiftFission }
    public enum EliteAffix { None, Carapace, Frenzy, Blood }
    // Support and split budgets do not change the existing spawn/reward rules.
    public static class CovenantEnemyRules
    {
        public const int StitcherCapacity=3,FissionCapacity=5;
        public const float HealRange=7.5f,HealWindup=1f,HealCooldown=5.5f,HealCap=1.5f;
        public static bool HealEligible(EnemyKind kind)=>kind==EnemyKind.SkullI||kind==EnemyKind.SkullII||kind==EnemyKind.Squid||kind==EnemyKind.Spider||kind==EnemyKind.Spiderling||kind==EnemyKind.Wraith||kind==EnemyKind.Maw||kind==EnemyKind.RiftMoth||kind==EnemyKind.BellPriest||kind==EnemyKind.Shatterling||kind==EnemyKind.AbyssKnight||kind==EnemyKind.Undertow||kind==EnemyKind.EchoStalker||kind==EnemyKind.RuinHarbinger||kind==EnemyKind.RiftFission;
        public static float Heal(float current,float maximum){
            if(float.IsNaN(current)||float.IsNaN(maximum)||float.IsInfinity(current)||float.IsInfinity(maximum)||current<=0||maximum<=0||current>=maximum)return 0;
            return Math.Min(maximum-current,Math.Min(HealCap,maximum*.18f));
        }
        public static int SplitCount(bool weakLethal)=>weakLethal?0:2;
    }
    public static class EliteRules
    {
        public static bool Eligible(EnemyKind kind)=>kind==EnemyKind.SkullI||kind==EnemyKind.SkullII||kind==EnemyKind.Spider||kind==EnemyKind.RiftMoth||kind==EnemyKind.Maw||kind==EnemyKind.AbyssKnight||kind==EnemyKind.RuinHarbinger;
        public static EliteAffix Valid(EnemyKind kind,EliteAffix affix)=>Eligible(kind)&&affix>=EliteAffix.Carapace&&affix<=EliteAffix.Blood?affix:EliteAffix.None;
        public static int Cap(float seconds)=>float.IsNaN(seconds)||float.IsInfinity(seconds)||seconds<45?0:seconds<120?1:2;
        public static float Chance(float seconds,int difficulty)=>.12f+(seconds>=90?.06f:0)+.05f*Math.Max(0,Math.Min(2,difficulty));
        public static float Health(EliteAffix affix)=>affix==EliteAffix.Carapace?1.65f:affix==EliteAffix.Frenzy?1.2f:affix==EliteAffix.Blood?1.35f:1f;
        public static float Tempo(EliteAffix affix)=>affix==EliteAffix.Carapace?.92f:affix==EliteAffix.Frenzy?1.18f:1f;
        public static int ContactDamage(int damage,EliteAffix affix)=>damage<=0?0:affix==EliteAffix.Blood?(int)Math.Min(int.MaxValue,Math.Ceiling(damage*1.25)):damage;
        public static int ExtraDrops(EliteAffix affix)=>affix>=EliteAffix.Carapace&&affix<=EliteAffix.Blood?2:0;
        public static float Warning(EliteAffix affix)=>ExtraDrops(affix)>0?1.2f:.95f;
    }
    // Camera and attack safety for the close-range skull variants.
    public static class SkullSafetyRules
    {
        public const int MaxConcurrentAttacks=2;
        public const float CameraClearanceDistance=1.45f;
        public static float CameraPush(float horizontalDistance)
        {
            if(float.IsNaN(horizontalDistance)||float.IsInfinity(horizontalDistance)||horizontalDistance<0)return 0;
            return Math.Max(0,CameraClearanceDistance-horizontalDistance);
        }
    }
    // Fixed-capacity ownership: no per-frame collections or allocations.
    public sealed class SkullAttackTokenManager
    {
        int first,second;
        bool hasFirst,hasSecond;
        public int ActiveCount=>(hasFirst?1:0)+(hasSecond?1:0);
        public bool Holds(int owner)=>hasFirst&&first==owner||hasSecond&&second==owner;
        public bool TryAcquire(int owner)
        {
            if(Holds(owner))return true;
            if(!hasFirst){first=owner;hasFirst=true;return true;}
            if(!hasSecond){second=owner;hasSecond=true;return true;}
            return false;
        }
        public bool Release(int owner)
        {
            if(hasFirst&&first==owner){
                if(hasSecond){first=second;hasFirst=true;hasSecond=false;}
                else{first=0;hasFirst=false;}
                return true;
            }
            if(hasSecond&&second==owner){second=0;hasSecond=false;return true;}
            return false;
        }
        public void Reset(){first=second=0;hasFirst=hasSecond=false;}
    }
    // Isolated seeded stream: rejected/capped spawns consume no random values.
    public sealed class EliteDeck
    {
        readonly ArenaRandom random;
        int misses;EliteAffix last;
        public EliteDeck(int seed){random=new ArenaRandom(seed);}
        public EliteAffix Pick(EnemyKind kind,float seconds,int active,int difficulty){
            if(!EliteRules.Eligible(kind)||Math.Max(0,active)>=EliteRules.Cap(seconds))return EliteAffix.None;
            if(misses<5&&random.Value>=EliteRules.Chance(seconds,difficulty)){misses++;return EliteAffix.None;}
            misses=0;int next=random.Range(1,last==EliteAffix.None?4:3);
            if(last!=EliteAffix.None&&next>=(int)last)next++;
            return last=(EliteAffix)next;
        }
    }
    public enum WaveTheme{Hunt,Siege,Ritual,Swarm,Bastion,Fracture}
    // Per-run RNG is isolated from particles and frame timing. A seed is enough to replay the encounter choices.
    public sealed class EncounterDeck
    {
        readonly Random random;
        readonly int[] relics={0,1,2};
        int relicAt=3;
        public const int ThemeCount=6;readonly WaveTheme[] themes={WaveTheme.Hunt,WaveTheme.Siege,WaveTheme.Ritual,WaveTheme.Swarm,WaveTheme.Bastion,WaveTheme.Fracture};
        int themeAt=ThemeCount;
        WaveTheme lastTheme;
        public WaveTheme NextWaveTheme(){
            if(themeAt==themes.Length){
                for(int i=themes.Length-1;i>0;i--){int j=random.Next(i+1);var v=themes[i];themes[i]=themes[j];themes[j]=v;}
                if(themes[0]==lastTheme){var v=themes[0];themes[0]=themes[1];themes[1]=v;}
                themeAt=0;
            }
            return lastTheme=themes[themeAt++];
        }
        // Most slots use the shared deck; one in three reinforces the wave's
        // identity without crowding out the other eligible enemies.
        public EnemyKind PickForWave(float seconds,WaveTheme theme,int slot){
            if(seconds<139||slot%3!=0)return Pick(seconds);
            bool lead=slot%6==0;
            switch(theme){
                case WaveTheme.Hunt:return lead?EnemyKind.RiftMoth:EnemyKind.SkullII;
                case WaveTheme.Siege:return lead?EnemyKind.Maw:EnemyKind.Wraith;
                case WaveTheme.Ritual:return lead?EnemyKind.BellPriest:EnemyKind.EchoStalker;
                case WaveTheme.Bastion:return lead?EnemyKind.AbyssKnight:EnemyKind.AbyssStitcher;
                case WaveTheme.Fracture:return lead?EnemyKind.RiftFission:EnemyKind.Undertow;
                default:return lead?EnemyKind.Spider:EnemyKind.Shatterling;
            }
        }
        static readonly EnemyKind[] LateCommon={EnemyKind.SkullI,EnemyKind.SkullII,EnemyKind.Squid,EnemyKind.Wraith,EnemyKind.Spider,EnemyKind.Maw,EnemyKind.Centipede,EnemyKind.RiftMoth,EnemyKind.BellPriest,EnemyKind.RuinHarbinger};
        public EncounterDeck(int seed){random=new Random(seed);}
        public float Jitter(float extent)=>(float)(random.NextDouble()*2-1)*Math.Max(0,extent);
        public EnemyKind Pick(float seconds)
        {
            if(seconds>=76){
                int special=random.Next(100);
                if(seconds>=139&&special<4)return EnemyKind.TideWarden;
                if(special>=4&&special<10)return EnemyKind.EchoStalker;
                if(special>=10&&special<15)return EnemyKind.Undertow;
                if(seconds>=88&&special>=15&&special<20)return EnemyKind.AbyssKnight;
                if(special>=20&&special<25)return EnemyKind.Shatterling;
                if(special>=25&&special<30)return EnemyKind.AbyssStitcher;
                if(special>=30&&special<35)return EnemyKind.RiftFission;
                return LateCommon[random.Next(LateCommon.Length)];
            }
            int roll=random.Next(100);if(seconds>=35&&roll<5)return EnemyKind.Undertow;if(seconds>=43&&roll>=89&&roll<94)return EnemyKind.Shatterling;
            if(seconds<15)return roll<85?EnemyKind.SkullI:EnemyKind.Squid;
            if(seconds<30)return roll<65?EnemyKind.SkullI:roll<85?EnemyKind.Squid:EnemyKind.SkullII;
            if(seconds<50)return roll<36?EnemyKind.SkullI:roll<55?EnemyKind.SkullII:roll<73?EnemyKind.Squid:roll<88?EnemyKind.Wraith:EnemyKind.Spider;
            if(seconds<59)return roll<25?EnemyKind.SkullI:roll<43?EnemyKind.SkullII:roll<55?EnemyKind.Squid:roll<67?EnemyKind.Wraith:roll<79?EnemyKind.Spider:roll<90?EnemyKind.Maw:EnemyKind.Centipede;
            if(seconds<76)return roll<22?EnemyKind.SkullI:roll<39?EnemyKind.SkullII:roll<51?EnemyKind.Squid:roll<63?EnemyKind.Wraith:roll<74?EnemyKind.Spider:roll<84?EnemyKind.Maw:roll<93?EnemyKind.Centipede:EnemyKind.RiftMoth;
            return roll<19?EnemyKind.SkullI:roll<34?EnemyKind.SkullII:roll<45?EnemyKind.Squid:roll<56?EnemyKind.Wraith:roll<66?EnemyKind.Spider:roll<75?EnemyKind.Maw:roll<83?EnemyKind.Centipede:roll<93?EnemyKind.RiftMoth:EnemyKind.BellPriest;
        }
        public int NextRelic(){
            if(relicAt==3){for(int i=2;i>0;i--){int j=random.Next(i+1);int v=relics[i];relics[i]=relics[j];relics[j]=v;}relicAt=0;}
            return relics[relicAt++];
        }
    }
    public enum FocusMode{Daggers,Lance,Scythe,EmberStar,StormOrb}
    public static class FocusRules
    {
        public static bool Unlocked(FocusMode mode,int level)=>mode==FocusMode.Daggers||mode==FocusMode.Lance&&level>=2||(mode==FocusMode.Scythe||mode==FocusMode.EmberStar)&&level>=3||mode==FocusMode.StormOrb&&level>=4;
        public static FocusMode Next(FocusMode mode,int level){for(int i=1;i<=5;i++){var candidate=(FocusMode)(((int)mode+i)%5);if(Unlocked(candidate,level))return candidate;}return FocusMode.Daggers;}
        public static float Interval(FocusMode mode)=>mode==FocusMode.Lance?.48f:mode==FocusMode.Scythe?.62f:mode==FocusMode.EmberStar?.38f:mode==FocusMode.StormOrb?.95f:.11f;
        public static int Count(FocusMode mode)=>mode==FocusMode.Scythe?7:mode==FocusMode.EmberStar?4:1;
        public static float Strength(FocusMode mode)=>mode==FocusMode.Lance?4.8f:mode==FocusMode.Scythe?1.35f:mode==FocusMode.EmberStar?1.6f:mode==FocusMode.StormOrb?3.6f:1f;
        // Nearby hostile directions, excluding forward-visible and distant actors.
        public static int ThreatSector(float side,float forward,float distance,float range=8f)
        {
            if(distance<=0||distance>range||forward>=distance*.62f)return -1;
            if(forward<-distance*.55f)return 2;
            return side<0?0:1;
        }
    }
    // Alternative attacks consume the same charges as guided daggers.
    public static class FocusAlternate
    {
        public static int Count(FocusMode mode)=>mode==FocusMode.Daggers?3:mode==FocusMode.Lance?2:mode==FocusMode.Scythe?5:mode==FocusMode.EmberStar?3:mode==FocusMode.StormOrb?1:0;
        public static float Cooldown(FocusMode mode)=>mode==FocusMode.Daggers?.72f:mode==FocusMode.Lance?.48f:mode==FocusMode.Scythe?.62f:mode==FocusMode.EmberStar?.42f:mode==FocusMode.StormOrb?.95f:0f;
        public static float Strength(FocusMode mode)=>mode==FocusMode.Daggers?1.25f:mode==FocusMode.Lance?3.2f:mode==FocusMode.Scythe?1.15f:mode==FocusMode.EmberStar?1.25f:mode==FocusMode.StormOrb?4.2f:0f;
        public static bool Guided(FocusMode mode)=>mode==FocusMode.Daggers||mode==FocusMode.EmberStar||mode==FocusMode.StormOrb;
        public static string Name(FocusMode mode)=>mode==FocusMode.Lance?"PODWÓJNA LANCA":mode==FocusMode.Scythe?"WACHLARZ SIERPÓW":mode==FocusMode.EmberStar?"TROPIĄCE GWIAZDY":mode==FocusMode.StormOrb?"TROPIĄCA KULA":"NAPROWADZANIE";
    }
    public static class EnemyTacticsRules
    {
        public static bool WraithFeint(float aimDot,float distance,float age,float nextReaction)
            =>!float.IsNaN(aimDot)&&!float.IsNaN(distance)&&!float.IsNaN(age)&&!float.IsNaN(nextReaction)&&
              aimDot>.94f&&distance>=5f&&distance<=18f&&age>=nextReaction;
    }
    public static class MobileDisplayRules
    {
        public static int RenderWidth(int height,int screenWidth,int screenHeight,bool adapt)
        {
            float ratio=adapt&&screenWidth>0&&screenHeight>0?Math.Max(.45f,Math.Min(2.7f,(float)screenWidth/screenHeight)):16f/9f;
            return Math.Max(2,(int)Math.Round(height*ratio/2f)*2);
        }
        public static bool WidthMatch(int width,int height)=>height>0&&(float)width/height<16f/9f;
        public static float TouchLookScale(int safeHeight)=>720f/Math.Max(360,safeHeight);
        public static float StreakLength(float age,float speed)=>Math.Max(0,Math.Min(1.4f,age*speed*.8f));
    }
    // Visual-only budgets: no enemy IDs, collision, economy or combat timing changes.
    // Continuous sphere and upright hero capsule contacts for the game's bounded
    // custom motion. Hitboxes, intentional spell penetration and damage rules stay separate.
    public static class BodyCollisionRules
    {
        public const float HeroRadius=.34f,HeroHeight=1.75f;
        public static bool SweepSphere(float x,float y,float z,float dx,float dy,float dz,float radius,out float t)
        {
            t=0;float c=x*x+y*y+z*z-radius*radius,a=dx*dx+dy*dy+dz*dz,b=x*dx+y*dy+z*dz;
            if(float.IsNaN(c)||float.IsNaN(a)||float.IsNaN(b)||float.IsInfinity(c)||float.IsInfinity(a)||radius<=0||a<.00000001f)return false;
            if(c<=0)return b<0; // let a pre-existing overlap separate without trapping the actor
            if(b>=0)return false;float disc=b*b-a*c;if(disc<0)return false;
            float time=(-b-(float)Math.Sqrt(disc))/a;if(time<0||time>1)return false;
            t=time;return true;
        }
        public static bool ProjectileHit(float x,float y,float z,float dx,float dy,float dz,float radius,out float t){
            t=0;if(radius<=0)return false;
            if(x*x+y*y+z*z<=radius*radius)return true;
            return SweepSphere(x,y,z,dx,dy,dz,radius,out t);
        }
        public static bool PlayerOverlap(float x,float y,float z,float ex,float ey,float ez,float bodyRadius){
            float gy=ey-Math.Max(y+HeroRadius,Math.Min(y+HeroHeight-HeroRadius,ey)),gx=ex-x,gz=ez-z,sum=HeroRadius+bodyRadius;
            return gx*gx+gy*gy+gz*gz<=sum*sum;
        }
        public static bool SweepPlayer(float x,float y,float z,float dx,float dy,float dz,float ex,float ey,float ez,float bodyRadius,
            out float t,out float nx,out float ny,out float nz)
        {
            float best=2,bx=0,by=0,bz=0,sum=bodyRadius+HeroRadius;
            void Consider(float when,float gx,float gy,float gz){
                if(when>=best)return;
                float length=(float)Math.Sqrt(gx*gx+gy*gy+gz*gz);
                if(length<.00001f){gx=-dx;gy=-dy;gz=-dz;length=(float)Math.Sqrt(gx*gx+gy*gy+gz*gz);}
                if(length<.00001f)return;best=when;bx=gx/length;by=gy/length;bz=gz/length;
            }
            float sideX=x-ex,sideZ=z-ez;
            if(SweepSphere(sideX,0,sideZ,dx,0,dz,sum,out float side)){
                float baseY=y+dy*side;
                if(ey>=baseY+HeroRadius&&ey<=baseY+HeroHeight-HeroRadius)Consider(side,sideX+dx*side,0,sideZ+dz*side);
            }
            for(int end=0;end<2;end++){
                float gapY=y+(end==0?HeroRadius:HeroHeight-HeroRadius)-ey;
                if(SweepSphere(sideX,gapY,sideZ,dx,dy,dz,sum,out float hit))Consider(hit,sideX+dx*hit,gapY+dy*hit,sideZ+dz*hit);
            }
            t=best;nx=bx;ny=by;nz=bz;return best<=1;
        }
        // Resolve sphere overlap horizontally, respecting actual vertical separation.
        // Equal centres use a deterministic choice rather than gameplay RNG.
        public static bool Push(float ax,float ay,float az,float bx,float by,float bz,float combined,float fallback,out float dx,out float dz){
            dx=dz=0;float y=by-ay,limit=combined*combined-y*y;if(limit<=0||float.IsNaN(limit))return false;
            float x=ax-bx,z=az-bz,d=x*x+z*z;if(float.IsNaN(d)||d>=limit)return false;
            float r=(float)Math.Sqrt(limit);
            if(d<.00000001f){dx=fallback<0?-r:r;return true;}
            float distance=(float)Math.Sqrt(d),gain=(r-distance)/distance;dx=x*gain;dz=z*gain;return true;
        }
    }

    // Display policy, separate from movement, collision and profile rules.
    public static class HdrQualityRules
    {
        public const int MobileNativePixels=4200000,DesktopNativePixels=8294400;
        public static bool UseHdr(bool requested,int quality,bool supported)=>requested&&quality>0&&supported;
        public static void NativeSize(int screenWidth,int screenHeight,bool mobile,int maxTexture,out int width,out int height){
            int w=Math.Max(2,screenWidth),h=Math.Max(2,screenHeight),max=Math.Max(2,maxTexture),pixels=mobile?MobileNativePixels:DesktopNativePixels;
            double factor=Math.Min(1d,Math.Min((double)max/Math.Max(w,h),Math.Sqrt((double)pixels/((double)w*h))));
            width=Math.Max(2,(int)(w*factor/2)*2);height=Math.Max(2,(int)(h*factor/2)*2);
        }
        public static int CapChoice(int value)=>value==0||value==30||value==60||value==90||value==120?value:60;
        public static int NextCap(int current)=>current==30?60:current==60?90:current==90?120:current==120?0:30;
        public static int CapTarget(int choice,bool mobile,int refresh){
            choice=CapChoice(choice);int rate=refresh>=24&&refresh<=360?refresh:60;
            return mobile?(choice==0?rate:Math.Min(choice,rate)):choice==0?-1:choice;
        }
        public static int Samples(int quality,bool mobile,int width,int height){
            long pixels=(long)width*height;
            return mobile||quality==0||pixels>4200000?1:quality==1||pixels>2400000?2:4;
        }
        // Smooth shoulder in displayed color space, preserves low tones and color ratios.
        public static float Shoulder(float peak){
            if(float.IsNaN(peak)||peak<=0)return 0;if(float.IsInfinity(peak))return 1;
            if(peak<=.82f)return peak;float extra=peak-.82f;return .82f+.18f*extra/(extra+.18f);
        }
    }

    // An opt-in desktop budget independent of Android quality and dynamic resolution.
    public static class DesktopRenderRules
    {
        public static bool RichSurface(bool ultra,bool mobile,bool supported)=>ultra&&!mobile&&supported;
        public static int QualityChoice(int value,bool mobile)=>Math.Max(0,Math.Min(mobile?2:3,value));
        public static int Resolution(int value)=>Math.Max(0,Math.Min(4,value));
        public static int NextResolution(int value)=>(Resolution(value)+1)%5;
        public static int Percent(int mode)=>Resolution(mode)==2?125:Resolution(mode)==3?150:Resolution(mode)==4?200:100;
        public static void Size(int screenWidth,int screenHeight,int mode,int maxTexture,out int width,out int height){
            int w=Math.Max(2,screenWidth),h=Math.Max(2,screenHeight),max=Math.Max(2,maxTexture);
            double factor=Math.Min(Percent(mode)/100d,Math.Min((double)max/Math.Max(w,h),Math.Sqrt((double)HdrQualityRules.DesktopNativePixels/((double)w*h))));
            width=Math.Max(2,(int)(w*factor/2)*2);height=Math.Max(2,(int)(h*factor/2)*2);
        }
        public static float ShadowDistance(bool ultra)=>ultra?52:38;
        public static int ShadowMap(bool ultra)=>ultra?4096:2048;
        public static int LightBudget(bool ultra)=>ultra?8:4;
        public static int CapChoice(int value)=>value==144||value==165||value==240?value:HdrQualityRules.CapChoice(value);
        public static int NextCap(int current)=>current==120?144:current==144?165:current==165?240:current==240?0:HdrQualityRules.NextCap(CapChoice(current));
    }
    // One world antialiasing method at a time: MSAA where memory permits,
    // a post AA pass for larger targets, never both. The overlay UI stays native.
    public static class ClarityRules
    {
        public const int Auto=0,Off=1,Fxaa=2,Smaa=3,Msaa=4,Taa=5;
        public const int PremiumMobilePixels=3200000,DesktopAutoPixels=4200000;
        public static int Choice(int value)=>Math.Max(Auto,Math.Min(Taa,value));
        public static int Next(int value,bool mobile=false)=>mobile&&Choice(value)==Taa?Auto:(Choice(value)+1)%(mobile?5:6);
        public static bool PremiumMobile(bool mobile,int ramMb,int quality)=>mobile&&ramMb>=4096&&quality>=2;
        public static int DesktopAutoHeight(bool ultra)=>ultra?int.MaxValue:1440;
        public static void DesktopAutoSize(int w,int h,bool ultra,int maxTexture,out int width,out int height){
            // Preserve the established 720p minimum in small desktop windows without changing mobile budgets.
            w=Math.Max(2,w);h=Math.Max(2,h);double factor=Math.Max(1d,720d/Math.Min(w,h));
            int scaledW=(int)Math.Min(int.MaxValue,Math.Ceiling(w*factor)),scaledH=(int)Math.Min(int.MaxValue,Math.Ceiling(h*factor));
            Fit(scaledW,scaledH,DesktopAutoHeight(ultra),ultra?HdrQualityRules.DesktopNativePixels:DesktopAutoPixels,maxTexture,out width,out height);
        }
        public static void Fit(int screenWidth,int screenHeight,int requestedHeight,int pixels,int maxTexture,out int width,out int height){
            int w=Math.Max(2,screenWidth),h=Math.Max(2,screenHeight),max=Math.Max(2,maxTexture);
            double f=Math.Min(1d,Math.Min((double)Math.Max(2,requestedHeight)/h,Math.Min((double)max/Math.Max(w,h),Math.Sqrt((double)Math.Max(4,pixels)/((double)w*h)))));
            width=Math.Max(2,(int)(w*f/2)*2);height=Math.Max(2,(int)(h*f/2)*2);
        }
        public static int DesiredSamples(int choice,int quality,bool mobile,int w,int h,int memoryMb,bool postSupported){
            long pixels=(long)Math.Max(2,w)*Math.Max(2,h);
            choice=Choice(choice);
            if(quality<=0||choice==Off)return 1;
            if(choice==Fxaa||choice==Smaa||choice==Taa){if(postSupported)return 1;choice=Msaa;}
            if(mobile)return choice==Msaa&&memoryMb>=4096&&pixels<=1400000?2:1;
            if(choice==Msaa&&quality>=2&&memoryMb>=6144&&pixels<=2073600)return 8;
            return HdrQualityRules.Samples(quality,false,w,h);
        }
        public static bool TemporalEligible(int quality,bool mobile,int w,int h,int vramMb,bool rendererReady)
            =>!mobile&&quality>=2&&vramMb>=4096&&rendererReady&&w>0&&h>0&&(long)w*h<=DesktopAutoPixels;
        public static int PostMode(int choice,int quality,bool mobile,int w,int h,int actualSamples,bool supported,bool temporalSupported=false){
            if(!supported||quality<=0||actualSamples>1||Choice(choice)==Off)return Off;
            if(choice==Fxaa)return Fxaa;
            if(choice==Taa&&temporalSupported&&!mobile&&quality>=2)return Taa;
            long pixels=(long)Math.Max(2,w)*Math.Max(2,h);
            // 4K/SSAA and large mobile render targets prefer the one-pass filter.
            return quality>=2&&pixels<=(mobile?2400000:4200000)?Smaa:choice==Smaa&&pixels<=(mobile?2400000:4200000)?Smaa:Fxaa;
        }
        public static bool FullHdrPrecision(bool hdr,int quality,bool mobile,int w,int h,int ramMb)
            =>hdr&&quality>=2&&(!mobile||(ramMb>=4096&&(long)Math.Max(2,w)*Math.Max(2,h)<=2400000));
    }
    // Presentation only; mirrors the math used in the contact and grade shaders.
    public static class SurfaceClarityRules
    {
        static float Unit(float x)=>float.IsNaN(x)?0:Math.Max(0,Math.Min(1,x));
        static float Smooth(float a,float b,float x){float t=Unit((x-a)/(b-a));return t*t*(3-2*t);}
        public static float DetailStrength(int quality,bool mobile,bool universal,int w,int h,int displayW,int displayH)
            =>quality>=2&&!mobile&&universal&&w>=2&&h>=2&&(long)w*h<=4200000?
                ((long)w*h<(long)Math.Max(2,displayW)*Math.Max(2,displayH)?.26f:.16f):0;
        public static float DetailLuma(float center,float peak,float mean,float low,float high,float strength){
            if(center<=0||strength<=0)return center;
            float range=Math.Max(0,high-low);
            float mask=Smooth(.005f,.025f,range)*(1-Smooth(.15f,.32f,range))*Smooth(.035f,.12f,center)*(1-Smooth(.50f,.83f,peak));
            float delta=Math.Max(-.025f,Math.Min(.025f,(center-mean)*strength*mask));
            return Math.Max(0,Math.Min(high+.012f,Math.Max(low-.012f,center+delta)));
        }
        public static float HeightPenumbra(float altitude)=>Unit(altitude/6f);
        public static float ContactProfile(float radialSquared,float height){
            float outer=Unit(1-radialSquared);outer*=outer;
            float inner=Unit(1-radialSquared*2.7f);inner*=inner;
            return outer+(inner-outer)*(.62f-.42f*Unit(height));
        }
        public static float FogTransmission(float density,float distance,bool squared){
            if(float.IsNaN(density)||float.IsNaN(distance))return 0;
            double x=Math.Max(0,density)*Math.Max(0,distance);
            return (float)Math.Exp(-(squared?x*x:x));
        }
    }
    public static class VisualDepthRules
    {
        public const int MobilePixels=2400000;
        public static float FocusEmission(int level,bool evolved)=>.16f+.065f*Math.Max(1,Math.Min(4,level))+(evolved?.045f:0);
        static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        static float Clamp(float v,float min,float max)=>Math.Max(min,Math.Min(max,Finite(v)?v:min));
        public static int MobileTarget(int quality)=>quality<=0?360:quality==1?810:1080;
        public static float ShadowDistance(int quality,bool mobile)=>quality<=0?0:mobile?(quality>=2?18:0):quality==1?22:38;
        public static int UrpLightBudget(int quality,bool mobile)=>quality<=0?(mobile?1:2):quality==1?(mobile?2:4):4;
        public static int DepthBits(int quality,bool universal,bool mobile)=>quality>=2||(universal&&quality==1)?24:16;
        public static int BudgetHeight(int requested,int screenWidth,int screenHeight){
            int h=Math.Max(2,Math.Min(requested,Math.Max(2,screenHeight/2*2))/2*2);
            while(h>2&&(long)MobileDisplayRules.RenderWidth(h,screenWidth,screenHeight,true)*h>MobilePixels)h-=2;
            return h;
        }
        public static float Key(int darkness)=>darkness<=0?1:darkness==1?.60f:.34f;
        public static float Rim(int darkness)=>darkness<=0?1:darkness==1?.78f:.50f;
        public static float Beacon(int darkness)=>darkness<=0?1:darkness==1?.37f:.20f;
        public static float ShadowRadius(float bodyRadius,float altitude)
            =>Clamp(Clamp(bodyRadius,.15f,1.7f)*(1.12f+.07f*Clamp(altitude,0,6)),.25f,2.2f);
        public static float ShadowOpacity(int quality,float altitude)
            =>(quality<=0?.30f:quality==1?.40f:.25f)*Clamp(1-Clamp(altitude,0,7)/8f,.14f,1);
        public static bool ShadowInside(float x,float z,float radius,float altitude,float arenaRadius=ArenaRules.Radius){
            if(!Finite(x)||!Finite(z)||!Finite(radius)||!Finite(altitude)||altitude<-.1f||altitude>7||radius<.1f||radius>2.2f)return false;
            float limit=arenaRadius-radius-.08f;return x*x+z*z<limit*limit;
        }
        public static float SmoothRadius(float before,float a,float b,float after,float t){
            if(t<=0)return a;if(t>=1)return b;
            float u=t*t,v=u*t;
            float result=.5f*((2*a)+(-before+b)*t+(2*before-5*a+4*b-after)*u+(-before+3*a-3*b+after)*v);
            return Clamp(result,Math.Min(a,b),Math.Max(a,b));
        }
    }
    public static class ArenaDressingRules
    {
        public const int BannerCount = 12;
        public const int ChainCount = 8;
        public const int DebrisCount = 36;
        public const float DebrisMinRadius = 20.10f;
        public const float DebrisMaxRadius = 23.14f;
        public const float MaxDebrisHeight = .13f;
        static float Unit(int value) => (value % 13 + 13) % 13;
        public static float DebrisRadius(int index) => DebrisMinRadius + Unit(Math.Max(0, index) * 7) * .245f;
        public static float DebrisAngle(int index) => Math.Max(0, index) * 2.39996323f;
        public static float DebrisHeight(int index) => .055f + (Math.Max(0, index) % 4) * .025f;
        public static bool FloorDetailSafe(float radius, float height)
            => !float.IsNaN(radius) && !float.IsInfinity(radius) &&
               !float.IsNaN(height) && !float.IsInfinity(height) &&
               radius >= DebrisMinRadius && radius <= DebrisMaxRadius &&
               height >= 0 && height <= MaxDebrisHeight &&
               radius + .62f < ArenaRules.Radius;
    }
    public static class AtmosphereRules
    {
        public static bool Enrage(float hp,bool already)=>!already&&hp>0&&hp<=.35f;
        public static float ThreatIntensity(float edge,float proximity,bool boss)=>Math.Max(0,Math.Min(1,Math.Max(edge,Math.Max(proximity,boss?.45f:0))));
        public static bool PaletteUnlocked(int palette,float bestSeconds)=>palette==0||palette==1&&bestSeconds>=30||palette==2&&bestSeconds>=60||palette==3&&bestSeconds>=120;
        public static int NextPalette(int current,float bestSeconds){for(int i=1;i<=4;i++){int p=(current+i)%4;if(PaletteUnlocked(p,bestSeconds))return p;}return 0;}
    }
    public static class WaveBudget
    {
        public static int Cap(float time)=>time<15?6:time<45?9:time<90?13:time<150?18:22;
        public static float Interval(float time)=>time<30?.85f:time<90?.68f:.50f;
        public static int QueueLimit(float time)=>Math.Min(26,Cap(time)+6);
        public static bool NormalReleaseAllowed(float time,float next,int active)=>time>=next&&active<Cap(time);
        public static bool BonusGem(int kills,int power)=>kills>0&&kills%4==0&&power<3;
    }
    // Keep the 22-enemy legacy budget for the reproducible render benchmark and authored non-Survival modes.
    // Endless Survival has separate population and replenishment targets; no catch-up burst.
    public static class HordePressureRules
    {
        public const int DesktopMax=48,MobileMax=32,QueueMax=40;
        static float Time(float value)=>float.IsNaN(value)||float.IsInfinity(value)?0:Math.Max(0,value);
        public static int PlannedCap(float seconds,bool mobile,int difficulty,int mode)
        {
            float t=Time(seconds);
            if(mode!=RunOptions.Survival)return WaveBudget.Cap(t);
            int cap=mobile?(t<15?6:t<45?10:t<90?14:t<150?20:t<240?24:t<420?28:MobileMax):
                (t<15?6:t<45?12:t<90?18:t<150?26:t<240?34:t<420?42:DesktopMax);
            if(t>=45)cap+=2*Math.Max(0,Math.Min(2,difficulty));
            return Math.Min(mobile?MobileMax:DesktopMax,cap);
        }
        public static int EffectiveCap(float seconds,bool mobile,int difficulty,int mode,int penalty)
        {
            int cap=PlannedCap(seconds,mobile,difficulty,mode);
            return mode==RunOptions.Survival&&mobile?Math.Max(6,cap-Math.Max(0,Math.Min(12,penalty))):cap;
        }
        // Keep space for a scheduled boss, not an extra body every time a normal or summoned foe releases.
        public static int NormalCap(float seconds,int cap,int mode,bool bossActive)=>
            Math.Max(0,Math.Max(0,cap)-(mode==RunOptions.Survival&&!bossActive&&Time(seconds)>=45?1:0));
        public static int QueueLimit(int cap,int mode){int limit=mode==RunOptions.Survival?QueueMax:26;return Math.Min(limit,Math.Max(0,Math.Min(limit,cap))+6);}
        public static float ReleaseInterval(float seconds,int mode)
        {
            float t=Time(seconds);
            return mode==RunOptions.Survival?(t<30?.85f:t<90?.63f:t<150?.52f:.48f):WaveBudget.Interval(t);
        }
        public static int PressureFloor(float seconds,int normalCap)
        {
            float t=Time(seconds);int cap=Math.Max(0,normalCap);
            if(t<12)return 0;
            int floor=t<30?3:t<60?5:t<100?9:t<150?13:(int)Math.Floor(cap*(t<240?.66f:t<420?.74f:.8f));
            return Math.Min(cap,floor);
        }
        public static int Request(float seconds,int normalCap,int active,int waiting,int summons)
        {
            if(waiting!=0)return 0;
            float t=Time(seconds);
            long occupied=(long)Math.Max(0,active)+Math.Max(0,summons);
            int gap=(int)Math.Max(0,PressureFloor(t,normalCap)-occupied);
            return Math.Min(gap,t<45?1:t<120?2:3);
        }
        public static float ReinforcementDelay(float seconds)
        {
            float t=Time(seconds);return t<30?4.8f:t<90?3.5f:t<150?2.7f:t<240?2.2f:1.75f;
        }
        public static int LateWaveCount(int wave,int cap,int mode)
        {
            int safe=Math.Max(0,Math.Min(10000,wave));
            return mode==RunOptions.Survival?Math.Min(Math.Max(0,cap),Math.Min(24,7+2*safe)):Math.Min(17,7+safe);
        }
        public static float LateWaveDelay(int wave,int mode)
        {
            int safe=Math.Max(0,wave);
            return mode==RunOptions.Survival?Math.Max(6.5f,10.5f-safe*.32f):Math.Max(7.5f,12-safe*.27f);
        }
    }
    // Mobile Survival only. Observe completed rendered frames, never fixed substeps.
    // Two slow 2s windows to shed four slots; five healthy windows to regain them.
    // Existing actors stay alive; a lower cap merely pauses new normal spawns.
    public sealed class HordeFrameBudget
    {
        int tier,badWindows,goodWindows,target;
        float windowTime;int frames;
        public int PenaltySlots=>tier*4;
        void ClearWindow(){windowTime=0;frames=0;}
        void ClearTrend(){ClearWindow();badWindows=goodWindows=0;}
        public void Reset(){tier=target=0;ClearTrend();}
        public void Sample(float frameSeconds,int targetFps)
        {
            if(!(frameSeconds>0)||float.IsInfinity(frameSeconds)||frameSeconds>.25f){ClearTrend();return;}
            int fps=Math.Max(30,Math.Min(120,targetFps>0?targetFps:60));
            if(fps!=target){target=fps;ClearTrend();}
            windowTime+=frameSeconds;frames++;
            if(windowTime<2f)return;
            float average=windowTime/frames,budget=1f/fps;ClearWindow();
            if(average>budget*1.35f){
                goodWindows=0;
                if(++badWindows>=2){tier=Math.Min(3,tier+1);badWindows=0;}
            }else if(average<=budget*1.12f){
                badWindows=0;
                if(++goodWindows>=5){tier=Math.Max(0,tier-1);goodWindows=0;}
            }else badWindows=goodWindows=0;
        }
    }
    // Run identity is immutable once play starts; non-Survival modes retain authored pressure.
    public static class RunOptions
    {
        public const int Survival=0,Rush=1,Daily=2,Expedition=3,Campaign=4,ModeCount=5;public static int ClampMode(int value)=>Math.Max(0,Math.Min(ModeCount-1,value));
        public static int Clamp(int value)=>Math.Max(0,Math.Min(2,value));
        public static string ModeName(int mode)=>new[]{"Przetrwanie","Rytuał Strażników","Szept dnia","Pielgrzymka","Kampania"}[ClampMode(mode)];
        public static string DifficultyName(int difficulty)=>new[]{"Normalny","Groza","Koszmar"}[Clamp(difficulty)];
        public static int ContactDamage(int damage,int difficulty)=>damage<=0?0:(int)Math.Min(int.MaxValue,Math.Round(damage*(difficulty==2?1.50: difficulty==1?1.25:1),MidpointRounding.AwayFromZero));
        public static float EnemyTempo(int difficulty)=>difficulty==2?1.17f:difficulty==1?1.08f:1f;
        public static float BossDelay(int defeated)=>Math.Max(3,8-Math.Max(0,defeated));
        public static EnemyKind RushBoss(int defeated)=>defeated%4==3?EnemyKind.TideLord:defeated%2==0?EnemyKind.VeilBoss:EnemyKind.OracleBoss;
        public static int DailySeed(int day)=>unchecked(day*1664525+1013904223);
        public static int Day(DateTime utc)=>utc.Year*10000+utc.Month*100+utc.Day;
        public static string Description(int mode,int difficulty)=> (mode==Campaign?"Dziewięć misji, trzy akty i 27 gwiazd. Wybierz odblokowaną misję.":mode==Expedition?"Trzy akty, trzech bossów i fizyczne portale; wybierz schronienie lub ryzyko.":mode==Rush?"Powtarzający się rytuał: Strażnik i Wyrocznia.":mode==Daily?"Codzienny układ fal i darów (UTC).":"Klasyczna próba, pięć etapów i niekończące się fale.")+"\n"+(difficulty==2?"Obrażenia +50%, tempo +17%.":difficulty==1?"Obrażenia +25%, tempo +8%.":"Oryginalny balans walki.");
    }
    // V3 baseline classes, with the original Wanderer retained for old saves and scores.
    public static class HeroRules
    {
        public const int Count=7;
        static readonly string[] Names={"Wędrowiec","Łowca Cieni","Piromanta","Inkwizytor","Żniwiarz","Nekromanta","Alchemik"};
        static readonly string[] Descriptions={"Oryginalny balans. Sztylety.","Sztylety, +12% prędkości. Co 4 zabójstwa odnawia unik.","Oko Burzy, +10 PŻ, +22% obrażeń obszarowych.","Lanca, +4% prędkości, +20% obrażeń w słaby punkt, tarcza.","Sierp, +35 PŻ, +2 PŻ za pokonanie wroga.","Lanca, +15 PŻ, +2% prędkości, +10% obszarowe, +8% słaby punkt, tarcza. Co 5 zabójstw fala dusz; co 25 odnawia tarczę.","Gwiazda Popiołu, +20 PŻ, +6% prędkości, +15% obszarowe, podwójne klejnoty."};
        static readonly int[] Costs={0,0,45,65,80,110,110}, Achievement={-1,-1,0,2,1,10,8}, Health={0,0,10,0,35,15,20};
        static readonly float[] Speeds={1,1.12f,1,1.04f,1,1.02f,1.06f}, Crit={1,1,1,1.20f,1,1.08f,1}, Aoe={1,1,1.22f,1,1.08f,1.10f,1.15f};
        static readonly FocusMode[] Forms={FocusMode.Daggers,FocusMode.Daggers,FocusMode.StormOrb,FocusMode.Lance,FocusMode.Scythe,FocusMode.Lance,FocusMode.EmberStar};
        static int Safe(int i)=>i>=0&&i<Count?i:0;
        public static string Name(int i)=>Names[Safe(i)];
        public static string Describe(int i)=>Descriptions[Safe(i)];
        public static int Cost(int i)=>3*Costs[Safe(i)];
        public static int RequiredAchievement(int i)=>Achievement[Safe(i)];
        public static int Hp(int i)=>Health[Safe(i)];
        public static float Speed(int i)=>Speeds[Safe(i)];
        public static float Critical(int i)=>Crit[Safe(i)];
        public static float Splash(int i)=>Aoe[Safe(i)];
        public static FocusMode StartForm(int i)=>Forms[Safe(i)];
        public static bool Ward(int i)=>i==3||i==5;
        public static bool RenewWard(int i,int kills)=>i==5&&kills>0&&kills%25==0;
        public static bool RenewDash(int i,int kills)=>i==1&&kills>0&&kills%4==0;
        public static bool SoulPulse(int i,int kills)=>i==5&&kills>0&&kills%5==0;
        public static int KillHeal(int i)=>i==4?2:0;
        public static int GemCount(int i)=>i==6?2:1;
        public static bool FormAllowed(FocusMode mode,int level,int hero)=>FocusRules.Unlocked(mode,level)||mode==StartForm(hero);
        public static FocusMode NextForm(FocusMode mode,int level,int hero){for(int i=1;i<=5;i++){var next=(FocusMode)(((int)mode+i)%5);if(FormAllowed(next,level,hero))return next;}return FocusMode.Daggers;}
        public static FocusMode PreviousForm(FocusMode mode,int level,int hero){for(int i=1;i<=5;i++){var next=(FocusMode)(((int)mode+5-i)%5);if(FormAllowed(next,level,hero))return next;}return FocusMode.Daggers;}
    }
    // Affinity is earned through play on a specific unlocked hero; it is not spent.
    // PD milestone prizes are one-time because only a threshold crossing pays.
    public static class ClassAffinity
    {
        public const int MaxRank=3,MaxXP=420,PerRunCap=100;
        public static int Threshold(int rank)=>rank<=0?0:rank==1?60:rank==2?180:MaxXP;
        public static int Rank(int xp)=>xp>=MaxXP?3:xp>=180?2:xp>=60?1:0;
        public static int Prize(int rank)=>rank==1?18:rank==2?36:rank==3?60:0;
        public static int KillCadence(int rank)=>rank<=0?0:4-Math.Min(MaxRank,rank);
        public static int Earned(float seconds,int kills,int bosses){
            if(float.IsNaN(seconds)||float.IsInfinity(seconds)||seconds<12||kills<=0)return 0;
            long active=2L*kills+8L*Math.Max(0,Math.Min(kills,bosses));
            int survival=(int)Math.Min(10,seconds/15f);
            return (int)Math.Min(PerRunCap,active+survival);
        }
        public static string NextText(int xp){
            int rank=Rank(xp);
            if(rank==MaxRank)return "MISTRZ ŚCIEŻKI";
            return "CEL "+Threshold(rank+1)+" XP / +"+Prize(rank+1)+" PD";
        }
    }
    // Ultimate state is deliberately run-local, never part of EmberProfile.
    public sealed class ClassPower
    {
        public const int Limit=100;
        public int Hero {get;private set;}
        public int Charge {get;private set;}
        public bool Available {get;private set;}
        public float CueUntil {get;private set;} public int CueAmount {get;private set;}
        public bool Ready=>Available&&Charge==Limit;
        int affinityRank,normalKills;
        public void Reset(int hero,int rank=0){Available=hero>=0&&hero<HeroRules.Count;Hero=Available?hero:0;Charge=0;CueUntil=0;CueAmount=0;affinityRank=Available?Math.Max(0,Math.Min(ClassAffinity.MaxRank,rank)):0;normalKills=0;}
        void Gain(int value){if(Available)Charge=Math.Min(Limit,Charge+value);}
        public void Kill(bool boss){
            if(!Available)return;
            if(boss){Gain(30+affinityRank);return;}
            int cadence=ClassAffinity.KillCadence(affinityRank);int bonus=0;
            if(cadence>0&&++normalKills>=cadence){normalKills=0;bonus=1;}
            Gain(6+bonus);
        }
        public void Gem()=>Gain(2);
        public bool Spend(){if(!Ready)return false;Charge=0;return true;}
        public static string Name(int hero)=>hero==0?"LATARNIA SPOKOJU":hero==1?"KROK CIENIA":hero==2?"KORONA ŻARU":hero==3?"PIECZĘĆ SĄDU":hero==4?"KRWAWE ŻNIWA":hero==5?"CHÓR DUSZ":hero==6?"TRANSMUTACJA":"";
        public static string Describe(int hero)=>hero==0?"Przywróć do 36 punktów poczytalności.":hero==1?"Unik, pęd i jednorazowa osłona.":hero==2?"Osiem ognistych kul wokół bohatera.":hero==3?"Tarcza i trzy przebijające lance.":hero==4?"Odzyskaj 35 PŻ i rzuć 9 sierpów.":hero==5?"Fala dusz, bliski wybuch, grawitacja.":hero==6?"Sześć klejnotów i grawitacja.":"Nieznana moc.";
        public void RecordFeedback(float now,int amount){if(!Available||float.IsNaN(now)||float.IsInfinity(now))return;CueUntil=now+2.2f;CueAmount=Math.Max(0,amount);}
        public bool FeedbackActive(float now)=>Available&&CueUntil>0&&now<CueUntil;
        public string CueText()=>Hero==0?"POCZYTALNOŚĆ +"+CueAmount+"%":Hero==1?"PĘD / OSŁONA":Hero==2?"8 OGNISTYCH KUL":Hero==3?"OSŁONA / 3 LANCE":Hero==4?"+"+CueAmount+" PŻ / 9 SIERPÓW":Hero==5?"FALA DUSZ / GRAWITACJA":Hero==6?"6 KLEJNOTÓW / MAGNES":"";
        public static int VisualMarks(int hero)=>hero==0?4:hero==1?3:hero==2?8:hero==3?4:hero==4?5:hero==5?7:hero==6?6:0;
        public static float VisualRadius(int hero)=>hero==5?3.2f:hero==2?2.8f:hero==0?2.1f:2.4f;
    }
    // Field-only save format works with Unity JsonUtility. It never contains
    // pending rewards, combat state, active relics, or a reference to a scene.
    [Serializable]
    public sealed class ArenaRunRecord
    {
        public float seconds; public int wave,stage,kills,combo,bosses,tier,gems,score,mode,difficulty,day,hero;
        public bool Valid=>!float.IsNaN(seconds)&&!float.IsInfinity(seconds)&&seconds>0&&score>=0;
    }
    public static class RunRanking
    {
        public static int Score(float seconds,int wave,int kills,int combo,int bosses,int tier){
            double time=float.IsNaN(seconds)||float.IsInfinity(seconds)?0:Math.Max(0,seconds)*18d;
            return (int)Math.Min(int.MaxValue,time+Math.Max(0L,(long)wave-1)*140+Math.Max(0L,kills)*14+Math.Max(0L,combo)*25+Math.Max(0L,bosses)*500+Math.Max(0L,(long)tier-1)*150);
        }
        public static string Rank(int score)=>score>=6200?"S+":score>=3800?"S":score>=2200?"A":score>=1100?"B":score>=450?"C":"D";
        public static int Medal(float seconds)=>seconds>=180?4:seconds>=120?3:seconds>=60?2:seconds>=30?1:0;
        public static string MedalName(float seconds)=>new[]{"—","BRĄZ","SREBRO","ZŁOTO","PIEKIELNY"}[Medal(seconds)];
        public static ArenaRunRecord[] Top(ArenaRunRecord[] old,ArenaRunRecord next=null){
            var list=new System.Collections.Generic.List<ArenaRunRecord>();if(old!=null)foreach(var row in old)if(row!=null&&row.Valid)list.Add(row);if(next!=null&&next.Valid)list.Add(next);
            list.Sort((a,b)=>{int score=b.score.CompareTo(a.score);return score!=0?score:b.seconds.CompareTo(a.seconds);});if(list.Count>5)list.RemoveRange(5,list.Count-5);return list.ToArray();
        }
    }
    // Permanent discoverable enemy records and one-time rewards. Keep enum ordinals stable for old saves.
    public static class ArenaCodex
    {
        public const int EnemyCount=22,AchievementCount=12;
        static readonly string[] enemyNames={"Ośmiornica","Czaszka I","Czaszka II","Stonoga","Pająk","Jajo pająka","Pajączek","Strażnik Zasłony","Wyrocznia Głębin","Widmo","Paszcza","Ćma otchłani","Kapłan dzwonu","Pękacz","Rycerz Otchłani","Topielec","Dzwonnik przypływu","Lewiatan bez dna","Latarnik Echa","Mi-Go / Zwiadowca","Zszywacz Głębin","Rozszczepieniec"};
        static readonly string[] tactics={"Celuj w kryształ; przerwij przyzywanie.","Utrzymuj ruch; groźne w grupach.","Zmień kierunek po zapowiedzi szarży.","Trafiaj w widoczne segmenty.","Uskocz podczas przygotowania skoku.","Zniszcz przed wykluciem małych.","Nie pozwól otoczyć się rojowi.","Uskok w bok; w furii dwie szarże. Trafiaj w oko.","Poczekaj na otwarcie oka; w furii dwa ostrzeżenia i pociski.","Niszcz z dystansu, unikaj magicznych pocisków.","Atakuj rdzeń, gdy otwiera osłonę.","Omiń kierunek rzutu po zapowiedzi.","Najpierw kapłan; fioletowy krąg chroni innych.","Opuść czerwony krąg albo zniszcz rdzeń przed wybuchem.","Obejdź gardę; celuj w rdzeń na plecach.","Zejdź z turkusowej pieczęci, zanim się zamknie.","Miniboss: strzał w oko przerywa rytuał. Opuść dwa szerokie kręgi.","Olbrzym: traf w oko podczas inkantacji lub opuść trzy szerokie kręgi.","Oko rozbłyska przed strzałem. Zestrzel pocisk lub zejdź z jego toru.","Gdy oko jaśnieje, zejdź z toru szarży. Po niej unikaj pocisku.","Przerwij zieloną wiązkę trafieniem w gardziel; nie pozwól mu zszyć innych.","Traf w gardziel przy ostatnim ciosie, aby powstrzymać rozdwojenie."};
        static readonly string[] achNames={"Pierwszy Zryw","Żniwiarz","Łamacz Koron","Płomienna Seria","Iskra","Podtrzymany Ogień","Złoty Żar","Nieugaszony","Wybraniec Darów","Wędrowiec Czasu","Kronikarz","Strażnik Iskry"};
        static readonly string[] objectives={"Pokonaj 25 przeciwników łącznie.","Pokonaj 200 przeciwników łącznie.","Pokonaj pierwszego bossa.","Osiągnij serię 15.","Przetrwaj 30 sekund.","Przetrwaj 60 sekund.","Przetrwaj 120 sekund.","Przetrwaj 180 sekund.","Wybierz 3 dary w jednej próbie.","Wykonaj 3 idealne uniki w jednej próbie.","Pokonaj wszystkie 22 typy.","Osiągnij piąty etap."};
        static readonly int[] rewards={10,24,16,18,8,12,22,32,14,16,35,28};
        public static string Name(EnemyKind kind)=>(uint)kind<EnemyCount?enemyNames[(int)kind]:"Nieznany";
        public static string Tactic(EnemyKind kind)=>(uint)kind<EnemyCount?tactics[(int)kind]:"";
        public static string Achievement(int n)=>n>=0&&n<AchievementCount?achNames[n]:"—";
        public static string Objective(int n)=>n>=0&&n<AchievementCount?objectives[n]:"";
        public static int Reward(int n)=>n>=0&&n<AchievementCount?3*rewards[n]:0;
        public static bool Qualifies(int n,EmberProfile p,float seconds,int stage,int picks,int evades){
            switch(n){case 0:return p.totalKills>=25;case 1:return p.totalKills>=200;case 2:return p.bosses>0;case 3:return p.bestCombo>=15;case 4:return seconds>=30;case 5:return seconds>=60;case 6:return seconds>=120;case 7:return seconds>=180;case 8:return picks>=3;case 9:return evades>=3;case 10:return p.Discovered>=EnemyCount;case 11:return stage>=5;default:return false;}
        }
    }
    [Serializable]
    public sealed class EmberProfile
    {
        public const int Skills=5,MaxRank=5,MaxLevel=1+Skills*MaxRank;
        public int version=1,experience,deaths,bestCombo,totalKills,bosses;
        public CampaignProgress campaign=new CampaignProgress();
        public void RepairCampaign(){if(campaign==null)campaign=new CampaignProgress();campaign.Repair();}
        public bool BankCampaign(CampaignSession run,out CampaignReceipt receipt){
            RepairCampaign();RepairShop();
            if(!campaign.Record(run,out receipt))return false;
            credits=(int)Math.Min(int.MaxValue,(long)credits+receipt.Credits);return true;
        }
                public int[] ranks=new int[Skills];
        public int credits,shopVersion,bestStage;public ArenaRunRecord[] topRuns=new ArenaRunRecord[0];public ArenaRunRecord[] variantRuns=new ArenaRunRecord[0];
        public ArenaRunRecord[] Records(int mode,int difficulty,int day=0,int hero=0){
            if(mode==0&&difficulty==0&&hero==0)return RunRanking.Top(topRuns);
            return RunRanking.Top(Array.FindAll(variantRuns??new ArenaRunRecord[0],r=>r!=null&&r.mode==mode&&r.difficulty==difficulty&&r.hero==hero&&(mode!=RunOptions.Daily||r.day==day)));
        }
        public void AddRecord(ArenaRunRecord record){
            if(record==null||!record.Valid||record.mode==RunOptions.Campaign||record.mode!=RunOptions.ClampMode(record.mode)||record.difficulty!=RunOptions.Clamp(record.difficulty))return;
            if(record.hero<0||record.hero>=HeroRules.Count)return;
            if(record.mode==0&&record.difficulty==0&&record.hero==0){topRuns=RunRanking.Top(topRuns,record);return;}
            var all=new System.Collections.Generic.List<ArenaRunRecord>(Array.FindAll(variantRuns??new ArenaRunRecord[0],r=>r!=null&&r.Valid&&!(r.mode==record.mode&&r.difficulty==record.difficulty&&r.hero==record.hero)));
            all.AddRange(RunRanking.Top(Records(record.mode,record.difficulty,record.day,record.hero),record));variantRuns=all.ToArray();
        }
        public int selectedHero,heroMask=3;
        public int[] heroMastery=new int[HeroRules.Count];
        public int[] heroAffinity=new int[HeroRules.Count];
        public int HeroAffinityXP(int hero)=>HeroUnlocked(hero)&&heroAffinity!=null&&hero<heroAffinity.Length?Math.Max(0,Math.Min(ClassAffinity.MaxXP,heroAffinity[hero])):0;
        public int HeroAffinityRank(int hero)=>ClassAffinity.Rank(HeroAffinityXP(hero));
        public bool ValidHeroAffinity(){
            if(heroAffinity==null)return true; // EMBER1 before this optional field
            if(heroAffinity.Length!=HeroRules.Count)return false;
            for(int i=0;i<heroAffinity.Length;i++)if(heroAffinity[i]<0||heroAffinity[i]>ClassAffinity.MaxXP||!HeroUnlocked(i)&&heroAffinity[i]!=0)return false;
            return true;
        }
        internal int AwardHeroAffinity(int hero,int amount,out int bonus){
            bonus=0;if(!HeroUnlocked(hero)||amount<=0)return 0;
            RepairHeroes();
            int before=HeroAffinityXP(hero),after=Math.Min(ClassAffinity.MaxXP,before+Math.Min(amount,ClassAffinity.PerRunCap));
            for(int rank=ClassAffinity.Rank(before)+1;rank<=ClassAffinity.Rank(after);rank++)bonus+=ClassAffinity.Prize(rank);
            heroAffinity[hero]=after;return after-before;
        }
        public bool HeroUnlocked(int hero)=>hero>=0&&hero<HeroRules.Count&&(hero<2||(heroMask&(1<<hero))!=0);
        public bool BuyHero(int hero){
            RepairShop();
            if(hero<2||hero>=HeroRules.Count||HeroUnlocked(hero)||credits<HeroRules.Cost(hero))return false;
            int achievement=HeroRules.RequiredAchievement(hero);if(achievement>=0&&!HasAchievement(achievement))return false;
            credits-=HeroRules.Cost(hero);heroMask|=1<<hero;return true;
        }
        public bool EquipHero(int hero){if(!HeroUnlocked(hero))return false;selectedHero=hero;return true;}
        public int HeroMasteryRank(int hero)=>hero>=0&&hero<HeroRules.Count&&heroMastery!=null&&hero<heroMastery.Length?Math.Max(0,Math.Min(3,heroMastery[hero])):0;
        public int HeroMasteryCost(int hero)=>!HeroUnlocked(hero)||HeroMasteryRank(hero)>=3?-1:90*(HeroMasteryRank(hero)+1);
        public bool BuyHeroMastery(int hero){RepairHeroes();RepairShop();int cost=HeroMasteryCost(hero);if(cost<0||credits<cost)return false;credits-=cost;heroMastery[hero]++;return true;}
        public void RepairHeroes(){
            heroMask=(Math.Max(0,heroMask)&((1<<HeroRules.Count)-1))|3;if(!HeroUnlocked(selectedHero))selectedHero=0;
            if(heroMastery==null||heroMastery.Length!=HeroRules.Count){var previous=heroMastery;heroMastery=new int[HeroRules.Count];if(previous!=null)Array.Copy(previous,heroMastery,Math.Min(previous.Length,heroMastery.Length));}
            for(int i=0;i<heroMastery.Length;i++)heroMastery[i]=Math.Max(0,Math.Min(3,heroMastery[i]));
            if(heroAffinity==null)heroAffinity=new int[HeroRules.Count];else if(heroAffinity.Length!=HeroRules.Count)Array.Resize(ref heroAffinity,HeroRules.Count);
            for(int i=0;i<heroAffinity.Length;i++)heroAffinity[i]=HeroUnlocked(i)?Math.Max(0,Math.Min(ClassAffinity.MaxXP,heroAffinity[i])):0;
        }
        public int[] enemyKills=new int[ArenaCodex.EnemyCount];public int achievementMask,equippedTitle=-1;
        public int KillsOf(EnemyKind kind)=>enemyKills!=null&&(uint)kind<enemyKills.Length?Math.Max(0,enemyKills[(int)kind]):0;
        public int Discovered{get{int n=0;if(enemyKills!=null)for(int i=0;i<Math.Min(enemyKills.Length,ArenaCodex.EnemyCount);i++)if(enemyKills[i]>0)n++;return n;}}
        public bool HasAchievement(int n)=>n>=0&&n<ArenaCodex.AchievementCount&&(achievementMask&(1<<n))!=0;
        public int Achievements{get{int n=0;for(int i=0;i<ArenaCodex.AchievementCount;i++)if(HasAchievement(i))n++;return n;}}
        public string Title=>HasAchievement(equippedTitle)?ArenaCodex.Achievement(equippedTitle):"Bez tytułu";
        public int bellLore,abyssLore;
        public bool KnowsLore(int i)=>(uint)i<LoreClock.Count&&(abyssLore&(1<<i))!=0;
        public bool RememberLore(int i){if((uint)i>=LoreClock.Count||KnowsLore(i))return false;abyssLore|=1<<i;return true;}
        public bool KnowsVerse(int verse)=>verse==0||((uint)verse<5&&(bellLore&(1<<verse))!=0);
        public void Remember(int lore){bellLore|=lore&30;if((bellLore&12)==12)bellLore|=16;}
        public void RepairCodex(){
            bellLore&=30;abyssLore&=LoreClock.All;
            if(enemyKills==null)enemyKills=new int[ArenaCodex.EnemyCount];else if(enemyKills.Length!=ArenaCodex.EnemyCount)Array.Resize(ref enemyKills,ArenaCodex.EnemyCount);
            for(int i=0;i<enemyKills.Length;i++)enemyKills[i]=Math.Max(0,enemyKills[i]);if(achievementMask<0)achievementMask=0;achievementMask&=(1<<ArenaCodex.AchievementCount)-1;if(!HasAchievement(equippedTitle))equippedTitle=-1;
        }
        public bool EquipTitle(int index){if(index!=-1&&!HasAchievement(index))return false;equippedTitle=index;return true;}
        public void AddEnemyKills(int[] counts){RepairCodex();if(counts==null)return;for(int i=0;i<Math.Min(counts.Length,enemyKills.Length);i++)enemyKills[i]=(int)Math.Min(int.MaxValue,(long)enemyKills[i]+Math.Max(0,counts[i]));}
        public int UnlockAchievements(float seconds,int stage,int picks,int evades){
            RepairCodex();RepairShop();int unlocked=0;for(int i=0;i<ArenaCodex.AchievementCount;i++)if(!HasAchievement(i)&&ArenaCodex.Qualifies(i,this,seconds,stage,picks,evades)){achievementMask|=1<<i;unlocked++;credits=(int)Math.Min(int.MaxValue,(long)credits+ArenaCodex.Reward(i));}return unlocked;
        }
        // V2 keeps lifetime experience immutable on purchase. Credits are spendable PD.
        public int[] shopRanks=new int[ShopItems];
        // Independent of the three old sigils. Zero is also the legacy save default.
        public int unlockedCores,activeCore;
        public static int CoreLevel(int id)=>id==1?2:id==2?4:id==3?6:int.MaxValue;
        public static int CoreCost(int id)=>id==1?0:id==2?60:id==3?90:-1;
        public bool OwnsCore(int id)=>id>=1&&id<=3&&(unlockedCores&(1<<(id-1)))!=0;
        public bool ValidCores(){
            if((unlockedCores&~7)!=0||activeCore!=0&&!OwnsCore(activeCore))return false;
            for(int i=1;i<=3;i++)if(OwnsCore(i)&&Level<CoreLevel(i))return false;
            return true;
        }
        public bool SelectCore(int id){
            if(id<1||id>3||Level<CoreLevel(id))return false;
            RepairShop();
            if(!OwnsCore(id)){
                int cost=CoreCost(id);
                if(credits<cost)return false;
                credits-=cost;
                unlockedCores|=1<<(id-1);
            }
            activeCore=activeCore==id?0:id;
            return true;
        }
        public const int Sigils=3;
        public int unlockedSigils,activeSigil;
        public static int SigilPrice(int id)=>id==1?60:id==2?105:id==3?150:-1;
        public bool OwnsSigil(int id)=>id>=1&&id<=Sigils&&(unlockedSigils&(1<<(id-1)))!=0;
        public bool SelectSigil(int id){
            RepairShop();
            if(id<1||id>Sigils)return false;
            if(!OwnsSigil(id)){
                int price=SigilPrice(id);
                if(credits<price)return false;
                credits-=price;unlockedSigils|=1<<(id-1);
            }
            activeSigil=activeSigil==id?0:id;
            return true;
        }
        public const int ShopItems=3;
        public int StartingHp=>100+15*shopRanks[0];
        public int StartingGems=>2*shopRanks[1];
        public bool StartingWard=>shopRanks[2]>0;
        public int ShopCap(int index)=>index==2?1:index>=0&&index<2?3:0;
        public int ShopCost(int index){
            if(index<0||index>=ShopItems||shopRanks[index]>=ShopCap(index))return -1;
            return index==2?84:(index==0?30:24)*(1+shopRanks[index]);
        }
        public void RepairShop(){
            credits=Math.Max(0,credits);bestStage=Math.Max(1,Math.Min(5,bestStage));
            if(shopRanks==null||shopRanks.Length!=ShopItems)shopRanks=new int[ShopItems];
            for(int i=0;i<ShopItems;i++)shopRanks[i]=Math.Max(0,Math.Min(shopRanks[i],ShopCap(i)));
            if(shopVersion<2){
                int converted=(int)Math.Min(int.MaxValue,3L*credits);
                credits=shopVersion==0?Math.Max(converted,experience):converted;
                shopVersion=2;
            }
            unlockedCores&=7;
            for(int i=1;i<=3;i++)if(Level<CoreLevel(i))unlockedCores&=~(1<<(i-1));
            if(!OwnsCore(activeCore))activeCore=0;
            unlockedSigils&=(1<<Sigils)-1;
            if(!OwnsSigil(activeSigil))activeSigil=0;
        }
        public bool Buy(int index){
            RepairShop();int cost=ShopCost(index);if(cost<0||credits<cost)return false;
            credits-=cost;shopRanks[index]++;return true;
        }
        public int Level{
            get{int level=1;while(level<MaxLevel&&experience>=Threshold(level+1))level++;return level;}
        }
        public static int Threshold(int level){
            int n=Math.Max(0,Math.Min(level,MaxLevel)-1);
            return 30*n+6*n*(n-1);
        }
        public int Points{get{int free=Level-1;foreach(int rank in ranks)free-=rank;return free;}}
        public int Current=>experience-Threshold(Level);
        public int Required=>Threshold(Level+1)-Threshold(Level);
        public float Power=>1+.06f*ranks[0];
        public float Agility=>1+.03f*ranks[1];
        public float Magnet=>ranks[2];
        public float DashSeconds=>RiftStep.Cooldown-.16f*ranks[3];
        public int BountyInterval=>ranks[4]==0?0:14-2*ranks[4];
        public bool ExtraGem(int kills)=>BountyInterval>0&&kills>0&&kills%BountyInterval==0;
        public bool Spend(int index){
            if(index<0||index>=Skills||Points<=0||ranks[index]>=MaxRank)return false;
            ranks[index]++;return true;
        }
        public void Respec(){Array.Clear(ranks,0,ranks.Length);}
        public void Repair(){
            experience=Math.Max(0,experience);RepairShop();RepairCodex();RepairHeroes();RepairCampaign();topRuns=RunRanking.Top(topRuns);if(variantRuns==null)variantRuns=new ArenaRunRecord[0];deaths=Math.Max(0,deaths);
            totalKills=Math.Max(0,totalKills);bosses=Math.Max(0,bosses);bestCombo=Math.Max(0,bestCombo);
            if(ranks==null||ranks.Length!=Skills)ranks=new int[Skills];
            foreach(int n in ranks)if(n<0||n>MaxRank){Respec();return;}
            if(Points<0)Respec();
        }
    }

    // Local, bounded observations only. Never changes the reward or saved profile.
    public sealed class RunDiagnostics
    {
        public const int Capacity=1024;
        readonly float[] frames=new float[Capacity],sorted=new float[Capacity];
        readonly int[] points={-1,-1,-1};
        int next;
        public int Frames{get;private set;}
        public float FirstEvolution{get;private set;}=-1;
        public float FirstReady{get;private set;}=-1;
        public float FirstCast{get;private set;}=-1;
        public int PointsAt(int index)=>(uint)index<3?points[index]:-1;
        static bool Valid(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v)&&v>=0;
        public void Reset(){FirstEvolution=FirstReady=FirstCast=-1;for(int i=0;i<points.Length;i++)points[i]=-1;ResetFrames();}
        public void ResetFrames(){next=Frames=0;}
        public void Observe(float time,bool evolved,bool ready,int pd)
        {
            if(!Valid(time))return;
            if(evolved&&FirstEvolution<0)FirstEvolution=time;
            if(ready&&FirstReady<0)FirstReady=time;
            // Do not invent history if a test or a recovered run jumps past a milestone.
            for(int i=0;i<points.Length;i++){
                float target=60*(i+1);
                if(points[i]<0&&time>=target&&time<=target+.051f&&pd>=0)points[i]=pd;
            }
        }
        public void Cast(float time){if(FirstCast<0&&Valid(time))FirstCast=time;}
        public void Frame(float seconds)
        {
            if(!Valid(seconds)||seconds<=0)return;
            float ms=seconds*1000f;if(!Valid(ms))return;
            frames[next]=ms;
            next=(next+1)%Capacity;Frames=Math.Min(Capacity,Frames+1);
        }
        float Percentile(float fraction)
        {
            if(Frames==0)return 0;
            Array.Copy(frames,sorted,Frames);Array.Sort(sorted,0,Frames);
            return sorted[Math.Max(0,(int)Math.Ceiling(Frames*fraction)-1)];
        }
        public float P50Ms=>Percentile(.5f);
        public float P95Ms=>Percentile(.95f);
        public float LatePercent(int fps)
        {
            if(Frames==0||fps<=0)return 0;
            int count=0;float budget=1000f/fps;
            for(int i=0;i<Frames;i++)if(frames[i]>budget)count++;
            return 100f*count/Frames;
        }
    }

    public enum TollState { Quiet, Calling, Fork, Shelter, Swarm, Faded }
    public sealed class BellRitual
    {
        public const float First=12f, Window=10f, Radius=1.65f;
        public const int Bonus=20;
        public TollState State {get;private set;}
        public float Remaining {get;private set;}
        public int Count {get;private set;}
        public int Shots {get;private set;}
        public int Lore {get;private set;}
        public bool Active=>State==TollState.Calling||State==TollState.Fork;
        public bool Visible=>State!=TollState.Quiet;
        float next, until, nextVolley;
        public void Reset(){
            State=TollState.Quiet;Count=Shots=Lore=0;Remaining=until=nextVolley=0;next=First;
        }
        // Every activation is driven by the run clock. Pauses never consume a window.
        public bool Advance(float time){
            if(State==TollState.Quiet){
                if(time<next)return false;
                State=TollState.Calling;until=time+14;next=time+52;
            }
            Remaining=Math.Max(0,until-time);
            if(time<until)return true;
            if(State==TollState.Fork){State=TollState.Faded;Remaining=2;until=time+2;}
            else {State=TollState.Quiet;Shots=0;}
            return Visible;
        }
        public bool Touch(int seal,float time){
            if(time>=until)return false;
            if(State==TollState.Calling&&seal==0){
                State=TollState.Fork;until=time+Window;Remaining=Window;Lore|=2;return true;
            }
            if(State!=TollState.Fork||(seal!=1&&seal!=2))return false;
            State=seal==1?TollState.Shelter:TollState.Swarm;
            Count++;Lore|=seal==1?4:8;
            if((Lore&12)==12||Count>=3)Lore|=16;
            Shots=seal==1?0:12;Remaining=seal==1?4f:8f;until=time+Remaining;nextVolley=time+.24f;
            return true;
        }
        public bool Volley(float time){
            if(State!=TollState.Swarm||time>=until||Shots<2||time<nextVolley)return false;
            Shots-=2;nextVolley=time+.58f;return true;
        }
        public static bool Crossed(float x,float z,float dx,float dz){
            float len=dx*dx+dz*dz;
            float t=len>.0001f?Math.Max(0,Math.Min(1,-(x*dx+z*dz)/len)):0;
            x+=dx*t;z+=dz*t;
            return x*x+z*z<=Radius*Radius;
        }
    }

    // Three optional, distinct contracts per run. Progress begins when a
    // contract appears, so starting bonuses or earlier kills cannot complete it.
    public sealed class RunContracts
    {
        readonly int[] deck={0,1,2};int baseline;
        public int Completed{get;private set;}
        public bool Finished=>Completed>=deck.Length;
        public int Kind=>Finished?-1:deck[Completed];
        public int Target=>Kind==0?10+Completed*4:Kind==1?12+Completed*4:Kind==2?2:0;
        static int Value(int kind,int kills,int gems,int evades)=>kind==0?kills:kind==1?gems:evades;
        public void Reset(int seed,int kills,int gems,int evades){
            deck[0]=0;deck[1]=1;deck[2]=2;var random=new ArenaRandom(seed);
            for(int i=deck.Length-1;i>0;i--){int j=random.Range(0,i+1),t=deck[i];deck[i]=deck[j];deck[j]=t;}
            Completed=0;baseline=Value(Kind,kills,gems,evades);
        }
        public int Progress(int kills,int gems,int evades)=>Finished?0:Math.Max(0,Math.Min(Target,Value(Kind,kills,gems,evades)-baseline));
        public int Advance(int kills,int gems,int evades){
            if(Finished||kills<0||gems<0||evades<0||Progress(kills,gems,evades)<Target)return 0;
            Completed++;int reward=18+12*(Completed-1);if(!Finished)baseline=Value(Kind,kills,gems,evades);return reward;
        }
        public string Description(int kills,int gems,int evades)=>Finished?"WYZWANIA 3/3":(Kind==0?"POKONAJ ":Kind==1?"ZBIERZ ":"UNIKI ")+Progress(kills,gems,evades)+"/"+Target;
    }
    public sealed class RunRewards
    {
        public int Kills{get;private set;}
        public int Bosses{get;private set;}
        public int Earned{get;private set;}
        public int LevelsGained{get;private set;} public int CreditsEarned{get;private set;}
        public int ClassXpEarned{get;private set;} public int ClassCreditsEarned{get;private set;}
        public bool Banked{get;private set;}readonly int[] byKind=new int[ArenaCodex.EnemyCount];
        int counterPaid,paidPairs,paidForms;
        public int CounterBonus(int dodge,float remaining){
            if(Banked||dodge<=counterPaid||!(remaining>0))return 0;
            counterPaid=dodge;Earned=Add(Earned,4);return 4;
        }
        public int DiscoveryBonus(int pairs,int forms){
            if(Banked)return 0;
            pairs&=(1<<RelicRules.SynergyCount)-1;forms&=(1<<EvolutionRules.Forms)-1;
            int value=0;
            for(int bits=pairs&~paidPairs;bits!=0;bits&=bits-1)value+=6;
            for(int bits=forms&~paidForms;bits!=0;bits&=bits-1)value+=10;
            paidPairs|=pairs;paidForms|=forms;Earned=Add(Earned,value);return value;
        }
        public void Begin(){counterPaid=paidPairs=paidForms=0;Kills=Bosses=Earned=LevelsGained=CreditsEarned=ClassXpEarned=ClassCreditsEarned=0;Banked=false;Array.Clear(byKind,0,byKind.Length);}
        public void Kill(bool boss,int combo,EnemyKind? type=null){
            if(Banked)return;
            Kills++;if(boss)Bosses++;if(type.HasValue&&(uint)type.Value<byKind.Length&&byKind[(int)type.Value]<int.MaxValue)byKind[(int)type.Value]++;
            Earned+=6+Math.Min(4,Math.Max(0,combo-1))+(boss?44:0);
        }
        public void Gem(bool close=false){if(!Banked)Earned+=close?5:2;} public void Milestone(){if(!Banked)Earned+=20;} public void Checkpoint(int amount){if(!Banked)Earned=Add(Earned,Math.Max(0,Math.Min(60,amount)));}
        public void Seal(){if(!Banked)Earned+=BellRitual.Bonus;}
        public int Preview(float seconds)=>Banked?Earned:Earned+Math.Max(0,(int)seconds/10)*4;
        static int Add(int a,int b)=>(int)Math.Min(int.MaxValue,(long)a+b);
        public bool Bank(EmberProfile profile,float seconds,int peak,bool died=true,int hero=-1){
            if(Banked)return false;
            int old=profile.Level;
            Earned=Preview(seconds);Banked=true;profile.RepairShop();
            ClassXpEarned=profile.AwardHeroAffinity(hero,ClassAffinity.Earned(seconds,Kills,Bosses),out int affinityPrize);ClassCreditsEarned=affinityPrize;
            CreditsEarned=Add(Earned,ClassCreditsEarned);profile.credits=Add(profile.credits,CreditsEarned);
            profile.experience=Add(profile.experience,Earned);
            profile.totalKills=Add(profile.totalKills,Kills);
            if(died)profile.deaths=Add(profile.deaths,1);profile.bosses=Add(profile.bosses,Bosses);
            profile.bestCombo=Math.Max(profile.bestCombo,peak);profile.AddEnemyKills(byKind);
            LevelsGained=profile.Level-old;return true;
        }
    }

    // Run-local vitality: no regeneration after death, no carryover.
    public enum ArenaEventKind{None,BloodSurge,RiftGravity,CrystalEcho,GemRain,Frenzy,Overcharge,Quiet,Debt,EmberHunt,BlackTide,GraveWeight,SilentFlame}
    public enum ArenaEventPhase{Idle,Warning,Active}
    public enum ArenaEventTransition{None,Warning,Started,Ended}
    // Absolute simulation time: pausing freezes the event; a time jump cannot skip its warning.
    public sealed class ArenaEventClock
    {
        public const float FirstWarning=32f,WarningSeconds=3f,ActiveSeconds=12f;
        public const int KindCount=12;
        readonly ArenaEventKind[] deck=new ArenaEventKind[KindCount];
        ArenaRandom rng;
        int cursor;float now,deadline;int rainEmitted,huntKills,tideHeals;bool overchargeTaken;public int RainEmitted=>rainEmitted;
        ArenaEventKind last;
        public ArenaEventKind Kind{get;private set;}
        public ArenaEventPhase Phase{get;private set;}
        public float Remaining=>Phase==ArenaEventPhase.Idle?0:Math.Max(0,deadline-now);
        public float FireRate=>Phase==ArenaEventPhase.Active?(Kind==ArenaEventKind.BloodSurge?1.20f:Kind==ArenaEventKind.SilentFlame?.75f:1):1;
        public float Gravity=>Phase==ArenaEventPhase.Active?(Kind==ArenaEventKind.RiftGravity?.72f:Kind==ArenaEventKind.GraveWeight?1.35f:1):1;
        public float MagnetBonus=>Phase==ArenaEventPhase.Active?(Kind==ArenaEventKind.CrystalEcho?4f:Kind==ArenaEventKind.GraveWeight?5f:0):0;
        public float EnemySpeed=>Phase==ArenaEventPhase.Active?(Kind==ArenaEventKind.Frenzy?1.15f:Kind==ArenaEventKind.EmberHunt?1.08f:Kind==ArenaEventKind.BlackTide?1.12f:Kind==ArenaEventKind.Quiet?.8f:1):1;
        public float MagicScale=>Phase==ArenaEventPhase.Active?(Kind==ArenaEventKind.Debt?1.25f:Kind==ArenaEventKind.SilentFlame?1.40f:1):1;
        public int IncomingDamage(int damage)=>damage<=0?0:Phase==ArenaEventPhase.Active&&Kind==ArenaEventKind.Debt?(int)Math.Min(int.MaxValue,Math.Ceiling(damage*1.15)):damage;
        public int BonusDrops(int count,bool boss)=>!boss&&Phase==ArenaEventPhase.Active&&Kind==ArenaEventKind.Frenzy?Math.Max(1,count*2):count;
        public bool HuntKill(bool boss){if(boss||Phase!=ArenaEventPhase.Active||Kind!=ArenaEventKind.EmberHunt)return false;huntKills++;return huntKills%3==0;}
        public bool TideGem(bool danger){if(!danger||Phase!=ArenaEventPhase.Active||Kind!=ArenaEventKind.BlackTide||tideHeals>=3)return false;tideHeals++;return true;} public bool TryGemPulse(){if(Kind!=ArenaEventKind.GemRain||Phase!=ArenaEventPhase.Active||rainEmitted>=8||now<deadline-ActiveSeconds+rainEmitted*1.5f)return false;rainEmitted++;return true;}
        public bool TakeOvercharge(){if(Kind!=ArenaEventKind.Overcharge||Phase!=ArenaEventPhase.Active||overchargeTaken)return false;overchargeTaken=true;return true;}
        public ArenaEventClock(int seed){Reset(seed);}
        public void Reset(int seed){
            rng=new ArenaRandom(seed);cursor=deck.Length;rainEmitted=huntKills=tideHeals=0;overchargeTaken=false;now=0;deadline=FirstWarning;last=Kind=ArenaEventKind.None;Phase=ArenaEventPhase.Idle;
            // Enum IDs are append-only for backward compatibility. Reset from canonical order, not the previous run shuffle.
            for(int i=0;i<deck.Length;i++)deck[i]=(ArenaEventKind)(i+1);
        }
        ArenaEventKind Draw(){
            if(cursor>=deck.Length){
                for(int i=deck.Length-1;i>0;i--){int j=rng.Range(0,i+1);var k=deck[i];deck[i]=deck[j];deck[j]=k;}
                if(deck[0]==last){var k=deck[0];deck[0]=deck[1];deck[1]=k;}
                cursor=0;
            }
            return last=deck[cursor++];
        }
        public ArenaEventTransition Advance(float seconds){
            if(float.IsNaN(seconds)||float.IsInfinity(seconds)||seconds<now)return ArenaEventTransition.None;
            now=seconds;
            if(now<deadline)return ArenaEventTransition.None;
            if(Phase==ArenaEventPhase.Idle){Kind=Draw();Phase=ArenaEventPhase.Warning;deadline=now+WarningSeconds;return ArenaEventTransition.Warning;}
            if(Phase==ArenaEventPhase.Warning){Phase=ArenaEventPhase.Active;rainEmitted=huntKills=tideHeals=0;overchargeTaken=false;deadline=now+ActiveSeconds;return ArenaEventTransition.Started;}
            Kind=ArenaEventKind.None;Phase=ArenaEventPhase.Idle;deadline=now+rng.Range(25f,33f);return ArenaEventTransition.Ended;
        }
    }

    // Combat resonance is independent from the narrative BellHunt and class ultimate.
    public sealed class CombatBellRules
    {
        public const int SanityCost=8,QuietSanityCost=5;
        public const float Radius=7f,Slow=1.8f,FeedbackSeconds=1.4f;
        public int Charge{get;private set;}
        public int Affected{get;private set;}
        float cueUntil;
        public bool Ready=>Charge==100;
        public void Kill(bool boss){Charge=Math.Min(100,Charge+(boss?30:10));}
        public bool TryCast(int affected,float time){
            if(!Ready||affected<=0||float.IsNaN(time)||float.IsInfinity(time)||time<0)return false;
            Charge=0;Affected=affected;cueUntil=time+FeedbackSeconds;return true;
        }
        public bool FeedbackActive(float time)=>Affected>0&&time>=0&&time<cueUntil;
        public void Reset(){Charge=Affected=0;cueUntil=0;}
        public static bool Within(float distanceSquared)=>distanceSquared>=0&&distanceSquared<=Radius*Radius;
        public static float Stagger(bool boss,bool elite)=>boss||elite?0:.6f;
        public static float Mark(bool boss,bool elite)=>boss||elite?4f:0f;
        public static float Amplify(float acceptedDamage,float mark)=>acceptedDamage>0&&mark>0?acceptedDamage*1.25f:acceptedDamage;
    }

    public sealed class RunVitality
    {
        public const int MaxHp=100,MaxRallyHp=20;
        public const float RallyWindow=2.5f,RallyCooldown=.16f;
        public int Hp{get;private set;}=MaxHp; public int Capacity{get;private set;}=MaxHp;
        public float Grace{get;private set;}
        public float Flash{get;private set;}
        public int RecoverableHp{get;private set;}
        public float RallyRemaining{get;private set;}
        public float RallyFraction=>RallyRemaining/RallyWindow;
        const int LowPercent=35;
        public bool LowHealth=>Hp*100<=Capacity*LowPercent;
        public bool Wounded=>Hp*100<=Capacity*65;
        public float DangerFraction=>Math.Max(0,1f-Hp*100f/(Capacity*LowPercent));
        float rallyCredit,rallyCooldown;
        void ClearRally(){RecoverableHp=0;RallyRemaining=rallyCredit=rallyCooldown=0;}
        public bool TakeHit(int damage){
            if(Hp<=0||damage<=0||Grace>0)return false;
            int before=Hp;Hp=Math.Max(0,Hp-damage);Grace=1.05f;Flash=1;
            // A new hit replaces the previous wound; it cannot renew old missing HP.
            ClearRally();if(Hp>0){RecoverableHp=Math.Min(MaxRallyHp,before-Hp);RallyRemaining=RallyWindow;}
            return true;
        }
        public void Heal(int amount){
            if(Hp<=0||amount<=0)return;
            int before=Hp;Hp=(int)Math.Min(Capacity,(long)Hp+amount);
            RecoverableHp=Math.Max(0,RecoverableHp-(Hp-before));
            if(RecoverableHp==0)ClearRally();
        }
        // Credit is based on actually removed enemy HP, not nominal or blocked damage.
        public int RallyFromHit(float actualDamage){
            if(Hp<=0||RecoverableHp<=0||RallyRemaining<=0||float.IsNaN(actualDamage)||float.IsInfinity(actualDamage)||actualDamage<=0)return 0;
            rallyCredit=Math.Min(4f,rallyCredit+actualDamage*6f);
            if(rallyCooldown>0)return 0;
            int amount=Math.Min(RecoverableHp,(int)rallyCredit);
            if(amount<=0)return 0;
            int before=Hp;rallyCredit-=amount;Heal(amount);
            if(RecoverableHp>0)rallyCooldown=RallyCooldown;
            return Hp-before;
        }
        public void Tick(float dt){
            if(float.IsNaN(dt)||float.IsInfinity(dt)||dt<=0)return;
            Grace=Math.Max(0,Grace-dt);Flash=Math.Max(0,Flash-dt*2.8f);
            RallyRemaining=Math.Max(0,RallyRemaining-dt);rallyCooldown=Math.Max(0,rallyCooldown-dt);
            if(RallyRemaining<=0)ClearRally();
        }
        public void Reset(int capacity=MaxHp){Capacity=Math.Max(MaxHp,Math.Min(180,capacity));Hp=Capacity;Grace=Flash=0;ClearRally();}
        public void End(){Hp=0;Grace=Flash=0;ClearRally();}
    }
    public sealed class RiftStep
    {
        public const float Duration=.18f,Distance=3.65f,Cooldown=2.6f;
        public float Remaining{get;private set;}
        public float Recharge{get;private set;}
        public float Riposte{get;private set;}
        public bool Dodging=>Remaining>0;
        bool rewarded;public int PerfectEvades{get;private set;}
        public bool Begin(float seconds=Cooldown){
            if(Recharge>0)return false;
            if(float.IsNaN(seconds)||float.IsInfinity(seconds))seconds=Cooldown;
            Remaining=Duration;Recharge=Math.Max(Duration,seconds);rewarded=false;return true;
        }
        public bool Evade(){
            if(!Dodging)return false;
            if(!rewarded){rewarded=true;PerfectEvades++;Recharge=Math.Min(Recharge,1.3f);Riposte=1.7f;}
            return true;
        }
        public float Tick(float dt){
            dt=ArenaRules.ClampFrame(dt);
            float before=Remaining/Duration;
            Remaining=Math.Max(0,Remaining-dt);Recharge=Math.Max(0,Recharge-dt);Riposte=Math.Max(0,Riposte-dt);
            float after=Remaining/Duration;
            return Distance*(before*before-after*after);
        }
        public void Refresh(){Recharge=Math.Max(0,Remaining);}
        public void Reset(){Remaining=Recharge=Riposte=0;PerfectEvades=0;rewarded=false;}
    }

    public static class RiftRules
    {
        // Relative swept test against the player or a scythe blade in flight.
        public static bool Intersects(float x,float y,float z,float dx,float dy,float dz,float radius)
        {
            float length=dx*dx+dy*dy+dz*dz;
            float t=length<.000001f?0:Math.Min(1,Math.Max(0,-(x*dx+y*dy+z*dz)/length));
            x+=dx*t;y+=dy*t;z+=dz*t;
            return x*x+y*y+z*z<=radius*radius;
        }
    }

    // Darkness is a presentation preset; it never changes health, scoring or attack speed.
    public static class AbyssLightRules
    {
        public static int Preset(int value)=>Math.Max(0,Math.Min(2,value));
        static float Unit(float value)=>float.IsNaN(value)?0:Math.Max(0,Math.Min(1,value));
        public static float Density(int preset,float pressure)=>Preset(preset)==0?.022f:Preset(preset)==1?.062f+Unit(pressure)*.012f:.080f+Unit(pressure)*.015f;
        public static float FogSight(int preset,float pressure,float light)=>Preset(preset)==0?30:
            (Preset(preset)==1?17f:13f)-2*Unit(pressure)+5*Unit(light);
        public static float Ambient(int preset)=>Preset(preset)==0?1:Preset(preset)==1?.46f:.26f;
        public static float Lantern(int preset,float pulse,bool reduced)=>Preset(preset)==0?0:(Preset(preset)==1?.38f:.58f)+(reduced?0:Unit(pulse)*.38f);
        public static float ThreatRange(int preset)=>Preset(preset)==0?8f:12f;
        public static int Mood(int preset,bool bossRage,bool overdrive,bool reduced)=>Preset(preset)==0?0:reduced?1:overdrive?3:bossRage?2:1;
    }
    // Open arena only. Squared exponential fog keeps nearby threats legible,
    // then closes in quickly without a bright transparent horizon curtain.
    public static class OpenAtmosphereRules
    {
        static int Preset(int value)=>AbyssLightRules.Preset(value);
        static float Unit(float value)=>float.IsNaN(value)?0:Math.Max(0,Math.Min(1,value));
        public static float Density(int preset,float pressure)=>Preset(preset)==0?.045f:Preset(preset)==1?.073f+Unit(pressure)*.010f:.090f+Unit(pressure)*.012f;
        public static float Transmission(int preset,float distance,float pressure){
            if(float.IsNaN(distance))return 0;
            double x=Math.Max(0,distance)*Density(preset,pressure);return (float)Math.Exp(-x*x);
        }
        public static float Ambient(int preset)=>Preset(preset)==0?.84f:Preset(preset)==1?.24f:.13f;
        public static float Key(int preset)=>Preset(preset)==0?.86f:Preset(preset)==1?.21f:.12f;
        public static float Rim(int preset)=>Preset(preset)==0?.92f:Preset(preset)==1?.44f:.30f;
        public static float ShadowGrade(int preset)=>Preset(preset)==0?1f:Preset(preset)==1?.86f:.72f;
        public static float BasaltSmoothness(int quality,bool mobile)=>quality<2?.08f:mobile?.14f:.22f;
    }
    // One recycled, unshadowed light for large impacts. Ordinary rapid hits do
    // not repeatedly illuminate the scene and reduced motion disables flashes.
    // Cosmetic rigid-fragment budget: independent of combat clock and hitboxes.
    public static class ImpactDebrisRules
    {
        public const float Floor=.09f,Gravity=15f,Restitution=.35f,Friction=.56f;
        public static float HoldSeconds(bool heavy,bool reduced)=>reduced?0f:heavy?.045f:.025f;
        public static int Count(bool boss,bool reduced,int free)=>Math.Min(Math.Max(0,free-40),boss?(reduced?12:19):(reduced?5:9));
        public static float Rebound(float downward)=>downward<-.55f?Math.Min(2.4f,-downward*Restitution):0f;
        public static int MaterialFamily(EnemyKind kind)=>kind==EnemyKind.SkullI||kind==EnemyKind.SkullII||kind==EnemyKind.Shatterling||kind==EnemyKind.BellPriest?0:
            kind==EnemyKind.AbyssKnight||kind==EnemyKind.RuinHarbinger||kind==EnemyKind.Maw?1:2;
    }
    public static class ImpactLightRules
    {
        public const float Duration=.16f;
        public const int MaxFlying=3;
        public static int FlyingBudget(int quality,bool mobile,bool reducedMotion)
            =>mobile||reducedMotion||quality<=0?0:quality==1?1:quality==2?2:MaxFlying;
        public static float ShotKick(FocusMode mode)=>mode==FocusMode.StormOrb?1f:mode==FocusMode.Lance?.92f:
            mode==FocusMode.Scythe?.79f:mode==FocusMode.EmberStar?.54f:.63f;
        public static bool Enabled(int quality,bool reducedMotion,float size)
            =>quality>=2&&!reducedMotion&&!float.IsNaN(size)&&!float.IsInfinity(size)&&size>=.8f;
        public static float Range(float size)=>float.IsNaN(size)||float.IsInfinity(size)?0f:Math.Max(2.5f,Math.Min(6f,size*3f));
        public static float Intensity(bool mobile)=>mobile?.65f:1.15f;
    }
    public static class ProjectileAdmission
    {
        public static int Available(int free,int requested)=>Math.Max(0,Math.Min(free,requested));
        public static bool Whole(int free,int requested)=>requested>0&&free>=requested;
        // Hold one ready shot, never accumulate a catch-up barrage when the pool is full.
        public static float BlockedDebt(float carry)=>float.IsNaN(carry)||float.IsInfinity(carry)?0:Math.Max(0,Math.Min(1,carry));
    }
    public static class MotionRules
    {
        public const float GroundFriction=7.8f,GroundAcceleration=11.5f,AirAcceleration=14.2f,GroundSpeed=11.4f,AirWishSpeed=2.8f,JumpSpeed=9.4f,CoyoteWindow=.085f,JumpBuffer=.12f;
        public static float WishSpeed(bool grounded,float wish,float max)=>grounded?max*wish:Math.Min(AirWishSpeed,max*wish);
        public static bool CanJump(float buffer,bool grounded,float coyote)=>buffer>0&&(grounded||coyote>0);
        public static int TapBurstRemaining(int count)=>Math.Max(0,count-1);
    }
    // A boot film is strictly optional to the game and consumes no saved progress.
    public sealed class StartupIntroGate
    {
        bool started;
        float waiting,playing;
        public bool Active {get;private set;}
        public bool Begin(){if(started)return false;started=Active=true;return true;}
        public bool Finish(){if(!Active)return false;Active=false;return true;}
        public bool Tick(float dt,bool prepared)
        {
            if(!Active||float.IsNaN(dt)||float.IsInfinity(dt)||dt<=0)return false;
            if(prepared)playing+=dt;else waiting+=dt;
            return (waiting>=8f||playing>=18f)&&Finish();
        }
    }
    // Decoder-independent, bounded 24fps frame stream; length prefixes are checked before copying.
    public sealed class StartupFramePack
    {
        public const int FramesPerPack=60, PackCount=4, TotalFrames=240;
        readonly byte[] data;
        readonly int[] offsets,lengths;
        StartupFramePack(byte[] bytes,int[] at,int[] sizes){data=bytes;offsets=at;lengths=sizes;}
        public static int FrameAt(float seconds)
        {
            if(float.IsNaN(seconds)||seconds<=0)return 0;
            if(seconds>=10f)return TotalFrames-1;
            return (int)(seconds*24f);
        }
        static int Int32(byte[] bytes,int index)=>bytes[index]|(bytes[index+1]<<8)|(bytes[index+2]<<16)|(bytes[index+3]<<24);
        public static bool TryRead(byte[] bytes,int count,out StartupFramePack pack)
        {
            pack=null;
            if(bytes==null||count<1||count>FramesPerPack||bytes.Length<8+4*count||
               bytes[0]!=69||bytes[1]!=77||bytes[2]!=66||bytes[3]!=49||Int32(bytes,4)!=count)return false;
            var at=new int[count];var sizes=new int[count];int offset=8+4*count;
            for(int i=0;i<count;i++){
                int length=Int32(bytes,8+i*4);
                if(length<=0||length>bytes.Length-offset)return false;
                at[i]=offset;sizes[i]=length;offset+=length;
            }
            if(offset!=bytes.Length)return false;
            pack=new StartupFramePack(bytes,at,sizes);return true;
        }
        public byte[] Frame(int index){
            if(index<0||index>=offsets.Length)return null;
            var bytes=new byte[lengths[index]];Buffer.BlockCopy(data,offsets[index],bytes,0,bytes.Length);return bytes;
        }
    }
    // Run-local pressure; phantoms are never combat targets or score sources.
    public sealed class SanityClock
    {
        public float Value {get;private set;}=100f;
        public int Stage=>Value<35f?2:Value<65f?1:0;
        public float MagnetScale=>Stage==2?.85f:1f;
        public float PhantomRemaining {get;private set;}
        float untilPulse;bool pulse;int phantomMask;
        public void Reset(){Value=100f;ClearPhantoms();}
        void ClearPhantoms(){PhantomRemaining=untilPulse=0;pulse=false;phantomMask=0;}
        void Change(float amount){
            Value=Math.Max(0f,Math.Min(100f,Value+amount));
            if(Stage!=2)ClearPhantoms();
        }
        public void Hit(int actualDamage){if(actualDamage>0)Change(-Math.Min(12f,actualDamage*.18f));}
        public void Kill(bool boss){Change(boss?14f:2.5f);}
        public void Shelter(){Change(18f);}
        public void SpendResonance(int cost=CombatBellRules.SanityCost){Change(-(cost==CombatBellRules.QuietSanityCost?CombatBellRules.QuietSanityCost:CombatBellRules.SanityCost));}
        public void ArchiveInsight(){Change(12f);}
        public void Gem(){Change(.8f);}
        public void Advance(float dt,float danger,bool boss)
        {
            if(float.IsNaN(dt)||float.IsInfinity(dt)||dt<=0)return;
            dt=Math.Min(.05f,dt);
            if(float.IsNaN(danger)||float.IsInfinity(danger))danger=0f;
            danger=Math.Max(0f,Math.Min(1f,danger));
            if(danger>.25f||boss)Change(-(0.9f+danger*2f+(boss?.65f:0f))*dt);
            else if(danger<.18f)Change(4f*dt);
            if(Stage!=2)return;
            PhantomRemaining=Math.Max(0f,PhantomRemaining-dt);
            untilPulse-=dt;
            if(untilPulse<=0f){untilPulse=6.5f;PhantomRemaining=2.4f;pulse=true;phantomMask=3;}
        }
        public bool PhantomAvailable(int index)=>Stage==2&&PhantomRemaining>0&&index>=0&&index<SanityIllusionRules.Count&&(phantomMask&(1<<index))!=0;
        public bool TryDispelPhantom(int index){
            if(!PhantomAvailable(index))return false;
            phantomMask&=~(1<<index);
            Change(SanityIllusionRules.Recovery);return true;
        }
        public bool TakePulse(){bool result=pulse;pulse=false;return result;}
    }

    // Fixed interaction budget; no RNG, profile, enemies, damage or score dependencies.
    public static class SanityIllusionRules
    {
        public const int Count=2;
        public const float Recovery=4f, FocusSeconds=.75f, FocusRange=12f, FocusDot=.989f;
        static bool Finite(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value);
        public static bool CanFocus(float dot,float range)=>Finite(dot)&&Finite(range)&&range>0&&range<=FocusRange&&dot>=FocusDot;
        // Closest point on the traveled segment, including the endpoints.
        public static bool HitsSphere(float ax,float ay,float az,float bx,float by,float bz,float cx,float cy,float cz,float radius){
            if(!Finite(radius)||radius<=0)return false;
            float dx=bx-ax,dy=by-ay,dz=bz-az;
            float len=dx*dx+dy*dy+dz*dz;
            if(!Finite(len))return false;
            float t=len>1e-8f?Math.Max(0,Math.Min(1,((cx-ax)*dx+(cy-ay)*dy+(cz-az)*dz)/len)):0;
            float x=ax+dx*t-cx,y=ay+dy*t-cy,z=az+dz*t-cz;
            return x*x+y*y+z*z<=radius*radius;
        }
    }
    public sealed class SanityIllusionFocus
    {
        int target=-1;float held;
        public void Reset(){target=-1;held=0;}
        public bool Advance(int index,float dt){
            if(index<0||index>=SanityIllusionRules.Count){Reset();return false;}
            if(index!=target){target=index;held=0;}
            if(float.IsNaN(dt)||float.IsInfinity(dt)||dt<=0)return false;
            held+=Math.Min(.05f,dt);
            if(held+1e-5f<SanityIllusionRules.FocusSeconds)return false;
            Reset();return true;
        }
    }
    // Visual progression of the beings beyond the arena; no combat or RNG dependencies.
    public static class WatcherRules
    {
        public const int Count=2;
        public const float Radius=46f, MaxReach=17f;
        public static float Angle(int index)=>index<=0?-12f:148f;
        static float Valid(float x,float fallback)=>float.IsNaN(x)||float.IsInfinity(x)?fallback:x;
        public static float Arousal(float seconds,float sanity,bool boss)
        {
            seconds=Math.Max(0,Valid(seconds,0));sanity=Math.Max(0,Math.Min(100,Valid(sanity,100)));
            return Math.Min(1f,.32f+Math.Min(.37f,seconds/240f)+(100f-sanity)*.0022f+(boss?.14f:0f));
        }
        public static float Motion(float seconds,bool reduced)=>reduced?0f:Math.Max(0,Valid(seconds,0));
    }

    // Fixed visual budget. The breathing skin never enters the playable arena.
    public static class LivingArchitectureRules
    {
        public const int Pillars=12, VertexBudget=4096;
        public const float InnerRadius=26.5f, MaxReach=.5f;
        static float Valid(float x,float fallback)=>float.IsNaN(x)||float.IsInfinity(x)?fallback:x;
        public static float Phase(float seconds,bool reduced,int quality)
            =>reduced||quality<=0?0f:Math.Max(0,Valid(seconds,0))*.73f%6.283185f;
        public static float Intensity(float sanity,bool boss,bool reduced,int quality)
        {
            if(reduced||quality<=0)return .36f;
            float s=Math.Max(0,Math.Min(100,Valid(sanity,100)));
            return Math.Min(1f,.42f+(100-s)*.0042f+(boss?.16f:0f));
        }
    }

    // Polish count agreement for compact HUD counters (1 / 2-4 / all other values).
    public static class PolishCountRules
    {
        public static string Format(int count,string singular,string few,string many)
        {
            long magnitude=count<0?-(long)count:count;
            long lastTwo=magnitude%100;
            int last=(int)(magnitude%10);
            string noun=magnitude==1?singular:
                last>=2&&last<=4&&!(lastTwo>=12&&lastTwo<=14)?few:many;
            return count.ToString(System.Globalization.CultureInfo.InvariantCulture)+" "+noun;
        }
    }

    // Rectangles in safe-area UI units, measured from its lower left.
    public readonly struct CaptionBox
    {
        public readonly float X,Y,W,H;
        public CaptionBox(float x,float y,float w,float h){X=x;Y=y;W=w;H=h;}
        public bool Inside(float w,float h)=>W>0&&H>0&&X>=0&&Y>=0&&X+W<=w&&Y+H<=h;
        public bool Overlaps(CaptionBox b,float gap=0)=>X<b.X+b.W+gap&&X+W+gap>b.X&&Y<b.Y+b.H+gap&&Y+H+gap>b.Y;
    }

    // Reflow only the two text surfaces; fixed controls retain their muscle memory.
    public static class CaptionLayout
    {
        const float Gap=6, Margin=8;
        static readonly float[] CardWidths={326,300,280,260,240,220,200};
        static readonly float[] WarningWidths={280,260,240,220,200};
        // The labels and resting ring have fixed anchors even if canvas transforms
        // are temporarily unresolved or reparented to the QA compositor camera.
        public static CaptionBox[] TouchArtwork(float w,float h,int layout)
        {
            bool left=ArenaControlRules.Layout(layout)==1;
            float moveX=w*(left?.765f:.235f),lookX=w*(left?.265f:.735f),y=h*.34f;
            return new[]{new CaptionBox(moveX-80,y-126,160,28),
                new CaptionBox(moveX-50,y-105,100,100),
                new CaptionBox(lookX-80,y+41,160,28)};
        }

        static bool Find(float w,float h,float width,float height,float targetY,System.Collections.Generic.IList<CaptionBox> blocked,out CaptionBox result)
        {
            result=default;if(w<width+2*Margin||h<height+2*Margin)return false;
            float targetX=(w-width)*.5f,y=targetY-height*.5f;
            var xs=new System.Collections.Generic.List<float>{Margin,w-width-Margin,targetX};
            var ys=new System.Collections.Generic.List<float>{Margin,h-height-Margin,y};
            foreach(var b in blocked){
                xs.Add(b.X-width-Gap);xs.Add(b.X+b.W+Gap);
                ys.Add(b.Y-height-Gap);ys.Add(b.Y+b.H+Gap);
            }
            float score=float.PositiveInfinity;
            foreach(float rawX in xs)foreach(float rawY in ys){
                float x=Math.Max(Margin,Math.Min(w-width-Margin,rawX));
                float yy=Math.Max(Margin,Math.Min(h-height-Margin,rawY));
                var candidate=new CaptionBox(x,yy,width,height);
                float cost=Math.Abs(x-targetX)+1.8f*Math.Abs(yy-y);
                if(cost>=score)continue;
                bool clear=true;foreach(var b in blocked)if(candidate.Overlaps(b,Gap)){clear=false;break;}
                if(!clear)continue;score=cost;result=candidate;
            }
            return !float.IsPositiveInfinity(score);
        }
        public static bool TryPlace(float w,float h,System.Collections.Generic.IList<CaptionBox> reserved,out CaptionBox card,out CaptionBox warning)
        {
            card=warning=default;if(w<=0||h<=0||reserved==null)return false;
            var blocked=new System.Collections.Generic.List<CaptionBox>(reserved);
            foreach(float width in CardWidths){
                if(!Find(w,h,width,80,120,blocked,out var c))continue;
                blocked.Add(c);
                foreach(float ww in WarningWidths)if(Find(w,h,ww,34,50,blocked,out warning)){card=c;return true;}
                blocked.RemoveAt(blocked.Count-1);
            }
            foreach(float ww in WarningWidths){
                if(!Find(w,h,ww,34,50,blocked,out var b))continue;
                blocked.Add(b);
                foreach(float width in CardWidths)if(Find(w,h,width,80,120,blocked,out card)){warning=b;return true;}
                blocked.RemoveAt(blocked.Count-1);
            }
            // Very tight cutout safe areas: use compact typography before ever moving buttons.
            foreach(float scale in new[]{.9f,.8f}){
                foreach(float width in CardWidths){
                    if(!Find(w,h,width*scale,80*scale,120,blocked,out var c))continue;
                    blocked.Add(c);
                    foreach(float ww in WarningWidths)if(Find(w,h,ww*scale,34*scale,50,blocked,out warning)){card=c;return true;}
                    blocked.RemoveAt(blocked.Count-1);
                }
                foreach(float ww in WarningWidths){
                    if(!Find(w,h,ww*scale,34*scale,50,blocked,out var b))continue;
                    blocked.Add(b);
                    foreach(float width in CardWidths)if(Find(w,h,width*scale,80*scale,120,blocked,out card)){warning=b;return true;}
                    blocked.RemoveAt(blocked.Count-1);
                }
            }
            return false;
        }
    }

    // Shared HUD slot metrics: measured from the top of the safe area.
    public static class SanityHudLayout
    {
        public const int SanityHeight=34, ScoreHeight=54;
        public static int HealthY(bool touch)=>touch?101:28;
        public static int SanityY(bool touch)=>touch?139:66;
        public static int ScoreY(bool touch)=>touch?185:112;
    }

}
