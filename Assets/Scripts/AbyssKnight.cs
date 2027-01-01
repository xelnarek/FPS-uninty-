using UnityEngine;
namespace EmberArena
{
    // The abyssal sentinel protects its front with a curved shield of chitin; the luminous rear core is vulnerable.
    public sealed class AbyssKnight:EnemyBase
    {
        Transform shield,core;float cycle;Vector3 dashDirection;bool guardOpen;
        protected override float HP=>8f;protected override int Drops=>5;protected override float HitRadius=>.72f;protected override Sfx Voice=>Sfx.CentipedeLoop;
        public override bool WindingUp=>Armed&&cycle>=2.2f&&cycle<3.1f;public override Vector3 Aim=>transform.position+Vector3.up*.25f;
        protected override void Build(){
            var shell=Assets.MeshObject(Visual,"Obsidian sentinel carapace",Assets.KnightShell,Assets.KnightPlating,Vector3.zero);shell.transform.localScale=new Vector3(.68f,.84f,.67f);MainRenderer=shell.GetComponent<Renderer>();
            var head=Assets.MeshObject(Visual,"Ivory sentinel mask",Assets.SkullShell,Assets.RelicElite,new Vector3(0,.68f,.08f));head.transform.localScale=Vector3.one*.64f;
            shield=new GameObject("Directional eldritch guard").transform;shield.SetParent(Visual,false);shield.localPosition=new Vector3(0,.08f,.48f);
            // The one-piece authored guard replaces five shell renderers; same animated pivot, no collider.
            if(Assets.KnightGuardShell)Assets.MeshObject(shield,"Carved sentinel guard",Assets.KnightGuardShell,Assets.KnightGuardPlating,Vector3.zero);
            else for(int i=-2;i<=2;i++){var plate=Assets.MeshObject(shield,"Layered chitin shield",Assets.SpiderShell,Assets.Metal,new Vector3(i*.22f,0,-Mathf.Abs(i)*.07f));plate.transform.localScale=new Vector3(.23f,.65f,.14f);plate.transform.localRotation=Quaternion.Euler(0,i*17,0);}
            var sigil=Assets.MeshObject(shield,"Guard seal",Assets.IrisRim,Assets.ProjectileCyan,new Vector3(0,.02f,.15f));sigil.transform.localScale=Vector3.one*.45f;sigil.transform.localRotation=Quaternion.Euler(90,0,0);
            core=Assets.MeshObject(Visual,"Exposed rear soul",Assets.Gem,Assets.ProjectileCyan,new Vector3(0,.21f,-.58f)).transform;core.localScale=Vector3.one*1.35f;AttachHit(Visual.gameObject,.75f);AttachHit(core.gameObject,.26f,true);
            for(int i=-1;i<=1;i+=2){var horn=Assets.MeshObject(Visual,"Shoulder ivory thorn",Assets.Tendril,Assets.Bone,new Vector3(i*.45f,.34f,0));horn.transform.localScale=Vector3.one*.72f;horn.transform.localRotation=Quaternion.Euler(0,0,i*35);}
        }
        protected override void OnSpawn(){cycle=0;guardOpen=false;dashDirection=Vector3.forward;shield.localRotation=Quaternion.identity;Visual.localRotation=Quaternion.identity;}
        public override void Hit(float amount,EnemyHitbox box,Vector3 position){
            if(!Armed){base.Hit(amount,box,position);return;}
            var radial=position-transform.position;radial.y=0;float dot=radial.sqrMagnitude<.0001f?0:Vector3.Dot(transform.forward,radial.normalized);
            float guard=TacticalRules.Guard(dot,box!=null&&box.isWeakPoint,guardOpen||box==null);if(guard<1)Deflect(position);base.Hit(amount*guard,box,position);
        }
        protected override void Step(float dt){
            float old=cycle;cycle=(cycle+dt)%5.1f;var p=transform.position;var player=Game.Player.transform.position;var delta=player-p;delta.y=0;float distance=delta.magnitude;var towards=distance>.001f?delta/distance:transform.forward;
            if(old<2.2f&&cycle>=2.2f){dashDirection=towards;Game.Audio.Play(Sfx.SpiderHop,p,.72f,.59f);}
            guardOpen=cycle>=3.1f&&cycle<4.4f;
            if(cycle>=2.2f&&cycle<3.1f){Face(p+dashDirection,dt,9);}
            else if(cycle>=3.1f&&cycle<3.6f){p+=dashDirection*dt*12.5f;Face(p+dashDirection,dt,9);}
            else if(cycle>=3.6f&&cycle<4.4f){p+=dashDirection*dt*.7f;}
            else{p+=towards*Mathf.Min(3.2f,distance)*dt;Face(player+Vector3.up*1.25f,dt,3.8f);}
            var xy=Vector2.ClampMagnitude(new Vector2(p.x,p.z),Game.MovementLimit(21.4f));transform.position=new Vector3(xy.x,Game.ArenaGround(xy.x,xy.y)+1.25f+Mathf.Sin(Age*4)*.045f,xy.y);
            shield.localRotation=Quaternion.Slerp(shield.localRotation,Quaternion.Euler(0,guardOpen?70:0,WindingUp?7:0),Mathf.Min(1,dt*9));core.localScale=Vector3.one*(guardOpen?1.65f:1.35f);
        }
    }
}