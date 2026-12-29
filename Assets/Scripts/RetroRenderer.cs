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
        float heat,ambientBase=1f,fogBase=.022f;
        public void ResetEclipse(){
            heat=0;
            RenderSettings.ambientIntensity=ambientBase;RenderSettings.fogDensity=fogBase;
            if(sky)sky.SetFloat(EclipseId,0);
        }
        public void Eclipse(float dt,float seconds,bool boss,bool overdrive,bool reducedMotion){
            if(!sky)return;
            // Color grading reuses the horizon noise. No per-camera post process.
            float target=Mathf.Min(.48f,seconds/240f)+(boss?.22f:0);
            if(overdrive&&!reducedMotion)target+=.30f;
            if(Mathf.Approximately(heat,target))return;
            heat=Mathf.MoveTowards(heat,target,dt*.65f);
            sky.SetFloat(EclipseId,heat);
            RenderSettings.ambientIntensity=ambientBase*(1f-heat*.18f);
            RenderSettings.fogDensity=fogBase+heat*.006f;
        }
        public void Setup(Camera camera)
        {
            world=camera;adaptive=Application.isMobilePlatform;game=GetComponent<GameLoopManager>();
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
            RenderSettings.ambientIntensity=ambientBase;
            RenderSettings.fogDensity=fogBase;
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
