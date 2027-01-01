using System;
using System.Collections.Generic;
using EmberArena;

// Compile the actual SpawnDirector with a minimal headless engine surface.
// These mocks model the pool's per-kind capacities and global release spacing,
// not the director's rules; the native Unity smoke separately checks real actors.
namespace UnityEngine
{
    public struct Vector3
    {
        public float x,y,z;
        public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
        public static Vector3 zero=>new Vector3();
        public static Vector3 operator -(Vector3 a,Vector3 b)=>new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);
        public float sqrMagnitude=>x*x+y*y+z*z;
    }
    public static class Mathf
    {
        public const float Deg2Rad=(float)(Math.PI/180);
        public static int Max(int a,int b)=>Math.Max(a,b);
        public static int Min(int a,int b)=>Math.Min(a,b);
        public static int FloorToInt(float x)=>(int)Math.Floor(x);
        public static int RoundToInt(float x)=>(int)Math.Round(x,MidpointRounding.ToEven);
        public static float Sin(float x)=>(float)Math.Sin(x);
        public static float Cos(float x)=>(float)Math.Cos(x);
    }
    public static class Application {public static bool isMobilePlatform;public static int targetFrameRate=60;}
    public static class Time {public static float unscaledDeltaTime=1f/60;}
}
namespace EmberArena
{
    using UnityEngine;
    public sealed class MockTransform {public Vector3 position;}
    public sealed class MockPlayer {public readonly MockTransform transform=new MockTransform();}
    public sealed class MockPrologue {public int BossCues;public void PlayCue(int id){if(id==0)BossCues++;}}
    public sealed class EnemyBase
    {
        public EnemyKind Kind;public Vector3 Position;public EliteAffix Mutation;
        public MockTransform transform=>new MockTransform{position=Position};
        public bool IsBoss=>Kind==EnemyKind.VeilBoss||Kind==EnemyKind.OracleBoss||Kind==EnemyKind.TideLord;
        public static implicit operator bool(EnemyBase value)=>value!=null;
    }
    public sealed class ObjectPool
    {
        readonly GameLoopManager game;
        // Exact 1.55 pool capacities, including bound support/split actors.
        readonly int[] caps={8,24,24,6,16,24,24,3,3,8,7,9,7,8,5,4,1,1,4,5,CovenantEnemyRules.StitcherCapacity,CovenantEnemyRules.FissionCapacity};
        readonly int[] used=new int[22];
        public readonly List<EnemyBase> Live=new List<EnemyBase>();
        public readonly List<EnemyKind> Spawned=new List<EnemyKind>();
        public float LastRelease=-999;
        public ObjectPool(GameLoopManager owner){game=owner;}
        public static implicit operator bool(ObjectPool p)=>p!=null;
        public int ActiveEnemies=>Live.Count;
        public EnemyBase EnemyForTacticalMap(int index)=>index>=0&&index<Live.Count?Live[index]:null;
        public int PendingSummons=>0;
        public int ActiveElites {get{int n=0;foreach(var e in Live)if(e.Mutation!=EliteAffix.None)n++;return n;}}
        public EnemyBase ActiveBoss=>Live.Find(e=>e.IsBoss);
        public bool CanSpawnEnemy(EnemyKind kind)=>used[(int)kind]<caps[(int)kind];
        public bool CanReleaseNormal(float time)=>time-LastRelease>=.48f;
        public bool SpawnEnemy(EnemyKind kind,Vector3 p,EliteAffix affix=EliteAffix.None){
            if(!CanSpawnEnemy(kind))return false;
            used[(int)kind]++;Live.Add(new EnemyBase{Kind=kind,Position=p,Mutation=affix});Spawned.Add(kind);LastRelease=game.GameTime;return true;
        }
        public void ClearNormals(){
            for(int i=Live.Count-1;i>=0;i--)if(!Live[i].IsBoss){used[(int)Live[i].Kind]--;Live.RemoveAt(i);}
        }
    }
    public sealed class GameLoopManager
    {
        public ArenaRandom Random;
        public ObjectPool Pool;
        public readonly RunRewards Rewards=new RunRewards();
        public readonly ExpeditionFlow Expedition=new ExpeditionFlow();
        public CampaignSession Campaign;
        public readonly MockPlayer Player=new MockPlayer();
        public readonly MockPrologue Prologue=new MockPrologue();
        public int RunMode,RunDifficulty;public float GameTime;
        public bool SmokeMode=true;
        public bool WideCampaignArena=>RunMode==RunOptions.Campaign;
        public float ArenaGround(float x,float z)=>WideCampaignArena?CampaignWideRules.Height(x,z,Campaign.Mission.Scene):0;
        public GameLoopManager(int seed,int mode,int difficulty){Random=new ArenaRandom(seed);RunMode=mode;RunDifficulty=difficulty;Pool=new ObjectPool(this);}
    }
}
static class HordeDirectorTests
{
    static int checks;
    static void Check(bool success,string why){checks++;if(!success)throw new Exception(why);}
    struct Outcome{public int opening,mid,late,abyss,queue,spawned,earlyRate,lateRate; public string trace;}
    static Outcome Simulate(int seed,bool mobile,int mode,int difficulty,bool clear)
    {
        UnityEngine.Application.isMobilePlatform=mobile;
        var game=new GameLoopManager(seed,mode,difficulty);var director=new SpawnDirector(game);
        var o=new Outcome();var kinds=new HashSet<EnemyKind>();
        for(int step=0;step<=2600;step++){
            game.GameTime=step*.25f;
            // Keep the player stationary. Fixed removal schedule is independent from seed draws.
            if(clear&&step%16==0)game.Pool.ClearNormals();
            int before=game.Pool.ActiveEnemies;
            director.Tick(game.GameTime);
            int after=game.Pool.ActiveEnemies;
            Check(after-before<=1,"single real director release per .25s tick");
            Check(after<=director.Cap(game.GameTime),"active bodies never exceed runtime cap");
            Check(director.PendingCount<=HordePressureRules.QueueMax,"bounded backlog");
            o.queue=Math.Max(o.queue,director.PendingCount);
            if(game.GameTime<15)o.opening=Math.Max(o.opening,after);
            if(game.GameTime>=45&&game.GameTime<90)o.mid=Math.Max(o.mid,after);
            if(game.GameTime>=150&&game.GameTime<240)o.late=Math.Max(o.late,after);
            if(game.GameTime>=420)o.abyss=Math.Max(o.abyss,after);
            for(int i=before;i<after;i++){
                var e=game.Pool.Live[i];var gap=e.Position-game.Player.transform.position;gap.y=0;
                Check(gap.sqrMagnitude>=143.9f,"new spawn stays far from player");
                kinds.Add(e.Kind);
                if(game.GameTime>=15&&game.GameTime<75)o.earlyRate++;
                if(game.GameTime>=420&&game.GameTime<480)o.lateRate++;
            }
        }
        if(!clear&&mode==RunOptions.Survival){
            Check(o.opening>=4&&o.opening<=6&&o.mid>=(mobile?10:14)&&o.late>=(mobile?21:30)&&o.abyss>=(mobile?29:45)&&kinds.Count>=9,
                "horde pressure actually grows "+o.opening+"/"+o.mid+"/"+o.late+"/"+o.abyss+" kinds="+kinds.Count);
        }
        o.spawned=game.Pool.Spawned.Count;o.trace=string.Join(",",game.Pool.Spawned);return o;
    }
    static void AdaptiveRuntime(){
        UnityEngine.Application.isMobilePlatform=true;
        UnityEngine.Time.unscaledDeltaTime=1f/60;
        var live=new GameLoopManager(480,RunOptions.Survival,0){SmokeMode=false};var director=new SpawnDirector(live);
        for(int i=0;i<=2600;i++){live.GameTime=i*.25f;director.Tick(live.GameTime);}
        Check(director.Cap(live.GameTime)==32&&live.Pool.ActiveEnemies>=29,"live mobile reaches full planned pressure");
        int before=live.Pool.ActiveEnemies,spawns=live.Pool.Spawned.Count;
        UnityEngine.Time.unscaledDeltaTime=.035f;
        for(int i=0;i<420;i++){live.GameTime+=.25f;director.Tick(live.GameTime);}
        Check(director.Cap(live.GameTime)==20&&live.Pool.ActiveEnemies>=before&&live.Pool.ActiveEnemies<=32,"slow frames lower cap but never despawn");
        Check(live.Pool.Spawned.Count-spawns<=32-before,"no extra spawns above the reduced cap");
        live.Pool.ClearNormals();
        for(int i=0;i<220;i++){live.GameTime+=.25f;director.Tick(live.GameTime);}
        Check(live.Pool.ActiveEnemies<=20&&live.Pool.ActiveEnemies>=18,"new mobile spawning obeys the adaptive cap");
        UnityEngine.Time.unscaledDeltaTime=1f/60;
        for(int i=0;i<1950;i++){live.GameTime+=.25f;director.Tick(live.GameTime);}
        Check(director.Cap(live.GameTime)==32&&live.Pool.ActiveEnemies>=29,"long healthy streak returns full mobile pressure");
        var daily=new GameLoopManager(480,RunOptions.Daily,0){SmokeMode=false};var dayDirector=new SpawnDirector(daily);
        UnityEngine.Time.unscaledDeltaTime=.035f;
        for(int i=0;i<=1800;i++){daily.GameTime=i*.25f;dayDirector.Tick(daily.GameTime);}
        Check(dayDirector.Cap(daily.GameTime)==22,"live daily cannot be altered by frame-time adaptation");
        UnityEngine.Time.unscaledDeltaTime=1f/60;
    }
    static void CampaignWaves(){
        Check(CampaignWideRules.WaveDelay(1,0,3,false)>CampaignWideRules.WaveDelay(1,45,3,false),"waves build gradually");
        Check(CampaignWideRules.WaveDelay(3,60,1,false)<CampaignWideRules.WaveDelay(3,60,4,false),"faster recovery for quick clears");
        Check(CampaignWideRules.WaveDelay(3,60,0,true)==6,"boss pacing preserved");
        foreach(int px in new[]{0,28}){
            var game=new GameLoopManager(990,RunOptions.Campaign,0);
            Check(CampaignSession.TryStart(new CampaignProgress(),0,out game.Campaign),"start campaign");
            game.Player.transform.position=new UnityEngine.Vector3(px,0,0);
            var director=new SpawnDirector(game);
            for(int i=0;i<120;i++){
                game.GameTime=i*.25f;
                int before=game.Pool.ActiveEnemies;
                director.Tick(game.GameTime);
                Check(game.Pool.ActiveEnemies<=before+1&&game.Pool.ActiveEnemies<=Math.Min(8,director.Cap(game.GameTime)),"campaign pacing");
                if(game.Pool.ActiveEnemies==before)continue;
                var e=game.Pool.Live[before];var p=e.Position;
                float r=px==0?24:31;
                Check(Math.Abs(p.x*p.x+p.z*p.z-r*r)<.01f&&game.ArenaGround(p.x,p.z)>.3f,"raised spawn band");
                var gap=p-game.Player.transform.position;gap.y=0;
                Check(gap.sqrMagnitude>=143.9f,"safe terrace spawn");
                float height=p.y-game.ArenaGround(p.x,p.z);
                Check(e.Kind==EnemyKind.Centipede?Math.Abs(height+.4f)<.001f:height>=.54f&&height<=2.91f,"spawn offset respects terrain");
            }
            Check(game.Pool.ActiveEnemies>=6,"campaign group arrives");
        }
    }
    static void CheckBossEntrances(){
        for(int mode=0;mode<RunOptions.ModeCount;mode++){
            var game=new GameLoopManager(734,mode,0);
            var director=new SpawnDirector(game);
            if(mode==RunOptions.Campaign){
                var progress=new CampaignProgress();progress.stars[0]=progress.stars[1]=1;
                Check(CampaignSession.TryStart(progress,2,out game.Campaign),"start boss mission");
                Check(game.Campaign.Sample(new CampaignTelemetry(25,16,0,0,0,0)),"boss mission gate");
            }
            if(mode==RunOptions.Expedition){
                game.Expedition.Reset(true);
                game.Expedition.Advance(11,7,0);
                Check(director.BossCountdown(out _)==0,"no premature gate");
                game.Expedition.Advance(12,8,0);
                Check(director.BossCountdown(out var gate)==3&&gate==game.Expedition.Boss,"expedition warning");
                Check(game.Expedition.Advance(15,8,0),"expedition boss gate");
            }
            if(mode==RunOptions.Rush)Check(director.BossCountdown(out var rush)==4&&rush==RunOptions.RushBoss(0),"first ritual warning");
            for(int i=0;i<=300;i++){
                game.GameTime=i*.25f;
                if(i%16==0)game.Pool.ClearNormals();
                director.Tick(game.GameTime);
                if((mode==RunOptions.Survival||mode==RunOptions.Daily)&&i==260)
                    Check(director.BossCountdown(out var upcoming)==5&&upcoming==EnemyKind.VeilBoss,"warning at 65s");
            }
            Check(director.BossCountdown(out _)==0,"no forecast during boss fight");
            Check(game.Pool.ActiveBoss!=null&&EmberVoices.BossIndex(game.Pool.ActiveBoss.Kind)>=0,"voiced boss "+mode);
            Check(game.Prologue.BossCues==1,"one entrance per boss in mode "+mode);
        }
    }
    public static void Main(){
        CheckBossEntrances();
        CampaignWaves();
        AdaptiveRuntime();
        int pcLateMin=48,pcAbyssMin=48,mobileLateMin=32,mobileAbyssMin=32;
        for(int i=0;i<16;i++){
            int difficulty=i%3,seed=912+i*73;
            foreach(bool mobile in new[]{false,true}){
                var a=Simulate(seed,mobile,RunOptions.Survival,difficulty,false);
                var b=Simulate(seed,mobile,RunOptions.Survival,difficulty,false);
                Check(a.trace==b.trace,"same seed/time/platform/difficulty produces identical real director sequence");
                if(mobile){mobileLateMin=Math.Min(mobileLateMin,a.late);mobileAbyssMin=Math.Min(mobileAbyssMin,a.abyss);}else{pcLateMin=Math.Min(pcLateMin,a.late);pcAbyssMin=Math.Min(pcAbyssMin,a.abyss);}
            }
        }
        // Fast clearing does not leave the arena empty and new pressure stays paced.
        var hard=Simulate(441,false,RunOptions.Survival,0,true);
        var daily=Simulate(441,false,RunOptions.Daily,0,true);
        Check(hard.spawned>daily.spawned&&hard.lateRate>=hard.earlyRate,"late Survival sustained pressure exceeds legacy authored mode");
        Console.WriteLine("HORDE DIRECTOR PASS: "+checks+" checks / 64 seeded survival scenarios / fast-clear Survival "+hard.spawned+" vs legacy Daily "+daily.spawned+" spawn requests accepted; min late/abyss peaks PC "+pcLateMin+"/"+pcAbyssMin+" mobile "+mobileLateMin+"/"+mobileAbyssMin+".");
    }
}