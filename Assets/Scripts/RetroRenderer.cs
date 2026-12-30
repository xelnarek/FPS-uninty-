using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;

namespace EmberArena
{
    [DefaultExecutionOrder(-100)]
    public sealed class RetroRenderer : MonoBehaviour
    {
        readonly MobileRenderGovernor governor=new MobileRenderGovernor();GameLoopManager game;RenderTexture target;Material sky;Camera world;GameObject canvasObject;RawImage output;AspectRatioFitter fit;int screenW,screenH;bool adaptive;
        ShadowQuality previousShadows;ShadowResolution previousShadowResolution;AnisotropicFiltering previousAnisotropic;
        AmbientMode previousAmbientMode;FogMode previousFogMode;Material previousSkybox;
        Color previousAmbientSky,previousAmbientEquator,previousAmbientGround,previousFogColor;
        float previousShadowDistance,previousAmbientIntensity,previousReflectionIntensity,previousFogDensity;
        int previousShadowCascades,previousAntiAliasing,previousPixelLights;bool previousFog,capturedQuality,capturedRenderSettings;
        public int Width=>target?target.width:0;public int Height=>target?target.height:0;public int Quality {get;private set;}
        public string QualityName=>Quality==0?"NISKA":Quality==1?"ŚREDNIA":"WYSOKA";
        static readonly int EclipseId=Shader.PropertyToID("_Eclipse");
        float heat,ambientBase=1f,fogBase=.022f;Color moodFog=new Color(.014f,.010f,.025f); Light[] arenaLights;float[] arenaIntensities; bool nightContext; public int Darkness{get;private set;}=1;public int ActiveDarkness=>nightContext?Darkness:0; static readonly int AbyssId=Shader.PropertyToID("_Abyss");
        public void ResetEclipse(){
            heat=0;moodFog=new Color(.014f,.010f,.025f);
            ApplyAtmosphere();
        }
        public void SetDarkness(int preset){Darkness=AbyssLightRules.Preset(preset);if(!game.SmokeMode){PlayerPrefs.SetInt("emberarena.darkness",Darkness);PlayerPrefs.Save();}ApplyAtmosphere();}
        public void SetNightContext(bool active){if(nightContext==active)return;nightContext=active;ApplyAtmosphere();}
        void ApplyAtmosphere(bool staticLights=true){
            int mode=ActiveDarkness;float ambient=AbyssLightRules.Ambient(mode);
            if(staticLights){RenderSettings.ambientSkyColor=new Color(.49f,.52f,.63f)*ambient;RenderSettings.ambientEquatorColor=new Color(.30f,.32f,.40f)*ambient;RenderSettings.ambientGroundColor=new Color(.16f,.095f,.075f)*ambient;}
            RenderSettings.ambientIntensity=ambientBase*(1f-heat*.18f);
            RenderSettings.fogColor=mode==0?new Color(.055f,.040f,.071f):moodFog*(mode==2?.70f:1f);
            RenderSettings.fogDensity=mode==0?fogBase+heat*.006f:AbyssLightRules.Density(mode,heat);
            if(sky){sky.SetFloat(EclipseId,heat);sky.SetFloat(AbyssId,mode==0?0:mode==1?.72f:1f);}
            if(staticLights&&arenaLights!=null)for(int i=0;i<arenaLights.Length;i++)if(arenaLights[i]){var l=arenaLights[i];float scale=mode==0?1:l.type==LightType.Directional?(mode==1?.40f:.25f):(mode==1?.24f:.12f);l.intensity=arenaIntensities[i]*scale;}
        }
        public void Eclipse(float dt,float seconds,bool boss,bool overdrive,bool reducedMotion){
            float next=Mathf.Min(.48f,seconds/240f)+(boss?.22f:0);if(overdrive&&!reducedMotion)next+=.30f;
            float updated=Mathf.MoveTowards(heat,next,dt*.65f);
            var activeBoss=game.Pool.ActiveBoss;int mood=AbyssLightRules.Mood(ActiveDarkness,activeBoss&&activeBoss.Enraged,overdrive,reducedMotion);
            Color tint=mood==2?new Color(.038f,.007f,.017f):mood==3?new Color(.007f,.025f,.039f):new Color(.014f,.010f,.025f);
            Color newFog=reducedMotion?tint:Color.Lerp(moodFog,tint,Mathf.Clamp01(dt*1.6f));
            float delta=Mathf.Abs(newFog.r-moodFog.r)+Mathf.Abs(newFog.g-moodFog.g)+Mathf.Abs(newFog.b-moodFog.b);
            if(Mathf.Abs(updated-heat)<.00001f&&delta<.00001f)return;heat=updated;moodFog=newFog;ApplyAtmosphere(false);
        }
        public bool VerifySmokeDarkness(){int saved=Darkness;bool context=nightContext;SetNightContext(true);SetDarkness(0);float old=RenderSettings.fogDensity;SetDarkness(1);float mid=RenderSettings.fogDensity;SetDarkness(2);bool valid=RenderSettings.fogDensity>mid&&mid>old&&sky&&sky.GetFloat(AbyssId)>.9f;SetDarkness(saved);SetNightContext(context);return valid;}
        public void Setup(Camera camera)
        {
            world=camera;adaptive=Application.isMobilePlatform;game=GetComponent<GameLoopManager>();Darkness=game.SmokeMode?1:AbyssLightRules.Preset(PlayerPrefs.GetInt("emberarena.darkness",1));var lights=GetComponentsInChildren<Light>(true);var list=new System.Collections.Generic.List<Light>();foreach(var l in lights)if(l.transform.parent==transform)list.Add(l);arenaLights=list.ToArray();arenaIntensities=new float[arenaLights.Length];for(int i=0;i<arenaLights.Length;i++)arenaIntensities[i]=arenaLights[i].intensity;
            previousShadows=QualitySettings.shadows;previousShadowDistance=QualitySettings.shadowDistance;
            previousShadowResolution=QualitySettings.shadowResolution;previousShadowCascades=QualitySettings.shadowCascades;
            previousAntiAliasing=QualitySettings.antiAliasing;previousPixelLights=QualitySettings.pixelLightCount;
            previousAnisotropic=QualitySettings.anisotropicFiltering;capturedQuality=true;
            previousAmbientMode=RenderSettings.ambientMode;previousAmbientSky=RenderSettings.ambientSkyColor;
            previousAmbientEquator=RenderSettings.ambientEquatorColor;previousAmbientGround=RenderSettings.ambientGroundColor;
            previousAmbientIntensity=RenderSettings.ambientIntensity;previousReflectionIntensity=RenderSettings.reflectionIntensity;
            previousFog=RenderSettings.fog;previousFogMode=RenderSettings.fogMode;previousFogColor=RenderSettings.fogColor;
            previousFogDensity=RenderSettings.fogDensity;previousSkybox=RenderSettings.skybox;capturedRenderSettings=true;
            world.clearFlags=CameraClearFlags.Skybox;world.backgroundColor=new Color(.055f,.040f,.071f);world.allowHDR=false;world.nearClipPlane=.07f;world.farClipPlane=85;

            RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.49f,.52f,.63f);RenderSettings.ambientEquatorColor=new Color(.30f,.32f,.40f);RenderSettings.ambientGroundColor=new Color(.16f,.095f,.075f);RenderSettings.ambientIntensity=1f;RenderSettings.reflectionIntensity=0;var horizon=Resources.Load<Shader>("AbyssHorizon");if(horizon){sky=new Material(horizon);RenderSettings.skybox=sky;}else{RenderSettings.skybox=null;world.clearFlags=CameraClearFlags.SolidColor;}RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Exponential;RenderSettings.fogColor=new Color(.055f,.040f,.071f);RenderSettings.fogDensity=.022f;

