using UnityEngine;
namespace EmberArena
{
    // A ponderous armored abyssal creature. Bait its charge and strike its exposed gem.
    public sealed class MawEnemy:EnemyBase
    {
        Transform core,upper,lower;
        readonly Transform[] feet=new Transform[4];
        float cycle;
        Vector3 charge;
        bool exposed;
        protected override float HP=>7;
        protected override int Drops=>4;
        protected override float HitRadius=>.84f;
        protected override Sfx Voice=>Sfx.CentipedeLoop;
        public override bool WindingUp=>Armed&&cycle>=2.1f&&cycle<2.85f;
        public override Vector3 Aim=>core?core.position:transform.position;
        protected override void Build(){
            var shell=Assets.MeshObject(Visual,"Ancient shell",Assets.MawShell,Assets.MawPlating,Vector3.zero);
            shell.transform.localScale=new Vector3(1.25f,1.18f,1.45f);MainRenderer=shell.GetComponent<Renderer>();
            AttachHit(Visual.gameObject,.66f);
            upper=new GameObject("Upper jaw").transform;upper.SetParent(Visual,false);upper.localPosition=new Vector3(0,.19f,.42f);
            lower=new GameObject("Lower jaw").transform;lower.SetParent(Visual,false);lower.localPosition=new Vector3(0,-.17f,.42f);
            foreach(var jaw in new[]{upper,lower}){
                var plate=Assets.MeshObject(jaw,"Chitin palate",Assets.Crescent,Assets.Metal,Vector3.forward*.18f);
                plate.transform.localScale=new Vector3(1.45f,.85f,1.1f);
                for(int i=-2;i<=2;i++){var tooth=Assets.MeshObject(jaw,"Ivory fang",Assets.Dagger,Assets.Bone,new Vector3(i*.15f,jaw==upper?-.1f:.1f,.38f));tooth.transform.localRotation=Quaternion.Euler(jaw==upper?180:0,0,i*7);tooth.transform.localScale=new Vector3(.75f,.63f,.75f);}
            }
            core=Assets.MeshObject(Visual,"Runic maw heart",Assets.Gem,Assets.ProjectileAmber,new Vector3(0,0,.91f)).transform;
            core.localScale=Vector3.one*1.4f;
            var target=new GameObject("Maw weak heart");target.transform.SetParent(Visual,false);target.transform.localPosition=core.localPosition;AttachHit(target,.26f,true);
            for(int i=0;i<4;i++){float side=i<2?-1:1;feet[i]=Assets.MeshObject(Visual,"Jointed claw",Assets.Tendril,Assets.Verdigris,new Vector3(side*.53f,-.39f,(i%2==0?-.44f:.3f))).transform;feet[i].localScale=new Vector3(.9f,.75f,.9f);}
        }
        protected override void OnSpawn(){cycle=0;charge=Vector3.zero;exposed=false;Pose(0);}
        void Pose(float open){upper.localRotation=Quaternion.Euler(-33*open,0,0);lower.localRotation=Quaternion.Euler(37*open,0,0);core.localScale=Vector3.one*Mathf.Lerp(.45f,1.5f,open);}
        public override void Hit(float amount,EnemyHitbox box,Vector3 where){
            if(!Active)return;
            if(!exposed||box==null||!box.isWeakPoint){Deflect(where);return;}
            base.Hit(amount,box,where);
        }
        protected override void Step(float dt){
            float prior=cycle;cycle=(cycle+dt)%5.2f;
            Vector3 p=transform.position,target=Game.Player.transform.position;
            Vector3 diff=target-p;diff.y=0;Vector3 dir=diff.sqrMagnitude>.001f?diff.normalized:Vector3.forward;
            if(prior<2.1f&&cycle>=2.1f){charge=dir;Game.Audio.Play(Sfx.SpiderHop,p,.7f,.63f);}
            bool windup=WindingUp,lunging=cycle>=2.85f&&cycle<3.43f;
            exposed=cycle>=3.43f;
            float speed=windup?.15f:lunging?9.8f:exposed?.65f:2.7f;
            Vector3 travel=windup||lunging?charge:dir;
            p+=travel*speed*dt;Vector2 flat=Vector2.ClampMagnitude(new Vector2(p.x,p.z),Game.MovementLimit(22));
            p=new Vector3(flat.x,Game.ArenaGround(flat.x,flat.y)+.77f+Mathf.Abs(Mathf.Sin(Age*7))*.045f,flat.y);transform.position=p;
            Face(p+travel,dt,lunging?18:5);
            Pose(exposed?1:windup?.25f:0);
            for(int i=0;i<feet.Length;i++)feet[i].localRotation=Quaternion.Euler(13*Mathf.Sin(Age*(lunging?17:8)+i*1.57f),0,(i<2?-1:1)*27);
        }
    }
}
