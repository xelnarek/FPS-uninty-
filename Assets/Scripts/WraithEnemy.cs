using UnityEngine;
namespace EmberArena
{
    // A lantern-wraith stalks at range. It uses the same bounded, telegraphed bolt pool as the Oracle.
    public sealed class WraithEnemy:EnemyBase
    {
        Transform crown,lantern;
        readonly Transform[] shrouds=new Transform[5];
        float fireAt,orbitSide,desiredSide,reactAt;
        protected override float HP=>3;
        protected override int Drops=>2;
        protected override float HitRadius=>.52f;
        protected override Sfx Voice=>Sfx.SquidLoop;
        protected override void Build(){
            var cloak=Assets.MeshObject(Visual,"Veiled mantle",Assets.SquidShell,Assets.Obsidian,Vector3.zero);
            cloak.transform.localScale=new Vector3(.74f,.85f,.74f);MainRenderer=cloak.GetComponent<Renderer>();
            lantern=Assets.MeshObject(Visual,"Cold lantern",Assets.Gem,Assets.ProjectileCyan,new Vector3(0,.1f,.49f)).transform;
            lantern.localScale=Vector3.one*1.55f;
            crown=Assets.MeshObject(Visual,"Spectral crown",Assets.IrisRim,Assets.Verdigris,new Vector3(0,.65f,.06f)).transform;
            crown.localRotation=Quaternion.Euler(84,0,0);crown.localScale=Vector3.one*.77f;
            for(int i=0;i<shrouds.Length;i++){
                float a=i*72*Mathf.Deg2Rad;
                shrouds[i]=Assets.MeshObject(Visual,"Frayed shroud",Assets.Tendril,Assets.Verdigris,new Vector3(Mathf.Cos(a)*.35f,-.5f,Mathf.Sin(a)*.35f)).transform;
                shrouds[i].localScale=new Vector3(.65f,1.08f,.65f);
            }
            AttachHit(Visual.gameObject,.58f);
        }
        protected override void OnSpawn(){fireAt=2.4f;orbitSide=desiredSide=Game.Random.Sign();reactAt=2.5f;crown.localRotation=Quaternion.Euler(84,0,0);}
        protected override void Step(float dt){
            Vector3 p=transform.position, target=Game.Player.transform.position;
            Vector3 toward=target-p;toward.y=0;float distance=toward.magnitude;
            Vector3 dir=distance>.001f?toward/distance:Vector3.forward;
            var fromEye=p-Game.Player.View.transform.position;
            float aim=fromEye.sqrMagnitude>.001f?Vector3.Dot(Game.Player.View.transform.forward,fromEye.normalized):0;
            if(EnemyTacticsRules.WraithFeint(aim,distance,Age,reactAt)){
                desiredSide=-desiredSide;reactAt=Age+Game.Random.Range(3.2f,4.6f);
            }
            orbitSide=Mathf.MoveTowards(orbitSide,desiredSide,dt*1.6f);
            Vector3 orbit=Vector3.Cross(Vector3.up,dir)*orbitSide;
            float approach=Mathf.Clamp((distance-10f)*.38f,-1.7f,3.8f);
            p+=(dir*approach+orbit*2.7f)*dt;
            Vector2 flat=Vector2.ClampMagnitude(new Vector2(p.x,p.z),Game.MovementLimit(21.3f));
            transform.position=new Vector3(flat.x,Game.ArenaGround(flat.x,flat.y)+2.4f+Mathf.Sin(Age*2.2f)*.43f,flat.y);
            Face(target+Vector3.up*1.2f,dt,4);
            crown.Rotate(0,0,65*orbitSide*dt,Space.Self);
            lantern.localScale=Vector3.one*(1.4f+.15f*Mathf.Sin(Age*5));
            for(int i=0;i<shrouds.Length;i++)shrouds[i].localRotation=Quaternion.Euler(10+Mathf.Sin(Age*5+i)*19,i*72,Mathf.Cos(Age*3+i)*8);
            if(Age>=fireAt)fireAt=Age+(Game.Pool.CastBolt(this)?6.2f:1.3f);
        }
    }
}
