using UnityEngine;
namespace EmberArena
{
    // Support specialist. A single locked actor is visibly stitched once,
    // after a full windup. A pooled/reused target cannot inherit the cast.
    public sealed class AbyssStitcher:EnemyBase
    {
        Transform throat;LineRenderer thread;EnemyBase target;int targetGeneration;float windup,cooldown,side;
        protected override float HP=>5.9f;
        protected override int Drops=>3;
        protected override float HitRadius=>.65f;
        protected override Sfx Voice=>Sfx.SquidLoop;
        public override bool WindingUp=>Armed&&windup>0;
        public override Vector3 Aim=>throat?throat.position:transform.position;
        protected override void Build(){
            var body=Assets.MeshObject(Visual,"Stitcher anatomy",Assets.StitcherShell,Assets.StitcherPlating,Vector3.zero);MainRenderer=body.GetComponent<Renderer>();MainRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
            var anchor=new GameObject("Exposed green throat");throat=anchor.transform;throat.SetParent(Visual,false);throat.localPosition=new Vector3(0,.12f,.58f);
            var gem=Assets.MeshObject(throat,"Living stitch core",Assets.Gem,Assets.ProjectileGreen,Vector3.zero);gem.transform.localScale=Vector3.one*.70f;
            AttachHit(Visual.gameObject,.65f);AttachHit(anchor,.22f,true);
            var beam=new GameObject("Stitch thread / target warning");beam.transform.SetParent(Visual,false);
            thread=beam.AddComponent<LineRenderer>();thread.useWorldSpace=true;thread.positionCount=2;thread.startWidth=thread.endWidth=.044f;thread.sharedMaterial=Assets.ProjectileGreen;thread.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;beam.SetActive(false);
        }
        protected override void OnSpawn(){windup=0;cooldown=2.2f;side=Game.Random.Sign();target=null;targetGeneration=0;thread.gameObject.SetActive(false);Visual.localScale=Vector3.one;}
        public override void Despawn(){target=null;windup=0;if(thread)thread.gameObject.SetActive(false);base.Despawn();}
        bool TargetValid()=>target&&target.Active&&target.SpawnGeneration==targetGeneration&&target.CanReceiveStitch&&(target.transform.position-transform.position).sqrMagnitude<=CovenantEnemyRules.HealRange*CovenantEnemyRules.HealRange;
        void EndCast(float wait){target=null;windup=0;cooldown=wait;thread.gameObject.SetActive(false);}
        protected override bool Damage(float amount,EnemyHitbox box){
            bool killed=base.Damage(amount,box);
            if(!killed&&Active&&amount>0&&box&&box.isWeakPoint&&WindingUp)EndCast(CovenantEnemyRules.HealCooldown);
            return killed;
        }
        protected override void Step(float dt){
            var p=transform.position;var player=Game.Player.transform.position;var gap=player-p;gap.y=0;float distance=gap.magnitude;
            var direction=distance>.001f?gap/distance:Vector3.forward;
            if(windup>0){
                if(!TargetValid()){EndCast(CovenantEnemyRules.HealCooldown);return;}
                Face(target.transform.position,dt,7);thread.SetPosition(0,throat.position);thread.SetPosition(1,target.transform.position);
                float width=.044f+(Game.Player.ReduceMotion?0:.036f*(1-windup/CovenantEnemyRules.HealWindup));thread.startWidth=thread.endWidth=width;
                windup-=dt;
                if(windup<=0){
                    if(TargetValid()&&target.ReceiveStitch()>0){Game.Pool.Impact(target.transform.position,Assets.ProjectileGreen,.85f);Game.Audio.Play(Sfx.GemChime,target.transform.position,.46f,.64f);}
                    EndCast(CovenantEnemyRules.HealCooldown);
                }
                return;
            }
            var orbit=Vector3.Cross(Vector3.up,direction)*side;
            p+=(direction*Mathf.Clamp((distance-9f)*.38f,-2.5f,3.8f)+orbit*1.1f)*dt;
            var flat=Vector2.ClampMagnitude(new Vector2(p.x,p.z),Game.ActiveArenaRadius-.85f);
            transform.position=new Vector3(flat.x,Game.ArenaGround(flat.x,flat.y)+1.65f+(Game.Player.ReduceMotion?0:Mathf.Sin(Age*2.7f)*.12f),flat.y);Face(player+Vector3.up*1.1f,dt,5);
            cooldown-=dt;if(cooldown>0)return;
            target=Game.Pool.FindStitchTarget(this);if(!target){cooldown=.75f;return;}
            targetGeneration=target.SpawnGeneration;windup=CovenantEnemyRules.HealWindup;thread.gameObject.SetActive(true);thread.SetPosition(0,throat.position);thread.SetPosition(1,target.transform.position);Game.Audio.Play(Sfx.SpiderHop,throat.position,.48f,.65f);
        }
    }

