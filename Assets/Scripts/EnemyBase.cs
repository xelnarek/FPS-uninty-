using UnityEngine;

namespace EmberArena
{
    internal static class ArenaRandomVectors
    {
        public static Vector2 InsideUnitCircle(ArenaRandom random)
        {
            for(int i=0;i<16;i++)
            {
                var point=new Vector2(random.Range(-1f,1f),random.Range(-1f,1f));
                if(point.sqrMagnitude<=1f&&point.sqrMagnitude>.0001f)return point;
            }
            return Vector2.right*.25f;
        }
        public static Vector3 InsideUnitSphere(ArenaRandom random)
        {
            for(int i=0;i<16;i++)
            {
                var point=new Vector3(random.Range(-1f,1f),random.Range(-1f,1f),random.Range(-1f,1f));
                if(point.sqrMagnitude<=1f&&point.sqrMagnitude>.0001f)return point;
            }
            return Vector3.up*.25f;
        }
    }

    // Reusable contour for a horizontal damage/ward radius on sloped ground.
    // Rebuild only after the centre or radius moves enough to change the silhouette.
    internal sealed class GroundCircle
    {
        const int Samples=48;
        static readonly Vector3[] offsets=UnitCircle();
        readonly Vector3[] points=new Vector3[Samples];
        readonly LineRenderer line;
        Vector3 last;
        float lastRadius=-1;
        static Vector3[] UnitCircle(){
            var result=new Vector3[Samples];
            for(int i=0;i<Samples;i++){
                float angle=i*2*Mathf.PI/Samples;
                result[i]=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
            }
            return result;
        }
        public GroundCircle(Transform parent,string name,Material material,float width){
            var obj=new GameObject(name);
            obj.transform.SetParent(parent,false);
            line=obj.AddComponent<LineRenderer>();
            line.useWorldSpace=true;line.loop=true;line.positionCount=Samples;
            line.startWidth=line.endWidth=width;line.sharedMaterial=material;
            line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows=false;line.enabled=false;
        }
        public void Hide(){line.enabled=false;lastRadius=-1;}
        public void Draw(GameLoopManager game,Vector3 centre,float radius){
            centre.y=0;
            if((centre-last).sqrMagnitude<.0025f&&Mathf.Abs(lastRadius-radius)<.025f)return;
            last=centre;lastRadius=radius;
            for(int i=0;i<Samples;i++){
                var p=centre+offsets[i]*radius;
                p.y=game.VisualGround(p.x,p.z)+.075f;
                points[i]=p;
            }
            line.SetPositions(points);line.enabled=true;
        }
        internal bool AboveFloor(GameLoopManager game){
            if(!line.enabled)return false;
            for(int i=0;i<Samples;i++){
                var p=line.GetPosition(i);
                float gap=p.y-game.ArenaGround(p.x,p.z);
                if(gap<.02f||gap>.13f)return false;
            }
            return true;
        }
    }

