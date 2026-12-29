using UnityEngine;
namespace EmberArena
{
    public sealed class CentipedeEnemy : EnemyBase
    {
        const int Segments=9,History=256;
        readonly Vector3[] path=new Vector3[History];
        readonly CentipedeSegment[] parts=new CentipedeSegment[Segments];
        int cursor,left;
        float accum,heading;
        Vector3 head;
        protected override Sfx Voice=>Sfx.CentipedeLoop;
        protected override float HitRadius=>0;
        public override Vector3 Aim {get{for(int i=0;i<Segments;i++)if(parts[i].Alive)return parts[i].transform.position;return transform.position;}}
        protected override void Build()
        {
            for(int i=0;i<Segments;i++){
                var node=new GameObject("Centipede segment "+i);node.transform.SetParent(Visual,false);
                var part=node.AddComponent<CentipedeSegment>();parts[i]=part;
                Assets.Primitive(node.transform,PrimitiveType.Sphere,"Carapace",Assets.Metal,Vector3.zero,new Vector3(.9f,.62f,.72f));
                Assets.MeshObject(node.transform,"Segment gem",Assets.Gem,Assets.Ember,new Vector3(0,.35f,0));
                AttachHit(node,.46f,true,i);
            }
        }
        protected override void OnSpawn()
        {
            head=transform.position;head.y=-.4f;heading=Random.value*Mathf.PI*2;cursor=0;left=Segments;accum=0;
            for(int i=0;i<History;i++)path[i]=head;
            for(int i=0;i<Segments;i++){parts[i].SetAlive(true);parts[i].transform.position=head;}
        }
        protected override void Step(float dt)
        {
            var target=Game.Player.transform.position;
            float aim=Mathf.Atan2(target.x-head.x,target.z-head.z);heading=Mathf.Deg2Rad*Mathf.MoveTowardsAngle(heading*Mathf.Rad2Deg,aim*Mathf.Rad2Deg,40*dt);
            heading+=Mathf.Sin(Age*2.7f)*.065f;
            head+=new Vector3(Mathf.Sin(heading),0,Mathf.Cos(heading))*4.7f*dt;head.y=Mathf.MoveTowards(head.y,1.1f,dt*1.8f)+Mathf.Sin(Age*5)*.02f;
            accum+=dt*45;while(accum>=1){accum--;cursor=(cursor+1)%History;path[cursor]=head;}
            transform.position=head;
            for(int i=0;i<Segments;i++){var part=parts[i];if(!part.Alive)continue;int at=(cursor-i*9+History)%History;part.transform.position=path[at];}
            if(!ArenaRules.AtFloor(head.x,head.z)){heading+=Mathf.PI;head=Vector3.ClampMagnitude(head,23f);}
        }
        protected override bool CanContact(Vector3 p){for(int i=0;i<Segments;i++)if(parts[i].Alive&&(parts[i].transform.position-p).sqrMagnitude<.66f*.66f)return true;return false;}
        protected override bool Damage(float amount,EnemyHitbox hit)
        {
            if(hit==null||hit.Segment<0||hit.Segment>=Segments||!parts[hit.Segment].Alive)return false;
            var part=parts[hit.Segment];Vector3 p=part.transform.position;part.SetAlive(false);left--;Game.Pool.SpawnGem(p);Game.Pool.Sparks(p,5);if(left<=0)Kill();return true;
        }
    }
}
