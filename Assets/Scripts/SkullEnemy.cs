using UnityEngine;
namespace EmberArena
{
    public sealed class SkullEnemy : EnemyBase
    {
        Vector3 velocity,dodge;
        float nextDodge;
        bool elite;
        protected override float HP=>elite?2:1;
        protected override int Drops=>elite?1:0;
        protected override float HitRadius=>.68f;
        protected override void Build()
        {
            elite=Kind==EnemyKind.SkullII;
            var head=Part(PrimitiveType.Sphere,elite?"Horned skull":"Skull",elite?Assets.Ash:Assets.Bone,Vector3.zero,new Vector3(.74f,.85f,.68f));
            MainRenderer=head.GetComponent<Renderer>();
            Part(PrimitiveType.Cube,"Jaw",Assets.Bone,new Vector3(0,-.32f,.11f),new Vector3(.47f,.2f,.37f));
            for(int i=-1;i<=1;i+=2){Part(PrimitiveType.Sphere,"Eye",Assets.Ember,new Vector3(i*.15f,.08f,.32f),new Vector3(.135f,.14f,.08f));if(elite){var horn=Part(PrimitiveType.Capsule,"Horn",Assets.Metal,new Vector3(i*.31f,.42f,0),new Vector3(.10f,.26f,.10f));horn.transform.localRotation=Quaternion.Euler(0,0,i*35);}}
            AttachHit(Visual.gameObject,.45f);
        }
        protected override void OnSpawn(){velocity=dodge=Vector3.zero;nextDodge=0;}
        protected override void Step(float dt)
        {
            var target=Game.Player.transform.position+Vector3.up*1.25f;Vector3 dir=(target-transform.position).normalized;
            if(elite&&Age>=nextDodge){nextDodge=Age+.15f;if(Game.Pool.TryIncoming(transform.position,2.1f,out var incoming)){dodge=Vector3.Cross(Vector3.up,incoming).normalized*(Random.value>.5f?1f:-1f);}}
            dodge=Vector3.MoveTowards(dodge,Vector3.zero,dt*1.7f);
            velocity=Vector3.MoveTowards(velocity,(dir+dodge*.75f).normalized*(elite?7.4f:4.7f),dt*18f);
            transform.position+=velocity*dt;Face(target,dt);
        }
    }
}
