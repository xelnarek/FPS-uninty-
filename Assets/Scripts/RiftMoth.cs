using UnityEngine;
namespace EmberArena
{
    // An airborne ambusher: broad wings flare before a straight, committed
    // dive, then fold while it climbs back. No steering during the strike.
    public sealed class RiftMoth : EnemyBase
    {
        Transform core;
        GroundCircle landing;
        readonly Transform[] wings=new Transform[2],tips=new Transform[2];
        Vector3 divePoint,diveFrom;
        float cycle,side;
        protected override float HP=>4;
        protected override int Drops=>3;
        protected override float HitRadius=>.74f;
        protected override Sfx Voice=>Sfx.SquidLoop;
        public override bool WindingUp=>Armed&&cycle>=2.6f&&cycle<3.45f;
        public override Vector3 Aim=>core?core.position:transform.position;
        protected override void Build(){
            landing=new GroundCircle(transform,"Locked dive destination",Assets.ProjectileGreen,.052f);
            var thorax=Assets.MeshObject(Visual,"Moth segmented thorax",Assets.MothShell,Assets.SpiderPlating,Vector3.zero);
            MainRenderer=thorax.GetComponent<Renderer>();
            core=Assets.MeshObject(Visual,"Viridian eye",Assets.Gem,Assets.ProjectileGreen,new Vector3(0,.12f,.4f)).transform;
            core.localScale=Vector3.one*1.35f;
            AttachHit(Visual.gameObject,.58f);
            AttachHit(core.gameObject,.18f,true);
            for(int i=0;i<2;i++){
                float sign=i==0?-1:1;
                var pivot=wings[i]=new GameObject("Wing hinge").transform;pivot.SetParent(Visual,false);pivot.localPosition=new Vector3(sign*.19f,.04f,0);
                var wing=Assets.MeshObject(pivot,"Corrugated chitin wing",i==0?Assets.MothWingLeft:Assets.MothWingRight,Assets.SquidPlating,Vector3.zero).transform;
                wing.localRotation=Quaternion.Euler(0,0,sign*7);
                var rib=Assets.MeshObject(pivot,"Ivory wing rib",Assets.Dagger,Assets.Bone,new Vector3(sign*.59f,0,-.17f)).transform;
                rib.localRotation=Quaternion.Euler(sign*90,0,-sign*70);rib.localScale=new Vector3(.65f,2.1f,.65f);
                tips[i]=Assets.MeshObject(pivot,"Wing signal",Assets.Gem,Assets.ProjectileGreen,new Vector3(sign*1.38f,0,.12f)).transform;
                tips[i].localScale=Vector3.one*.64f;
            }
        }
        protected override void OnSpawn(){
            landing.Hide();cycle=0;side=Game.Random.Sign();diveFrom=divePoint=transform.position;
            Visual.localRotation=Quaternion.identity;Visual.localScale=Vector3.one;
            for(int i=0;i<2;i++)wings[i].localRotation=Quaternion.identity;
        }
        protected override bool CanContact(Vector3 player,Vector3 from)=>cycle>=3.45f&&cycle<4.2f&&base.CanContact(player,from);
        protected override void Step(float dt){
            float old=cycle;cycle=(cycle+dt)%5.6f;
            Vector3 p=transform.position,target=Game.Player.transform.position;
            Vector3 toward=target-p;toward.y=0;float gap=toward.magnitude;
            Vector3 dir=gap>.01f?toward/gap:Vector3.forward,orbit=Vector3.Cross(Vector3.up,dir)*side;
            if(old<2.6f&&cycle>=2.6f){
                diveFrom=p;diveFrom.y-=Game.ArenaGround(p.x,p.z);
                // The tell locks a landing point; a lateral move always evades it.
                var offset=Vector2.ClampMagnitude(new Vector2(target.x-p.x,target.z-p.z),8.6f);
                var xy=Vector2.ClampMagnitude(new Vector2(p.x+offset.x,p.z+offset.y),Game.MovementLimit(21.6f));
                divePoint=new Vector3(xy.x,.84f,xy.y);
                landing.Draw(Game,divePoint,HitRadius);
                Game.Audio.Play(Sfx.SpiderHop,p,.62f,1.24f);
            }
            if(old<4.2f&&cycle>=4.2f)landing.Hide();
            bool tell=WindingUp,dive=cycle>=3.45f&&cycle<4.2f;
            if(tell){p=diveFrom; p.y+=Mathf.Sin((cycle-2.6f)*Mathf.PI/.85f)*.16f;Face(divePoint+Vector3.up*Game.ArenaGround(divePoint.x,divePoint.z),dt,8);}
            else if(dive){
                float t=Mathf.Clamp01((cycle-3.45f)/.75f);
                p=Vector3.Lerp(diveFrom,divePoint,t*t*(3-2*t));Face(divePoint+Vector3.up*Game.ArenaGround(divePoint.x,divePoint.z)+dir*.2f,dt,10);
            }else if(cycle>=4.2f){
                float t=Mathf.Clamp01((cycle-4.2f)/1.4f);p=divePoint+orbit*t*1.8f;p.y=Mathf.Lerp(.84f,2.9f,t*t);Face(target,dt,4);
            }else{
                p+=(dir*Mathf.Clamp((gap-7.5f)*.65f,-2.0f,5f)+orbit*3.1f)*dt;
                p.y=2.9f+Mathf.Sin(Age*3.2f)*.21f;Face(target+Vector3.up*1.8f,dt,6);
            }
            var flat=Vector2.ClampMagnitude(new Vector2(p.x,p.z),Game.MovementLimit(21.6f));
            transform.position=new Vector3(flat.x,Game.ArenaGround(flat.x,flat.y)+p.y,flat.y);
            Visual.localRotation=Quaternion.Euler(dive?24:0,0,tell?0:Mathf.Sin(Age*5)*11*side);
            for(int i=0;i<2;i++){
                float sign=i==0?-1:1;
                wings[i].localRotation=Quaternion.Euler(0,sign*(dive?48:0),sign*(tell?-8:dive?42:Mathf.Sin(Age*10)*39));
                tips[i].localScale=Vector3.one*(tell?1.2f+.17f*Mathf.Sin(Age*25):.64f);
            }
            core.localScale=Vector3.one*(tell?1.55f:1.35f);
        }
    }
}
