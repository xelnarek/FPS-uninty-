using UnityEngine;
namespace EmberArena
{
    // Unstable magical creature: close proximity starts a committed warning. The blast gives no kill credit.
    public sealed class Shatterling:EnemyBase
    {
        Transform heart;GroundCircle radiusRing;float fuse;Vector3 locked;
        protected override float HP=>2.8f;protected override int Drops=>2;protected override float HitRadius=>.56f;protected override Sfx Voice=>Sfx.SkullLoop;
        public override bool WindingUp=>Armed&&fuse>0;public override Vector3 Aim=>heart?heart.position:transform.position;
        protected override void Build(){
            var body=Assets.MeshObject(Visual,"Splintered volcanic shell",Assets.ShatterlingShell,Assets.ShatterlingPlating,Vector3.zero);body.transform.localScale=new Vector3(.66f,.66f,.66f);MainRenderer=body.GetComponent<Renderer>();
            heart=Assets.MeshObject(Visual,"Cracked fire core",Assets.Gem,Assets.ProjectileEmber,new Vector3(0,.12f,.33f)).transform;heart.localScale=Vector3.one*1.55f;AttachHit(Visual.gameObject,.55f);AttachHit(heart.gameObject,.19f,true);
            for(int i=0;i<6;i++){float a=i*60*Mathf.Deg2Rad;var spike=Assets.MeshObject(Visual,"Radial glass splinter",Assets.Dagger,Assets.Bone,new Vector3(Mathf.Sin(a)*.35f,.04f,Mathf.Cos(a)*.35f));spike.transform.localRotation=Quaternion.Euler(65,i*60,0);spike.transform.localScale=Vector3.one*.85f;}
            radiusRing=new GroundCircle(transform,"Committed blast radius",Assets.ProjectileEmber,.065f);
        }
        protected override void OnSpawn(){fuse=0;locked=transform.position;radiusRing.Hide();Visual.localScale=Vector3.one;heart.localScale=Vector3.one*1.55f;}
        protected override bool CanContact(Vector3 player,Vector3 from)=>false;
        protected override void Step(float dt){
            var player=Game.Player.transform.position;var p=transform.position;var delta=player-p;delta.y=0;float distance=delta.magnitude;
            if(fuse>0){
                fuse-=dt;transform.position=locked;
                float size=1+.22f*(1-Mathf.Clamp01(fuse/.9f));Visual.localScale=Vector3.one*size;heart.localScale=Vector3.one*(1.55f+(.9f-fuse)*1.6f);
                if(fuse<=0){radiusRing.Hide();Game.Pool.Impact(locked,Assets.ProjectileEmber,2.4f);Game.Pool.DeathBurst(locked,Kind,false);Game.Audio.Play(Sfx.EnemyDeath,locked,.85f,.63f);int damage=TacticalRules.Blast(distance);if(damage>0)Game.EnemyContact(locked,damage);Game.Pool.ReturnEnemy(this);}return;
            }
            if(distance<2.8f){fuse=.90f;locked=p;radiusRing.Draw(Game,locked,TacticalRules.BlastRadius);Game.Audio.Play(Sfx.SpiderHop,p,.78f,.72f);return;}
            p+=delta.normalized*dt*6.2f;p.y=.88f+Mathf.Sin(Age*9)*.13f;var xy=Vector2.ClampMagnitude(new Vector2(p.x,p.z),Game.MovementLimit(21.8f));transform.position=new Vector3(xy.x,Game.ArenaGround(xy.x,xy.y)+p.y,xy.y);Face(player+Vector3.up*.6f,dt,9);
        }
    }
}