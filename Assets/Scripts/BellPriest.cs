using UnityEngine;
namespace EmberArena
{
    // An ossuary bell with suspended clapper. Priority target: after a
    // long, readable invocation it attempts exactly one budgeted summon.
    public sealed class BellPriest : EnemyBase
    {
        Transform bell,clapper,halo;LineRenderer wardRing;
        readonly Transform[] ribs=new Transform[6];
        float cycle,side;
        protected override float HP=>5;
        protected override int Drops=>4;
        protected override float HitRadius=>.61f;
        protected override Sfx Voice=>Sfx.CentipedeLoop;
        public override bool WindingUp=>Armed&&cycle>=3.1f&&cycle<4.7f;
        public override Vector3 Aim=>clapper?clapper.position:transform.position;
        protected override void Build(){
            var shell=Assets.MeshObject(Visual,"Ossuary bell",Assets.BellPriestShell,Assets.BellPriestPlating,new Vector3(0,.32f,0));
            shell.transform.localScale=new Vector3(.81f,.81f,.81f);bell=shell.transform;MainRenderer=shell.GetComponent<Renderer>();
            clapper=Assets.MeshObject(Visual,"Violet clapper",Assets.Gem,Assets.ProjectileViolet,new Vector3(0,-.27f,.36f)).transform;
            clapper.localScale=Vector3.one*1.4f;
            halo=Assets.MeshObject(Visual,"Runic wreath",Assets.IrisRim,Assets.Violet,new Vector3(0,.94f,0)).transform;
            halo.localScale=Vector3.one*.85f;halo.localRotation=Quaternion.Euler(82,0,0);
            for(int i=0;i<ribs.Length;i++){
                float angle=i*60,rad=angle*Mathf.Deg2Rad;
                ribs[i]=Assets.MeshObject(Visual,"Hanging bell rib",Assets.Tendril,Assets.Bone,new Vector3(Mathf.Cos(rad)*.46f,-.2f,Mathf.Sin(rad)*.46f)).transform;
                ribs[i].localScale=new Vector3(.73f,1.24f,.73f);
                ribs[i].localRotation=Quaternion.Euler(0,-angle,0);
            }
            var ward=new GameObject("Violet ward boundary");ward.transform.SetParent(transform,false);wardRing=ward.AddComponent<LineRenderer>();wardRing.useWorldSpace=false;wardRing.loop=true;wardRing.positionCount=48;wardRing.startWidth=wardRing.endWidth=.033f;wardRing.sharedMaterial=Assets.ProjectileViolet;wardRing.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;for(int i=0;i<48;i++){float a=i*Mathf.PI*2/48;wardRing.SetPosition(i,new Vector3(Mathf.Cos(a)*TacticalRules.WardRadius,0,Mathf.Sin(a)*TacticalRules.WardRadius));}ward.SetActive(false);
            AttachHit(Visual.gameObject,.65f);
            AttachHit(clapper.gameObject,.23f,true);
        }
        protected override void OnSpawn(){
            cycle=0;wardRing.gameObject.SetActive(false);side=Game.Random.Sign();bell.localRotation=Quaternion.identity;Visual.localRotation=Quaternion.identity;Visual.localScale=Vector3.one;
            clapper.localScale=Vector3.one*1.4f;halo.localRotation=Quaternion.Euler(82,0,0);halo.localScale=Vector3.one*.85f;
        }
        protected override void Step(float dt){
            Vector3 p=transform.position,target=Game.Player.transform.position;
            var diff=target-p;diff.y=0;float distance=diff.magnitude;
            var dir=distance>.001f?diff/distance:Vector3.forward;
            var orbit=Vector3.Cross(Vector3.up,dir)*side;
            float old=cycle;cycle=(cycle+dt)%9f;
            if(old<3.1f&&cycle>=3.1f)Game.Audio.Play(Sfx.SpiderHop,p,.7f,.63f);
            bool tell=WindingUp;
            p+=(dir*Mathf.Clamp((distance-12)*.40f,-3.1f,2.9f)+orbit*1.35f)*dt*(tell?.12f:1);
            var flat=Vector2.ClampMagnitude(new Vector2(p.x,p.z),20.8f);
            transform.position=new Vector3(flat.x,1.75f+Mathf.Sin(Age*2.7f)*.15f+(tell?.2f:0),flat.y);
            Face(target,dt,4);wardRing.gameObject.SetActive(true);wardRing.transform.position=new Vector3(transform.position.x,.06f,transform.position.z);wardRing.transform.rotation=Quaternion.identity;
            bell.localRotation=Quaternion.Euler(Mathf.Sin(Age*(tell?12:2.4f))*8,0,Mathf.Sin(Age*(tell?11:3))*10);
            clapper.localPosition=new Vector3(Mathf.Sin(Age*(tell?9:3))*.11f,-.27f,.36f);
            clapper.localScale=Vector3.one*(tell?1.8f+.20f*Mathf.Sin(Age*14):1.4f);
            halo.Rotate(0,0,dt*(tell?155f:35f)*side,Space.Self);
            halo.localScale=Vector3.one*(tell?1.2f:.85f);
            for(int i=0;i<ribs.Length;i++)ribs[i].localRotation=Quaternion.Euler(Mathf.Sin(Age*3+i)*8+(tell?26:0),-i*60,0);
            if(old<4.7f&&cycle>=4.7f){
                // If cap/distance rejects the request, wait until the next ritual.
                Vector3 where=transform.position-dir*2.2f+orbit*.8f;
                var safe=Vector2.ClampMagnitude(new Vector2(where.x,where.z),21.5f);
                where=new Vector3(safe.x,1.35f,safe.y);
                if(Game.Pool.TrySummon(EnemyKind.SkullI,where)){
                    Game.Audio.Play(Sfx.SpiderHop,where,.72f,.81f);
                    Game.Pool.Impact(where,Assets.ProjectileViolet,1.26f);
                }
            }
        }
    }
}
