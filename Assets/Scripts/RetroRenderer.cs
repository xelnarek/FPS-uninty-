using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;

namespace EmberArena
{
    [DefaultExecutionOrder(-100)]
    public sealed class RetroRenderer : MonoBehaviour
    {
        RenderTexture target;Camera world;GameObject canvasObject;RawImage output;AspectRatioFitter fit;int screenW,screenH;bool adaptive; public int Width=>target?target.width:0;public int Height=>target?target.height:0;public int Quality {get;private set;}
        public void Setup(Camera camera)
        {
            world=camera;adaptive=Application.isMobilePlatform;world.clearFlags=CameraClearFlags.SolidColor;world.backgroundColor=new Color(.009f,.010f,.023f);world.allowHDR=false;world.allowMSAA=false;world.nearClipPlane=.07f;world.farClipPlane=85;

            RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.24f,.27f,.36f);RenderSettings.ambientIntensity=1f;RenderSettings.reflectionIntensity=0;RenderSettings.skybox=null;RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Exponential;RenderSettings.fogColor=new Color(.018f,.018f,.032f);RenderSettings.fogDensity=.038f;
            QualitySettings.shadows=ShadowQuality.Disable;QualitySettings.antiAliasing=0;QualitySettings.pixelLightCount=adaptive?4:16;
            canvasObject=new GameObject("Retro output",typeof(RectTransform),typeof(Canvas));var c=canvasObject.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=0;
            var black=new GameObject("Letterbox",typeof(RectTransform),typeof(Image));black.transform.SetParent(c.transform,false);Stretch(black.GetComponent<RectTransform>());black.GetComponent<Image>().color=Color.black;black.GetComponent<Image>().raycastTarget=false;
            var image=new GameObject("Point filtered frame",typeof(RectTransform),typeof(RawImage),typeof(AspectRatioFitter));image.transform.SetParent(c.transform,false);Stretch(image.GetComponent<RectTransform>());
            output=image.GetComponent<RawImage>();output.raycastTarget=false;fit=image.GetComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=16f/9f;SetQuality(Mathf.Clamp(PlayerPrefs.GetInt("emberarena.render",adaptive?1:0),0,2));
        }
        public void SetQuality(int value){
            Quality=Mathf.Clamp(value,0,2);Resize(Screen.width,Screen.height,adaptive);
        }
        void Resize(int w,int h,bool adapt){
            int height=Quality==0?270:Quality==1?360:540;int width=MobileDisplayRules.RenderWidth(height,w,h,adapt);screenW=w;screenH=h;
            if(target&&target.height==height&&target.width==width)return;
            fit.aspectRatio=(float)width/height;
            world.targetTexture=null;if(target){target.Release();Destroy(target);}
            target=new RenderTexture(width,height,16,RenderTextureFormat.ARGB32){name="Ember retro frame",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,antiAliasing=1,useMipMap=false,autoGenerateMips=false};target.Create();world.targetTexture=target;output.texture=target;
        }
        void Update(){if(adaptive&&(Screen.width!=screenW||Screen.height!=screenH))Resize(Screen.width,Screen.height,true);}
        public bool VerifySmokeAspect(){int q=Quality;Quality=1;Resize(2400,1080,true);bool pass=Width==800&&Height==360;Resize(1080,2400,true);pass&=Width==162;Quality=q;Resize(Screen.width,Screen.height,adaptive);return pass;}
        public static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
        void OnDestroy(){if(world)world.targetTexture=null;if(target){target.Release();Destroy(target);}if(canvasObject)Destroy(canvasObject);}
    }
}
