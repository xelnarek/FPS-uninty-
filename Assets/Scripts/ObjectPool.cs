using System.Collections.Generic;
using UnityEngine;

namespace EmberArena
{
    public sealed class DaggerProjectile:MonoBehaviour
    {
        GameLoopManager game;GameObject mesh,tracer;RetroAssets style;Renderer shardRenderer,tracerRenderer;MeshFilter tracerShape;Material expectedHead;Vector3 formScale;public Vector3 Direction {get;private set;}
        public bool VisibleTracer=>tracer&&tracer.activeInHierarchy&&tracer.transform.localScale.y>.06f&&expectedHead&&shardRenderer.sharedMaterial==expectedHead;
        EnemyBase pierced; FocusMode shotForm;DropWeaponKind dropWeapon;
        bool homing,scythe,lance,star,orb,evolved;public bool Spectral{get;set;}MeshFilter shape;float age,damage;public int PoolIndex {get;set;}=-1;
        // Cast buffers are shared by the sequential pool update. A dense swarm
        // retries with a larger buffer since NonAlloc does not sort contacts.
        static readonly RaycastHit[] hits=new RaycastHit[24],dense=new RaycastHit[384];
        static readonly Collider[] overlaps=new Collider[64],denseOverlaps=new Collider[1024];
        public void Setup(GameLoopManager owner,RetroAssets assets)
        {game=owner;style=assets;mesh=assets.MeshObject(transform,"Shard",assets.Dagger,assets.Ember,Vector3.zero);mesh.transform.localRotation=Quaternion.Euler(90,0,0);shape=mesh.GetComponent<MeshFilter>();shardRenderer=mesh.GetComponent<Renderer>();tracer=assets.MeshObject(transform,"Twisted wake",assets.Helix,assets.ProjectileEmber,Vector3.zero);tracer.transform.localRotation=Quaternion.Euler(90,0,0);tracerRenderer=tracer.GetComponent<Renderer>();tracerShape=tracer.GetComponent<MeshFilter>();shardRenderer.shadowCastingMode=tracerRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;gameObject.SetActive(false);}
        public void Spawn(Vector3 p,Vector3 d,bool guided,float power,bool light,FocusMode form=FocusMode.Daggers,bool ascended=false,DropWeaponKind variant=DropWeaponKind.None)
        {pierced=null;shotForm=form;dropWeapon=variant;evolved=ascended;transform.position=p;Direction=d.normalized;Spectral=false;homing=guided;scythe=form==FocusMode.Scythe;damage=power*game.Score.DamageScale*game.Profile.Power*game.Relics.MagicScale*game.ArenaEvents.MagicScale*(1+ClassMastery.DamageBonus(game.RunHero,form,game.Relics.Rank(ClassMastery.Gift(game.RunHero)))+ClassMastery.PermanentBonus(game.RunHero,form,game.Profile.HeroMasteryRank(game.RunHero)))*(game.Dash.Riposte>0?1.5f:1f);age=0;
            lance=form==FocusMode.Lance;star=form==FocusMode.EmberStar||variant==DropWeaponKind.SoulRipper;orb=form==FocusMode.StormOrb||variant==DropWeaponKind.GravityMaul;
            bool compact=Application.isMobilePlatform||game.Renderer.Quality<2;
            shape.sharedMesh=variant==DropWeaponKind.None?style.ProjectileArt.Model(form,compact):WeaponDropArt.ProjectileMesh(style,variant);
            tracerShape.sharedMesh=style.ProjectileArt.Trail(compact);
            mesh.transform.localRotation=variant!=DropWeaponKind.None?Quaternion.identity:scythe||orb?Quaternion.identity:Quaternion.Euler(90,0,0);
            expectedHead=variant==DropWeaponKind.None?style.ProjectileArt.Head(form,compact):WeaponDropArt.ProjectileMaterial(style,variant);
            shardRenderer.sharedMaterial=expectedHead;
            formScale=variant==DropWeaponKind.GravityMaul?Vector3.one*.92f:variant==DropWeaponKind.SoulRipper?Vector3.one*.84f:variant==DropWeaponKind.RiftRepeater?new Vector3(.82f,.82f,1.28f):orb?Vector3.one*.72f:star?Vector3.one*.19f:lance?new Vector3(1.52f,3.35f,1.52f):scythe?Vector3.one*1.14f:Vector3.one*1.72f;
            Material tint=variant!=DropWeaponKind.None?WeaponDropArt.ProjectileMaterial(style,variant):guided||game.Rules.Level==3?style.ProjectileViolet:game.Rules.Level==4?style.ProjectileCyan:game.Rules.Level==2?style.ProjectileAmber:style.ProjectileEmber;
            if(variant==DropWeaponKind.None){if(form==FocusMode.Lance)tint=style.ProjectileCyan;else if(form==FocusMode.Scythe)tint=style.ProjectileGreen;else if(star)tint=style.ProjectileAmber;else if(orb)tint=style.ProjectileViolet;}
            if(evolved)formScale*=1.14f;
            if(light)game.Pool.LightShot(this,tint,orb,evolved);
            mesh.transform.localScale=formScale*.5f;tracerRenderer.sharedMaterial=tint;tracer.transform.localScale=new Vector3(.22f,.01f,.22f);tracer.transform.localPosition=Vector3.zero;
            transform.rotation=Quaternion.LookRotation(Direction);gameObject.SetActive(true);}
        internal bool SmokeDropVariant(DropWeaponKind kind)=>game.SmokeMode&&dropWeapon==kind&&
            shape.sharedMesh==WeaponDropArt.ProjectileMesh(style,kind)&&shardRenderer.sharedMaterial==WeaponDropArt.ProjectileMaterial(style,kind);
        public void Tick(float dt)
        {
            age+=dt;Trace(dt);
        }
        void Trace(float dt){
            Vector3 p=transform.position;
            if(homing&&age>dt){EnemyBase e=game.Pool.NearestEnemy(p);if(e)Direction=Vector3.RotateTowards(Direction,(e.Aim-p).normalized,9*dt,0).normalized;}
            float speed=MobileAssistRules.ProjectileSpeed(shotForm,homing)*WeaponDropRules.ProjectileSpeedMultiplier(dropWeapon);
            float distance=speed*dt,radius=WeaponDropRules.Valid(dropWeapon)?WeaponDropRules.ProjectileRadius(dropWeapon):orb?.24f:star?.10f:scythe?.145f:lance?.092f:.065f;
            // A sphere cast alone ignores colliders containing its origin, including
            // an enemy already touching the hand. Sweep from the eye on first tick.
            Vector3 source=p;float extent=distance;
            if(age<=dt){
                float back=Mathf.Min(.65f,Vector3.Distance(p,game.Player.View.transform.position));
                source=p-Direction*back;extent+=back;
            }
            float best=float.PositiveInfinity;EnemyHitbox chosen=null;bool floor=false;Vector3 where=p;
            if(age<=dt){
                var candidates=overlaps;
                int n=Physics.OverlapSphereNonAlloc(source,radius,candidates,~0,QueryTriggerInteraction.Collide);
                // NonAlloc results are truncated when the buffer fills. Retry with
                // enough room for the hitboxes of a dense end-game encounter.
                if(n==candidates.Length){
                    candidates=denseOverlaps;
                    n=Physics.OverlapSphereNonAlloc(source,radius,candidates,~0,QueryTriggerInteraction.Collide);
                }
                for(int i=0;i<n;i++){
                    var candidate=candidates[i];
                    if(!candidate||!candidate.TryGetComponent<EnemyHitbox>(out var box)||!box.Owner.Active||box.Owner==pierced)continue;
                    float gap=(candidate.bounds.center-source).sqrMagnitude;
                    if(gap<best){best=gap;chosen=box;where=source;}
                }
            }
            if(chosen)best=0;
            else{
                var results=hits;
                int count=Physics.SphereCastNonAlloc(source,radius,Direction,results,extent,~0,QueryTriggerInteraction.Collide);
                if(count==hits.Length){
                    results=dense;
                    count=Physics.SphereCastNonAlloc(source,radius,Direction,results,extent,~0,QueryTriggerInteraction.Collide);
                }
                for(int i=0;i<count;i++){
                    var h=results[i];var hit=h.collider;if(!hit||h.distance>=best)continue;
                    bool arena=hit.gameObject==game.Arena;
                    hit.TryGetComponent<EnemyHitbox>(out var box);
                    if(!arena&&(!box||!box.Owner.Active||box.Owner==pierced))continue;
                    best=h.distance;chosen=box;floor=arena;where=h.point;
                }
            }
            if(scythe){
                // The initial eye-to-muzzle gap is traversed at t=0. Only
                // advance the hostile projectile for actual flight time.
                float barrel=extent-distance;
                bool cut=barrel>0&&game.Pool.CutBolt(source,Direction*Mathf.Min(barrel,best),0);
                if(!cut&&best>barrel){
                    float flight=Mathf.Min(distance,best-barrel);
                    cut=game.Pool.CutBolt(p,Direction*flight,flight/speed);
                }
                if(cut&&!Spectral&&game.Profile.activeCore==1)game.Relics.Prime();
            }
            if(!scythe){
                // Opposing spells meet before the first body/terrain impact. Friendly
                // salvos and the scythe's deliberate cutting mechanic remain unchanged.
                float barrel=extent-distance;
                bool stopped=barrel>0&&game.Pool.InterceptBolt(source,Direction*Mathf.Min(barrel,best),0,radius);
                if(!stopped&&best>barrel){
                    float flight=Mathf.Min(distance,best-barrel);
                    stopped=game.Pool.InterceptBolt(p,Direction*flight,flight/speed,radius);
                }
                if(stopped){
                    if(!Spectral&&game.Profile.activeCore==1)game.Relics.Prime();
                    game.Pool.ReturnDagger(this);return;
                }
            }
            // Only observe the segment before a real collision; illusions never stop or redirect a spell.
            if(!Spectral)game.Renderer.DispelPhantomsAlong(source,source+Direction*Mathf.Min(extent,best),radius);
            if(chosen||floor){
                EnemyBase direct=chosen?chosen.Owner:null;
                if(chosen){
                    int kills=game.Score.Kills;
                    bool through=lance&&pierced==null&&direct.BossTitle==null;
                    bool landed=direct.WeaponHit(shotForm,damage,chosen,where,dropWeapon);
                    if(landed&&dropWeapon==DropWeaponKind.SoulRipper&&!Spectral)
                        game.Pool.ChainImpact(where,direct,damage*.40f,WeaponDropRules.ChainJumps);
                    // Reuse the same projectile. No proc chains, bonus refunds or second blast.
                    if(landed&&!direct.Active&&!Spectral&&pierced==null&&game.Profile.activeCore==2){
                        var next=game.Pool.NearestEnemy(where);
                        if(next&&next!=direct){
                            var flight=next.Aim-where;
                            if(flight.sqrMagnitude>.001f&&flight.sqrMagnitude<=64f){
                                bool wasGuided=homing;pierced=direct;damage*=.55f;homing=false;
                                Direction=flight.normalized;transform.position=where;
                                tracerRenderer.sharedMaterial=style.ProjectileCyan;
                                game.Pool.Impact(where,style.ProjectileCyan,.64f);
                                if(game.Rules.RefundHoming(wasGuided&&game.Score.Kills>kills,game.Relics.Refunds))
                                    game.Audio.Play(Sfx.GemChime,where,.25f,1.4f);
                                return;
                            }
                        }
                    }
                    if(landed&&through){
                        // Re-sweep this frame once, excluding every collider of the first victim.
                        pierced=direct;damage*=.65f;
                        game.Pool.Impact(where,style.ProjectileCyan,.96f);
                        game.Pool.FormSparks(where,5,shotForm);Trace(dt);return;
                    }
                    if(game.Rules.RefundHoming(homing&&!Spectral&&game.Score.Kills>kills,game.Relics.Refunds))
                        game.Audio.Play(Sfx.GemChime,where,.25f,1.4f);
                }else{game.Pool.FormSparks(where,WeaponDropRules.Valid(dropWeapon)?4:1,shotForm);if(lance)game.Pool.Impact(where,style.ProjectileCyan,.64f);if(WeaponDropRules.Valid(dropWeapon))game.Pool.WeaponImpact(where,shotForm,false,false,dropWeapon);}
                if(orb){
                    float blastRadius=dropWeapon==DropWeaponKind.GravityMaul?WeaponDropRules.GravityRadius:EvolutionRules.OrbRadius(evolved);
                    Material blastTint=dropWeapon==DropWeaponKind.GravityMaul?style.WeaponGravityMaterial:style.ProjectileViolet;
                    game.Pool.Impact(where,blastTint,blastRadius);
                    game.Pool.FormSparks(where,dropWeapon==DropWeaponKind.GravityMaul?14:10,shotForm);game.Pool.OrbSplash(where,direct,damage*EvolutionRules.OrbSplash(evolved)*HeroRules.Splash(game.RunHero),blastRadius,dropWeapon);
                    if(dropWeapon==DropWeaponKind.GravityMaul)game.Pool.GravityPulse(where,direct,WeaponDropRules.GravityRadius,WeaponDropRules.GravityPull);
                }
                game.Pool.ReturnDagger(this);return;
            }
            transform.position=p+Direction*distance;transform.rotation=Quaternion.LookRotation(Direction);
            if(scythe)mesh.transform.localRotation=Quaternion.Euler(0,0,Mathf.Sin(age*14)*32);else if(star||orb)mesh.transform.localRotation=Quaternion.Euler(age*90,age*180,age*210);
            if(!game.Player.ReduceMotion)tracer.transform.localRotation=Quaternion.Euler(90,0,0)*Quaternion.AngleAxis(age*(lance?890:520),Vector3.up);
            float length=MobileDisplayRules.StreakLength(age,speed)*(orb?.72f:lance?1.55f:scythe?.56f:1),t=Mathf.Clamp01(age*7),width=Mathf.Lerp(.04f,.12f,t)*(scythe?1.18f:lance?.84f:star?1.10f:orb?.92f:1f);mesh.transform.localScale=formScale*Mathf.Lerp(.5f,1f,t);tracer.transform.localScale=new Vector3(width/.15f,Mathf.Max(.01f,length/.66f),width/.15f);tracer.transform.localPosition=Vector3.back*(length*.5f);
            if(age>2.8f||transform.position.y<-8||transform.position.sqrMagnitude>95*95)game.Pool.ReturnDagger(this);
        }
    }
    public sealed class SparkFX:MonoBehaviour
    {
        GameLoopManager game;RetroAssets style;Renderer shard;MeshFilter shardMesh;Vector3 velocity,spin;float left,lifetime,scale;bool debris,settled;public int PoolIndex {get;set;}=-1;
        public void Setup(GameLoopManager owner,RetroAssets assets){
            game=owner;style=assets;var mesh=assets.MeshObject(transform,"Spark",assets.Gem,assets.Amber,Vector3.zero);mesh.transform.localScale=Vector3.one*.20f;shard=mesh.GetComponent<Renderer>();shardMesh=mesh.GetComponent<MeshFilter>();shard.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;gameObject.SetActive(false);
        }
        public void Fracture(FocusMode mode,int index,int count,Vector3 forward){
            float a=index*2*Mathf.PI/count;
            Vector3 ring=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            switch(mode){
                case FocusMode.Lance:velocity=forward.normalized*8+ring*1.6f+Vector3.up*2;break;
                case FocusMode.Scythe:velocity=ring*7.7f+Vector3.up*.9f;break;
                case FocusMode.EmberStar:velocity=new Vector3(ring.x,ring.z,0)*6+Vector3.up*2;break;
                case FocusMode.StormOrb:transform.position+=ring*1.25f;velocity=-ring*4+Vector3.up*4.8f;break;
                default:velocity+=forward.normalized*2.6f;break;
            }
            if(debris)velocity=Vector3.ClampMagnitude(velocity,8f);
        }
        public void Spawn(Vector3 p,Material tint=null,bool death=false){
            debris=death;settled=false;
            transform.SetPositionAndRotation(p,Quaternion.identity);shard.sharedMaterial=tint?tint:style.Amber;
            shardMesh.sharedMesh=death?style.Dagger:style.Gem;shard.transform.localRotation=Quaternion.identity;
            shard.transform.localScale=death?new Vector3(.20f,.22f,.13f):Vector3.one*.20f;
            velocity=Random.insideUnitSphere*(death?6.7f:5f)+Vector3.up*(death?2.3f:1.6f);
            lifetime=left=death?(game.Player.ReduceMotion?.65f:.88f+Random.value*.28f):.34f+Random.value*.2f;
            scale=death?(.75f+Random.value*.52f):1;spin=death&&!game.Player.ReduceMotion?Random.insideUnitSphere*280:Vector3.zero;
            if(death&&game.Player.ReduceMotion)velocity*=.45f;
            transform.localScale=Vector3.one*scale;gameObject.SetActive(true);
        }
        public void Anatomy(Vector3 p,Material tint,int family,int index,int count,Vector3 direction,bool reduced){
            debris=true;settled=false;
            transform.SetPositionAndRotation(p,Quaternion.identity);shard.sharedMaterial=tint;
            shardMesh.sharedMesh=style.Nightmare.Fragment(family);
            shard.transform.localRotation=Quaternion.identity;
            shard.transform.localScale=family==2?new Vector3(.40f,.48f,.36f):new Vector3(.44f,.49f,.36f);
            float a=index*2*Mathf.PI/Mathf.Max(1,count),motion=reduced?.42f:1f;
            Vector3 side=Vector3.Cross(Vector3.up,direction);
            velocity=(direction*(2.5f+.35f*index)+side*Mathf.Cos(a)*2.8f+Vector3.up*(1.9f+Mathf.Sin(a)*1.3f))*motion;
            lifetime=left=.44f+.065f*(index%3);scale=.8f+.12f*(index%3);
            spin=reduced?Vector3.zero:new Vector3(110,-145+index*26,70);
            transform.localScale=Vector3.one*scale;gameObject.SetActive(true);
        }
        public void DeathAnatomy(int family){
            shardMesh.sharedMesh=style.Nightmare.Fragment(family);
            shard.transform.localScale=family==2?new Vector3(.43f,.52f,.39f):new Vector3(.47f,.54f,.38f);
        }
        public void Spell(Vector3 p,FocusMode form,Material tint,int index,int count){
            Spawn(p,tint);
            shardMesh.sharedMesh=style.ProjectileArt.Model(form,true);
            float size=form==FocusMode.EmberStar?.10f:form==FocusMode.StormOrb?.30f:form==FocusMode.Scythe?.26f:.24f;
            shard.transform.localScale=Vector3.one*size;
            float a=index*2*Mathf.PI/Mathf.Max(1,count),motion=game.Player.ReduceMotion?.50f:1f;
            var forward=p-game.Player.View.transform.position;forward.y=0;forward=forward.sqrMagnitude>.0001f?forward.normalized:Vector3.forward;
            var side=Vector3.Cross(Vector3.up,forward);
            Vector3 radial=side*Mathf.Cos(a)+Vector3.up*Mathf.Sin(a);
            // Each spell leaves a distinctive short scatter, still using the bounded
            // pool and existing random draws. No attack, damage or collision.
            switch(form){
                case FocusMode.Lance:velocity=(forward*5.8f+radial*1.6f)*motion;break;
                case FocusMode.Scythe:velocity=(side*Mathf.Cos(a)*4.6f+forward*Mathf.Sin(a)*2.5f+Vector3.up*.9f)*motion;break;
                case FocusMode.EmberStar:velocity=(radial*4.4f+forward*.9f)*motion;break;
                case FocusMode.StormOrb:velocity=(radial*2.7f-forward*.8f+Vector3.up*1.5f)*motion;break;
                default:velocity=(velocity*.48f+forward*2.2f)*motion;break;
            }
            if(form==FocusMode.Daggers||form==FocusMode.Lance)shard.transform.localRotation=Quaternion.FromToRotation(Vector3.up,velocity.sqrMagnitude>.0001f?velocity.normalized:Vector3.up);
            if(!game.Player.ReduceMotion)spin=radial*110;
        }
        public void Tick(float dt){
            left-=dt;if(left<=0){game.Pool.ReturnSpark(this);return;}
            if(debris&&!settled){
                velocity.y-=ImpactDebrisRules.Gravity*dt;
                var p=transform.position+velocity*dt;
                float floor=ImpactDebrisRules.Floor+game.VisualGround(p.x,p.z);
                if(p.y<floor){
                    p.y=floor;
                    velocity.y=ImpactDebrisRules.Rebound(velocity.y);
                    velocity.x*=ImpactDebrisRules.Friction;velocity.z*=ImpactDebrisRules.Friction;
                    spin*=.6f;
                    if(velocity.y==0){velocity=Vector3.zero;spin=Vector3.zero;settled=true;}
                }
                transform.position=p;
            }else if(!debris){velocity.y-=12*dt;transform.position+=velocity*dt;}
            transform.Rotate(spin*dt);
            transform.localScale=Vector3.one*(scale*Mathf.Clamp01(left/lifetime*1.6f));
        }
        internal bool SmokeBounce(){
            if(!game.SmokeMode||!debris)return false;
            transform.position=new Vector3(0,ImpactDebrisRules.Floor+.04f,0);velocity=new Vector3(1,-1,0);
            Tick(.05f);
            bool pass=Mathf.Abs(transform.position.y-ImpactDebrisRules.Floor)<.001f&&velocity.y>0&&velocity.x<1&&!settled;
            velocity=new Vector3(.1f,-.1f,0);Tick(.02f);
            pass&=settled&&velocity.sqrMagnitude==0f;
            Tick(.10f);return pass&&settled&&Mathf.Abs(transform.position.y-ImpactDebrisRules.Floor)<.001f;
        }
    }
    // A warning stays on the marked trajectory. The projectile cannot retarget
    // after the player reacts, and killing the caster during wind-up cancels it.
    sealed class RiftBolt
    {
        readonly Transform root,core,orbit,guide,nucleus;
        readonly MeshFilter coreMesh; readonly Renderer coreInk; readonly LineRenderer tail;
        readonly NightmareArt art;
        readonly LineRenderer[] lanes=new LineRenderer[2];
        readonly Vector3[] path=new Vector3[65];
        readonly GameLoopManager game;
        EnemyBase caster;
        Vector3 velocity;
        float age;
        const float Windup=1.05f;
        public bool Active=>root.gameObject.activeSelf;
        public bool Incoming=>Active&&age<Windup;
        public bool VerifyVisual(EnemyKind kind)=>Active&&coreMesh.sharedMesh==art.BoltMesh(art.BoltIndex(kind))&&coreInk.sharedMaterial==art.BoltMaterial(art.BoltIndex(kind));
        public Vector3 Position=>root.position;
        public RiftBolt(Transform parent,GameLoopManager owner,RetroAssets a){
            game=owner;art=a.Nightmare;
            root=new GameObject("Zwiastun / łza szczeliny").transform;root.SetParent(parent,false);
            core=a.MeshObject(root,"Gorejący rdzeń",a.Gem,a.ProjectileEmber,Vector3.zero).transform;
            orbit=a.MeshObject(root,"Pulsar",a.Ring,a.ProjectileAmber,Vector3.zero).transform;
            coreMesh=core.GetComponent<MeshFilter>();coreInk=core.GetComponent<Renderer>();
            nucleus=a.MeshObject(root,"Hostile ember nucleus",a.Gem,a.ProjectileEmber,Vector3.zero).transform;
            nucleus.localScale=Vector3.one*.68f;
            var trail=new GameObject("Hostile tapered wake");trail.transform.SetParent(root,false);
            tail=trail.AddComponent<LineRenderer>();tail.useWorldSpace=false;tail.positionCount=3;
            tail.SetPosition(0,Vector3.zero);tail.SetPosition(1,Vector3.back*.22f);tail.SetPosition(2,Vector3.back*.72f);
            tail.widthCurve=new AnimationCurve(new Keyframe(0,.15f),new Keyframe(.45f,.085f),new Keyframe(1,0));
            tail.sharedMaterial=a.ProjectileEmber;tail.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;tail.receiveShadows=false;tail.enabled=false;
            guide=new GameObject("Korytarz uderzenia").transform;guide.SetParent(parent,false);
            for(int i=0;i<lanes.Length;i++){
                var edge=new GameObject("Ślad");edge.transform.SetParent(guide,false);
                var line=lanes[i]=edge.AddComponent<LineRenderer>();
                line.sharedMaterial=a.ProjectileEmber;line.useWorldSpace=true;
                line.startWidth=line.endWidth=.045f;line.receiveShadows=false;
                line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Hide();
        }
        public void Cast(EnemyBase source,Vector3 target){
            caster=source;age=0;
            int visual=art.BoltIndex(source.Kind);coreMesh.sharedMesh=art.BoltMesh(visual);coreInk.sharedMaterial=art.BoltMaterial(visual);tail.enabled=false;
            Vector3 start=source.transform.position;
            target.y=game.ArenaGround(target.x,target.z)+1.1f;
            velocity=(target-start).normalized*10.8f;
            root.SetPositionAndRotation(start,Quaternion.LookRotation(velocity));
            root.gameObject.SetActive(true);
            var direction=target-start;direction.y=0;
            // The warning is locked to the cast, sampled once at most every half metre.
            int segments=game.WideCampaignArena?Mathf.Clamp(Mathf.CeilToInt(direction.magnitude*2),1,path.Length-1):1;
            var side=Vector3.Cross(Vector3.up,direction.normalized)*.39f;
            for(int i=0;i<lanes.Length;i++){
                var origin=start+(i==0?-side:side);
                lanes[i].positionCount=segments+1;
                for(int j=0;j<=segments;j++){
                    var point=origin+direction*(j/(float)segments);
                    point.y=game.VisualGround(point.x,point.z)+.075f;
                    path[j]=point;
                }
                lanes[i].SetPositions(path);
            }
            guide.gameObject.SetActive(true);
            core.localScale=Vector3.one*.5f;nucleus.localScale=Vector3.one*.46f;orbit.localScale=Vector3.one*.8f;
            game.Audio.Play(Sfx.SpawnBass,start,.68f,1.4f);
        }
        public void Cancel(EnemyBase source){if(caster==source&&Incoming)Hide();}
        public void Hide(){tail.enabled=false;root.gameObject.SetActive(false);guide.gameObject.SetActive(false);caster=null;}
        public bool Cut(Vector3 p,Vector3 sweep,float flight){
            if(!Active||Incoming)return false;
            Vector3 gap=p-root.position;
            sweep-=velocity*flight;
            if(!RiftRules.Intersects(gap.x,gap.y,gap.z,sweep.x,sweep.y,sweep.z,.64f))return false;
            game.Pool.Impact(Position,game.Assets.ProjectileGreen,.92f);game.Pool.Sparks(Position,10);game.Pool.SpawnGem(Position);
            game.Audio.Play(Sfx.EnemyDeflect,Position,.7f,1.35f);Hide();return true;
        }
        const float CoreRadius=.29f;
        public bool InterceptTime(Vector3 p,Vector3 sweep,float flight,float radius,out float fraction){
            fraction=0;if(!Active||Incoming)return false;
            Vector3 gap=p-Position,relative=sweep-velocity*flight;
            return BodyCollisionRules.ProjectileHit(gap.x,gap.y,gap.z,relative.x,relative.y,relative.z,CoreRadius+radius,out fraction);
        }
        public void Intercept(float flightTime){
            var where=Position+velocity*Mathf.Max(0,flightTime);
            game.Pool.Impact(where,game.Assets.ProjectileCyan,.64f);game.Pool.Sparks(where,4);
            game.Audio.Play(Sfx.EnemyDeflect,where,.42f,1.3f,true);Hide();
        }
        public void Tick(float dt){
            float prior=age,frame=dt;age+=dt;
            bool reduced=game.Player.ReduceMotion;
            orbit.localRotation=Quaternion.AngleAxis(reduced?0:age*210,Vector3.forward)*Quaternion.Euler(90,0,0);
            core.localRotation=Quaternion.Euler(0,0,reduced?0:-age*245);
            if(age<Windup){
                float charge=age/Windup;
                core.localScale=Vector3.one*(.5f+.5f*charge);
                nucleus.localScale=Vector3.one*(.46f+.22f*charge);
                orbit.localScale=Vector3.one*(1.12f-.70f*charge);
                return;
            }
            if(prior<Windup){
                guide.gameObject.SetActive(false);caster=null;core.localScale=Vector3.one;nucleus.localScale=Vector3.one*.68f;orbit.localScale=Vector3.one*.42f;
                game.Audio.Play(Sfx.SprayShot,Position,.65f,.62f);dt=age-Windup;
            }
            tail.enabled=!reduced;
            var delta=velocity*dt;
            bool groundHit=game.WideTerrainStops(Position,delta,out float groundFraction);if(groundHit){delta*=groundFraction;dt*=groundFraction;}
            var playerTravel=game.Player.FrameDisplacement*(frame>0?dt/frame:0);
            var playerStart=game.Player.transform.position-playerTravel;var relative=playerTravel-delta;var boltStart=Position;
            if(BodyCollisionRules.PlayerOverlap(playerStart.x,playerStart.y,playerStart.z,boltStart.x,boltStart.y,boltStart.z,CoreRadius)||
                BodyCollisionRules.SweepPlayer(playerStart.x,playerStart.y,playerStart.z,relative.x,relative.y,relative.z,boltStart.x,boltStart.y,boltStart.z,CoreRadius,out _,out _,out _,out _)){
                game.EnemyContact(Position);Hide();return;
            }
            root.position+=delta;
            if(groundHit)game.Pool.HostileImpact(Position);
            if(groundHit||age>6||Position.y<game.ArenaGround(Position.x,Position.z)||Position.sqrMagnitude>(game.ActiveArenaRadius+3)*(game.ActiveArenaRadius+3))Hide();
        }
    }