            canvasObject=new GameObject("Retro output",typeof(RectTransform),typeof(Canvas));var c=canvasObject.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=0;
            var black=new GameObject("Letterbox",typeof(RectTransform),typeof(Image));black.transform.SetParent(c.transform,false);Stretch(black.GetComponent<RectTransform>());black.GetComponent<Image>().color=Color.black;black.GetComponent<Image>().raycastTarget=false;
            var image=new GameObject("Point filtered frame",typeof(RectTransform),typeof(RawImage),typeof(AspectRatioFitter));image.transform.SetParent(c.transform,false);Stretch(image.GetComponent<RectTransform>());
            output=image.GetComponent<RawImage>();output.raycastTarget=false;fit=image.GetComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=16f/9f;SetQuality(Mathf.Clamp(PlayerPrefs.GetInt("emberarena.render",1),0,2));
        }
        public void SetQuality(int value){
            Quality=Mathf.Clamp(value,0,2);governor.Reset();
            ApplyQuality();
            Resize(Screen.width,Screen.height,adaptive);
        }
        void ApplyQuality()
        {
            // Built-in forward renderer: high preset enables bounded cascaded
            // shadows on desktop and a short hard-shadow budget on mobile.
            QualitySettings.shadows=Quality==0?ShadowQuality.Disable:
                adaptive?(Quality==2?ShadowQuality.HardOnly:ShadowQuality.Disable):
                Quality==1?ShadowQuality.HardOnly:ShadowQuality.All;
            QualitySettings.shadowDistance=adaptive?(Quality==2?14f:0f):Quality==0?0f:Quality==1?22f:38f;
            QualitySettings.shadowResolution=Quality==0?ShadowResolution.Low:
                adaptive?ShadowResolution.Low:Quality==1?ShadowResolution.Medium:ShadowResolution.High;
            QualitySettings.shadowCascades=Quality==2&&!adaptive?2:1;
            QualitySettings.antiAliasing=adaptive?0:Quality==0?0:Quality==1?2:4;
            QualitySettings.pixelLightCount=adaptive?(Quality==0?1:Quality==1?2:4):(Quality==0?4:Quality==1?8:16);
            QualitySettings.anisotropicFiltering=Quality==0?AnisotropicFiltering.Disable:
                Quality==1?AnisotropicFiltering.Enable:AnisotropicFiltering.ForceEnable;
            world.allowMSAA=!adaptive&&Quality>0;
            ambientBase=Quality==0?.90f:Quality==1?1f:1.10f;
            fogBase=Quality==0?.026f:.022f;
            ApplyAtmosphere();
        }
        void Resize(int w,int h,bool adapt){
            int height=adapt?governor.Height(Quality,h):Quality==0?360:Quality==1?720:1080;int width=MobileDisplayRules.RenderWidth(height,w,h,adapt);screenW=w;screenH=h;
            if(target&&target.height==height&&target.width==width)return;
            fit.aspectRatio=(float)width/height;
            world.targetTexture=null;if(target){target.Release();Destroy(target);}
            int antiAliasing=!adapt&&Quality>=2?4:!adapt&&Quality==1?2:1;
            int depth=Quality>=2?24:16;
            target=new RenderTexture(width,height,depth,RenderTextureFormat.ARGB32){name="Ember retro frame",filterMode=Quality==0?FilterMode.Point:FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,antiAliasing=antiAliasing,useMipMap=false,autoGenerateMips=false};target.Create();world.targetTexture=target;output.texture=target;
        }
        void Update(){if(!adaptive)return;bool resize=Screen.width!=screenW||Screen.height!=screenH;if(game&&game.Playing&&!game.SmokeMode&&governor.Sample(Time.unscaledDeltaTime,Quality))resize=true;if(resize)Resize(Screen.width,Screen.height,true);}
        public bool VerifySmokeAspect(){int q=Quality;Quality=1;Resize(2400,1080,true);bool pass=Mathf.Abs(Width-1600)<=2&&Height==720;Debug.Log("EMBER aspect landscape "+Width+"x"+Height);Resize(1080,2400,true);pass&=Mathf.Abs(Width-324)<=2&&Height==720;Debug.Log("EMBER aspect portrait "+Width+"x"+Height);Quality=q;Resize(Screen.width,Screen.height,adaptive);return pass;}
        public bool VerifySmokeLighting()
        {
            int before=Quality;
            SetQuality(0);
            bool pass=QualitySettings.shadows==ShadowQuality.Disable&&QualitySettings.pixelLightCount>0;
            SetQuality(2);
            pass&=QualitySettings.shadowDistance>0&&QualitySettings.pixelLightCount>=4;
            pass&=QualitySettings.shadows==(adaptive?ShadowQuality.HardOnly:ShadowQuality.All);
            SetQuality(before);
            return pass;
        }
        public bool VerifyArt()=>sky&&sky.shader.isSupported&&Width>=1280&&Height>=720;public static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
        void OnDestroy(){
            if(sky)Destroy(sky);
            if(world)world.targetTexture=null;
            if(target){target.Release();Destroy(target);}
            if(canvasObject)Destroy(canvasObject);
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
                RenderSettings.fogDensity=previousFogDensity;RenderSettings.skybox=previousSkybox;
            }
        }
    }
}
