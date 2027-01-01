using UnityEngine;
namespace EmberArena
{
    // An original cosmic-horror sentry, distinct from the charging Veil Guardian.
    public sealed class OracleBoss:EnemyBase
    {
        Transform eye,orbit;readonly Transform[] veins=new Transform[8];Light eyeGlow;float angle,nextBrood,wake;bool cycleRage;
        protected override float HP=>BossEncounterRules.Health(Kind);
        protected override int Drops=>13;
        protected override float HitRadius=>1.15f*BossEncounterRules.Scale(Kind);
        protected override Sfx Voice=>Sfx.SquidLoop;
        bool Shielded=>wake<1.1f||wake>=5.8f;
        public override bool WindingUp=>Armed&&BossEncounterRules.OracleWarning(wake,cycleRage);
        public override string PhaseLabel=>!Armed?"PRZYWOŁANIE":Shielded?(wake>=5.8f?"ZAMYKA OKO":"PANCERZ"):WindingUp?(wake>=BossEncounterRules.OracleSecondBolt-BossEncounterRules.OracleTell?"DRUGI POCISK":"NADCIĄGA POCISK"):"CELUJ W OKO";
        public override string BossTitle=>"WYROCZNIA GŁĘBIN";
        public override Vector3 Aim=>eye?eye.position:transform.position;
        protected override void Build()
        {
            Visual.localScale=Vector3.one*BossEncounterRules.Scale(Kind);
            var body=Assets.MeshObject(Visual,"Oracle rough starseed",Assets.OracleShell,Assets.OraclePlating,Vector3.zero);MainRenderer=body.GetComponent<Renderer>();
            AttachHit(Visual.gameObject,.88f);
            Part(PrimitiveType.Sphere,"Oracle iris socket",Assets.Verdigris,new Vector3(0,.15f,.67f),new Vector3(.94f,.99f,.29f));
            var gem=Assets.MeshObject(Visual,"Oracle amber iris",Assets.Gem,Assets.Amber,new Vector3(0,.15f,.88f));gem.transform.localScale=Vector3.one*2.7f;eye=gem.transform;
            var hit=new GameObject("Oracle iris weak spot");hit.transform.SetParent(Visual,false);hit.transform.localPosition=eye.localPosition;AttachHit(hit,.46f,true);
            orbit=new GameObject("Oracle constellation").transform;orbit.SetParent(Visual,false);
            for(int i=0;i<10;i++){
                float a=i*Mathf.PI/5;Vector3 v=new Vector3(Mathf.Cos(a)*1.25f,Mathf.Sin(a)*1.25f,.2f);
                var talon=Assets.MeshObject(orbit,"Stellar talon",Assets.Dagger,i%2==0?Assets.Amber:Assets.Verdigris,v);talon.transform.localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg-90);talon.transform.localScale=new Vector3(1.35f,1.7f,1.35f);
            }
                        var ring=Assets.MeshObject(Visual,"Oracle carved aperture",Assets.IrisRim,Assets.Metal,new Vector3(0,.15f,.81f));ring.transform.localRotation=Quaternion.Euler(90,0,0);ring.transform.localScale=Vector3.one*.52f;
            for(int j=0;j<8;j++){float a=j*Mathf.PI*.25f;var vein=Assets.MeshObject(Visual,"Twisted carapace crest",Assets.Tendril,Assets.Verdigris,new Vector3(Mathf.Cos(a)*.56f,Mathf.Sin(a)*.68f,.42f));vein.transform.localRotation=Quaternion.Euler(25,0,a*Mathf.Rad2Deg-90);vein.transform.localScale=new Vector3(.77f,.64f,.77f);veins[j]=vein.transform;}
            eyeGlow=RetroAssets.Glow(gem.transform,new Color(.15f,.85f,.55f),7,1.8f);
        }
        protected override void OnSpawn(){orbitRadius=new Vector2(transform.position.x,transform.position.z).magnitude;angle=Mathf.Atan2(transform.position.z,transform.position.x);nextBrood=6;wake=0;cycleRage=false;}
        public override void Hit(float amount,EnemyHitbox box,Vector3 where)
        {
            if(!Active)return;
            if(box==null||!box.isWeakPoint||Shielded){Deflect(where);return;}
            base.Hit(amount,box,where);
        }
        float orbitRadius;
        protected override void Step(float dt)
        {
            float prior=wake;wake=(wake+dt)%BossEncounterRules.OracleCycle;
            if(wake<prior){cycleRage=Enraged;Game.Audio.Play(Sfx.BossCue,transform.position,.75f,1.12f);}
            else if(BossEncounterRules.OracleBolt(prior,wake,cycleRage))Game.Pool.CastBolt(this);
            if(WindingUp&&!BossEncounterRules.OracleWarning(prior,cycleRage))Game.Audio.Play(Sfx.BossCue,transform.position,.58f,1.32f);
            eye.localScale=Vector3.one*(Shielded?.55f:WindingUp?2.7f+.27f*Mathf.Sin(Age*18):2.7f);
            angle+=.22f*dt*(Enraged?1.18f:1f);float radius=13+Mathf.Sin(Age*.7f)*3.2f;
            orbitRadius=Game.WideCampaignArena?Mathf.MoveTowards(orbitRadius,radius+4f,4f*dt):radius;
            float x=Mathf.Cos(angle)*orbitRadius,z=Mathf.Sin(angle)*orbitRadius;
            transform.position=new Vector3(x,Game.ArenaGround(x,z)+2.0f+Mathf.Sin(Age*2)*.6f,z);
            Face(Game.Player.transform.position+Vector3.up*1.35f,dt,4);
            orbit.Rotate(0,0,(Enraged?76:45)*dt);
            float pulse=Mathf.Sin(Age*(Enraged?6.2f:3.1f));
            eyeGlow.intensity=(Enraged?2.45f:1.8f)+pulse*.34f;
            for(int i=0;i<veins.Length;i++){
                float phase=Age*(Enraged?4.8f:2.7f)+i*.73f;
                veins[i].localRotation=Quaternion.Euler(25+Mathf.Sin(phase)*17,Mathf.Cos(phase*.7f)*9,i*45+Mathf.Cos(phase)*13);
            }
            if(Age>=nextBrood){
                nextBrood=Age+(Enraged?6f:7f);
                for(int i=0;i<3;i++){
                    float a=angle+i*2.094f+Game.Random.Range(-.18f,.18f);
                    float broodRadius=Game.Random.Range(1.45f,2.15f);
                    float sx=x+Mathf.Cos(a)*broodRadius,sz=z+Mathf.Sin(a)*broodRadius;
                    Game.Pool.TrySummon(EnemyKind.Spiderling,new Vector3(sx,Game.ArenaGround(sx,sz)+.3f,sz));
                }
            }
        }
        protected override bool Damage(float amount,EnemyHitbox box)
        {
            if(Health-amount<=0)Game.Powerups.Place(RelicKind.Gravity,transform.position);
            return base.Damage(amount,box);
        }
    }
}