    public sealed class ObjectPool:MonoBehaviour
    {
        GameLoopManager game;RetroAssets assets;
        // Ring and star share a lifetime and never create lights or colliders.
        sealed class Flash
        {
            public Transform root,ring,star;
            public Renderer ink,starInk;
            public float remaining,size,hold;
            public Vector3 shape;
        }
        readonly Flash[] flashes=new Flash[18];
        public int DeathBurstCount{get;private set;}
        int flashIndex;
        GameObject skillSigil;Transform skillRing;readonly Transform[] skillMarks=new Transform[8];float skillLeft;int skillHero;
        Transform bellRing;float bellRingLeft;Material bellWave;static readonly int BellWaveAge=Shader.PropertyToID("_PulseAge"),BellWaveReduced=Shader.PropertyToID("_ReducedMotion");Light impactLight;readonly Transform[] expeditionPortals=new Transform[3];
        float impactLightLeft,impactLightStart;
        Material boneDebris,rustDebris,voidDebris,bloodDebris;
        float anatomicalAt;
        public void Impact(Vector3 where,Material tint,float size,bool hit=false,bool dark=false,FocusMode? form=null){
            if(hit&&!dark)game.Renderer.LensPulse(where,tint,size*1.35f,true);
            var fx=flashes[flashIndex++%flashes.Length];
            fx.remaining=.19f;fx.hold=hit?ImpactDebrisRules.HoldSeconds(size>.62f,game.Player.ReduceMotion):0;fx.size=size*(game.Player.ReduceMotion?.58f:1f);
            var toward=where-game.Player.View.transform.position;
            fx.root.SetPositionAndRotation(where-(toward.normalized*.14f),toward.sqrMagnitude>.0001f?Quaternion.LookRotation(toward):Quaternion.identity);
            fx.ink.sharedMaterial=tint;fx.starInk.sharedMaterial=dark?tint:assets.ProjectileCore;
            fx.shape=form==FocusMode.Lance?new Vector3(.42f,1.8f,1):
                form==FocusMode.Scythe?new Vector3(1.75f,.45f,1):Vector3.one;
            fx.star.localRotation=Quaternion.identity;
            fx.star.localScale=fx.shape*Mathf.Min(fx.size,1.35f);
            fx.ring.localScale=Vector3.one*(fx.size*.12f);
            fx.root.gameObject.SetActive(true);
            if(!dark&&impactLight&&ImpactLightRules.Enabled(game.Renderer.Quality,game.Player.ReduceMotion,size)){
                var color=tint&&tint.HasProperty("_BaseColor")?tint.GetColor("_BaseColor"):tint&&tint.HasProperty("_Color")?tint.GetColor("_Color"):Color.white;
                impactLight.transform.position=where;
                impactLight.color=color;
                impactLight.range=ImpactLightRules.Range(size);
                impactLightStart=ImpactLightRules.Intensity(Application.isMobilePlatform);
                impactLight.intensity=impactLightStart;
                impactLightLeft=ImpactLightRules.Duration;
                impactLight.enabled=true;
            }
        }
        Material SkillTint(int hero)=>hero==0?assets.ProjectileCore:hero==1?assets.ProjectileViolet:hero==2?assets.ProjectileEmber:hero==3?assets.ProjectileCyan:hero==4?assets.ProjectileGreen:hero==5?assets.ProjectileViolet:assets.ProjectileAmber;
        public void ClassSigil(Vector3 pos,int hero){
            if(!skillSigil)return;
            int count=ClassPower.VisualMarks(hero);if(count==0)return;
            skillHero=hero;skillLeft=1.35f;skillSigil.transform.position=new Vector3(pos.x,.16f,pos.z);
            skillSigil.transform.rotation=Quaternion.identity;skillSigil.transform.localScale=Vector3.one;
            Material tint=SkillTint(hero);
            skillRing.GetComponent<Renderer>().sharedMaterial=tint;
            float radius=ClassPower.VisualRadius(hero);
            skillRing.localScale=Vector3.one*radius;
            for(int i=0;i<skillMarks.Length;i++){
                var m=skillMarks[i];m.gameObject.SetActive(i<count);if(i>=count)continue;
                float angle=i*360f/count+(hero%2==0?0:30);
                m.localPosition=Quaternion.Euler(0,angle,0)*Vector3.forward*radius*.82f;
                m.localRotation=Quaternion.Euler(-90,angle,0);m.localScale=Vector3.one*.25f;
                m.GetComponent<Renderer>().sharedMaterial=tint;
            }
            skillSigil.SetActive(true);
        }
        public bool VerifySmokeClassSigil(int hero){
            if(!game.SmokeMode||!skillSigil||!skillSigil.activeSelf||skillHero!=hero)return false;
            int count=0;foreach(var m in skillMarks)if(m.gameObject.activeSelf)count++;
            return count==ClassPower.VisualMarks(hero)&&skillSigil.GetComponentsInChildren<Collider>(true).Length==0&&skillSigil.GetComponentsInChildren<Light>(true).Length==0;
        }
        void AnimateImpacts(float dt){
            if(bellRing&&bellRing.gameObject.activeSelf){
                bellRingLeft-=dt;if(bellRingLeft<=0)bellRing.gameObject.SetActive(false);
                else{
                    bool reduced=game.Player.ReduceMotion;
                    bellRing.localScale=Vector3.one*(reduced?CombatBellRules.Radius:Mathf.Lerp(1f,CombatBellRules.Radius,1-Mathf.Pow(bellRingLeft/CombatBellRules.FeedbackSeconds,2)));
                    if(bellWave){bellWave.SetFloat(BellWaveAge,1-bellRingLeft/CombatBellRules.FeedbackSeconds);bellWave.SetFloat(BellWaveReduced,reduced?1:0);}
                }
            }
            if(skillSigil&&skillSigil.activeSelf){
                skillLeft-=dt;
                if(skillLeft<=0)skillSigil.SetActive(false);
                else if(!game.Player.ReduceMotion){float t=1-skillLeft/1.35f;skillSigil.transform.localScale=Vector3.one*(1+t*.18f);}
            }
            if(impactLight&&impactLight.enabled){
                impactLightLeft-=dt;
                if(impactLightLeft<=0||game.Player.ReduceMotion||game.Renderer.Quality<2)impactLight.enabled=false;
                else impactLight.intensity=impactLightStart*Mathf.Clamp01(impactLightLeft/ImpactLightRules.Duration);
            }
            foreach(var fx in flashes){
                if(fx.remaining<=0)continue;
                float held=game.Player.ReduceMotion?0:Mathf.Min(fx.hold,dt);
                fx.hold-=held;fx.remaining-=dt-held;
                if(fx.remaining<=0){fx.root.gameObject.SetActive(false);continue;}
                float t=fx.remaining/.19f;
                fx.ring.localScale=Vector3.one*(fx.size*(.12f+.64f*(1-t*t)));
                fx.star.localScale=fx.shape*(Mathf.Min(fx.size,1.35f)*t*t);
                fx.star.localRotation=game.Player.ReduceMotion?Quaternion.identity:Quaternion.Euler(0,0,25*t);
            }
        }
        public bool VerifySmokeImpactLight(){
            if(!game.SmokeMode||!impactLight)return false;
            int quality=game.Renderer.QualityChoice;bool reduced=game.Player.ReduceMotion;
            game.Renderer.SetQuality(2);game.Player.SetReduceMotion(false);
            var position=game.Player.View.transform.position+game.Player.View.transform.forward*3;
            Impact(position,assets.ProjectileCyan,1.1f);
            bool pass=assets.ProjectileArt.Verified&&impactLight.enabled&&impactLight.range>=2.5f&&impactLight.range<=6f&&impactLight.color.b>.8f&&impactLight.shadows==UnityEngine.LightShadows.None;
            if(!Application.isMobilePlatform&&freeDaggers.Count>=4){
                SyncFlightLights(FlightBudget);
                int before=daggers.Count;
                for(int i=0;i<4;i++)SpawnDagger(position,Vector3.forward,false,1f,true,FocusMode.Lance);
                int active=0;
                foreach(var lamp in flightLights)if(lamp&&lamp.enabled)active++;
                pass&=active==2;
                game.Player.SetReduceMotion(true);SyncFlightLights(FlightBudget);
                foreach(var lamp in flightLights)pass&=lamp&&!lamp.enabled;
                game.Player.SetReduceMotion(false);
                while(daggers.Count>before)ReturnDagger(daggers[daggers.Count-1]);
            }
            float start=impactLight.intensity;AnimateImpacts(.08f);pass&=impactLight.enabled&&impactLight.intensity<start;
            AnimateImpacts(.2f);pass&=!impactLight.enabled;
            game.Player.SetReduceMotion(true);Impact(position,assets.ProjectileAmber,1.1f);pass&=!impactLight.enabled;
            game.Player.SetReduceMotion(false);game.Renderer.SetQuality(0);Impact(position,assets.ProjectileAmber,1.1f);pass&=!impactLight.enabled;
            game.Player.SetReduceMotion(false);game.Renderer.SetQuality(2);
            Impact(position,assets.ProjectileAmber,1.04f,true);
            var held=flashes[(flashIndex-1)%flashes.Length];
            AnimateImpacts(.02f);pass&=held.remaining>=.189f&&held.hold>0;
            AnimateImpacts(.08f);pass&=held.remaining<.14f;
            AnimateImpacts(.2f);Impact(position,voidDebris,.66f,false,true);
            pass&=!impactLight.enabled&&flashes[(flashIndex-1)%flashes.Length].starInk.sharedMaterial==voidDebris;
            if(freeSparks.Count>0){
                var shard=freeSparks.Pop();shard.PoolIndex=sparks.Count;sparks.Add(shard);shard.Spawn(position,boneDebris,true);
                pass&=shard.SmokeBounce();ReturnSpark(shard);
            }else pass=false;
            game.Player.SetReduceMotion(reduced);game.Renderer.SetQuality(quality);return pass;
        }
        readonly RiftBolt[] bolts=new RiftBolt[4];
        float nextBolt;
        public bool VerifySmokeHostileArt(EnemyKind kind){if(!game.SmokeMode)return false;foreach(var b in bolts)if(b.VerifyVisual(kind))return true;return false;}
        public bool VerifySmokeNightmareArt(){
            if(!game.SmokeMode||!assets.Nightmare.Verified)return false;
            foreach(var stack in freeEnemies)foreach(var e in stack)if(!assets.Nightmare.VerifyBody(e))return false;
            foreach(var e in enemies)if(!assets.Nightmare.VerifyBody(e))return false;
            return true;
        }
        public int ActiveRiftBolts{get{int n=0;foreach(var b in bolts)if(b!=null&&b.Active)n++;return n;}}
        public bool CastBolt(EnemyBase source){
            var target=game.Player.transform.position;
            var gap=target-source.transform.position;gap.y=0;
            if(game.GameTime<nextBolt||gap.sqrMagnitude<36||gap.sqrMagnitude>32*32)return false;
            foreach(var bolt in bolts)if(!bolt.Active){
                bolt.Cast(source,target);nextBolt=game.GameTime+2.6f;return true;
            }
            return false;
        }
        public bool InterceptBolt(Vector3 p,Vector3 sweep,float flight,float radius){
            RiftBolt chosen=null;float first=2;
            foreach(var bolt in bolts)if(bolt.InterceptTime(p,sweep,flight,radius,out float at)&&at<first){chosen=bolt;first=at;}
            if(chosen==null)return false;
            chosen.Intercept(flight*first);return true;
        }
        public bool CutBolt(Vector3 p,Vector3 sweep,float flight){
            foreach(var bolt in bolts)if(bolt.Cut(p,sweep,flight))return true;
            return false;
        }
        public Vector3 IncomingDirection(Vector3 player){
            foreach(var bolt in bolts)if(bolt.Incoming)return bolt.Position-player;
            foreach(var e in enemies)if(e.WindingUp)return e.transform.position-player;
            return Vector3.zero;
        }
        readonly Stack<DaggerProjectile> freeDaggers=new Stack<DaggerProjectile>(320);
        readonly Stack<GemPickup> freeGems=new Stack<GemPickup>(160);
        readonly Stack<SparkFX> freeSparks=new Stack<SparkFX>(192);
        readonly Stack<EnemyBase>[] freeEnemies=new Stack<EnemyBase>[System.Enum.GetValues(typeof(EnemyKind)).Length];
        readonly List<DaggerProjectile> daggers=new List<DaggerProjectile>(320);
        readonly List<GemPickup> gems=new List<GemPickup>(160);
        readonly List<SparkFX> sparks=new List<SparkFX>(192);
        readonly List<EnemyBase> enemies=new List<EnemyBase>(224);
        readonly EnemyBase[] chainVisited=new EnemyBase[4];
        readonly int[] capacities={8,24,24,6,16,24,24,3,3,8,7,9,7,8,5,4,1,1,4,5,CovenantEnemyRules.StitcherCapacity,CovenantEnemyRules.FissionCapacity}; // fixed per-type prewarm; larger survival hordes are mixed, never allocate new actors during a run
        readonly Light[] flightLights=new Light[ImpactLightRules.MaxFlying];
        readonly DaggerProjectile[] lightOwners=new DaggerProjectile[ImpactLightRules.MaxFlying];
        int nextLight;
        Light gemLight;
        // The emissive meshes remain visible everywhere. Only the closest nearby gem casts light.
        void SyncGemLight(){
            if(!gemLight)return;
            Vector3 eye=game.Player.View.transform.position,nearest=Vector3.zero;
            float best=144f;
            if(game.Renderer.Quality>=2&&!game.Player.ReduceMotion){
                foreach(var gem in gems){
                    Vector3 p=gem.transform.position;
                    float gap=(p-eye).sqrMagnitude;
                    if(gap<best){nearest=p;best=gap;}
                }
            }
            gemLight.enabled=best<144f;
            if(gemLight.enabled){
                gemLight.transform.position=nearest;
                gemLight.intensity=.85f*Mathf.Clamp01((144f-best)/44f);
            }
        }
        int FlightBudget=>ImpactLightRules.FlyingBudget(game.Renderer.QualityChoice,Application.isMobilePlatform,game.Player.ReduceMotion);
        internal void LightShot(DaggerProjectile shot,Material tint,bool orb,bool evolved){
            int budget=FlightBudget;
            if(budget==0)return;
            int slot=nextLight%budget;
            for(int i=0;i<budget;i++)if(!lightOwners[i]){slot=i;break;}
            nextLight=(slot+1)%budget;
            var lamp=flightLights[slot];
            var color=tint.HasProperty("_BaseColor")?tint.GetColor("_BaseColor"):tint.HasProperty("_Color")?tint.GetColor("_Color"):Color.white;
            lamp.color=evolved?Color.Lerp(color,new Color(1,.85f,.42f),.4f):color;
            lamp.range=orb?4.6f:3.2f;lamp.intensity=orb?1.32f:.9f;
            lamp.transform.position=shot.transform.position;lamp.enabled=true;lightOwners[slot]=shot;
        }
        void SyncFlightLights(int budget){
            for(int i=0;i<flightLights.Length;i++){
                if(!lightOwners[i])continue;
                if(i>=budget){flightLights[i].enabled=false;lightOwners[i]=null;}
                else flightLights[i].transform.position=lightOwners[i].transform.position;
            }
        }
        readonly struct SummonRequest { public readonly EnemyKind Kind;public readonly Vector3 Position;public readonly float Until;public SummonRequest(EnemyKind kind,Vector3 p,float until){Kind=kind;Position=p;Until=until;} }
        readonly Queue<SummonRequest> summons=new Queue<SummonRequest>(8);float lastRelease=-999;
        public int PendingSummons=>summons.Count;
        public bool CanReleaseNormal(float time)=>time-lastRelease>=.48f;
        // A read-only view over the active pool, not another tracking list.
        public EnemyBase EnemyForTacticalMap(int index)=>(uint)index<(uint)enemies.Count?enemies[index]:null;
        public bool TryTacticalPortal(int index,out Vector3 position){
            position=Vector3.zero;if(!game.Expedition.Enabled||game.Expedition.Phase!=ExpeditionPhase.Portal||(uint)index>=expeditionPortals.Length)return false;
            var portal=expeditionPortals[index];if(!portal||!portal.gameObject.activeSelf)return false;position=portal.position;return true;
        }
        public int ActiveEnemies=>enemies.Count;public int ActiveGems=>gems.Count;public int ActiveDaggers=>daggers.Count;
        public int FreeDaggerCount=>freeDaggers.Count;
        public bool VerifySmokeDropProjectiles(DropWeaponKind kind,int expected){if(!game.SmokeMode||daggers.Count!=expected)return false;foreach(var shot in daggers)if(!shot.SmokeDropVariant(kind))return false;return true;}
        public bool CanSpawnDaggers(int count)=>count>=0&&freeDaggers.Count>=count;
        public bool CanSpawnGems(int count)=>count>=0&&freeGems.Count>=count;public int VisibleDaggers{get{int n=0;foreach(var e in daggers)if(e.VisibleTracer)n++;return n;}}
        public int ActiveElites{get{int n=0;for(int i=0;i<enemies.Count;i++)if(enemies[i].Mutation!=EliteAffix.None)n++;return n;}}
        public EnemyBase ActiveBoss {get{for(int i=0;i<enemies.Count;i++)if(enemies[i].BossTitle!=null)return enemies[i];return null;}}
        public void Setup(GameLoopManager owner,RetroAssets a){game=owner;assets=a;}
        public void PrewarmAll()
        {
            skillSigil=New("Class skill sigil");
            skillRing=assets.MeshObject(skillSigil.transform,"Ritual seal",assets.Ring,assets.ProjectileAmber,Vector3.zero).transform;
            skillRing.localRotation=Quaternion.Euler(-90,0,0);
            for(int i=0;i<skillMarks.Length;i++)skillMarks[i]=assets.MeshObject(skillSigil.transform,"Class rune "+i,assets.ImpactStar,assets.ProjectileAmber,Vector3.zero).transform;
            skillSigil.SetActive(false);
            var bellShader=Resources.Load<Shader>("BellWave");
            if(bellShader&&bellShader.isSupported)bellWave=assets.Own(new Material(bellShader){name="Combat bell / ground wave"});
            bellRing=assets.MeshObject(transform,"Combat bell resonance",assets.Ring,bellWave?bellWave:assets.ProjectileAmber,Vector3.zero).transform;
            // Annulus is authored in XZ; identity keeps the telegraph on the floor.
            bellRing.localRotation=Quaternion.identity;bellRing.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;bellRing.gameObject.SetActive(false);
            for(int i=0;i<expeditionPortals.Length;i++){
                var portal=New("Expedition portal "+i).transform;expeditionPortals[i]=portal;
                var material=i==1?assets.ProjectileAmber:assets.ProjectileCyan;
                var vertical=assets.MeshObject(portal,"Threshold",assets.Ring,material,new Vector3(0,1.65f,0)).transform;vertical.localScale=Vector3.one*1.65f;
                var ground=assets.MeshObject(portal,"Floor seal",assets.Ring,material,new Vector3(0,.14f,0)).transform;ground.localRotation=Quaternion.Euler(-90,0,0);ground.localScale=Vector3.one*1.45f;
                var eye=assets.MeshObject(portal,"Portal sigil",assets.ImpactStar,material,new Vector3(0,1.65f,0)).transform;eye.localScale=Vector3.one*.46f;
                portal.gameObject.SetActive(false);
            }
            if(!Application.isMobilePlatform)for(int i=0;i<flightLights.Length;i++){
                flightLights[i]=RetroAssets.Glow(New("Spell light").transform,Color.white,3.2f,0f);
                flightLights[i].enabled=false;
            }
            if(!Application.isMobilePlatform){
                gemLight=RetroAssets.Glow(New("Nearest gem").transform,new Color(1,.03f,.025f),2.6f,.85f);
                gemLight.enabled=false;
            }
            impactLight=RetroAssets.Glow(New("Combat impact light").transform,Color.white,3f,0f);
            impactLight.enabled=false;
            boneDebris=assets.Surface(new Color(.65f,.52f,.37f),Color.black);
            rustDebris=assets.Surface(new Color(.33f,.125f,.065f),Color.black);
            voidDebris=assets.Surface(new Color(.18f,.035f,.055f),Color.black);
            bloodDebris=assets.Surface(new Color(.43f,.026f,.055f),Color.black);ArenaMaterialPipeline.SetSmoothness(bloodDebris,.46f);
            for(int i=0;i<flashes.Length;i++){
                var fx=flashes[i]=new Flash{root=New("Powidok zaklęcia").transform};
                fx.star=assets.MeshObject(fx.root,"Odpryski",assets.ImpactStar,assets.ProjectileCore,Vector3.zero).transform;
                fx.ring=assets.MeshObject(fx.root,"Fala",assets.Ring,assets.ProjectileAmber,Vector3.zero).transform;
                fx.ring.localRotation=Quaternion.Euler(-90,0,0);
                fx.ink=fx.ring.GetComponent<Renderer>();fx.starInk=fx.star.GetComponent<Renderer>();
                fx.ink.shadowCastingMode=fx.star.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                fx.root.gameObject.SetActive(false);
            }
            for(int i=0;i<bolts.Length;i++)bolts[i]=new RiftBolt(transform,game,assets);
            // GameLoopManager.Start calls this after audio Init.
            for(int i=0;i<320;i++){var o=New("Pooled shard");var b=o.AddComponent<DaggerProjectile>();b.Setup(game,assets);freeDaggers.Push(b);}
            for(int i=0;i<160;i++){var o=New("Pooled gem");var b=o.AddComponent<GemPickup>();b.Setup(game,assets);freeGems.Push(b);}
            for(int i=0;i<192;i++){var o=New("Pooled spark");var b=o.AddComponent<SparkFX>();b.Setup(game,assets);freeSparks.Push(b);}
            for(int k=0;k<freeEnemies.Length;k++){
                freeEnemies[k]=new Stack<EnemyBase>(capacities[k]);
                for(int i=0;i<capacities[k];i++){
                    var o=New("Pooled enemy "+(EnemyKind)k);var b=AddEnemyComponent(o,(EnemyKind)k);
                    b.Setup(game,assets,(EnemyKind)k);freeEnemies[k].Push(b);
                }
            }
        }
        // Preview uses the same component factory as the runtime pool.
        internal static EnemyBase AddEnemyComponent(GameObject o,EnemyKind kind){
            EnemyBase b;
            switch(kind){
                        case EnemyKind.EchoStalker:b=o.AddComponent<EchoStalker>();break;
                        case EnemyKind.RuinHarbinger:b=o.AddComponent<RuinHarbinger>();break;
                        case EnemyKind.AbyssStitcher:b=o.AddComponent<AbyssStitcher>();break;
                        case EnemyKind.RiftFission:b=o.AddComponent<RiftFission>();break;
                        case EnemyKind.Undertow:case EnemyKind.TideWarden:case EnemyKind.TideLord:b=o.AddComponent<TideEnemy>();break;
                        case EnemyKind.Squid:b=o.AddComponent<SquidEnemy>();break;case EnemyKind.SkullI:case EnemyKind.SkullII:b=o.AddComponent<SkullEnemy>();break;case EnemyKind.Centipede:b=o.AddComponent<CentipedeEnemy>();break;case EnemyKind.VeilBoss:b=o.AddComponent<VeilBoss>();break;case EnemyKind.OracleBoss:b=o.AddComponent<OracleBoss>();break;case EnemyKind.Spider:case EnemyKind.Spiderling:b=o.AddComponent<SpiderEnemy>();break;case EnemyKind.Wraith:b=o.AddComponent<WraithEnemy>();break;case EnemyKind.Maw:b=o.AddComponent<MawEnemy>();break;case EnemyKind.RiftMoth:b=o.AddComponent<RiftMoth>();break;case EnemyKind.BellPriest:b=o.AddComponent<BellPriest>();break;case EnemyKind.Shatterling:b=o.AddComponent<Shatterling>();break;case EnemyKind.AbyssKnight:b=o.AddComponent<AbyssKnight>();break;default:b=o.AddComponent<SpiderEgg>();break;}
            return b;
        }
        GameObject New(string name){var o=new GameObject(name);o.transform.SetParent(transform,false);return o;}
        public bool CanSpawnEnemy(EnemyKind kind)=>(uint)kind<freeEnemies.Length&&freeEnemies[(int)kind].Count>0;
        public bool SpawnEnemy(EnemyKind kind,Vector3 p,EliteAffix mutation=EliteAffix.None){if(!CanSpawnEnemy(kind))return false;if(game.WideCampaignArena){float x=p.x,z=p.z;game.ClampArena(ref x,ref z);p.x=x;p.z=z;}var stack=freeEnemies[(int)kind];var e=stack.Pop();e.PoolIndex=enemies.Count;mutation=EliteRules.Valid(kind,mutation);if(mutation!=EliteAffix.None&&ActiveElites>=EliteRules.Cap(game.GameTime))mutation=EliteAffix.None;enemies.Add(e);e.Spawn(p,mutation);lastRelease=game.GameTime;return true;}
        internal EnemyBase FindStitchTarget(EnemyBase source){
            EnemyBase best=null;float bestDistance=CovenantEnemyRules.HealRange*CovenantEnemyRules.HealRange;
            var p=source.transform.position;
            for(int i=0;i<enemies.Count;i++){
                var e=enemies[i];if(e==source||!e.CanReceiveStitch)continue;
                float d=(e.transform.position-p).sqrMagnitude;if(d>bestDistance)continue;
                best=e;bestDistance=d;
            }
            return best;
        }
        public bool TrySummon(EnemyKind kind,Vector3 position){if(enemies.Count+summons.Count>=game.NormalHordeLimit||summons.Count>=6)return false;
            if(game.WideCampaignArena&&kind==EnemyKind.SkullI)
                position.y=Mathf.Max(position.y,game.ArenaGround(position.x,position.z)+.68f);
            var gap=position-game.Player.transform.position;gap.y=0;if(gap.sqrMagnitude<16f)return false;summons.Enqueue(new SummonRequest(kind,position,game.GameTime+3f));return true;
        }
        public void ReturnEnemy(EnemyBase e){foreach(var bolt in bolts)bolt.Cancel(e);int i=e.PoolIndex;if(i<0)return;int last=enemies.Count-1;var tail=enemies[last];enemies[i]=tail;tail.PoolIndex=i;enemies.RemoveAt(last);freeEnemies[(int)e.Kind].Push(e);e.Despawn();}
        // A storm orb splashes only unarmored foes, never the direct target twice.
        // Reverse traversal is safe when Kill swaps the current pooled enemy with a checked tail.
        public bool PrepareSmokeResonance(out EnemyBase near,out EnemyBase far,out EnemyBase elite){
            near=far=elite=null;if(!game.SmokeMode)return false;ResetAll();var p=game.Player.transform.position;
            Vector3 a=p+new Vector3(0,1.1f,3),b=p+new Vector3(0,1.1f,10),c=p+new Vector3(3,1.1f,2);
            if(!SpawnEnemy(EnemyKind.SkullI,a)||!SpawnEnemy(EnemyKind.SkullI,b)||!SpawnEnemy(EnemyKind.SkullI,c,EliteAffix.Carapace))return false;
            near=enemies[0];far=enemies[1];elite=enemies[2];
            foreach(var e in enemies)for(int i=0;i<32&&!e.Armed;i++)e.Tick(.05f);
            near.transform.position=a;far.transform.position=b;elite.transform.position=c;Physics.SyncTransforms();
            // Arrange two real pooled bolts, independent of the normal caster cooldown.
            bolts[0].Cast(near,p);bolts[1].Cast(far,p);
            return near.Armed&&far.Armed&&elite.Armed&&elite.Mutation==EliteAffix.Carapace&&ActiveRiftBolts==2;
        }
        // Play-mode fixture: real pooled actors, armed hitboxes, locked support
        // cadence, queue budget, and weak-point death. No test-only abilities.
        public bool VerifySmokeCovenantEnemies(){
            if(!game.SmokeMode||!assets.VerifyCovenantArt())return false;
            ResetAll();var p=game.Player.transform.position;
            if(!SpawnEnemy(EnemyKind.AbyssStitcher,p+new Vector3(0,1.65f,10))||!SpawnEnemy(EnemyKind.SkullI,p+new Vector3(-2,1.35f,10))||!SpawnEnemy(EnemyKind.SkullI,p+new Vector3(2,1.35f,10)))return false;
            var stitch=(AbyssStitcher)enemies[0];var a=enemies[1];var b=enemies[2];
            foreach(var e in enemies)for(int i=0;i<32&&!e.Armed;i++)e.Tick(.05f);
            a.Hit(.55f,null,a.transform.position);b.Hit(.55f,null,b.transform.position);
            float ah=a.HealthFraction,bh=b.HealthFraction;int kills=game.Score.Kills,gems=game.Rules.Gems,xp=game.Rewards.Earned;
            for(int i=0;i<140&&!stitch.WindingUp;i++)stitch.Tick(.05f);
            if(!stitch.WindingUp||a.HealthFraction!=ah||b.HealthFraction!=bh)return false;
            for(int i=0;i<70&&stitch.WindingUp;i++)stitch.Tick(.05f);
            float da=a.HealthFraction-ah,db=b.HealthFraction-bh;
            if(stitch.WindingUp||Mathf.Abs(da+db-.18f)>.001f||da>0&&db>0||game.Score.Kills!=kills||game.Rules.Gems!=gems||game.Rewards.Earned!=xp)return false;
            for(int i=0;i<12;i++)stitch.Tick(.05f);
            if(a.HealthFraction-ah!=da||b.HealthFraction-bh!=db)return false;
            ResetAll();var center=p+new Vector3(0,1.2f,10);
            if(!SpawnEnemy(EnemyKind.RiftFission,center))return false;
            var fission=(RiftFission)enemies[0];for(int i=0;i<32&&!fission.Armed;i++)fission.Tick(.05f);
            fission.Hit(999,null,fission.transform.position);
            if(fission.Active||PendingSummons!=2||game.Score.Kills!=kills+1)return false;
            ResetAll();if(!SpawnEnemy(EnemyKind.RiftFission,center))return false;
            fission=(RiftFission)enemies[0];for(int i=0;i<32&&!fission.Armed;i++)fission.Tick(.05f);
            EnemyHitbox weak=null;foreach(var h in fission.GetComponentsInChildren<EnemyHitbox>())if(h.isWeakPoint){weak=h;break;}
            if(!weak)return false;fission.Hit(999,weak,weak.transform.position);
            if(fission.Active||PendingSummons!=0||game.Score.Kills!=kills+2)return false;
            ResetAll();if(!SpawnEnemy(EnemyKind.RiftFission,center))return false;
            fission=(RiftFission)enemies[0];for(int i=1;i<game.NormalHordeLimit;i++)if(!SpawnEnemy(i%2==0?EnemyKind.SkullI:EnemyKind.SkullII,center+Vector3.right*i*.45f))return false;
            for(int i=0;i<32&&!fission.Armed;i++)fission.Tick(.05f);fission.Hit(999,null,fission.transform.position);
            bool bounded=PendingSummons==1&&ActiveEnemies+PendingSummons==game.NormalHordeLimit&&game.Score.Kills==kills+3;
            ResetAll();return bounded&&CanSpawnEnemy(EnemyKind.AbyssStitcher)&&CanSpawnEnemy(EnemyKind.RiftFission);
        }
        public void NeutralizeHostileBolts(){foreach(var bolt in bolts)bolt.Hide();}
        public void ClearExpeditionThreats(){NeutralizeHostileBolts();while(enemies.Count>0)ReturnEnemy(enemies[enemies.Count-1]);while(daggers.Count>0)ReturnDagger(daggers[daggers.Count-1]);summons.Clear();}
        public void ShowExpeditionPortals(bool final){
            HideExpeditionPortals();
            for(int i=0;i<3;i++)if(final?i==2:i<2){var p=expeditionPortals[i];p.position=new Vector3(i==0?-5f:i==1?5f:0,0,6);p.gameObject.SetActive(true);}
        }
        public void HideExpeditionPortals(){foreach(var p in expeditionPortals)if(p)p.gameObject.SetActive(false);}
        public bool PortalAt(Vector3 position,out ExpeditionRoute route){
            route=ExpeditionRoute.Safe;
            for(int i=0;i<3;i++){var p=expeditionPortals[i];if(!p||!p.gameObject.activeSelf)continue;var delta=p.position-position;delta.y=0;if(delta.sqrMagnitude<=1.45f*1.45f){route=(ExpeditionRoute)i;return true;}}
            return false;
        }
        public bool VerifySmokeExpeditionBossDefeat(EnemyKind kind){
            if(!game.SmokeMode||!game.Playing||!ActiveBoss||ActiveBoss.Kind!=kind)return false;
            var boss=ActiveBoss;var weak=System.Array.Find(boss.GetComponentsInChildren<EnemyHitbox>(true),x=>x.isWeakPoint);
            if(!weak)return false;var p=game.Player.transform.position;
            for(int i=0;i<190&&boss.Active;i++){
                boss.transform.position=p+new Vector3(0,1.55f,16);boss.Tick(.05f);
                if(boss.Armed)boss.WeaponHit(FocusMode.Daggers,1000,weak,weak.transform.position);
            }
            return !boss.Active&&game.Expedition.Phase==ExpeditionPhase.Portal;
        }
        public bool VerifySmokePortalLayout(bool final){
            if(!game.SmokeMode)return false;
            for(int i=0;i<3;i++){var p=expeditionPortals[i];if(!p||p.gameObject.activeSelf!=(final?i==2:i<2)||p.GetComponentsInChildren<Collider>(true).Length!=0||p.GetComponentsInChildren<Light>(true).Length!=0)return false;}
            return true;
        }
        public int ResonanceTargets(Vector3 point){
            int count=0;foreach(var e in enemies)if(e.CanResonate&&CombatBellRules.Within((e.Aim-point).sqrMagnitude))count++;
            foreach(var bolt in bolts)if(bolt.Active&&CombatBellRules.Within((bolt.Position-point).sqrMagnitude))count++;
            return count;
        }
        public void RingBell(Vector3 point){
            foreach(var e in enemies)if(e.CanResonate&&CombatBellRules.Within((e.Aim-point).sqrMagnitude))e.Resonate();
            foreach(var bolt in bolts)if(bolt.Active&&CombatBellRules.Within((bolt.Position-point).sqrMagnitude)){Sparks(bolt.Position,3);bolt.Hide();}
            if(bellRing){bellRing.position=new Vector3(point.x,.14f,point.z);bellRing.localScale=Vector3.one*(game.Player.ReduceMotion?CombatBellRules.Radius:1f);bellRingLeft=CombatBellRules.FeedbackSeconds;if(bellWave){bellWave.SetFloat(BellWaveAge,0);bellWave.SetFloat(BellWaveReduced,game.Player.ReduceMotion?1:0);}bellRing.gameObject.SetActive(true);}
        }
        public bool VerifySmokeBellRing()=>game.SmokeMode&&bellRing&&bellRing.gameObject.activeSelf&&!bellRing.GetComponent<Collider>()&&!bellRing.GetComponent<Light>()&&Vector3.Dot(bellRing.up,Vector3.up)>.99f;
        public void SoulPulse(Vector3 p){foreach(var bolt in bolts)if(bolt.Active&&(bolt.Position-p).sqrMagnitude<100){Sparks(bolt.Position,5);bolt.Hide();}Impact(p+Vector3.up*.5f,game.Assets.ProjectileViolet,1.3f);}
        public void OrbSplash(Vector3 p,EnemyBase direct,float amount,float radius=2.4f,DropWeaponKind variant=DropWeaponKind.None){
            radius=Mathf.Clamp(radius,2.4f,variant==DropWeaponKind.GravityMaul?WeaponDropRules.GravityRadius:3.2f);
            for(int i=enemies.Count-1;i>=0;i--){
                var e=enemies[i];
                if(e==direct||!e.Armed||(e.Aim-p).sqrMagnitude>radius*radius)continue;
                switch(e.Kind){
                    case EnemyKind.SkullI:case EnemyKind.SkullII:case EnemyKind.Spider:
                    case EnemyKind.Spiderling:case EnemyKind.Wraith:case EnemyKind.RiftMoth:case EnemyKind.BellPriest:
                        if(variant==DropWeaponKind.GravityMaul)e.WeaponHit(FocusMode.StormOrb,amount,null,e.Aim,variant);else e.Hit(amount,null,e.Aim);break;
                }
            }
        }
        public bool HuntPair(Vector3 eye,Vector3 right,BellRitual ritual,float time){
            if(!CanSpawnDaggers(2)||ritual.Shots==0)return false;
            var target=NearestEnemy(eye);
            if(!target||(target.Aim-eye).sqrMagnitude>game.Renderer.Sight*game.Renderer.Sight||!ritual.Volley(time))return false;
            Vector3 axis=(target.Aim-eye).normalized;
            if(axis.sqrMagnitude<.1f)axis=Vector3.forward;
            for(int i=-1;i<=1;i+=2){
                var dir=(axis+right*(.18f*i)+Vector3.up*.12f).normalized;
                // Start on the eye-to-muzzle line so the first collision sweep is still valid.
                SpawnDagger(eye+dir*.56f,dir,true,2.1f,false);
                daggers[daggers.Count-1].Spectral=true;
            }
            game.Audio.Play(Sfx.HomingShot,eye,.38f,1.28f,true);
            return true;
        }
        public void SpawnDagger(Vector3 p,Vector3 d,bool homing,float power,bool light,FocusMode form=FocusMode.Daggers,bool evolved=false,DropWeaponKind variant=DropWeaponKind.None)
        {
            if(freeDaggers.Count==0)return;
            var b=freeDaggers.Pop();b.PoolIndex=daggers.Count;daggers.Add(b);
            b.Spawn(p,d,homing,power,light,form,evolved,variant);
        }
        public void ReturnDagger(DaggerProjectile b){
            int i=b.PoolIndex;if(i<0)return;
            for(int slot=0;slot<lightOwners.Length;slot++)if(lightOwners[slot]==b){
                flightLights[slot].enabled=false;lightOwners[slot]=null;
            }
            int last=daggers.Count-1;var tail=daggers[last];daggers[i]=tail;tail.PoolIndex=i;daggers.RemoveAt(last);b.PoolIndex=-1;b.gameObject.SetActive(false);freeDaggers.Push(b);}
        public void SpawnGem(Vector3 p){if(freeGems.Count==0)return;var b=freeGems.Pop();b.PoolIndex=gems.Count;gems.Add(b);b.Spawn(p);}
        public void ReturnGem(GemPickup b){int i=b.PoolIndex;if(i<0)return;int last=gems.Count-1;var tail=gems[last];gems[i]=tail;tail.PoolIndex=i;gems.RemoveAt(last);b.PoolIndex=-1;b.gameObject.SetActive(false);freeGems.Push(b);}
        // Cosmetic only: no extra colliders, lights, actors or allocations during combat.
        public void DeathBurst(Vector3 p,EnemyKind kind,bool boss,FocusMode? weapon=null){
            DeathBurstCount++;
            int family=ImpactDebrisRules.MaterialFamily(kind);
            Material primary=family==0?boneDebris:family==1?rustDebris:bloodDebris;
            bool reduced=Application.isMobilePlatform||game.Player.ReduceMotion;
            // Keep the readable impact silhouette, but death no longer lights the arena.
            Impact(p,primary,boss?1.5f:kind==EnemyKind.Maw?.95f:.66f,false,true);
            int count=ImpactDebrisRules.Count(boss,reduced,freeSparks.Count);
            for(int i=0;i<count;i++){
                var b=freeSparks.Pop();b.PoolIndex=sparks.Count;sparks.Add(b);
                var material=i%3==0?voidDebris:i%5==0?boneDebris:primary;
                b.Spawn(p+Vector3.up*.12f,material,true);b.DeathAnatomy(i%5==0?0:family);
                if(weapon.HasValue&&!game.Player.ReduceMotion)b.Fracture(weapon.Value,i,count,p-game.Player.View.transform.position);
            }
        }
        // Cosmetic pickup feedback uses the existing capped flash and shard pools.
        public void RelicBurst(Vector3 position,RelicKind kind){
            Material tint=kind==RelicKind.Veil?assets.ProjectileGreen:kind==RelicKind.Haste?assets.ProjectileAmber:assets.ProjectileViolet;
            Impact(position,tint,.48f);
            flashes[(flashIndex-1)%flashes.Length].starInk.sharedMaterial=tint;
            int count=Application.isMobilePlatform||game.Player.ReduceMotion?5:10;
            for(int i=0;i<count&&freeSparks.Count>0;i++){
                var shard=freeSparks.Pop();shard.PoolIndex=sparks.Count;sparks.Add(shard);shard.Spawn(position,tint);
            }
        }
        Material SpellTint(FocusMode f)=>f==FocusMode.Lance?assets.ProjectileCyan:f==FocusMode.Scythe?assets.ProjectileGreen:
            f==FocusMode.EmberStar?assets.ProjectileAmber:f==FocusMode.StormOrb?assets.ProjectileViolet:assets.ProjectileEmber;
        // Confirmed HP loss only. Preserve reserve for gameplay-readable spell impacts and death bursts.
        public void AnatomicalHit(Vector3 p,EnemyKind kind,bool weak){
            if(game.GameTime<anatomicalAt||freeSparks.Count<=64)return;
            anatomicalAt=game.GameTime+.045f;
            bool reduced=game.Player.ReduceMotion||Application.isMobilePlatform;
            int family=ImpactDebrisRules.MaterialFamily(kind);
            int count=Mathf.Min(freeSparks.Count-64,reduced?2:weak?6:4);
            var toward=p-game.Player.View.transform.position;toward.y=0;toward=toward.sqrMagnitude>.0001f?toward.normalized:Vector3.forward;
            for(int i=0;i<count;i++){
                var b=freeSparks.Pop();b.PoolIndex=sparks.Count;sparks.Add(b);
                var ink=family==0?boneDebris:family==1?(i%2==0?rustDebris:bloodDebris):bloodDebris;
                b.Anatomy(p,ink,family,i,count,toward,reduced);
            }
        }
        public void HostileImpact(Vector3 p){
            Impact(p,assets.ProjectileEmber,.45f,false,true);
            if(freeSparks.Count>64)Sparks(p,3);
        }
        public void WeaponImpact(Vector3 p,FocusMode? form,bool weak,bool hit,DropWeaponKind variant=DropWeaponKind.None){
            if(WeaponDropRules.Valid(variant)){
                var tint=weak?assets.ProjectileCyan:WeaponDropArt.ProjectileMaterial(assets,variant);
                Impact(p,tint,weak?.72f:WeaponDropRules.ImpactScale(variant),hit,false,form);
                FormSparks(p,variant==DropWeaponKind.GravityMaul?7:variant==DropWeaponKind.SoulRipper?5:4,form);
                return;
            }
            var baseTint=weak?assets.ProjectileCyan:SpellTint(form??FocusMode.Daggers);
            float size=weak?.63f:form==FocusMode.Lance?.57f:form==FocusMode.Scythe?.52f:form==FocusMode.StormOrb?.68f:.48f;
            Impact(p,baseTint,size,hit,false,form);
            FormSparks(p,form==FocusMode.StormOrb?6:form==FocusMode.Scythe?5:form==FocusMode.Lance?4:4,form);
        }
        public void ChainImpact(Vector3 position,EnemyBase direct,float amount,int jumps){
            Vector3 origin=position;int count=0;if(direct)chainVisited[count++]=direct;
            for(int jump=0;jump<Mathf.Clamp(jumps,0,3);jump++){
                EnemyBase best=null;float bestDistance=WeaponDropRules.ChainRange*WeaponDropRules.ChainRange;
                for(int i=0;i<enemies.Count;i++){
                    var candidate=enemies[i];if(!candidate.Armed)continue;
                    bool seen=false;for(int j=0;j<count;j++)if(chainVisited[j]==candidate){seen=true;break;}if(seen)continue;
                    float distance=(candidate.Aim-origin).sqrMagnitude;if(distance<bestDistance){bestDistance=distance;best=candidate;}
                }
                if(!best)break;
                if(count<chainVisited.Length)chainVisited[count++]=best;
                var destination=best.Aim;
                best.WeaponHit(FocusMode.EmberStar,amount*Mathf.Pow(WeaponDropRules.ChainFalloff,jump),null,destination,DropWeaponKind.SoulRipper);
                var tint=assets.WeaponSoulMaterial;Impact((origin+destination)*.5f,tint,.50f,true,false,FocusMode.EmberStar);
                FormSparks(destination,3,FocusMode.EmberStar);origin=destination;
            }
        }
        public void GravityPulse(Vector3 position,EnemyBase direct,float radius,float strength){
            float range=Mathf.Max(.1f,radius),rangeSq=range*range;
            for(int i=0;i<enemies.Count;i++){
                var enemy=enemies[i];if(!enemy.Armed||enemy==direct||enemy.BossTitle!=null||enemy.Kind==EnemyKind.Centipede||enemy.WindingUp)continue;
                Vector3 delta=position-enemy.transform.position;delta.y=0;float sq=delta.sqrMagnitude;
                if(sq<=.01f||sq>rangeSq)continue;
                float pull=strength*(1-Mathf.Sqrt(sq)/range);
                enemy.NudgeBody(delta.normalized*pull);
            }
        }
        public void FormSparks(Vector3 p,int count,FocusMode? form){
            if(!form.HasValue){Sparks(p,count);return;}
            var f=form.Value;Material tint=SpellTint(f);
            for(int i=0;i<count&&freeSparks.Count>0;i++){var b=freeSparks.Pop();b.PoolIndex=sparks.Count;sparks.Add(b);b.Spell(p,f,tint,i,count);}
        }
        public void Sparks(Vector3 p,int count){for(int i=0;i<count&&freeSparks.Count>0;i++){var b=freeSparks.Pop();b.PoolIndex=sparks.Count;sparks.Add(b);b.Spawn(p);}}
        public void ReturnSpark(SparkFX b){int i=b.PoolIndex;if(i<0)return;int last=sparks.Count-1;var tail=sparks[last];sparks[i]=tail;tail.PoolIndex=i;sparks.RemoveAt(last);b.PoolIndex=-1;b.gameObject.SetActive(false);freeSparks.Push(b);}
        public bool TryAimTarget(Vector3 origin,Vector3 forward,EnemyBase prior,out EnemyBase target,int strength=2){
            target=null;float best=float.NegativeInfinity,visibility=game.Renderer.Sight;
            for(int i=0;i<enemies.Count;i++){
                var e=enemies[i];if(!e.Armed)continue;
                Vector3 delta=e.Aim-origin;float distance=delta.magnitude;if(distance<=.01f||distance>visibility)continue;
                float alignment=Vector3.Dot(forward,delta/distance);
                if(alignment<MobileAssistRules.Cone(strength,e==prior))continue;
                float score=MobileAssistRules.AimScore(distance,alignment,e==prior);
                if(score<=best)continue;best=score;target=e;
            }
            return target!=null;
        }
        public float WardMultiplier(EnemyBase target,bool weak){if(weak||target.Kind==EnemyKind.BellPriest||target.BossTitle!=null)return 1f;for(int i=0;i<enemies.Count;i++){var e=enemies[i];if(e.Kind!=EnemyKind.BellPriest||!e.Armed)continue;var delta=e.transform.position-target.transform.position;delta.y=0;if(delta.sqrMagnitude<=TacticalRules.WardRadius*TacticalRules.WardRadius)return TacticalRules.Ward(delta.magnitude,false,false);}return 1f;}
        public EnemyBase NearestEnemy(Vector3 p){EnemyBase best=null;float d=float.PositiveInfinity;for(int i=0;i<enemies.Count;i++){var e=enemies[i];if(!e.Armed)continue;float n=(e.Aim-p).sqrMagnitude;if(n<d){best=e;d=n;}}return best;}
        public Vector3 Threats(Vector3 position,Vector3 forward,Vector3 right){
            Vector3 result=Vector3.zero;float range=AbyssLightRules.ThreatRange(game.Renderer.ActiveDarkness);
            for(int i=0;i<enemies.Count;i++){var e=enemies[i];if(!e.Armed||e.Kind==EnemyKind.SpiderEgg)continue;
                Vector3 gap=e.Aim-position;gap.y=0;float sq=gap.sqrMagnitude;if(sq>range*range||sq<.0001f)continue;
                float dist=Mathf.Sqrt(sq);int sector=FocusRules.ThreatSector(Vector3.Dot(gap,right),Vector3.Dot(gap,forward),dist,range);
                if(sector>=0)result[sector]=Mathf.Max(result[sector],(range-dist)/range);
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
        // A two-contact swept capsule slide, before CharacterController.Move.
        // Explicit geometry avoids adding rigidbodies or changing attack hitboxes.
        public Vector3 ResolvePlayerStep(Vector3 origin,Vector3 step,out EnemyBase contact,out Vector3 lastNormal){
            contact=null;lastNormal=Vector3.zero;Vector3 moved=Vector3.zero,remaining=step;
            for(int pass=0;pass<2&&remaining.sqrMagnitude>.00000001f;pass++){
                float best=2;EnemyBase chosen=null;Vector3 normal=Vector3.zero;
                var start=origin+moved;
                foreach(var e in enemies){
                    for(int i=0;i<e.BodyVolumeCount;i++){
                        if(!e.TryBodySphere(i,out var center,out float r))continue;
                        if(BodyCollisionRules.SweepPlayer(start.x,start.y,start.z,remaining.x,remaining.y,remaining.z,center.x,center.y,center.z,r,
                            out float at,out float nx,out float ny,out float nz)&&at<best){
                            best=at;chosen=e;normal=new Vector3(nx,ny,nz);
                        }
                    }
                }
                if(!chosen){moved+=remaining;return moved;}
                contact=chosen;lastNormal=normal;
                float fraction=Mathf.Max(0,best-.012f/Mathf.Max(.012f,remaining.magnitude));
                moved+=remaining*fraction;
                remaining*=1-fraction;float into=Vector3.Dot(remaining,normal);if(into<0)remaining-=normal*into;
            }
            return moved;
        }
        static Vector3 DeepestOverlap(EnemyBase a,EnemyBase b,float fallback){
            Vector3 deepest=Vector3.zero;
            for(int i=0;i<a.BodyVolumeCount;i++){
                if(!a.TryBodySphere(i,out var ac,out float ar))continue;
                for(int j=0;j<b.BodyVolumeCount;j++){
                    if(!b.TryBodySphere(j,out var bc,out float br))continue;
                    if(BodyCollisionRules.Push(ac.x,ac.y,ac.z,bc.x,bc.y,bc.z,ar+br,fallback,out float x,out float z)){
                        var push=new Vector3(x,0,z);if(push.sqrMagnitude>deepest.sqrMagnitude)deepest=push;
                    }
                }
            }
            return deepest;
        }
        // Three bounded relaxation passes. The usual live cap is 22; a centipede
        // contributes its living segment spheres, not one enormous invisible body.
        void ResolveSolidBodies(){
            EnemyBase contact=null;
            for(int pass=0;pass<3;pass++){
                for(int i=0;i<enemies.Count;i++){
                    var a=enemies[i];
                    for(int j=i+1;j<enemies.Count;j++){
                        var b=enemies[j];var push=DeepestOverlap(a,b,((i+j)&1)==0?1:-1);
                        if(push.sqrMagnitude<.000001f)continue;
                        var half=Vector3.ClampMagnitude(push*.5f,.85f);var movedA=a.NudgeBody(half);
                        b.NudgeBody(-half+(movedA-half));
                    }
                }
                // Priority: avoid overlapping the hero; still register a contact hit
                // through the existing grace, ward and dodge rules.
                var player=game.Player.transform.position;
                for(int k=0;k<enemies.Count;k++){
                    var enemy=enemies[k];Vector3 deepest=Vector3.zero;
                    for(int i=0;i<enemy.BodyVolumeCount;i++){
                        if(!enemy.TryBodySphere(i,out var center,out float r))continue;
                        float cy=Mathf.Clamp(center.y,player.y+BodyCollisionRules.HeroRadius,player.y+BodyCollisionRules.HeroHeight-BodyCollisionRules.HeroRadius);
                        if(BodyCollisionRules.Push(center.x,center.y,center.z,player.x,cy,player.z,r+BodyCollisionRules.HeroRadius,k%2==0?1:-1,out float x,out float z)){
                            var push=new Vector3(x,0,z);if(push.sqrMagnitude>deepest.sqrMagnitude)deepest=push;
                        }
                    }
                    if(deepest.sqrMagnitude>=.000001f){
                        contact=enemy;var desired=Vector3.ClampMagnitude(deepest,1f);var moved=enemy.NudgeBody(desired);
                        // At the rim the mob may not have enough room. A small hero slide
                        // resolves the residual while respecting the controller's boundary.
                        var residual=desired-moved;if(residual.sqrMagnitude>.0004f){game.Player.ResolveBodyPush(-residual);player=game.Player.transform.position;}
                    }
                    // Skull meshes extend beyond their damage radius. Keep their visible
                    // geometry outside the first-person camera even when body contact is not registered.
                    var cameraDelta=enemy.transform.position-game.Player.View.transform.position;cameraDelta.y=0;
                    float cameraPush=enemy.CameraClearanceDistance>0f?SkullSafetyRules.CameraPush(cameraDelta.magnitude):0f;
                    if(cameraPush>0){
                        var away=cameraDelta.sqrMagnitude<.000001f?((enemy.SpawnGeneration&1)==0?Vector3.right:Vector3.left):cameraDelta.normalized;
                        var cameraStep=away*cameraPush;var cameraMoved=enemy.NudgeBody(cameraStep);var cameraResidual=cameraStep-cameraMoved;
                        if(cameraResidual.sqrMagnitude>.0004f){game.Player.ResolveBodyPush(-cameraResidual);player=game.Player.transform.position;}
                    }
                }
            }
            if(contact&&game.Playing)game.EnemyContact(contact.transform.position,contact.CollisionDamage);
        }
        public bool VerifySmokeProjectileAdmission(){
            if(!game.SmokeMode||!game.Playing||!game.Rules.HomingReady)return false;
            ResetAll();game.Player.Weapon.ResetWeapon();game.HomingAccumulator=0;
            var p=game.Player.View.transform.position+Vector3.forward*3;
            while(CanSpawnDaggers(1))SpawnDagger(p,Vector3.forward,false,1,false);
            int full=ActiveDaggers,charges=game.Rules.Charges;
            // No paid homing charge disappears at full capacity and no backlog grows.
            game.Player.Weapon.Tick(.2f,false,true);
            bool pass=ActiveDaggers==full&&game.Rules.Charges==charges&&game.HomingAccumulator<=1.001f&&!game.Player.Weapon.CastVisible;
            int altCount=FocusAlternate.Count(FocusMode.Daggers);
            for(int i=1;i<altCount;i++)ReturnDagger(daggers[daggers.Count-1]);
            game.Player.Weapon.Tick(.016f,false,true);
            pass&=ActiveDaggers==full-altCount+1&&game.Rules.Charges==charges&&!game.Player.Weapon.CastVisible;
            ReturnDagger(daggers[daggers.Count-1]);
            game.Player.Weapon.Tick(.016f,false,true);
            pass&=ActiveDaggers==full&&game.Rules.Charges==charges-1&&game.HomingAccumulator<=1.001f;
            game.Player.Weapon.ResetWeapon();game.HomingAccumulator=0;
            game.Player.Weapon.Tick(.016f,true,false);game.Player.Weapon.Tick(.016f,false,false);
            pass&=ActiveDaggers==full&&!game.Player.Weapon.CastVisible;
            game.Player.Weapon.ResetWeapon();game.Player.Weapon.SelectMode(FocusMode.Scythe);
            game.Player.Weapon.Tick(.25f,true,false);
            pass&=ActiveDaggers==full&&!game.Player.Weapon.CastVisible&&game.Player.Weapon.FocusReady>.999f;
            int wanted=EvolutionRules.Count(FocusMode.Scythe,game.Player.Weapon.Evolved);
            for(int i=0;i<wanted;i++)ReturnDagger(daggers[daggers.Count-1]);
            game.Player.Weapon.Tick(.016f,true,false);
            pass&=ActiveDaggers==full&&game.Player.Weapon.CastVisible&&game.Player.Weapon.FocusReady<.001f;
            ResetAll();game.Player.Weapon.ResetWeapon();game.HomingAccumulator=0;
            return pass;
        }
        public bool VerifySmokeSolidBodies(){
            if(!game.SmokeMode||!game.Playing)return false;
            ResetAll();game.Player.ResetPlayer();var p=game.Player.transform.position;
            if(!SpawnEnemy(EnemyKind.SkullI,p+new Vector3(2,.85f,0))||!SpawnEnemy(EnemyKind.SkullI,p+new Vector3(5,.85f,5)))return false;
            var a=enemies[0];var b=enemies[1];
            foreach(var e in enemies)for(int i=0;i<30&&!e.Armed;i++)e.Tick(.05f);
            a.transform.position=p+new Vector3(2,.85f,0);b.transform.position=p+new Vector3(5,.85f,5);
            Vector3 step=ResolvePlayerStep(p,Vector3.right*4,out var hit,out var normal);
            if(hit!=a||normal.x>-.95f||step.x<.6f||step.x>1.5f)return false;
            // Deliberately put the two bodies at the identical visible location.
            var same=p+new Vector3(0,.85f,4.2f);a.transform.position=b.transform.position=same;
            ResolveSolidBodies();
            if(!a.TryBodySphere(0,out var ac,out float ar)||!b.TryBodySphere(0,out var bc,out float br)||
                Vector3.Distance(ac,bc)<ar+br-.015f)return false;
            Physics.SyncTransforms();return game.Playing&&ActiveEnemies==2;
        }
        public bool VerifySmokeProjectileCollision(){
            if(!game.SmokeMode||!game.Playing)return false;
            ResetAll();game.Player.ResetPlayer();var p=game.Player.transform.position;
            if(!SpawnEnemy(EnemyKind.SkullI,p+new Vector3(0,1.1f,7)))return false;
            var caster=enemies[0];var bolt=bolts[0];bolt.Cast(caster,p);
            bolt.Tick(1.06f);if(!bolt.Active||bolt.Incoming)return false;
            caster.transform.position=p+new Vector3(10,1.1f,10);Physics.SyncTransforms();
            int kills=game.Score.Kills,gems=ActiveGems;
            SpawnDagger(bolt.Position+Vector3.left*1.05f+Vector3.back*.25f,Vector3.right,false,1,false);
            if(daggers.Count!=1)return false;
            daggers[0].Tick(.05f);
            bool result=!bolt.Active&&ActiveDaggers==0&&ActiveGems==gems&&game.Score.Kills==kills;
            ResetAll();return result;
        }
        public void Tick(float dt)
        {
            AnimateImpacts(dt);
            if(summons.Count>0&&CanReleaseNormal(game.GameTime)&&enemies.Count<game.NormalHordeLimit){
                var request=summons.Dequeue();var gap=request.Position-game.Player.transform.position;gap.y=0;
                if(request.Until>=game.GameTime&&gap.sqrMagnitude>=16f)SpawnEnemy(request.Kind,request.Position);
            }
            for(int i=enemies.Count-1;i>=0&&game.Playing;i--)if(i<enemies.Count)enemies[i].Tick(dt);
            if(game.Playing)ResolveSolidBodies();
            Physics.SyncTransforms();
            for(int i=daggers.Count-1;i>=0&&game.Playing;i--)if(i<daggers.Count)daggers[i].Tick(dt);
            SyncFlightLights(FlightBudget);
            foreach(var bolt in bolts)if(game.Playing&&bolt.Active)bolt.Tick(dt);
            for(int i=gems.Count-1;i>=0&&game.Playing;i--)if(i<gems.Count)gems[i].Tick(dt);
            SyncGemLight();
            for(int i=sparks.Count-1;i>=0;i--)sparks[i].Tick(dt);
        }
        public void StopEnemyAudio(){for(int i=0;i<enemies.Count;i++)enemies[i].StopLoop();}
        public void ResetAll(){anatomicalAt=0;HideExpeditionPortals();if(bellRing)bellRing.gameObject.SetActive(false);bellRingLeft=0;if(skillSigil)skillSigil.SetActive(false);skillLeft=0;DeathBurstCount=0;flashIndex=0;if(impactLight)impactLight.enabled=false;impactLightLeft=0;foreach(var fx in flashes){fx.remaining=0;fx.root.gameObject.SetActive(false);}nextBolt=0;foreach(var bolt in bolts)bolt.Hide();while(enemies.Count>0)ReturnEnemy(enemies[enemies.Count-1]);while(daggers.Count>0)ReturnDagger(daggers[daggers.Count-1]);while(gems.Count>0)ReturnGem(gems[gems.Count-1]);while(sparks.Count>0)ReturnSpark(sparks[sparks.Count-1]);nextLight=0;if(gemLight)gemLight.enabled=false;summons.Clear();lastRelease=-999;}
    }
}
