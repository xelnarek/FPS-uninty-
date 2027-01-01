using UnityEngine;

namespace EmberArena
{
    // Orbiting marksman. Its attack is stationary and announced before the
    // existing interceptable projectile is launched. The pooled bolt budget
    // and the usual player collision rules remain in force.
    public sealed class EchoStalker : EnemyBase
    {
        Transform shell,eye;
        float phase,side;
        bool fired;
        protected override float HP=>5.5f;
        protected override int Drops=>3;
        protected override float HitRadius=>.64f;
        protected override Sfx Voice=>Sfx.SquidLoop;
        public override bool WindingUp=>Armed&&phase>=3f&&phase<4.2f;
        public override Vector3 Aim=>eye?eye.position:transform.position;
        protected override void Build(){
            var prefab=Resources.Load<GameObject>("EchoStalker");
            if(prefab){
                var visual=Object.Instantiate(prefab,Visual,false);
                visual.name="Echo stalker authored shell";
                visual.transform.localPosition=Vector3.down;
                shell=visual.transform;
                foreach(var r in visual.GetComponentsInChildren<MeshRenderer>(true)){
                    string n=r.name.ToLowerInvariant();
                    r.sharedMaterial=n.Contains("pupil")?Assets.Obsidian:n.Contains("lens")?Assets.ProjectileEmber:
                        n.Contains("bone")?Assets.Bone:n.Contains("copper")?Assets.Metal:Assets.Obsidian;
                    r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    if(!MainRenderer&&!n.Contains("pupil")&&!n.Contains("lens"))MainRenderer=r;
                }
            }else{
                var fallback=Assets.MeshObject(Visual,"Echo stalker fallback",Assets.OracleShell,Assets.Obsidian,Vector3.zero);
                shell=fallback.transform;MainRenderer=fallback.GetComponent<Renderer>();
            }
            eye=Assets.MeshObject(Visual,"Exposed echo lens",Assets.Gem,Assets.ProjectileEmber,new Vector3(0,.04f,.42f)).transform;
            eye.localScale=Vector3.one*.45f;
            AttachHit(Visual.gameObject,.64f);AttachHit(eye.gameObject,.16f,true);
        }
        protected override void OnSpawn(){phase=0;side=Game.Random.Sign();fired=false;Visual.localRotation=Quaternion.identity;}
        protected override void Step(float dt){
            float old=phase;phase=(phase+dt)%7.2f;if(phase<old)fired=false;
            Vector3 p=transform.position,target=Game.Player.transform.position;
            Vector3 gap=target-p;gap.y=0;float distance=gap.magnitude;
            Vector3 dir=distance>.01f?gap/distance:Vector3.forward;
            Vector3 tangent=Vector3.Cross(Vector3.up,dir)*side;
            bool tell=phase>=3f&&phase<4.2f;
            if(!tell){
                float approach=Mathf.Clamp((distance-9f)*.7f,-1.3f,3.8f);
                p+=(dir*approach+tangent*1.6f)*dt;
            }
            var flat=Vector2.ClampMagnitude(new Vector2(p.x,p.z),Game.MovementLimit(21.6f));
            p.x=flat.x;p.z=flat.y;p.y=Game.ArenaGround(flat.x,flat.y)+1.5f+(Game.Player.ReduceMotion?0:Mathf.Sin(Age*2.7f)*.12f);
            transform.position=p;Face(target+Vector3.up*1.2f,dt,7f);
            if(phase>=4.2f&&!fired){fired=true;Game.Pool.CastBolt(this);}
            if(shell&&!Game.Player.ReduceMotion)shell.localRotation=Quaternion.Euler(0,0,tell?0:Mathf.Sin(Age*2)*4*side);
            eye.localScale=Vector3.one*(tell?.7f:.45f);
        }
    }

    // The Ruin Herald announces a committed charge, then fires one
    // interceptable bolt. Its exposed eye rewards deliberate aiming.
    public sealed class RuinHarbinger : EnemyBase
    {
        Transform shell,eye,crown;float phase,side;bool fired;Vector3 charge;
        protected override float HP=>7f;
        protected override int Drops=>3;
        protected override float HitRadius=>.67f;
        protected override Sfx Voice=>Sfx.SquidLoop;
        public override bool WindingUp=>Armed&&phase>=2.4f&&phase<3.6f;
        public override Vector3 Aim=>eye?eye.position:transform.position;
        public bool Charging=>Armed&&phase>=3.6f&&phase<4.25f;
        public bool Fired=>fired;
        protected override void Build(){
            var body=Assets.MeshObject(Visual,"Herald ribbed shell",Assets.TideShell,Assets.Obsidian,Vector3.zero);
            shell=body.transform;shell.localScale=new Vector3(.65f,.82f,.65f);MainRenderer=body.GetComponent<Renderer>();
            eye=Assets.MeshObject(Visual,"Herald exposed core",Assets.Gem,Assets.ProjectileAmber,new Vector3(0,.12f,.58f)).transform;
            eye.localScale=Vector3.one*.46f;
            crown=Assets.MeshObject(Visual,"Herald broken halo",Assets.IrisRim,Assets.Verdigris,new Vector3(0,.72f,0)).transform;
            crown.localScale=new Vector3(.85f,.2f,.85f);
            for(int i=0;i<3;i++){
                float a=i*120f;var shard=Assets.MeshObject(Visual,"Herald crescent",Assets.Crescent,Assets.Bone,Quaternion.Euler(0,a,0)*new Vector3(.5f,-.2f,0)).transform;
                shard.localScale=Vector3.one*.62f;shard.localRotation=Quaternion.Euler(-28,a,45);
            }
            foreach(var r in Visual.GetComponentsInChildren<MeshRenderer>())r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            AttachHit(Visual.gameObject,.67f);AttachHit(eye.gameObject,.2f,true);
        }
        protected override void OnSpawn(){phase=0;fired=false;charge=Vector3.forward;side=Game.Random.Sign();}
        protected override void Step(float dt){
            float previous=phase;phase=(phase+dt)%6.2f;if(phase<previous)fired=false;
            Vector3 p=transform.position,target=Game.Player.transform.position,gap=target-p;gap.y=0;
            Vector3 direction=gap.sqrMagnitude>.001f?gap.normalized:Vector3.forward;
            if(previous<2.4f&&phase>=2.4f)charge=direction;
            if(previous<3.6f&&phase>=3.6f&&!fired){fired=true;Game.Pool.CastBolt(this);}
            if(Charging)p+=charge*(10.5f*dt);
            else if(!WindingUp&&phase<2.4f)p+=(direction*Mathf.Clamp((gap.magnitude-8f)*.4f,-1f,2.4f)+Vector3.Cross(Vector3.up,direction)*side*1.1f)*dt;
            Vector2 flat=Vector2.ClampMagnitude(new Vector2(p.x,p.z),Game.MovementLimit(21.3f));
            transform.position=new Vector3(flat.x,Game.ArenaGround(flat.x,flat.y)+1.20f+(Game.Player.ReduceMotion?0:Mathf.Sin(Age*2.5f)*.08f),flat.y);
            Face(target+Vector3.up*.9f,dt,5f);
            eye.localScale=Vector3.one*(WindingUp?.70f:.46f);
            if(!Game.Player.ReduceMotion)crown.Rotate(0,40*side*dt,0,Space.Self);
        }
        protected override bool CanContact(Vector3 player,Vector3 from)=>Charging&&base.CanContact(player,from);
    }
}