    public abstract class EnemyBase : MonoBehaviour
    {
        protected GameLoopManager Game;
        protected RetroAssets Assets;
        protected Transform Visual;
        protected Renderer MainRenderer;GameObject warning,eliteMark;Renderer eliteRing,eliteGlyph;MeshFilter eliteGlyphMesh;
        protected AudioSource Loop;
        protected float Age,Telegraph,Flash;
        public Vector3 Travel {get;private set;}
        float chill, brand, stagger,bellMark;public float SmokeChillRemaining=>Game&&Game.SmokeMode?chill:0;
        public bool CanResonate=>Armed&&Kind!=EnemyKind.Centipede;
        public float SmokeResonanceMark=>Game&&Game.SmokeMode?bellMark:0;
        public float SmokeStagger=>Game&&Game.SmokeMode?stagger:0;
        public bool Resonate(){
            if(!CanResonate)return false;
            bool boss=BossTitle!=null,elite=Mutation!=EliteAffix.None;
            stagger=Mathf.Max(stagger,CombatBellRules.Stagger(boss,elite));
            bellMark=Mathf.Max(bellMark,CombatBellRules.Mark(boss,elite));
            if(!boss&&!elite)chill=Mathf.Max(chill,CombatBellRules.Slow);
            return true;
        }
        FocusMode? killingForm;DropWeaponKind killingWeapon;
        public bool WeaponHit(FocusMode mode,float power,EnemyHitbox box,Vector3 where,DropWeaponKind weapon=DropWeaponKind.None){
            float previous=Health;
            bool detonate=brand>0&&mode!=FocusMode.EmberStar;
            killingForm=mode;killingWeapon=weapon;
            Hit(power*(detonate?1.45f:1),box,where);
            killingForm=null;killingWeapon=DropWeaponKind.None;
            if(Active&&Health>=previous)return false;
            if(detonate){
                brand=0;Game.Pool.Impact(where,Assets.ProjectileAmber,1.35f);
                Game.Pool.Sparks(where,7);Game.Audio.Play(Sfx.CriticalHit,where,.52f,.72f,true);
            }
            if(Active){
                if(mode==FocusMode.EmberStar)brand=2.2f;
                if(BossTitle==null&&Kind!=EnemyKind.Centipede){
                    if(mode==FocusMode.Scythe||(box&&box.isWeakPoint&&Game.Relics.Rank(PerkKind.Salt)>0))chill=Game.Relics.ChillDuration;
                    if(mode==FocusMode.StormOrb)stagger=.32f;
                }
            }
            return true;
        }
        protected float Health;static int nextDamageOwner;int damageOwner;
        public EnemyKind Kind {get;private set;}
        public EliteAffix Mutation{get;private set;}
        public bool EliteMarkVisible=>eliteMark&&eliteMark.activeInHierarchy;
        public bool Active {get;private set;}
        public bool Enraged{get;private set;}
        public bool Armed=>Active&&Telegraph<=0;
        public virtual Vector3 Aim=>transform.position;
        public virtual bool WindingUp=>false;
        public virtual string PhaseLabel=>"";
        bool tintActive;
        public virtual string BossTitle=>null;
        public float HealthFraction=>Health/(HP*EliteRules.Health(Mutation));
        internal int SpawnGeneration=>damageOwner;
        internal bool CanReceiveStitch=>Armed&&BossTitle==null&&CovenantEnemyRules.HealEligible(Kind)&&HealthFraction<.82f;
        internal float ReceiveStitch(){
            if(!CanReceiveStitch)return 0;
            float amount=CovenantEnemyRules.Heal(Health,HP*EliteRules.Health(Mutation));
            Health+=amount;return amount;
        }
        public int PoolIndex {get;set;}=-1;
        MaterialPropertyBlock block;
        static readonly int Emission=Shader.PropertyToID("_EmissionColor");
        static readonly int ColorId=Shader.PropertyToID("_Color");
        static readonly int ContactOpacityId=Shader.PropertyToID("_Opacity"),ContactPenumbraId=Shader.PropertyToID("_Penumbra");
        MeshRenderer contact;MaterialPropertyBlock contactBlock;float contactOpacity=-1,contactPenumbra=-1;
        public void Setup(GameLoopManager game,RetroAssets assets,EnemyKind kind)
        {
            Game=game;Assets=assets;Kind=kind;
            Visual=new GameObject("Body").transform;Visual.SetParent(transform,false);
            block=new MaterialPropertyBlock();
            Loop=gameObject.AddComponent<AudioSource>();Loop.playOnAwake=false;Loop.loop=true;Loop.spatialBlend=1;Loop.rolloffMode=AudioRolloffMode.Logarithmic;Loop.minDistance=1.5f;Loop.maxDistance=30;Loop.volume=.25f;
            Build();
            if(kind!=EnemyKind.Centipede)Assets.Nightmare.Attach(Visual,kind,MainRenderer?MainRenderer.transform:null);
            if(Assets.ContactShadow&&Assets.ContactQuad){
                var ground=Assets.MeshObject(transform,"Soft ground contact",Assets.ContactQuad,Assets.ContactShadow,Vector3.zero);
                contact=ground.GetComponent<MeshRenderer>();contact.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;contact.receiveShadows=false;contact.enabled=false;
                contactBlock=new MaterialPropertyBlock();
            }
            warning=Assets.MeshObject(transform,"Summon warning",Assets.Ring,BossTitle==null?Assets.Amber:Assets.Violet,Vector3.zero);warning.SetActive(false);
            if(EliteRules.Eligible(Kind)){
                eliteMark=new GameObject("Elite mutation seal");eliteMark.transform.SetParent(transform,false);eliteMark.transform.localPosition=Vector3.up*.95f;
                var ring=Assets.MeshObject(eliteMark.transform,"Elite halo",Assets.IrisRim,Assets.ProjectileAmber,Vector3.zero);ring.transform.localScale=new Vector3(.74f,.16f,.74f);eliteRing=ring.GetComponent<Renderer>();
                var symbol=Assets.MeshObject(eliteMark.transform,"Elite glyph",Assets.Gem,Assets.ProjectileAmber,Vector3.up*.22f);symbol.transform.localScale=Vector3.one*.78f;eliteGlyph=symbol.GetComponent<Renderer>();eliteGlyphMesh=symbol.GetComponent<MeshFilter>();
                eliteRing.shadowCastingMode=eliteGlyph.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;eliteMark.SetActive(false);
            }
            gameObject.SetActive(false);
        }
        // A specimen is built on an inactive staging object and never spawned.
        internal Transform BuildBestiarySpecimen(GameLoopManager owner,RetroAssets assets,EnemyKind kind){
            Game=owner;Assets=assets;Kind=kind;Visual=new GameObject("Body").transform;Visual.SetParent(transform,false);
            Build();if(kind!=EnemyKind.Centipede)Assets.Nightmare.Attach(Visual,kind,MainRenderer?MainRenderer.transform:null);return Visual;
        }
        // A single shared procedural quad per pooled enemy; visual grounding
        // remains available even when real-time shadows are disabled on mobile.
        void LateUpdate(){UpdateContact();}
        void UpdateContact(){
            if(!contact)return;
            var p=transform.position;float ground=Game.ArenaGround(p.x,p.z);float altitude=p.y-ground;float radius=VisualDepthRules.ShadowRadius(HitRadius,altitude);
            bool visible=Armed&&!WindingUp&&VisualDepthRules.ShadowInside(p.x,p.z,radius,p.y-ground,Game.ActiveArenaRadius);
            contact.enabled=visible;if(!visible)return;
            contact.transform.SetPositionAndRotation(new Vector3(p.x,ground+.047f,p.z),Quaternion.identity);
            contact.transform.localScale=new Vector3(radius,1,radius);
            float opacity=VisualDepthRules.ShadowOpacity(Game.Renderer.Quality,altitude);float penumbra=SurfaceClarityRules.HeightPenumbra(altitude);
            if(Mathf.Abs(opacity-contactOpacity)>.01f||Mathf.Abs(penumbra-contactPenumbra)>.01f){contactOpacity=opacity;contactPenumbra=penumbra;contactBlock.SetFloat(ContactOpacityId,opacity);contactBlock.SetFloat(ContactPenumbraId,penumbra);contact.SetPropertyBlock(contactBlock);}
        }
        public bool VerifySmokeContact(){
            if(!Game.SmokeMode||!contact)return false;
            UpdateContact();
            return Active&&contact.enabled&&contact.sharedMaterial==Assets.ContactShadow&&contact.GetComponent<MeshFilter>().sharedMesh==Assets.ContactQuad&&
                Mathf.Abs(contact.transform.position.y-Game.ArenaGround(transform.position.x,transform.position.z)-.047f)<.001f&&contactOpacity>.05f&&contactOpacity<=.40f&&Mathf.Abs(contactPenumbra-SurfaceClarityRules.HeightPenumbra(transform.position.y-Game.ArenaGround(transform.position.x,transform.position.z)))<=.011f&&
                !contact.GetComponent<Collider>()&&!contact.GetComponent<Light>()&&contact.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        protected abstract void Build();
        protected virtual void OnSpawn(){}
        protected virtual void Step(float dt){}
        protected virtual float HitRadius=>.6f;
        // Optional horizontal keep-out distance from the first-person camera.
        public virtual float CameraClearanceDistance=>0f;
        // An armed body has its own solid radius, separate from attack range and weak points.
        public virtual int BodyVolumeCount=>1;
        public virtual bool TryBodySphere(int index,out Vector3 center,out float radius){
            center=transform.position;
            radius=Mathf.Clamp(HitRadius*.82f,.24f,1.35f);
            return index==0&&Armed&&HitRadius>0&&center.y>=-.15f;
        }
        public virtual Vector3 NudgeBody(Vector3 correction){
            correction.y=0;var before=transform.position;var after=before+correction;
            if(Game.AtArenaFloor(before.x,before.z)){
                var flat=Vector2.ClampMagnitude(new Vector2(after.x,after.z),Game.ActiveArenaRadius-.12f);
                after.x=flat.x;after.z=flat.y;
            }
            transform.position=after;return after-before;
        }
        public int CollisionDamage=>EliteRules.ContactDamage(Kind==EnemyKind.Centipede||Kind==EnemyKind.Maw||BossTitle!=null?55:Kind==EnemyKind.Squid||Kind==EnemyKind.SkullII||Kind==EnemyKind.Wraith||Kind==EnemyKind.RiftMoth||Kind==EnemyKind.RuinHarbinger?45:34,Mutation);

        protected virtual Sfx Voice=>Sfx.SkullLoop;
        protected virtual float HP=>1f;
        public void Spawn(Vector3 p,EliteAffix mutation=EliteAffix.None)
        {
            Mutation=EliteRules.Valid(Kind,mutation);if(MainRenderer){MainRenderer.SetPropertyBlock(null);block.Clear();}tintActive=false;
            if(contact){contact.enabled=false;contactOpacity=-1;}
            transform.SetPositionAndRotation(p,Quaternion.identity);
            Travel=Vector3.zero;brand=chill=stagger=bellMark=0;Active=true;Enraged=false;gameObject.SetActive(true);Age=0;deflectAt=0;Telegraph=EliteRules.Warning(Mutation);Flash=0;Health=HP*EliteRules.Health(Mutation);
            if(eliteMark){eliteMark.SetActive(Mutation!=EliteAffix.None);if(Mutation!=EliteAffix.None){Material ink=Mutation==EliteAffix.Carapace?Assets.ProjectileAmber:Mutation==EliteAffix.Frenzy?Assets.ProjectileCyan:Assets.ProjectileEmber;eliteRing.sharedMaterial=eliteGlyph.sharedMaterial=ink;eliteGlyphMesh.sharedMesh=Mutation==EliteAffix.Carapace?Assets.EliteArmorGlyph:Mutation==EliteAffix.Frenzy?Assets.EliteFrenzyGlyph:Assets.EliteBloodGlyph;eliteMark.transform.localRotation=Quaternion.identity;}}
            if(Loop){Loop.clip=Game.Audio.Clip(Voice);Loop.volume=.25f*Game.Audio.SfxVolume;Loop.Play();}
            damageOwner=unchecked(++nextDamageOwner);OnSpawn();Face(new Vector3(Game.Player.transform.position.x,p.y,Game.Player.transform.position.z),1);warning.SetActive(true);warning.transform.position=new Vector3(p.x,Game.ArenaGround(p.x,p.z)+.032f,p.z);warning.transform.rotation=Quaternion.identity;Game.Audio.PlaySpawn(p,BossTitle!=null);
        }
        public void Tick(float dt)
        {
            if(!Active)return;
            Age+=dt;if(Loop&&Mathf.Abs(Loop.volume-.25f*Game.Audio.SfxVolume)>.001f)Loop.volume=.25f*Game.Audio.SfxVolume;Telegraph=Mathf.Max(0,Telegraph-dt);Flash=Mathf.Max(0,Flash-dt);
            // A stable body does not need a material property upload every frame.
            brand=Mathf.Max(0,brand-dt);chill=Mathf.Max(0,chill-dt);stagger=Mathf.Max(0,stagger-dt);bellMark=Mathf.Max(0,bellMark-dt);
            bool animateTint=Telegraph>0||Flash>0||Enraged||brand>0||chill>0||stagger>0||bellMark>0;
            // Emission is an additive cue, never a white material replacement.
            // An unmarked body has no property block; the normal Lit material
            // remains batchable and preserves the Blender-painted surface.
            if(MainRenderer&&animateTint){
                var original=MainRenderer.sharedMaterial.HasProperty(Emission)?MainRenderer.sharedMaterial.GetColor(Emission):Color.black;
                float wave=Game.Player.ReduceMotion?0:Mathf.Sin(Age*9)*.04f;
                Color cue=Telegraph>0?new Color(.25f+wave,.035f,.015f):Flash>0?new Color(.32f,.11f,.045f):
                    bellMark>0?new Color(.30f,.16f,.035f):stagger>0?new Color(.10f,.04f,.25f):brand>0?new Color(.30f+wave,.08f,.015f):
                    chill>0?new Color(.015f,.22f,.095f):new Color(.28f+wave,.045f,.017f);
                block.Clear();block.SetColor(Emission,original+cue);MainRenderer.SetPropertyBlock(block);
            }else if(MainRenderer&&tintActive){MainRenderer.SetPropertyBlock(null);block.Clear();}
            tintActive=animateTint;
            if(eliteMark&&Mutation!=EliteAffix.None&&!Game.Player.ReduceMotion)eliteMark.transform.localRotation=Quaternion.Euler(0,Age*55f,0);
            if(Telegraph>0){float radius=(BossTitle==null?1.05f:2.1f)*(.45f+.55f*Telegraph/EliteRules.Warning(Mutation));warning.transform.localScale=new Vector3(radius,1,radius);return;}
            Vector3 from=transform.position;
            if(stagger<=0)Step((BossTitle==null?dt*Game.ArenaEvents.EnemySpeed:dt)*RunOptions.EnemyTempo(Game.RunDifficulty)*(chill>0?.52f:1)*EliteRules.Tempo(Mutation));
            if(!Active)return;
            if(Game.WideCampaignArena&&Kind!=EnemyKind.Centipede){var p=transform.position;var edge=Vector2.ClampMagnitude(new Vector2(p.x,p.z),Game.ActiveArenaRadius-.65f);transform.position=new Vector3(edge.x,p.y,edge.y);}
            if(dt>.0001f)Travel=Vector3.Lerp(Travel,Vector3.ClampMagnitude((transform.position-from)/dt,13f),Mathf.Min(1,dt*15));
            if(WindingUp){
                if(!warning.activeSelf)warning.SetActive(true);
                var p=transform.position;
                warning.transform.position=new Vector3(p.x,Game.ArenaGround(p.x,p.z)+.056f,p.z);
                warning.transform.rotation=Quaternion.identity;
                float r=(BossTitle==null?.86f:1.55f)+.10f*Mathf.Sin(Age*18);
                warning.transform.localScale=new Vector3(r,1,r);
            }else if(warning.activeSelf)warning.SetActive(false);
            if(Active&&CanContact(Game.Player.transform.position+Vector3.up*.83f,from))Game.EnemyContact(transform.position,CollisionDamage);
            if(Active&&transform.position.y<-8f)Game.Pool.ReturnEnemy(this);
        }
        protected virtual bool CanContact(Vector3 player,Vector3 from)
            =>CrossedPlayer(player,from,transform.position,HitRadius);
        protected bool CrossedPlayer(Vector3 player,Vector3 from,Vector3 to,float radius)
        {
            var travel=Game.Player.FrameDisplacement;
            var gap=from-player+travel;
            var delta=to-from-travel;
            return RiftRules.Intersects(gap.x,gap.y,gap.z,delta.x,delta.y,delta.z,radius);
        }
        protected virtual bool Damage(float amount,EnemyHitbox box){
            float before=Health;Health-=amount;float removed=DamageNumberRules.Amount(before,Health);if(removed>0)Game.ShowEnemyDamage(damageOwner,(box?box.transform.position:transform.position)+Vector3.up*.55f,removed,box&&box.isWeakPoint);if(Health<=0){Kill();return true;}
            if(BossTitle!=null&&AtmosphereRules.Enrage(HealthFraction,Enraged)){Enraged=true;Flash=.45f;Game.Audio.Play(Sfx.Enrage,transform.position,.85f,1,true);Game.Pool.Sparks(transform.position+Vector3.up*.45f,18);}
            return false;
        }
        public bool VerifySmokeEnrage(){
            if(!Game.SmokeMode||BossTitle==null||!Active)return false;
            int before=Game.Audio.EnrageCueCount;Damage(HP*.70f,null);bool result=Enraged&&Game.Audio.EnrageCueCount==before+1;Damage(HP*.03f,null);return result&&Game.Audio.EnrageCueCount==before+1;
        }
        float deflectAt;
        protected void Deflect(Vector3 where){
            if(Age<deflectAt)return;
            deflectAt=Age+.10f;Game.Audio.Play(Sfx.EnemyDeflect,where,.5f);
            Game.Pool.Impact(where,Assets.ProjectileViolet,.38f);Game.Pool.Sparks(where,2);
        }
        public virtual void Hit(float amount,EnemyHitbox box,Vector3 position)
        {
            if(!Active)return;
            if(!Armed){Deflect(position);return;}
            bool weak=box!=null&&box.isWeakPoint;
            float accepted=amount*(weak?HeroRules.Critical(Game.RunHero):1)*Game.Pool.WardMultiplier(this,weak);
            bool criticalCue=Game.HitFeedback(weak);
            if(criticalCue){Game.Pool.Impact(position,Assets.ProjectileAmber,1.04f,accepted>0);Game.Pool.FormSparks(position,5,killingForm);Game.Audio.Play(Sfx.CriticalHit,position,.55f,1,true);}
            else if(Flash<=.03f)Game.Pool.WeaponImpact(position,killingForm,weak,accepted>0,killingWeapon);
            Flash=.11f;if(!weak)Game.Audio.Play(Sfx.EnemyHit,position,.37f);
            float beforeHp=Health;bool marked=bellMark>0&&accepted>0;
            Damage(CombatBellRules.Amplify(accepted,bellMark),box);
            if(marked&&Health<beforeHp)bellMark=0;
            if(Active&&Health<beforeHp)Game.Pool.AnatomicalHit(position,Kind,weak);
        }
        protected virtual int Drops=>0;
        protected void Kill()
        {
            if(!Active)return;
            Vector3 p=transform.position;if(Game.WeaponDrops)Game.WeaponDrops.RegisterKill(p,BossTitle!=null);Game.RegisterKill(BossTitle!=null,Kind,confirmedEnemyDeath:true);Game.Audio.Play(Sfx.EnemyDeath,p,BossTitle!=null?.9f:.7f,BossTitle!=null?.64f:Kind==EnemyKind.Wraith?1.27f:Kind==EnemyKind.Maw?.76f:1f);Game.Pool.DeathBurst(p,Kind,BossTitle!=null,killingForm);
            int reward=Game.ArenaEvents.BonusDrops(Drops,BossTitle!=null)+EliteRules.ExtraDrops(Mutation)+(Game.Profile.ExtraGem(Game.Score.Kills)?1:0)+(Kind==EnemyKind.SkullI&&WaveBudget.BonusGem(Game.Score.Kills,Game.Rules.Level)?1:0);for(int i=0;i<reward;i++)Game.Pool.SpawnGem(p+Random.insideUnitSphere*.22f);
            Game.Pool.ReturnEnemy(this);
        }
        protected void AttachHit(GameObject g,float r,bool weak=false,int segment=-1)
        {
            // Primitive colliders have been disabled by RetroAssets; the actual hitbox is attached separately.
            var holder=new GameObject("Hitbox");holder.transform.SetParent(g.transform,false);
            holder.transform.localScale=Vector3.one;
            var col=holder.AddComponent<SphereCollider>();col.radius=r;col.isTrigger=true;
            var box=holder.AddComponent<EnemyHitbox>();box.Owner=this;box.isWeakPoint=weak;box.Segment=segment;
        }
        protected GameObject Part(PrimitiveType type,string name,Material material,Vector3 p,Vector3 scale)=>Assets.Primitive(Visual,type,name,material,p,scale);
        protected void Face(Vector3 target,float dt,float speed=10)
        {
            Vector3 dir=target-transform.position;if(dir.sqrMagnitude>.0001f)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(dir),Mathf.Clamp01(speed*dt));
        }
        public void StopLoop(){if(Loop)Loop.Stop();}
        public virtual void Despawn(){if(MainRenderer){MainRenderer.SetPropertyBlock(null);block.Clear();}tintActive=false;Active=false;Mutation=EliteAffix.None;if(eliteMark)eliteMark.SetActive(false);PoolIndex=-1;if(Loop)Loop.Stop();gameObject.SetActive(false);}
    }
}
