using UnityEngine;

namespace EmberArena
{
    // One fixed pool per rank. Marks stay at their world positions during a cast.
    public sealed class TideEnemy : EnemyBase
    {
        Transform eye, halo;
        Transform[] arms;
        Vector3[] marks;
        GroundCircle[] edges,clocks;
        float cooldown, remaining, warningDuration, side;
        int rank;
        float Radius=>BossEncounterRules.SealRadius(rank);
        public override string BossTitle => Kind == EnemyKind.TideLord ? "LEWIATAN BEZ DNA" : null;
        public override string PhaseLabel => remaining > 0 ? "PRZERWIJ RYTUAŁ • TRAF W OKO" : Enraged ? "CZARNY PRZYPŁYW" : "ODPŁYW";
        public override bool WindingUp => remaining > 0;
        public override Vector3 Aim => eye ? eye.position : transform.position;
        protected override float HP => BossEncounterRules.Health(Kind);
        protected override int Drops => rank == 3 ? 16 : rank == 2 ? 8 : 2;
        protected override float HitRadius => .52f * rank * (rank>=2?1.12f:1f);
        protected override Sfx Voice => Sfx.SquidLoop;

        protected override void Build()
        {
            rank = TideRules.Rings(Kind);
            Visual.localScale = Vector3.one * BossEncounterRules.Scale(Kind);
            var bell = Assets.MeshObject(Visual,"Drowned shell",Assets.TideShell,Assets.TidePlating,Vector3.zero);
            bell.transform.localScale = new Vector3(.82f,.92f,.72f);
            MainRenderer = bell.GetComponent<Renderer>();
            AttachHit(Visual.gameObject,.64f);
            eye = Part(PrimitiveType.Sphere,"Pearl of the tide",Assets.ProjectileCyan,new Vector3(0,0,.68f),Vector3.one*.46f).transform;
            AttachHit(eye.gameObject,.53f,true);
            Part(PrimitiveType.Sphere,"Vertical pupil",Assets.Obsidian,new Vector3(0,0,.897f),new Vector3(.085f,.32f,.06f));
            halo = Assets.MeshObject(Visual,"Barnacle crown",Assets.IrisRim,Assets.Metal,new Vector3(0,0,.49f)).transform;
            halo.localRotation = Quaternion.Euler(90,0,0);
            halo.localScale = Vector3.one*.75f;
            arms = new Transform[3+rank*2];
            for(int i=0;i<arms.Length;i++){
                var turn=Quaternion.Euler(0,0,i*360f/arms.Length);
                var arm=Assets.MeshObject(Visual,"Frond",Assets.Tendril,i%2==0?Assets.Obsidian:Assets.Verdigris,turn*Vector3.up*.62f).transform;
                arm.localScale=new Vector3(.66f,.85f,.66f);
                arms[i]=arm;
                if(rank>1){var fang=Assets.MeshObject(halo,"Tide fang",Assets.Dagger,Assets.Bone,turn*Vector3.up).transform;fang.localRotation=turn;fang.localScale=Vector3.one*(rank==3?1.35f:1.10f);}
            }
            marks=new Vector3[rank];edges=new GroundCircle[rank];clocks=new GroundCircle[rank];
            for(int i=0;i<rank;i++){
                edges[i]=new GroundCircle(transform,"Undertow limit",Assets.ProjectileCyan,.064f);
                clocks[i]=new GroundCircle(transform,"Closing tide",Assets.ProjectileAmber,.048f);
            }
        }

        void ClearMarks(){
            remaining=0;
            for(int i=0;i<rank;i++){edges[i].Hide();clocks[i].Hide();}
        }
        protected override void OnSpawn(){
            ClearMarks();side=Game.Random.Sign();cooldown=1.65f;
        }
        public override void Hit(float amount,EnemyHitbox box,Vector3 position){
            if(Armed&&remaining>0&&box&&box.isWeakPoint){
                ClearMarks();cooldown=3.1f;
                Game.Pool.Impact(position,Assets.ProjectileCyan,1.25f);
                Game.Audio.Play(Sfx.EnemyDeflect,position,.68f,.65f,true);
            }
            base.Hit(amount,box,position);
        }
        void Inscribe(Vector3 player,Vector3 lateral){
            remaining=warningDuration=TideRules.Warning(rank,Enraged);
            for(int i=0;i<rank;i++){
                var p=player+(i==0?0:i==1?1:-1)*BossEncounterRules.SealSpacing(rank)*lateral;
                p.y=Game.ArenaGround(p.x,p.z)+.055f;
                marks[i]=p;
                edges[i].Draw(Game,p,Radius);
                clocks[i].Draw(Game,p,Radius);
            }
            Game.Audio.Play(Sfx.SpawnBass,player,.58f,1.34f,true);
        }
        protected override void Step(float dt){
            for(int i=0;i<arms.Length;i++)
                arms[i].localRotation=Quaternion.Euler(18*Mathf.Cos(Age*3+i),0,360f*i/arms.Length+Mathf.Sin(Age*4+i)*16);
            halo.Rotate(0,side*(remaining>0?135:24)*dt,0);
            var target=Game.Player.transform.position;
            if(remaining>0){
                remaining-=dt;
                bool caught=false;
                for(int i=0;i<rank;i++){
                    clocks[i].Draw(Game,marks[i],Radius*Mathf.Max(.035f,remaining/warningDuration));
                    if(remaining>0)continue;
                    var p=marks[i];
                    Game.Pool.Impact(p+Vector3.up*.32f,Assets.ProjectileViolet,Radius);
                    Game.Pool.Sparks(p,8);
                    caught|=TideRules.InSeal(target.x-p.x,target.z-p.z,Radius);
                }
                if(remaining<=0){
                    ClearMarks();cooldown=Enraged?1.95f:5.6f-rank*.72f;
                    side=-side;
                    if(caught&&target.y<Game.ArenaGround(target.x,target.z)+1.1f)Game.EnemyContact(target,BossEncounterRules.SealDamage(rank));
                    if(rank==3&&Game.Playing)Game.Pool.CastBolt(this);
                }
                return;
            }
            var p0=transform.position;
            var gap=target-p0;gap.y=0;
            var dir=gap.sqrMagnitude<.01f?Vector3.forward:gap.normalized;
            var lateral=Vector3.Cross(Vector3.up,dir)*side;
            p0+=(dir*Mathf.Clamp(gap.magnitude-8,-2,4)+lateral*2.7f)*dt;
            p0.y=0;p0=Vector3.ClampMagnitude(p0,Game.MovementLimit(21));
            p0.y=Game.ArenaGround(p0.x,p0.z)+1.3f+rank*.33f+.19f*Mathf.Sin(Age*2.7f);
            transform.position=p0;
            Face(target+Vector3.up*1.35f,dt);
            cooldown-=dt;
            if(cooldown<=0&&gap.sqrMagnitude<17*17)Inscribe(target,lateral);
        }
    }
}
