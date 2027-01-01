using UnityEngine;
namespace EmberArena
{
    public sealed class VeilBoss:EnemyBase
    {
        readonly Transform[] feelers=new Transform[8];Transform core,crown;float nextSummon,cycle;int previousPhase;bool cycleRage;Vector3 burstDirection;
        protected override float HP=>BossEncounterRules.Health(Kind);
        protected override int Drops=>10;
        protected override float HitRadius=>1.35f*BossEncounterRules.Scale(Kind);
        protected override Sfx Voice=>Sfx.CentipedeLoop;
        public override Vector3 Aim=>core?core.position:transform.position;
        int Phase=>BossEncounterRules.VeilPhase(cycle,cycleRage);
        public override bool WindingUp=>Armed&&Phase==1;
        public override string PhaseLabel=>!Armed?"PRZYWOŁANIE":WindingUp?(cycle>=2.75f?"DRUGA SZARŻA":"SZARŻA"):Phase==2?"UNIK":"CELUJ W OKO";
        public override string BossTitle=>"STRAŻNIK ZASŁONY";
        protected override void Build()
        {
            Visual.localScale=Vector3.one*BossEncounterRules.Scale(Kind);
            var carapace=Assets.MeshObject(Visual,"Veil ancient mask",Assets.VeilShell,Assets.VeilPlating,Vector3.zero);MainRenderer=carapace.GetComponent<Renderer>();
            AttachHit(Visual.gameObject,1.1f);
            var socket=Part(PrimitiveType.Sphere,"Hollow eye socket",Assets.Verdigris,new Vector3(0,.35f,.83f),new Vector3(1.05f,.91f,.38f));
            var weak=Assets.MeshObject(Visual,"Veil eye",Assets.Gem,Assets.Violet,new Vector3(0,.35f,1.13f));weak.transform.localScale=Vector3.one*2.35f;core=weak.transform;
            // Keep the weak hitbox scale independent of the enlarged visible gem.
            var hit=new GameObject("Open eye weak spot");hit.transform.SetParent(Visual,false);hit.transform.localPosition=core.localPosition;AttachHit(hit,.47f,true);
                        var eyeTrim=Assets.MeshObject(Visual,"Ancient concentric iris",Assets.IrisRim,Assets.Metal,new Vector3(0,.35f,1.00f));eyeTrim.transform.localRotation=Quaternion.Euler(90,0,0);eyeTrim.transform.localScale=new Vector3(.53f,.7f,.44f);
            for(int side=-1;side<=1;side+=2)for(int j=0;j<4;j++){var plate=Part(PrimitiveType.Capsule,"Mask rib",Assets.Verdigris,new Vector3(side*(.37f+j*.14f),.51f-j*.30f,.72f-j*.035f),new Vector3(.12f,.34f,.13f));plate.transform.localRotation=Quaternion.Euler(10,side*15,side*(22+j*8));}
            RetroAssets.Glow(weak.transform,new Color(.47f,.08f,1),7,1.9f);
            crown=new GameObject("Eldritch halo").transform;crown.SetParent(Visual,false);crown.localPosition=Vector3.up*1.55f;
            for(int i=0;i<8;i++){
                float a=i*Mathf.PI/4;
                feelers[i]=Assets.MeshObject(Visual,"Veil curved tendril",Assets.Tendril,Assets.Metal,new Vector3(Mathf.Cos(a)*.9f,-1,Mathf.Sin(a)*.69f)).transform;feelers[i].localScale=new Vector3(1.1f,1.45f,1.1f);
                var shard=Assets.MeshObject(crown,"Crown spike",Assets.Dagger,Assets.Verdigris,new Vector3(Mathf.Cos(a)*.75f,0,Mathf.Sin(a)*.75f));shard.transform.localScale=new Vector3(1.2f,1.8f,1.2f);
            }
        }
        protected override void OnSpawn(){nextSummon=8;cycle=0;previousPhase=-1;cycleRage=false;burstDirection=Vector3.zero;}
        public override void Hit(float amount,EnemyHitbox box,Vector3 where)
        {
            if(!Active)return;
            if(box==null||!box.isWeakPoint||Phase==1){Deflect(where);return;}
            base.Hit(amount,box,where);
        }
        protected override void Step(float dt)
        {
            var target=Game.Player.transform.position+Vector3.up*1.35f;
            cycle+=dt;if(cycle>=5.6f){cycle=0;cycleRage=Enraged;}
            Vector3 dir=target-transform.position;dir.y=0;dir=dir.normalized;
            // Warm-up for a short visible lunge. Eye closes while winding up.
            if(Phase==1){
                if(previousPhase!=1){Game.Audio.Play(Sfx.BossCue,transform.position,.75f,.91f);burstDirection=dir;}
                float windTime=cycle>=2.75f?cycle-2.75f:cycle;
                if(windTime<.23f||burstDirection==Vector3.zero)burstDirection=dir;
                core.localScale=Vector3.one*(.48f+Mathf.Sin(windTime*14)*.09f);
            }
            else if(Phase==2){transform.position+=burstDirection*dt*7.7f*(Enraged?1.16f:1f);core.localScale=Vector3.one*2.35f;}
            else{transform.position+=dir*dt*1.9f*(Enraged?1.13f:1f);core.localScale=Vector3.one*2.35f;}
            previousPhase=Phase;
            Vector3 p=transform.position;Vector2 clamped=Vector2.ClampMagnitude(new Vector2(p.x,p.z),Game.ActiveArenaRadius-2.5f);transform.position=new Vector3(clamped.x,Game.ArenaGround(clamped.x,clamped.y)+1.65f+Mathf.Sin(Age*2)*.24f,clamped.y);
            Face(new Vector3(target.x,transform.position.y,target.z),dt,5);
            crown.Rotate(0,(Enraged?55:30)*dt,0);for(int i=0;i<feelers.Length;i++)feelers[i].localRotation=Quaternion.Euler(Mathf.Sin(Age*3+i)*30,0,i*35+Mathf.Cos(Age*2+i)*16);
            if(Age>=nextSummon){nextSummon=Age+(Enraged?7.5f:9f);for(int i=0;i<3;i++)Game.Pool.TrySummon(EnemyKind.SkullI,transform.position+ArenaRandomVectors.InsideUnitSphere(Game.Random)*2);}
        }
        protected override bool Damage(float amount,EnemyHitbox box)
        {
            if(Health-amount<=0)Game.Powerups.Place(RelicKind.Veil,transform.position);
            return base.Damage(amount,box);
        }
    }
}
