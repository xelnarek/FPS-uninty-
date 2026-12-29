using UnityEngine;
namespace EmberArena
{
    public sealed class SkullEnemy : EnemyBase
    {
        Vector3 velocity,dodge;
        float nextDodge;
        bool elite;Transform jaw;
        protected override float HP=>elite?2:1;
        protected override int Drops=>elite?1:0;
        protected override float HitRadius=>.68f;
        protected override void Build()
        {
            elite=Kind==EnemyKind.SkullII;
            var head=Assets.MeshObject(Visual,elite?"Horned skull":"Ossuary skull",Assets.SkullShell,elite?Assets.Ash:Assets.Bone,Vector3.zero);
            MainRenderer=head.GetComponent<Renderer>();
            jaw=new GameObject("Jaw hinge").transform;jaw.SetParent(Visual,false);jaw.localPosition=new Vector3(0,-.26f,.11f);
            Assets.Primitive(jaw,PrimitiveType.Sphere,"Sculpted jawbone",Assets.Bone,new Vector3(0,-.07f,.04f),new Vector3(.47f,.17f,.36f));
            for(int i=-2;i<=2;i++){var tooth=Assets.MeshObject(jaw,"Tapered lower tooth",Assets.Dagger,Assets.Bone,new Vector3(i*.077f,.027f,.18f));tooth.transform.localScale=new Vector3(.31f,.18f,.31f);var upper=Part(PrimitiveType.Sphere,"Upper tooth",Assets.Bone,new Vector3(i*.078f,-.245f,.29f),new Vector3(.055f,.09f,.055f));}
            Part(PrimitiveType.Sphere,"Nose recess",Assets.Obsidian,new Vector3(0,-.12f,.33f),new Vector3(.10f,.12f,.06f));
            for(int i=-1;i<=1;i+=2){Part(PrimitiveType.Sphere,"Eye socket",Assets.Obsidian,new Vector3(i*.15f,.08f,.31f),new Vector3(.23f,.22f,.13f));Part(PrimitiveType.Sphere,"Eye",elite?Assets.Violet:Assets.Ember,new Vector3(i*.15f,.08f,.385f),new Vector3(.105f,.11f,.08f));if(elite){var horn=Assets.MeshObject(Visual,"Curved horn",Assets.Tendril,Assets.Metal,new Vector3(i*.31f,.48f,0));horn.transform.localScale=new Vector3(.6f,.68f,.6f);horn.transform.localRotation=Quaternion.Euler(0,0,180+i*25);}}
            AttachHit(Visual.gameObject,.45f);
        }
        protected override void OnSpawn(){velocity=dodge=Vector3.zero;nextDodge=0;jaw.localRotation=Quaternion.identity;}
        protected override void Step(float dt)
        {
            var target=Game.Player.transform.position+Vector3.up*1.25f;Vector3 dir=(target-transform.position).normalized;
            if(elite&&Age>=nextDodge){nextDodge=Age+.15f;if(Game.Pool.TryIncoming(transform.position,2.1f,out var incoming)){dodge=Vector3.Cross(Vector3.up,incoming).normalized*(Random.value>.5f?1f:-1f);}}
            dodge=Vector3.MoveTowards(dodge,Vector3.zero,dt*1.7f);
            velocity=Vector3.MoveTowards(velocity,(dir+dodge*.75f).normalized*(elite?7.4f:4.7f),dt*18f);
            transform.position+=velocity*dt;Face(target,dt);jaw.localRotation=Quaternion.Euler(12+Mathf.Sin(Age*(elite?17:11))*11,0,0);
        }
    }
}
