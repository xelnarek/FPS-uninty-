using System.Collections.Generic;
using UnityEngine;

namespace EmberArena
{
    public sealed class DaggerProjectile:MonoBehaviour
    {
        GameLoopManager game;GameObject mesh,tracer;Light glow;RetroAssets style;Renderer shardRenderer,tracerRenderer;Vector3 formScale;public Vector3 Direction {get;private set;}
        public bool VisibleTracer=>tracer&&tracer.activeInHierarchy&&tracer.transform.localScale.y>.06f&&shardRenderer.sharedMaterial==style.ProjectileCore;
        bool homing;float age,damage;public int PoolIndex {get;set;}=-1;
        readonly RaycastHit[] hits=new RaycastHit[24];
        public void Setup(GameLoopManager owner,RetroAssets assets)
        {game=owner;style=assets;mesh=assets.MeshObject(transform,"Shard",assets.Dagger,assets.Ember,Vector3.zero);mesh.transform.localRotation=Quaternion.Euler(90,0,0);shardRenderer=mesh.GetComponent<Renderer>();tracer=assets.MeshObject(transform,"Tapered unlit projectile streak",assets.Dagger,assets.ProjectileEmber,Vector3.zero);tracer.transform.localRotation=Quaternion.Euler(90,0,0);tracerRenderer=tracer.GetComponent<Renderer>();glow=RetroAssets.Glow(transform,new Color(1,.13f,.04f),3.2f,.9f);gameObject.SetActive(false);}
        public void Spawn(Vector3 p,Vector3 d,bool guided,float power,bool light,FocusMode form=FocusMode.Daggers)
        {transform.position=p;Direction=d.normalized;homing=guided;damage=power;age=0;glow.enabled=light&&!Application.isMobilePlatform;glow.color=guided?new Color(.72f,.2f,1):game.Rules.Level==4?new Color(.15f,.9f,1):game.Rules.Level==3?new Color(.68f,.24f,1):game.Rules.Level==2?new Color(1,.54f,.08f):new Color(1,.13f,.04f);
            shardRenderer.sharedMaterial=style.ProjectileCore;
            formScale=form==FocusMode.Lance?new Vector3(1.25f,2.4f,1.25f):form==FocusMode.Scythe?new Vector3(1.7f,1.05f,1.55f):Vector3.one*1.6f;
            Material tint=guided||game.Rules.Level==3?style.ProjectileViolet:game.Rules.Level==4?style.ProjectileCyan:game.Rules.Level==2?style.ProjectileAmber:style.ProjectileEmber;
            if(form==FocusMode.Lance)tint=style.ProjectileCyan;else if(form==FocusMode.Scythe)tint=style.ProjectileGreen;
            mesh.transform.localScale=formScale*.5f;tracerRenderer.sharedMaterial=tint;tracer.transform.localScale=new Vector3(.22f,.01f,.22f);tracer.transform.localPosition=Vector3.zero;
            transform.rotation=Quaternion.LookRotation(Direction);gameObject.SetActive(true);}
        public void Tick(float dt)
        {
            age+=dt;Vector3 p=transform.position;
            if(homing){EnemyBase e=game.Pool.NearestEnemy(p);if(e)Direction=Vector3.RotateTowards(Direction,(e.Aim-p).normalized,9*dt,0).normalized;}
            float distance=(homing?32f:46f)*dt;
            // Continuous swept collision. Ignore player/visuals; compare nearest relevant hit.
            int count=Physics.SphereCastNonAlloc(p,.065f,Direction,hits,distance,~0,QueryTriggerInteraction.Collide);
            float best=float.PositiveInfinity;EnemyHitbox chosen=null;bool floor=false;Vector3 where=p;
            for(int i=0;i<count;i++){
                var h=hits[i];var hit=h.collider;if(!hit)continue;
                var box=hit.GetComponent<EnemyHitbox>();bool arena=hit.gameObject==game.Arena;
                if((box&&box.Owner.Active)||arena){if(h.distance<best){best=h.distance;chosen=box;floor=arena;where=h.point;}}
            }
            if(chosen||floor){if(chosen)chosen.Owner.Hit(damage,chosen,where);else game.Pool.Sparks(where,1);game.Pool.ReturnDagger(this);return;}
            transform.position=p+Direction*distance;transform.rotation=Quaternion.LookRotation(Direction);
            float length=MobileDisplayRules.StreakLength(age,homing?32:46),t=Mathf.Clamp01(age*7),width=Mathf.Lerp(.04f,.12f,t);mesh.transform.localScale=formScale*Mathf.Lerp(.5f,1f,t);tracer.transform.localScale=new Vector3(width/.15f,Mathf.Max(.01f,length/.66f),width/.15f);tracer.transform.localPosition=Vector3.back*(length*.5f);
            if(age>2.8f||transform.position.y<-8||transform.position.sqrMagnitude>95*95)game.Pool.ReturnDagger(this);
        }
    }
    public sealed class SparkFX:MonoBehaviour
    {
        GameLoopManager game;Vector3 velocity;float left;public int PoolIndex {get;set;}=-1;
        public void Setup(GameLoopManager owner,RetroAssets assets){game=owner;assets.MeshObject(transform,"Spark",assets.Gem,assets.Amber,Vector3.zero).transform.localScale=Vector3.one*.20f;gameObject.SetActive(false);}
        public void Spawn(Vector3 p){transform.position=p;velocity=Random.insideUnitSphere*5+Vector3.up*1.6f;left=.34f+Random.value*.2f;transform.localScale=Vector3.one;gameObject.SetActive(true);}
        public void Tick(float dt){left-=dt;if(left<=0){game.Pool.ReturnSpark(this);return;}velocity.y-=12*dt;transform.position+=velocity*dt;transform.localScale=Vector3.one*Mathf.Clamp01(left*3);}
    }
    public sealed class ObjectPool:MonoBehaviour
    {
        GameLoopManager game;RetroAssets assets;
        readonly Stack<DaggerProjectile> freeDaggers=new Stack<DaggerProjectile>(320);
        readonly Stack<GemPickup> freeGems=new Stack<GemPickup>(160);
        readonly Stack<SparkFX> freeSparks=new Stack<SparkFX>(192);
        readonly Stack<EnemyBase>[] freeEnemies=new Stack<EnemyBase>[9];
        readonly List<DaggerProjectile> daggers=new List<DaggerProjectile>(320);
        readonly List<GemPickup> gems=new List<GemPickup>(160);
        readonly List<SparkFX> sparks=new List<SparkFX>(192);
        readonly List<EnemyBase> enemies=new List<EnemyBase>(224);
        readonly int[] capacities={8,24,24,6,16,24,24,3,3}; // normal-wave cap is 22; avoid prewarming unreachable skull populations
                int lightSerial;
        readonly struct SummonRequest { public readonly EnemyKind Kind;public readonly Vector3 Position;public readonly float Until;public SummonRequest(EnemyKind kind,Vector3 p,float until){Kind=kind;Position=p;Until=until;} }
        readonly Queue<SummonRequest> summons=new Queue<SummonRequest>(8);float lastRelease=-999;
        public int PendingSummons=>summons.Count;
        public bool CanReleaseNormal(float time)=>time-lastRelease>=.48f;
        public int ActiveEnemies=>enemies.Count;public int ActiveDaggers=>daggers.Count;public int VisibleDaggers{get{int n=0;foreach(var e in daggers)if(e.VisibleTracer)n++;return n;}}
        public EnemyBase ActiveBoss {get{for(int i=0;i<enemies.Count;i++)if(enemies[i].BossTitle!=null)return enemies[i];return null;}}
        public void Setup(GameLoopManager owner,RetroAssets a){game=owner;assets=a;}
        public void PrewarmAll()
        {
            // GameLoopManager.Start calls this after audio Init.
            for(int i=0;i<320;i++){var o=New("Pooled shard");var b=o.AddComponent<DaggerProjectile>();b.Setup(game,assets);freeDaggers.Push(b);}
            for(int i=0;i<160;i++){var o=New("Pooled gem");var b=o.AddComponent<GemPickup>();b.Setup(game,assets);freeGems.Push(b);}
            for(int i=0;i<192;i++){var o=New("Pooled spark");var b=o.AddComponent<SparkFX>();b.Setup(game,assets);freeSparks.Push(b);}
            for(int k=0;k<freeEnemies.Length;k++){
                freeEnemies[k]=new Stack<EnemyBase>(capacities[k]);
                for(int i=0;i<capacities[k];i++){
                    var o=New("Pooled enemy "+(EnemyKind)k);EnemyBase b;
                    switch((EnemyKind)k){case EnemyKind.Squid:b=o.AddComponent<SquidEnemy>();break;case EnemyKind.SkullI:case EnemyKind.SkullII:b=o.AddComponent<SkullEnemy>();break;case EnemyKind.Centipede:b=o.AddComponent<CentipedeEnemy>();break;case EnemyKind.VeilBoss:b=o.AddComponent<VeilBoss>();break;case EnemyKind.OracleBoss:b=o.AddComponent<OracleBoss>();break;case EnemyKind.Spider:case EnemyKind.Spiderling:b=o.AddComponent<SpiderEnemy>();break;default:b=o.AddComponent<SpiderEgg>();break;}
                    b.Setup(game,assets,(EnemyKind)k);freeEnemies[k].Push(b);
                }
            }
        }
        GameObject New(string name){var o=new GameObject(name);o.transform.SetParent(transform,false);return o;}
        public bool SpawnEnemy(EnemyKind kind,Vector3 p){var stack=freeEnemies[(int)kind];if(stack.Count==0)return false;var e=stack.Pop();e.PoolIndex=enemies.Count;enemies.Add(e);e.Spawn(p);lastRelease=game.GameTime;return true;}
        public bool TrySummon(EnemyKind kind,Vector3 position){if(enemies.Count+summons.Count>=WaveBudget.Cap(game.GameTime)||summons.Count>=6)return false;
            var gap=position-game.Player.transform.position;gap.y=0;if(gap.sqrMagnitude<16f)return false;summons.Enqueue(new SummonRequest(kind,position,game.GameTime+3f));return true;
        }
        public void ReturnEnemy(EnemyBase e){int i=e.PoolIndex;if(i<0)return;int last=enemies.Count-1;var tail=enemies[last];enemies[i]=tail;tail.PoolIndex=i;enemies.RemoveAt(last);freeEnemies[(int)e.Kind].Push(e);e.Despawn();}
        public void SpawnDagger(Vector3 p,Vector3 d,bool homing,float power,bool light,FocusMode form=FocusMode.Daggers)
        {
            if(freeDaggers.Count==0)return;
            var b=freeDaggers.Pop();b.PoolIndex=daggers.Count;daggers.Add(b);
            b.Spawn(p,d,homing,power,homing||(++lightSerial%5==0&&lightSerial>0),form);
        }
        public void ReturnDagger(DaggerProjectile b){int i=b.PoolIndex;if(i<0)return;int last=daggers.Count-1;var tail=daggers[last];daggers[i]=tail;tail.PoolIndex=i;daggers.RemoveAt(last);b.PoolIndex=-1;b.gameObject.SetActive(false);freeDaggers.Push(b);}
        public void SpawnGem(Vector3 p){if(freeGems.Count==0)return;var b=freeGems.Pop();b.PoolIndex=gems.Count;gems.Add(b);b.Spawn(p);}
        public void ReturnGem(GemPickup b){int i=b.PoolIndex;if(i<0)return;int last=gems.Count-1;var tail=gems[last];gems[i]=tail;tail.PoolIndex=i;gems.RemoveAt(last);b.PoolIndex=-1;b.gameObject.SetActive(false);freeGems.Push(b);}
        public void Sparks(Vector3 p,int count){for(int i=0;i<count&&freeSparks.Count>0;i++){var b=freeSparks.Pop();b.PoolIndex=sparks.Count;sparks.Add(b);b.Spawn(p);}}
        public void ReturnSpark(SparkFX b){int i=b.PoolIndex;if(i<0)return;int last=sparks.Count-1;var tail=sparks[last];sparks[i]=tail;tail.PoolIndex=i;sparks.RemoveAt(last);b.PoolIndex=-1;b.gameObject.SetActive(false);freeSparks.Push(b);}
        public EnemyBase NearestEnemy(Vector3 p){EnemyBase best=null;float d=float.PositiveInfinity;for(int i=0;i<enemies.Count;i++){var e=enemies[i];if(!e.Armed)continue;float n=(e.Aim-p).sqrMagnitude;if(n<d){best=e;d=n;}}return best;}
        public Vector3 Threats(Vector3 position,Vector3 forward,Vector3 right){
            Vector3 result=Vector3.zero;
            for(int i=0;i<enemies.Count;i++){var e=enemies[i];if(!e.Armed||e.Kind==EnemyKind.SpiderEgg)continue;
                Vector3 gap=e.Aim-position;gap.y=0;float sq=gap.sqrMagnitude;if(sq>64||sq<.0001f)continue;
                float dist=Mathf.Sqrt(sq);int sector=FocusRules.ThreatSector(Vector3.Dot(gap,right),Vector3.Dot(gap,forward),dist);
                if(sector>=0)result[sector]=Mathf.Max(result[sector],(8-dist)/8f);
            }return result;
        }
        public GemPickup NearestGem(Vector3 p){GemPickup best=null;float d=float.PositiveInfinity;for(int i=0;i<gems.Count;i++){var e=gems[i];float n=(e.transform.position-p).sqrMagnitude;if(n<d){best=e;d=n;}}return best;}
        public bool TryIncoming(Vector3 p,float radius,out Vector3 dir)
        {
            float best=radius*radius;dir=Vector3.zero;bool found=false;
            for(int i=0;i<daggers.Count;i++){var e=daggers[i];var gap=p-e.transform.position;float n=gap.sqrMagnitude;if(n<best&&Vector3.Dot(gap.normalized,e.Direction)>.55f){best=n;dir=e.Direction;found=true;}}return found;
        }
        public void RepelGems(Vector3 origin,Vector3 forward)
        {
            for(int i=0;i<gems.Count;i++){var g=gems[i];Vector3 diff=g.transform.position-origin;if(diff.sqrMagnitude<36&&Vector3.Dot(diff.normalized,forward)>.25f)g.Push(diff.normalized*10+Vector3.up*2.4f);}
        }
        public void Tick(float dt)
        {
            if(summons.Count>0&&CanReleaseNormal(game.GameTime)&&enemies.Count<WaveBudget.Cap(game.GameTime)){
                var request=summons.Dequeue();var gap=request.Position-game.Player.transform.position;gap.y=0;
                if(request.Until>=game.GameTime&&gap.sqrMagnitude>=16f)SpawnEnemy(request.Kind,request.Position);
            }
            for(int i=enemies.Count-1;i>=0&&game.Playing;i--)if(i<enemies.Count)enemies[i].Tick(dt);
            Physics.SyncTransforms();
            for(int i=daggers.Count-1;i>=0&&game.Playing;i--)if(i<daggers.Count)daggers[i].Tick(dt);
            for(int i=gems.Count-1;i>=0&&game.Playing;i--)if(i<gems.Count)gems[i].Tick(dt);
            for(int i=sparks.Count-1;i>=0;i--)sparks[i].Tick(dt);
        }
        public void StopEnemyAudio(){for(int i=0;i<enemies.Count;i++)enemies[i].StopLoop();}
        public void ResetAll(){while(enemies.Count>0)ReturnEnemy(enemies[enemies.Count-1]);while(daggers.Count>0)ReturnDagger(daggers[daggers.Count-1]);while(gems.Count>0)ReturnGem(gems[gems.Count-1]);while(sparks.Count>0)ReturnSpark(sparks[sparks.Count-1]);lightSerial=0;summons.Clear();lastRelease=-999;}
    }
}
