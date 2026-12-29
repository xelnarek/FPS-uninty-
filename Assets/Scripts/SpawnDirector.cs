using UnityEngine;

namespace EmberArena
{
    public sealed class SpawnDirector
    {
        readonly GameLoopManager game;
        readonly struct SpawnEvent
        {
            public readonly float Time;public readonly EnemyKind Kind;public readonly float Angle;public readonly int Count;
            public SpawnEvent(float t,EnemyKind k,float angle,int count=1){Time=t;Kind=k;Angle=angle;Count=count;}
        }
        static readonly SpawnEvent[] Events={
            new SpawnEvent(2,EnemyKind.Squid,25),new SpawnEvent(5,EnemyKind.SkullI,180,4),
            new SpawnEvent(12,EnemyKind.SkullI,105,6),new SpawnEvent(16,EnemyKind.Squid,205),
            new SpawnEvent(23,EnemyKind.SkullII,290,3),new SpawnEvent(30,EnemyKind.SkullI,150,8),
            new SpawnEvent(35,EnemyKind.Spider,335),new SpawnEvent(40,EnemyKind.Squid,80),
            new SpawnEvent(48,EnemyKind.Centipede,240),new SpawnEvent(54,EnemyKind.SkullII,30,7),
            new SpawnEvent(60,EnemyKind.SkullI,190,10),new SpawnEvent(63,EnemyKind.VeilBoss,325),new SpawnEvent(66,EnemyKind.Spider,10,2),
            new SpawnEvent(72,EnemyKind.Squid,270),new SpawnEvent(80,EnemyKind.Centipede,160),
            new SpawnEvent(86,EnemyKind.SkullII,310,9),new SpawnEvent(94,EnemyKind.SkullI,60,12),
            new SpawnEvent(100,EnemyKind.Spider,210,3),new SpawnEvent(105,EnemyKind.OracleBoss,70),new SpawnEvent(106,EnemyKind.Squid,15,2),
            new SpawnEvent(110,EnemyKind.Centipede,340,2),new SpawnEvent(118,EnemyKind.SkullII,120,14)};
        int at,wave;float next;readonly BossDebutQueue oracle=new BossDebutQueue();public bool PendingOracle=>oracle.Pending;
        public SpawnDirector(GameLoopManager owner){game=owner;Reset();}
        public void Reset(){at=wave=0;next=124;oracle.Reset();}
        public void Tick(float time)
        {
            while(at<Events.Length&&time>=Events[at].Time){var e=Events[at++];if(e.Kind==EnemyKind.OracleBoss&&!oracle.Request(game.Pool.ActiveBoss!=null))continue;Spawn(e.Kind,e.Angle,e.Count);}
            if(oracle.Release(game.Pool.ActiveBoss!=null))Spawn(EnemyKind.OracleBoss,70,1);
            if(at==Events.Length&&time>=next){wave++;next=time+Mathf.Max(5,11-wave*.18f);float angle=(wave*137.5f)%360;Spawn(EnemyKind.SkullI,angle,Mathf.Min(28,9+wave));Spawn(EnemyKind.SkullII,angle+140,Mathf.Min(14,3+wave/2));if(wave%2==0)Spawn(EnemyKind.Squid,angle+60,1);if(wave%3==0)Spawn(EnemyKind.Centipede,angle+270,1);if(wave%4==0)Spawn(EnemyKind.Spider,angle+90,2);if(wave%5==0&&!game.Pool.ActiveBoss)Spawn(wave%10==0?EnemyKind.VeilBoss:EnemyKind.OracleBoss,angle+200,1);}
        }
        void Spawn(EnemyKind kind,float angle,int count)
        {
            if((kind==EnemyKind.VeilBoss||kind==EnemyKind.OracleBoss)&&game.Pool.ActiveBoss)return;
            for(int i=0;i<count;i++){float a=(angle+i*(360f/Mathf.Max(1,count)))*Mathf.Deg2Rad;float r=kind==EnemyKind.Squid?21.5f:(kind==EnemyKind.VeilBoss||kind==EnemyKind.OracleBoss)?17f:kind==EnemyKind.Centipede?19f:22.3f;float y=kind==EnemyKind.Spider?.55f:kind==EnemyKind.Squid?2.3f:kind==EnemyKind.Centipede?-.4f:1.55f;game.Pool.SpawnEnemy(kind,new Vector3(Mathf.Cos(a)*r,y,Mathf.Sin(a)*r));}
        }
    }
}
