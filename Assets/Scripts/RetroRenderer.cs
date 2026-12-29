using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;

namespace EmberArena
{
    [DefaultExecutionOrder(-100)]
    public sealed class RetroRenderer : MonoBehaviour
    {
        RenderTexture target;Material sky;Camera world;GameObject canvasObject;RawImage output;AspectRatioFitter fit;int screenW,screenH;bool adaptive; public int Width=>target?target.width:0;public int Height=>target?target.height:0;public int Quality {get;private set;}
        static readonly int EclipseId=Shader.PropertyToID("_Eclipse");
        float heat;
        public void ResetEclipse(){
            heat=0;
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
        }
        public void Setup(Camera camera)
        {
            world=camera;adaptive=Application.isMobilePlatform;world.clearFlags=CameraClearFlags.Skybox;world.backgroundColor=new Color(.055f,.040f,.071f);world.allowHDR=false;world.allowMSAA=!adaptive;world.nearClipPlane=.07f;world.farClipPlane=85;

            RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.49f,.52f,.63f);RenderSettings.ambientEquatorColor=new Color(.30f,.32f,.40f);RenderSettings.ambientGroundColor=new Color(.16f,.095f,.075f);RenderSettings.ambientIntensity=1f;RenderSettings.reflectionIntensity=0;var horizon=Resources.Load<Shader>("AbyssHorizon");if(horizon){sky=new Material(horizon);RenderSettings.skybox=sky;}else{RenderSettings.skybox=null;world.clearFlags=CameraClearFlags.SolidColor;}RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Exponential;RenderSettings.fogColor=new Color(.055f,.040f,.071f);RenderSettings.fogDensity=.022f;
            QualitySettings.shadows=adaptive?ShadowQuality.Disable:ShadowQuality.All;QualitySettings.shadowDistance=29;QualitySettings.shadowResolution=ShadowResolution.Medium;QualitySettings.shadowCascades=2;QualitySettings.antiAliasing=adaptive?0:2;QualitySettings.pixelLightCount=adaptive?4:16;QualitySettings.anisotropicFiltering=AnisotropicFiltering.Enable;
            canvasObject=new GameObject("Retro output",typeof(RectTransform),typeof(Canvas));var c=canvasObject.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=0;
            var black=new GameObject("Letterbox",typeof(RectTransform),typeof(Image));black.transform.SetParent(c.transform,false);Stretch(black.GetComponent<RectTransform>());black.GetComponent<Image>().color=Color.black;black.GetComponent<Image>().raycastTarget=false;
            var image=new GameObject("Point filtered frame",typeof(RectTransform),typeof(RawImage),typeof(AspectRatioFitter));image.transform.SetParent(c.transform,false);Stretch(image.GetComponent<RectTransform>());
            output=image.GetComponent<RawImage>();output.raycastTarget=false;fit=image.GetComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=16f/9f;SetQuality(Mathf.Clamp(PlayerPrefs.GetInt("emberarena.render",1),0,2));
        }
        public void SetQuality(int value){
            Quality=Mathf.Clamp(value,0,2);Resize(Screen.width,Screen.height,adaptive);
        }
        void Resize(int w,int h,bool adapt){
            int height=Quality==0?360:Quality==1?(adapt?540:720):(adapt?720:1080);int width=MobileDisplayRules.RenderWidth(height,w,h,adapt);screenW=w;screenH=h;
            if(target&&target.height==height&&target.width==width)return;
            fit.aspectRatio=(float)width/height;
            world.targetTexture=null;if(target){target.Release();Destroy(target);}
            target=new RenderTexture(width,height,16,RenderTextureFormat.ARGB32){name="Ember retro frame",filterMode=Quality==0?FilterMode.Point:FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp,antiAliasing=(!adapt&&Quality>0)?2:1,useMipMap=false,autoGenerateMips=false};target.Create();world.targetTexture=target;output.texture=target;
        }
        void Update(){if(adaptive&&(Screen.width!=screenW||Screen.height!=screenH))Resize(Screen.width,Screen.height,true);}
        public bool VerifySmokeAspect(){int q=Quality;Quality=1;Resize(2400,1080,true);bool pass=Mathf.Abs(Width-1200)<=2&&Height==540;Debug.Log("EMBER aspect landscape "+Width+"x"+Height);Resize(1080,2400,true);pass&=Mathf.Abs(Width-243)<=2&&Height==540;Debug.Log("EMBER aspect portrait "+Width+"x"+Height);Quality=q;Resize(Screen.width,Screen.height,adaptive);return pass;}
        public bool VerifyArt()=>sky&&sky.shader.isSupported&&Width>=1280&&Height>=720;public static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
        void OnDestroy(){if(sky)Destroy(sky);if(world)world.targetTexture=null;if(target){target.Release();Destroy(target);}if(canvasObject)Destroy(canvasObject);}
    }
}
