using System;

namespace EmberArena
{
    // Independent finite mission contract; scene ids follow the existing Expedition
    // order (Cathedral 0, Sunken 2, Library 1). Existing mode ids are untouched.
    public enum CampaignPhase { Hunting, BossReady, Complete, Failed }
    public enum CampaignObjective { Hunt, Gather, Hold, Evade, Ritual, Boss }
    public readonly struct CampaignMission
    {
        public readonly int Index, Scene, Seconds, Kills, Gems, Evades, Bells, ParSeconds, DamageLimit, FirstReward;
        public readonly CampaignObjective Objective;
        public readonly EnemyKind? Boss;
        public readonly string Name;
        public int Act=>Index/3+1;
        public int Level=>Index%3+1;
        public CampaignMission(int index,int scene,string name,CampaignObjective objective,int seconds,int kills,int gems,int evades,int bells,
            EnemyKind? boss,int par,int damage,int reward){
            Index=index;Scene=scene;Name=name;Objective=objective;Seconds=seconds;Kills=kills;Gems=gems;Evades=evades;Bells=bells;
            Boss=boss;ParSeconds=par;DamageLimit=damage;FirstReward=reward;
        }
    }

    // C36 is a deliberately bounded expansion for campaign only. The older C42
    // asset remains isolated until its obstacle navigation is implemented.
    public static class CampaignWideRules
    {
        public const float Radius=36f, SafeRadius=34.9f;
        public const int FloorRings=72;
        public static float RingRadius(int index)=>Radius*index/FloorRings;
        // Keep the original clearance from the rim for each enemy type.
        public static float MovementLimit(float original,bool wide)=>wide?original+(Radius-ArenaRules.Radius):original;
        // Shorten the quiet gap only when the previous group is almost cleared.
        // Enemy release spacing, total cap and boss pacing stay independent.
        public static float WaveDelay(int act,float seconds,int alive,bool boss){
            if(boss)return 6f;
            float progress=Math.Min(1f,Math.Max(0f,seconds)/45f);
            float delay=3.45f-.15f*(act-1)-.50f*progress;
            return alive<=1?delay-.35f:delay;
        }
        public static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        public static bool AtFloor(float x,float z)=>Finite(x)&&Finite(z)&&(double)x*x+(double)z*z<=Radius*Radius;
        public static bool Clamp(ref float x,ref float z){
            if(!Finite(x)||!Finite(z)){x=z=0;return true;}
            double d=(double)x*x+(double)z*z;
            if(d<=SafeRadius*SafeRadius)return false;
            double m=SafeRadius/Math.Sqrt(d);x=(float)(x*m);z=(float)(z*m);return true;
        }
        public static bool Recover(ref float x,ref float y,ref float z){
            if(!Finite(x)||!Finite(z)||!Finite(y)||y<-.7f){x=z=0;y=.12f;return true;}
            return Clamp(ref x,ref z);
        }
        // C36 is a continuous campaign floor with three broad terraces and
        // smooth ramps between levels. The hub and outer spawn margin stay flat.
        // No vertical steps or hidden walls: CharacterController can traverse
        // every transition and enemy grounding can sample the same collider.
        static double Smooth01(double value){
            value=Math.Max(0,Math.Min(1,value));
            return value*value*(3-2*value);
        }
        static double Terrace(double distance,double start,double rampEnd,double plateauEnd,double fallEnd){
            return Smooth01((distance-start)/(rampEnd-start))*
                (1-Smooth01((distance-plateauEnd)/(fallEnd-plateauEnd)));
        }
        public static float Height(float x,float z,int scene){
            if(!Finite(x)||!Finite(z))return 0;
            double d=Math.Sqrt((double)x*x+(double)z*z);
            if(d<=11||d>=35)return 0;
            double inner=.32*Terrace(d,11,15,18,22);
            double middle=.72*Terrace(d,19,23,26,30);
            double outer=.44*Terrace(d,27,30,32,35);
            double angle=Math.Atan2(z,x);
            int style=((scene%4)+4)%4;
            double sector=.90+.10*Math.Cos(angle*4+style*.61);
            return (float)((inner+middle+outer)*sector);
        }
        public static bool TrySpawn(int start,float px,float pz,Func<float,float,bool> clear,out float x,out float z){
            x=z=0;if(!Finite(px)||!Finite(pz))return false;
            int first=((start%48)+48)%48;
            for(int i=0;i<48;i++){
                double a=(first+i*17)%48*Math.PI/24;float radius=px*px+pz*pz<16*16?24f:31f;float sx=radius*(float)Math.Cos(a),sz=radius*(float)Math.Sin(a);
                double dx=(double)sx-px,dz=(double)sz-pz;
                if(dx*dx+dz*dz>=144&&(clear==null||clear(sx,sz))){x=sx;z=sz;return true;}
            }
            return false;
        }
    }

