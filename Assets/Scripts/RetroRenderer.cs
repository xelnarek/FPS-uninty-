using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using ShadowQuality=UnityEngine.ShadowQuality;
using ShadowResolution=UnityEngine.ShadowResolution;

namespace EmberArena
{
    [DefaultExecutionOrder(-100)]
    public sealed class RetroRenderer : MonoBehaviour
    {
        readonly MobileRenderGovernor governor=new MobileRenderGovernor();GameLoopManager game;RenderTexture target;float nextTargetRetry;Material sky;Camera world;GameObject canvasObject;RawImage output;AspectRatioFitter fit;int screenW,screenH;bool adaptive;
        UniversalRenderPipelineAsset runtimeUrp; RenderPipelineAsset previousQualityPipeline; UniversalAdditionalCameraData urpCamera; bool previousUrpShadows,previousPostProcessing,previousUrpDithering,previousHdrOutput; AntialiasingMode previousAntialiasing;AntialiasingQuality previousAaQuality;TemporalAA.Settings previousTaaSettings;LayerMask previousVolumeMask;
        ScreenSpaceAmbientOcclusion cinematicAo;bool previousAo;Volume postVolume;VolumeProfile postProfile;Bloom postBloom;Tonemapping postTone;FilmGrain postGrain;
        bool previousStreaming;float previousStreamingBudget;
        ShadowQuality previousShadows;ShadowResolution previousShadowResolution;AnisotropicFiltering previousAnisotropic;
        AmbientMode previousAmbientMode;FogMode previousFogMode;Material previousSkybox;
        Color previousAmbientSky,previousAmbientEquator,previousAmbientGround,previousFogColor;
        float previousShadowDistance,previousAmbientIntensity,previousReflectionIntensity,previousFogDensity;
        int previousShadowCascades,previousAntiAliasing,previousPixelLights;bool previousFog,capturedQuality,capturedRenderSettings;
        public int Width=>target?target.width:0;public int Height=>target?target.height:0;public int Quality {get;private set;}
        bool halfSupported;
        public bool HdrRequested{get;private set;}=true;
        public bool NativeResolution{get;private set;}
        int desktopResolution,aaChoice;
        bool temporalPoseValid;Vector3 temporalPosition;Quaternion temporalRotation;float temporalFov,temporalClock;int temporalContext;int temporalResets;bool temporalRejected,temporalFallbackPending;int temporalMisses,lastTemporalFrame=-1;
        public bool TemporalConfigured=>urpCamera&&urpCamera.antialiasing==AntialiasingMode.TemporalAntiAliasing;
        public int AaChoice=>aaChoice;
        public string AaName{
            get{
                string active=target&&world&&world.allowMSAA&&target.antiAliasing>1?"MSAA "+target.antiAliasing+"x":
                    TemporalConfigured?"TAA":
                    urpCamera&&urpCamera.antialiasing==AntialiasingMode.SubpixelMorphologicalAntiAliasing?"SMAA":
                    urpCamera&&urpCamera.antialiasing==AntialiasingMode.FastApproximateAntialiasing?"FXAA":"WYŁ.";
                string requested=aaChoice==ClarityRules.Auto?"AUTO":aaChoice==ClarityRules.Off?"WYŁ.":aaChoice==ClarityRules.Fxaa?"FXAA":aaChoice==ClarityRules.Smaa?"SMAA":aaChoice==ClarityRules.Taa?"TAA":"MSAA";
                return aaChoice==ClarityRules.Off?active:active.StartsWith(requested)&&aaChoice!=ClarityRules.Auto?active:requested+" → "+active;
            }
        }
        public void SetAa(int value){temporalRejected=temporalFallbackPending=false;temporalMisses=0;lastTemporalFrame=-1;aaChoice=ClarityRules.Choice(value);if(!game.SmokeMode){PlayerPrefs.SetInt("emberarena.aa",aaChoice);PlayerPrefs.Save();}Resize(Screen.width,Screen.height,adaptive);}
        public void CycleAa()=>SetAa(ClarityRules.Next(aaChoice,adaptive));
        public string HdrName=>HdrActive?"FP16 → SDR":!HdrRequested?"WYŁ. / SDR":!HdrSupported?"SDR / BRAK WSP.":Quality==0?"SDR / NISKA":"SDR / LIMIT";
        bool PremiumMobile=>ClarityRules.PremiumMobile(adaptive,SystemInfo.systemMemorySize,Quality);
        public bool DesktopUltra{get;private set;}
        public int QualityChoice=>DesktopUltra?3:Quality;
        public int DesktopResolutionMode=>NativeResolution?Mathf.Max(1,desktopResolution):0;
        public string ResolutionName{
            get{
                if(!NativeResolution)return PremiumMobile?"AUTO+":"AUTO";
                int percent=adaptive?100:DesktopRenderRules.Percent(DesktopResolutionMode);
                string name=percent==100?"NATYWNA":percent+"% SSAA";
                return target&&((double)Width+2<screenW*percent/100d||(double)Height+2<screenH*percent/100d)?name+" / LIMIT":name;
            }
        }
        public bool HdrActive=>target&&target.format==RenderTextureFormat.ARGBHalf&&world&&world.allowHDR&&output&&output.material==gradeMaterial&&gradeMaterial&&((urpCamera&&urpCamera.renderPostProcessing&&postTone&&postTone.mode.value==TonemappingMode.ACES)||gradeMaterial.GetFloat(HdrEnabledId)>.5f);
        public bool HdrSupported=>halfSupported&&gradeMaterial;
        public void SetHdr(bool value){HdrRequested=value;if(!game.SmokeMode){PlayerPrefs.SetInt("emberarena.hdr",value?1:0);PlayerPrefs.Save();}Resize(Screen.width,Screen.height,adaptive);}
        public void SetNativeResolution(bool value){
            NativeResolution=value;if(!adaptive)desktopResolution=value?1:0;
            ApplyResolutionChoice();
        }
        public void SetDesktopResolution(int mode){
            if(adaptive)return;
            desktopResolution=DesktopRenderRules.Resolution(mode);NativeResolution=desktopResolution>0;
            ApplyResolutionChoice();
        }
        public void CycleResolution(){if(adaptive)SetNativeResolution(!NativeResolution);else SetDesktopResolution(DesktopRenderRules.NextResolution(DesktopResolutionMode));}
        void ApplyResolutionChoice(){
            governor.Reset();
            if(!game.SmokeMode){PlayerPrefs.SetInt("emberarena.native",NativeResolution?1:0);if(!adaptive)PlayerPrefs.SetInt("emberarena.desktopResolution",DesktopResolutionMode);PlayerPrefs.Save();}
            Resize(Screen.width,Screen.height,adaptive);
        }
        public string QualityName=>DesktopUltra?"ULTRA":Quality==0?"NISKA":Quality==1?"ŚREDNIA":"WYSOKA";
        static readonly int EclipseId=Shader.PropertyToID("_Eclipse");
        static readonly int HdrEnabledId=Shader.PropertyToID("_HdrEnabled");
        static readonly int GradeStrengthId=Shader.PropertyToID("_GradeStrength");
        static readonly int DetailStrengthId=Shader.PropertyToID("_SurfaceDetail"),ContactAtmosphereId=Shader.PropertyToID("_EmberContactAtmosphere");
        Vector4 previousContactAtmosphere;
        static readonly int VignetteStrengthId=Shader.PropertyToID("_VignetteStrength");
        static readonly int BloomStrengthId=Shader.PropertyToID("_BloomStrength");
        static readonly int AbyssToneId=Shader.PropertyToID("_AbyssTone");
        static readonly int EmberHeatId=Shader.PropertyToID("_EmberHeat");
        static readonly int OpenArenaId=Shader.PropertyToID("_OpenArena"), OpenShadowGradeId=Shader.PropertyToID("_OpenShadowGrade");
        static readonly int SkyMotionId=Shader.PropertyToID("_SkyMotion"),SkyDetailId=Shader.PropertyToID("_SkyDetail");
        int lastSkyMotion=-1;
        bool IsOpen=>game&&game.Presentation&&game.Presentation.OpenActive;bool IsSunken=>game&&game.Presentation&&game.Presentation.SunkenActive;bool IsLibrary=>game&&game.Presentation&&game.Presentation.LibraryActive;
        Material gradeMaterial;
        float heat,ambientBase=1f,fogBase=.022f;Color moodFog=new Color(.014f,.010f,.025f); Light[] arenaLights;float[] arenaIntensities; bool nightContext; public int Darkness{get;private set;}=1;public int ActiveDarkness=>nightContext?Darkness:0; static readonly int AbyssId=Shader.PropertyToID("_Abyss");
        public bool SanityEffects{get;private set;}=true;
        readonly GameObject[] phantoms=new GameObject[2];
        readonly SanityIllusionFocus illusionFocus=new SanityIllusionFocus();
        readonly GameObject[,] inkMotes=new GameObject[2,6];readonly float[] inkTime=new float[2];readonly Vector3[] inkOrigin=new Vector3[2];
        readonly RaycastHit[] illusionSight=new RaycastHit[24];
        static readonly int SanityVeilId=Shader.PropertyToID("_SanityVeil");
        Material phantomMaterial,inkMaterial;float sanityTint;bool phantomShown;
        public int VisiblePhantoms{get{int n=0;foreach(var ghost in phantoms)if(ghost&&ghost.activeSelf)n++;return n;}}
        void BuildPhantoms(){
            var shader=Resources.Load<Shader>("PhantomVeil");
            if(!shader||!shader.isSupported)return;
            phantomMaterial=new Material(shader);inkMaterial=new Material(shader);inkMaterial.SetFloat("_Ink",1);inkMaterial.SetFloat("_Fade",1);
            for(int i=0;i<phantoms.Length;i++){
                var ghost=game.Assets.MeshObject(transform,"Powidok Otchłani "+i,game.Assets.SkullShell,phantomMaterial,Vector3.zero);
                var mesh=ghost.GetComponent<MeshRenderer>();mesh.shadowCastingMode=ShadowCastingMode.Off;mesh.receiveShadows=false;
                ghost.transform.localScale=Vector3.one*(1.9f-i*.3f);ghost.SetActive(false);phantoms[i]=ghost;
                for(int j=0;j<inkMotes.GetLength(1);j++){
                    var mote=game.Assets.MeshObject(transform,"Atrament "+i+" / "+j,game.Assets.Gem,inkMaterial,Vector3.zero);
                    var r=mote.GetComponent<MeshRenderer>();r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
                    mote.SetActive(false);inkMotes[i,j]=mote;
                }
            }
        }
        public void SetSanityEffects(bool value){
            SanityEffects=value;
            if(!game.SmokeMode){PlayerPrefs.SetInt("emberarena.sanityfx",value?1:0);PlayerPrefs.Save();}
            if(!value)ClearSanityEffects();
        }
        public void ClearSanityEffects(){
            foreach(var ghost in phantoms)if(ghost&&ghost.activeSelf)ghost.SetActive(false);
            if(phantomShown&&game&&game.Audio)game.Audio.StopWhisper();
            phantomShown=false;sanityTint=0;illusionFocus.Reset();
            for(int i=0;i<inkTime.Length;i++){inkTime[i]=0;for(int j=0;j<inkMotes.GetLength(1);j++)if(inkMotes[i,j])inkMotes[i,j].SetActive(false);}
            if(gradeMaterial)gradeMaterial.SetFloat(SanityVeilId,0);
            if(output)output.color=Color.white;
        }
        public void UpdateSanity(float dt,bool pulse){
            if(!SanityEffects||game.Player.ReduceMotion||!game.Playing){ClearSanityEffects();return;}
            var sanity=game.Sanity;
            sanityTint=Mathf.MoveTowards(sanityTint,sanity.Stage==2?1f:sanity.Stage==1?.3f:0f,dt*1.8f);
            output.color=Color.Lerp(Color.white,new Color(.94f,.90f,1f),sanityTint);
            if(gradeMaterial)gradeMaterial.SetFloat(SanityVeilId,sanityTint);
            TickInk(dt);
            if(pulse&&phantomMaterial){
                illusionFocus.Reset();
                var p=game.Player.transform;var forward=p.forward;
                for(int i=0;i<phantoms.Length;i++){
                    var ghost=phantoms[i];if(!ghost)continue;
                    var direction=Quaternion.AngleAxis(i==0?-23f:26f,Vector3.up)*forward;
                    var where=p.position+direction*(7f+i*2f);
                    var flat=Vector2.ClampMagnitude(new Vector2(where.x,where.z),20.5f);
                    ghost.transform.position=new Vector3(flat.x,1.65f+i*.55f,flat.y);
                    var face=p.position-ghost.transform.position;face.y=0;
                    if(face.sqrMagnitude>.01f)ghost.transform.rotation=Quaternion.LookRotation(face);
                    ghost.SetActive(sanity.PhantomAvailable(i));
                }
                phantomShown=true;game.Audio.Play(Sfx.AbyssWhisper,p.position,.42f,1f,true);
            }
            if(phantomShown){
                if(sanity.PhantomRemaining<=0f){foreach(var ghost in phantoms)if(ghost)ghost.SetActive(false);phantomShown=false;game.Audio.StopWhisper();}
                else{
                    phantomMaterial.SetFloat("_Fade",Mathf.Clamp01(Mathf.Min(sanity.PhantomRemaining/.45f,(2.4f-sanity.PhantomRemaining)/.35f)));
                    FocusPhantom(dt);
                }
            }
        }
        bool CanDispel(int i)=>SanityEffects&&game.Playing&&!game.Player.ReduceMotion&&phantoms[i]&&phantoms[i].activeSelf&&game.Sanity.PhantomAvailable(i);
        void FocusPhantom(float dt){
            var view=game.Player.View.transform;int best=-1;float bestDot=SanityIllusionRules.FocusDot;
            for(int i=0;i<phantoms.Length;i++){
                if(!CanDispel(i))continue;
                Vector3 delta=phantoms[i].transform.position-view.position;float range=delta.magnitude;
                float dot=range>.001f?Vector3.Dot(view.forward,delta/range):0;
                if(dot<bestDot||!SanityIllusionRules.CanFocus(dot,range))continue;
                // Actual combat bodies and terrain in the line of sight obscure the illusion.
                int count=Physics.RaycastNonAlloc(view.position,delta/range,illusionSight,Mathf.Max(0,range-.5f),~0,QueryTriggerInteraction.Collide);
                bool blocked=count==illusionSight.Length;
                for(int j=0;j<count&&!blocked;j++){
                    var c=illusionSight[j].collider;if(!c||c.transform.IsChildOf(game.Player.transform))continue;
                    if(!c.isTrigger||c.TryGetComponent<EnemyHitbox>(out var box)&&box.Owner.Active)blocked=true;
                }
                if(!blocked){best=i;bestDot=dot;}
            }
            if(illusionFocus.Advance(best,dt))DispelPhantom(best);
        }
        // Observe traversed projectiles without owning a collider or blocking flight.
        public bool DispelPhantomsAlong(Vector3 from,Vector3 to,float shotRadius){
            if(!phantomShown)return false;bool changed=false;
            for(int i=0;i<phantoms.Length;i++){
                if(!CanDispel(i))continue;
                var center=phantoms[i].transform.position;float r=.56f-i*.09f+Mathf.Clamp(shotRadius,0,.24f);
                if(SanityIllusionRules.HitsSphere(from.x,from.y,from.z,to.x,to.y,to.z,center.x,center.y,center.z,r))changed|=DispelPhantom(i);
            }
            return changed;
        }
        bool DispelPhantom(int index){
            if(!CanDispel(index)||!game.Sanity.TryDispelPhantom(index))return false;
            inkOrigin[index]=phantoms[index].transform.position;inkTime[index]=.56f;
            for(int j=0;j<inkMotes.GetLength(1);j++){var mote=inkMotes[index,j];if(!mote)continue;mote.transform.position=inkOrigin[index];mote.transform.localScale=Vector3.one*.01f;mote.SetActive(true);}
            phantoms[index].SetActive(false);illusionFocus.Reset();
            // No score, loot, hit feedback, combat callbacks, or RNG draws.
            if(game.Sanity.Stage!=2){foreach(var ghost in phantoms)if(ghost)ghost.SetActive(false);}
            if(VisiblePhantoms==0){phantomShown=false;game.Audio.StopWhisper();}
            return true;
        }
        void TickInk(float dt){
            if(!phantomMaterial)return;
            for(int i=0;i<inkTime.Length;i++){
                if(inkTime[i]<=0)continue;inkTime[i]=Mathf.Max(0,inkTime[i]-dt);float t=1-inkTime[i]/.56f;
                for(int j=0;j<inkMotes.GetLength(1);j++){
                    var mote=inkMotes[i,j];if(!mote)continue;
                    if(inkTime[i]<=0){mote.SetActive(false);continue;}
                    float angle=j*2.399963f+i*.73f;
                    mote.transform.position=inkOrigin[i]+new Vector3(Mathf.Cos(angle),.5f+j*.14f,Mathf.Sin(angle))*t*1.35f;
                    mote.transform.localScale=Vector3.one*Mathf.Sin(t*Mathf.PI)*(.38f+j*.025f);
                    mote.transform.localRotation=Quaternion.Euler(30+j*42,angle*57.3f+t*80,14+j*27);
                }
            }
        }
        // Called only by the scripted native smoke. Its setup contains no active enemies.
        public bool VerifySmokePhantomInteractions(){
            if(!game.SmokeMode||!VerifySmokePhantoms())return false;
            game.Sanity.Hit(100);game.Sanity.Hit(100);
            float before=game.Sanity.Value;int kills=game.Score.Kills,gems=game.Rules.Gems,xp=game.Rewards.Earned;
            Vector3 center=phantoms[0].transform.position;
            Vector3 direction=(center-game.Player.View.transform.position).normalized;
            game.Pool.SpawnDagger(center-direction*1.1f,direction,false,1,false);
            for(int i=0;i<5&&phantoms[0].activeSelf;i++)game.Pool.Tick(.05f);
            if(phantoms[0].activeSelf||VisiblePhantoms!=1||inkTime[0]<=0||Mathf.Abs(game.Sanity.Value-before-SanityIllusionRules.Recovery)>.001f)return false;
            var view=game.Player.View.transform;var saved=view.rotation;
            view.rotation=Quaternion.LookRotation(phantoms[1].transform.position-view.position);
            for(int i=0;i<8;i++)FocusPhantom(.05f);
            bool early=phantoms[1].activeSelf;
            for(int i=0;i<8;i++)FocusPhantom(.05f);
            view.rotation=saved;
            return early&&VisiblePhantoms==0&&inkTime[1]>0&&Mathf.Abs(game.Sanity.Value-before-2*SanityIllusionRules.Recovery)<.001f&&game.Score.Kills==kills&&game.Rules.Gems==gems&&game.Rewards.Earned==xp&&game.Pool.ActiveEnemies==0;
        }
        public bool VerifySmokePhantoms(){
            if(!game.SmokeMode||!phantomMaterial||VisiblePhantoms!=2||!game.Audio.Clip(Sfx.AbyssWhisper))return false;
            foreach(var ghost in phantoms)if(ghost.GetComponentInChildren<Collider>()||ghost.GetComponentInChildren<EnemyBase>()||new Vector2(ghost.transform.position.x,ghost.transform.position.z).magnitude>20.6f)return false;
            return true;
        }
        Transform curtain;
        Mesh veilMesh;
        Material veil;
        Texture2D mist;
        float illumination,drift,hordeMist;
        static readonly int DriftId=Shader.PropertyToID("_Drift"),TideId=Shader.PropertyToID("_Tide"),GroundBankId=Shader.PropertyToID("_GroundBank");
        public float Sight=>IsOpen?Mathf.Sqrt(-Mathf.Log(.15f))/(OpenAtmosphereRules.Density(ActiveDarkness,heat)*(game.Playing&&!IsSunken&&!IsLibrary?game.Weather.FogMultiplier(ActiveDarkness):1)):curtain?AbyssLightRules.FogSight(ActiveDarkness,heat,illumination):30f;
        void BuildCurtain(){
            var shader=Resources.Load<Shader>("UndertowFog");
            if(!shader||!shader.isSupported)return;
            // World-oriented, depth-tested shell. The camera never needs a depth prepass.
            const int n=64;
            var v=new Vector3[(n+1)*2];var uv=new Vector2[v.Length];var idx=new int[n*6];
            for(int i=0;i<=n;i++){
                float a=i*2*Mathf.PI/n;
                int j=i*2,k=i*6;
                v[j]=new Vector3(Mathf.Sin(a),-2,Mathf.Cos(a));
                v[j+1]=v[j]+Vector3.up*23;
                uv[j]=new Vector2(6f*i/n,0);uv[j+1]=uv[j]+Vector2.up;
                if(i==n)break;
                idx[k]=j;idx[k+1]=j+1;idx[k+2]=j+2;
                idx[k+3]=j+2;idx[k+4]=j+1;idx[k+5]=j+3;
            }
            veilMesh=new Mesh{name="Horizon veil",vertices=v,uv=uv,triangles=idx};
            mist=new Texture2D(n,n,TextureFormat.RGBA32,true,true){wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear};
            var pixels=new Color32[n*n];
            for(int x=0;x<n;x++)for(int y=0;y<n;y++){
                float u=x/(float)n,w=y/(float)n;
                float sample=Mathf.PerlinNoise(u*4+1,w*5+4);
                sample=Mathf.Lerp(sample,Mathf.PerlinNoise(u*4-3,w*5+4),Mathf.SmoothStep(0,1,u));
                pixels[x+n*y]=new Color(sample,sample,sample,1);
            }
            mist.SetPixels32(pixels);mist.Apply(true,true);
            veil=new Material(shader){mainTexture=mist};
            var shell=new GameObject("Black tide",typeof(MeshFilter),typeof(MeshRenderer));
            shell.GetComponent<MeshFilter>().sharedMesh=veilMesh;
            var surface=shell.GetComponent<MeshRenderer>();surface.sharedMaterial=veil;
            surface.shadowCastingMode=ShadowCastingMode.Off;surface.receiveShadows=false;
            curtain=shell.transform;shell.SetActive(false);
        }
        AbyssWeatherEffects weatherFx;
        float lastWeatherFog=1f;
        void SyncWeather(){
            if(!game||!game.Player)return;
            bool show=IsOpen&&!IsSunken&&!IsLibrary&&game.Playing;
            float multiplier=show?game.Weather.FogMultiplier(ActiveDarkness):1f;
            if(Mathf.Abs(multiplier-lastWeatherFog)>.001f){lastWeatherFog=multiplier;ApplyAtmosphere(false);}
            weatherFx?.Sync(game.Weather,game.Player.transform.position,show,game.Player.ReduceMotion,adaptive,Quality);
        }
        static readonly int ShotLens=Shader.PropertyToID("_ShotLens"),HitLens=Shader.PropertyToID("_HitLens"),
            ShotHue=Shader.PropertyToID("_ShotHue"),HitHue=Shader.PropertyToID("_HitHue");
        Vector3 shotPoint,hitPoint;
        float shotEnergy,hitEnergy;
        bool opticDirty;
        public void LensPulse(Vector3 point,Material tint,float strength,bool hit){
            if(!game.Playing||Quality==0||!gradeMaterial||!urpCamera||game.Player.ReduceMotion||!tint)return;
            if(hit&&strength<hitEnergy)return;
            Color hue=tint.HasProperty("_BaseColor")?tint.GetColor("_BaseColor"):tint.HasProperty("_Color")?tint.GetColor("_Color"):Color.white;
            hue/=Mathf.Max(.08f,hue.maxColorComponent);
            gradeMaterial.SetVector(hit?HitHue:ShotHue,new Vector4(hue.r,hue.g,hue.b,0));
            if(hit){hitPoint=point;hitEnergy=Mathf.Clamp(strength,0,1.4f);}
            else{shotPoint=point;shotEnergy=Mathf.Clamp(strength,0,1.5f);}
            opticDirty=true;
        }
        Vector4 ScreenPulse(Vector3 point,float energy){
            if(energy<=0)return Vector4.zero;
            var p=world.WorldToViewportPoint(point);
            if(p.z<=0||p.x<0||p.x>1||p.y<0||p.y>1)return Vector4.zero;
            return new Vector4(p.x,p.y,energy*(adaptive?.55f:1f),energy);
        }
        void UpdateOptics(){
            if(!opticDirty||!world||!gradeMaterial)return;
            if(!game.Playing||Quality==0||game.Player.ReduceMotion)shotEnergy=hitEnergy=0;
            var shot=ScreenPulse(shotPoint,shotEnergy);var hit=ScreenPulse(hitPoint,hitEnergy);
            gradeMaterial.SetVector(ShotLens,shot);gradeMaterial.SetVector(HitLens,hit);
            if(postBloom){
                postBloom.threshold.value=EmberOptics.Threshold(hit.w,world.allowHDR,adaptive);
                postBloom.intensity.value=EmberOptics.Bloom(Quality,adaptive,heat,hit.w,shot.w);
            }
            opticDirty=shotEnergy>0||hitEnergy>0;
            float dt=Mathf.Min(Time.unscaledDeltaTime,.05f);
            shotEnergy=Mathf.Max(0,shotEnergy-dt*9f);
            hitEnergy=Mathf.Max(0,hitEnergy-dt*6f);
        }
        public bool VerifySmokeOptics(){
            if(!game.SmokeMode||!gradeMaterial||!world||!postBloom||!urpCamera||!game.Playing)return false;
            int preset=QualityChoice;
            bool reduced=game.Player.ReduceMotion;
            SetQuality(2);game.Player.SetReduceMotion(false);
            Vector3 pos=world.ViewportToWorldPoint(new Vector3(.35f,.48f,4f));
            LensPulse(pos,game.Assets.ProjectileCyan,1.1f,true);
            LensPulse(world.ViewportToWorldPoint(new Vector3(.67f,.33f,1f)),game.Assets.ProjectileAmber,1f,false);
            UpdateOptics();
            var hit=gradeMaterial.GetVector(HitLens);
            bool pass=Mathf.Abs(hit.x-.35f)<.01f&&Mathf.Abs(hit.y-.48f)<.01f&&hit.z>0&&gradeMaterial.GetVector(ShotLens).z>0;
            pass&=postBloom.intensity.value>EmberOptics.Bloom(2,adaptive,heat,0,0);
            game.Player.SetReduceMotion(true);UpdateOptics();
            pass&=gradeMaterial.GetVector(ShotLens)==Vector4.zero&&gradeMaterial.GetVector(HitLens)==Vector4.zero;
            game.Player.SetReduceMotion(reduced);SetQuality(preset);
            return pass;
        }
        void LateUpdate(){
            UpdateOptics();
            TrackTemporalPose();
            SyncWeather();
            if(game&&(phantomShown||sanityTint>0)&&(!game.Playing||game.Player.ReduceMotion))ClearSanityEffects();
            if(!curtain||!world)return;
            bool show=ActiveDarkness>0;
            if(show!=curtain.gameObject.activeSelf)curtain.gameObject.SetActive(show);
            if(!show||!game.Player)return;
            if(game.Playing){
                float dt=ArenaRules.ClampFrame(Time.deltaTime);
                // Thicken the ground bank without changing aim assistance or the visibility test.
                if(game.Player.ReduceMotion)hordeMist=0;
                else{
                    float pressure=Mathf.InverseLerp(4,game.WideCampaignArena?12:24,game.Pool.ActiveEnemies);
                    hordeMist=Mathf.MoveTowards(hordeMist,pressure,dt*.35f);
                    drift+=dt*(1+.45f*hordeMist);
                }
                illumination=Mathf.MoveTowards(illumination,game.Player.Weapon.Firing?1:0,
                    dt*(game.Player.ReduceMotion?1.5f:game.Player.Weapon.Firing?5:1.75f));
            }
            Vector3 p=world.transform.position;
            curtain.position=new Vector3(p.x,0,p.z);
            float radius=IsOpen?Mathf.Max(13f,Sight*.88f):Sight;
            curtain.localScale=new Vector3(radius,IsOpen?.19f+.045f*hordeMist:1f,radius);
            veil.SetFloat(GroundBankId,IsOpen?1f:0f);
            veil.SetFloat(DriftId,drift);veil.SetFloat(TideId,Mathf.Min(1,heat+hordeMist*.35f));
        }
        public void ResetEclipse(){
            shotEnergy=hitEnergy=0;opticDirty=true;
            illumination=hordeMist=heat=0;moodFog=new Color(.014f,.010f,.025f);
            ApplyAtmosphere();
        }
        public void SetDarkness(int preset){Darkness=AbyssLightRules.Preset(preset);if(!game.SmokeMode){PlayerPrefs.SetInt("emberarena.darkness",Darkness);PlayerPrefs.Save();}ApplyAtmosphere();}
        public void SetNightContext(bool active){if(nightContext==active)return;nightContext=active;ApplyAtmosphere();}
        public void RefreshPresentation(){ApplyAtmosphere();InvalidateTemporalHistory();}
        void ApplyAtmosphere(bool staticLights=true){
            int mode=ActiveDarkness;bool open=IsOpen,sunken=IsSunken,library=IsLibrary;
            float ambient=library?(mode==0?.86f:mode==1?.56f:.29f):sunken?(mode==0?.90f:mode==1?.62f:.30f):open?OpenAtmosphereRules.Ambient(mode):AbyssLightRules.Ambient(mode);
            if(staticLights){
                // Open arena is neutral charcoal, not a blue exterior daytime fill.
                RenderSettings.ambientSkyColor=(library?new Color(.48f,.33f,.54f):sunken?new Color(.28f,.52f,.54f):open?new Color(.43f,.40f,.38f):new Color(.49f,.52f,.63f))*ambient;
                RenderSettings.ambientEquatorColor=(library?new Color(.33f,.21f,.36f):sunken?new Color(.18f,.33f,.34f):open?new Color(.27f,.25f,.24f):new Color(.30f,.32f,.40f))*ambient;
                RenderSettings.ambientGroundColor=new Color(.16f,.095f,.075f)*ambient;
            }
            RenderSettings.ambientIntensity=ambientBase*(1f-heat*.18f);
            // Same fog color reaches the sky shader, so no artificial skyline.
            if(curtain&&veil){
                curtain.gameObject.SetActive(mode>0);
                veil.SetFloat(GroundBankId,open?1f:0f);
                if(open)curtain.localScale=new Vector3(Mathf.Max(13f,Sight*.88f),.19f,Mathf.Max(13f,Sight*.88f));
                if(Quality==2&&!adaptive)veil.EnableKeyword("EMBER_FOG_DESKTOP");
                else veil.DisableKeyword("EMBER_FOG_DESKTOP");
            }
            RenderSettings.fogMode=open?FogMode.ExponentialSquared:FogMode.Exponential;
            RenderSettings.fogColor=library?(mode==0?new Color(.037f,.021f,.055f):mode==1?new Color(.016f,.007f,.028f):new Color(.007f,.003f,.012f)):sunken?(mode==0?new Color(.012f,.043f,.047f):mode==1?new Color(.006f,.020f,.024f):new Color(.003f,.010f,.013f)):open?(mode==0?new Color(.020f,.018f,.021f):mode==1?new Color(.012f,.010f,.014f):new Color(.008f,.006f,.010f))+(moodFog*heat*.06f):mode==0?new Color(.055f,.040f,.071f):moodFog*(mode==2?.70f:1f);
            RenderSettings.fogDensity=library?(mode==0?.028f:mode==1?.049f+heat*.006f:.080f+heat*.010f):sunken?(mode==0?.030f:mode==1?.050f+heat*.006f:.082f+heat*.010f):open?OpenAtmosphereRules.Density(mode,heat):mode==0?fogBase+heat*.006f:AbyssLightRules.Density(mode,heat);
            if(open&&!sunken&&!library&&game.Playing){
                RenderSettings.fogDensity*=game.Weather.FogMultiplier(mode);
                Color tint=game.Weather.Kind==AbyssWeatherKind.BloodRain?new Color(.040f,.007f,.009f):new Color(.029f,.027f,.030f);
                RenderSettings.fogColor=Color.Lerp(RenderSettings.fogColor,tint,game.Weather.Intensity*.36f);
            }
            Shader.SetGlobalVector(ContactAtmosphereId,new Vector4(RenderSettings.fogDensity,RenderSettings.fogMode==FogMode.ExponentialSquared?1f:0f,RenderSettings.fog?1f:0f,0));
            if(world&&world.clearFlags==CameraClearFlags.SolidColor)world.backgroundColor=RenderSettings.fogColor;
            if(sky){
                sky.SetFloat(EclipseId,heat);sky.SetFloat(AbyssId,mode==0?0:mode==1?.72f:1f);sky.SetFloat(OpenArenaId,open?1f:0f);sky.SetFloat("_SunkenCity",sunken?1f:0f);sky.SetFloat("_Library",library?1f:0f);
                sky.SetFloat(SkyDetailId,Quality==0?0:adaptive?(Quality==1?.38f:.7f):Quality==1?.6f:1f);
                SetSkyMotion(game&&game.Player&&game.Player.ReduceMotion);
            }
            if(gradeMaterial){gradeMaterial.SetFloat(AbyssToneId,mode*.5f);gradeMaterial.SetFloat(EmberHeatId,heat);gradeMaterial.SetFloat(OpenArenaId,open?1f:0f);gradeMaterial.SetFloat(OpenShadowGradeId,open?OpenAtmosphereRules.ShadowGrade(mode):1f);}
            if(staticLights&&arenaLights!=null)for(int i=0;i<arenaLights.Length;i++)if(arenaLights[i]){
                var l=arenaLights[i];float scale=l.type==LightType.Directional?(library?(l.name=="Cold rim light"?(mode==0?.94f:mode==1?.65f:.34f):(mode==0?.80f:mode==1?.44f:.20f)):sunken?(l.name=="Cold rim light"?(mode==0?.92f:mode==1?.66f:.38f):(mode==0?.86f:mode==1?.48f:.24f)):l.name=="Cold rim light"?(open?OpenAtmosphereRules.Rim(mode):VisualDepthRules.Rim(mode)):(open?OpenAtmosphereRules.Key(mode):VisualDepthRules.Key(mode))):VisualDepthRules.Beacon(mode);
                l.intensity=arenaIntensities[i]*scale;
            }
        }
        void SetSkyMotion(bool reduced){int value=reduced?0:1;if(sky&&lastSkyMotion!=value){sky.SetFloat(SkyMotionId,value);lastSkyMotion=value;if(urpCamera)ApplyPostEffects(adaptive);}}
        public void Eclipse(float dt,float seconds,bool boss,bool overdrive,bool reducedMotion){
            SetSkyMotion(reducedMotion);
            float next=Mathf.Min(.48f,seconds/240f)+(boss?.22f:0);if(overdrive&&!reducedMotion)next+=.30f;
            float updated=Mathf.MoveTowards(heat,next,dt*.65f);
            var activeBoss=game.Pool.ActiveBoss;int mood=AbyssLightRules.Mood(ActiveDarkness,activeBoss&&activeBoss.Enraged,overdrive,reducedMotion);
            Color tint=mood==2?new Color(.038f,.007f,.017f):mood==3?new Color(.007f,.025f,.039f):new Color(.014f,.010f,.025f);
            Color newFog=reducedMotion?tint:Color.Lerp(moodFog,tint,Mathf.Clamp01(dt*1.6f));
            float delta=Mathf.Abs(newFog.r-moodFog.r)+Mathf.Abs(newFog.g-moodFog.g)+Mathf.Abs(newFog.b-moodFog.b);
            if(Mathf.Abs(updated-heat)<.00001f&&delta<.00001f)return;heat=updated;moodFog=newFog;ApplyAtmosphere(false);
        }
        public bool VerifySmokeDarkness(){int saved=Darkness;bool context=nightContext;SetNightContext(true);SetDarkness(0);float old=RenderSettings.fogDensity;SetDarkness(1);float mid=RenderSettings.fogDensity;SetDarkness(2);bool valid=curtain&&veil&&Sight<=13&&RenderSettings.fogDensity>mid&&mid>old&&sky&&sky.GetFloat(AbyssId)>.9f;SetDarkness(saved);SetNightContext(context);return valid;}
        // Invoked by the existing real arena smoke fixture for each cardinal
        // view, and again after restoring Cathedral. Validates applied globals,
        // actual scene lights, grade material, and the low neutral ground bank.
        public bool VerifySmokeOpenAtmosphere(bool expected){
            if(!game.SmokeMode||IsOpen!=expected||!sky||!gradeMaterial||!curtain)return false;
            int mode=ActiveDarkness;
            float density=expected?OpenAtmosphereRules.Density(mode,heat):mode==0?fogBase+heat*.006f:AbyssLightRules.Density(mode,heat);
            bool pass=RenderSettings.fog&&RenderSettings.fogMode==(expected?FogMode.ExponentialSquared:FogMode.Exponential)
                &&Mathf.Abs(RenderSettings.fogDensity-density)<.0001f
                &&Mathf.Abs(sky.GetFloat(OpenArenaId)-(expected?1f:0f))<.001f
                &&Mathf.Abs(gradeMaterial.GetFloat(OpenArenaId)-(expected?1f:0f))<.001f
                &&Mathf.Abs(gradeMaterial.GetFloat(OpenShadowGradeId)-(expected?OpenAtmosphereRules.ShadowGrade(mode):1f))<.001f;
            if(expected)pass&=curtain.gameObject.activeSelf==(mode>0)&&veil.GetFloat(GroundBankId)>.99f&&Mathf.Abs(curtain.localScale.y-.19f)<.001f&&Mathf.Max(RenderSettings.fogColor.r,Mathf.Max(RenderSettings.fogColor.g,RenderSettings.fogColor.b))<.024f;
            for(int i=0;i<arenaLights.Length;i++){
                var l=arenaLights[i];if(!l||l.type!=LightType.Directional)continue;
                bool rim=l.name=="Cold rim light";
                float scale=expected?(rim?OpenAtmosphereRules.Rim(mode):OpenAtmosphereRules.Key(mode)):(rim?VisualDepthRules.Rim(mode):VisualDepthRules.Key(mode));
                pass&=Mathf.Abs(l.intensity-arenaIntensities[i]*scale)<.001f;
            }
            return pass;
        }
        public bool VerifySmokeWeather(){
            if(!game.SmokeMode||!IsOpen||weatherFx==null||!weatherFx.Ready||game.Weather.Phase!=AbyssWeatherPhase.Active||game.Weather.Intensity<.95f){Debug.LogError("Weather prerequisite: open="+IsOpen+" ready="+(weatherFx!=null&&weatherFx.Ready)+" phase="+game.Weather.Phase+" intensity="+game.Weather.Intensity);return false;}
            bool reduced=game.Player.ReduceMotion;
            game.Player.SetReduceMotion(false);ApplyAtmosphere(false);SyncWeather();
            float expected=OpenAtmosphereRules.Density(ActiveDarkness,heat)*game.Weather.FogMultiplier(ActiveDarkness);
            bool pass=weatherFx.Visible&&weatherFx.Count==AbyssWeatherClock.ParticleBudget(adaptive,Quality)&&Mathf.Abs(RenderSettings.fogDensity-expected)<.001f;if(!pass)Debug.LogError("Weather render: visible="+weatherFx.Visible+" count="+weatherFx.Count+" fog="+RenderSettings.fogDensity+" expected="+expected);
            game.Player.SetReduceMotion(true);SyncWeather();pass&=!weatherFx.Visible;
            game.Player.SetReduceMotion(false);SyncWeather();
            game.Player.SetReduceMotion(reduced);
            return pass;
        }
        public void Setup(Camera camera)
        {
            world=camera;RenderPipelineManager.endCameraRendering+=CheckTemporalFrame;adaptive=Application.isMobilePlatform;game=GetComponent<GameLoopManager>();aaChoice=game.SmokeMode?ClarityRules.Auto:ClarityRules.Choice(PlayerPrefs.GetInt("emberarena.aa",ClarityRules.Auto));weatherFx=new AbyssWeatherEffects();Darkness=game.SmokeMode?1:AbyssLightRules.Preset(PlayerPrefs.GetInt("emberarena.darkness",1));var lights=GetComponentsInChildren<Light>(true);var list=new System.Collections.Generic.List<Light>();foreach(var l in lights)if(l.transform.parent==transform)list.Add(l);arenaLights=list.ToArray();arenaIntensities=new float[arenaLights.Length];for(int i=0;i<arenaLights.Length;i++)arenaIntensities[i]=arenaLights[i].intensity;
            previousContactAtmosphere=Shader.GetGlobalVector(ContactAtmosphereId);
            previousShadows=QualitySettings.shadows;previousShadowDistance=QualitySettings.shadowDistance;
            previousShadowResolution=QualitySettings.shadowResolution;previousShadowCascades=QualitySettings.shadowCascades;
            previousAntiAliasing=QualitySettings.antiAliasing;previousPixelLights=QualitySettings.pixelLightCount;
            previousAnisotropic=QualitySettings.anisotropicFiltering;capturedQuality=true;
            previousAmbientMode=RenderSettings.ambientMode;previousAmbientSky=RenderSettings.ambientSkyColor;
            previousAmbientEquator=RenderSettings.ambientEquatorColor;previousAmbientGround=RenderSettings.ambientGroundColor;
            previousAmbientIntensity=RenderSettings.ambientIntensity;previousReflectionIntensity=RenderSettings.reflectionIntensity;
            previousFog=RenderSettings.fog;previousFogMode=RenderSettings.fogMode;previousFogColor=RenderSettings.fogColor;
            previousFogDensity=RenderSettings.fogDensity;previousSkybox=RenderSettings.skybox;capturedRenderSettings=true;
            previousStreaming=QualitySettings.streamingMipmapsActive;previousStreamingBudget=QualitySettings.streamingMipmapsMemoryBudget;
            BuildCurtain();SanityEffects=game.SmokeMode||PlayerPrefs.GetInt("emberarena.sanityfx",1)!=0;BuildPhantoms();
                        // Apply the requested mobile quality defaults once per installation/update;
            // subsequent user choices remain respected. Keep the hardware memory guard.
            if(adaptive&&!game.SmokeMode&&PlayerPrefs.GetInt("emberarena.mobile-quality-136",0)==0){
                PlayerPrefs.SetInt("emberarena.render",2);PlayerPrefs.SetInt("emberarena.native",1);PlayerPrefs.SetInt("emberarena.hdr",1);PlayerPrefs.SetInt("emberarena.cap",0);PlayerPrefs.SetInt("emberarena.mobile-quality-136",1);PlayerPrefs.Save();
            }
            HdrRequested=game.SmokeMode||PlayerPrefs.GetInt("emberarena.hdr",1)!=0;
            NativeResolution=!game.SmokeMode&&PlayerPrefs.GetInt("emberarena.native",1)!=0;
            if(!adaptive){desktopResolution=game.SmokeMode?0:DesktopRenderRules.Resolution(PlayerPrefs.GetInt("emberarena.desktopResolution",NativeResolution?1:0));NativeResolution=desktopResolution>0;}
            halfSupported=SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf);
            world.clearFlags=CameraClearFlags.Skybox;world.backgroundColor=new Color(.055f,.040f,.071f);world.allowHDR=false;world.nearClipPlane=.07f;world.farClipPlane=85;

            RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.49f,.52f,.63f);RenderSettings.ambientEquatorColor=new Color(.30f,.32f,.40f);RenderSettings.ambientGroundColor=new Color(.16f,.095f,.075f);RenderSettings.ambientIntensity=1f;RenderSettings.reflectionIntensity=0;var horizon=Resources.Load<Shader>("AbyssHorizon");if(horizon){sky=new Material(horizon);RenderSettings.skybox=sky;}else{RenderSettings.skybox=null;world.clearFlags=CameraClearFlags.SolidColor;}RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Exponential;RenderSettings.fogColor=new Color(.055f,.040f,.071f);RenderSettings.fogDensity=.022f;

            canvasObject=new GameObject("Retro output",typeof(RectTransform),typeof(Canvas));var c=canvasObject.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=0;
            var black=new GameObject("Letterbox",typeof(RectTransform),typeof(Image));black.transform.SetParent(c.transform,false);Stretch(black.GetComponent<RectTransform>());black.GetComponent<Image>().color=Color.black;black.GetComponent<Image>().raycastTarget=false;
            var image=new GameObject("Point filtered frame",typeof(RectTransform),typeof(RawImage),typeof(AspectRatioFitter));image.transform.SetParent(c.transform,false);Stretch(image.GetComponent<RectTransform>());
            output=image.GetComponent<RawImage>();output.raycastTarget=false;
            var gradeShader=Resources.Load<Shader>("AbyssColorGrade");
            if(gradeShader&&gradeShader.isSupported){gradeMaterial=new Material(gradeShader){name="Ember cinematic color grade"};output.material=gradeMaterial;}
            fit=image.GetComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=16f/9f;SetQuality(DesktopRenderRules.QualityChoice(PlayerPrefs.GetInt("emberarena.render",2),adaptive));
        }
        public void SetQuality(int value){
            int chosen=DesktopRenderRules.QualityChoice(value,adaptive);DesktopUltra=chosen==3;Quality=Mathf.Min(2,chosen);governor.Reset();
            ApplyQuality();
            Resize(Screen.width,Screen.height,adaptive);
        }
        void ApplyQuality()
        {
            // Both pipelines respect desktop/mobile budgets; URP has its own camera and asset settings.
            // Built-in forward renderer: high preset enables bounded cascaded
            // shadows on desktop and a short hard-shadow budget on mobile.
            QualitySettings.shadows=Quality==0?ShadowQuality.Disable:
                adaptive?(Quality==2?ShadowQuality.HardOnly:ShadowQuality.Disable):
                Quality==1?ShadowQuality.HardOnly:ShadowQuality.All;
            QualitySettings.shadowDistance=DesktopUltra?DesktopRenderRules.ShadowDistance(true):VisualDepthRules.ShadowDistance(Quality,adaptive);
            QualitySettings.shadowResolution=Quality==0?ShadowResolution.Low:
                adaptive?(Quality==2?ShadowResolution.Medium:ShadowResolution.Low):Quality==1?ShadowResolution.Medium:DesktopUltra?ShadowResolution.VeryHigh:ShadowResolution.High;
            QualitySettings.shadowCascades=DesktopUltra?4:Quality==2&&!adaptive?2:1;
            QualitySettings.antiAliasing=0; // world RT owns AA; no duplicate backbuffer MSAA
            QualitySettings.pixelLightCount=adaptive?(Quality==0?1:Quality==1?2:4):(Quality==0?4:Quality==1?8:16);
            QualitySettings.anisotropicFiltering=Quality==0?AnisotropicFiltering.Disable:
                Quality==1?AnisotropicFiltering.Enable:AnisotropicFiltering.ForceEnable;
            ApplyTextureBudget(Quality,adaptive,DesktopUltra);
            ApplyUniversalQuality();
            if(game&&game.Presentation)game.Presentation.SetSurfaceQuality(Quality,adaptive);
            world.allowMSAA=!adaptive&&Quality>0;
            ambientBase=Quality==0?.90f:Quality==1?1f:1.10f;
            fogBase=Quality==0?.026f:.022f;
            ApplyColorGrade(adaptive);
            ApplyAtmosphere();
        }
        void ApplyTextureBudget(int quality,bool mobile,bool ultra){
            if(!SystemInfo.supportsMipStreaming)return;
            QualitySettings.streamingMipmapsActive=true;
            QualitySettings.streamingMipmapsMemoryBudget=TextureResidencyRules.BudgetMb(quality,mobile,ultra,SystemInfo.systemMemorySize,SystemInfo.graphicsMemorySize);
        }
        // Clone once so settings never modify the saved project asset or another scene.
        void ApplyUniversalQuality(){
            if(!runtimeUrp){
                if(!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset source))return;
                previousQualityPipeline=QualitySettings.renderPipeline;
                runtimeUrp=Instantiate(source);runtimeUrp.name="Ember runtime graphics budget";runtimeUrp.hideFlags=HideFlags.DontSave;
                urpCamera=world.GetUniversalAdditionalCameraData();previousUrpShadows=urpCamera.renderShadows;
                previousPostProcessing=urpCamera.renderPostProcessing;previousAntialiasing=urpCamera.antialiasing;previousAaQuality=urpCamera.antialiasingQuality;previousTaaSettings=urpCamera.taaSettings;previousUrpDithering=urpCamera.dithering;previousHdrOutput=urpCamera.allowHDROutput;previousVolumeMask=urpCamera.volumeLayerMask;
                foreach(var rendererData in runtimeUrp.rendererDataList)if(rendererData)foreach(var feature in rendererData.rendererFeatures)if(feature is ScreenSpaceAmbientOcclusion ao){cinematicAo=ao;previousAo=ao.isActive;break;}
                QualitySettings.renderPipeline=runtimeUrp;
                var volumeObject=new GameObject("Ember cinematic volume");volumeObject.transform.SetParent(transform,false);volumeObject.layer=0;
                postVolume=volumeObject.AddComponent<Volume>();postVolume.isGlobal=true;postVolume.priority=50f;
                postProfile=ScriptableObject.CreateInstance<VolumeProfile>();postProfile.name="Ember runtime post-processing";
                postBloom=postProfile.Add<Bloom>(true);postTone=postProfile.Add<Tonemapping>(true);postGrain=postProfile.Add<FilmGrain>(true);
                postVolume.sharedProfile=postProfile;urpCamera.volumeLayerMask=previousVolumeMask|1;
            }
            runtimeUrp.shadowDistance=DesktopUltra?DesktopRenderRules.ShadowDistance(true):VisualDepthRules.ShadowDistance(Quality,adaptive);
            runtimeUrp.maxAdditionalLightsCount=DesktopUltra?DesktopRenderRules.LightBudget(true):VisualDepthRules.UrpLightBudget(Quality,adaptive);
            runtimeUrp.mainLightShadowmapResolution=DesktopUltra?DesktopRenderRules.ShadowMap(true):Quality>=2&&!adaptive?2048:1024;runtimeUrp.shadowCascadeCount=DesktopUltra?4:Quality>=2&&!adaptive?2:1;
            urpCamera.renderShadows=runtimeUrp.shadowDistance>0;
            foreach(var light in arenaLights)if(light&&light.shadows!=LightShadows.None){light.shadows=Quality>=2&&!adaptive?LightShadows.Soft:LightShadows.Hard;if(light.type==LightType.Directional)light.GetUniversalAdditionalLightData().softShadowQuality=DesktopUltra&&!adaptive?SoftShadowQuality.High:SoftShadowQuality.Medium;}
            ApplyPostEffects(adaptive);
        }
        // URP 17.6 TAA works with one non-MSAA base camera targeting our
        // off-screen RT. STP is intentionally not requested: the UI output
        // already scales that target and has no separate temporal upscale path.
        bool TemporalReady(bool forMobile){
            bool ready=!temporalRejected&&world&&target&&target.IsCreated()&&target.antiAliasing==1&&!world.allowDynamicResolution&&
                urpCamera&&urpCamera.renderType==CameraRenderType.Base&&urpCamera.cameraStack.Count==0&&
                urpCamera.scriptableRenderer is UniversalRenderer&&runtimeUrp&&Mathf.Approximately(runtimeUrp.renderScale,1f)&&SystemInfo.supportsMotionVectors;
            return ClarityRules.TemporalEligible(Quality,forMobile,Width,Height,SystemInfo.graphicsMemorySize,ready);
        }
        void CheckTemporalFrame(ScriptableRenderContext context,Camera rendered){
            if(rendered!=world||!TemporalConfigured||lastTemporalFrame==Time.frameCount)return;lastTemporalFrame=Time.frameCount;
            if(TemporalHistoryVersion()>=Time.frameCount-1){temporalMisses=0;return;}
            if(++temporalMisses<4)return;temporalRejected=temporalFallbackPending=true;
            Debug.LogWarning("EMBER TAA: active camera failed to produce temporal history, falling back to spatial AA");
        }
        public void InvalidateTemporalHistory(){
            temporalPoseValid=false;
            if(TemporalConfigured&&!urpCamera.resetHistory){urpCamera.resetHistory=true;temporalResets++;}
        }
        void TrackTemporalPose(){
            if(!TemporalConfigured||!world||!game){temporalPoseValid=false;return;}
            var tr=world.transform;var p=tr.position;var q=tr.rotation;float fov=world.fieldOfView,clock=game.GameTime;
            int context=(game.MainMenu?1:0)|(game.Paused?2:0)|((game.Prologue&&game.Prologue.Active)?4:0)|(game.Playing?8:0);
            if(temporalPoseValid&&((p-temporalPosition).sqrMagnitude>4f||Quaternion.Angle(q,temporalRotation)>42f||Mathf.Abs(fov-temporalFov)>7f||context!=temporalContext||clock<temporalClock-.05f))
                InvalidateTemporalHistory();
            temporalPoseValid=true;temporalPosition=p;temporalRotation=q;temporalFov=fov;temporalClock=clock;temporalContext=context;
        }
        void ApplyPostEffects(bool forMobile){
            if(!urpCamera||!postBloom||!postTone||!postGrain)return;
            bool enabled=Quality>0;
            bool aoEnabled=DesktopRenderRules.RichSurface(DesktopUltra,forMobile,cinematicAo&&SystemInfo.graphicsShaderLevel>=35);if(cinematicAo&&cinematicAo.isActive!=aoEnabled)cinematicAo.SetActive(aoEnabled);
            urpCamera.renderPostProcessing=enabled;
            // Post AA only when the actual render target is not multisampled.
            bool wasTemporal=TemporalConfigured;
            int postAa=ClarityRules.PostMode(aaChoice,Quality,forMobile,Width,Height,target?target.antiAliasing:1,true,aaChoice==ClarityRules.Taa&&TemporalReady(forMobile));
            urpCamera.antialiasing=postAa==ClarityRules.Taa?AntialiasingMode.TemporalAntiAliasing:postAa==ClarityRules.Smaa?AntialiasingMode.SubpixelMorphologicalAntiAliasing:postAa==ClarityRules.Fxaa?AntialiasingMode.FastApproximateAntialiasing:AntialiasingMode.None;
            urpCamera.antialiasingQuality=!forMobile&&Quality>=2?AntialiasingQuality.High:AntialiasingQuality.Medium;
            if(TemporalConfigured){
                ref var settings=ref urpCamera.taaSettings;
                settings.quality=TemporalAAQuality.High;settings.baseBlendFactor=.72f;settings.jitterScale=.75f;
                settings.mipBias=-.2f;settings.varianceClampScale=.8f;settings.contrastAdaptiveSharpening=.12f;
                if(!wasTemporal)InvalidateTemporalHistory();
            }else if(wasTemporal)temporalPoseValid=false;
            urpCamera.allowHDROutput=false; // Internal HDR tonemapping, not HDR10 display output.
            if(runtimeUrp){
                runtimeUrp.supportsHDR=world&&world.allowHDR;
                runtimeUrp.hdrColorBufferPrecision=ClarityRules.FullHdrPrecision(world&&world.allowHDR,Quality,forMobile,Width,Height,SystemInfo.systemMemorySize)?HDRColorBufferPrecision._64Bits:HDRColorBufferPrecision._32Bits;
            }
            postBloom.threshold.Override(EmberOptics.Threshold(0,world&&world.allowHDR,forMobile));
            postBloom.clamp.Override(4f);
            postBloom.intensity.Override(EmberOptics.Bloom(Quality,forMobile,heat,0,0));
            postBloom.scatter.Override(forMobile?.60f:.69f);
            postBloom.maxIterations.Override(forMobile?2:Quality==2?4:3);
            postBloom.downscale.Override(forMobile?BloomDownscaleMode.Quarter:BloomDownscaleMode.Half);
            postBloom.highQualityFiltering.Override(!forMobile&&Quality==2);
            postTone.mode.Override(enabled&&world&&world.allowHDR?TonemappingMode.ACES:TonemappingMode.None);
            bool reduced=game&&game.Player&&game.Player.ReduceMotion;urpCamera.dithering=enabled&&Quality>=2&&!reduced;
            postGrain.type.Override(FilmGrainLookup.Thin1);
            postGrain.intensity.Override(!enabled||reduced?0f:forMobile?0f:Quality==2?.09f:.035f);
        }
        public bool VerifySmokeTextureFormats(){
            if(!game.SmokeMode)return false;
            var albedo=Resources.Load<Texture2D>("BlenderWorld/LibraryShelfAlbedo");
            var normal=Resources.Load<Texture2D>("BlenderWorld/LibraryShelfNormal");
            if(!albedo||!normal||albedo.mipmapCount<2||normal.mipmapCount<2||!albedo.streamingMipmaps||!normal.streamingMipmaps)return false;
            if(!VerifyTextureResidency(albedo))return false;
            if(Application.isMobilePlatform){
                return !SystemInfo.SupportsTextureFormat(TextureFormat.ASTC_6x6)||(albedo.format==TextureFormat.ASTC_6x6&&normal.format==TextureFormat.ASTC_6x6);
            }
            return (!SystemInfo.SupportsTextureFormat(TextureFormat.BC7)||albedo.format==TextureFormat.BC7)&&(!SystemInfo.SupportsTextureFormat(TextureFormat.BC5)||normal.format==TextureFormat.BC5);
        }
        bool VerifyTextureResidency(Texture2D imported){
            if(!world||!target||!target.IsCreated()||world.targetTexture!=target)return false;
            if(!SystemInfo.supportsMipStreaming){
                bool active=QualitySettings.streamingMipmapsActive;float budget=QualitySettings.streamingMipmapsMemoryBudget;
                ApplyTextureBudget(2,adaptive,true);
                bool same=active==QualitySettings.streamingMipmapsActive&&Mathf.Approximately(budget,QualitySettings.streamingMipmapsMemoryBudget);
                if(same)Debug.Log("EMBER TEXTURE RESIDENCY FALLBACK PASS: mip streaming unsupported");
                return same;
            }
            int ram=SystemInfo.systemMemorySize,vram=SystemInfo.graphicsMemorySize;
            float expected=TextureResidencyRules.BudgetMb(Quality,adaptive,DesktopUltra,ram,vram);
            bool pass=QualitySettings.streamingMipmapsActive&&Mathf.Approximately(expected,QualitySettings.streamingMipmapsMemoryBudget);
            // Exercise the real runtime budget API through all quality/platform
            // branches, without changing AA, HDR, render targets or texture importers.
            try{
                for(int platform=0;platform<2;platform++)for(int q=0;q<4;q++){
                    bool mobile=platform==1,ultra=q==3;
                    ApplyTextureBudget(q,mobile,ultra);
                    pass&=QualitySettings.streamingMipmapsActive&&Mathf.Approximately(QualitySettings.streamingMipmapsMemoryBudget,TextureResidencyRules.BudgetMb(q,mobile,ultra,ram,vram));
                }
            }finally{ApplyTextureBudget(Quality,adaptive,DesktopUltra);}
            pass&=Mathf.Approximately(expected,QualitySettings.streamingMipmapsMemoryBudget)&&Texture.currentTextureMemory>0;
            // Native GPU smoke: sample the actual imported streaming albedo via
            // a tiny render target. No published screenshot or timing is fabricated.
            RenderTexture probe=null;Texture2D read=null;var previous=RenderTexture.active;
            try{
                probe=RenderTexture.GetTemporary(8,8,0,RenderTextureFormat.ARGB32);
                Graphics.Blit(imported,probe);RenderTexture.active=probe;
                read=new Texture2D(8,8,TextureFormat.RGBA32,false);
                read.ReadPixels(new Rect(0,0,8,8),0,0,false);read.Apply(false,false);
                int nonBlack=0;foreach(var pixel in read.GetPixels32())if(pixel.r+pixel.g+pixel.b>3)nonBlack++;
                pass&=nonBlack>0;
            }finally{
                RenderTexture.active=previous;if(probe)RenderTexture.ReleaseTemporary(probe);if(read)Destroy(read);
            }
            if(pass)Debug.Log("EMBER TEXTURE RESIDENCY PASS: budget="+expected+" MB; current="+Texture.currentTextureMemory+" bytes; target="+Texture.targetTextureMemory+" bytes; eight quality transitions and GPU albedo sample");
            return pass;
        }
        public bool VerifySmokeRichSurface(){
            if(!game.SmokeMode||!cinematicAo||!DesktopUltra)return false;
            ApplyPostEffects(false);game.Presentation.SetSurfaceQuality(2,false);bool desktop=cinematicAo.isActive&&game.Presentation.VerifySmokeSurfaceRelief(true)&&game.Presentation.VerifySmokeBasaltPom(SystemInfo.graphicsShaderLevel>=45&&ArenaMaterialPipeline.IsUniversal);
            ApplyPostEffects(true);game.Presentation.SetSurfaceQuality(2,true);bool mobile=!cinematicAo.isActive&&game.Presentation.VerifySmokeSurfaceRelief(false)&&game.Presentation.VerifySmokeBasaltPom(false);
            ApplyPostEffects(adaptive);game.Presentation.SetSurfaceQuality(Quality,adaptive);return desktop&&mobile;
        }
        bool VerifyUniversalBudget(){
            if(!ArenaMaterialPipeline.IsUniversal)return runtimeUrp==null;
            return runtimeUrp&&urpCamera&&QualitySettings.renderPipeline==runtimeUrp&&
                Mathf.Approximately(runtimeUrp.shadowDistance,DesktopUltra?DesktopRenderRules.ShadowDistance(true):VisualDepthRules.ShadowDistance(Quality,adaptive))&&
                runtimeUrp.maxAdditionalLightsCount==(DesktopUltra?DesktopRenderRules.LightBudget(true):VisualDepthRules.UrpLightBudget(Quality,adaptive))&&
                urpCamera.renderShadows==(runtimeUrp.shadowDistance>0)&&
                runtimeUrp.mainLightShadowmapResolution==(DesktopUltra?DesktopRenderRules.ShadowMap(true):Quality>=2&&!adaptive?2048:1024)&&runtimeUrp.shadowCascadeCount==(DesktopUltra?4:Quality>=2&&!adaptive?2:1);
        }
        RenderTexture MakeTarget(int width,int height,int depth,RenderTextureFormat format,int samples){
            var desc=new RenderTextureDescriptor(width,height,format,depth){msaaSamples=samples,useMipMap=false,autoGenerateMips=false};
            desc.msaaSamples=Mathf.Max(1,SystemInfo.GetRenderTextureSupportedMSAASampleCount(desc));
            RenderTexture frame=null;
            try{
                frame=new RenderTexture(desc){name="Ember retro frame",filterMode=Quality==0?FilterMode.Point:FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                if(frame.Create())return frame;
            }catch(System.Exception){/* retry a lower bounded allocation */}
            if(frame){frame.Release();Destroy(frame);}return null;

        }
        void ApplyColorGrade(bool forMobile){
            if(!gradeMaterial)return;
            float strength=Quality==0?.42f:Quality==1?.72f:1f;
            float vignette=forMobile?.022f:Quality==0?.022f:Quality==1?.040f:.058f;
            bool urpPost=urpCamera&&urpCamera.renderPostProcessing&&postBloom;
            float bloom=!urpPost&&!forMobile&&Quality==2?.15f:0f;
            gradeMaterial.SetFloat(GradeStrengthId,strength);
            float detail=TemporalConfigured?0:SurfaceClarityRules.DetailStrength(Quality,forMobile,urpPost,Width,Height,screenW,screenH);
            gradeMaterial.SetFloat(DetailStrengthId,detail);
            if(detail>0)gradeMaterial.EnableKeyword("EMBER_SURFACE_DETAIL");else gradeMaterial.DisableKeyword("EMBER_SURFACE_DETAIL");
            gradeMaterial.SetFloat(VignetteStrengthId,vignette);
            gradeMaterial.SetFloat(BloomStrengthId,bloom);
            gradeMaterial.SetFloat(HdrEnabledId,world&&world.allowHDR&&!(urpPost&&postTone&&postTone.mode.value==TonemappingMode.ACES)?1f:0f);
            if(bloom>0)gradeMaterial.EnableKeyword("EMBER_DESKTOP_GLOW");else gradeMaterial.DisableKeyword("EMBER_DESKTOP_GLOW");
            gradeMaterial.SetFloat(AbyssToneId,ActiveDarkness*.5f);
            gradeMaterial.SetFloat(EmberHeatId,heat);
            gradeMaterial.SetFloat(OpenArenaId,IsOpen?1f:0f);
            gradeMaterial.SetFloat(OpenShadowGradeId,IsOpen?OpenAtmosphereRules.ShadowGrade(ActiveDarkness):1f);
        }
        void Resize(int w,int h,bool adapt){
            int width,height;
            if(NativeResolution){if(adapt)HdrQualityRules.NativeSize(w,h,true,SystemInfo.maxTextureSize,out width,out height);else DesktopRenderRules.Size(w,h,DesktopResolutionMode,SystemInfo.maxTextureSize,out width,out height);}
            else if(adapt){
                bool premium=PremiumMobile;
                int wanted=governor.Height(Quality,h,premium);
                if(premium)ClarityRules.Fit(w,h,wanted,ClarityRules.PremiumMobilePixels,SystemInfo.maxTextureSize,out width,out height);
                else{height=VisualDepthRules.BudgetHeight(wanted,w,h);width=MobileDisplayRules.RenderWidth(height,w,h,true);}
            }
            else if(Quality>=2)ClarityRules.DesktopAutoSize(w,h,DesktopUltra,SystemInfo.maxTextureSize,out width,out height);
            else{height=Quality==0?360:720;width=MobileDisplayRules.RenderWidth(height,w,h,false);}
            int depth=VisualDepthRules.DepthBits(Quality,ArenaMaterialPipeline.IsUniversal,adapt);
            var format=HdrQualityRules.UseHdr(HdrRequested,Quality,HdrSupported)?RenderTextureFormat.ARGBHalf:RenderTextureFormat.ARGB32;
            int samples=ClarityRules.DesiredSamples(aaChoice,Quality,adapt,width,height,adapt?SystemInfo.systemMemorySize:SystemInfo.graphicsMemorySize,urpCamera!=null);
            var desc=new RenderTextureDescriptor(width,height,format,depth){msaaSamples=samples,useMipMap=false,autoGenerateMips=false};
            samples=Mathf.Max(1,SystemInfo.GetRenderTextureSupportedMSAASampleCount(desc));
            FilterMode filter=Quality==0?FilterMode.Point:FilterMode.Bilinear;
            screenW=w;screenH=h;
            if(target&&target.IsCreated()&&target.height==height&&target.width==width&&target.format==format&&target.depth==depth&&target.antiAliasing==samples&&target.filterMode==filter){world.allowHDR=target.format==RenderTextureFormat.ARGBHalf;world.allowMSAA=target.antiAliasing>1;ApplyPostEffects(adapt);ApplyColorGrade(adapt);return;}
            world.targetTexture=null;output.texture=null;if(target){target.Release();Destroy(target);}
            target=MakeTarget(width,height,depth,format,samples);
            // Retry without MSAA first, then SDR at the requested size before
            // reducing resolution. A failed high budget must not imply no HDR support.
            if(!target&&samples>1)target=MakeTarget(width,height,depth,format,1);
            if(!target&&format==RenderTextureFormat.ARGBHalf)target=MakeTarget(width,height,depth,RenderTextureFormat.ARGB32,1);
            if(!target){
                // A failed driver allocation must not leave the UI sampling a null buffer.
                NativeResolution=false;desktopResolution=0;governor.Reset();
                height=adapt?VisualDepthRules.BudgetHeight(540,w,h):Mathf.Clamp(h,360,720);width=MobileDisplayRules.RenderWidth(height,w,h,adapt);
                target=MakeTarget(width,height,16,RenderTextureFormat.ARGB32,1);
            }
            if(!target){nextTargetRetry=Time.unscaledTime+2f;world.allowHDR=false;output.material=null;output.enabled=false;return;}nextTargetRetry=0;
            fit.aspectRatio=(float)target.width/target.height;
            world.allowHDR=target.format==RenderTextureFormat.ARGBHalf;world.allowMSAA=target.antiAliasing>1;
            output.material=gradeMaterial?gradeMaterial:null;
            world.targetTexture=target;output.texture=target;output.enabled=true;
            ApplyPostEffects(adapt);InvalidateTemporalHistory();if(gradeMaterial)ApplyColorGrade(adapt);
        }
        readonly MobileThermalPolicy thermal=new MobileThermalPolicy();float nextThermalPoll;int thermalStatus=-1;bool thermalUnavailable;
        void PollAndroidThermal(){
#if UNITY_ANDROID && !UNITY_EDITOR
            if(thermalUnavailable)return;
            try{
                using(var version=new AndroidJavaClass("android.os.Build$VERSION"))if(version.GetStatic<int>("SDK_INT")<29){thermalUnavailable=true;return;}
                using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))
                using(var power=activity.Call<AndroidJavaObject>("getSystemService","power"))thermalStatus=power.Call<int>("getCurrentThermalStatus");
            }catch(System.Exception){thermalUnavailable=true;thermalStatus=-1;}
