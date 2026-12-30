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
            var flat=Vector2.ClampMagnitude(new Vector2(p.x,p.z),21.6f);
            p.x=flat.x;p.z=flat.y;p.y=1.5f+(Game.Player.ReduceMotion?0:Mathf.Sin(Age*2.7f)*.12f);
            transform.position=p;Face(target+Vector3.up*1.2f,dt,7f);
            if(phase>=4.2f&&!fired){fired=true;Game.Pool.CastBolt(this);}
            if(shell&&!Game.Player.ReduceMotion)shell.localRotation=Quaternion.Euler(0,0,tell?0:Mathf.Sin(Age*2)*4*side);
            eye.localScale=Vector3.one*(tell?.7f:.45f);
        }
    }
}
