using UnityEngine;
namespace EmberArena
{
    public sealed class SpiderEgg:EnemyBase
    {
        protected override Sfx Voice=>Sfx.SpawnBass;
        protected override float HP=>1;
        protected override float HitRadius=>.3f;
        protected override void Build(){var body=Part(PrimitiveType.Sphere,"Pulsing egg",Assets.Violet,Vector3.zero,new Vector3(.43f,.61f,.43f));MainRenderer=body.GetComponent<Renderer>();AttachHit(Visual.gameObject,.3f);}
        protected override void OnSpawn(){Visual.localScale=Vector3.one;}
        protected override void Step(float dt){Visual.localScale=Vector3.one*(1+Mathf.Sin(Age*8)*.16f);if(Age>6.5f){Vector3 p=transform.position;Game.Pool.ReturnEnemy(this);Game.Pool.SpawnEnemy(EnemyKind.Spiderling,p+Vector3.up*.3f);Game.Pool.SpawnEnemy(EnemyKind.Spiderling,p+Vector3.right*.45f+Vector3.up*.3f);}}
    }
}
