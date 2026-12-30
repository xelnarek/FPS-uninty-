using UnityEngine;
using UnityEngine.UI;

namespace EmberArena
{
    // Local file, independent of the existing narrative prologue and player save.
    public sealed class StartupCinematic : MonoBehaviour
    {
        readonly StartupIntroGate gate=new StartupIntroGate();
        GameLoopManager game;
        GameObject screen,hud;
        readonly TextAsset[] assets=new TextAsset[StartupFramePack.PackCount];
        readonly StartupFramePack[] packs=new StartupFramePack[StartupFramePack.PackCount];
        Texture2D texture;
        AudioClip clip;
        float elapsed,startedAt;
        int displayed=-1;
        AudioSource sound;
        RawImage picture;
        RectTransform safe;
        bool oldHud,suspended;
        public bool Active=>gate.Active;
        public bool FrameReady=>Active&&displayed>=24&&texture&&clip&&clip.length>=9.9f&&picture.texture==texture;
        public void Setup(GameLoopManager owner,GameObject hudObject){game=owner;hud=hudObject;}
        public bool Begin()
        {
            if(!game.MainMenu||!gate.Begin())return false;oldHud=hud.activeSelf;startedAt=Time.realtimeSinceStartup;try{
            clip=Resources.Load<AudioClip>("EmberStartupSound");
            for(int i=0;i<packs.Length;i++){
                assets[i]=Resources.Load<TextAsset>("EmberStartupFrames"+i);
                if(!assets[i]||!StartupFramePack.TryRead(assets[i].bytes,StartupFramePack.FramesPerPack,out packs[i])){
                    gate.Finish();ReleaseMedia();Debug.LogWarning("EMBER startup frame pack unavailable "+i);return false;
                }
            }
            oldHud=hud.activeSelf;hud.SetActive(false);
            screen=new GameObject("Startup cinematic",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var canvas=screen.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=95;
            var scaler=screen.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(960,540);scaler.matchWidthOrHeight=1;
            var background=Panel(screen.transform,"Film background",Vector2.zero,Vector2.one,Color.black);background.raycastTarget=true;
            var content=new GameObject("Full film frame",typeof(RectTransform),typeof(RawImage),typeof(AspectRatioFitter));
            content.transform.SetParent(screen.transform,false);
            var fit=content.GetComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio=720f/1280f;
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
            texture=new Texture2D(2,2,TextureFormat.RGB24,false);texture.name="Ember cinematic frame";texture.filterMode=FilterMode.Bilinear;
            elapsed=0;displayed=-1;
            if(!ShowFrame(0)){Finish();return false;}
            sound.clip=clip;if(clip)sound.Play();
            return Active;}catch(System.Exception ex){Debug.LogWarning("EMBER startup skipped: "+ex.Message);Finish();return false;}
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
        bool ShowFrame(int index){
            if(index==displayed)return true;
            var encoded=packs[index/StartupFramePack.FramesPerPack].Frame(index%StartupFramePack.FramesPerPack);
            if(encoded==null||!texture.LoadImage(encoded,false))return false;
            displayed=index;picture.texture=texture;picture.color=Color.white;return true;
        }
        public void Tick(float dt){
            if(!Active)return;
            if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Space)||Time.realtimeSinceStartup-startedAt>=12f){Finish();return;}
            if(suspended)return;
            Layout();
            elapsed+=Mathf.Max(0,dt);
            if(sound&&sound.isPlaying&&sound.time>elapsed+.08f)elapsed=sound.time;
            if(elapsed>=10.026f){Finish();return;}
            if(!ShowFrame(StartupFramePack.FrameAt(elapsed))){Debug.LogWarning("EMBER startup frame decode failed");Finish();return;}
            if(gate.Tick(dt,true))Close();
        }
        void OnApplicationPause(bool paused){
            suspended=paused;
            if(!Active||!sound||!sound.clip)return;
            if(paused)sound.Pause();else sound.UnPause();
        }
        void ReleaseMedia(){
            for(int i=0;i<assets.Length;i++){
                packs[i]=null;
                if(assets[i])Resources.UnloadAsset(assets[i]);
                assets[i]=null;
            }
            if(clip){Resources.UnloadAsset(clip);clip=null;}
            if(texture){Destroy(texture);texture=null;}
        }
        public void Finish(){if(gate.Finish())Close();}
        void Close(){
            if(hud)hud.SetActive(oldHud);if(!screen){ReleaseMedia();return;}
            if(sound){sound.Stop();sound.clip=null;}
            screen.SetActive(false);Destroy(screen);screen=null;picture=null;sound=null;
            ReleaseMedia();Debug.Log("EMBER startup finished; menu restored");
        }
        void OnDestroy(){if(screen){if(sound){sound.Stop();sound.clip=null;}Destroy(screen);}ReleaseMedia();}
    }
}
