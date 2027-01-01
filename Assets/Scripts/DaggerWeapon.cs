using UnityEngine;

namespace EmberArena
{
    public sealed class DaggerWeapon : MonoBehaviour
    {
        GameLoopManager game;
        PlayerController player;
        Light handLight;
        Material handMaterial;
        Transform flare,focusArt,rankRing,ritualCore; readonly Transform[] shutters=new Transform[2]; Material runeInlay; float visualKick,visualVelocity,runeHeat;
        readonly Transform[] forms=new Transform[5],spinners=new Transform[5];
        readonly Transform[] dropWeaponModels=new Transform[3];
        readonly Transform[] talons=new Transform[3];
        readonly Mesh[] focusHigh=new Mesh[5],focusLow=new Mesh[5];
        readonly MeshFilter[] authoredFocusParts=new MeshFilter[7];
        Material focusPlating;bool lowFocus;
        GameObject castRing;Renderer castRenderer;float castPulse;
        float holdTime,carry,quiet,modeCooldown,alternateCooldown,recoil;
        bool previous,spraying,lastEvolved,previousAuto,tapEmitted;
        public float AltReady
        {
            get
            {
                float cooldown=DropWeaponActive?WeaponDropRules.AlternateCooldown(game.WeaponDrops.ActiveWeapon):FocusAlternate.Cooldown(Mode);
                return cooldown<=0?1:Mathf.Clamp01(1-alternateCooldown/cooldown);
            }
        }
        int lastLevel;
        Vector3 handRest;
        public bool Firing { get; private set; } public bool CastVisible=>castRing&&castRing.activeSelf;
        public bool DropWeaponActive=>game!=null&&game.WeaponDrops&&game.WeaponDrops.HasActiveWeapon;
        public float AimLeadTime(float distance,bool alternate){
            if(!DropWeaponActive)return MobileAssistRules.LeadTime(distance,Mode,alternate);
            var kind=game.WeaponDrops.ActiveWeapon;
            var form=WeaponDropRules.ProjectileForm(kind,alternate);
            bool guided=alternate&&WeaponDropRules.AlternateGuided(kind);
            float speed=MobileAssistRules.ProjectileSpeed(form,guided)*WeaponDropRules.ProjectileSpeedMultiplier(kind);
            return Mathf.Min(.24f,Mathf.Max(0,distance-.5f)/Mathf.Max(1,speed));
        }
        public float FocusReady=>DropWeaponActive?Mathf.Clamp01(1-modeCooldown/WeaponDropRules.FireInterval(game.WeaponDrops.ActiveWeapon)):
            Mode==FocusMode.Daggers?1:Mathf.Clamp01(1-modeCooldown/FocusRules.Interval(Mode));
        public FocusMode Mode{get;private set;}
        public bool Evolved=>game!=null&&game.Relics.Evolved(Mode);
        public int DisplayModeId=>DropWeaponActive?game.WeaponDrops.DisplayId:(int)Mode+(Evolved?EvolutionRules.Forms:0);
        public string ModeName
        {
            get
            {
                if(DropWeaponActive)return game.WeaponDrops.HudLabel;
                return Evolved?EvolutionRules.Name(Mode):Mode==FocusMode.Lance?"LANCA PUSTKI":Mode==FocusMode.Scythe?"SIERP ŻNIWIARZA":Mode==FocusMode.EmberStar?"GWIAZDA POPIOŁU":Mode==FocusMode.StormOrb?"OKO BURZY":"SZTYLETY";
            }
        }
        public void CycleMode()=>SelectMode(HeroRules.NextForm(Mode,game.Rules.Level,game.RunHero));
        public void CycleModeBackward()=>SelectMode(HeroRules.PreviousForm(Mode,game.Rules.Level,game.RunHero));
        public bool SelectMode(FocusMode value){if(!HeroRules.FormAllowed(value,game.Rules.Level,game.RunHero))return false;if(Mode==value)return true;Mode=value;holdTime=carry=0;previous=spraying=tapEmitted=false;modeCooldown=Mathf.Max(modeCooldown,.18f);ApplyLevel();return true;}
        public bool AttractGems => ArenaRules.Magnet(Firing,quiet,game.Playing);
        public void Setup(GameLoopManager manager,PlayerController owner,RetroAssets assets)
        {
            game=manager;player=owner;handRest=player.Hand.localPosition;
            handMaterial=assets.Surface(new Color(.82f,.12f,.06f),new Color(2.4f,.12f,.035f));
            BuildFocusArt(assets);
            WeaponDropArt.BuildHeldModels(assets,player.Hand,dropWeaponModels);
            castRing=assets.MeshObject(player.Hand,"Transient spell aperture",assets.IrisRim,assets.ProjectileEmber,new Vector3(0,.085f,.30f));castRing.transform.localRotation=Quaternion.Euler(-90,0,0);castRenderer=castRing.GetComponent<Renderer>();castRing.SetActive(false);handLight=RetroAssets.Glow(player.Hand,new Color(1,.15f,.05f),6,1.7f);
            flare=assets.MeshObject(castRing.transform,"Ślad zapłonu",assets.ImpactStar,assets.ProjectileCore,Vector3.zero).transform;
            flare.localRotation=Quaternion.Euler(90,0,0);
            ResetWeapon();
        }
        static int ArtIndex(FocusMode mode)=>mode==FocusMode.Lance?1:mode==FocusMode.Scythe?2:mode==FocusMode.EmberStar?3:mode==FocusMode.StormOrb?4:0;
        static Transform Pivot(Transform parent,string name,Vector3 position)
        {
            var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=position;return t;
        }
        static Transform Part(RetroAssets a,Transform parent,string name,Mesh mesh,Material mat,Vector3 pos,Vector3 scale,Vector3 rotation)
        {
            var t=a.MeshObject(parent,name,mesh,mat,pos).transform;
            t.localScale=scale;t.localRotation=Quaternion.Euler(rotation);return t;
        }
        // Original sculptural geometry: closed beveled/quadrilateral plate with a tapered spine.
        // Generated once, then reused for every form; no physics objects or per-frame allocations.
        static Mesh ForgedPlate()
        {
            var vertices=new[]{
                new Vector3(-.72f,-.5f,-.58f),new Vector3(.72f,-.5f,-.58f),new Vector3(.44f,-.5f,.58f),new Vector3(-.44f,-.5f,.58f),
                new Vector3(-1,0,-.35f),new Vector3(1,0,-.35f),new Vector3(.62f,0,.70f),new Vector3(-.62f,0,.70f),
                new Vector3(-.48f,.5f,-.40f),new Vector3(.48f,.5f,-.40f),new Vector3(.25f,.5f,.46f),new Vector3(-.25f,.5f,.46f)};
            int[] indices={0,1,2,0,2,3,8,10,9,8,11,10,
                0,4,5,0,5,1,1,5,6,1,6,2,2,6,7,2,7,3,3,7,4,3,4,0,
                4,8,9,4,9,5,5,9,10,5,10,6,6,10,11,6,11,7,7,11,8,7,8,4};
            var mesh=new Mesh{name="Forged bevel plate",vertices=vertices,triangles=indices};
            mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        // Closed six-point bronze seal: front and rear bevels, UVs and solid thickness.
        // Screen-facing VFX sprites are never reused as a physical weapon surface.
        static Mesh ForgedStarSeal(){
            const int n=12, rings=4;var v=new Vector3[n*rings+2];var uv=new Vector2[v.Length];
            float[] shrink={.78f,1f,.96f,.78f},z={-.18f,-.07f,.07f,.13f};
            for(int j=0;j<rings;j++)for(int i=0;i<n;i++){
                float angle=i*Mathf.PI*2/n,r=(i%2==0?1f:.62f)*shrink[j];
                var point=new Vector3(Mathf.Cos(angle)*r,Mathf.Sin(angle)*r,z[j]);v[j*n+i]=point;uv[j*n+i]=new Vector2(.5f+.5f*point.x,.5f+.5f*point.y);
            }
            int front=n*rings,back=front+1;v[front]=new Vector3(0,0,z[0]);v[back]=new Vector3(0,0,z[3]);uv[front]=uv[back]=Vector2.one*.5f;
            var tris=new int[n*(rings-1)*6+n*6];int t=0;
            for(int i=0;i<n;i++){
                int k=(i+1)%n;tris[t++]=front;tris[t++]=k;tris[t++]=i;
                for(int j=0;j<rings-1;j++){
                    int a=j*n+i,b=j*n+k,c=(j+1)*n+k,d=(j+1)*n+i;
                    tris[t++]=a;tris[t++]=b;tris[t++]=c;tris[t++]=a;tris[t++]=c;tris[t++]=d;
                }
                tris[t++]=back;tris[t++]=(rings-1)*n+i;tris[t++]=(rings-1)*n+k;
            }
            var m=new Mesh{name="Forged closed six-point seal",vertices=v,triangles=tris,uv=uv};m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();return m;
        }
        void BuildFocusArt(RetroAssets a)
        {
            focusArt=Pivot(player.Hand,"Relic gauntlet focus",new Vector3(0,.082f,.09f));
            var brass=a.Surface(new Color(.49f,.31f,.13f),new Color(.045f,.021f,.005f));
            if(brass.HasProperty("_Metallic"))brass.SetFloat("_Metallic",.58f);
            ArenaMaterialPipeline.SetSmoothness(brass,.38f);
            Mesh plate=a.Own(ForgedPlate());BuildAuthoredFocus(a);
            BuildRitualAperture(a,plate);
            Part(a,focusArt,"Raised forged socket",plate,a.Metal,Vector3.zero,new Vector3(.111f,.052f,.13f),Vector3.zero);
            Part(a,focusArt,"Bronze socket bezel",a.IrisRim,brass,new Vector3(0,.032f,0),new Vector3(.094f,.073f,.094f),Vector3.zero);
            Part(a,focusArt,"Ritual seal heart",a.Gem,handMaterial,new Vector3(0,.055f,0),new Vector3(.31f,.18f,.31f),Vector3.zero);
            for(int i=0;i<5;i++){
                var turn=Quaternion.Euler(0,72*i,0);
                Part(a,focusArt,"Inlaid seal tooth",a.Gem,brass,new Vector3(0,.034f,0)+turn*Vector3.forward*.098f,Vector3.one*.092f,new Vector3(0,72*i,0));
            }
            rankRing=Part(a,focusArt,"Ascendant rune ring",a.IrisRim,handMaterial,new Vector3(0,.021f,0),new Vector3(.12f,.033f,.12f),Vector3.zero);
            for(int i=0;i<forms.Length;i++){
                forms[i]=Pivot(focusArt,"Relic form "+i,new Vector3(0,.055f,.015f));
                spinners[i]=Pivot(forms[i],"Kinetic spell assembly",Vector3.zero);
            }
            Transform t=forms[0];
            for(int i=0;i<3;i++){
                float x=(i-1)*.067f;float shift=i==1?.035f:0;
                talons[i]=Pivot(t,"Retractable ember talon "+i,new Vector3(x,.015f,.075f+shift));
                if(focusPlating&&focusHigh[0]&&focusLow[0])
                    authoredFocusParts[i]=Part(a,talons[i],"Blender forged talon",lowFocus?focusLow[0]:focusHigh[0],focusPlating,new Vector3(0,.015f,0),Vector3.one*.092f,Vector3.zero).GetComponent<MeshFilter>();
                else Part(a,talons[i],"Forged talon spine",a.Dagger,a.Metal,new Vector3(0,.03f,.05f),new Vector3(.42f,.44f,.42f),new Vector3(64,0,0));
                Part(a,talons[i],"Inset glowing edge",a.Dagger,handMaterial,new Vector3(0,.052f,.08f),new Vector3(.18f,.36f,.18f),new Vector3(64,0,0));
            }
            t=forms[1];
            if(focusPlating&&focusHigh[1]&&focusLow[1]){
                authoredFocusParts[3]=Part(a,t,"Blender void lance",lowFocus?focusLow[1]:focusHigh[1],focusPlating,new Vector3(0,.015f,.03f),Vector3.one*.105f,Vector3.zero).GetComponent<MeshFilter>();
                Part(a,t,"Void lance rune crystal",a.Gem,handMaterial,new Vector3(0,.043f,.13f),Vector3.one*.16f,Vector3.zero);
            }else{
                Part(a,t,"Long void prism",a.Dagger,handMaterial,new Vector3(0,.015f,.12f),new Vector3(.53f,.78f,.53f),new Vector3(89,0,0));
                for(int i=-1;i<=1;i+=2)
                    Part(a,t,"Braced lance channel",a.Dagger,brass,new Vector3(i*.047f,0,.066f),new Vector3(.32f,.48f,.22f),new Vector3(89,0,i*8));
            }
            Part(a,spinners[1],"Closed lance chamber",a.IrisRim,a.Metal,new Vector3(0,.0f,.10f),new Vector3(.08f,.055f,.08f),new Vector3(90,0,0));
            Part(a,spinners[1],"Narrow luminous chamber",a.IrisRim,handMaterial,new Vector3(0,0,.13f),new Vector3(.069f,.04f,.069f),new Vector3(90,0,0));
            t=spinners[2];
            // Single shared closed twin-crescent mesh, retaining the kinetic pivot.
            if(focusPlating&&focusHigh[2]&&focusLow[2]){
                authoredFocusParts[4]=Part(a,t,"Blender twin reaper",lowFocus?focusLow[2]:focusHigh[2],focusPlating,new Vector3(0,.025f,.015f),Vector3.one*.10f,Vector3.zero).GetComponent<MeshFilter>();
                for(int i=-1;i<=1;i+=2)
                    Part(a,t,"Reaper spectral rune",a.Gem,handMaterial,new Vector3(i*.075f,.045f,.058f),Vector3.one*.15f,Vector3.zero);
            }else for(int i=-1;i<=1;i+=2){
                Part(a,t,"Reaper crescent steel",a.Crescent,a.Metal,new Vector3(i*.078f,.025f,.075f),new Vector3(.42f,.47f,.42f),new Vector3(-28,0,i*67));
                Part(a,t,"Emerald crescent edge",a.Crescent,handMaterial,new Vector3(i*.078f,.027f,.08f),new Vector3(.34f,.31f,.34f),new Vector3(-28,0,i*67));
            }
            Part(a,forms[2],"Reaper spindle",a.Gem,brass,new Vector3(0,.025f,.055f),new Vector3(.26f,.42f,.26f),new Vector3(45,0,0));
            t=spinners[3];
            var starSeal=a.Own(ForgedStarSeal());
            var starFace=Quaternion.Euler(-28,0,0)*Vector3.back;
            var starCenter=new Vector3(0,.005f,.06f);
            if(focusPlating&&focusHigh[3]&&focusLow[3]){
                // Blender face lies in the XZ plane, so turn its raised +Y face
                // towards the same camera-facing normal used by the old seal.
                authoredFocusParts[5]=Part(a,t,"Blender solar medallion",lowFocus?focusLow[3]:focusHigh[3],focusPlating,starCenter,Vector3.one*.095f,new Vector3(-118,0,0)).GetComponent<MeshFilter>();
                Part(a,t,"Ember star inlay",starSeal,handMaterial,starCenter+starFace*.030f,Vector3.one*.032f,new Vector3(-28,0,0));
            }else{
                Part(a,t,"Hammered star medallion",starSeal,brass,starCenter,Vector3.one*.089f,new Vector3(-28,0,0));
                // Offset along actual medallion normal to prevent coplanar depth artifacts.
                Part(a,t,"Ember star inlay",starSeal,handMaterial,starCenter+starFace*.032f,Vector3.one*.045f,new Vector3(-28,0,0));
                for(int i=0;i<4;i++){var r=Quaternion.Euler(0,0,90*i);
                    Part(a,t,"Solar filament",a.Dagger,a.Metal,new Vector3(0,.005f,.05f)+r*Vector3.up*.075f,new Vector3(.12f,.22f,.12f),new Vector3(0,0,90*i));
                }
            }
            t=spinners[4];
            var eyeCenter=new Vector3(0,.039f,.055f);
            bool authoredOrb=focusPlating&&focusHigh[4]&&focusLow[4];
            Part(a,t,"Storm heart",a.Gem,handMaterial,eyeCenter,Vector3.one*(authoredOrb?.32f:.38f),Vector3.zero);
            if(authoredOrb){
                authoredFocusParts[6]=Part(a,t,"Blender open gyroscope cage",lowFocus?focusLow[4]:focusHigh[4],focusPlating,eyeCenter,Vector3.one*.105f,new Vector3(15,0,23)).GetComponent<MeshFilter>();
            }else{
                Part(a,t,"Bronze gyroscope cage",a.IrisRim,brass,eyeCenter,new Vector3(.105f,.068f,.105f),new Vector3(52,0,37));
                Part(a,t,"Obsidian gyroscope cage",a.IrisRim,a.Metal,eyeCenter,new Vector3(.116f,.075f,.116f),new Vector3(-40,0,-50));
            }
            Part(a,t,"Ion filament",a.IrisRim,handMaterial,eyeCenter,new Vector3(.086f,.021f,.086f),new Vector3(90,0,0));
        }
        void BuildAuthoredFocus(RetroAssets a){
            focusPlating=BlenderFocusArt.CreateMaterial(a);
            if(!focusPlating)return;
            string[] names={"Talon","Lance","Sickle","Star","Orb"};
            for(int i=0;i<names.Length;i++){
                var hi=BlenderFocusArt.Load(names[i]+"High",3200);
                var lo=BlenderFocusArt.Load(names[i]+"Low",1600);
                if(hi)focusHigh[i]=a.Own(hi);if(lo)focusLow[i]=a.Own(lo);
            }
            lowFocus=Application.isMobilePlatform;
        }
        // Platform policy: Android low, desktop high unless low graphics.
        // Swap only the shared mesh when quality changes; transforms and spell physics stay fixed.
        void UpdateFocusLod(){
            bool low=Application.isMobilePlatform||game.Renderer&&game.Renderer.Quality==0;
            if(low==lowFocus)return;lowFocus=low;
            for(int i=0;i<authoredFocusParts.Length;i++)if(authoredFocusParts[i]){
                int form=i<3?0:i-2;
                authoredFocusParts[i].sharedMesh=low?focusLow[form]:focusHigh[form];
            }
        }
        public bool VerifyAuthoredFocusModels(){
            if(!game.SmokeMode||!focusPlating)return false;
            for(int i=0;i<focusHigh.Length;i++)if(!focusHigh[i]||!focusLow[i]||
                focusHigh[i].vertexCount<=focusLow[i].vertexCount||
                focusHigh[i].vertexCount>3200||focusLow[i].vertexCount>1600)return false;
            for(int i=0;i<authoredFocusParts.Length;i++)if(!authoredFocusParts[i]||authoredFocusParts[i].GetComponent<Collider>())return false;
            return true;
        }
        // Shared fictional rune chamber; two engraved lids uncover a suspended crystal.
        // Art-only transforms and shared materials; never participate in aim or collision.
        void BuildRitualAperture(RetroAssets a,Mesh plate){
            var blackIron=a.Surface(new Color(.075f,.061f,.063f),new Color(.013f,.004f,.003f));
            if(blackIron.HasProperty("_Metallic"))blackIron.SetFloat("_Metallic",.72f);
            ArenaMaterialPipeline.SetSmoothness(blackIron,.34f);
            runeInlay=a.Surface(new Color(.27f,.035f,.022f),new Color(.48f,.035f,.01f));
            var mount=Pivot(focusArt,"Engraved ritual aperture",new Vector3(0,.067f,-.091f));
            ritualCore=Part(a,mount,"Suspended ember crystal",a.Gem,runeInlay,new Vector3(0,.022f,.008f),new Vector3(.21f,.31f,.21f),new Vector3(0,0,45));
            for(int i=0;i<2;i++){
                float sign=i==0?-1f:1f;
                shutters[i]=Pivot(mount,"Rune shutter "+i,new Vector3(sign*.039f,.028f,0));
                var lid=shutters[i];
                Part(a,lid,"Black forged shell",plate,blackIron,Vector3.zero,new Vector3(.042f,.044f,.058f),Vector3.zero);
                for(int j=0;j<3;j++)
                    Part(a,lid,"Crimson incision",plate,runeInlay,new Vector3((j-1)*.014f,.025f,-.008f),new Vector3(.004f,.003f,.019f),new Vector3(0,sign*27,0));
            }
        }
        void AnimateRitualAperture(float dt){
            float motion=player.ReduceMotion?.22f:player.TouchMode?.82f:1f;
            // Critically damped, bounded motion; low FPS may not overshoot the camera.
            visualKick=Mathf.SmoothDamp(visualKick,0,ref visualVelocity,.10f,12f,dt);
            float action=Mathf.Clamp01(visualKick);
            for(int i=0;i<2;i++){
                float sign=i==0?-1f:1f;
                shutters[i].localPosition=new Vector3(sign*(.039f+action*.044f*motion),.028f+action*.016f*motion,-action*.047f*motion);
                shutters[i].localRotation=Quaternion.Euler(-action*18f*motion,0,sign*action*22f*motion);
            }
            ritualCore.localRotation=Quaternion.Euler(0,game.GameTime*34f*motion,45);
            float heat=Mathf.Clamp01(game.Score.Combo/(float)RunScore.OverdriveThreshold);
            runeHeat=Mathf.Lerp(runeHeat,heat,1-Mathf.Exp(-dt*5));
            float glow=.34f+runeHeat*.3f+action*.32f*motion;
            if(runeInlay.HasProperty("_EmissionColor"))runeInlay.SetColor("_EmissionColor",new Color(glow,glow*.095f,glow*.028f));
        }
        public bool VerifySmokeFocusLayers(){
            if(!game.SmokeMode||!spinners[3])return false;
            var basePlate=spinners[3].Find("Hammered star medallion");var face=spinners[3].Find("Ember star inlay");
            if(authoredFocusParts[5]){
                var body=authoredFocusParts[5];var plate=body.sharedMesh;
                var inset=face?face.GetComponent<MeshFilter>().sharedMesh:null;
                return plate&&(plate==focusHigh[3]||plate==focusLow[3])&&inset&&inset.vertexCount==50&&
                    Vector3.Dot(face.localPosition-body.transform.localPosition,body.transform.localRotation*Vector3.up)>.026f&&
                    !body.GetComponent<Collider>()&&(!handMaterial.HasProperty("_EmissionColor")||handMaterial.GetColor("_EmissionColor").maxColorComponent<=1.05f);
            }
                        if(!basePlate||!face)return false;var mesh=basePlate.GetComponent<MeshFilter>().sharedMesh;
            return mesh&&mesh.name=="Forged closed six-point seal"&&mesh.vertexCount==50&&mesh.triangles.Length==288&&mesh.bounds.size.z>.25f&&
                   mesh.uv.Length==mesh.vertexCount&&face.GetComponent<MeshFilter>().sharedMesh==mesh&&
                   Vector3.Dot(face.localPosition-basePlate.localPosition,basePlate.localRotation*Vector3.back)>.026f&&
                   (!handMaterial.HasProperty("_EmissionColor")||handMaterial.GetColor("_EmissionColor").maxColorComponent<=1.05f);
        }
        public bool VerifySmokeRitualAperture(){
            if(!game.SmokeMode||ritualCore==null||shutters[0]==null||shutters[1]==null)return false;
            bool oldMotion=player.ReduceMotion;
            player.SetReduceMotion(false);ResetWeapon();AnimateRitualAperture(.016f);
            var view=player.View.transform.rotation;
            float closed=Mathf.Abs(shutters[0].localPosition.x);
            int before=game.Pool.ActiveDaggers;
            Tick(.016f,true,false);
            float open=Mathf.Abs(shutters[0].localPosition.x);
            bool intact=game.Pool.ActiveDaggers>before&&open>closed+.012f&&Mathf.Abs(shutters[1].localPosition.x-open)<.001f&&Quaternion.Angle(view,player.View.transform.rotation)<.05f;
            player.SetReduceMotion(true);ResetWeapon();AnimateRitualAperture(.016f);Pulse();AnimateRitualAperture(.016f);
            float reduced=Mathf.Abs(shutters[0].localPosition.x);
            player.SetReduceMotion(oldMotion);ResetWeapon();AnimateRitualAperture(.016f);
            bool ok=intact&&reduced<open&&Mathf.Abs(Mathf.Abs(shutters[0].localPosition.x)-closed)<.001f; if(!ok)Debug.LogError($"APERTURE DETAIL: intact={intact} shots={before}/{game.Pool.ActiveDaggers} closed={closed} open={open} reduced={reduced} restored={shutters[0].localPosition.x} angle={Quaternion.Angle(view,player.View.transform.rotation)}");return ok;
        }
        internal void RefreshAlternateAfterBell(){alternateCooldown=game.Relics.AfterBell(alternateCooldown,true);}
        public void SetDropWeaponVisual(DropWeaponKind kind)
        {
            bool active=WeaponDropRules.Valid(kind);
            previous=spraying=previousAuto=tapEmitted=Firing=false;
            holdTime=carry=0;game.HomingAccumulator=0;
            if(active)modeCooldown=Mathf.Max(modeCooldown,.12f);
            if(focusArt)focusArt.gameObject.SetActive(!active);
            for(int i=0;i<dropWeaponModels.Length;i++)if(dropWeaponModels[i])dropWeaponModels[i].gameObject.SetActive(active&&i==(int)kind-1);
            if(!active)ApplyLevel();else handLight.color=DropTint(kind);
        }
        public void ResetWeapon(){Mode=FocusMode.Daggers;holdTime=carry=quiet=modeCooldown=alternateCooldown=recoil=castPulse=visualKick=visualVelocity=runeHeat=0;if(castRing)castRing.SetActive(false);previousAuto=previous=spraying=tapEmitted=Firing=false;lastLevel=0;lastEvolved=false;ApplyLevel();SetDropWeaponVisual(DropWeaponKind.None);}
        static Color DropTint(DropWeaponKind kind)=>kind==DropWeaponKind.RiftRepeater?new Color(.22f,.86f,1):kind==DropWeaponKind.GravityMaul?new Color(.72f,.35f,1):new Color(.28f,1,.56f);
        void ApplyLevel()
        {
            lastLevel=game.Rules.Level;lastEvolved=Evolved;
            Color color=lastLevel==1?new Color(1,.17f,.07f):lastLevel==2?new Color(1,.54f,.08f):lastLevel==3?new Color(.65f,.2f,1):new Color(.23f,.95f,1);
            if(Mode==FocusMode.Lance)color=new Color(.18f,.72f,1f);else if(Mode==FocusMode.Scythe)color=new Color(.25f,1f,.42f);else if(Mode==FocusMode.EmberStar)color=new Color(1f,.75f,.08f);else if(Mode==FocusMode.StormOrb)color=new Color(.76f,.40f,1f);
            if(lastEvolved)color=Color.Lerp(color,new Color(1f,.88f,.46f),.42f);
            ArenaMaterialPipeline.SetBaseColor(handMaterial,color*.38f);if(handMaterial.HasProperty("_EmissionColor"))handMaterial.SetColor("_EmissionColor",color*VisualDepthRules.FocusEmission(lastLevel,lastEvolved));
            handLight.color=DropWeaponActive?DropTint(game.WeaponDrops.ActiveWeapon):color;handLight.intensity=.74f+lastLevel*.18f;handLight.range=5+lastLevel;
            int index=ArtIndex(Mode);
            for(int i=0;i<forms.Length;i++)forms[i].gameObject.SetActive(i==index);
            rankRing.gameObject.SetActive(lastLevel>=2||lastEvolved);float seal=.105f+lastLevel*.009f+(lastEvolved?.032f:0);rankRing.localScale=new Vector3(seal,.033f,seal);
        }
        public void Tick(float dt,bool fire,bool homing,bool automatic=false)
        {
            UpdateFocusLod();if(lastLevel!=game.Rules.Level||lastEvolved!=Evolved)ApplyLevel();
            quiet=Mathf.Max(0,quiet-dt);
            bool homingActive=homing&&game.Rules.HomingReady;Firing=fire||homingActive;recoil=Mathf.MoveTowards(recoil,0,dt*6.5f);
            modeCooldown=Mathf.Max(0,modeCooldown-dt*game.FireRate);
            alternateCooldown=game.Relics.TickAlternate(alternateCooldown,dt);
            DropWeaponKind drop=DropWeaponActive?game.WeaponDrops.ActiveWeapon:DropWeaponKind.None;
            if(WeaponDropRules.Valid(drop)){
                if(fire){quiet=.22f;if(modeCooldown<=0&&game.Pool.CanSpawnDaggers(1)){FireDropPrimary(drop);modeCooldown=WeaponDropRules.FireInterval(drop);recoil=.78f;Pulse();}}
                previous=false;spraying=tapEmitted=false;holdTime=carry=0;
            }else if(Mode!=FocusMode.Daggers){
                if(fire){quiet=.18f;if(modeCooldown<=0&&ProjectileAdmission.Whole(game.Pool.FreeDaggerCount,EvolutionRules.Count(Mode,Evolved))){CastFocus();modeCooldown=FocusRules.Interval(Mode);}}
                previous=false;spraying=tapEmitted=false;holdTime=carry=0;
            }
            else if(fire)
            {
                quiet=.22f;
                if(!previous||!tapEmitted){
                    holdTime=carry=0;spraying=false;tapEmitted=Shoot(false,false,0);
                    if(tapEmitted){recoil=.72f;Pulse();game.Audio.Play(Sfx.SprayShot,player.transform.position,.4f,.94f,true);game.Pool.Sparks(player.View.transform.position+player.View.transform.forward*.85f,2);}
                }
                if(tapEmitted){
                    holdTime+=dt;
                    if(holdTime>=.11f){
                        spraying=true;carry+=dt*game.Rules.SprayRate*game.FireRate*1.12f;
                        int requested=Mathf.Min((int)carry,8);carry-=requested;
                        int n=ProjectileAdmission.Available(game.Pool.FreeDaggerCount,requested);
                        if(n<requested)carry=ProjectileAdmission.BlockedDebt(carry);
                        for(int i=0;i<n;i++)Shoot(false,false,i);
                        if(n>0){if(castPulse<=0)Pulse();recoil=Mathf.Max(recoil,.37f);game.Audio.Play(Sfx.SprayShot,player.transform.position,.3f,Random.Range(.90f,1.12f),true);if((Time.frameCount&3)==0)game.Pool.Sparks(player.View.transform.position+player.View.transform.forward*.9f,1);}
                    }
                }
            }
            if(drop==DropWeaponKind.None&&Mode==FocusMode.Daggers&&!fire&&previous&&tapEmitted&&!spraying&&!previousAuto){Burst();quiet=.25f;}
            if(!fire)tapEmitted=false;
            if(homingActive){
                game.HomingAccumulator=0;
                int count=WeaponDropRules.Valid(drop)?WeaponDropRules.AlternateCount(drop):FocusAlternate.Count(Mode);
                float cooldown=WeaponDropRules.Valid(drop)?WeaponDropRules.AlternateCooldown(drop):FocusAlternate.Cooldown(Mode);
                if(alternateCooldown<=0&&ProjectileAdmission.Whole(game.Pool.FreeDaggerCount,count)&&game.Rules.SpendHoming()){
                    if(WeaponDropRules.Valid(drop))CastDropAlternate(drop,count);else CastAlternate(count);
                    alternateCooldown=cooldown;quiet=.2f;
                }
            }
            else game.HomingAccumulator=0;
            previousAuto=automatic;
            previous=drop==DropWeaponKind.None&&Mode==FocusMode.Daggers&&fire;
            float motion=player.ReduceMotion?.15f:1f,time=game.GameTime;
            int art=ArtIndex(Mode);
            float action=Mathf.Clamp01(recoil);
            focusArt.localPosition=new Vector3(0,.082f+Mathf.Sin(time*4)*.009f*motion,.09f-action*.028f*motion);
            if(rankRing.gameObject.activeSelf)rankRing.Rotate(0,(game.Score.Overdrive?130:55)*dt*motion,0);
            spinners[art].localRotation=art==4?Quaternion.Euler(time*54*motion,0,time*78*motion):
                art==3?Quaternion.Euler(0,0,time*64*motion):art==2?Quaternion.Euler(-15*action*motion,0,12*Mathf.Sin(time*3)*motion):
                art==1?Quaternion.Euler(0,0,time*95*motion):Quaternion.identity;
            spinners[art].localScale=Vector3.one*(1+action*.06f*motion);
            if(art==0)for(int i=0;i<talons.Length;i++)talons[i].localRotation=Quaternion.Euler(-action*24*motion,0,(i-1)*(12+action*24*motion));
            if(WeaponDropRules.Valid(drop)){
                var held=dropWeaponModels[(int)drop-1];
                held.localPosition=new Vector3(0,.075f+Mathf.Sin(time*4.2f)*.008f*motion,.105f-action*.045f*motion);
                held.localRotation=Quaternion.Euler(Mathf.Sin(time*2.1f)*2.2f*motion,Mathf.Sin(time*1.7f)*3.2f*motion,Mathf.Sin(time*2.7f)*1.8f*motion);
            }
            float flash=player.ReduceMotion?0:Mathf.Clamp01(castPulse/.19f);
            int darkness=game.Renderer.ActiveDarkness;handLight.intensity=.74f+lastLevel*.18f+flash*flash*.72f+AbyssLightRules.Lantern(darkness,flash,player.ReduceMotion);handLight.range=5+lastLevel+(darkness>0?4f:0);handLight.renderMode=darkness>0?LightRenderMode.ForcePixel:LightRenderMode.Auto;
            castPulse=Mathf.Max(0,castPulse-dt);if(castRing.activeSelf!=(castPulse>0))castRing.SetActive(castPulse>0);if(castRing.activeSelf){float outwards=1-castPulse/.19f;float size=.10f+outwards*.22f;castRing.transform.localScale=new Vector3(size,.16f,Mode==FocusMode.Lance?size*.72f:size);castRing.transform.localPosition=new Vector3(0,.085f,.25f+outwards*.22f);}
            if(castRing.activeSelf){
                float t=castPulse/.19f;
                flare.localScale=Vector3.one*t*(player.ReduceMotion?.35f:1.04f);
                flare.localRotation=Quaternion.Euler(90,t*56,0);
            }
            AnimateRitualAperture(dt);
            float spring=Mathf.Clamp01(visualKick);
            player.Hand.localPosition=Vector3.Lerp(player.Hand.localPosition,handRest+new Vector3(0,spring*.045f*motion,-spring*.112f*motion),1-Mathf.Exp(-dt*24));player.PoseHand(dt,Firing,recoil,spring);
        }
        void Pulse(){
            castPulse=.19f;visualKick=Mathf.Max(visualKick,ImpactLightRules.ShotKick(Mode));visualVelocity=0;
            var a=game.Assets;
            var drop=DropWeaponActive?game.WeaponDrops.ActiveWeapon:DropWeaponKind.None;
            castRenderer.sharedMaterial=WeaponDropRules.Valid(drop)?WeaponDropArt.ProjectileMaterial(a,drop):game.Score.Overdrive?a.ProjectileAmber:
                Mode==FocusMode.Lance||Mode==FocusMode.Daggers&&lastLevel==4?a.ProjectileCyan:
                Mode==FocusMode.Scythe?a.ProjectileGreen:Mode==FocusMode.EmberStar?a.ProjectileAmber:Mode==FocusMode.StormOrb?a.ProjectileViolet:lastLevel==3?a.ProjectileViolet:lastLevel==2?a.ProjectileAmber:a.ProjectileEmber;
            game.Renderer.LensPulse(castRing.transform.position,castRenderer.sharedMaterial,Mode==FocusMode.Daggers?.58f:Mode==FocusMode.StormOrb?1.32f:1f,false);
        }
        void CastAlternate(int count){
            Transform eye=player.View.transform;bool evolved=Evolved;
            float fan=Mode==FocusMode.Lance?3f:Mode==FocusMode.Scythe?42f:Mode==FocusMode.EmberStar?12f:Mode==FocusMode.Daggers?8f:0f;
            for(int i=0;i<count;i++){
                float angle=count==1?0f:Mathf.Lerp(-fan,fan,i/(float)(count-1));
                Vector3 dir=Quaternion.AngleAxis(angle,eye.up)*eye.forward;
                game.Pool.SpawnDagger(eye.position+dir*.65f,dir,FocusAlternate.Guided(Mode),FocusAlternate.Strength(Mode),i==0,Mode,evolved);
            }
            recoil=Mathf.Max(recoil,.8f);Pulse();
            game.Audio.Play(ProceduralAudio.FocusSound(Mode),player.transform.position,.74f,.85f,true);
            game.Pool.Sparks(eye.position+eye.forward*1.1f,player.ReduceMotion?2:5);
            player.Kick(Mode==FocusMode.StormOrb?1.1f:.55f);
        }
        void FireDropPrimary(DropWeaponKind kind)
        {
            Transform camera=player.View.transform;Vector3 dir=camera.forward;
            FocusMode form=WeaponDropRules.ProjectileForm(kind);
            if(kind==DropWeaponKind.SoulRipper)
            {
                var target=game.Pool.NearestEnemy(camera.position);
                if(target)
                {
                    var delta=target.Aim-camera.position;
                    if(delta.sqrMagnitude>0.01f&&Vector3.Dot(camera.forward,delta.normalized)>.82f)
                        dir=Vector3.Slerp(camera.forward,delta.normalized,.16f).normalized;
                }
            }
            game.Pool.SpawnDagger(camera.position+dir*.65f,dir,false,WeaponDropRules.PrimaryPower(kind),true,form,false,kind);
            game.Audio.Play(ProceduralAudio.FocusSound(form),player.transform.position,.42f,kind==DropWeaponKind.RiftRepeater?1.32f:kind==DropWeaponKind.GravityMaul?.72f:1.08f,true);
            game.Pool.Sparks(camera.position+dir*.9f,kind==DropWeaponKind.GravityMaul?4:2);
        }

        void CastDropAlternate(DropWeaponKind kind,int count)
        {
            Transform eye=player.View.transform;
            FocusMode form=WeaponDropRules.ProjectileForm(kind,true);
            float fan=kind==DropWeaponKind.SoulRipper?17f:0f;
            for(int i=0;i<count;i++)
            {
                float angle=count==1?0:Mathf.Lerp(-fan,fan,i/(float)(count-1));
                Vector3 dir=Quaternion.AngleAxis(angle,eye.up)*eye.forward;
                game.Pool.SpawnDagger(eye.position+dir*.65f,dir,WeaponDropRules.AlternateGuided(kind),
                    WeaponDropRules.AlternatePower(kind),i==0,form,false,kind);
            }
            recoil=Mathf.Max(recoil,1f);Pulse();game.Audio.Play(ProceduralAudio.FocusSound(form),player.transform.position,.80f,.76f,true);
            game.Pool.Sparks(eye.position+eye.forward*1.15f,player.ReduceMotion?3:7);
            player.Kick(kind==DropWeaponKind.GravityMaul?1.65f:.85f);
        }

        public void CounterSalvo(){
            var eye=player.View.transform;
            var target=game.Pool.NearestEnemy(eye.position);
            if(!target||!game.Pool.CanSpawnDaggers(3))return;
            var delta=target.Aim-eye.position;
            Vector3 aim=delta.sqrMagnitude>.001f?delta.normalized:eye.forward;
            for(int i=-1;i<=1;i++){
                var dir=Quaternion.AngleAxis(i*14f,Vector3.up)*aim;
                game.Pool.SpawnDagger(eye.position+dir*.35f,dir,true,1.1f,i==0,FocusMode.EmberStar);
            }
            game.Audio.Play(Sfx.HomingShot,eye.position,.38f,1.28f,true);
        }
        void EchoVolley(){
            int count=ProjectileAdmission.Available(game.Pool.FreeDaggerCount,game.Relics.ExtraKnives());
            if(count==0)return;
            var eye=player.View.transform;
            // A tight symmetric fan with no additional recoil or charge cost.
            for(int i=0;i<count;i++){
                float angle=(i-(count-1)*.5f)*2.3f;
                Vector3 dir=Quaternion.AngleAxis(angle,eye.up)*eye.forward;
                game.Pool.SpawnDagger(eye.position+dir*.65f,dir,false,1f,false,FocusMode.EmberStar);
            }
            game.Pool.Impact(eye.position+eye.forward*1.6f,game.Assets.ProjectileAmber,.33f);
            game.Audio.Play(Sfx.GemChime,eye.position,.32f,1.52f);
        }
        void CastFocus()
        {
            Transform camera=player.View.transform;bool evolved=Evolved;int count=EvolutionRules.Count(Mode,evolved);float fan=EvolutionRules.FanAngle(Mode,evolved);
            // Distinct fictional spell forms. Neither changes the original dagger tiers or homing charges.
            for(int i=0;i<count;i++){
                float angle=count==1?0:Mathf.Lerp(-fan,fan,i/(float)(count-1));
                Vector3 dir;
                if(Mode==FocusMode.EmberStar){
                    // Rays are evenly spaced around the central axis, including six in the evolved form.
                    float radians=i*2f*Mathf.PI/count;
                    dir=(camera.forward+(camera.right*Mathf.Cos(radians)+camera.up*Mathf.Sin(radians))*.09f).normalized;
                }else dir=Quaternion.AngleAxis(angle,camera.up)*camera.forward;
                game.Pool.SpawnDagger(camera.position+dir*.65f,dir,false,EvolutionRules.Strength(Mode,evolved),i==0,Mode,evolved);
            }
            EchoVolley();recoil=1;Pulse();game.Audio.Play(ProceduralAudio.FocusSound(Mode),player.transform.position,.72f,evolved?.94f:1f,true);
            game.Pool.Sparks(camera.position+camera.forward*1.3f,Mode==FocusMode.Lance?4:9);player.Kick(Mode==FocusMode.Lance?1.4f:Mode==FocusMode.StormOrb?1.85f:Mode==FocusMode.Scythe?.95f:.58f);
            var flare=Mode==FocusMode.Lance?game.Assets.ProjectileCyan:Mode==FocusMode.StormOrb?game.Assets.ProjectileViolet:
                Mode==FocusMode.Scythe?game.Assets.ProjectileGreen:game.Assets.ProjectileAmber;
            game.Pool.Impact(camera.position+camera.forward*1.1f-camera.up*.18f+camera.right*.19f,flare,player.ReduceMotion?.12f:.32f);
        }
        void Burst()
        {
            int count=ProjectileAdmission.Available(game.Pool.FreeDaggerCount,MotionRules.TapBurstRemaining(game.Rules.BurstCount));
            for(int i=0;i<count;i++)Shoot(false,true,i);
            if(count>0){EchoVolley();recoil=1;Pulse();game.Audio.Play(Sfx.ShotgunShot,player.transform.position,.86f,1,true);player.Kick(1.4f);game.Pool.Sparks(player.View.transform.position+player.View.transform.forward*1.35f,8);}
            player.DaggerJump(player.View.transform.forward);game.Pool.RepelGems(player.View.transform.position,player.View.transform.forward);
        }
        bool Shoot(bool homing,bool burst,int index)
        {
            if(!game.Pool.CanSpawnDaggers(1))return false;
            Transform camera=player.View.transform;Vector3 dir=camera.forward;
            float spread=(homing?.018f:burst?.22f:.029f)*game.Relics.AccuracyMultiplier;
            Vector2 r=ArenaRandomVectors.InsideUnitCircle(game.Random)*spread;dir=(dir+camera.right*r.x+camera.up*r.y).normalized;
            bool evolved=!homing&&game.Relics.Evolved(FocusMode.Daggers);
            game.Pool.SpawnDagger(camera.position+dir*.65f,dir,homing,(burst?1.78f:1.16f)*EvolutionRules.Strength(FocusMode.Daggers,evolved),index%4==0||homing,FocusMode.Daggers,evolved);return true;
        }
    }
}
