using System.Collections.Generic;
using UnityEngine;

namespace EmberArena
{
    // Bounded, paced encounter director. Scheduled waves are requests, never a burst of simultaneous spawns.
    public sealed class SpawnDirector
    {
        readonly GameLoopManager game;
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
            new SpawnEvent(28,EnemyKind.SkullII,290,2),new SpawnEvent(35,EnemyKind.SkullI,150,5),
            new SpawnEvent(40,EnemyKind.Spider,335),new SpawnEvent(46,EnemyKind.Squid,80),
            new SpawnEvent(52,EnemyKind.Centipede,240),new SpawnEvent(59,EnemyKind.SkullII,30,4),
            new SpawnEvent(66,EnemyKind.SkullI,190,6),new SpawnEvent(70,EnemyKind.VeilBoss,325),new SpawnEvent(76,EnemyKind.Spider,10,1),
            new SpawnEvent(82,EnemyKind.Squid,270),new SpawnEvent(90,EnemyKind.Centipede,160),
            new SpawnEvent(97,EnemyKind.SkullII,310,5),new SpawnEvent(103,EnemyKind.SkullI,60,7),
            new SpawnEvent(105,EnemyKind.OracleBoss,70),new SpawnEvent(113,EnemyKind.Spider,210,2),new SpawnEvent(119,EnemyKind.Squid,15),
            new SpawnEvent(125,EnemyKind.Centipede,340,1),new SpawnEvent(132,EnemyKind.SkullII,120,7)};
        readonly Queue<Pending> waiting=new Queue<Pending>(28);
        int at,wave;float next,nextRelease,nextReinforcement;bool pendingVeil;readonly BossDebutQueue oracle=new BossDebutQueue();
        public bool PendingOracle=>oracle.Pending;
        public int PendingCount=>waiting.Count;
        public int WaveNumber=>Mathf.Max(1,1+Mathf.FloorToInt(game.GameTime/30));
        public SpawnDirector(GameLoopManager owner){game=owner;Reset();}
        public void Reset(){at=wave=0;nextReinforcement=0;next=139;nextRelease=0;pendingVeil=false;waiting.Clear();oracle.Reset();}
        public void Tick(float time)
        {
            while(at<Events.Length&&time>=Events[at].Time){
                var e=Events[at++];
                if(e.Kind==EnemyKind.VeilBoss){if(game.Pool.ActiveBoss){if(game.Pool.ActiveBoss.Kind!=EnemyKind.VeilBoss)pendingVeil=true;}else SpawnBoss(e.Kind,e.Angle);continue;}
                if(e.Kind==EnemyKind.OracleBoss){if(oracle.Request(game.Pool.ActiveBoss!=null))SpawnBoss(e.Kind,e.Angle);continue;}
                Enqueue(e.Kind,e.Angle,e.Count,time);
            }
            if(pendingVeil&&!game.Pool.ActiveBoss){pendingVeil=false;SpawnBoss(EnemyKind.VeilBoss,325);}
            if(oracle.Release(game.Pool.ActiveBoss!=null))SpawnBoss(EnemyKind.OracleBoss,70);
            // Reinforce only a cleared arena between authored beats. Preserve
            // the common spawn distance, queue and release budget.
            if(time>12&&time>=nextReinforcement&&waiting.Count==0&&game.Pool.ActiveEnemies<2&&
                at<Events.Length&&Events[at].Time-time>3f){
                nextReinforcement=time+6;
                Enqueue(time>45?EnemyKind.SkullII:EnemyKind.SkullI,game.Random.Range(0f,360f),1,time);
            }
            if(at==Events.Length&&time>=next){
                wave++;next=time+Mathf.Max(7.5f,12-wave*.27f);float angle=game.Random.Range(0f,360f);
                Enqueue(EnemyKind.SkullI,angle,Mathf.Min(12,5+wave),time);Enqueue(EnemyKind.SkullII,angle+100,Mathf.Min(7,2+wave/2),time);
                if(wave%2==0||game.Random.Value<.24f)Enqueue(EnemyKind.Squid,angle+60,1,time);
                if(wave%3==0||game.Random.Value<.20f)Enqueue(EnemyKind.Centipede,angle+210,1,time);
                if(wave%4==0||game.Random.Value<.18f)Enqueue(EnemyKind.Spider,angle+90,1,time);
                if(wave%5==0&&!game.Pool.ActiveBoss)SpawnBoss(wave%10==0?EnemyKind.VeilBoss:EnemyKind.OracleBoss,angle+200);
            }
            if(waiting.Count>0&&game.Pool.CanReleaseNormal(time)&&WaveBudget.NormalReleaseAllowed(time,nextRelease,game.Pool.ActiveEnemies)){
                var e=waiting.Dequeue();nextRelease=time+WaveBudget.Interval(time);
                game.Pool.SpawnEnemy(e.Kind,Position(e.Kind,e.Angle));
            }
        }
        void Enqueue(EnemyKind kind,float angle,int count,float time){
            int limit=WaveBudget.QueueLimit(time);
            for(int i=0;i<count&&waiting.Count<limit;i++){
                float spread=(i-(count-1)*.5f)*14f+game.Random.Range(-3.5f,3.5f);
                waiting.Enqueue(new Pending(kind,angle+spread));
            }
        }
        void SpawnBoss(EnemyKind kind,float angle){if(!game.Pool.ActiveBoss)game.Pool.SpawnEnemy(kind,Position(kind,angle));}
        Vector3 Position(EnemyKind kind,float angle)
        {
            float radius=kind==EnemyKind.Squid?21.5f:kind==EnemyKind.VeilBoss||kind==EnemyKind.OracleBoss?17f:kind==EnemyKind.Centipede?19f:22.3f;
            float y=kind==EnemyKind.Spider?.55f:kind==EnemyKind.Squid?2.3f:kind==EnemyKind.Centipede?-.4f:1.55f;
            Vector3 p=Vector3.zero;for(int attempt=0;attempt<6;attempt++){float a=(angle+game.Random.Range(-3f,3f)+attempt*65)*Mathf.Deg2Rad;p=new Vector3(Mathf.Cos(a)*radius,y,Mathf.Sin(a)*radius);Vector3 diff=p-game.Player.transform.position;diff.y=0;if(diff.sqrMagnitude>=144)break;}return p;
        }
    }
}
