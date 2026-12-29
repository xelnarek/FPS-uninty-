using UnityEngine;
namespace EmberArena
{
    public sealed class SpiderEnemy:EnemyBase
    {
        int stolen;float nextEgg,hop,phase;readonly Transform[] legs=new Transform[8];
        bool Small=>Kind==EnemyKind.Spiderling;
        protected override float HP=>Small?1:3;
        protected override int Drops=>1+stolen;
        protected override Sfx Voice=>Sfx.CentipedeLoop;
        protected override float HitRadius=>Small?.42f:.8f;
        protected override void Build()
        {
            var body=Assets.MeshObject(Visual,"Ribbed spider abdomen",Assets.SpiderShell,Assets.Ash,Vector3.zero);MainRenderer=body.GetComponent<Renderer>();AttachHit(Visual.gameObject,.60f);
            Part(PrimitiveType.Sphere,"Red head",Assets.Ember,new Vector3(0,-.02f,.44f),Vector3.one*.32f);
            for(int side=-1;side<=1;side+=2)for(int i=0;i<4;i++){var leg=Assets.MeshObject(Visual,"Articulated sickle leg",Assets.Tendril,Assets.Metal,new Vector3(side*.48f,-.15f,(i-1.5f)*.19f));leg.transform.localScale=new Vector3(.55f,.81f,.55f);leg.transform.localRotation=Quaternion.Euler(0,20*(i-1),side*70);legs[(side==1?4:0)+i]=leg.transform;}
            for(int i=-1;i<=1;i+=2)Part(PrimitiveType.Sphere,"Twin eyes",Assets.Amber,new Vector3(i*.13f,.04f,.59f),new Vector3(.11f,.11f,.09f));
            Assets.MeshObject(Visual,"Gem spinneret",Assets.Gem,Assets.Violet,new Vector3(0,.35f,-.21f));
        }
        protected override void OnSpawn(){stolen=0;nextEgg=6;hop=0;phase=0;Visual.localScale=Vector3.one*(Small?.55f:1f);}
        protected override void Step(float dt)
        {
            GemPickup gem=Game.Pool.NearestGem(transform.position);Vector3 target=gem?gem.transform.position:Game.Player.transform.position;
            Vector3 dir=target-transform.position;dir.y=0;phase+=dt*6;hop=Mathf.Abs(Mathf.Sin(phase))*1.65f;
            Vector3 p=transform.position+dir.normalized*(Small?8.1f:gem?5.8f:4.6f)*dt;p.y=(Small?.28f:.55f)+hop*(Small?.55f:1f);transform.position=p;
            if(gem&&(gem.transform.position-p).sqrMagnitude<1.6f){stolen++;Game.Pool.ReturnGem(gem);}
            Face(new Vector3(target.x,p.y,target.z),dt);for(int i=0;i<legs.Length;i++){int side=i<4?-1:1;legs[i].localRotation=Quaternion.Euler(Mathf.Sin(phase*2+i)*18,20*(i%4-1),side*(63+12*Mathf.Cos(phase*2+i)));}
            if(!Small&&Age>=nextEgg){nextEgg=Age+6f;Game.Pool.SpawnEnemy(EnemyKind.SpiderEgg,new Vector3(p.x,.32f,p.z));Game.Audio.Play(Sfx.SpiderHop,p,.7f);}
        }
    }
}
