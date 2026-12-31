using UnityEngine;
namespace EmberArena
{
    public sealed class GemPickup:MonoBehaviour
    {
        GameLoopManager game;Light glow;Vector3 velocity;public int PoolIndex {get;set;}=-1;
        public void Setup(GameLoopManager owner,RetroAssets assets)
        {
            game=owner;assets.MeshObject(transform,"Gem",assets.Gem,assets.Ember,Vector3.zero);glow=RetroAssets.Glow(transform,new Color(1,.03f,.025f),2.6f,.85f);gameObject.SetActive(false);
        }
        public void Spawn(Vector3 p)
        {transform.position=p;velocity=ArenaRandomVectors.InsideUnitSphere(game.Random)*2.7f+Vector3.up*2.6f;gameObject.SetActive(true);}
        public void Push(Vector3 v){velocity+=v;}
        public void Tick(float dt)
        {
            Vector3 p=transform.position;var target=game.Player.transform.position+Vector3.up*.92f;var diff=target-p;
            float magnet=(game.Relics.MagnetRadius+(game.Profile.Magnet+game.ArenaEvents.MagnetBonus)*game.Relics.MagnetScale)*game.Sanity.MagnetScale;
            if(game.Player.Weapon.AttractGems&&diff.sqrMagnitude<magnet*magnet)velocity+=diff.normalized*dt*(14+Mathf.Max(0,magnet-1-diff.magnitude)*3)*game.Relics.MagnetAcceleration;
            else velocity.y-=18f*dt;
            velocity=Vector3.ClampMagnitude(velocity,17);p+=velocity*dt;
            if(game.WideCampaignArena){float x=p.x,z=p.z;if(game.ClampArena(ref x,ref z)){p.x=x;p.z=z;var outward=new Vector3(x,0,z).normalized;float v=Vector3.Dot(velocity,outward);if(v>0)velocity-=outward*v;}}
            float ground=game.ArenaGround(p.x,p.z)+.18f;
            if(p.y<ground&&game.AtArenaFloor(p.x,p.z)&&velocity.y<0){p.y=ground;velocity.y=-velocity.y*.32f;velocity.x*=Mathf.Max(0,1-7*dt);velocity.z*=Mathf.Max(0,1-7*dt);}
            transform.position=p;transform.Rotate(43*dt,91*dt,17*dt);
            if(ArenaRules.FallDeath(p.y)){game.Pool.ReturnGem(this);return;}
            if((target-p).sqrMagnitude<.55f*.55f&&game.Player.Weapon.AttractGems){game.CollectGem(p);game.Pool.ReturnGem(this);}
        }
    }
}
