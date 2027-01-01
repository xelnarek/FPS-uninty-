using UnityEngine;
namespace EmberArena
{
    public sealed class CentipedeEnemy : EnemyBase
    {
        const int Segments=9,History=256;
        readonly Vector3[] path=new Vector3[History];
        readonly CentipedeSegment[] parts=new CentipedeSegment[Segments];
        readonly Vector3[] previous=new Vector3[Segments];
        int cursor,left;
        float accum,heading;
        Vector3 head;
        protected override Sfx Voice=>Sfx.CentipedeLoop;
        protected override float HitRadius=>0;
        public override int BodyVolumeCount=>Segments;
        public override bool TryBodySphere(int index,out Vector3 center,out float radius){
            radius=.43f;center=transform.position;
            if(!Armed||index<0||index>=Segments||!parts[index].Alive)return false;
            center=parts[index].transform.position;return center.y>=.04f;
        }
        public override Vector3 NudgeBody(Vector3 correction){
            var moved=base.NudgeBody(correction);head+=moved;
            for(int i=0;i<History;i++)path[i]+=moved;
            for(int i=0;i<Segments;i++)previous[i]+=moved;
            return moved;
        }

        public override Vector3 Aim {get{for(int i=0;i<Segments;i++)if(parts[i].Alive)return parts[i].transform.position;return transform.position;}}
        protected override void Build()
        {
            for(int i=0;i<Segments;i++){
                var node=new GameObject("Centipede segment "+i);node.transform.SetParent(Visual,false);
                var part=node.AddComponent<CentipedeSegment>();parts[i]=part;
                Assets.MeshObject(node.transform,"Ridged chitin",Assets.CentipedeShell,Assets.CentipedePlating,Vector3.zero);
                Assets.Nightmare.Attach(node.transform,EnemyKind.Centipede);
                                var gem=Assets.MeshObject(node.transform,"Segment gem",Assets.Gem,Assets.Ember,new Vector3(0,.35f,0));gem.transform.localScale=Vector3.one*.65f;
                var crest=Assets.MeshObject(node.transform,"Layered dorsal armor",Assets.IrisRim,Assets.Verdigris,new Vector3(0,.045f,0));crest.transform.localScale=new Vector3(.40f,.48f,.33f);
                if(i==0){for(int side=-1;side<=1;side+=2){Assets.Primitive(node.transform,PrimitiveType.Sphere,"Paired luminous eye",Assets.Amber,new Vector3(side*.17f,.12f,.34f),Vector3.one*.12f);var fang=Assets.MeshObject(node.transform,"Spined mandible",Assets.Tendril,Assets.Ash,new Vector3(side*.23f,-.10f,.36f));fang.transform.localRotation=Quaternion.Euler(65,0,side*32);fang.transform.localScale=new Vector3(.48f,.67f,.48f);}}
                for(int sign=-1;sign<=1;sign+=2){
                    var spine=Assets.MeshObject(node.transform,"Razor shell",Assets.Dagger,Assets.Verdigris,new Vector3(sign*.43f,.04f,0));spine.transform.localRotation=Quaternion.Euler(0,0,sign*62);
                }
                AttachHit(node,.46f,true,i);
            }
        }
        protected override void OnSpawn()
        {
            head=transform.position;head.y=Game.ArenaGround(head.x,head.z)-.4f;heading=Game.Random.Range(0f,Mathf.PI*2);cursor=0;left=Segments;accum=0;
            for(int i=0;i<History;i++)path[i]=head;
            for(int i=0;i<Segments;i++){parts[i].SetAlive(true);parts[i].transform.position=head;}
        }
        protected override void Step(float dt)
        {
            for(int i=0;i<Segments;i++)previous[i]=parts[i].transform.position;
            var target=Game.Player.transform.position;
            float aim=Mathf.Atan2(target.x-head.x,target.z-head.z);heading=Mathf.Deg2Rad*Mathf.MoveTowardsAngle(heading*Mathf.Rad2Deg,aim*Mathf.Rad2Deg,40*dt);
            heading+=Mathf.Sin(Age*2.7f)*2.8f*dt;
            head+=new Vector3(Mathf.Sin(heading),0,Mathf.Cos(heading))*4.7f*dt;head.y=Mathf.MoveTowards(head.y,Game.ArenaGround(head.x,head.z)+1.1f,dt*1.8f)+Mathf.Sin(Age*5)*.02f;
            accum+=dt*45;while(accum>=1){accum--;cursor=(cursor+1)%History;path[cursor]=head;}
            transform.position=head;
            for(int i=0;i<Segments;i++){var part=parts[i];if(!part.Alive)continue;int at=(cursor-i*9+History)%History;var along=i==0?head:Vector3.Lerp(path[at],path[(at+1)%History],accum);part.transform.position=along;var dir=path[(at+3)%History]-path[at];if(dir.sqrMagnitude>.0001f)part.transform.rotation=Quaternion.Slerp(part.transform.rotation,Quaternion.LookRotation(dir),Mathf.Clamp01(14*dt));}
            if(!Game.AtArenaFloor(head.x,head.z)){heading+=Mathf.PI;if(Game.WideCampaignArena){var edge=Vector2.ClampMagnitude(new Vector2(head.x,head.z),Game.ActiveArenaRadius-1f);head.x=edge.x;head.z=edge.y;}else head=Vector3.ClampMagnitude(head,23f);}
        }
        protected override bool CanContact(Vector3 player,Vector3 from)
        {
            for(int i=0;i<Segments;i++)
                if(parts[i].Alive&&CrossedPlayer(player,previous[i],parts[i].transform.position,.66f))return true;
            return false;
        }
        protected override bool Damage(float amount,EnemyHitbox hit)
        {
            if(hit==null||hit.Segment<0||hit.Segment>=Segments||!parts[hit.Segment].Alive)return false;
            var part=parts[hit.Segment];Vector3 p=part.transform.position;part.SetAlive(false);left--;Game.Pool.SpawnGem(p);Game.Pool.Sparks(p,5);if(left<=0)Kill();return true;
        }
    }
}