#endif
        }
        void Update(){
            if(temporalFallbackPending){temporalFallbackPending=false;ApplyPostEffects(adaptive);ApplyColorGrade(adaptive);}
#if UNITY_STANDALONE_WIN
            if(!adaptive&&(Screen.width!=screenW||Screen.height!=screenH||((!target||!target.IsCreated())&&Time.unscaledTime>=nextTargetRetry)))Resize(Screen.width,Screen.height,false);
#endif
            if(!adaptive)return;if(game&&!game.SmokeMode&&Time.unscaledTime>=nextThermalPoll){nextThermalPoll=Time.unscaledTime+5f;PollAndroidThermal();int cap=thermal.Sample(thermalStatus,game.RequestedMobileFrameRate);if(Application.targetFrameRate!=cap){Application.targetFrameRate=cap;governor.Reset();}}bool resize=Screen.width!=screenW||Screen.height!=screenH||((!target||!target.IsCreated())&&Time.unscaledTime>=nextTargetRetry);
            if(!NativeResolution&&game&&game.Playing&&!game.SmokeMode&&governor.Sample(Time.unscaledDeltaTime,Quality,Mathf.Max(30,Application.targetFrameRate)))resize=true;
            if(resize)Resize(Screen.width,Screen.height,true);
        }
        // Verify real render target selection and presentation shader, not just preference flags.
        public bool VerifySmokeHdrQuality(){
            if(!game.SmokeMode||!HdrSupported)return false;
            bool oldHdr=HdrRequested,oldNative=NativeResolution;int old=Quality;NativeResolution=false;SetQuality(2);SetHdr(true);
            bool pass=HdrActive&&output.texture==target;SetHdr(false);pass&=!HdrActive&&target&&target.format==RenderTextureFormat.ARGB32&&!world.allowHDR;
            SetHdr(true);pass&=HdrActive;SetQuality(0);pass&=!HdrActive;SetQuality(2);NativeResolution=true;
            Resize(2560,1440,false);pass&=Width==2560&&Height==1440&&HdrActive;
            Resize(3200,1440,true);pass&=Height>1080&&(long)Width*Height<=HdrQualityRules.MobileNativePixels;
            HdrRequested=oldHdr;NativeResolution=oldNative;SetQuality(old);
            return pass;
        }
        public bool VerifySmokeDesktopGraphics(){
            if(!game.SmokeMode)return false;
            if(adaptive)return !DesktopUltra&&QualityChoice<=2;
            int old=QualityChoice,oldMode=DesktopResolutionMode,oldAa=aaChoice;bool oldHdr=HdrRequested;SetAa(ClarityRules.Auto);
            SetQuality(3);SetHdr(true);SetDesktopResolution(4);
            Resize(1920,1080,false);
            bool pass=DesktopUltra&&Quality==2&&QualityChoice==3&&Width==3840&&Height==2160&&target&&target.IsCreated()&&VerifyUniversalBudget()&&QualitySettings.shadowCascades==4&&QualitySettings.shadowResolution==ShadowResolution.VeryHigh;
            SetDesktopResolution(3);Resize(2560,1440,false);pass&=Width==3840&&Height==2160;
            SetDesktopResolution(2);Resize(1920,1080,false);pass&=Width==2400&&Height==1350;
            SetDesktopResolution(4);Resize(3440,1440,false);pass&=(long)Width*Height<=HdrQualityRules.DesktopNativePixels&&Mathf.Abs((float)Width/Height-3440f/1440)<.01f;
            SetQuality(2);pass&=!DesktopUltra&&VerifyUniversalBudget();
            SetDesktopResolution(0);Resize(2560,1440,false);pass&=Width==2560&&Height==1440;
            SetAa(ClarityRules.Off);Resize(1920,1080,false);pass&=target.antiAliasing==1&&(!urpCamera||urpCamera.antialiasing==AntialiasingMode.None);
            SetAa(ClarityRules.Fxaa);Resize(1920,1080,false);if(urpCamera)pass&=target.antiAliasing==1&&urpCamera.antialiasing==AntialiasingMode.FastApproximateAntialiasing;
            SetAa(ClarityRules.Smaa);Resize(1920,1080,false);if(urpCamera)pass&=target.antiAliasing==1&&urpCamera.antialiasing==AntialiasingMode.SubpixelMorphologicalAntiAliasing&&urpCamera.antialiasingQuality==AntialiasingQuality.High;
            SetAa(ClarityRules.Msaa);Resize(1920,1080,false);pass&=target.antiAliasing<=8&&(target.antiAliasing<=1||!urpCamera||urpCamera.antialiasing==AntialiasingMode.None);
            SetAa(ClarityRules.Auto);SetDesktopResolution(4);Resize(1920,1080,false);if(urpCamera)pass&=target.antiAliasing==1&&urpCamera.antialiasing==AntialiasingMode.FastApproximateAntialiasing&&!urpCamera.allowHDROutput&&runtimeUrp.hdrColorBufferPrecision==HDRColorBufferPrecision._64Bits;
            SetAa(oldAa);SetHdr(oldHdr);SetDesktopResolution(oldMode);SetQuality(old);
            if(pass)Debug.Log("EMBER CLARITY PASS: actual 1440p auto, selectable AA, single-pass fallback at 4K, FP16 internal precision with SDR output");
            return pass;
        }
        // Native evidence: the accumulation version must actually advance on
        // successive rendered frames, not just the camera preference changing.
        bool TemporalHistoryAllocated(){
            var handle=urpCamera?urpCamera.history.GetHistoryForRead<TaaHistory>()?.GetAccumulationTexture():null;
            return handle!=null&&handle.rt&&handle.rt.IsCreated();
        }
        int TemporalHistoryVersion(){
            if(!urpCamera)return -1;
            var history=urpCamera.history.GetHistoryForRead<TaaHistory>();
            var handle=history?.GetAccumulationTexture();
            return handle!=null&&handle.rt&&handle.rt.IsCreated()&&handle.rt.width==Width&&handle.rt.height==Height?history.GetAccumulationVersion():-1;
        }
        void SampleTemporalPixel(Texture2D probe){var previous=RenderTexture.active;try{RenderTexture.active=target;probe.ReadPixels(new Rect(Width/2,Height/2,1,1),0,0,false);}finally{RenderTexture.active=previous;}}
        public System.Collections.IEnumerator VerifySmokeTemporal(System.Action<bool> done){
            if(!game.SmokeMode||adaptive){done(!TemporalConfigured);yield break;}
            int old=QualityChoice,oldMode=DesktopResolutionMode,oldAa=aaChoice;bool oldHdr=HdrRequested;
            SetQuality(2);SetHdr(true);SetDesktopResolution(1);SetAa(ClarityRules.Taa);Resize(1920,1080,false);
            bool eligible=TemporalReady(false),pass=target&&target.antiAliasing==1;
            int first=-1,last=-1,frames=0;
            if(eligible){
                pass&=TemporalConfigured&&world.targetTexture==target&&output.texture==target&&!world.allowMSAA&&urpCamera.renderPostProcessing&&urpCamera.taaSettings.quality==TemporalAAQuality.High&&Mathf.Abs(gradeMaterial.GetFloat(DetailStrengthId))<.001f;
                var probe=new Texture2D(1,1,target.format==RenderTextureFormat.ARGBHalf?TextureFormat.RGBAHalf:TextureFormat.RGBA32,false,true);
                for(int i=0;i<5;i++){
                    world.Render();SampleTemporalPixel(probe);yield return new WaitForEndOfFrame();int version=TemporalHistoryVersion();
                    if(version>=0&&version>last){if(first<0)first=version;last=version;frames++;}
                }
                pass&=frames>=3&&last>first;
                // A manual reset represents a scene cut; rendered history must resume.
                TrackTemporalPose();var pose=world.transform.rotation;int resets=temporalResets;
                world.transform.rotation=Quaternion.Euler(0,90,0)*pose;TrackTemporalPose();world.transform.rotation=pose;
                pass&=urpCamera.resetHistory&&temporalResets>resets;
                world.Render();SampleTemporalPixel(probe);yield return new WaitForEndOfFrame();world.Render();SampleTemporalPixel(probe);yield return new WaitForEndOfFrame();
                pass&=TemporalHistoryVersion()>last;
                SetDesktopResolution(4);Resize(1920,1080,false);pass&=!TemporalConfigured&&urpCamera.antialiasing==AntialiasingMode.FastApproximateAntialiasing;
                SetAa(ClarityRules.Fxaa);world.Render();yield return new WaitForEndOfFrame();world.Render();yield return new WaitForEndOfFrame();pass&=!TemporalHistoryAllocated();Destroy(probe);
                SetAa(ClarityRules.Taa);
                SetDesktopResolution(1);Resize(1920,1080,true);pass&=!TemporalConfigured&&target.antiAliasing==1;
            }else pass&=!TemporalConfigured;
            SetAa(oldAa);SetHdr(oldHdr);SetDesktopResolution(oldMode);SetQuality(old);Resize(Screen.width,Screen.height,adaptive);
            if(!pass)Debug.LogError("EMBER TAA DIAG: eligible="+eligible+" frames="+frames+" first="+first+" last="+last);
            if(pass)Debug.Log(eligible?"EMBER TAA HISTORY PASS: actual native accumulation "+first+" to "+last+", "+frames+" frames, reset, no MSAA, 4K/mobile fallback":"EMBER TAA FALLBACK PASS: device/pipeline does not meet PC temporal budget");
            done(pass);
        }
        public bool VerifySmokeAspect(){int q=Quality;bool native=NativeResolution;NativeResolution=false;Quality=1;Resize(2400,1080,true);bool pass=Mathf.Abs(Width-1800)<=2&&Height==810;Debug.Log("EMBER aspect landscape "+Width+"x"+Height);Resize(1080,2400,true);pass&=Mathf.Abs(Width-364)<=2&&Height==810;Debug.Log("EMBER aspect portrait "+Width+"x"+Height);Quality=q;NativeResolution=native;Resize(Screen.width,Screen.height,adaptive);return pass;}
        public bool VerifySmokeColorGrade(){
            if(!game.SmokeMode||!gradeMaterial||!gradeMaterial.shader.isSupported||output.material!=gradeMaterial)return false;
            int previous=Quality;
            SetQuality(0);
            bool low=Mathf.Abs(gradeMaterial.GetFloat(GradeStrengthId)-.42f)<.001f&&
                Mathf.Abs(gradeMaterial.GetFloat(BloomStrengthId))<.001f&&gradeMaterial.GetFloat(DetailStrengthId)==0&&!gradeMaterial.IsKeywordEnabled("EMBER_SURFACE_DETAIL");
            SetQuality(1);
            bool medium=Mathf.Abs(gradeMaterial.GetFloat(GradeStrengthId)-.72f)<.001f&&
                Mathf.Abs(gradeMaterial.GetFloat(VignetteStrengthId)-.040f)<.001f&&
                Mathf.Abs(gradeMaterial.GetFloat(BloomStrengthId))<.001f&&gradeMaterial.GetFloat(DetailStrengthId)==0;
            SetQuality(2);
            bool high=Mathf.Abs(gradeMaterial.GetFloat(GradeStrengthId)-1f)<.001f&&
                Mathf.Abs(gradeMaterial.GetFloat(VignetteStrengthId)-.058f)<.001f;
            bool bloom=urpCamera&&postBloom?urpCamera.renderPostProcessing&&postBloom.intensity.value>0&&Mathf.Abs(gradeMaterial.GetFloat(BloomStrengthId))<.001f:
                adaptive?Mathf.Abs(gradeMaterial.GetFloat(BloomStrengthId))<.001f:gradeMaterial.GetFloat(BloomStrengthId)>=.14f;
            float expectedDetail=SurfaceClarityRules.DetailStrength(Quality,adaptive,urpCamera&&urpCamera.renderPostProcessing&&postBloom,Width,Height,screenW,screenH);
            bool detail=Mathf.Abs(gradeMaterial.GetFloat(DetailStrengthId)-expectedDetail)<.001f&&gradeMaterial.IsKeywordEnabled("EMBER_SURFACE_DETAIL")== (expectedDetail>0);
            ApplyColorGrade(true);bool mobileBypass=gradeMaterial.GetFloat(DetailStrengthId)==0&&!gradeMaterial.IsKeywordEnabled("EMBER_SURFACE_DETAIL")&&gradeMaterial.GetFloat(BloomStrengthId)==0&&!gradeMaterial.IsKeywordEnabled("EMBER_DESKTOP_GLOW");ApplyColorGrade(adaptive);
            bool mood=Mathf.Abs(gradeMaterial.GetFloat(AbyssToneId)-ActiveDarkness*.5f)<.001f&&
                Mathf.Abs(gradeMaterial.GetFloat(EmberHeatId)-heat)<.001f;
            SetQuality(previous);
            var fog=Shader.GetGlobalVector(ContactAtmosphereId);bool contactFog=Mathf.Abs(fog.x-RenderSettings.fogDensity)<.0001f&&fog.y==(RenderSettings.fogMode==FogMode.ExponentialSquared?1f:0f);
            bool pass=low&&medium&&high&&bloom&&mood&&mobileBypass&&detail&&contactFog;
            if(pass)Debug.Log("EMBER SURFACE CLARITY PASS: actual grade keyword, mobile bypass and world fog sync");return pass;
        }
        public bool VerifySmokePostEffects(){
            if(!game.SmokeMode||!urpCamera||!postVolume||!postProfile||!postBloom||!postTone||!postGrain)return false;
            int prior=QualityChoice;bool oldHdr=HdrRequested;SetQuality(2);SetHdr(true);
            bool high=postVolume.isGlobal&&postVolume.sharedProfile==postProfile&&urpCamera.renderPostProcessing&&
                postBloom.IsActive()&&postBloom.maxIterations.value==(adaptive?2:4)&&
                postBloom.downscale.value==(adaptive?BloomDownscaleMode.Quarter:BloomDownscaleMode.Half)&&
                (!world.allowHDR||postTone.mode.value==TonemappingMode.ACES);
            SetQuality(0);bool low=!urpCamera.renderPostProcessing&&postBloom.intensity.value==0;
            SetHdr(oldHdr);SetQuality(prior);return high&&low;
        }
        public bool VerifySmokeLighting()
        {
            int before=Quality;
            SetQuality(0);
            bool pass=QualitySettings.shadows==ShadowQuality.Disable&&QualitySettings.pixelLightCount>0&&VerifyUniversalBudget();
            SetQuality(1);pass&=VerifyUniversalBudget();
            SetQuality(2);
            pass&=QualitySettings.shadowDistance>0&&QualitySettings.pixelLightCount>=4&&VerifyUniversalBudget();
            pass&=QualitySettings.shadows==(adaptive?ShadowQuality.HardOnly:ShadowQuality.All);
            SetQuality(before);
            return pass;
        }
        public bool VerifySmokeVisualDepth(){
            if(!game.SmokeMode)return false;
            int old=Quality;bool native=NativeResolution;NativeResolution=false;SetQuality(2);Resize(1920,1080,true);
            bool full=Width==1920&&Height==1080;Resize(3200,1440,true);
            bool budget=Height<1080&&(long)Width*Height<=VisualDepthRules.MobilePixels;
            NativeResolution=native;SetQuality(old);Resize(Screen.width,Screen.height,adaptive);
            int shadowKeys=0;foreach(var light in arenaLights)if(light&&light.shadows!=LightShadows.None)shadowKeys++;
            return full&&budget&&shadowKeys==1&&arenaLights.Length>=2;
        }
        public bool VerifyArt(){bool ready=sky&&sky.shader.isSupported&&target&&target.IsCreated();if(!game.SmokeMode||adaptive)return ready&&Width>=1280&&Height>=720;int old=DesktopResolutionMode;SetDesktopResolution(0);Resize(1280,720,false);bool pass=ready&&target&&target.IsCreated()&&Width==1280&&Height==720;Debug.Log("EMBER ART TARGET: "+Width+"x"+Height+" shader="+(sky&&sky.shader.isSupported)+" actual screen="+Screen.width+"x"+Screen.height);SetDesktopResolution(old);return pass;}public static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
        void OnDestroy(){
            RenderPipelineManager.endCameraRendering-=CheckTemporalFrame;
            weatherFx?.Dispose();
            if(phantomMaterial)Destroy(phantomMaterial);if(inkMaterial)Destroy(inkMaterial);
            if(curtain)Destroy(curtain.gameObject);
            if(veilMesh)Destroy(veilMesh);
            if(veil)Destroy(veil);
            if(mist)Destroy(mist);
            if(sky)Destroy(sky);
            if(gradeMaterial)Destroy(gradeMaterial);
            if(world)world.targetTexture=null;
            if(target){target.Release();Destroy(target);}
            if(canvasObject)Destroy(canvasObject);
            if(cinematicAo)cinematicAo.SetActive(previousAo);
            if(runtimeUrp){
                if(urpCamera){urpCamera.renderShadows=previousUrpShadows;urpCamera.renderPostProcessing=previousPostProcessing;urpCamera.antialiasing=previousAntialiasing;urpCamera.antialiasingQuality=previousAaQuality;urpCamera.taaSettings=previousTaaSettings;urpCamera.dithering=previousUrpDithering;urpCamera.allowHDROutput=previousHdrOutput;urpCamera.volumeLayerMask=previousVolumeMask;}
                if(QualitySettings.renderPipeline==runtimeUrp)QualitySettings.renderPipeline=previousQualityPipeline;
                Destroy(runtimeUrp);
            }
            if(postVolume)Destroy(postVolume.gameObject);
            if(postProfile){foreach(var effect in postProfile.components)if(effect)Destroy(effect);Destroy(postProfile);}
            Shader.SetGlobalVector(ContactAtmosphereId,previousContactAtmosphere);
            if(capturedQuality){
                QualitySettings.shadows=previousShadows;QualitySettings.shadowDistance=previousShadowDistance;
                QualitySettings.shadowResolution=previousShadowResolution;QualitySettings.shadowCascades=previousShadowCascades;
                QualitySettings.antiAliasing=previousAntiAliasing;QualitySettings.pixelLightCount=previousPixelLights;
                QualitySettings.anisotropicFiltering=previousAnisotropic;
            }
            if(capturedRenderSettings){
                RenderSettings.ambientMode=previousAmbientMode;RenderSettings.ambientSkyColor=previousAmbientSky;
                RenderSettings.ambientEquatorColor=previousAmbientEquator;RenderSettings.ambientGroundColor=previousAmbientGround;
                RenderSettings.ambientIntensity=previousAmbientIntensity;RenderSettings.reflectionIntensity=previousReflectionIntensity;
                RenderSettings.fog=previousFog;RenderSettings.fogMode=previousFogMode;RenderSettings.fogColor=previousFogColor;
                RenderSettings.fogDensity=previousFogDensity;RenderSettings.skybox=previousSkybox;QualitySettings.streamingMipmapsActive=previousStreaming;QualitySettings.streamingMipmapsMemoryBudget=previousStreamingBudget;
            }
        }
    }
}