    public static class EmberVoices
    {
        public static readonly string[] ModeClips={"EmberSurvival","EmberRush","EmberDaily","EmberExpedition"};
        public static readonly string[] ModeLines={
            "Nie licz poległych. Licz oddechy między falami.",
            "Pierwszy strażnik już nadchodzi. Obserwuj jego oczy.",
            "Ten dzień już przeżyliśmy. Tym razem zapamiętaj każdy krok.",
            "Za każdą bramą czeka wybór. Nie każda ofiara jest warta swojej ceny."
        };
        public static bool ShouldIntroduce(int index,int count,int seen,int preference)=>
            index>=0&&index<count&&(preference==1||(preference==0&&(seen&(1<<index))==0));
        public const float LeadIn=.42f;
        public static readonly string[] Titles={"I / KATEDRA OTCHŁANI","II / ZATOPIONE MIASTO","III / BIBLIOTEKA SZALEŃSTWA"};
        public static readonly string[] ActLines={
            "Dzwon w katedrze pękł sto lat temu. Dziś znów go słyszę.",
            "Woda sięga już dachów. A pod nami wciąż płoną świece.",
            "Na ostatniej stronie znalazłem własne imię. Atrament był jeszcze mokry."
        };
        public static readonly string[] BossClips={"EmberVeil","EmberTide","EmberOracle"};
        public static readonly string[] BossLines={
            "Zgaś iskrę. Pokażę ci, co kryje zasłona.",
            "Oddychaj. Wpuść morze do płuc.",
            "Znam już koniec tej opowieści. Ty też go znasz."
        };
        public static int BossIndex(EnemyKind kind)=>kind==EnemyKind.VeilBoss?0:kind==EnemyKind.TideLord?1:kind==EnemyKind.OracleBoss?2:-1;
        public static float ShotDuration(float clipSeconds)=>Math.Max(6.4f,LeadIn+clipSeconds+.65f);
        public static float CaptionDuration(float clipSeconds)=>Math.Max(3.5f,clipSeconds+.3f);
    }

    public static class CampaignCatalog
    {
        public const int ActCount=3, PerAct=3, Count=ActCount*PerAct;
        static readonly CampaignMission[] missions={
            new CampaignMission(0,0,"Kruchy próg",CampaignObjective.Hunt,20,12,0,0,0,null,35,35,24),
            new CampaignMission(1,0,"Popiół relikwiarza",CampaignObjective.Gather,22,10,8,0,0,null,45,38,28),
            new CampaignMission(2,0,"Korona Zasłony",CampaignObjective.Boss,25,16,0,0,0,EnemyKind.VeilBoss,75,65,36),
            new CampaignMission(3,2,"Cisza pod wodą",CampaignObjective.Hold,45,16,0,0,0,null,60,55,32),
            new CampaignMission(4,2,"Taniec na przypływie",CampaignObjective.Evade,30,18,0,3,0,null,70,55,36),
            new CampaignMission(5,2,"Serce Lewiatana",CampaignObjective.Boss,35,22,0,0,0,EnemyKind.TideLord,100,80,48),
            new CampaignMission(6,1,"Zakazane karty",CampaignObjective.Gather,36,24,12,0,0,null,75,60,40),
            new CampaignMission(7,1,"Dzwon w bibliotece",CampaignObjective.Ritual,40,25,0,0,2,null,100,70,44),
            new CampaignMission(8,1,"Oko ostatniej Wyroczni",CampaignObjective.Boss,45,30,0,0,0,EnemyKind.OracleBoss,130,95,60)
        };
        public static bool Valid(int index)=>index>=0&&index<Count;
        public static CampaignMission At(int index){
            if(!Valid(index))throw new ArgumentOutOfRangeException(nameof(index));
            return missions[index];
        }
        public static int Reward(int index,int stars){
            if(!Valid(index)||stars<1)return 0;
            return At(index).FirstReward+(stars>=2?8:0)+(stars>=3?12:0);
        }
    }

