using UnityEngine;
namespace EmberArena
{
    public sealed class SquidEnemy : EnemyBase
    {
        Transform crystal;readonly Transform[] tentacles=new Transform[6];Transform mantle;
        float nextSpawn,angle,shotAt,orbitRadius;
        protected override Sfx Voice=>Sfx.SquidLoop;
        protected override float HP=>5;
        protected override int Drops=>3;
        protected override float HitRadius=>1.3f;
        public override Vector3 Aim=>crystal?crystal.position:transform.position;
        protected override void Build()
        {
            var shell=Assets.MeshObject(Visual,"Ringed ancient mantle",Assets.SquidShell,Assets.SquidPlating,Vector3.zero);MainRenderer=shell.GetComponent<Renderer>();mantle=shell.transform;AttachHit(Visual.gameObject,.65f);
            for(int i=0;i<6;i++){float a=i*Mathf.PI/3;var limb=Assets.MeshObject(Visual,"Tapered tentacle",Assets.Tendril,Assets.Ash,new Vector3(Mathf.Cos(a)*.38f,-.89f,Mathf.Sin(a)*.38f));limb.transform.localRotation=Quaternion.Euler(20,0,i*35);tentacles[i]=limb.transform;
                var rib=Assets.MeshObject(Visual,"Mantle ridge",Assets.Dagger,Assets.Verdigris,new Vector3(Mathf.Cos(a)*.52f,.25f,Mathf.Sin(a)*.52f));rib.transform.localScale=new Vector3(1.6f,1.9f,1.6f);}
                        for(int j=0;j<3;j++){var collar=Assets.MeshObject(Visual,"Organic gill folds",Assets.IrisRim,Assets.Metal,new Vector3(0,-.55f+j*.13f,0));collar.transform.localScale=new Vector3(.43f+j*.08f,.50f,.37f+j*.068f);}
            var comb=Assets.MeshObject(Visual,"Crest of the drowned",Assets.ShardSpine,Assets.Metal,Vector3.up*.38f);
            comb.transform.localRotation=Quaternion.Euler(-18,90,0);
            var core=Assets.MeshObject(Visual,"Vulnerable crystal",Assets.Gem,Assets.Amber,new Vector3(.89f,.08f,0));core.transform.localScale=Vector3.one*1.5f;crystal=core.transform;// Body hitbox deflects; crystal has a separate weak volume.
            var socket=Assets.MeshObject(Visual,"Crystal carapace rim",Assets.Ring,Assets.Obsidian,new Vector3(.84f,.08f,0));socket.transform.localRotation=Quaternion.Euler(0,0,90);socket.transform.localScale=Vector3.one*.46f;
            var weak=new GameObject("Crystal weak");weak.transform.SetParent(Visual,false);weak.transform.localPosition=crystal.localPosition;AttachHit(weak,.34f,true);
            RetroAssets.Glow(core.transform,new Color(1,.43f,.08f),6,1.7f);
        }
        protected override void OnSpawn(){orbitRadius=new Vector2(transform.position.x,transform.position.z).magnitude;shotAt=9;nextSpawn=3f+Game.Random.Range(.2f,1.6f);angle=Mathf.Atan2(transform.position.z,transform.position.x);}
        protected override bool Damage(float amount,EnemyHitbox box)
        {
            if(box==null||!box.isWeakPoint)return false;
            Game.Audio.Play(Sfx.HitTick,box.transform.position,.48f,1+(5-Health)*.1f);return base.Damage(amount,box);
        }
        public override void Hit(float amount,EnemyHitbox box,Vector3 where)
        {
            if(box==null||!box.isWeakPoint){Deflect(where);return;}
            base.Hit(amount,box,where);
        }
        protected override void Step(float dt)
        {
            if(Game.GameTime>18&&Age>=shotAt)shotAt=Age+(Game.Pool.CastBolt(this)?11f:1.5f);
            angle+=.03f*dt;
            orbitRadius=Game.WideCampaignArena?Mathf.MoveTowards(orbitRadius,25f,2.5f*dt):21.5f;
            float x=Mathf.Cos(angle)*orbitRadius,z=Mathf.Sin(angle)*orbitRadius;
            transform.position=new Vector3(x,Game.ArenaGround(x,z)+2.3f+Mathf.Sin(Age*1.3f)*.35f,z);
            transform.Rotate(0,25*dt,0);mantle.localScale=new Vector3(1+.05f*Mathf.Sin(Age*3),1,1);for(int i=0;i<tentacles.Length;i++)tentacles[i].localRotation=Quaternion.Euler(22+Mathf.Sin(Age*5+i)*19,0,i*35+Mathf.Cos(Age*3+i)*8);
            if(Age>=nextSpawn){nextSpawn=Age+Game.Random.Range(11f,14.5f);for(int i=0;i<(Game.GameTime<60?2:3);i++)Game.Pool.TrySummon(EnemyKind.SkullI,transform.position+ArenaRandomVectors.InsideUnitSphere(Game.Random)*1.25f);}
        }
    }
}
