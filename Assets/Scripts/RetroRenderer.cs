using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;

namespace EmberArena
{
    [DefaultExecutionOrder(-100)]
    public sealed class RetroRenderer : MonoBehaviour
    {
        RenderTexture target;Camera world;GameObject canvasObject;
        public void Setup(Camera camera)
        {
            world=camera;world.clearFlags=CameraClearFlags.SolidColor;world.backgroundColor=Color.black;world.allowHDR=false;world.allowMSAA=false;world.nearClipPlane=.07f;world.farClipPlane=85;
            target=new RenderTexture(480,270,16,RenderTextureFormat.ARGB32){name="Retro 480x270",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,antiAliasing=1,useMipMap=false,autoGenerateMips=false};
            target.Create();world.targetTexture=target;
            RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=Color.black;RenderSettings.ambientIntensity=0;RenderSettings.reflectionIntensity=0;RenderSettings.skybox=null;RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Exponential;RenderSettings.fogColor=Color.black;RenderSettings.fogDensity=.052f;
            QualitySettings.shadows=ShadowQuality.Disable;QualitySettings.antiAliasing=0;QualitySettings.pixelLightCount=Application.isMobilePlatform?8:16;
            canvasObject=new GameObject("Retro output",typeof(RectTransform),typeof(Canvas));var c=canvasObject.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=0;
            var black=new GameObject("Letterbox",typeof(RectTransform),typeof(Image));black.transform.SetParent(c.transform,false);Stretch(black.GetComponent<RectTransform>());black.GetComponent<Image>().color=Color.black;black.GetComponent<Image>().raycastTarget=false;
            var image=new GameObject("Point filtered frame",typeof(RectTransform),typeof(RawImage),typeof(AspectRatioFitter));image.transform.SetParent(c.transform,false);Stretch(image.GetComponent<RectTransform>());
            var raw=image.GetComponent<RawImage>();raw.texture=target;raw.raycastTarget=false;var fit=image.GetComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=16f/9f;
        }
        public static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
        void OnDestroy(){if(world)world.targetTexture=null;if(target){target.Release();Destroy(target);}if(canvasObject)Destroy(canvasObject);}
    }
}
