using UnityEngine;
using UnityEngine.EventSystems;

namespace EmberArena
{
    public sealed class GameLoopManager:MonoBehaviour
    {
        public ArenaRules Rules {get;private set;}
        public RetroAssets Assets {get;private set;}
        public ProceduralAudio Audio {get;private set;}
        public PlayerController Player {get;private set;}
        public ObjectPool Pool {get;private set;}
        public GameObject Arena {get;private set;}
        public float GameTime {get;private set;}
        public float HomingAccumulator {get;set;}
        public bool Playing=>state==State.Playing;
        enum State { Ready,Playing,Paused,Dead }
        State state;
        SpawnDirector director;ArenaHud hud;float best,slowLeft;
        bool initialized;
        const string BestKey="emberarena.best.v1";
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if(FindFirstObjectByType<GameLoopManager>()!=null)return;
            new GameObject("EMBER Arena Runtime").AddComponent<GameLoopManager>();
        }
        void Awake()
        {
            Time.timeScale=1;state=State.Ready;Rules=new ArenaRules();best=PlayerPrefs.GetFloat(BestKey,0);
            Assets=gameObject.AddComponent<RetroAssets>();Assets.Build();Audio=gameObject.AddComponent<ProceduralAudio>();Audio.Init();
            BuildArena();
            Player=new GameObject("Player").AddComponent<PlayerController>();Player.transform.SetParent(transform,false);Player.Setup(this,Assets);
            var retro=gameObject.AddComponent<RetroRenderer>();retro.Setup(Player.View);
            Pool=gameObject.AddComponent<ObjectPool>();Pool.Setup(this,Assets);director=new SpawnDirector(this);
            if(!FindFirstObjectByType<EventSystem>()){var events=new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));events.transform.SetParent(transform,false);}
            hud=new GameObject("Crisp HUD",typeof(RectTransform)).AddComponent<ArenaHud>();hud.transform.SetParent(transform,false);hud.Setup(this,Assets,Player);
        }
        void Start(){Pool.PrewarmAll();initialized=true;hud.Tick(0,best);}
        void BuildArena()
        {
            Arena=Assets.MeshObject(transform,"Arena floor",Assets.Platform,Assets.Stone,Vector3.zero);Arena.AddComponent<MeshCollider>().sharedMesh=Assets.Platform;
            for(int i=0;i<64;i++){float a=i*2*Mathf.PI/64;var p=new Vector3(Mathf.Cos(a)*23.75f,.025f,Mathf.Sin(a)*23.75f);var mark=Assets.Primitive(transform,PrimitiveType.Cube,"Edge mark",i%8==0?Assets.Amber:Assets.Metal,p,new Vector3(.5f,.04f,.20f));mark.transform.localRotation=Quaternion.Euler(0,-a*Mathf.Rad2Deg+90,0);}
            // Silhouettes outside the platform make distance and edge readable; no gameplay collision.
            for(int i=0;i<16;i++){
                float a=i*Mathf.PI/8f;var pos=new Vector3(Mathf.Cos(a)*28,-3.6f,Mathf.Sin(a)*28);
                var obelisk=Assets.Primitive(transform,PrimitiveType.Cube,"Basalt silhouette",Assets.Metal,pos,new Vector3(.9f,5+(i%3)*1.5f,.9f));
                obelisk.transform.rotation=Quaternion.Euler(0,-a*Mathf.Rad2Deg+45,0);
                if(i%2==0)Assets.MeshObject(transform,"Distant ember",Assets.Gem,Assets.Amber,pos+Vector3.up*(2.7f+(i%3)*.75f));
            }
            // Dim runes form a safe origin marker; no hidden colliders.
            for(int i=0;i<8;i++){float a=i*Mathf.PI/4;Assets.Primitive(transform,PrimitiveType.Cube,"Origin rune",Assets.Metal,new Vector3(Mathf.Cos(a)*2,.01f,Mathf.Sin(a)*2),new Vector3(.35f,.025f,.11f)).transform.rotation=Quaternion.Euler(0,-a*Mathf.Rad2Deg,0);}
        }
        public void ActivateTouch(){if(hud)hud.SetTouch(true);Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
        public void BeginOrRestart()
        {
            if(!initialized)return;
            if(state==State.Dead||state==State.Ready){ResetRun();}
            state=State.Playing;Time.timeScale=1;AudioListener.pause=false;
            if(!Player.TouchMode){Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}else{Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
            hud.ScreenState("","",false);
        }
        public void Restart()
        {
            if(!initialized)return;
            ResetRun();
            #if UNITY_WEBGL
            if(!Player.TouchMode&&Cursor.lockState!=CursorLockMode.Locked){state=State.Ready;hud.ScreenState("Gotowy na kolejną próbę.","GRAJ",true);return;}
#endif
            state=State.Playing;AudioListener.pause=false;hud.ScreenState("","",false);
            if(!Player.TouchMode){Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}
        }
        void ResetRun()
        {
            Time.timeScale=1;AudioListener.pause=false;Pool.ResetAll();Audio.ResetAudio();Rules.Reset();GameTime=0;slowLeft=0;HomingAccumulator=0;Player.ResetPlayer();Player.Weapon.ResetWeapon();director.Reset();hud.Tick(0,best);Physics.SyncTransforms();
        }
        void Update()
        {
            if(!initialized)return;
            if(Input.touchCount>0&&!Player.TouchMode)Player.TouchActivated();
            if(Input.GetKeyDown(KeyCode.R)){Restart();return;}
            if(state!=State.Playing)return;
            if(Input.GetKeyDown(KeyCode.Escape)&&!Player.TouchMode){Pause();return;}
            if(!Player.TouchMode&&Cursor.lockState!=CursorLockMode.Locked){Pause();return;}
            if(slowLeft>0){slowLeft-=Time.unscaledDeltaTime;if(slowLeft<=0)Time.timeScale=1;}
            float dt=ArenaRules.ClampFrame(Time.deltaTime);GameTime+=dt;
            Player.Tick(dt);if(!Playing)return;
            director.Tick(GameTime);Pool.Tick(dt);hud.Tick(GameTime,best);
        }
        public void CollectGem(Vector3 p)
        {
            Audio.Play(Sfx.GemChime,p,.65f,.95f+Rules.Level*.055f);
            if(Rules.Collect()){slowLeft=.24f;Time.timeScale=.26f;Audio.Play(Sfx.LevelUpChord,p,.8f,1,true);Pool.Sparks(p,20);Player.Kick(2.2f);}
        }
        public void Die(string why)
        {
            if(!Playing)return;state=State.Dead;Time.timeScale=0;slowLeft=0;
            AudioListener.pause=false;Pool.StopEnemyAudio();Audio.ResetAudio();Audio.Play(Sfx.PlayerDeath,Player.transform.position,.8f,1,true);
            if(GameTime>best){best=GameTime;PlayerPrefs.SetFloat(BestKey,best);PlayerPrefs.Save();}
            hud.Tick(GameTime,best);hud.ScreenState(why+"  •  [R] kolejna próba","ZAGRAJ PONOWNIE",true);
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        }
        void Pause()
        {
            if(!Playing)return;state=State.Paused;slowLeft=0;Time.timeScale=0;AudioListener.pause=true;
            Player.TouchFire=Player.TouchHoming=false;Player.TouchMove=Player.TouchLook=Vector2.zero;
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;hud.ScreenState("PAUZA — kliknij, aby wrócić.","WZNÓW",true);
        }
        void OnApplicationFocus(bool focus){if(!focus&&initialized)Pause();}
        void OnApplicationPause(bool paused){if(paused&&initialized)Pause();}
        void OnDestroy(){Time.timeScale=1;AudioListener.pause=false;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
    }
}