    // Only actual run-local cumulative telemetry is accepted. GemCount must be
    // physical pickups (not starter gems/skill grants); BellCount successful calls,
    // DamageTaken accepted health loss (not raw attacks or negative healing).
    public readonly struct CampaignTelemetry
    {
        public readonly float Seconds;
        public readonly int Kills, Gems, PerfectEvades, Bells, DamageTaken;
        public CampaignTelemetry(float seconds,int kills,int gems,int evades,int bells,int damage){
            Seconds=seconds;Kills=kills;Gems=gems;PerfectEvades=evades;Bells=bells;DamageTaken=damage;
        }
        public bool Valid=>!float.IsNaN(Seconds)&&!float.IsInfinity(Seconds)&&Seconds>=0f&&Seconds<=86400f&&Kills>=0&&Gems>=0&&PerfectEvades>=0&&Bells>=0&&DamageTaken>=0;
        internal bool Follows(CampaignTelemetry old)=>Valid&&Seconds>=old.Seconds&&Kills>=old.Kills&&Gems>=old.Gems&&PerfectEvades>=old.PerfectEvades&&Bells>=old.Bells&&DamageTaken>=old.DamageTaken;
    }

    public sealed class CampaignSession
    {
        public CampaignMission Mission{get;}
        public CampaignPhase Phase{get;private set;}
        CampaignTelemetry current;
        public bool Committed{get;private set;}
        CampaignSession(CampaignMission mission){Mission=mission;}
        public static bool TryStart(CampaignProgress profile,int mission,out CampaignSession run){
            run=null;if(profile==null||!profile.Unlocked(mission))return false;
            run=new CampaignSession(CampaignCatalog.At(mission));return true;
        }
        public int SecondsLeft=>Math.Max(0,(int)Math.Ceiling(Mission.Seconds-current.Seconds));
        public int KillsLeft=>Math.Max(0,Mission.Kills-current.Kills);
        public int GemsLeft=>Math.Max(0,Mission.Gems-current.Gems);
        public int EvadesLeft=>Math.Max(0,Mission.Evades-current.PerfectEvades);
        public int BellsLeft=>Math.Max(0,Mission.Bells-current.Bells);
        public int DamageTaken=>current.DamageTaken;
        public int Milliseconds=>Math.Max(1,(int)Math.Round(current.Seconds*1000d,MidpointRounding.AwayFromZero));
        public bool OnTime=>current.Seconds<=Mission.ParSeconds;
        public bool WithinDamageLimit=>current.DamageTaken<=Mission.DamageLimit;
        public int ParTimeLeft=>Math.Max(0,(int)Math.Ceiling(Mission.ParSeconds-current.Seconds));
        public int Stars=>Phase==CampaignPhase.Complete?1+(OnTime?1:0)+(WithinDamageLimit?1:0):0;
        bool ObjectiveMet=>SecondsLeft==0&&KillsLeft==0&&GemsLeft==0&&EvadesLeft==0&&BellsLeft==0;
        public bool Sample(CampaignTelemetry value){
            if(Phase==CampaignPhase.Complete||Phase==CampaignPhase.Failed||!value.Follows(current))return false;
            current=value;
            if(Phase==CampaignPhase.Hunting&&ObjectiveMet){
                Phase=Mission.Boss.HasValue?CampaignPhase.BossReady:CampaignPhase.Complete;
                return true;
            }
            return false;
        }
        // Call after sampling the accepted final kill. Only the exact mission
        // boss, and only after the hunt gate, can finish this mission.
        public bool DefeatBoss(EnemyKind kind){
            if(Phase!=CampaignPhase.BossReady||Mission.Boss!=kind)return false;
            Phase=CampaignPhase.Complete;return true;
        }
        public bool Fail(){
            if(Phase==CampaignPhase.Complete||Phase==CampaignPhase.Failed)return false;
            Phase=CampaignPhase.Failed;return true;
        }
        internal bool Commit(){
            if(Phase!=CampaignPhase.Complete||Committed)return false;
            Committed=true;return true;
        }
    }