    // Body kills split into two existing SkullI summon *requests*. The same
    // queue, distance check, terrain bounds and spawn cap govern the fragments.
    public sealed class RiftFission:EnemyBase
    {
        Transform throat;float side;bool resolvingDeath;
        protected override float HP=>4.8f;
        protected override int Drops=>2;
        protected override float HitRadius=>.68f;
        protected override Sfx Voice=>Sfx.CentipedeLoop;
        public override Vector3 Aim=>throat?throat.position:transform.position;
        protected override void Build(){
            var body=Assets.MeshObject(Visual,"Fission anatomy",Assets.FissionShell,Assets.FissionPlating,Vector3.zero);MainRenderer=body.GetComponent<Renderer>();MainRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
            var anchor=new GameObject("Exposed fission throat");throat=anchor.transform;throat.SetParent(Visual,false);throat.localPosition=new Vector3(0,.06f,.55f);
            var gem=Assets.MeshObject(throat,"Fission seam",Assets.Gem,Assets.ProjectileEmber,Vector3.zero);gem.transform.localScale=Vector3.one*.66f;
            AttachHit(Visual.gameObject,.68f);AttachHit(anchor,.24f,true);
        }
        protected override void OnSpawn(){side=Game.Random.Sign();resolvingDeath=false;Visual.localRotation=Quaternion.identity;}
        protected override void Step(float dt){
            var target=Game.Player.transform.position;var p=transform.position;var gap=target-p;gap.y=0;float range=gap.magnitude;
            var dir=range>.001f?gap/range:Vector3.forward;
            p+=(dir*4.6f+Vector3.Cross(Vector3.up,dir)*Mathf.Sin(Age*2.6f)*side*1.45f)*dt;
            var flat=Vector2.ClampMagnitude(new Vector2(p.x,p.z),Game.ActiveArenaRadius-.75f);
            transform.position=new Vector3(flat.x,Game.ArenaGround(flat.x,flat.y)+1.18f+(Game.Player.ReduceMotion?0:Mathf.Sin(Age*5)*.11f),flat.y);Face(target+Vector3.up*.83f,dt,9);
        }
        protected override bool Damage(float amount,EnemyHitbox box){
            if(resolvingDeath)return false;
            resolvingDeath=amount>0&&Health-amount<=0;
            Vector3 where=transform.position;Vector3 splitAxis=transform.right;bool weak=box&&box.isWeakPoint;
            bool killed=base.Damage(amount,box);if(!killed){resolvingDeath=false;return false;}if(!Game.Playing)return true;
            int accepted=0;
            for(int i=0;i<CovenantEnemyRules.SplitCount(weak);i++){
                var point=where+splitAxis*(i==0?-1f:1f)*1.1f;
                var flat=Vector2.ClampMagnitude(new Vector2(point.x,point.z),Game.ActiveArenaRadius-.2f);
                if(Game.Pool.TrySummon(EnemyKind.SkullI,new Vector3(flat.x,Game.ArenaGround(flat.x,flat.y)+1.35f,flat.y)))accepted++;
            }
            if(accepted>0){Game.Pool.Impact(where,Assets.ProjectileViolet,1.1f);Game.Audio.Play(Sfx.SpiderHop,where,.60f,.76f);}
            return true;
        }
    }
}