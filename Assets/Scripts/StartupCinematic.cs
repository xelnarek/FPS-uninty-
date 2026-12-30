using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace EmberArena
{
    // Local file, independent of the existing narrative prologue and player save.
    public sealed class StartupCinematic : MonoBehaviour
    {
        readonly StartupIntroGate gate=new StartupIntroGate();
        GameLoopManager game;
        GameObject screen,hud;
        VideoPlayer video;
        AudioSource sound;
        RawImage picture;
        RectTransform safe;
        bool oldHud,suspended;
        public bool Active=>gate.Active;
        public bool FrameReady=>Active&&video&&video.isPrepared&&video.frame>0&&picture.texture!=null;
        public void Setup(GameLoopManager owner,GameObject hudObject){game=owner;hud=hudObject;}
        public bool Begin()
        {
            if(!game.MainMenu||!gate.Begin())return false;
            var clip=Resources.Load<VideoClip>("EmberStartup");
            if(!clip){gate.Finish();Debug.LogWarning("EMBER startup film unavailable");return false;}
            oldHud=hud.activeSelf;hud.SetActive(false);
            screen=new GameObject("Startup cinematic",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var canvas=screen.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=95;
            var scaler=screen.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(960,540);scaler.matchWidthOrHeight=1;
            var background=Panel(screen.transform,"Film background",Vector2.zero,Vector2.one,Color.black);background.raycastTarget=true;
            var content=new GameObject("Full film frame",typeof(RectTransform),typeof(RawImage),typeof(AspectRatioFitter));
            content.transform.SetParent(screen.transform,false);
            var fit=content.GetComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio=(float)clip.width/Mathf.Max(1f,(float)clip.height);
            picture=content.GetComponent<RawImage>();picture.raycastTarget=false;picture.color=Color.black;
            safe=new GameObject("Safe controls",typeof(RectTransform)).GetComponent<RectTransform>();safe.SetParent(screen.transform,false);Layout();
            var button=Panel(safe,"Skip startup film",new Vector2(.76f,.88f),new Vector2(.97f,.975f),new Color(.12f,.09f,.13f,.91f));
            button.raycastTarget=true;button.gameObject.AddComponent<Button>().onClick.AddListener(Finish);
            var label=new GameObject("POMIŃ",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
            label.transform.SetParent(button.transform,false);Stretch(label.rectTransform,Vector2.zero,Vector2.one);
            label.font=game.Assets.Font;label.fontSize=23;label.resizeTextForBestFit=true;label.resizeTextMinSize=12;
            label.resizeTextMaxSize=23;label.fontStyle=FontStyle.Bold;label.alignment=TextAnchor.MiddleCenter;
            label.color=new Color(1,.79f,.43f);label.text="POMIŃ  ›";label.raycastTarget=false;
            sound=screen.AddComponent<AudioSource>();sound.playOnAwake=false;sound.spatialBlend=0;sound.priority=0;
            sound.volume=game.SmokeMode?0:game.Audio.SfxVolume;
            video=screen.AddComponent<VideoPlayer>();video.playOnAwake=false;video.isLooping=false;video.clip=clip;
            video.renderMode=VideoRenderMode.APIOnly;video.waitForFirstFrame=true;video.skipOnDrop=true;
            video.audioOutputMode=VideoAudioOutputMode.AudioSource;video.controlledAudioTrackCount=1;
            if(clip.audioTrackCount>0){video.EnableAudioTrack(0,true);video.SetTargetAudioSource(0,sound);}
            video.prepareCompleted+=Prepared;video.loopPointReached+=Ended;video.errorReceived+=Failed;
            video.Prepare();
            return Active;
        }
        static void Stretch(RectTransform r,Vector2 a,Vector2 b){r.anchorMin=a;r.anchorMax=b;r.offsetMin=r.offsetMax=Vector2.zero;}
        static Image Panel(Transform parent,string name,Vector2 a,Vector2 b,Color color){
            var i=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            i.transform.SetParent(parent,false);Stretch(i.rectTransform,a,b);i.color=color;return i;
        }
        void Layout(){
            var r=Screen.safeArea;float w=Mathf.Max(1,Screen.width),h=Mathf.Max(1,Screen.height);
            Stretch(safe,new Vector2(r.xMin/w,r.yMin/h),new Vector2(r.xMax/w,r.yMax/h));
        }
        void Prepared(VideoPlayer v){if(Active&&!suspended)v.Play();}
        void Ended(VideoPlayer v){Finish();}
        void Failed(VideoPlayer v,string reason){Debug.LogWarning("EMBER startup video decoder fallback: "+reason);Finish();}
        public void Tick(float dt){
            if(!Active)return;
            if(Input.GetKeyDown(KeyCode.Escape)){Finish();return;}
            if(suspended)return;
            Layout();
            if(video&&video.texture){picture.texture=video.texture;picture.color=Color.white;}
            if(gate.Tick(dt,video&&video.isPrepared))Close();
        }
        void OnApplicationPause(bool paused){
            suspended=paused;
            if(!Active||!video)return;
            if(paused)video.Pause();else if(video.isPrepared)video.Play();
        }
        public void Finish(){if(gate.Finish())Close();}
        void Close(){
            if(!screen)return;
            if(video){video.prepareCompleted-=Prepared;video.loopPointReached-=Ended;video.errorReceived-=Failed;video.Stop();}
            if(sound)sound.Stop();
            screen.SetActive(false);Destroy(screen);screen=null;video=null;picture=null;sound=null;
            hud.SetActive(oldHud);
        }
        void OnDestroy(){if(screen){if(video){video.prepareCompleted-=Prepared;video.loopPointReached-=Ended;video.errorReceived-=Failed;video.Stop();}Destroy(screen);}}
    }
}