    public readonly struct CampaignReceipt
    {
        public readonly int Mission, Stars, NewBestStars, Credits, Next;
        public readonly bool Record;
        public CampaignReceipt(int mission,int stars,int best,int credits,int next,bool record){
            Mission=mission;Stars=stars;NewBestStars=best;Credits=credits;Next=next;Record=record;
        }
    }

    // JsonUtility-compatible public fields included in the existing EmberProfile
    // snapshot/backup; legacy saves omit the new field and start at mission zero.
    [Serializable]
    public sealed class CampaignProgress
    {
        public int[] stars=new int[CampaignCatalog.Count];
        public int[] bestMillis=new int[CampaignCatalog.Count];
        // Portable archive validation is strict; on-device legacy/corrupted data
        // is repaired separately. Omitted campaign fields are accepted by EchoArchive.
        public bool ValidArchive(){
            if(stars==null||bestMillis==null||stars.Length!=CampaignCatalog.Count||bestMillis.Length!=CampaignCatalog.Count)return false;
            bool gap=false;
            for(int i=0;i<CampaignCatalog.Count;i++){
                if(stars[i]<0||stars[i]>3||bestMillis[i]<0||bestMillis[i]>86400000||gap&&stars[i]>0||stars[i]==0&&bestMillis[i]!=0)return false;
                if(stars[i]==0)gap=true;
            }
            return true;
        }
        public void Repair(){
            if(stars==null||stars.Length!=CampaignCatalog.Count)Array.Resize(ref stars,CampaignCatalog.Count);
            if(bestMillis==null||bestMillis.Length!=CampaignCatalog.Count)Array.Resize(ref bestMillis,CampaignCatalog.Count);
            bool gap=false;
            for(int i=0;i<CampaignCatalog.Count;i++){
                stars[i]=gap?0:Math.Max(0,Math.Min(3,stars[i]));
                if(stars[i]==0){bestMillis[i]=0;gap=true;}
                else if(bestMillis[i]<1||bestMillis[i]>86400000)bestMillis[i]=0;
            }
        }
        public int Completed {
            get { Repair();int n=0;while(n<CampaignCatalog.Count&&stars[n]>0)n++;return n; }
        }
        public int TotalStars {
            get { Repair();int n=0;foreach(int s in stars)n+=s;return n; }
        }
        public bool Unlocked(int mission)=>CampaignCatalog.Valid(mission)&&mission<=Completed;
        public int StarsAt(int mission){Repair();return CampaignCatalog.Valid(mission)?stars[mission]:0;}
        public int BestMillisAt(int mission){Repair();return CampaignCatalog.Valid(mission)?bestMillis[mission]:0;}
        internal bool Record(CampaignSession run,out CampaignReceipt receipt){
            receipt=default;
            if(run==null||!Unlocked(run.Mission.Index)||!run.Commit())return false;
            int id=run.Mission.Index,old=stars[id],best=Math.Max(old,run.Stars);
            int credits=CampaignCatalog.Reward(id,best)-CampaignCatalog.Reward(id,old);
            bool record=bestMillis[id]==0||run.Milliseconds<bestMillis[id];
            stars[id]=best;if(record)bestMillis[id]=run.Milliseconds;
            receipt=new CampaignReceipt(id,run.Stars,best,credits,Completed<CampaignCatalog.Count?Completed:-1,record);
            return true;
        }
    }
}