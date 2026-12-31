using UnityEngine;
namespace EmberArena
{
    public sealed class SpiderEnemy:EnemyBase
    {
        int stolen;float nextEgg,hop,phase,attackPhase;readonly Transform[] legs=new Transform[8],shins=new Transform[8];
        Vector3 jumpDirection;
        public override bool WindingUp=>Armed&&attackPhase>.8f;
        bool Small=>Kind==EnemyKind.Spiderling;
        protected override float HP=>Small?1:3;
        protected override int Drops=>1+stolen;
        protected override Sfx Voice=>Sfx.CentipedeLoop;
        protected override float HitRadius=>Small?.42f:.8f;
        protected override void Build()
        {
            var body=Assets.MeshObject(Visual,"Ribbed spider abdomen",Assets.SpiderShell,Assets.SpiderPlating,Vector3.zero);MainRenderer=body.GetComponent<Renderer>();AttachHit(Visual.gameObject,.60f);
            Part(PrimitiveType.Sphere,"Red head",Assets.Ember,new Vector3(0,-.02f,.44f),Vector3.one*.32f);
            for(int side=-1;side<=1;side+=2)for(int i=0;i<4;i++){var hip=new GameObject("Hip").transform;hip.SetParent(Visual,false);hip.localPosition=new Vector3(side*.37f,-.03f,(i-1.5f)*.19f);int ix=(side==1?4:0)+i;legs[ix]=hip;
                var thigh=Assets.Primitive(hip,PrimitiveType.Capsule,"Chitin upper leg",Assets.Verdigris,new Vector3(side*.23f,.16f,0),new Vector3(.09f,.28f,.09f));thigh.transform.localRotation=Quaternion.Euler(0,0,-side*55);
                var knee=new GameObject("Knee").transform;knee.SetParent(hip,false);knee.localPosition=new Vector3(side*.46f,.30f,0);shins[ix]=knee;
                Assets.Primitive(knee,PrimitiveType.Sphere,"Joint armor",Assets.Ash,Vector3.zero,Vector3.one*.13f);
                var shin=Assets.MeshObject(knee,"Curved distal claw",Assets.Tendril,Assets.Metal,new Vector3(side*.20f,-.22f,0));shin.transform.localScale=new Vector3(.68f,.9f,.68f);shin.transform.localRotation=Quaternion.Euler(0,0,side*27);}
            var spines=Assets.MeshObject(Visual,"Thoracic bone comb",Assets.ForkedCrown,Assets.Bone,new Vector3(0,-.08f,-.21f));
            spines.transform.localScale=new Vector3(1,.79f,.84f);
            spines.transform.localRotation=Quaternion.Euler(-26,0,0);
            for(int i=-1;i<=1;i+=2)Part(PrimitiveType.Sphere,"Twin eyes",Assets.Amber,new Vector3(i*.13f,.04f,.59f),new Vector3(.11f,.11f,.09f));
            Assets.MeshObject(Visual,"Gem spinneret",Assets.Gem,Assets.Violet,new Vector3(0,.35f,-.21f));
        }
        protected override void OnSpawn(){stolen=0;nextEgg=6;hop=0;phase=0;attackPhase=0;jumpDirection=Vector3.zero;Visual.localRotation=Quaternion.identity;Visual.localScale=Vector3.one*(Small?.55f:1f);for(int i=0;i<legs.Length;i++){legs[i].localRotation=Quaternion.Euler(0,18*(i%4-1),0);shins[i].localRotation=Quaternion.identity;}}
        protected override void Step(float dt)
        {
            GemPickup gem=Game.Pool.NearestGem(transform.position);Vector3 target=gem?gem.transform.position:Game.Player.transform.position;
            Vector3 dir=target-transform.position;dir.y=0;
            if(!gem&&dir.sqrMagnitude<8.5f&&attackPhase<=0){
                attackPhase=1.15f;jumpDirection=dir.normalized;
                Game.Audio.Play(Sfx.SpiderHop,transform.position,.43f,Small?1.32f:.96f);
            }
            attackPhase=Mathf.Max(0,attackPhase-dt);
            float strike=Mathf.Clamp01((.80f-attackPhase)/.36f);
            bool lunging=attackPhase>0&&attackPhase<.8f&&attackPhase>.44f;
            bool recovery=attackPhase>0&&attackPhase<=.44f;
            float crouch=attackPhase>.8f?Mathf.Sin((1.15f-attackPhase)*Mathf.PI/.35f):0;
            phase+=dt*(Small?10:7)*(attackPhase>0?.25f:1);
            hop=lunging?Mathf.Sin(strike*Mathf.PI)*.74f:Mathf.Abs(Mathf.Sin(phase))*.065f-.13f*crouch;
            Visual.localRotation=Quaternion.Euler(lunging?Mathf.Lerp(-23,16,strike):crouch*12,0,0);
            float speed=attackPhase>.8f?.35f:lunging?8.2f:recovery?.65f:Small?7.4f:gem?5.8f:4.6f;
            Vector3 travel=attackPhase>0?jumpDirection:dir.normalized;
            Vector3 p=transform.position+travel*speed*dt;
            p.y=Game.ArenaGround(p.x,p.z)+(Small?.28f:.49f)+hop*(Small?.55f:1f);transform.position=p;
            if(gem&&(gem.transform.position-p).sqrMagnitude<1.6f){stolen++;Game.Pool.ReturnGem(gem);}
            Face(p+travel,dt);for(int i=0;i<legs.Length;i++){int side=i<4?-1:1;float gait=phase*2+(i%4)*Mathf.PI+(i<4?0:Mathf.PI);legs[i].localRotation=Quaternion.Euler(Mathf.Sin(gait)*15,18*(i%4-1)+Mathf.Cos(gait)*13,side*(5+16*Mathf.Sin(gait)+crouch*19-hop*22));shins[i].localRotation=Quaternion.Euler(0,0,side*(Mathf.Cos(gait)*25));}
            if(!Small&&Age>=nextEgg){nextEgg=Age+6f;Game.Pool.TrySummon(EnemyKind.SpiderEgg,new Vector3(p.x,Game.ArenaGround(p.x,p.z)+.32f,p.z));Game.Audio.Play(Sfx.SpiderHop,p,.7f);}
        }
    }
}
