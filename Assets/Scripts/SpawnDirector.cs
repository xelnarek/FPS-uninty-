using System.Collections.Generic;
using UnityEngine;

namespace EmberArena
{
    // Bounded, paced encounter director. Scheduled waves are requests, never a burst of simultaneous spawns.
    public sealed class SpawnDirector
    {
        readonly GameLoopManager game; EncounterDeck deck; EliteDeck elites; int runSeed; public int Seed=>runSeed;
        readonly struct SpawnEvent
        {
            public readonly float Time;public readonly EnemyKind Kind;public readonly float Angle;public readonly int Count;
            public SpawnEvent(float t,EnemyKind k,float angle,int count=1){Time=t;Kind=k;Angle=angle;Count=count;}
        }
        readonly struct Pending
        {
            public readonly EnemyKind Kind;public readonly float Angle;
            public Pending(EnemyKind kind,float angle){Kind=kind;Angle=angle;}
        }
        static readonly SpawnEvent[] Events={
            new SpawnEvent(1.5f,EnemyKind.SkullI,85),new SpawnEvent(3.2f,EnemyKind.Squid,25),new SpawnEvent(7,EnemyKind.SkullI,180,2),
            new SpawnEvent(15,EnemyKind.SkullI,105,4),new SpawnEvent(22,EnemyKind.Squid,205),
            new SpawnEvent(25,EnemyKind.Undertow,122),new SpawnEvent(28,EnemyKind.SkullII,290,2),new SpawnEvent(35,EnemyKind.SkullI,150,5),
            new SpawnEvent(40,EnemyKind.Spider,335),new SpawnEvent(43,EnemyKind.Shatterling,265),new SpawnEvent(46,EnemyKind.Wraith,80),
            new SpawnEvent(49,EnemyKind.TideWarden,160),new SpawnEvent(52,EnemyKind.Centipede,240),new SpawnEvent(59,EnemyKind.RiftMoth,30,4),
            new SpawnEvent(63,EnemyKind.AbyssStitcher,92),new SpawnEvent(66,EnemyKind.SkullI,190,6),new SpawnEvent(70,EnemyKind.VeilBoss,325),new SpawnEvent(76,EnemyKind.BellPriest,10,1),
            new SpawnEvent(82,EnemyKind.Maw,270),new SpawnEvent(88,EnemyKind.AbyssKnight,155),new SpawnEvent(90,EnemyKind.Centipede,160),
            new SpawnEvent(94,EnemyKind.RiftFission,220),new SpawnEvent(97,EnemyKind.SkullII,310,5),new SpawnEvent(103,EnemyKind.SkullI,60,7),
            new SpawnEvent(105,EnemyKind.OracleBoss,70),new SpawnEvent(113,EnemyKind.Spider,210,2),new SpawnEvent(119,EnemyKind.Squid,15),
            new SpawnEvent(125,EnemyKind.Centipede,340,1),new SpawnEvent(132,EnemyKind.SkullII,120,7)};
        readonly Queue<Pending> waiting=new Queue<Pending>(HordePressureRules.QueueMax);
        readonly HordeFrameBudget frameBudget=new HordeFrameBudget();
        WaveTheme pressureTheme;int pressureSlot;
        public int Cap(float time)=>HordePressureRules.EffectiveCap(time,Application.isMobilePlatform,game.RunDifficulty,game.RunMode,frameBudget.PenaltySlots);
        public int NormalCap(float time)=>HordePressureRules.NormalCap(time,Cap(time),game.RunMode,game.Pool&&game.Pool.ActiveBoss!=null);
        int at,wave,rushDefeated,expeditionAct;float expeditionNext;bool campaignBossPending;float next,nextRelease,nextReinforcement,rushNext;bool pendingVeil,tideDue,tideSeen;readonly BossDebutQueue oracle=new BossDebutQueue();
        public bool PendingOracle=>oracle.Pending;
        public int PendingCount=>waiting.Count;
        public int WaveNumber=>game.Expedition.Enabled?game.Expedition.Act:game.RunMode==RunOptions.Rush?1+game.Rewards.Bosses:Mathf.Max(1,1+Mathf.FloorToInt(game.GameTime/30));
        public SpawnDirector(GameLoopManager owner){game=owner;Reset();}
        public void Reset(){runSeed=game.Random.Seed^9123;deck=new EncounterDeck(runSeed);elites=new EliteDeck(runSeed^0x454c4954);at=wave=rushDefeated=expeditionAct=0;expeditionNext=0;campaignBossPending=false;rushNext=4;nextReinforcement=0;next=139;nextRelease=0;pendingVeil=tideSeen=tideDue=false;waiting.Clear();oracle.Reset();frameBudget.Reset();pressureTheme=WaveTheme.Hunt;pressureSlot=0;}
        const float TideDebut=135;
        // Read the same schedule as Tick. Never draw from either random stream for the HUD.
        public int BossCountdown(out EnemyKind kind){
            kind=default;
            float time=game.GameTime,remaining;
            if(game.Campaign!=null)return 0;
            if(game.Expedition.Enabled){
                var act=game.Expedition;
                if(act.Phase!=ExpeditionPhase.Hunt||act.KillsLeft!=0)return 0;
                kind=act.Boss;remaining=act.SecondsLeft;
            }else if(game.RunMode==RunOptions.Rush){
                if(rushDefeated!=game.Rewards.Bosses)return 0;
                remaining=rushNext-time;kind=RunOptions.RushBoss(rushDefeated);
            }else{
                remaining=TideDebut-time;kind=EnemyKind.TideLord;
                for(int i=at;i<Events.Length&&Events[i].Time<=time+5;i++){
                    var e=Events[i];
                    if(e.Kind!=EnemyKind.VeilBoss&&e.Kind!=EnemyKind.OracleBoss)continue;
                    remaining=e.Time-time;kind=e.Kind;break;
                }
            }
            return remaining>0&&remaining<=5&&!game.Pool.ActiveBoss?(int)System.Math.Ceiling(remaining):0;
        }
        public void Tick(float time)
        {
            if(game.RunMode==RunOptions.Survival&&Application.isMobilePlatform&&!game.SmokeMode&&time>=15)frameBudget.Sample(Time.unscaledDeltaTime,Application.targetFrameRate);
            if(game.Campaign!=null){TickCampaign(time);return;}
            if(game.Expedition.Enabled){TickExpedition(time);return;}
            if(game.RunMode==RunOptions.Rush){
                int defeated=game.Rewards.Bosses;
                if(defeated!=rushDefeated){rushDefeated=defeated;rushNext=time+RunOptions.BossDelay(defeated);}
                if(!game.Pool.ActiveBoss&&time>=rushNext){SpawnBoss(RunOptions.RushBoss(defeated),70+defeated*137.5f);rushNext=time+3;}
                if(game.Pool.ActiveBoss&&time>=nextReinforcement&&game.Pool.ActiveEnemies<4&&waiting.Count==0){
                    nextReinforcement=time+6;Enqueue(deck.Pick(35+defeated*20),time*83,1,time);
                }
                Release(time);return;
            }
            while(at<Events.Length&&time>=Events[at].Time){
                var e=Events[at++];
                if(e.Kind==EnemyKind.VeilBoss){if(game.Pool.ActiveBoss){if(game.Pool.ActiveBoss.Kind!=EnemyKind.VeilBoss)pendingVeil=true;}else SpawnBoss(e.Kind,e.Angle);continue;}
                if(e.Kind==EnemyKind.OracleBoss){if(oracle.Request(game.Pool.ActiveBoss!=null))SpawnBoss(e.Kind,e.Angle);continue;}
                // Keep the two boss entrances and the onboarding beats; randomize normal group composition and position.
                if(e.Time>=35&&e.Count>1){for(int i=0;i<e.Count;i++)Enqueue(i==0?e.Kind:deck.Pick(e.Time),e.Angle+deck.Jitter(55)+i*21,1,time);}
                else Enqueue(e.Kind,e.Time<8?e.Angle:e.Angle+deck.Jitter(43),e.Count,time);
            }
            if(pendingVeil&&!game.Pool.ActiveBoss){pendingVeil=false;SpawnBoss(EnemyKind.VeilBoss,325);}
            if(oracle.Release(game.Pool.ActiveBoss!=null))SpawnBoss(EnemyKind.OracleBoss,70);
            if(time>=TideDebut&&!tideSeen)tideDue=true;
            if(tideDue&&!game.Pool.ActiveBoss){
                SpawnBoss(EnemyKind.TideLord,175);
                if(game.Pool.ActiveBoss){tideSeen=true;tideDue=false;}
            }
            // Survival refills a growing pressure floor between authored beats, but only
            // from a nearly empty queue and with a bounded burst of requests (not spawns).
            // Daily retains the exact legacy authored schedule and seed.
            bool survival=game.RunMode==RunOptions.Survival;
            if(survival&&time>=nextReinforcement&&
                (at<Events.Length?Events[at].Time-time>2.5f:time<next)){
                int count=HordePressureRules.Request(time,NormalCap(time),game.Pool.ActiveEnemies,waiting.Count,game.Pool.PendingSummons);
                if(count>0){
                    nextReinforcement=time+HordePressureRules.ReinforcementDelay(time);
                    float angle=(time*83)%360+deck.Jitter(130);
                    for(int i=0;i<count;i++){
                        var kind=wave>0?deck.PickForWave(time,pressureTheme,pressureSlot++):deck.Pick(time);
                        Enqueue(kind,angle+i*137.5f,1,time);
                    }
                }
            }else if(!survival&&time>12&&time>=nextReinforcement&&waiting.Count==0&&game.Pool.ActiveEnemies<2&&
                at<Events.Length&&Events[at].Time-time>3f){
                nextReinforcement=time+6;
                Enqueue(deck.Pick(time),(time*83)%360+deck.Jitter(130),1,time);
            }
            if(at==Events.Length&&time>=next){
                wave++;next=time+HordePressureRules.LateWaveDelay(wave,game.RunMode);float angle=(wave*137.5f)%360;
                int count=HordePressureRules.LateWaveCount(wave,Cap(time),game.RunMode);
                var theme=deck.NextWaveTheme();pressureTheme=theme;pressureSlot=1;
                for(int i=0;i<count;i++)Enqueue(deck.PickForWave(time,theme,i),angle+i*137.5f+deck.Jitter(45),1,time);
                if(wave%5==0&&!game.Pool.ActiveBoss)SpawnBoss(wave%15==0?EnemyKind.TideLord:wave%10==0?EnemyKind.VeilBoss:EnemyKind.OracleBoss,angle+200);
            }
            Release(time);
        }
        // Bounded mission director; never enters the authored Survival boss timeline.
        void TickCampaign(float time){
            var run=game.Campaign;
            if(run.Phase==CampaignPhase.Complete||run.Phase==CampaignPhase.Failed)return;
            bool boss=run.Phase==CampaignPhase.BossReady;
            if(boss&&!campaignBossPending){campaignBossPending=true;waiting.Clear();expeditionNext=time+2;}
            if(boss&&!game.Pool.ActiveBoss&&run.Mission.Boss.HasValue)SpawnBoss(run.Mission.Boss.Value,70+run.Mission.Index*137.5f);
            int cap=boss?4:Mathf.Min(6+run.Mission.Act*2,WaveBudget.Cap(time));
            if(time>=expeditionNext&&waiting.Count==0&&game.Pool.ActiveEnemies<cap){
                expeditionNext=time+CampaignWideRules.WaveDelay(run.Mission.Act,time,game.Pool.ActiveEnemies,boss);
                var theme=run.Mission.Act==1?WaveTheme.Ritual:run.Mission.Act==2?WaveTheme.Siege:WaveTheme.Hunt;
                int count=Mathf.Min(cap-game.Pool.ActiveEnemies,boss?1:2+run.Mission.Act);
                for(int i=0;i<count;i++)Enqueue(deck.PickForWave(15+run.Mission.Act*32+time,theme,i),time*83+i*137.5f,1,time);
            }
            Release(time);
        }
        // Bounded act-specific horde director, independent of the legacy survival timeline.
        void TickExpedition(float time){
            var act=game.Expedition;if(act.Phase==ExpeditionPhase.Portal||act.Phase==ExpeditionPhase.Complete)return;
            if(expeditionAct!=act.Act){expeditionAct=act.Act;waiting.Clear();deck=new EncounterDeck(runSeed^(act.Act*131));elites=new EliteDeck(runSeed^0x454c4954^act.Act);nextRelease=time;expeditionNext=time+1;}
            if(act.Phase==ExpeditionPhase.Boss&&!game.Pool.ActiveBoss)SpawnBoss(act.Boss,70+act.Act*137.5f);
            int cap=act.Phase==ExpeditionPhase.Boss?4:Mathf.Min(6+act.Act*2,WaveBudget.Cap(time));
            if(time>=expeditionNext&&waiting.Count==0&&game.Pool.ActiveEnemies<cap){
                expeditionNext=time+(act.Phase==ExpeditionPhase.Boss?6:3.2f);
                var theme=act.Act==1?WaveTheme.Ritual:act.Act==2?WaveTheme.Siege:WaveTheme.Hunt;
                int count=Mathf.Min(cap-game.Pool.ActiveEnemies,act.Phase==ExpeditionPhase.Boss?1:2+act.Act);
                for(int i=0;i<count;i++)Enqueue(deck.PickForWave(15+act.Act*36+act.ActAge,theme,i),time*83+i*137.5f,1,time);
            }
            Release(time);
        }
        void Release(float time){
            if(waiting.Count>0&&game.Pool.CanReleaseNormal(time)&&time>=nextRelease&&game.Pool.ActiveEnemies+(game.RunMode==RunOptions.Survival?game.Pool.PendingSummons:0)<NormalCap(time)){
                var e=waiting.Dequeue();nextRelease=time+HordePressureRules.ReleaseInterval(time,game.RunMode);
                if(!TryPosition(e.Kind,e.Angle,out var position)){if(game.WideCampaignArena)waiting.Enqueue(e);return;}
                if(game.Pool.CanSpawnEnemy(e.Kind)&&game.Pool.SpawnEnemy(e.Kind,position,elites.Pick(e.Kind,time,game.Pool.ActiveElites,game.RunDifficulty))&&e.Kind==EnemyKind.TideWarden)game.Prologue.PlayCue(1);
            }
        }
        void Enqueue(EnemyKind kind,float angle,int count,float time){
            int limit=HordePressureRules.QueueLimit(Cap(time),game.RunMode);
            for(int i=0;i<count&&waiting.Count<limit;i++){
                float spread=(i-(count-1)*.5f)*14f+deck.Jitter(3.5f);
                waiting.Enqueue(new Pending(kind,angle+spread));
            }
        }
        void SpawnBoss(EnemyKind kind,float angle){if(!game.Pool.ActiveBoss&&TryPosition(kind,angle,out var p)&&game.Pool.SpawnEnemy(kind,p))game.Prologue.PlayCue(0);}
        bool TryPosition(EnemyKind kind,float angle,out Vector3 position)
        {
            float radius=kind==EnemyKind.Squid?21.5f:kind==EnemyKind.VeilBoss||kind==EnemyKind.OracleBoss?17f:kind==EnemyKind.Centipede?19f:kind==EnemyKind.Wraith||kind==EnemyKind.BellPriest?19.5f:22.3f;
            float y=kind==EnemyKind.Shatterling?.85f:kind==EnemyKind.AbyssKnight?1.25f:kind==EnemyKind.Spider?.55f:kind==EnemyKind.Maw?.8f:kind==EnemyKind.RiftMoth?2.9f:kind==EnemyKind.BellPriest?1.8f:kind==EnemyKind.Wraith?2.9f:kind==EnemyKind.Squid?2.3f:kind==EnemyKind.Centipede?-.4f:1.55f;
            if(game.WideCampaignArena){
                var player=game.Player.transform.position;
                if(CampaignWideRules.TrySpawn(Mathf.RoundToInt(angle/7.5f),player.x,player.z,(x,z)=>{
                    for(int i=0;i<game.Pool.ActiveEnemies;i++){var enemy=game.Pool.EnemyForTacticalMap(i);if(enemy){var ep=enemy.transform.position;float dx=ep.x-x,dz=ep.z-z;if(dx*dx+dz*dz<4)return false;}}return true;},out float sx,out float sz)){
                    position=new Vector3(sx,game.ArenaGround(sx,sz)+y,sz);return true;
                }
                position=Vector3.zero;return false;
            }
            Vector3 p=Vector3.zero;for(int attempt=0;attempt<6;attempt++){float a=(angle+deck.Jitter(3)+attempt*65)*Mathf.Deg2Rad;p=new Vector3(Mathf.Cos(a)*radius,y,Mathf.Sin(a)*radius);Vector3 diff=p-game.Player.transform.position;diff.y=0;if(diff.sqrMagnitude>=144)break;}position=p;return true;
        }
    }
}
