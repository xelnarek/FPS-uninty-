using UnityEngine;
using UnityEngine.UI;
using System;
using static EmberArena.EmberVoices;

namespace EmberArena
{
    // One staged sequence in the live arena. No gameplay spawn, timer, profile or
    // currency mutation while watching; only an independent "seen" flag on exit.
    public sealed class EmberPrologue : MonoBehaviour
    {
        public const string PlayKey="emberarena.introMode";
        public static int PlayMode=>Mathf.Clamp(PlayerPrefs.GetInt(PlayKey,0),0,2);
        Transform iris,irisRing,shards;
        readonly Transform[] limbs=new Transform[8];
        readonly Quaternion[] rest=new Quaternion[8];
        int previousLine=-1,previousShot=-1;
        const string SeenKey = "emberarena.prologue.seen.v1";
        static readonly string[] Lines = {
            "Kiedy zegary w mieście stanęły, pod kamieniem otworzyła się szczelina.",
            "To, co spało pod światem, zaczęło śnić o nas.",
            "Jesteś ostatnim Strażnikiem Iskry.",
            "Każdy kryształ karmi twoją moc.",
            "Każdy upadek zostawia echo.",
            "Nie pozwól, aby Otchłań zgasiła ostatnie światło."
        };
        static readonly float[] Starts = {0, 4.1f, 7.8f, 10.1f, 12.5f, 14.35f};
        static readonly string[] Chapters = {"I / PĘKNIĘCIE", "II / PRZEBUDZENIE", "III / OSTATNIA ISKRA"};
        GameLoopManager game;
        GameObject stage, screen, hud;
        Transform seal, inner, oracle, spark;
        Transform[] fragments;
        CanvasScaler scaler;
        Image blackout, progress;
        RectTransform safe;
        Text caption, chapter;
        public bool Talking=>narrator&&narrator.isPlaying;
        bool HasSpeech=>Talking||SpeechCaption>=0;
        public bool Narrating=>HasSpeech||pendingBoss;
        AudioSource narrator;
        AudioClip introClip;
        readonly AudioClip[] actVoices=new AudioClip[CampaignCatalog.ActCount],bossVoices=new AudioClip[CampaignCatalog.ActCount];
        readonly AudioClip[] modeVoices=new AudioClip[ModeClips.Length];
        int speech=-1,shownModes,voicedBosses,pendingGeneration;
        EnemyBase pendingBoss;
        float captionEnd,pendingUntil;
        public int SpeechCaption=>game.Playing&&Time.unscaledTime<captionEnd?speech:-1;
        public bool VoicesReady{
            get{
                foreach(var clip in modeVoices)if(!clip||clip.length<=0)return false;
                for(int i=0;i<actVoices.Length;i++)
                    if(!actVoices[i]||actVoices[i].length<=0||!bossVoices[i]||bossVoices[i].length<=0)return false;
                return true;
            }
        }
        bool Spoken=>game.Bell.VoiceOn&&!game.SmokeMode&&game.Audio.SfxVolume>0;
        Light sparkLight,oracleLight;
        static readonly Color[] actColors={new Color(1f,.48f,.13f),new Color(.22f,.92f,.85f),new Color(.79f,.42f,1f)};
        readonly AudioClip[] milestoneClips=new AudioClip[4];
        static readonly string[] CueNames={"EmberCueBossWarning","EmberCueMiniBoss","EmberCueBossSlain","EmberCueCheckpoint","EmberCueFinal","EmberCueSynergy","EmberCueEventWarning","EmberCueEventEnd"};
        readonly AudioClip[] cueClips=new AudioClip[CueNames.Length]; readonly AudioClip[] loreClips=new AudioClip[LoreClock.Count];
        public bool CuesReady{get{foreach(var clip in cueClips)if(!clip||clip.length<=0)return false;foreach(var clip in loreClips)if(!clip||clip.length<=0)return false;return true;}}
        bool milestonePlaying,lorePlaying;
        Camera view;
        Action onComplete;
        Vector3 oldPosition;
        Quaternion oldRotation;
        float oldFov, elapsed, duration;
        bool oldHud, oldShowcase, markSeen, oldHand; int campaignAct=-1, shownActs; CursorLockMode oldCursor;bool oldCursorVisible;
        public bool Active {get; private set;}
        readonly Vector3 center = new Vector3(0, 0, 8);
        static Color Gold => new Color(1f, .73f, .30f);
        static Color Ink => new Color(.015f,.012f,.026f,.96f);
        public void Setup(GameLoopManager owner, GameObject gameHud)
        {
            game = owner; hud = gameHud; view=game.Player.View;
            narrator=gameObject.AddComponent<AudioSource>(); narrator.playOnAwake=false;
            narrator.spatialBlend=0; narrator.loop=false; narrator.priority=0;
            introClip=Resources.Load<AudioClip>("EmberPrologue");
            narrator.clip=introClip;
            for(int i=0;i<modeVoices.Length;i++)modeVoices[i]=Resources.Load<AudioClip>(ModeClips[i]);
            for(int i=0;i<actVoices.Length;i++){
                actVoices[i]=Resources.Load<AudioClip>("EmberAct"+(i+1));
                bossVoices[i]=Resources.Load<AudioClip>(BossClips[i]);
            }
            for(int i=0;i<milestoneClips.Length;i++)milestoneClips[i]=Resources.Load<AudioClip>("EmberStage"+(i+1));
            for(int i=0;i<CueNames.Length;i++)cueClips[i]=Resources.Load<AudioClip>(CueNames[i]);
            for(int i=0;i<loreClips.Length;i++)loreClips[i]=Resources.Load<AudioClip>("EmberLore"+i);
        }
        public bool TryPlay(Action completed, bool replay=false)
        {
            if(Active || !game.MainMenu ||
                (!replay && (game.SmokeMode || PlayMode==2 || PlayMode==0 && PlayerPrefs.GetInt(SeenKey,0)!=0))) return false;
            if(!stage) BuildStage();
            if(!screen) BuildScreen();
            StopMilestone();narrator.Stop();narrator.clip=introClip;
            campaignAct=-1;elapsed=0; duration=Mathf.Max(18.4f,narrator.clip?narrator.clip.length+.5f:0);
            onComplete=completed; markSeen=!game.SmokeMode;
            oldPosition=view.transform.localPosition; oldRotation=view.transform.localRotation; oldFov=view.fieldOfView;
            oldHud=hud.activeSelf; oldShowcase=game.Showcase.Visible; oldHand=game.Player.Hand.gameObject.activeSelf;
            hud.SetActive(false); game.Showcase.SetVisible(false);
            stage.SetActive(true); screen.SetActive(true); Active=true;
            narrator.volume=game.Audio.SfxVolume;
            sparkLight.color=actColors[0];sparkLight.intensity=4;oracleLight.intensity=2.4f;
            chapter.color=Gold;
            if(narrator.clip&&Spoken)narrator.Play();
            previousLine=previousShot=-1;
            Frame(0);
            return true;
        }
        // Act cinematics are modal. Resuming an interrupted run never restarts one.
        public bool TryCampaign(CampaignMission mission,bool verify=false)
        {
            int act=mission.Act-1;
            if(Active||!game.Playing||act<0||act>=CampaignCatalog.ActCount||mission.Level!=1||(!verify&&(game.SmokeMode||!ShouldIntroduce(act,CampaignCatalog.ActCount,shownActs,PlayMode))))return false;
            if(!stage)BuildStage();if(!screen)BuildScreen();
            StopMilestone();narrator.Stop();campaignAct=act;elapsed=0;onComplete=null;markSeen=false;
            narrator.clip=actVoices[act];
            duration=ShotDuration(narrator.clip?narrator.clip.length:0);
            narrator.volume=game.Audio.SfxVolume;
            if(!verify&&Spoken&&narrator.clip)narrator.PlayDelayed(LeadIn);
            chapter.text="EMBER ABYSS   ·   "+Titles[act];caption.text=ActLines[act];
            chapter.color=Color.Lerp(Color.white,actColors[act],.58f);
            sparkLight.color=actColors[act];
            oldPosition=view.transform.localPosition;oldRotation=view.transform.localRotation;oldFov=view.fieldOfView;
            oldHud=hud.activeSelf;oldShowcase=game.Showcase.Visible;oldHand=game.Player.Hand.gameObject.activeSelf;
            hud.SetActive(false);game.Showcase.SetVisible(false);game.Player.Hand.gameObject.SetActive(false);
            oldCursor=Cursor.lockState;oldCursorVisible=Cursor.visible;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;stage.SetActive(true);screen.SetActive(true);Active=true;
            if(!verify)shownActs|=1<<act;
            Frame(0);return true;
        }
        void FrameCampaign(float t)
        {
            Layout();float motion=game.Player.ReduceMotion?0:1,u=Mathf.Clamp01(t/duration),b=Mathf.SmoothStep(0,1,u)*motion;
            // Three different camera directions through the actual selected arena.
            float angle=(campaignAct*120-35)*Mathf.Deg2Rad;Vector3 radial=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
            Vector3 tangent=Vector3.Cross(Vector3.up,radial);float drift=Mathf.Sin(u*Mathf.PI)*motion;
            view.transform.position=center+radial*Mathf.Lerp(12f,7f,b)+tangent*drift*1.1f+Vector3.up*Mathf.Lerp(5f,2.7f,b);
            view.transform.rotation=Quaternion.LookRotation(center+Vector3.up*1.8f-view.transform.position);view.fieldOfView=55-b*7;
            seal.localRotation=Quaternion.Euler(0,t*12*motion,0);inner.localRotation=Quaternion.Euler(0,-t*16*motion,0);
            oracle.gameObject.SetActive(campaignAct==2);oracle.localPosition=new Vector3(0,3.8f,0);oracle.rotation=Quaternion.LookRotation(oracle.position-view.transform.position);
            iris.localScale=new Vector3(4,4,4);irisRing.localScale=new Vector3(.86f,1,.86f);
            spark.localPosition=new Vector3(0,1.3f+drift*.25f,0);spark.localRotation=Quaternion.Euler(0,t*24*motion,27);spark.localScale=Vector3.one*(campaignAct==1?3.5f:4.5f);
            shards.localPosition=spark.localPosition;shards.localRotation=Quaternion.LookRotation(view.transform.position-shards.position)*Quaternion.Euler(0,0,t*13*motion);shards.localScale=Vector3.one*(campaignAct==2?2.1f:1.75f);
            for(int i=0;i<fragments.Length;i++){float a=i*Mathf.PI/6+t*.31f*motion;float r=campaignAct==1?3f:2.4f;fragments[i].localPosition=new Vector3(Mathf.Cos(a)*r,1.3f+Mathf.Sin(a*2)*.65f,Mathf.Sin(a)*r);fragments[i].localRotation=Quaternion.Euler(25,a*Mathf.Rad2Deg,20);fragments[i].localScale=Vector3.one*1.6f;}
            sparkLight.intensity=3.2f+1.6f*drift;
            oracleLight.intensity=1.6f+1.8f*drift;
            if(campaignAct==2){
                float open=motion==0?1:Mathf.SmoothStep(0,1,Mathf.Clamp01((u-.35f)*4));
                iris.localScale=new Vector3(4,.25f+3.75f*open,4);
                irisRing.localScale=new Vector3(.86f,1,.08f+.78f*open);
                for(int i=0;i<limbs.Length;i++)limbs[i].localRotation=rest[i]*Quaternion.Euler(Mathf.Sin(t*1.5f+i)*12*motion,0,0);
            }
            progress.rectTransform.anchorMax=new Vector2(Mathf.Lerp(.04f,.96f,u),.030f);blackout.color=new Color(0,0,0,Mathf.Max(1-Mathf.Clamp01(t/.55f),1-Mathf.Clamp01((duration-t)/.55f)));
        }
        public bool VerifyCampaignCinematic(CampaignMission mission,Action capture)
        {
            if(!game.SmokeMode)return false;var p=view.transform.localPosition;var r=view.transform.localRotation;float f=view.fieldOfView;bool h=game.Player.Hand.gameObject.activeSelf,ui=hud.activeSelf;float time=game.GameTime;
            if(!TryCampaign(mission,true)||!Active||hud.activeSelf||game.Player.Hand.gameObject.activeSelf)return false;
            FrameCampaign(3);bool shot=narrator.clip==actVoices[mission.Act-1]&&VoicesReady&&chapter.text.Contains(Titles[mission.Act-1])&&caption.text==ActLines[mission.Act-1]&&view.transform.localPosition!=p;
            if(shot)capture?.Invoke();Finish();Finish();return shot&&!Active&&hud.activeSelf==ui&&game.Player.Hand.gameObject.activeSelf==h&&view.transform.localPosition==p&&view.transform.localRotation==r&&view.fieldOfView==f&&game.GameTime==time;
        }
        // Called once by the stage scheduler for milestones 2 through 5.
        // No queue or forced pause: if a voice is already speaking, leave it uninterrupted.
        public bool PlayMilestone(int stage)
        {
            if(game==null||!Spoken||game.Bell.Speaking||!game.Playing||Active||stage<2||stage>milestoneClips.Length+1||
               (Narrating&&!lorePlaying)||game.Audio.SfxVolume<=0||!milestoneClips[stage-2])return false;
            if(lorePlaying){narrator.Stop();lorePlaying=false;}narrator.clip=milestoneClips[stage-2];narrator.volume=game.Audio.SfxVolume;
            narrator.Play();milestonePlaying=true;return true;
        }
        public bool CanLore=>game!=null&&game.Playing&&!Active&&!Narrating&&!game.Bell.Speaking;
        public void PlayLore(int index){
            if(!CanLore||!Spoken||(uint)index>=loreClips.Length||!loreClips[index])return;
            narrator.clip=loreClips[index];narrator.volume=game.Audio.SfxVolume;narrator.Play();milestonePlaying=lorePlaying=true;
        }
        // Non-modal intros keep the run clock and the seeded encounter sequence intact.
        public void BeginMode(int mode){
            if(!game.Playing||Active||game.SmokeMode||!ShouldIntroduce(mode,modeVoices.Length,shownModes,PlayMode))return;
            shownModes|=1<<mode;
            Speak(mode,modeVoices[mode]);
        }
        bool Speak(int card,AudioClip clip){
            StopMilestone();
            speech=card;captionEnd=Time.unscaledTime+CaptionDuration(clip?clip.length:0);
            if(!Spoken||!clip)return false;
            narrator.clip=clip;narrator.volume=game.Audio.SfxVolume;
            narrator.Play();milestonePlaying=true;return true;
        }
        bool GreetBoss(EnemyBase boss){
            int index=BossIndex(boss.Kind);
            if(index<0||(voicedBosses&(1<<index))!=0)return false;
            if(game.Bell.Speaking||HasSpeech&&!lorePlaying){
                pendingBoss=boss;pendingGeneration=boss.SpawnGeneration;pendingUntil=Time.unscaledTime+7;
                return false;
            }
            voicedBosses|=1<<index;
            return Speak(ModeClips.Length+index,bossVoices[index]);
        }
        public bool PlayCue(int cue){
            if(game==null||!game.Playing||Active||!narrator||(uint)cue>=cueClips.Length)return false;
            if(cue==0&&!game.SmokeMode){
                var boss=game.Pool.ActiveBoss;
                int index=boss?BossIndex(boss.Kind):-1;
                if(index>=0&&(voicedBosses&(1<<index))==0)return GreetBoss(boss);
            }
            if(cue==2){
                pendingBoss=null;
                if(speech>=ModeClips.Length)StopMilestone();
            }
            if(pendingBoss||game.Bell.Speaking||!Spoken||SpeechCaption>=0||(Talking&&!LoreClock.CanInterrupt(lorePlaying,cue))||!cueClips[cue])return false;
            if(lorePlaying){narrator.Stop();lorePlaying=false;}narrator.clip=cueClips[cue];narrator.volume=game.Audio.SfxVolume;narrator.Play();milestonePlaying=true;return true;
        }
        public void ResetNarration(){StopMilestone();voicedBosses=0;}
        // Never allow a gameplay voice to carry into pause, perk choice, death or another menu.
        public void StopMilestone()
        {
            pendingBoss=null;speech=-1;captionEnd=0;
            if(!milestonePlaying)return;
            narrator.Stop();narrator.clip=introClip;milestonePlaying=lorePlaying=false;
        }
        void Update()
        {
            if(!milestonePlaying&&speech<0&&!pendingBoss)return;
            if(!game.Playing){StopMilestone();return;}
            if(Time.unscaledTime>=captionEnd)speech=-1;
            if(pendingBoss){
                if(Time.unscaledTime>pendingUntil||pendingBoss.SpawnGeneration!=pendingGeneration||game.Pool.ActiveBoss!=pendingBoss)pendingBoss=null;
                else if(!game.Bell.Speaking&&!HasSpeech)GreetBoss(pendingBoss);
            }
            if(!milestonePlaying)return;
            if(!Spoken||!narrator.isPlaying){
                narrator.Stop();narrator.clip=introClip;milestonePlaying=lorePlaying=false;
                return;
            }
            narrator.volume=game.Audio.SfxVolume;
        }
        void BuildStage()
        {
            var a=game.Assets;
            stage=new GameObject("Prologue / ritual projection");
            stage.transform.SetParent(game.transform,false);
            stage.transform.localPosition=center;
            seal=a.MeshObject(stage.transform,"Outer sign",a.Ring,a.Verdigris,new Vector3(0,.08f,0)).transform;
            seal.localScale=new Vector3(3.2f,1,3.2f);
            inner=a.MeshObject(stage.transform,"Inner amber seal",a.Ring,a.Amber,new Vector3(0,.15f,0)).transform;
            inner.localScale=new Vector3(1.7f,1,1.7f);
            spark=a.MeshObject(stage.transform,"Last ember",a.Gem,a.Amber,new Vector3(0,1.65f,0)).transform;
            sparkLight=RetroAssets.Glow(spark,new Color(1,.4f,.13f),6,4f);
            oracle=new GameObject("Sleeping presence").transform;
            oracle.SetParent(stage.transform,false);
            oracle.localPosition=new Vector3(0,3.6f,0);
            a.MeshObject(oracle,"Ancient shell",a.OracleShell,a.Obsidian,Vector3.zero).transform.localScale=Vector3.one*2.35f;
            iris=a.MeshObject(oracle,"Eye",a.Gem,a.Violet,new Vector3(0,.32f,-1.7f)).transform;
            irisRing=a.MeshObject(oracle,"Iris",a.IrisRim,a.ProjectileAmber,new Vector3(0,.32f,-1.84f)).transform;
            irisRing.localRotation=Quaternion.Euler(90,0,0);
            shards=new GameObject("Crown of cinders").transform;
            shards.SetParent(stage.transform,false);
            for(int i=0;i<12;i++){
                var rot=Quaternion.AngleAxis(i*30,Vector3.forward);
                var blade=a.MeshObject(shards,"Cinder",a.Dagger,i%3==0?a.ProjectileAmber:a.Verdigris,rot*Vector3.up).transform;
                blade.localRotation=rot;blade.localScale=new Vector3(.42f,i%3==0?1.2f:.66f,.42f);
            }
            oracleLight=RetroAssets.Glow(oracle,new Color(.34f,.13f,.64f),8,2.4f);
            for(int i=0;i<8;i++){
                float angle=i*Mathf.PI/4f;
                var t=a.MeshObject(oracle,"Presence tendril",a.Tendril,a.Metal,new Vector3(Mathf.Cos(angle)*1.45f,-1.7f,Mathf.Sin(angle)*1.4f)).transform;
                t.localRotation=Quaternion.Euler(Mathf.Sin(angle)*23,0,Mathf.Cos(angle)*20);
                t.localScale=Vector3.one*1.6f;limbs[i]=t;rest[i]=t.localRotation;
            }
            fragments=new Transform[12];
            for(int i=0;i<fragments.Length;i++)
                fragments[i]=a.MeshObject(stage.transform,"Ritual fragment",a.Dagger,i%3==0?a.Violet:a.Verdigris,Vector3.zero).transform;
            stage.SetActive(false);
        }
        void BuildScreen()
        {
            screen=new GameObject("Prologue / title and captions",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            var c=screen.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=30;
            scaler=screen.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(960,540);
            safe=new GameObject("Safe area",typeof(RectTransform)).GetComponent<RectTransform>();
            safe.SetParent(screen.transform,false);
            Panel(safe,"Top bar",new Vector2(0,.85f),Vector2.one,Ink);
            Panel(safe,"Bottom caption bar",Vector2.zero,new Vector2(1,.24f),Ink);
            Panel(safe,"Caption rule",new Vector2(.04f,.236f),new Vector2(.96f,.239f),new Color(.44f,.24f,.13f));
            chapter=Label("Chapter",new Vector2(.045f,.885f),new Vector2(.72f,.955f),22,Gold,TextAnchor.MiddleLeft);
            var skip=Panel(safe,"Skip",new Vector2(.75f,.865f),new Vector2(.965f,.98f),new Color(.27f,.10f,.12f,1));
            skip.raycastTarget=true;var button=skip.gameObject.AddComponent<Button>();button.onClick.AddListener(Finish);
            var t=MakeLabel(skip.transform,"POMIŃ  ›",Vector2.zero,Vector2.one,20,Color.white,TextAnchor.MiddleCenter);
            t.fontStyle=FontStyle.Bold;
            caption=Label("Caption",new Vector2(.05f,.035f),new Vector2(.95f,.220f),26,Color.white,TextAnchor.MiddleCenter);
            progress=Panel(safe,"Progress",new Vector2(.04f,.022f),new Vector2(.96f,.030f),Gold);
            // The dark frame masks shot transitions, not input.
            blackout=Panel(screen.transform,"Fade",Vector2.zero,Vector2.one,Color.black);
            blackout.raycastTarget=false;
            // Keep the whole screen modal even where the camera can be seen.
            var blocking=Panel(screen.transform,"Modal raycast",Vector2.zero,Vector2.one,Color.clear);
            blocking.raycastTarget=true;blocking.transform.SetAsFirstSibling();
            screen.SetActive(false);
        }
        Image Panel(Transform parent,string name,Vector2 a,Vector2 b,Color color)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Image));
            go.transform.SetParent(parent,false);var x=go.GetComponent<Image>();x.color=color;x.raycastTarget=false;
            RectTransform r=x.rectTransform;r.anchorMin=a;r.anchorMax=b;r.offsetMin=r.offsetMax=Vector2.zero;return x;
        }
        Text MakeLabel(Transform parent,string value,Vector2 a,Vector2 b,int size,Color color,TextAnchor alignment)
        {
            var go=new GameObject(value,typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);
            var t=go.GetComponent<Text>();t.text=value;t.font=game.Assets.Font;t.fontSize=size;t.alignment=alignment;t.color=color;t.raycastTarget=false;
            t.resizeTextForBestFit=true;t.resizeTextMinSize=14;t.resizeTextMaxSize=size;
            t.rectTransform.anchorMin=a;t.rectTransform.anchorMax=b;t.rectTransform.offsetMin=t.rectTransform.offsetMax=Vector2.zero;
            return t;
        }
        Text Label(string value,Vector2 a,Vector2 b,int size,Color color,TextAnchor alignment)
            => MakeLabel(safe,value,a,b,size,color,alignment);
        void Layout()
        {
            var r=Screen.safeArea;
            safe.anchorMin=new Vector2(r.xMin/Mathf.Max(1,Screen.width),r.yMin/Mathf.Max(1,Screen.height));
            safe.anchorMax=new Vector2(r.xMax/Mathf.Max(1,Screen.width),r.yMax/Mathf.Max(1,Screen.height));
            safe.offsetMin=safe.offsetMax=Vector2.zero;
            scaler.matchWidthOrHeight=Screen.width<Screen.height?0:1;
        }
        public void Tick(float dt)
        {
            if(!Active)return;
            if(Input.GetKeyDown(KeyCode.Escape)){Finish();return;}
            elapsed+=Mathf.Min(.15f,Mathf.Max(0,dt));
            // Follow the recording precisely, including application suspension.
            if(narrator.isPlaying && narrator.time>elapsed+.15f)elapsed=narrator.time;
            if(elapsed>=duration){Finish();return;}
            Frame(elapsed);
        }
        void Frame(float t)
        {
            if(campaignAct>=0){FrameCampaign(t);return;}Layout();int shot=t<7.8f?0:t<14.35f?1:2;
            float u=shot==0?t/7.8f:shot==1?(t-7.8f)/6.55f:(t-14.35f)/Mathf.Max(.1f,duration-14.35f);
            float motion=game.Player.ReduceMotion?0:1;
            float blend=Mathf.SmoothStep(0,1,Mathf.Clamp01(u))*motion;
            Vector3 from=shot==0?new Vector3(-11,7,-10):shot==1?new Vector3(-5,3,-8):new Vector3(6,2.8f,-7);
            Vector3 to=shot==0?new Vector3(-6,4,-9):shot==1?new Vector3(-1,2.6f,-6):new Vector3(2,2,-5.7f);
            float arc=Mathf.Sin(Mathf.Clamp01(u)*Mathf.PI)*motion;
            view.transform.position=center+Vector3.Lerp(from,to,blend)+new Vector3(arc*(shot==1?1.1f:-.72f),arc*.26f,0);
            view.transform.rotation=Quaternion.LookRotation(center+Vector3.up*(shot==1?3.1f:1.55f)-view.transform.position);
            view.fieldOfView=(shot==0?56:shot==1?49:45)-blend*(shot==1?6:3);
            float open=motion==0?1:Mathf.SmoothStep(0,1,Mathf.Clamp01((u-.06f)*4));
            if(shot==1){
                iris.localScale=new Vector3(4,.25f+3.75f*open,4);
                irisRing.localScale=new Vector3(.86f,1,.08f+.78f*open);
                for(int i=0;i<limbs.Length;i++){
                    float a=t*1.65f+i*.91f;
                    limbs[i].localRotation=rest[i]*Quaternion.Euler(Mathf.Sin(a)*16*motion,0,Mathf.Cos(a)*11*motion);
                }
            }
            seal.localRotation=Quaternion.Euler(0,t*11*motion,0);inner.localRotation=Quaternion.Euler(0,-t*18*motion,0);
            oracle.gameObject.SetActive(shot==1);oracle.localRotation=Quaternion.Euler(0,Mathf.Sin(t*.5f)*14*motion,0);
            oracle.localPosition=new Vector3(0,3.7f+Mathf.Sin(t)*.18f*motion,0);
            spark.localPosition=new Vector3(0,1.1f+.24f*Mathf.Sin(t*1.4f)*motion,0);
            spark.localRotation=Quaternion.Euler(0,t*36*motion,27);spark.localScale=Vector3.one*(shot==2?5:3);
            shards.localPosition=shot==1?oracle.localPosition+Vector3.forward*.85f:spark.localPosition;
            shards.localRotation=Quaternion.LookRotation(view.transform.position-shards.position)*Quaternion.Euler(0,0,t*16*motion);
            shards.localScale=Vector3.one*(shot==0?1.4f+arc*.42f:shot==1?2.45f+open*.35f:1.6f-blend*.94f);
            float spread=shot==0?3.2f:shot==1?2.45f:1.5f-blend*1.12f;
            for(int i=0;i<fragments.Length;i++){
                float a=i*Mathf.PI/6+t*.36f*motion;
                fragments[i].localPosition=new Vector3(Mathf.Cos(a)*spread,1.35f+Mathf.Sin(a*2)*.7f,Mathf.Sin(a)*spread);
                fragments[i].localRotation=Quaternion.Euler(25,a*Mathf.Rad2Deg,20);fragments[i].localScale=Vector3.one*(shot==2?1.3f:2);
            }
            int line=0;while(line+1<Starts.Length && t>=Starts[line+1])line++;
            if(line!=previousLine){caption.text=Lines[line];previousLine=line;}
            if(shot!=previousShot){chapter.text="EMBER ABYSS   ·   "+Chapters[shot];previousShot=shot;}
            progress.rectTransform.anchorMax=new Vector2(Mathf.Lerp(.04f,.96f,t/duration),.030f);
            float nearest=Mathf.Min(Mathf.Abs(t-7.8f),Mathf.Abs(t-14.35f));
            float fade=Mathf.Max(1-Mathf.Clamp01(t/.65f),1-Mathf.Clamp01(nearest/.22f),1-Mathf.Clamp01((duration-t)/.55f));
            blackout.color=new Color(0,0,0,fade);
        }
        public void Finish()
        {
            if(!Active)return;
            Active=false;narrator.Stop();narrator.clip=introClip;screen.SetActive(false);stage.SetActive(false);
            view.transform.localPosition=oldPosition;view.transform.localRotation=oldRotation;view.fieldOfView=oldFov;
            hud.SetActive(oldHud);game.Showcase.SetVisible(oldShowcase);game.Player.Hand.gameObject.SetActive(oldHand);if(campaignAct>=0){Cursor.lockState=oldCursor;Cursor.visible=oldCursorVisible;}campaignAct=-1;
            if(markSeen){PlayerPrefs.SetInt(SeenKey,1);PlayerPrefs.Save();}
            var completed=onComplete;onComplete=null;completed?.Invoke();
        }
        // Native smoke: exercise time, shot transition, skip, state and camera restoration.
        public bool VerifySmoke()
        {
            if(!game.SmokeMode)return false;
            var p=view.transform.localPosition;var q=view.transform.localRotation;var f=view.fieldOfView;
            var callbackCount=0;bool visible=hud.activeSelf;
            if(!TryPlay(()=>callbackCount++,true))return false;
            Frame(9);bool second=oracle.gameObject.activeSelf && caption.text==Lines[2] && !hud.activeSelf;
            Frame(16);bool third=!oracle.gameObject.activeSelf && caption.text==Lines[5];
            Finish();Finish();
            return second&&third&&!Active&&callbackCount==1&&hud.activeSelf==visible&&view.transform.localPosition==p&&view.transform.localRotation==q&&view.fieldOfView==f&&narrator.clip&&milestoneClips[0]&&milestoneClips[1]&&milestoneClips[2]&&milestoneClips[3]&&!PlayMilestone(2);
        }
        void OnDestroy(){if(screen)Destroy(screen);if(stage)Destroy(stage);}
    }
}
