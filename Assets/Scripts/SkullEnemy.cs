using UnityEngine;
namespace EmberArena
{
    public sealed class SkullEnemy : EnemyBase
    {
        Vector3 lunge;
        readonly Transform[] fins=new Transform[2];
        float strike,cooldown;
        int attackTokenOwner;bool hasAttackToken;
        public override float CameraClearanceDistance=>Armed?SkullSafetyRules.CameraClearanceDistance:0f;
        void ReleaseAttackToken(){if(!hasAttackToken)return;Game.SkullAttackTokens.Release(attackTokenOwner);attackTokenOwner=0;hasAttackToken=false;}
        public override bool WindingUp=>Armed&&strike>.68f;
        Vector3 velocity,dodge;
        float nextDodge;
        bool elite;Transform jaw, skullVisual;
        protected override float HP=>elite?2:1;
        protected override int Drops=>elite?1:0;
        protected override float HitRadius=>.68f;
        protected override void Build()
        {
            elite=Kind==EnemyKind.SkullII;
            if(elite){
                // Split vanes close like the arms of a crossbow just before release.
                for(int s=0;s<2;s++){
                    int side=s==0?-1:1;
                    var fin=Assets.MeshObject(Visual,"Skrzydło łowcy",Assets.Tendril,Assets.Verdigris,new Vector3(.26f*side,.025f,-.11f)).transform;
                    fins[s]=fin;fin.localScale=new Vector3(.75f,.91f,.8f);
                    var blade=Assets.MeshObject(fin,"Kolec łowcy",Assets.Dagger,Assets.Metal,Vector3.down*.5f);
                    blade.transform.localScale=new Vector3(.63f,1.1f,.5f);
                }
            }
            var head=Assets.MeshObject(Visual,elite?"Horned skull":"Ossuary skull",Assets.SkullShell,Assets.ImportedSkull?(elite?Assets.RelicElite:Assets.RelicBone):(elite?Assets.Ash:Assets.Bone),Vector3.zero);
                        MainRenderer=head.GetComponent<Renderer>();skullVisual=head.transform;
            Assets.MeshObject(skullVisual,"Ossuary diadem",elite?Assets.ForkedCrown:Assets.Diadem,
                elite?Assets.Verdigris:Assets.Metal,Vector3.zero);
            if(Assets.ImportedSkull){
                // The imported cranium already has jaw, eyesockets, teeth and nasal cavity.
                // Add only eldritch light and horns; no duplicate cartoon face geometry.
                for(int sign=-1;sign<=1;sign+=2){
                    var eye=Assets.Primitive(skullVisual,PrimitiveType.Sphere,"Ember in eye socket",elite?Assets.SkullVoidEye:Assets.SkullEmberEye,new Vector3(sign*.119f,.035f,.305f),new Vector3(.075f,.063f,.055f));
                    if(elite){var horn=Assets.MeshObject(skullVisual,"Curved ossuary horn",Assets.Tendril,Assets.Metal,new Vector3(sign*.24f,.36f,-.04f));horn.transform.localScale=new Vector3(.65f,.73f,.65f);horn.transform.localRotation=Quaternion.Euler(0,0,180+sign*24);}
                }
                AttachHit(Visual.gameObject,.45f);return;
            }
            jaw=new GameObject("Jaw hinge").transform;jaw.SetParent(Visual,false);jaw.localPosition=new Vector3(0,-.26f,.11f);
            Assets.Primitive(jaw,PrimitiveType.Sphere,"Sculpted jawbone",Assets.Bone,new Vector3(0,-.07f,.04f),new Vector3(.47f,.17f,.36f));
            for(int i=-2;i<=2;i++){var tooth=Assets.MeshObject(jaw,"Tapered lower tooth",Assets.Dagger,Assets.Bone,new Vector3(i*.077f,.027f,.18f));tooth.transform.localScale=new Vector3(.31f,.18f,.31f);var upper=Part(PrimitiveType.Sphere,"Upper tooth",Assets.Bone,new Vector3(i*.078f,-.245f,.29f),new Vector3(.055f,.09f,.055f));}
            Part(PrimitiveType.Sphere,"Nose recess",Assets.Obsidian,new Vector3(0,-.12f,.33f),new Vector3(.10f,.12f,.06f));
            for(int i=-1;i<=1;i+=2){Part(PrimitiveType.Sphere,"Eye socket",Assets.Obsidian,new Vector3(i*.15f,.08f,.31f),new Vector3(.23f,.22f,.13f));Part(PrimitiveType.Sphere,"Eye",elite?Assets.Violet:Assets.Ember,new Vector3(i*.15f,.08f,.385f),new Vector3(.072f,.076f,.045f));if(elite){var horn=Assets.MeshObject(Visual,"Curved horn",Assets.Tendril,Assets.Metal,new Vector3(i*.31f,.48f,0));horn.transform.localScale=new Vector3(.6f,.68f,.6f);horn.transform.localRotation=Quaternion.Euler(0,0,180+i*25);}}
                        for(int side=-1;side<=1;side+=2){
                var brow=Part(PrimitiveType.Capsule,"Heavy orbital brow",Assets.Bone,new Vector3(side*.155f,.18f,.31f),new Vector3(.12f,.135f,.11f));brow.transform.localRotation=Quaternion.Euler(0,0,side*68);
                var cheek=Part(PrimitiveType.Sphere,"Sculpted cheekbone",Assets.Bone,new Vector3(side*.25f,-.09f,.285f),new Vector3(.15f,.12f,.13f));cheek.transform.localRotation=Quaternion.Euler(0,0,side*32);
                Part(PrimitiveType.Sphere,"Temple cavity",Assets.Obsidian,new Vector3(side*.33f,-.06f,.045f),new Vector3(.07f,.13f,.19f));
            }
            for(int i=-3;i<=3;i++){var tooth=Part(PrimitiveType.Capsule,"Narrow ivory tooth",Assets.Bone,new Vector3(i*.047f,-.235f,.315f-Mathf.Abs(i)*.005f),new Vector3(.037f,.047f,.035f));tooth.transform.localRotation=Quaternion.Euler(0,0,i*3);}
            AttachHit(Visual.gameObject,.45f);
        }
        protected override void OnSpawn(){
            ReleaseAttackToken();velocity=dodge=lunge=Vector3.zero;nextDodge=strike=0;cooldown=.45f;
            if(jaw)jaw.localRotation=Quaternion.identity;
            if(skullVisual)skullVisual.localRotation=Quaternion.identity;
            if(elite)PoseFins(0);
        }
        void PoseFins(float tension){
            float spread=77f+Mathf.Sin(Age*6f)*9f+tension*66;
            fins[0].localRotation=Quaternion.Euler(-28,0,-spread);
            fins[1].localRotation=Quaternion.Euler(-28,0,spread);
        }
        protected override void Step(float dt)
        {
            var target=Game.Player.transform.position+Vector3.up*1.25f;Vector3 dir=(target-transform.position).normalized;
            cooldown=Mathf.Max(0,cooldown-dt);
            float gap=(target-transform.position).sqrMagnitude;
            if(elite&&cooldown<=0&&strike<=0&&gap>13&&gap<58&&Game.SkullAttackTokens.TryAcquire(SpawnGeneration)){
                attackTokenOwner=SpawnGeneration;hasAttackToken=true;lunge=dir;strike=1.28f;cooldown=3.35f;
                Game.Audio.Play(Sfx.SpiderHop,transform.position,.6f,.68f);
            }
            if(elite){
                PoseFins(strike>.68f?Mathf.Clamp01((1.28f-strike)/.6f):0);
                if(strike>0){
                    strike=Mathf.Max(0,strike-dt);
                    // Commit to one direction, then expose the flank to a counter.
                    float speed=strike>.68f?-1.35f:strike>.27f?17.8f:1.75f;
                    velocity=lunge*speed;
                    var pos=transform.position+velocity*dt;pos.y=Mathf.Clamp(pos.y,Game.ArenaGround(pos.x,pos.z)+.65f,5.4f);
                    transform.position=pos;Face(pos+lunge,dt,16f);
                    skullVisual.localRotation=Quaternion.Euler(strike>.68f?-18:10,0,Mathf.Sin(strike*6)*12);
                    if(strike<=0)ReleaseAttackToken();
                    return;
                }
            }
            if(elite&&Age>=nextDodge){nextDodge=Age+.15f;if(Game.Pool.TryIncoming(transform.position,2.1f,out var incoming)){dodge=Vector3.Cross(Vector3.up,incoming).normalized*Game.Random.Sign();}}
            dodge=Vector3.MoveTowards(dodge,Vector3.zero,dt*1.7f);
            velocity=Vector3.MoveTowards(velocity,(dir+dodge*.75f).normalized*(elite?7.4f:4.7f),dt*18f);
            transform.position+=velocity*dt;Face(target,dt);if(jaw)jaw.localRotation=Quaternion.Euler(12+Mathf.Sin(Age*(elite?17:11))*11,0,0);if(skullVisual)skullVisual.localRotation=Quaternion.Euler(Mathf.Sin(Age*5)*4,0,Mathf.Sin(Age*3.1f)*6);
        }
        public override void Despawn(){ReleaseAttackToken();strike=0;base.Despawn();}
    }
}
