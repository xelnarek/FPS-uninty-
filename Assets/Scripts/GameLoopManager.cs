using UnityEngine;
using System;
using System.Collections;
using System.IO;
using UnityEngine.EventSystems;

namespace EmberArena
{
    public sealed class GameLoopManager:MonoBehaviour
    {
        public ArenaRules Rules {get;private set;}
        const string ProfileKey="emberarena.echo.v1";
        public EmberProfile Profile{get;private set;}=new EmberProfile();
        public readonly RunRewards Rewards=new RunRewards();
        public readonly RunDiagnostics Diagnostics=new RunDiagnostics();
        int diagnosticCap,diagnosticWidth,diagnosticHeight,diagnosticPicks=-1,diagnosticLevel=-1;
        public int DiagnosticCap=>diagnosticCap;
        public readonly ClassPower Ultimate=new ClassPower();public readonly CombatBellRules CombatBell=new CombatBellRules();public readonly SkullAttackTokenManager SkullAttackTokens=new SkullAttackTokenManager();public readonly LibraryClock ArchiveClock=new LibraryClock();bool archiveInMap;
        public readonly SanityClock Sanity=new SanityClock();
        public readonly RunVitality Vitality=new RunVitality();public readonly ExpeditionFlow Expedition=new ExpeditionFlow();
        public CampaignSession Campaign{get;private set;}public int SelectedCampaignMission{get;private set;}int campaignGems,campaignBells,campaignDamage;EnemyKind? campaignBoss;bool portalsShown,portalArmed;public int ResultStage=>Campaign!=null?Campaign.Mission.Index+1:Expedition.Enabled?Expedition.Act+(Expedition.Phase==ExpeditionPhase.Complete?1:0):Stages.Stage; public readonly ArenaStages Stages=new ArenaStages(); public readonly RunCheckpoints Checkpoints=new RunCheckpoints(); public readonly RunContracts Contracts=new RunContracts(); public readonly LoreClock Lore=new LoreClock(0); public GameObject GuardRing{get;private set;} public OpenArenaPresentation Presentation{get;private set;}
        readonly FixedSimulationClock campaignClock=new FixedSimulationClock();bool pendingCampaignUltimate,pendingCampaignBell;
        public readonly ArenaEventClock ArenaEvents=new ArenaEventClock(0);
        public readonly AbyssWeatherClock Weather=new AbyssWeatherClock(0);
        public int RequestedMobileFrameRate=>hud?hud.RequestedMobileFrameRate:60;
        public float FireRate=>Relics.FireRate*ArenaEvents.FireRate;
        public bool AtRest=>MainMenu||state==State.Dead;
        public int SelectedMode{get;private set;} public int SelectedDifficulty{get;private set;}
        public int RunHero{get;private set;} public int RunMode{get;private set;} public int RunDifficulty{get;private set;} public int RunDay{get;private set;}
        public int SelectedDay=>RunOptions.Day(DateTime.UtcNow);
        public bool SetRunOptions(int mode,int difficulty){if(!AtRest)return false;SelectedMode=RunOptions.ClampMode(mode);SelectedDifficulty=SelectedMode==RunOptions.Campaign?0:RunOptions.Clamp(difficulty);if(SelectedMode==RunOptions.Campaign){Profile.RepairCampaign();SelectCampaignMission(Math.Min(CampaignCatalog.Count-1,Profile.campaign.Completed));}return true;}
        public bool SelectCampaignMission(int id){if(!AtRest||SelectedMode!=RunOptions.Campaign||!Profile.campaign.Unlocked(id))return false;SelectedCampaignMission=id;return true;}
        public bool BuyHero(int hero){if(!AtRest||!Profile.BuyHero(hero))return false;SaveProfile();return true;}
        public bool BuyHeroMastery(int hero){if(!AtRest||!Profile.BuyHeroMastery(hero))return false;SaveProfile();return true;}
        public bool EquipHero(int hero){if(!AtRest||!Profile.EquipHero(hero))return false;SaveProfile();return true;}
        public float CurrentRecord{get{if(Campaign!=null)return Profile.campaign.BestMillisAt(Campaign.Mission.Index)/1000f;if(RunMode==0&&RunDifficulty==0&&RunHero==0)return best;float value=0;if(Profile.variantRuns!=null)foreach(var row in Profile.variantRuns)if(row!=null&&row.Valid&&row.mode==RunMode&&row.difficulty==RunDifficulty&&row.hero==RunHero&&(RunMode!=RunOptions.Daily||row.day==RunDay))value=Math.Max(value,row.seconds);return value;}}
        void LoadProfile(){
            string raw=PlayerPrefs.GetString(ProfileKey,"");
            if(raw.Length==0)return;
            try{
                var saved=JsonUtility.FromJson<EmberProfile>(raw);
                if(saved!=null&&saved.version==1){saved.Repair();Profile=saved;}
            }catch(ArgumentException){Debug.LogWarning("Ember Abyss: nieczytelny zapis rozwoju.");}
        }
        void SaveProfile(){
            if(SmokeMode)return;
            PlayerPrefs.SetString(ProfileKey,JsonUtility.ToJson(Profile));PlayerPrefs.Save();
        }
        const string RollbackKey="emberarena.echo.rollback.v1";
        string smokeRollback;
        public string PreviousEcho=>SmokeMode?smokeRollback:PlayerPrefs.GetString(RollbackKey,"");
        public string ExportEcho(){
            if(!AtRest)return null;
            var archive=new EchoArchive{format=1,profile=Profile,best=best,classic=classicBest};
            return archive.Valid()?EchoTransfer.Pack(JsonUtility.ToJson(archive)):null;
        }
        public bool PreviewEcho(string code,out EchoArchive archive){
            archive=null;
            if(!AtRest||!EchoTransfer.TryUnpack(code,out var json))return false;
            try{
                var candidate=JsonUtility.FromJson<EchoArchive>(json);
                if(candidate==null||!candidate.Valid())return false;
                candidate.profile.Repair();
                archive=candidate;return true;
            }catch(ArgumentException){return false;}
        }
        public bool RestoreEcho(EchoArchive candidate){
            if(!AtRest||candidate==null||!candidate.Valid())return false;
            string rollback=ExportEcho();
            if(string.IsNullOrEmpty(rollback))return false;
            // Keep the exact previous snapshot, including the separately saved time records.
            if(SmokeMode)smokeRollback=rollback;
            else{
                PlayerPrefs.SetString(RollbackKey,rollback);
                PlayerPrefs.SetString(ProfileKey,JsonUtility.ToJson(candidate.profile));
                PlayerPrefs.SetFloat(BestKey,candidate.best);
                PlayerPrefs.SetFloat(ClassicBestKey,candidate.classic);
                PlayerPrefs.Save();
            }
            Profile=candidate.profile;best=candidate.best;classicBest=candidate.classic;return true;
        }
        public bool SpendEcho(int index){
            if(!AtRest||!Profile.Spend(index))return false;
            SaveProfile();return true;
        }
        public bool SelectTitle(int index){if(!AtRest||!Profile.EquipTitle(index))return false;SaveProfile();return true;}
        public bool SelectSigil(int id){
            if(!AtRest||!Profile.SelectSigil(id))return false;
            SaveProfile();return true;
        }
        public void Redraw(){
            if(state!=State.PerkChoice)return;if(hud.PactMode){hud.ShowPerks();return;}if(!Relics.Reroll(PerkRandom))return;
            Audio.Play(Sfx.GemChime,Player.transform.position,.45f,.85f,true);
            hud.ShowPerks();
        }
        public bool SelectCore(int id){
            if(!AtRest||!Profile.SelectCore(id))return false;
            SaveProfile();return true;
        }
        public bool BuyShop(int index){if(!AtRest||!Profile.Buy(index))return false;SaveProfile();return true;}
        public void ResetEchoes(){if(AtRest){Profile.Respec();SaveProfile();}}
        public readonly RiftStep Dash=new RiftStep();
        public RelicRules Relics {get;private set;}
        public RunScore Score{get;private set;}
        public RelicField Powerups {get;private set;}
        public RetroAssets Assets {get;private set;}
        public ProceduralAudio Audio {get;private set;}
        public PlayerController Player {get;private set;}
        public ObjectPool Pool {get;private set;}
        public WeaponDropSystem WeaponDrops {get;private set;}
        public RetroRenderer Renderer {get;private set;}
        AbyssWatchers watchers;
        public BellHunt Bell {get;private set;}
        LivingArchitecture livingArchitecture;
        public GameObject Arena {get;private set;}
        public float GameTime {get;private set;}
        public float BestTime=>Mathf.Max(best,classicBest); public float ClassicBest=>classicBest;public int WaveNumber=>director!=null?director.WaveNumber:1;
        public float HomingAccumulator {get;set;} public int RankedScore=>RunRanking.Score(GameTime,WaveNumber,Score.Kills,Score.PeakCombo,Rewards.Bosses,Rules.Level);
        public bool Playing=>state==State.Playing&&(!Prologue||!Prologue.Active);
        public bool MainMenu=>state==State.Ready;public bool Paused=>state==State.Paused;
        public MenuShowcase Showcase {get;private set;}
        public EmberPrologue Prologue {get;private set;}
        StartupCinematic startup;
        public bool SmokeMode {get;private set;}
        public ArenaRandom Random {get;private set;} public ArenaRandom PerkRandom {get;private set;}
        int NewRunSeed()=>SmokeMode?0x454D4245:unchecked(System.Environment.TickCount^(int)DateTime.UtcNow.Ticks);
        enum State { Ready,Playing,Paused,Dead,PerkChoice }
        State state;
        public int BossCountdown(out EnemyKind kind)=>director.BossCountdown(out kind);
        SpawnDirector director;ArenaHud hud;float best,classicBest,slowLeft;
        public int HordeLimit=>director!=null?director.Cap(GameTime):WaveBudget.Cap(GameTime);
        public int NormalHordeLimit=>director!=null?director.NormalCap(GameTime):WaveBudget.Cap(GameTime);
        bool initialized;
        const string BestKey="emberarena.best.vitality.v1";
        const string ClassicBestKey="emberarena.best.v1";
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if(FindAnyObjectByType<GameLoopManager>()!=null)return;
            new GameObject("EMBER Arena Runtime").AddComponent<GameLoopManager>();
        }
        void Awake()
        {
            Time.timeScale=1;state=State.Ready;Application.targetFrameRate=Application.isMobilePlatform?60:120;Rules=new ArenaRules();Relics=new RelicRules();Score=new RunScore();best=PlayerPrefs.GetFloat(BestKey,0);classicBest=PlayerPrefs.GetFloat(ClassicBestKey,0);
            var launch=System.Environment.GetCommandLineArgs();SmokeMode=Array.IndexOf(launch,"-arena-smoke")>=0||Array.IndexOf(launch,"-arena-benchmark")>=0;
            Random=new ArenaRandom(NewRunSeed());PerkRandom=new ArenaRandom(Random.Seed^0x636F7273);ArenaEvents.Reset(Random.Seed^0x426C6F6F);
            if(!SmokeMode)LoadProfile();
            Assets=gameObject.AddComponent<RetroAssets>();Assets.Build();Audio=gameObject.AddComponent<ProceduralAudio>();Audio.Init();
            BuildArena();
            Player=new GameObject("Player").AddComponent<PlayerController>();Player.transform.SetParent(transform,false);Player.Setup(this,Assets);
            Renderer=gameObject.AddComponent<RetroRenderer>();Renderer.Setup(Player.View);Showcase=new MenuShowcase(this,Assets);watchers=gameObject.AddComponent<AbyssWatchers>();watchers.Setup(this,Assets);livingArchitecture=gameObject.AddComponent<LivingArchitecture>();livingArchitecture.Setup(this,Assets);Presentation=gameObject.AddComponent<OpenArenaPresentation>();Presentation.Setup(this,Assets);
            Pool=gameObject.AddComponent<ObjectPool>();Pool.Setup(this,Assets);WeaponDrops=gameObject.AddComponent<WeaponDropSystem>();WeaponDrops.Setup(this,Assets);director=new SpawnDirector(this);Powerups=new RelicField(this,Assets);Bell=new BellHunt(this);
            if(!FindAnyObjectByType<EventSystem>()){var events=new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));events.transform.SetParent(transform,false);}
            hud=new GameObject("Crisp HUD",typeof(RectTransform)).AddComponent<ArenaHud>();hud.transform.SetParent(transform,false);hud.Setup(this,Assets,Player);
            Prologue=gameObject.AddComponent<EmberPrologue>();Prologue.Setup(this,hud.gameObject);
            startup=gameObject.AddComponent<StartupCinematic>();startup.Setup(this,hud.gameObject);
        }
        void Start(){
            Pool.PrewarmAll();initialized=true;Showcase.SetVisible(true);Showcase.Tick(0);Player.Hand.gameObject.SetActive(false);hud.Tick(0,best);Debug.Log("EMBER READY: arena + pools + HUD");
            var arguments=System.Environment.GetCommandLineArgs();int flag=Array.IndexOf(arguments,"-arena-smoke");
            if(flag>=0&&flag+1<arguments.Length){SmokeMode=true;Application.runInBackground=true;StartCoroutine(Smoke(arguments[flag+1]));}
            else {int benchmark=Array.IndexOf(arguments,"-arena-benchmark");if(benchmark>=0&&benchmark+1<arguments.Length){benchmarkActive=true;Application.runInBackground=true;int countFlag=Array.IndexOf(arguments,"-arena-benchmark-count");int requested=countFlag>=0&&countFlag+1<arguments.Length&&int.TryParse(arguments[countFlag+1],out var n)?n:22;StartCoroutine(RenderBenchmark(arguments[benchmark+1],RenderBenchmarkRules.StressCount(requested)));}else if(Array.IndexOf(arguments,"-skip-startup")<0)startup.Begin();}
        }
        // Gameplay clamps each frame to 50 ms. Slow software GPUs can take several
        // real seconds to advance a one-second spawn or cooldown.
        IEnumerator PlayFor(float seconds){
            float until=GameTime+seconds,watchdog=Time.realtimeSinceStartup+15;
            while(Playing&&GameTime<until&&Time.realtimeSinceStartup<watchdog)yield return null;
            if(GameTime<until){
                Debug.LogError("EMBER SMOKE FAIL: simulation stalled at "+GameTime+" before "+until+" state="+state);
                Application.Quit(130);
            }
        }
        bool benchmarkActive;
        [Serializable] sealed class RenderBenchRow {public string preset;public int width,height,frames,gpuSamples,enemyCount,renderedFrames;public double meanMs,p95Ms,p99Ms,meanFps,gpuMeanMs;}
        [Serializable] sealed class RenderBenchReport {public string version,gpu,graphicsApi;public int vramMB,displayWidth,displayHeight,benchmarkCap=240;public string scope="Explicit camera render and one-pixel GPU readback / 22 armed pooled enemies / render-only, serialized GPU completion; not whole-game or mobile FPS";public RenderBenchRow[] rows;}
        // Exercise the real director and pooled spawn path across deterministic run seconds,
        // without waiting seven minutes or advancing game time in the player's save. No test-only spawns.
        bool VerifySmokeHordePressure(){
            if(!SmokeMode||!Playing||RunMode!=RunOptions.Survival)return false;
            float prior=GameTime;int opening=0,mid=0,late=0,abyss=0,peakQueue=0;bool valid=true;
            var kinds=new System.Collections.Generic.HashSet<EnemyKind>();
            Pool.ResetAll();director.Reset();Player.ResetPlayer();Physics.SyncTransforms();
            try{
                for(int step=0;step<=2600;step++){
                    GameTime=step*.25f;int before=Pool.ActiveEnemies;director.Tick(GameTime);int active=Pool.ActiveEnemies;
                    peakQueue=Math.Max(peakQueue,director.PendingCount);
                    if(active-before>1||active>HordeLimit||director.PendingCount>HordePressureRules.QueueMax){valid=false;break;}
                    if(GameTime<15)opening=Math.Max(opening,active);
                    if(GameTime>=45&&GameTime<90)mid=Math.Max(mid,active);
                    if(GameTime>=150&&GameTime<240)late=Math.Max(late,active);
                    if(GameTime>=420)abyss=Math.Max(abyss,active);
                    for(int i=before;i<active;i++){
                        var enemy=Pool.EnemyForTacticalMap(i);if(!enemy){valid=false;break;}
                        var delta=enemy.transform.position-Player.transform.position;delta.y=0;
                        if(!(delta.sqrMagnitude>=143.9f)){valid=false;break;}
                        kinds.Add(enemy.Kind);
                    }
                    if(!valid)break;
                }
                bool mobile=Application.isMobilePlatform;
                valid&=opening>=4&&opening<=6&&mid>= (mobile?10:14)&&late>= (mobile?21:30)&&abyss>= (mobile?29:45)&&kinds.Count>=9;
                Debug.Log("EMBER HORDE "+(valid?"PASS":"FAIL")+": real seeded director releases opening="+opening+" mid="+mid+" late="+late+" abyss="+abyss+" kinds="+kinds.Count+" backlog="+peakQueue);
                return valid;
            }finally{GameTime=prior;Pool.ResetAll();director.Reset();}
        }        IEnumerator RenderBenchmark(string directory,int expected){
            Directory.CreateDirectory(directory);Restart();Pool.ResetAll();director.Reset();GameTime=180;
            Presentation.SetMode(0);Renderer.SetNightContext(true);Renderer.SetDarkness(1);Renderer.SetHdr(true);Player.ResetPlayer();Player.Hand.gameObject.SetActive(true);
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;QualitySettings.vSyncCount=0;Application.targetFrameRate=240;

            expected=RenderBenchmarkRules.StressCount(expected);var positions=new Vector3[expected];
            // Fixed ring geometry: identical count and scene every run.
            for(int i=0;i<expected;i++){
                float angle=-1.24f+i*2.48f/(expected-1),radius=8.5f+(i%3)*3.2f;
                positions[i]=new Vector3(Mathf.Sin(angle)*radius,1.3f+(i%2)*.3f,Mathf.Cos(angle)*radius);
                var type=expected==22?(i%11==0?EnemyKind.AbyssStitcher:i%11==5?EnemyKind.RiftFission:i%3==0?EnemyKind.SkullII:EnemyKind.SkullI):(i%17==0?EnemyKind.AbyssStitcher:i%11==5?EnemyKind.RiftFission:i%2==0?EnemyKind.SkullII:EnemyKind.SkullI);if(!Pool.SpawnEnemy(type,positions[i])){Debug.LogError("EMBER BENCHMARK FAIL: spawn "+i);Application.Quit(62);yield break;}
                var actor=Pool.EnemyForTacticalMap(i);for(int k=0;k<48&&!actor.Armed;k++)actor.Tick(.05f);actor.transform.position=positions[i];
                if(!actor.Armed){Debug.LogError("EMBER BENCHMARK FAIL: materialization");Application.Quit(62);yield break;}
            }
            Physics.SyncTransforms();var report=new RenderBenchReport{version=Application.version,gpu=SystemInfo.graphicsDeviceName,graphicsApi=SystemInfo.graphicsDeviceType.ToString(),vramMB=SystemInfo.graphicsMemorySize,displayWidth=Screen.width,displayHeight=Screen.height,scope="Explicit camera render and one-pixel GPU readback / "+expected+" armed pooled enemies / render-only, serialized GPU completion; not whole-game or mobile FPS",rows=new RenderBenchRow[3]};
            var names=new[]{"High native","Ultra native","Ultra 2x supersampling"};var frame=new double[8192];var gpuTiming=new FrameTiming[1];Player.View.enabled=false;
            for(int preset=0;preset<3;preset++){
                Renderer.SetQuality(preset==0?2:3);Renderer.SetDesktopResolution(preset==2?4:1);hud.Tick(GameTime,CurrentRecord);var activeTarget=Player.View.targetTexture;if(!activeTarget||!activeTarget.IsCreated()){Debug.LogError("EMBER BENCHMARK FAIL: target unavailable");Application.Quit(63);yield break;}var probe=new Texture2D(1,1,activeTarget.format==RenderTextureFormat.ARGBHalf?TextureFormat.RGBAHalf:TextureFormat.RGBA32,false,true);
                var timer=System.Diagnostics.Stopwatch.StartNew();double previous=timer.Elapsed.TotalMilliseconds,captureStart=-1;int samples=0,gpuSamples=0;double gpuSum=0;
                while(captureStart<0||timer.Elapsed.TotalMilliseconds-captureStart<8000){
                    float t=(float)timer.Elapsed.TotalSeconds;float phase=t*2*Mathf.PI/4f;
                    Player.View.transform.position=new Vector3(Mathf.Sin(phase)*2.1f,1.8f+Mathf.Sin(phase*2)*.12f,0);
                    Player.View.transform.rotation=Quaternion.Euler(-2,Mathf.Sin(phase)*26,0);
                    if(Player.View.targetTexture!=activeTarget||!activeTarget.IsCreated()){Debug.LogError("EMBER BENCHMARK FAIL: target changed during sample");Application.Quit(63);yield break;}FrameTimingManager.CaptureFrameTimings();Player.View.Render();var priorTarget=RenderTexture.active;try{RenderTexture.active=activeTarget;probe.ReadPixels(new Rect(activeTarget.width/2,activeTarget.height/2,1,1),0,0,false);}finally{RenderTexture.active=priorTarget;}yield return new WaitForEndOfFrame();
                    double now=timer.Elapsed.TotalMilliseconds,ms=now-previous;previous=now;if(captureStart<0){if(now>=4000)captureStart=now;continue;}
                    if(!RenderBenchmarkRules.Valid(ms))continue;if(samples>=frame.Length){Debug.LogError("EMBER BENCHMARK FAIL: sample count "+samples+" ms="+ms);Application.Quit(63);yield break;}
                    frame[samples++]=ms;
                    if(FrameTimingManager.GetLatestTimings(1,gpuTiming)>0&&RenderBenchmarkRules.Valid(gpuTiming[0].gpuFrameTime)){gpuSum+=gpuTiming[0].gpuFrameTime;gpuSamples++;}
                }
                if(Pool.ActiveEnemies!=expected||!RenderBenchmarkRules.Summarize(frame,samples,out double mean,out double p95,out double p99)){Debug.LogError("EMBER BENCHMARK FAIL: sample set");Application.Quit(63);yield break;}
                Destroy(probe);report.rows[preset]=new RenderBenchRow{preset=names[preset],width=Renderer.Width,height=Renderer.Height,frames=samples,renderedFrames=samples,enemyCount=expected,meanMs=mean,p95Ms=p95,p99Ms=p99,meanFps=1000/mean,gpuSamples=gpuSamples,gpuMeanMs=gpuSamples>0?gpuSum/gpuSamples:0};
                Debug.Log("EMBER BENCHMARK ROW: "+JsonUtility.ToJson(report.rows[preset]));
            }
            File.WriteAllText(Path.Combine(directory,"render-benchmark.json"),JsonUtility.ToJson(report,true));Debug.Log("EMBER BENCHMARK PASS: 3 presets, "+expected+" armed entities, no gameplay or profile changes");Application.Quit(0);
        }
        IEnumerator Smoke(string directory)
        {
            Directory.CreateDirectory(directory);
            // QA is opt-in and does not change player records or options.
            if(!startup.Begin()){Debug.LogError("EMBER SMOKE FAIL: startup clip not available");Application.Quit(88);yield break;}
            float introWatch=Time.realtimeSinceStartup+8;
            while(startup.Active&&!startup.FrameReady&&Time.realtimeSinceStartup<introWatch)yield return null;
            if(!startup.FrameReady||!MainMenu||hud.gameObject.activeSelf||GameTime!=0){Debug.LogError("EMBER SMOKE FAIL: startup film playback");Application.Quit(88);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"00-startup.png"));
            float endWatch=Time.realtimeSinceStartup+13;while(startup.Active&&Time.realtimeSinceStartup<endWatch)yield return null;if(startup.Active){Debug.LogError("EMBER SMOKE FAIL: startup natural completion");Application.Quit(88);yield break;}startup.Finish();
            if(startup.Active||startup.Begin()||!hud.gameObject.activeSelf||!MainMenu){Debug.LogError("EMBER SMOKE FAIL: startup menu restore");Application.Quit(88);yield break;}
            Debug.Log("EMBER STARTUP PASS: local film frame, natural completion, restored menu, one launch");
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"01-menu.png"));
            if(!hud.VerifySmokeProgression()){Debug.LogError("EMBER SMOKE FAIL: progression overview");Application.Quit(299);yield break;}
            Debug.Log("EMBER PROGRESSION PASS: real menu pointer, safe-area layouts, class/training/forge return, no profile mutation");
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"121-progression-overview.png"));hud.CloseSmokeProgression();
            if(!Prologue.VerifySmoke()){Debug.LogError("EMBER SMOKE FAIL: prologue restore and recorded narration");Application.Quit(86);yield break;}Debug.Log("EMBER PROLOGUE PASS: shot transitions, subtitles, skip-once, restored camera, recorded voice");
            if(Prologue.TryPlay(null,true)){
                yield return new WaitForSecondsRealtime(.9f);yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"22-prologue.png"));Prologue.Finish();
            }
            yield return new WaitForSecondsRealtime(.35f);
            hud.OpenSmokeDetails(1);yield return new WaitForEndOfFrame();
            if(!hud.VerifyGuide()){Debug.LogError("EMBER SMOKE FAIL: guide");Application.Quit(187);yield break;}
            Debug.Log("EMBER GUIDE PASS: nine pages, initial mode, wrap and text bounds");
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"02-guide.png"));
            yield return new WaitForSecondsRealtime(.35f);
            hud.OpenSmokeDetails(2);if(!Renderer.VerifySmokeAspect()){Debug.LogError("EMBER SMOKE FAIL: adaptive render aspect");Application.Quit(21);yield break;}if(!hud.VerifySmokeControls()||!Player.VerifySmokePalette()||!Renderer.VerifySmokeLighting()||!Renderer.VerifySmokeDarkness()){Debug.LogError("EMBER SMOKE FAIL: control and graphics presets");Application.Quit(14);yield break;}yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"03-settings.png"));
            yield return new WaitForSecondsRealtime(.35f);
            if(!Renderer.VerifySmokeDesktopGraphics()){Debug.LogError("EMBER SMOKE FAIL: desktop supersampling or Ultra");Application.Quit(234);yield break;}
            bool temporalPass=false;yield return Renderer.VerifySmokeTemporal(ok=>temporalPass=ok);if(!temporalPass){Debug.LogError("EMBER SMOKE FAIL: temporal AA history or fallback");Application.Quit(236);yield break;}
            if(!Application.isMobilePlatform){int previousChoice=Renderer.QualityChoice,previousMode=Renderer.DesktopResolutionMode;Renderer.SetQuality(3);Renderer.SetDesktopResolution(4);hud.OpenSmokeDetails(2);if(!hud.VerifySmokeDesktopOptions()){Debug.LogError("EMBER SMOKE FAIL: desktop options");Application.Quit(235);yield break;}yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"79-desktop-ultra-settings.png"));Renderer.SetDesktopResolution(previousMode);Renderer.SetQuality(previousChoice);Debug.Log("EMBER DESKTOP ULTRA PASS: 4K target, ultrawide ratio, 4K shadows, 8 lights, menu and mobile guard");}
            Renderer.SetQuality(2);if(!Renderer.VerifyArt()||!Assets.ImportedSkull||Assets.SkullShell.vertexCount<10000||Assets.IrisRim.vertexCount!=256){Debug.LogError("EMBER SMOKE FAIL: art shader and mesh fidelity");Application.Quit(28);yield break;}Player.TouchActivated();if(!Player.AimAssist||!Player.SafeArena){Debug.LogError("EMBER SMOKE FAIL: mobile defaults");Application.Quit(80);yield break;}Player.SetAimAssist(false);if(!Prologue.TryPlay(StartRunAfterIntro,true)){Debug.LogError("EMBER SMOKE FAIL: start prologue callback setup");Application.Quit(250);yield break;}Prologue.Finish();if(!Playing||Prologue.Active){Debug.LogError("EMBER SMOKE FAIL: prologue replay loop");Application.Quit(251);yield break;}Debug.Log("EMBER PROLOGUE START PASS: completion enters gameplay without replay");yield return new WaitForEndOfFrame();if(!hud.VerifySmokePointers()){Debug.LogError("EMBER SMOKE FAIL: actual pointer routing");Application.Quit(22);yield break;}CaptureFrame(Path.Combine(directory,"07-mobile-controls.png"));hud.SetTouch(false);
            yield return new WaitForSecondsRealtime(.2f);var origin=Player.transform.position;Player.TouchMove=new Vector2(0,1);
            yield return PlayFor(.4f);Player.TouchMove=Vector2.zero;
            if((Player.transform.position-origin).sqrMagnitude<.1f){Debug.LogError("EMBER SMOKE FAIL: movement");Application.Quit(1);yield break;}
            Player.TouchFire=true;yield return null;if(Pool.ActiveDaggers<1||!Player.Weapon.CastVisible){Debug.LogError("EMBER SMOKE FAIL: immediate first attack");Application.Quit(24);yield break;}yield return PlayFor(.24f);
            if(Pool.ActiveDaggers<1||Pool.VisibleDaggers<1){Debug.LogError("EMBER SMOKE FAIL: projectile core/streak");Application.Quit(2);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"08-visible-projectiles.png"));
            Player.TouchFire=false;Pool.ResetAll();
            Pool.SpawnEnemy(EnemyKind.Squid,Player.transform.position+Vector3.forward*9+Vector3.up*2.5f);
            var criticalSquid=FindAnyObjectByType<SquidEnemy>();float critDeadline=Time.realtimeSinceStartup+15;
            while(criticalSquid&&!criticalSquid.Armed&&Time.realtimeSinceStartup<critDeadline)yield return null;
            if(!criticalSquid||!criticalSquid.Armed){Debug.LogError("EMBER SMOKE FAIL: critical target unavailable t="+GameTime+" playing="+Playing+" exists="+(criticalSquid!=null));Application.Quit(45);yield break;}
            EnemyHitbox weakSpot=null,armoredSpot=null;
            foreach(var hitbox in criticalSquid.GetComponentsInChildren<EnemyHitbox>()){if(hitbox.isWeakPoint)weakSpot=hitbox;else armoredSpot=hitbox;}
            if(!weakSpot||!armoredSpot){Debug.LogError("EMBER SMOKE FAIL: critical hitboxes unavailable");Application.Quit(45);yield break;}
            int critCount=Audio.CriticalHitCueCount;float full=criticalSquid.HealthFraction;float beforeNumbers=hud.SmokeDamageTotal();
            criticalSquid.Hit(.1f,armoredSpot,armoredSpot.transform.position);
            if(hud.CriticalVisible||Audio.CriticalHitCueCount!=critCount||criticalSquid.HealthFraction!=full||hud.SmokeDamageTotal()!=beforeNumbers){Debug.LogError("EMBER SMOKE FAIL: armor falsely confirmed");Application.Quit(46);yield break;}
            criticalSquid.Hit(.1f,weakSpot,weakSpot.transform.position);criticalSquid.Hit(.1f,weakSpot,weakSpot.transform.position);
            if(!hud.CriticalVisible||Audio.CriticalHitCueCount!=critCount+1||Mathf.Abs(criticalSquid.HealthFraction-(full-.04f))>.001f||hud.SmokeDamageTotal()<=beforeNumbers){Debug.LogError("EMBER SMOKE FAIL: critical confirmation or cooldown");Application.Quit(47);yield break;}
            for(int i=0;i<34;i++)Audio.Play(Sfx.SprayShot,Player.transform.position,.1f,1,true);
            if(!Audio.CriticalHitPlaying){Debug.LogError("EMBER SMOKE FAIL: critical cue evicted by gunfire");Application.Quit(49);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"12-critical-hit.png"));
            yield return new WaitForSecondsRealtime(.32f);if(hud.CriticalVisible){Debug.LogError("EMBER SMOKE FAIL: critical marker expires");Application.Quit(48);yield break;}
            Pool.ResetAll();
            for(int i=0;i<9;i++){float x=(i-4)*1.5f;Pool.SpawnEnemy((EnemyKind)i,new Vector3(x,1.3f,Player.transform.position.z+8+(i%2)*2));}
            if(Pool.ActiveEnemies!=9){Debug.LogError("EMBER SMOKE FAIL: 9 enemy types");Application.Quit(3);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"04-arena.png"));
            yield return PlayFor(1.05f);yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"09-armed-creatures.png"));Pool.ResetAll();
            Pool.SpawnEnemy(EnemyKind.SkullI,Player.transform.position+new Vector3(-.8f,1.30f,4.5f));Pool.SpawnEnemy(EnemyKind.SkullII,Player.transform.position+new Vector3(.8f,1.30f,5.1f));
            yield return PlayFor(1.06f);yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"10-ossuary.png"));Pool.ResetAll();
            hud.SetTouch(true);yield return new WaitForEndOfFrame();Canvas.ForceUpdateCanvases();if(!hud.SmokeHomingPress(true)||!hud.VerifyHomingCaption("MOC\nPOZ. 3")){Debug.LogError("EMBER SMOKE FAIL: locked homing touch");Application.Quit(32);yield break;}Pool.SpawnGem(Player.transform.position+Vector3.up*.92f);float limit=Time.realtimeSinceStartup+2;
            while(Rules.Gems==0&&Time.realtimeSinceStartup<limit)yield return null;
            if(Rules.Gems==0||Player.Weapon.Firing||!Player.Weapon.AttractGems||!hud.SmokeHomingPress(false)){Debug.LogError("EMBER SMOKE FAIL: tier one held homing blocks gem");Application.Quit(4);yield break;}hud.SetTouch(false);
            Powerups.Place(RelicKind.Veil,Player.transform.position);yield return PlayFor(.18f);
            if(Relics.Remaining(RelicKind.Veil)<=0){Debug.LogError("EMBER SMOKE FAIL: relic pickup");Application.Quit(6);yield break;}
            EnemyContact(Player.transform.position);
            if(!Playing||Relics.Remaining(RelicKind.Veil)>0){Debug.LogError("EMBER SMOKE FAIL: ward");Application.Quit(7);yield break;}
            for(int i=Rules.Gems;i<10;i++)CollectGem(Player.transform.position);
            if(!Relics.ChoicePending){Debug.LogError("EMBER SMOKE FAIL: perk offer");Application.Quit(8);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"05-perks.png"));
            yield return new WaitForSecondsRealtime(.35f);
            int beforeRoll=Relics.Rerolls;var firstOffer=Relics.OfferedAt(0);Redraw();
            if(Relics.Rerolls!=beforeRoll-1||Relics.IsOffered(firstOffer)||!Relics.ChoicePending){
                Debug.LogError("EMBER SMOKE FAIL: redraw");Application.Quit(129);yield break;
            }
            var firstDraft=Relics.OfferedAt(0);SelectPerk(firstDraft);
            if(!Playing||Relics.Rank(firstDraft)!=1){Debug.LogError("EMBER SMOKE FAIL: perk selection");Application.Quit(9);yield break;}
            Pool.ResetAll();Pool.SpawnEnemy(EnemyKind.SkullI,Player.transform.position-Player.transform.right*6+Vector3.up*1.35f);
            // Spawn immunity advances in simulated seconds, including the slow-motion
            // after drafting. Keep a wall-clock timeout for stalled simulations.
            float armedAt=GameTime+1.2f,deadlineThreat=Time.realtimeSinceStartup+10;
            while(GameTime<armedAt&&Time.realtimeSinceStartup<deadlineThreat)yield return null;
            if(GameTime<armedAt){Debug.LogError("EMBER SMOKE FAIL: frozen threat");Application.Quit(127);yield break;}
            var directions=Pool.Threats(Player.transform.position,Player.transform.forward,Player.transform.right);
            if(directions.x<=.05f){Debug.LogError("EMBER SMOKE FAIL: nearby threat direction");Application.Quit(20);yield break;}
            Pool.ResetAll();if(!Player.Weapon.SelectMode(FocusMode.Lance)||Player.Weapon.SelectMode(FocusMode.Scythe)){Debug.LogError("EMBER SMOKE FAIL: focus unlock");Application.Quit(16);yield break;}
            Player.TouchFire=true;yield return PlayFor(.55f);Player.TouchFire=false;if(Pool.ActiveDaggers<1){Debug.LogError("EMBER SMOKE FAIL: lance");Application.Quit(17);yield break;}
            Pool.ResetAll();for(int i=Rules.Gems;i<70;i++)CollectGem(Player.transform.position);
            SelectPerk(Relics.OfferedAt(0));if(!Player.Weapon.SelectMode(FocusMode.Scythe)){Debug.LogError("EMBER SMOKE FAIL: scythe unlock");Application.Quit(18);yield break;}
            Player.TouchFire=true;yield return PlayFor(.85f);Player.TouchFire=false;if(Pool.ActiveDaggers<7){Debug.LogError("EMBER SMOKE FAIL: scythe");Application.Quit(19);yield break;}
                        Player.Weapon.SelectMode(FocusMode.Daggers);
            Pool.ResetAll();yield return PlayFor(.32f);Rules.Collect();yield return null;
            hud.SetTouch(true);yield return null;Canvas.ForceUpdateCanvases();if(Rules.Charges!=1||!hud.VerifyHomingCaption("MOC\n1")||!hud.SmokeHomingPress(true)){Debug.LogError("EMBER SMOKE FAIL: charged homing touch");Application.Quit(33);yield break;}
            float chargeDeadline=Time.realtimeSinceStartup+1;while(Rules.Charges>0&&Time.realtimeSinceStartup<chargeDeadline)yield return null;
            if(Rules.Charges!=0||Pool.ActiveDaggers<1||Player.Weapon.AttractGems){Debug.LogError("EMBER SMOKE FAIL: last charge or quiet window");Application.Quit(34);yield break;}
            yield return PlayFor(.26f);
            if(!Player.TouchHoming||Player.Weapon.Firing||!Player.Weapon.AttractGems||!hud.VerifyHomingCaption("MOC\nBRAK")){Debug.LogError("EMBER SMOKE FAIL: empty homing blocks gem");Application.Quit(35);yield break;}
            if(!hud.SmokeHomingPress(false)){Debug.LogError("EMBER SMOKE FAIL: homing release");Application.Quit(36);yield break;}hud.SetTouch(false);
            // New spell forms use the same mobile mode selector and direct PC selection.
            Pool.ResetAll();Player.ResetPlayer();Physics.SyncTransforms();if(!Player.Weapon.SelectMode(FocusMode.EmberStar)||Player.Weapon.SelectMode(FocusMode.StormOrb)){Debug.LogError("EMBER SMOKE FAIL: star/orb stage gate");Application.Quit(61);yield break;}
            Player.TouchFire=true;float starDeadline=Time.realtimeSinceStartup+2.5f;
            while((Pool.ActiveDaggers<4||Pool.VisibleDaggers<4)&&Time.realtimeSinceStartup<starDeadline)yield return null;
            Player.TouchFire=false;Debug.Log("EMBER star active="+Pool.ActiveDaggers+" visible="+Pool.VisibleDaggers+" time="+GameTime);
            if(Pool.ActiveDaggers<4||Pool.VisibleDaggers<4){Debug.LogError("EMBER SMOKE FAIL: cross star");Application.Quit(62);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"14-ember-star.png"));
            Pool.ResetAll();for(int i=0;i<150&&Rules.Level<4;i++)Rules.Collect();if(!Player.Weapon.SelectMode(FocusMode.StormOrb)){Debug.LogError("EMBER SMOKE FAIL: orb unlock");Application.Quit(63);yield break;}
            Player.TouchFire=true;float orbDeadline=Time.realtimeSinceStartup+2.5f;
            while((Pool.ActiveDaggers<1||Pool.VisibleDaggers<1)&&Time.realtimeSinceStartup<orbDeadline)yield return null;
            Player.TouchFire=false;Debug.Log("EMBER orb active="+Pool.ActiveDaggers+" visible="+Pool.VisibleDaggers);
            if(Pool.ActiveDaggers<1||Pool.VisibleDaggers<1){Debug.LogError("EMBER SMOKE FAIL: orb visible");Application.Quit(64);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"15-storm-orb.png"));Pool.ResetAll();
            Player.Weapon.SelectMode(FocusMode.Daggers);
            var anchor=Player.transform.position+Player.transform.forward*12;
            if(!Pool.SpawnEnemy(EnemyKind.Wraith,anchor+Player.transform.right*2+Vector3.up*2.9f)||!Pool.SpawnEnemy(EnemyKind.Maw,anchor-Player.transform.right*2+Vector3.up*.8f)){Debug.LogError("EMBER SMOKE FAIL: new enemy pools");Application.Quit(65);yield break;}
            var wraith=FindAnyObjectByType<WraithEnemy>();var maw=FindAnyObjectByType<MawEnemy>();
            float newEnemyDeadline=Time.realtimeSinceStartup+20;
            while(wraith&&maw&&(!wraith.Armed||!maw.Armed)&&Time.realtimeSinceStartup<newEnemyDeadline)yield return null;
            if(!wraith||!maw||!wraith.Armed||!maw.Armed){Debug.LogError("EMBER SMOKE FAIL: new enemy telegraph");Application.Quit(66);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"16-new-enemies.png"));
            float wraithHp=wraith.HealthFraction,mawHp=maw.HealthFraction;
            Pool.OrbSplash(wraith.Aim,wraith,1);if(wraith.HealthFraction!=wraithHp){Debug.LogError("EMBER SMOKE FAIL: splash duplicate direct");Application.Quit(67);yield break;}
            Pool.OrbSplash(maw.Aim,null,1);if(maw.HealthFraction!=mawHp){Debug.LogError("EMBER SMOKE FAIL: splash armor bypass");Application.Quit(68);yield break;}
            Pool.OrbSplash(wraith.Aim,null,1);if(wraith.HealthFraction>=wraithHp){Debug.LogError("EMBER SMOKE FAIL: splash unarmored");Application.Quit(69);yield break;}
            int deathFx=Pool.DeathBurstCount;
            wraith.Hit(10,null,wraith.Aim);
            if(wraith.Active||Pool.DeathBurstCount!=deathFx+1){Debug.LogError("EMBER SMOKE FAIL: enemy death burst");Application.Quit(70);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"17-enemy-death.png"));
            Debug.Log("EMBER CHAOS PASS: stage gates, four visible star shards, visible orb, two pooled enemies, armored/direct splash isolation and death burst");
            Pool.ResetAll();var newAnchor=Player.transform.position+Player.transform.forward*10;
            if(!Pool.SpawnEnemy(EnemyKind.RiftMoth,newAnchor+Player.transform.right*2.7f+Vector3.up*2.8f)||!Pool.SpawnEnemy(EnemyKind.BellPriest,newAnchor-Player.transform.right*2.7f+Vector3.up*1.6f)){Debug.LogError("EMBER SMOKE FAIL: two more demon pools");Application.Quit(87);yield break;}
            var moth=FindAnyObjectByType<RiftMoth>();var priest=FindAnyObjectByType<BellPriest>();float enemyDeadline=Time.realtimeSinceStartup+20;
            while(moth&&priest&&(!moth.Armed||!priest.Armed)&&Time.realtimeSinceStartup<enemyDeadline)yield return null;
            if(!moth||!priest||!moth.Armed||!priest.Armed){Debug.LogError("EMBER SMOKE FAIL: new demon activation");Application.Quit(88);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"23-moth-priest.png"));
            bool mothWarning=false,priestWarning=false;enemyDeadline=Time.realtimeSinceStartup+20;
#if UNITY_STANDALONE_WIN
            // Both telegraphs must occur in their first cycle, independently
            // of WARP throughput. Keep a second real-time stall watchdog.
            float tellStart=GameTime;enemyDeadline=Time.realtimeSinceStartup+60;
#endif
            while(Playing&&(!mothWarning||!priestWarning)&&Time.realtimeSinceStartup<enemyDeadline){
#if UNITY_STANDALONE_WIN
                if(GameTime-tellStart>4.7f)break;
#endif
                mothWarning|=moth.WindingUp;priestWarning|=priest.WindingUp;yield return null;
            }
#if UNITY_STANDALONE_WIN
            Debug.Log("EMBER tell elapsed="+(GameTime-tellStart)+" moth="+mothWarning+" priest="+priestWarning+" playing="+Playing);
#endif
            if(!mothWarning||!priestWarning||!Playing){Debug.LogError("EMBER SMOKE FAIL: new demon tells");Application.Quit(89);yield break;}
            Debug.Log("EMBER DEMONS PASS: both new types armed and attack warnings observed");
            Pool.ResetAll();var tacticalOrigin=Player.transform.position+Player.transform.forward*9;
            if(!Pool.SpawnEnemy(EnemyKind.AbyssKnight,tacticalOrigin+Vector3.up*1.25f)||!Pool.SpawnEnemy(EnemyKind.BellPriest,tacticalOrigin+Player.transform.right*2+Vector3.up*1.75f)){Debug.LogError("EMBER SMOKE FAIL: tactical pools");Application.Quit(90);yield break;}
            var knight=FindAnyObjectByType<AbyssKnight>();var wardPriest=FindAnyObjectByType<BellPriest>();float tacticalDeadline=Time.realtimeSinceStartup+20;
            while(knight&&wardPriest&&(!knight.Armed||!wardPriest.Armed)&&Time.realtimeSinceStartup<tacticalDeadline)yield return null;
            if(!knight||!wardPriest||!knight.Armed||!wardPriest.Armed||Pool.WardMultiplier(knight,false)!=.65f||Pool.WardMultiplier(knight,true)!=1){Debug.LogError("EMBER SMOKE FAIL: priest ward");Application.Quit(91);yield break;}
            var boxes=knight.GetComponentsInChildren<EnemyHitbox>();EnemyHitbox bodyBox=null,coreBox=null;foreach(var box in boxes){if(box.isWeakPoint)coreBox=box;else bodyBox=box;}
            float hpBefore=knight.HealthFraction;knight.Hit(1,bodyBox,knight.transform.position+knight.transform.forward*.7f);float frontLoss=hpBefore-knight.HealthFraction;hpBefore=knight.HealthFraction;knight.Hit(1,coreBox,knight.transform.position-knight.transform.forward*.7f);float backLoss=hpBefore-knight.HealthFraction;
            if(frontLoss<=0||frontLoss>=backLoss*.4f||Mathf.Abs(backLoss-.125f)>.01f){Debug.LogError("EMBER SMOKE FAIL: directional knight front="+frontLoss+" rear="+backLoss);Application.Quit(92);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"26-knight-ward.png"));
            Pool.ResetAll();Player.ResetPlayer();Physics.SyncTransforms();Pool.SpawnEnemy(EnemyKind.Shatterling,new Vector3(0,.88f,2));var shatter=FindAnyObjectByType<Shatterling>();tacticalDeadline=Time.realtimeSinceStartup+20;
            while(shatter&&!shatter.WindingUp&&Time.realtimeSinceStartup<tacticalDeadline)yield return null;
            if(!shatter||!shatter.WindingUp){Debug.LogError("EMBER SMOKE FAIL: blast warning");Application.Quit(93);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"27-shatterling.png"));int killBefore=Score.Kills,hpAfterEscape=Vitality.Hp;Player.Body.enabled=false;Player.transform.position=new Vector3(7,.12f,0);Player.Body.enabled=true;Physics.SyncTransforms();tacticalDeadline=Time.realtimeSinceStartup+20;
            while(shatter.Active&&Time.realtimeSinceStartup<tacticalDeadline)yield return null;
            if(shatter.Active||Score.Kills!=killBefore||Vitality.Hp!=hpAfterEscape){Debug.LogError("EMBER SMOKE FAIL: blast escape or free score");Application.Quit(94);yield break;}
            Player.ResetPlayer();Physics.SyncTransforms();Debug.Log("EMBER TACTICAL PASS: visible priest ward, guarded front and rear weak point, blast warning, evasion and no free score");
            Pool.ResetAll();director.Reset();director.Tick(30);if(Pool.ActiveEnemies!=1||director.PendingCount<1){Debug.LogError("EMBER SMOKE FAIL: paced wave queue");Application.Quit(25);yield break;}director.Tick(30);if(Pool.ActiveEnemies!=1){Debug.LogError("EMBER SMOKE FAIL: burst repeat");Application.Quit(26);yield break;}
            Pool.ResetAll();for(int i=0;i<NormalHordeLimit;i++)Pool.SpawnEnemy(i%2==0?EnemyKind.SkullI:EnemyKind.SkullII,new Vector3(i*.25f,1.3f,16));if(Pool.TrySummon(EnemyKind.SkullI,new Vector3(0,1.3f,18))){Debug.LogError("EMBER SMOKE FAIL: summon cap");Application.Quit(27);yield break;}
                        Pool.ResetAll();if(!Pool.TrySummon(EnemyKind.SkullI,new Vector3(0,1.3f,18))||!Pool.TrySummon(EnemyKind.SkullI,new Vector3(1,1.3f,18))||Pool.PendingSummons!=2||Pool.ActiveEnemies!=0){Debug.LogError("EMBER SMOKE FAIL: queued summoners");Application.Quit(29);yield break;}Pool.Tick(.01f);if(Pool.ActiveEnemies!=1||Pool.PendingSummons!=1){Debug.LogError("EMBER SMOKE FAIL: summon single release");Application.Quit(30);yield break;}Pool.Tick(.01f);if(Pool.ActiveEnemies!=1){Debug.LogError("EMBER SMOKE FAIL: summoner burst");Application.Quit(31);yield break;}
            Pool.ResetAll();director.Reset();Pool.SpawnEnemy(EnemyKind.VeilBoss,new Vector3(0,1.5f,14));director.Tick(105);
            if(!director.PendingOracle||!Pool.ActiveBoss||Pool.ActiveBoss.Kind!=EnemyKind.VeilBoss){Debug.LogError("EMBER SMOKE FAIL: delayed oracle queue");Application.Quit(10);yield break;}
            Pool.ReturnEnemy(Pool.ActiveBoss);director.Tick(105.1f);
            if(director.PendingOracle||!Pool.ActiveBoss||Pool.ActiveBoss.Kind!=EnemyKind.OracleBoss){Debug.LogError("EMBER SMOKE FAIL: queued oracle release");Application.Quit(11);yield break;}
            var released=Pool.ActiveBoss;director.Tick(105.2f);
            if(Pool.ActiveBoss!=released){Debug.LogError("EMBER SMOKE FAIL: duplicate oracle");Application.Quit(12);yield break;}
            if(!released.VerifySmokeEnrage()||!Audio.VerifySmokeAmbient()){Debug.LogError("EMBER SMOKE FAIL: rage and ambience");Application.Quit(23);yield break;}
            for(int i=0;i<42;i++)Audio.Play(Sfx.SprayShot,Player.transform.position,.2f,1,true);
            if(!Audio.CriticalPlaying){Debug.LogError("EMBER SMOKE FAIL: boss cue evicted by bursts");Application.Quit(13);yield break;}
                        Pool.ResetAll();director.Reset();
            for(int i=0;i<WaveBudget.Cap(180);i++){float a=i*2*Mathf.PI/WaveBudget.Cap(180);Pool.SpawnEnemy(i%3==0?EnemyKind.SkullII:EnemyKind.SkullI,new Vector3(Mathf.Cos(a)*21,1.3f,Mathf.Sin(a)*21));}
            int stressFrames=0;float stressTotal=0,stressMax=0,endStress=Time.realtimeSinceStartup+1.6f;
            while(Time.realtimeSinceStartup<endStress){yield return null;float frame=Time.unscaledDeltaTime;stressFrames++;stressTotal+=frame;stressMax=Mathf.Max(stressMax,frame);}
            if(Pool.ActiveEnemies!=WaveBudget.Cap(180)||!Playing||stressFrames<5){Debug.LogError("EMBER SMOKE FAIL: late wave stress");Application.Quit(37);yield break;}
            Debug.Log("EMBER late wave desktop stress 22 skulls frames="+stressFrames+" avgMs="+(stressTotal/stressFrames*1000).ToString("F1")+" maxMs="+(stressMax*1000).ToString("F1"));
            if(!VerifySmokeHordePressure()){Debug.LogError("EMBER SMOKE FAIL: progressive horde director");Application.Quit(37);yield break;}
            Pool.ResetAll();director.Reset();Score.Reset();RegisterKill();RegisterKill();if(Score.Combo!=2||Score.PeakCombo!=2){Debug.LogError("EMBER SMOKE FAIL: combo");Application.Quit(15);yield break;}
            Die("PRÓBA ZAKOŃCZONA");yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"06-finale.png"));
            int xp=Profile.experience;
            if(xp<30||Profile.deaths!=1||Profile.Points<=0){Debug.LogError("EMBER SMOKE FAIL: unbanked XP");Application.Quit(38);yield break;}
            hud.OpenSmokeTraining();
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"11-legacy.png"));
            if(!SpendEcho(0)){Debug.LogError("EMBER SMOKE FAIL: talent");Application.Quit(39);yield break;}
            yield return new WaitForSecondsRealtime(.35f);Restart();
            if(!Playing||Rules.Gems!=0||Rules.Level!=1||Pool.ActiveEnemies!=0||Relics.Picks!=0||Score.Kills!=0||Player.Weapon.Mode!=FocusMode.Daggers){Debug.LogError("EMBER SMOKE FAIL: restart");Application.Quit(5);yield break;}
            if(Profile.experience!=xp||Profile.Power<=1||Rewards.Earned!=0){Debug.LogError("EMBER SMOKE FAIL: legacy reset");Application.Quit(40);yield break;}
            var beforeStep=Player.transform.position;Player.QueueDash();yield return null;
            if(!Dash.Dodging){Debug.LogError("EMBER SMOKE FAIL: dash");Application.Quit(41);yield break;}
            EnemyContact(Player.transform.position);
            // The native player can run thousands of frames/s while hidden. Test elapsed time, not a frame count.
            float stepDeadline=Time.realtimeSinceStartup+2f;
            while(Dash.Dodging&&Time.realtimeSinceStartup<stepDeadline)yield return null;
            var deltaStep=Player.transform.position-beforeStep;
            float distance=new Vector2(deltaStep.x,deltaStep.z).magnitude;
            Debug.Log("EMBER dodge distance="+distance.ToString("F3")+" remaining="+Dash.Remaining.ToString("F3")+" riposte="+Dash.Riposte.ToString("F3"));
            if(!Playing||Dash.Dodging||Dash.Riposte<=0||distance<3f||distance>4.1f){Debug.LogError("EMBER SMOKE FAIL: riposte");Application.Quit(42);yield break;}
            if(Vitality.Hp!=100){Debug.LogError("EMBER SMOKE FAIL: dash took damage");Application.Quit(50);yield break;}
            EnemyContact(Player.transform.position);EnemyContact(Player.transform.position,55);
            if(!Playing||Vitality.Hp!=66){Debug.LogError("EMBER SMOKE FAIL: contact health/grace");Application.Quit(51);yield break;}
            yield return null;yield return new WaitForEndOfFrame();if(!hud.VerifySmokeVitality(66)){Debug.LogError("EMBER SMOKE FAIL: vitality HUD");Application.Quit(71);yield break;}CaptureFrame(Path.Combine(directory,"13-damage-feedback.png"));
            float vitalityDeadline=Time.realtimeSinceStartup+20;
            while(Vitality.Grace>0&&Time.realtimeSinceStartup<vitalityDeadline)yield return null;
            EnemyContact(Player.transform.position,55);
            if(!Playing||Vitality.Hp!=11){Debug.LogError("EMBER SMOKE FAIL: heavy damage");Application.Quit(52);yield break;}
            RegisterKill(true);
            if(Vitality.Hp!=51){Debug.LogError("EMBER SMOKE FAIL: boss recovery");Application.Quit(53);yield break;}
            vitalityDeadline=Time.realtimeSinceStartup+20;
            while(Vitality.Grace>0&&Time.realtimeSinceStartup<vitalityDeadline)yield return null;
            EnemyContact(Player.transform.position,55);
            if(Playing||Vitality.Hp!=0){Debug.LogError("EMBER SMOKE FAIL: lethal damage");Application.Quit(54);yield break;}
            Restart();if(!Playing||Vitality.Hp!=100||Vitality.Flash!=0){Debug.LogError("EMBER SMOKE FAIL: fresh vitality");Application.Quit(55);yield break;}
            // Exercise the real HUD against the event clock without extending the smoke by 3 minutes.
            if(ArenaEvents.Phase!=ArenaEventPhase.Idle||ArenaEvents.Advance(32)!=ArenaEventTransition.Warning){Debug.LogError("EMBER SMOKE FAIL: event warning");Application.Quit(72);yield break;}
            hud.SetTouch(true);hud.Tick(GameTime,CurrentRecord);if(!hud.VerifySmokeArenaEvent()){Debug.LogError("EMBER SMOKE FAIL: event warning HUD");Application.Quit(73);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"18-event-warning.png"));
            if(ArenaEvents.Advance(35)!=ArenaEventTransition.Started){Debug.LogError("EMBER SMOKE FAIL: event start");Application.Quit(74);yield break;}
            hud.Tick(GameTime,CurrentRecord);if(!hud.VerifySmokeArenaEvent()){Debug.LogError("EMBER SMOKE FAIL: active event HUD");Application.Quit(75);yield break;}

            for(int i=0;i<ArenaEventClock.KindCount;i++){
                float activeAt=35+i*55;
                if(i>0){
                    if(ArenaEvents.Advance(activeAt-3)!=ArenaEventTransition.Warning){Debug.LogError("EMBER SMOKE FAIL: event warning rotation");Application.Quit(76);yield break;}
                    hud.Tick(GameTime,CurrentRecord);
                    if(!hud.VerifySmokeArenaEvent("ZA ")||ArenaEvents.FireRate!=1||ArenaEvents.Gravity!=1||ArenaEvents.MagnetBonus!=0||ArenaEvents.MagicScale!=1){Debug.LogError("EMBER SMOKE FAIL: event warning effects");Application.Quit(76);yield break;}
                    if(ArenaEvents.Advance(activeAt)!=ArenaEventTransition.Started){Debug.LogError("EMBER SMOKE FAIL: event start rotation");Application.Quit(76);yield break;}
                }
                bool wired=ArenaEvents.Kind==ArenaEventKind.BloodSurge?FireRate>Relics.FireRate:ArenaEvents.Kind==ArenaEventKind.RiftGravity?ArenaEvents.Gravity<1:ArenaEvents.Kind==ArenaEventKind.CrystalEcho?ArenaEvents.MagnetBonus==4:ArenaEvents.Kind==ArenaEventKind.Frenzy?ArenaEvents.EnemySpeed>1:ArenaEvents.Kind==ArenaEventKind.Quiet?ArenaEvents.EnemySpeed==.8f:ArenaEvents.Kind==ArenaEventKind.Debt?ArenaEvents.MagicScale==1.25f&&ArenaEvents.IncomingDamage(20)==23:ArenaEvents.Kind==ArenaEventKind.EmberHunt?ArenaEvents.EnemySpeed==1.08f&&!ArenaEvents.HuntKill(false)&&!ArenaEvents.HuntKill(true)&&!ArenaEvents.HuntKill(false)&&ArenaEvents.HuntKill(false):false;
                if(ArenaEvents.Kind==ArenaEventKind.GraveWeight){
                    hud.Tick(GameTime,CurrentRecord);
                    wired=ArenaEvents.Gravity==1.35f&&ArenaEvents.MagnetBonus==5&&hud.VerifySmokeArenaEvent("CIĘŻAR GROBU")&&hud.VerifySmokeArenaEvent("+35% grawitacja / +5 m magnes");
                }
                if(ArenaEvents.Kind==ArenaEventKind.SilentFlame){
                    hud.Tick(GameTime,CurrentRecord);
                    wired=Mathf.Abs(FireRate-Relics.FireRate*.75f)<.00001f&&ArenaEvents.MagicScale==1.40f&&hud.VerifySmokeArenaEvent("MILCZĄCY OGIEŃ")&&hud.VerifySmokeArenaEvent("-25% tempo / +40% moc");
                }
                if(ArenaEvents.Kind==ArenaEventKind.BlackTide){
                    int capacity=Vitality.Capacity;Vitality.Reset(capacity);Vitality.TakeHit(30);int tideHpBefore=Vitality.Hp;
                    wired=ArenaEvents.EnemySpeed==1.12f&&!ApplyTideGem(false,Player.transform.position);
                    for(int j=0;j<3;j++)wired&=ApplyTideGem(true,Player.transform.position);
                    wired&=Vitality.Hp==tideHpBefore+18&&!ApplyTideGem(true,Player.transform.position);
                    hud.Tick(GameTime,CurrentRecord);yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"85-black-tide-hud.png"));
                    Vitality.Reset(capacity);Debug.Log("EMBER BLACK TIDE PASS: risky pickup heal, 3-reward cap and active HUD");
                }
                if(ArenaEvents.Kind==ArenaEventKind.GemRain||ArenaEvents.Kind==ArenaEventKind.Overcharge){int gemBefore=Pool.ActiveGems,chargeBefore=Rules.Charges;ApplyArenaEventEffects();int gemAfter=Pool.ActiveGems,chargeAfter=Rules.Charges;ApplyArenaEventEffects();wired=(gemAfter>gemBefore||chargeAfter>chargeBefore)&&Pool.ActiveGems==gemAfter&&Rules.Charges==chargeAfter;}
                if(i==0){yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"19-event-active.png"));}
                if(!wired||ArenaEvents.Advance(activeAt+12)!=ArenaEventTransition.Ended||FireRate!=Relics.FireRate||ArenaEvents.Gravity!=1||ArenaEvents.MagnetBonus!=0||ArenaEvents.EnemySpeed!=1||ArenaEvents.MagicScale!=1){Debug.LogError("EMBER SMOKE FAIL: event bonus expiry wired="+wired+" kind="+ArenaEvents.Kind+" index="+i);Application.Quit(77);yield break;}
            }
            ArenaEvents.Reset(Random.Seed^0x426C6F6F);hud.SetTouch(false);hud.Tick(GameTime,CurrentRecord);
            Debug.Log("EMBER EVENTS PASS: warning, actual HUD, all twelve bonus paths and expiration");
            if(!hud.VerifySmokeFps()){Debug.LogError("EMBER SMOKE FAIL: actual FPS HUD");Application.Quit(95);yield break;}yield return new WaitForSecondsRealtime(.55f);yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"28-fps.png"));Pause();yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"67-editorial-pause.png"));if(!hud.VerifySmokeStats()){Debug.LogError("EMBER SMOKE FAIL: pause stats");Application.Quit(96);yield break;}yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"29-pause-stats.png"));BeginOrRestart();
            // Test real movement against the runic boundary, then acquire and track a living enemy with the mobile defaults.
            Player.SetSafeArena(true);Player.Body.enabled=false;Player.transform.position=new Vector3(MobileAssistRules.SafeRadius-.12f,.15f,0);Player.Body.enabled=true;
            Physics.SyncTransforms();Player.TouchMove=new Vector2(1,0);yield return PlayFor(.55f);Player.TouchMove=Vector2.zero;
            if(!Playing||new Vector2(Player.transform.position.x,Player.transform.position.z).magnitude>MobileAssistRules.SafeRadius+.08f){Debug.LogError("EMBER SMOKE FAIL: boundary guard");Application.Quit(81);yield break;}
            Player.ResetPlayer();Pool.ResetAll();Physics.SyncTransforms();Player.SetAimAssist(true);
            Pool.SpawnEnemy(EnemyKind.SkullI,new Vector3(3.2f,1.55f,8));
            float assistDeadline=Time.realtimeSinceStartup+20;
            while((!Player.AssistLocked||Mathf.Abs(Mathf.DeltaAngle(Player.transform.eulerAngles.y,0))<5f)&&Time.realtimeSinceStartup<assistDeadline)yield return null;
            if(!Player.AssistLocked||Mathf.Abs(Mathf.DeltaAngle(Player.transform.eulerAngles.y,0))<.5f){Debug.LogError("EMBER SMOKE FAIL: aim assist locked="+Player.AssistLocked+" yaw="+Player.transform.eulerAngles.y+" touch="+Player.TouchMode+" playing="+Playing);Application.Quit(82);yield break;}
            Renderer.SetDarkness(2);yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"24-deep-abyss.png"));Renderer.SetDarkness(1);hud.SetTouch(true);yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"20-mobile-assist.png"));Player.SetAimAssist(false);Pool.ResetAll();
            if(BuyShop(0)){Debug.LogError("EMBER SMOKE FAIL: shop in active run");Application.Quit(83);yield break;}
            Die("VOID");if(Playing||Vitality.Hp!=0){Debug.LogError("EMBER SMOKE FAIL: void bypasses vitality");Application.Quit(56);yield break;}
            hud.OpenSmokeWorkshop();yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"21-workshop.png"));var rankingRoundTrip=JsonUtility.FromJson<EmberProfile>(JsonUtility.ToJson(Profile));if(rankingRoundTrip==null||rankingRoundTrip.topRuns.Length!=Profile.topRuns.Length||rankingRoundTrip.topRuns[0].score!=Profile.topRuns[0].score||!hud.VerifySmokeRanking()){Debug.LogError("EMBER SMOKE FAIL: ranking panel");Application.Quit(89);yield break;}yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"25-ranking.png"));hud.OpenSmokeWorkshop();
            if(Profile.Discovered<=0||!hud.VerifySmokeCodex(false)){Debug.LogError("EMBER SMOKE FAIL: codex discovery");Application.Quit(97);yield break;}yield return new WaitForEndOfFrame();yield return new WaitForEndOfFrame();if(!hud.VerifySmokeBestiaryPixels()){Debug.LogError("EMBER SMOKE FAIL: visible bestiary model pixels");Application.Quit(97);yield break;}CaptureFrame(Path.Combine(directory,"30-bestiary.png"));if(Profile.Achievements<=0||!hud.VerifySmokeCodex(true)){Debug.LogError("EMBER SMOKE FAIL: achievements");Application.Quit(98);yield break;}yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"31-achievements.png"));Debug.Log("EMBER CODEX PASS: real kill counts, achievements, title and JSON save roundtrip");hud.OpenSmokeWorkshop();
            hud.OpenSmokeCores();
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"119-forge-cores.png"));
            int balance=Profile.credits,lifetime=Profile.experience;
            hud.OpenSmokeSigils();
            if(!SelectSigil(1)||Profile.credits!=balance-EmberProfile.SigilPrice(1)||Profile.experience!=lifetime){
                Debug.LogError("EMBER SMOKE FAIL: sigil purchase");Application.Quit(128);yield break;
            }
            hud.OpenSmokeSigils();yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"34-sigils.png"));
            int currency=Profile.credits,cost=Profile.ShopCost(0);
            if(!BuyShop(0)||Profile.credits!=currency-cost){Debug.LogError("EMBER SMOKE FAIL: workshop purchase");Application.Quit(84);yield break;}
            Restart();if(Vitality.Hp!=115||Vitality.Capacity!=115||Relics.Rerolls!=2){Debug.LogError("EMBER SMOKE FAIL: upgrade applied to next run");Application.Quit(85);yield break;}
            Die("QA");int normalRecords=Profile.topRuns.Length;hud.ScreenState("","",true);
            if(!hud.VerifySmokeRunOptions()){Debug.LogError("EMBER SMOKE FAIL: run selector");Application.Quit(105);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"32-ritual-select.png"));
            Restart();if(RunMode!=RunOptions.Rush||RunDifficulty!=1||SetRunOptions(0,0)){Debug.LogError("EMBER SMOKE FAIL: immutable run identity");Application.Quit(106);yield break;}
            // Advance the actual encounter director on the normal entry path.
            director.Tick(4.1f);if(!Pool.ActiveBoss||Pool.ActiveBoss.Kind!=EnemyKind.VeilBoss){Debug.LogError("EMBER SMOKE FAIL: ritual first boss");Application.Quit(107);yield break;}
            EnemyContact(Player.transform.position,34);if(Vitality.Hp!=72){Debug.LogError("EMBER SMOKE FAIL: Groza damage "+Vitality.Hp);Application.Quit(108);yield break;}
            RegisterKill(true,EnemyKind.VeilBoss);Pool.ResetAll();director.Tick(5);director.Tick(13);if(!Pool.ActiveBoss||Pool.ActiveBoss.Kind!=EnemyKind.OracleBoss){Debug.LogError("EMBER SMOKE FAIL: ritual second boss");Application.Quit(109);yield break;}
            GameTime=13;hud.Tick(GameTime,CurrentRecord);yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"33-ritual-arena.png"));
            if(state==State.PerkChoice)SelectPerk(Relics.OfferedAt(0));Die("QA");if(Profile.topRuns.Length!=normalRecords||Profile.Records(1,1).Length!=1){Debug.LogError("EMBER SMOKE FAIL: isolated ranking state="+state+" normal="+Profile.topRuns.Length+"/"+normalRecords+" variants="+Profile.Records(1,1).Length);Application.Quit(110);yield break;}
            var modesRoundTrip=JsonUtility.FromJson<EmberProfile>(JsonUtility.ToJson(Profile));if(modesRoundTrip.Records(1,1).Length!=1){Debug.LogError("EMBER SMOKE FAIL: mode save");Application.Quit(111);yield break;}
            SetRunOptions(RunOptions.Daily,2);Restart();int seed=Random.Seed;Die("QA");Restart();if(seed!=Random.Seed||RunDifficulty!=2){Debug.LogError("EMBER SMOKE FAIL: daily seed");Application.Quit(112);yield break;}
            Debug.Log("EMBER MODES PASS: UI selector, actual two-boss rotation, damage scales, immutable mode, separated ranking and JSON, daily seed");
            Die("QA");SetRunOptions(0,0);if(!hud.VerifySmokeHeroPanel(1,false)){Debug.LogError("EMBER SMOKE FAIL: class equip");Application.Quit(113);yield break;}
            Restart();if(RunHero!=1||HeroRules.Speed(RunHero)!=1.12f||EquipHero(0)){Debug.LogError("EMBER SMOKE FAIL: class identity");Application.Quit(114);yield break;}
            Player.SetSafeArena(false);Player.Body.enabled=false;Player.transform.position=new Vector3(40,-8,0);Player.Body.enabled=true;
            if(!Player.EnsureArenaPosition()||!Player.SafeArena||Player.GuardVisible||Player.transform.position.y<0||Player.transform.position.magnitude>23){Debug.LogError("EMBER SMOKE FAIL: hidden boundary recovery");Application.Quit(115);yield break;}
            Player.SetSafeArena(true);GameTime=14;Die("QA");if(Profile.Records(0,0,0,1).Length!=1){Debug.LogError("EMBER SMOKE FAIL: hero ranking");Application.Quit(116);yield break;}
            // Run the real class picker and the gameplay entry point for every V3 class.
            // Smoke mode intentionally mutates only the in-memory profile.
            Profile.credits=0;for(int id=2;id<HeroRules.Count;id++)Profile.credits+=HeroRules.Cost(id);Profile.achievementMask=(1<<ArenaCodex.AchievementCount)-1;
            for(int hero=2;hero<HeroRules.Count;hero++){
                int prior=Profile.credits;
                if(!hud.VerifySmokeHeroPanel(hero,true)||Profile.credits!=prior-HeroRules.Cost(hero)){Debug.LogError("EMBER SMOKE FAIL: hero purchase and menu "+hero);Application.Quit(117);yield break;}
                yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"34-hero-"+hero+".png"));
                Restart();if(RunHero!=hero||Player.Weapon.Mode!=HeroRules.StartForm(hero)||Vitality.Capacity!=Profile.StartingHp+HeroRules.Hp(hero)||Relics.WardReady!=(Profile.StartingWard||HeroRules.Ward(hero))){Debug.LogError("EMBER SMOKE FAIL: hero starter "+hero);Application.Quit(118);yield break;}
                if(hero==4){EnemyContact(Player.transform.position,34);int beforeHeal=Vitality.Hp;RegisterKill();if(Vitality.Hp!=beforeHeal+2){Debug.LogError("EMBER SMOKE FAIL: reaper heal");Application.Quit(119);yield break;}}
                if(hero==6){int beforeGem=Rules.Gems;CollectGem(Player.transform.position);if(Rules.Gems!=beforeGem+2){Debug.LogError("EMBER SMOKE FAIL: alchemist gem");Application.Quit(120);yield break;}if(state==State.PerkChoice)SelectPerk(Relics.OfferedAt(0));}
                GameTime=15;Die("QA");if(Profile.Records(0,0,0,hero).Length!=1){Debug.LogError("EMBER SMOKE FAIL: hero ranking "+hero);Application.Quit(121);yield break;}
            }
            var restoredHero=JsonUtility.FromJson<EmberProfile>(JsonUtility.ToJson(Profile));restoredHero.Repair();
            if(restoredHero.selectedHero!=6||!restoredHero.HeroUnlocked(2)||!restoredHero.HeroUnlocked(6)||restoredHero.Records(0,0,0,6).Length!=1){Debug.LogError("EMBER SMOKE FAIL: class JSON save");Application.Quit(122);yield break;}
            Debug.Log("EMBER V3 HERO PASS: all six class panels, purchase, starter form/HP/ward, reaper heal, alchemist gem, immutable run, guard hidden recovery, isolated record and JSON");
            Debug.Log("EMBER MOBILE PASS: safe edge, automatic target acquisition, shop enforced and persistent heart applied");
            Debug.Log("EMBER vitality PASS: dash, health 100/66/11/51/0, iframe, boss recovery, full restart, void");
            Restart();Pool.ResetAll();
            if(!Pool.SpawnEnemy(EnemyKind.TideLord,Player.transform.position+Player.transform.forward*9+Vector3.up*2.2f)){
                Debug.LogError("EMBER SMOKE FAIL: tide pool");Application.Quit(127);yield break;
            }
            var tide=Pool.ActiveBoss;
            for(int i=0;i<100&&!tide.WindingUp;i++)tide.Tick(.04f);
            var pearl=Array.Find(tide.GetComponentsInChildren<EnemyHitbox>(),b=>b.isWeakPoint);
            if(!tide.WindingUp||!pearl){Debug.LogError("EMBER SMOKE FAIL: undertow ritual");Application.Quit(128);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"35-leviathan.png"));
            tide.WeaponHit(FocusMode.EmberStar,1,pearl,tide.Aim);
            float brandedHp=tide.HealthFraction;
            tide.WeaponHit(FocusMode.Daggers,1,pearl,tide.Aim);
            if(tide.WindingUp||brandedHp-tide.HealthFraction<1.4f*(1-brandedHp)){
                Debug.LogError("EMBER SMOKE FAIL: eye interrupt and brand");Application.Quit(129);yield break;
            }
            Debug.Log("EMBER TIDE PASS: ritual, weak spot and burst");
            // Run-local recipe: real cast from the evolved form, not simulated damage.
            Restart();Pool.ResetAll();
            for(int i=0;i<70&&Rules.Level<3;i++)Rules.Collect();
            if(Rules.Level<3){Debug.LogError("EMBER SMOKE FAIL: evolution base form unlock");Application.Quit(141);yield break;}
            Relics.Offer();if(!Relics.Choose(PerkKind.Quickfire)){Debug.LogError("EMBER SMOKE FAIL: evolution quickfire");Application.Quit(130);yield break;}
            Relics.Offer();if((Relics.EvolutionUnlocks(PerkKind.Echo)&(1<<(int)FocusMode.EmberStar))==0||!Relics.Choose(PerkKind.Echo)||!Player.Weapon.SelectMode(FocusMode.EmberStar)||!Player.Weapon.Evolved){Debug.LogError("EMBER SMOKE FAIL: evolution recipe");Application.Quit(131);yield break;}
            ObserveProgress();if(Diagnostics.FirstEvolution<0){Debug.LogError("EMBER SMOKE FAIL: evolution timing");Application.Quit(169);yield break;}
            Player.Weapon.Tick(.25f,true,false);
            hud.Tick(GameTime,CurrentRecord);
            if(Pool.ActiveDaggers!=6||!hud.VerifySmokeEvolution(EvolutionRules.Name(FocusMode.EmberStar))){Debug.LogError("EMBER SMOKE FAIL: evolved star shots / HUD, shots="+Pool.ActiveDaggers);Application.Quit(132);yield break;}
            float evolutionDeadline=Time.realtimeSinceStartup+2.5f;
            while(Pool.VisibleDaggers<6&&Time.realtimeSinceStartup<evolutionDeadline)yield return null;
            if(Pool.VisibleDaggers<6){Debug.LogError("EMBER SMOKE FAIL: evolved star visibility");Application.Quit(134);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"36-evolution.png"));
            Restart();if(Relics.EvolutionMask!=0||Player.Weapon.Evolved){Debug.LogError("EMBER SMOKE FAIL: stale evolution on restart");Application.Quit(133);yield break;}
            Debug.Log("EMBER EVOLUTION PASS: recipe preview, six real star shards, HUD and restart");
            // A live pact panel must not spend an ordinary offer just by opening or closing it.
            Relics.Offer();if(!Relics.Choose(PerkKind.Focus)){Debug.LogError("EMBER SMOKE FAIL: pact gift one");Application.Quit(135);yield break;}
            Relics.Offer();if(!Relics.Choose(PerkKind.Resonance)){Debug.LogError("EMBER SMOKE FAIL: pact gift two");Application.Quit(136);yield break;}
            Relics.Offer(PerkRandom);OpenPerks();
            if(!hud.VerifySmokePactPanel()||Relics.Picks!=2){Debug.LogError("EMBER SMOKE FAIL: pact option or return");Application.Quit(137);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"37-pacts.png"));
            if(!hud.VerifySmokePactSelect()||!Playing||Relics.Pact!=PactKind.Blood||Relics.Picks!=3){Debug.LogError("EMBER SMOKE FAIL: real pact choice");Application.Quit(138);yield break;}
            if(Relics.WardReady){Relics.AbsorbContact();Relics.Tick(2f);}
            int pactBefore=Vitality.Hp;EnemyContact(Player.transform.position,34);hud.Tick(GameTime,CurrentRecord);
            if(pactBefore-Vitality.Hp!=Relics.IncomingDamage(RunOptions.ContactDamage(34,RunDifficulty))||!hud.VerifySmokePactStatus()){Debug.LogError("EMBER SMOKE FAIL: pact damage price or status");Application.Quit(139);yield break;}
            Restart();if(Relics.Pact!=PactKind.None||Relics.MagicScale!=1f){Debug.LogError("EMBER SMOKE FAIL: pact survived restart");Application.Quit(140);yield break;}
            Debug.Log("EMBER PACT PASS: live choice, consumed one gift, damage penalty, HUD and restart");
            // Each class enters a fresh run and uses the real shared activation path.
            for(int hero=0;hero<HeroRules.Count;hero++){
                Die("QA");if(!EquipHero(hero)){Debug.LogError("EMBER SMOKE FAIL: ultimate class equip "+hero);Application.Quit(142);yield break;}
                Restart();if(Ultimate.Hero!=hero||Ultimate.Charge!=0||TryUltimate()){Debug.LogError("EMBER SMOKE FAIL: empty class power "+hero);Application.Quit(143);yield break;}
                CollectGem(Player.transform.position);if(Ultimate.Charge!=2){Debug.LogError("EMBER SMOKE FAIL: physical gem charge "+hero);Application.Quit(144);yield break;}
                if(state==State.PerkChoice)SelectPerk(Relics.OfferedAt(0));
                for(int i=0;i<17;i++)RegisterKill();
                if(!Ultimate.Ready||Ultimate.Charge!=100||Diagnostics.FirstReady<0||Relics.HuntDeaths!=0){Debug.LogError("EMBER SMOKE FAIL: ultimate charge "+hero);Application.Quit(145);yield break;}
                if(hero==1){Pause();if(TryUltimate()||Ultimate.Charge!=100){Debug.LogError("EMBER SMOKE FAIL: paused ultimate");Application.Quit(146);yield break;}BeginOrRestart();Dash.Begin();}
                if(hero==3&&Relics.WardReady){Relics.AbsorbContact();Relics.Tick(2f);}
                if(hero==4)Vitality.TakeHit(40);if(hero==0)for(int j=0;j<4;j++)Sanity.Hit(100);
                Pool.ResetAll();int ultimateHpBefore=Vitality.Hp;float sanityBefore=Sanity.Value;hud.Tick(GameTime,CurrentRecord);
                if(hero==2){yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"38-ultimate.png"));if(!hud.VerifySmokeUltimatePress()){Debug.LogError("EMBER SMOKE FAIL: ultimate mobile pointer");Application.Quit(147);yield break;}}
                else if(!TryUltimate()){Debug.LogError("EMBER SMOKE FAIL: ultimate activation "+hero);Application.Quit(148);yield break;}
                bool effect=hero==0?Mathf.Abs(Sanity.Value-Mathf.Min(100,sanityBefore+36))<.01f:hero==1?Dash.Recharge<=RiftStep.Duration&&Relics.Remaining(RelicKind.Haste)>0&&Relics.Remaining(RelicKind.Veil)>0:hero==2?Pool.ActiveDaggers==8:hero==3?Relics.WardReady&&Pool.ActiveDaggers==3:hero==4?Vitality.Hp==ultimateHpBefore+35&&Pool.ActiveDaggers==9:hero==5?Relics.Remaining(RelicKind.Gravity)>0:Pool.ActiveGems==6&&Relics.Remaining(RelicKind.Gravity)>0;
                if(!effect||Ultimate.Charge!=0||TryUltimate()||Diagnostics.FirstCast<0||!Ultimate.FeedbackActive(GameTime)||!Pool.VerifySmokeClassSigil(hero)){Debug.LogError("EMBER SMOKE FAIL: actual class effect or double spend "+hero);Application.Quit(149);yield break;}
                hud.Tick(GameTime,CurrentRecord);if(!hud.VerifySmokeClassCue()){Debug.LogError("EMBER SMOKE FAIL: class effect HUD "+hero);Application.Quit(249);yield break;}
                Player.View.transform.localRotation=Quaternion.Euler(15,0,0);yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"82-class-skill-"+hero+".png"));
                Restart();if(Ultimate.FeedbackActive(GameTime)||Ultimate.Charge!=0||Ultimate.Ready||Diagnostics.FirstReady>=0||Diagnostics.FirstCast>=0||Diagnostics.Frames!=0){Debug.LogError("EMBER SMOKE FAIL: stale class power");Application.Quit(150);yield break;}
            }
            Die("QA");
            if(!EquipHero(3)){Debug.LogError("EMBER SMOKE FAIL: awakening class");Application.Quit(151);yield break;}
            Restart();Pool.ResetAll();
            Relics.Offer();
            if(!Relics.Choose(PerkKind.Salt)){Debug.LogError("EMBER SMOKE FAIL: awakening gift");Application.Quit(151);yield break;}
            for(int j=0;j<17;j++)Ultimate.Kill(false);
            if(!TryUltimate()||Pool.ActiveDaggers!=5||!Relics.WardReady||SelectCore(1)){
                Debug.LogError("EMBER SMOKE FAIL: awakened salvo or mid-run purchase");Application.Quit(151);yield break;
            }
            hud.Tick(GameTime,CurrentRecord);
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"120-awakened-judgment.png"));
            Die("QA");EquipHero(6);
            Debug.Log("EMBER FORGE PASS: five awakened lances, ward and combat purchase guard");
            Debug.Log("EMBER ULTIMATE PASS: seven real effects and visual cues, physical gem charge, mobile pointer, pause and reset");
            // Spawn real mutations through the enemy pool, verify health, rewards and recycling.
            Restart();GameTime=125;Pool.ResetAll();
            var eliteOrigin=Player.transform.position+Player.transform.forward*9+Vector3.up*1.25f;
            if(!Pool.SpawnEnemy(EnemyKind.SkullI,eliteOrigin,EliteAffix.Carapace)){Debug.LogError("EMBER SMOKE FAIL: elite pool");Application.Quit(151);yield break;}
            var armored=FindAnyObjectByType<SkullEnemy>();
            if(!armored||armored.Mutation!=EliteAffix.Carapace||!armored.EliteMarkVisible){Debug.LogError("EMBER SMOKE FAIL: elite model");Application.Quit(152);yield break;}
            for(int i=0;i<28&&!armored.Armed;i++)armored.Tick(.05f);
            armored.Hit(1f,null,armored.Aim);
            if(!armored.Active||armored.HealthFraction<=0||armored.HealthFraction>=1){Debug.LogError("EMBER SMOKE FAIL: mutated health");Application.Quit(153);yield break;}
            int gemsBeforeElite=Pool.ActiveGems;armored.Hit(100,null,armored.Aim);
            if(armored.Active||Pool.ActiveGems<gemsBeforeElite+2||armored.Mutation!=EliteAffix.None||armored.EliteMarkVisible){Debug.LogError("EMBER SMOKE FAIL: elite reward or recycle");Application.Quit(154);yield break;}
            if(!Pool.SpawnEnemy(EnemyKind.SkullI,eliteOrigin)||!armored.Active||armored.Mutation!=EliteAffix.None){Debug.LogError("EMBER SMOKE FAIL: reused ordinary enemy");Application.Quit(155);yield break;}
            Pool.ResetAll();
            if(!Pool.SpawnEnemy(EnemyKind.SkullI,eliteOrigin-Player.transform.right*2,EliteAffix.Carapace)||!Pool.SpawnEnemy(EnemyKind.SkullII,eliteOrigin+Player.transform.right*2,EliteAffix.Frenzy)||!Pool.SpawnEnemy(EnemyKind.Spider,eliteOrigin,EliteAffix.Blood)||Pool.ActiveElites!=2){Debug.LogError("EMBER SMOKE FAIL: elite cap");Application.Quit(156);yield break;}
            hud.Tick(GameTime,CurrentRecord);if(!hud.VerifySmokeEliteStatus(2)){Debug.LogError("EMBER SMOKE FAIL: elite HUD");Application.Quit(157);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"39-elites.png"));
            Restart();GameTime=125;Pool.ResetAll();if(Relics.WardReady){Relics.AbsorbContact();Relics.Tick(2f);}
            int beforeBlood=Vitality.Hp;Pool.SpawnEnemy(EnemyKind.SkullI,Player.transform.position+Vector3.up*.83f,EliteAffix.Blood);var blood=FindAnyObjectByType<SkullEnemy>();
            if(!blood||blood.Mutation!=EliteAffix.Blood){Debug.LogError("EMBER SMOKE FAIL: blood mutation spawn");Application.Quit(158);yield break;}
            for(int i=0;i<28&&Vitality.Hp==beforeBlood;i++)blood.Tick(.05f);
            if(beforeBlood-Vitality.Hp!=RunOptions.ContactDamage(EliteRules.ContactDamage(34,EliteAffix.Blood),RunDifficulty)){Debug.LogError("EMBER SMOKE FAIL: actual elite contact damage "+(beforeBlood-Vitality.Hp));Application.Quit(159);yield break;}
            Restart();if(Pool.ActiveElites!=0){Debug.LogError("EMBER SMOKE FAIL: elite reset");Application.Quit(160);yield break;}
            Debug.Log("EMBER ELITE PASS: health, rewards, pool reuse, cap, readable marks, contact damage and reset");
            // Effects use no hitboxes, enemy registry or run-time random draws.
            Restart();Pool.ResetAll();Renderer.SetSanityEffects(true);bool oldMotion=Player.ReduceMotion;Player.SetReduceMotion(false);
            if(Relics.WardReady){Relics.AbsorbContact();Relics.Tick(2f);}
            EnemyContact(Player.transform.position,34);
            if(Sanity.Value>=100f){Debug.LogError("EMBER SMOKE FAIL: sanity actual damage");Application.Quit(161);yield break;}
            for(int i=0;i<600&&Sanity.Stage!=2;i++)Sanity.Advance(.05f,1f,true);
            Sanity.Advance(.05f,1f,true);Renderer.UpdateSanity(.05f,Sanity.TakePulse());
            if(!Renderer.VerifySmokePhantoms()||Pool.ActiveEnemies!=0||Pool.NearestEnemy(Player.transform.position)!=null||Sanity.MagnetScale!=.85f){Debug.LogError("EMBER SMOKE FAIL: isolated hallucination");Application.Quit(162);yield break;}
            for(int i=0;i<10;i++){Sanity.Advance(.05f,1f,true);Renderer.UpdateSanity(.05f,Sanity.TakePulse());}hud.Tick(GameTime,CurrentRecord);
            if(!hud.VerifySmokeSanity()){Debug.LogError("EMBER SMOKE FAIL: sanity HUD");Application.Quit(163);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"40-sanity.png"));
            if(!Renderer.VerifySmokePhantomInteractions()){Debug.LogError("EMBER SMOKE FAIL: interactive phantom dispel / bounded reward");Application.Quit(166);yield break;}
            Renderer.SetSanityEffects(false);
            if(Renderer.VisiblePhantoms!=0||Sanity.Stage!=2){Debug.LogError("EMBER SMOKE FAIL: effects toggle changes state");Application.Quit(164);yield break;}
            Renderer.SetSanityEffects(true);Player.SetReduceMotion(true);Renderer.UpdateSanity(.05f,true);
            if(Renderer.VisiblePhantoms!=0){Debug.LogError("EMBER SMOKE FAIL: low motion ghosts");Application.Quit(165);yield break;}
            Player.SetReduceMotion(oldMotion);Restart();
            if(Sanity.Value!=100f||Renderer.VisiblePhantoms!=0){Debug.LogError("EMBER SMOKE FAIL: sanity restart");Application.Quit(166);yield break;}
            Debug.Log("EMBER SANITY PASS: actual damage, isolated phantom, HUD, motion/toggle and reset");
            // World-space cosmic creatures are decoration, never enemies or arena geometry.
            Restart();Pool.ResetAll();
            bool observerSavedMotion=Player.ReduceMotion;Player.SetReduceMotion(true);
            var observerStill=watchers.SmokePose();GameTime=55;
            if(Quaternion.Angle(observerStill,watchers.SmokePose())>.01f){Debug.LogError("EMBER SMOKE FAIL: observer reduced motion");Application.Quit(167);yield break;}
            Player.SetReduceMotion(false);
            if(Quaternion.Angle(observerStill,watchers.SmokePose())<.2f||!watchers.VerifySmoke()||Pool.ActiveEnemies!=0){Debug.LogError("EMBER SMOKE FAIL: observer visibility, animation or bounds");Application.Quit(168);yield break;}
            hud.Tick(GameTime,CurrentRecord);CaptureFrame(Path.Combine(directory,"41-watchers.png"));
            if(!watchers.VerifySmokeSkyEye()){Debug.LogError("EMBER SMOKE FAIL: horizon gaze");Application.Quit(47);yield break;}Player.SetReduceMotion(true);if(!watchers.VerifySmokeSkyEye()){Debug.LogError("EMBER SMOKE FAIL: horizon reduced motion");Application.Quit(47);yield break;}Player.SetReduceMotion(observerSavedMotion);Restart();
            Debug.Log("EMBER WATCHER PASS: distant geometry, visible camera, no collider/light/enemy and static reduced motion");
            // Live game metrics use the same path as play; freeze at the actual pause UI.
            GameTime=59.99f;for(int sample=0;sample<12&&Playing;sample++)yield return null;
            if(!Playing||Diagnostics.PointsAt(0)<0||Diagnostics.Frames<10){Debug.LogError("EMBER SMOKE FAIL: local run observations");Application.Quit(170);yield break;}
            Pause();if(!hud.VerifySmokeStats()){Debug.LogError("EMBER SMOKE FAIL: diagnostic panel");Application.Quit(171);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"42-diagnostics.png"));
            BeginOrRestart();Restart();if(Diagnostics.PointsAt(0)>=0||Diagnostics.Frames!=0){Debug.LogError("EMBER SMOKE FAIL: stale diagnostics");Application.Quit(172);yield break;}
            Debug.Log("EMBER DIAGNOSTICS PASS: actual milestone, recent valid frames, pause card and reset");
            bool livingMotion=Player.ReduceMotion;int livingQuality=Renderer.Quality;
            Renderer.SetQuality(2);Player.SetReduceMotion(false);GameTime=18;float phaseBefore=livingArchitecture.SmokePhase();
            GameTime=19;if(phaseBefore<=0||Mathf.Abs(phaseBefore-livingArchitecture.SmokePhase())<.2f||!livingArchitecture.VerifySmoke()){Debug.LogError("EMBER SMOKE FAIL: living architecture mesh, visibility or pulse");Application.Quit(173);yield break;}
            Player.SetReduceMotion(true);if(livingArchitecture.SmokePhase()!=0){Debug.LogError("EMBER SMOKE FAIL: motion-safe architecture");Application.Quit(174);yield break;}
            Player.SetReduceMotion(false);Renderer.SetQuality(0);if(livingArchitecture.SmokePhase()!=0){Debug.LogError("EMBER SMOKE FAIL: low quality architecture");Application.Quit(175);yield break;}
            Renderer.SetQuality(2);GameTime=23;livingArchitecture.SmokePhase();hud.Tick(GameTime,CurrentRecord);
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"43-living-cathedral.png"));
            Player.SetReduceMotion(livingMotion);Renderer.SetQuality(livingQuality);Restart();
            Debug.Log("EMBER LIVING CATHEDRAL PASS: single mesh, safe radius, pulse, camera and motion-safe presets");
            if(!Bell.HasVoices||!Bell.HasArt){Debug.LogError("EMBER SMOKE FAIL: missing voices or sigil shader");Application.Quit(174);yield break;}
            if(!Bell.VerifyAltarArt()||!Powerups.VerifyRelicArt()){Debug.LogError("EMBER SMOKE FAIL: authored altar or relic assets");Application.Quit(213);yield break;}
            Debug.Log("EMBER RITUAL ART PASS: imported six authored meshes and atlases, distinct renderers, no added lights or colliders");
            Player.SetAimAssist(false);
            for(int path=1;path<=2;path++){
                Restart();GameTime=BellRitual.First;Bell.Tick(GameTime);
                if(!Bell.Showing(0)){Debug.LogError("EMBER SMOKE FAIL: no first seal");Application.Quit(175);yield break;}
                if(path==1){
                    var altar=Bell.Position(0);var direction=new Vector3(altar.x,0,altar.z).normalized;
                    Player.Body.enabled=false;Player.transform.position=altar-direction*4+Vector3.up*.12f;Player.Body.enabled=true;
                    Player.transform.rotation=Quaternion.LookRotation(direction);Player.View.transform.localRotation=Quaternion.Euler(8,0,0);Physics.SyncTransforms();
                    hud.Tick(GameTime,CurrentRecord);CaptureFrame(Path.Combine(directory,"61-authored-altar.png"));
                }
                SmokeVisitSeal(0);
                if(Bell.Showing(0)||!Bell.Showing(1)||!Bell.Showing(2)){Debug.LogError("EMBER SMOKE FAIL: fork");Application.Quit(176);yield break;}
                if(path==1){
                    hud.Tick(GameTime,CurrentRecord);
                    if(!hud.VerifySmokeCaptionLayout()){Debug.LogError("EMBER SMOKE FAIL: caption geometry or jump pointer");Application.Quit(181);yield break;}
                    Debug.Log("EMBER CAPTIONS PASS: four touch layouts, safe cutout, text fit, edge warning, calls with voice and jump routing");
                    yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"44-bell-fork.png"));
                }
                int sealXP=Rewards.Earned;
                Vitality.TakeHit(35);int woundedHp=Vitality.Hp;
                SmokeVisitSeal(path);
                if(Rewards.Earned!=sealXP+BellRitual.Bonus||Bell.Showing(1)||Bell.Showing(2)||Bell.Rules.Count!=1){
                    Debug.LogError("EMBER SMOKE FAIL: seal reward");Application.Quit(177);yield break;
                }
                if(path==1&&(Vitality.Hp<=woundedHp||Relics.Remaining(RelicKind.Veil)<=0||Bell.Rules.Shots!=0)){
                    Debug.LogError("EMBER SMOKE FAIL: shelter");Application.Quit(178);yield break;
                }
            }
            Pool.ResetAll();Pool.SpawnEnemy(EnemyKind.SkullI,Player.transform.position+Vector3.forward*5+Vector3.up*1.6f);
            var bellTarget=FindAnyObjectByType<SkullEnemy>();
            if(bellTarget)for(int i=0;i<22;i++)bellTarget.Tick(.05f);
            GameTime+=.32f;Bell.Tick(GameTime);
            if(!bellTarget||Pool.ActiveDaggers!=2||Bell.Rules.Shots!=10){Debug.LogError("EMBER SMOKE FAIL: swarm pair");Application.Quit(179);yield break;}
            Die("QA");hud.OpenSmokeWorkshop();
            if(!JsonUtility.FromJson<EmberProfile>(JsonUtility.ToJson(Profile)).KnowsVerse(4)||!hud.VerifyBellCodex()){
                Debug.LogError("EMBER SMOKE FAIL: chronicle");Application.Quit(180);yield break;
            }
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"45-chronicle.png"));
            Debug.Log("EMBER BELL PASS: shader, voices, both paths, protection, homing pair, chronicle");
            if(!hud.VerifyEchoPreview()){Debug.LogError("EMBER SMOKE FAIL: profile preview or cancel");Application.Quit(184);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"46-echo-transfer.png"));
            if(!hud.VerifyEchoRestore()){Debug.LogError("EMBER SMOKE FAIL: profile import or rollback");Application.Quit(185);yield break;}
            Restart();
            if(ExportEcho()!=null||PreviewEcho(smokeRollback,out _)){Debug.LogError("EMBER SMOKE FAIL: profile transfer mid-run");Application.Quit(186);yield break;}
            Debug.Log("EMBER TRANSFER PASS: corrupt input, preview, cancel, restore, rollback and active run guard");
            // Fixed close-up of three distinct existing enemies, with real ground contact.
            // No new enemy IDs or save schema changes; compare high with the low preset.
            Renderer.SetQuality(2);Renderer.SetNightContext(true);Renderer.SetDarkness(1);
            if(!Renderer.VerifySmokeVisualDepth()||Assets.SquidShell.vertexCount<1400||Assets.SpiderShell.vertexCount<1100||
                Assets.OracleShell.vertexCount<1400||!Assets.ContactShadow||!Assets.ContactQuad||Assets.ContactQuad.vertexCount!=4||
                !Assets.RelicBone.mainTexture||Assets.RelicBone.mainTexture.width<(Application.isMobilePlatform?1024:2048)||!Assets.Metal.mainTexture||Assets.Metal.mainTexture.width<1024){
                Debug.LogError("EMBER SMOKE FAIL: visual-depth budget, texture or mesh");Application.Quit(189);yield break;
            }
            Pool.ResetAll();Player.ResetPlayer();Player.SetAimAssist(false);
            if(!Pool.SpawnEnemy(EnemyKind.Spider,new Vector3(-2.2f,.72f,6f))||
               !Pool.SpawnEnemy(EnemyKind.Maw,new Vector3(0,.77f,5.6f))||
               !Pool.SpawnEnemy(EnemyKind.Wraith,new Vector3(2.2f,2.1f,6f))){
                Debug.LogError("EMBER SMOKE FAIL: visual fixture");Application.Quit(190);yield break;
            }
            var visualEnemies=FindObjectsByType<EnemyBase>(FindObjectsSortMode.None);
            foreach(var e in visualEnemies)for(int i=0;i<30&&!e.Armed;i++)e.Tick(.05f);
            int contacts=0;foreach(var e in visualEnemies)if(e.VerifySmokeContact())contacts++;
            if(contacts!=3){Debug.LogError("EMBER SMOKE FAIL: ground contact "+contacts);Application.Quit(191);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"47-visual-depth-high.png"));
            if(!Renderer.VerifySmokeHdrQuality()){Debug.LogError("EMBER SMOKE FAIL: HDR buffer or native resolution");Application.Quit(196);yield break;}
            Renderer.SetHdr(true);Renderer.SetQuality(2);
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"50-hdr-fp16.png"));
            Renderer.SetHdr(false);
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"51-sdr-reference.png"));
            Renderer.SetHdr(true);
            Debug.Log("EMBER HDR PASS: real FP16 scene buffer, tone-map presentation, SDR toggle, low fallback and native resolution budgets");
            Renderer.SetQuality(0);foreach(var e in visualEnemies)if(!e.VerifySmokeContact()){Debug.LogError("EMBER SMOKE FAIL: low quality contact");Application.Quit(192);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"48-visual-depth-low.png"));
            if(!Renderer.VerifySmokeColorGrade()){Debug.LogError("EMBER SMOKE FAIL: cinematic color grade");Application.Quit(197);yield break;}
            if(!Renderer.VerifySmokePostEffects()){Debug.LogError("EMBER SMOKE FAIL: URP post-processing profiles");Application.Quit(235);yield break;}
            Debug.Log("EMBER URP POST PASS: camera, volume, bloom pyramid, HDR tonemapping and quality fallback");
            Debug.Log("EMBER COLOR GRADE PASS: high/medium/low grading, desktop selective glow, mobile bloom bypass and dynamic abyss/ember tone");
            Renderer.SetQuality(2);yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"52-color-grade-high.png"));
            Renderer.SetQuality(0);yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"53-color-grade-low.png"));
            Renderer.SetQuality(2);Pool.ResetAll();
            if(!ArenaDressing.Verify(transform)){Debug.LogError("EMBER SMOKE FAIL: cathedral field dressing");Application.Quit(193);yield break;}
            Debug.Log("EMBER DRESSING PASS: 12 woven banners, 8 suspended chain reliquaries, 36 low floor fragments, 12 floor fractures, batched and collider/light free");
            Debug.Log("EMBER VISUAL DEPTH PASS: shared smooth meshes, 2K PC skull / 1K mobile texture budget, pixel budget, three contacts on high/low, one real shadow key");
            if(!Pool.VerifySmokeSolidBodies()){Debug.LogError("EMBER SMOKE FAIL: solid player and enemy bodies");Application.Quit(194);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"49-solid-bodies.png"));
            if(!Pool.VerifySmokeProjectileCollision()){Debug.LogError("EMBER SMOKE FAIL: opposing projectile interception");Application.Quit(195);yield break;}
            Debug.Log("EMBER COLLISION BODIES PASS: swept hero capsule, separate coincident enemies, opposing projectile hit with no duplicate reward");
            // Actual authored Blender assets, not a declaration based only on source files.
            if(!Pool.VerifySmokeNightmareArt()||!Assets.VerifyBlenderArt()||!ArenaBlenderColumns.Verify(transform)){Debug.LogError("EMBER SMOKE FAIL: Blender authored mesh or texture failed to load");Application.Quit(198);yield break;}
            Pool.ResetAll();Player.ResetPlayer();Player.SetAimAssist(false);Renderer.SetQuality(2);Renderer.SetDarkness(0);
            Player.View.transform.localRotation=Quaternion.Euler(-10,0,0);
            yield return new WaitForEndOfFrame();Player.View.transform.localRotation=Quaternion.Euler(-10,0,0);CaptureFrame(Path.Combine(directory,"54-blender-cathedral.png"));
            // Show complete, armed enemies in a controlled QA lineup; only the
            // test's positioning overrides motion, never the runtime behavior.
            Pool.ResetAll();Player.ResetPlayer();GameTime=125;
            if(!Pool.SpawnEnemy(EnemyKind.Squid,new Vector3(-2.65f,2.1f,6.7f))||!Pool.SpawnEnemy(EnemyKind.Spider,new Vector3(0,.72f,5.6f),EliteAffix.Carapace)||!Pool.SpawnEnemy(EnemyKind.OracleBoss,new Vector3(2.65f,2.1f,6.7f))){Debug.LogError("EMBER SMOKE FAIL: Blender enemy lineup spawn");Application.Quit(199);yield break;}
            var authoredEnemies=FindObjectsByType<EnemyBase>(FindObjectsSortMode.None);
            foreach(var e in authoredEnemies)for(int i=0;i<32&&!e.Armed;i++)e.Tick(.05f);
            if(authoredEnemies.Length!=3||Array.Exists(authoredEnemies,e=>!e.Armed)){Debug.LogError("EMBER SMOKE FAIL: Blender enemy lineup arming");Application.Quit(200);yield break;}
            foreach(var e in authoredEnemies){Vector3 p=e.Kind==EnemyKind.Squid?new Vector3(-2.65f,2.1f,6.7f):e.Kind==EnemyKind.Spider?new Vector3(0,.72f,5.6f):new Vector3(2.65f,2.1f,6.7f);e.transform.position=p;e.transform.rotation=Quaternion.LookRotation(new Vector3(-p.x,0,-p.z));}
            hud.Tick(GameTime,CurrentRecord);CaptureFrame(Path.Combine(directory,"55-blender-enemies.png"));
            Pool.ResetAll();GameTime=125;
            if(!Pool.SpawnEnemy(EnemyKind.Spider,new Vector3(-1.7f,.72f,5.5f),EliteAffix.Frenzy)||!Pool.SpawnEnemy(EnemyKind.SkullI,new Vector3(1.7f,1.3f,5.5f),EliteAffix.Blood)){Debug.LogError("EMBER SMOKE FAIL: elite art fixture");Application.Quit(201);yield break;}
            var eliteArt=FindObjectsByType<EnemyBase>(FindObjectsSortMode.None);
            foreach(var e in eliteArt)for(int i=0;i<32&&!e.Armed;i++)e.Tick(.05f);
            if(eliteArt.Length!=2||Array.Exists(eliteArt,e=>!e.Armed||e.Mutation==EliteAffix.None)){Debug.LogError("EMBER SMOKE FAIL: live elite art");Application.Quit(202);yield break;}
            foreach(var e in eliteArt){Vector3 p=e.Kind==EnemyKind.Spider?new Vector3(-1.7f,.72f,5.5f):new Vector3(1.7f,1.3f,5.5f);e.transform.position=p;e.transform.rotation=Quaternion.LookRotation(new Vector3(-p.x,0,-p.z));}
            hud.Tick(GameTime,CurrentRecord);CaptureFrame(Path.Combine(directory,"56-blender-elites.png"));
            Debug.Log("EMBER BLENDER ART PASS: three authored enemy shells and glyph meshes, imported texture atlases, 12 batched cathedral columns, actual armed enemy lineup");
            Pool.ResetAll();
            // Identical floor geometry in the two presentations. In the new
            // open variant, put one armed target on each cardinal heading.
            if(!Presentation.HasBasaltPbr){Debug.LogError("EMBER SMOKE FAIL: missing basalt PBR material or maps");Application.Quit(209);yield break;}
            Debug.Log("EMBER BASALT PASS: native material and three texture references");
            Player.ResetPlayer();var originalFloorCollider=Arena.GetComponent<MeshCollider>();Presentation.SetMode(1);
            yield return new WaitForEndOfFrame(); // Let LateUpdate hide the cathedral-only atmosphere before capturing.
            Pool.ResetAll();
            if(!Presentation.VerifySmoke(true)){Debug.LogError("EMBER SMOKE FAIL: open arena presentation");Application.Quit(203);yield break;}
            // Exercise the real mobile controller in eight directions, not only camera sightlines.
            bool priorGuard=Player.GuardVisible;Player.SetSafeArena(false);
            if(!Player.TouchMode||!Player.SafeArena){Debug.LogError("EMBER SMOKE FAIL: open arena motion mode");Application.Quit(209);yield break;}
            for(int i=0;i<8;i++){
                Player.ResetPlayer();Player.transform.rotation=Quaternion.Euler(0,i*45f,0);Physics.SyncTransforms();
                Vector3 heading=Player.transform.forward;Player.TouchMove=Vector2.up;
                for(int j=0;j<48;j++)Player.Tick(1f/60f);
                Vector3 travel=Player.transform.position;travel.y=0;
                if(Vector3.Dot(travel,heading)<1.5f||travel.magnitude>MobileAssistRules.SafeRadius+.08f||!Playing){Debug.LogError("EMBER SMOKE FAIL: open arena traversal "+i);Application.Quit(210);yield break;}
                Player.ResetPlayer();Player.Body.enabled=false;Player.transform.position=heading*(MobileAssistRules.SafeRadius-.12f)+Vector3.up*.15f;Player.transform.rotation=Quaternion.Euler(0,i*45f,0);Player.Body.enabled=true;Physics.SyncTransforms();Player.TouchMove=Vector2.up;
                for(int j=0;j<32;j++)Player.Tick(1f/60f);
                var edge=Player.transform.position;edge.y=0;
                if(!Playing||edge.magnitude>MobileAssistRules.SafeRadius+.08f||edge.magnitude<MobileAssistRules.SafeRadius-.5f){Debug.LogError("EMBER SMOKE FAIL: open arena rim "+i);Application.Quit(211);yield break;}
            }
            foreach(float sign in new[]{-1f,1f}){
                Player.ResetPlayer();Player.Body.enabled=false;Player.transform.position=new Vector3(MobileAssistRules.SafeRadius-.2f,.15f,0);Player.Body.enabled=true;Physics.SyncTransforms();Player.TouchMove=Vector2.up;
                for(int j=0;j<60;j++){var radial=Player.transform.position;radial.y=0;Player.transform.rotation=Quaternion.LookRotation(Vector3.Cross(Vector3.up,radial).normalized*sign);Player.Tick(1f/60f);}
                var arc=Player.transform.position;arc.y=0;
                if(!Playing||arc.magnitude>MobileAssistRules.SafeRadius+.08f||Mathf.Abs(arc.z)<2f||arc.z*sign>=0){Debug.LogError("EMBER SMOKE FAIL: open arena tangent travel");Application.Quit(212);yield break;}
            }
            Player.ResetPlayer();Player.SetSafeArena(priorGuard);Pool.ResetAll();Physics.SyncTransforms();
            Debug.Log("EMBER OPEN MOTION PASS: actual mobile controller eight headings, hidden guard, both rim arcs");
            var headings=new[]{0f,90f,180f,270f};
            foreach(float angle in headings){Vector3 p=Quaternion.Euler(0,angle,0)*Vector3.forward*8+Vector3.up*1.1f;if(!Pool.SpawnEnemy(EnemyKind.SkullI,p)){Debug.LogError("EMBER SMOKE FAIL: open arena cardinal target spawn");Application.Quit(204);yield break;}}
            var cardinal=FindObjectsByType<EnemyBase>(FindObjectsSortMode.None);
            if(cardinal.Length!=4){Debug.LogError("EMBER SMOKE FAIL: open arena target count");Application.Quit(205);yield break;}
            foreach(var e in cardinal)for(int i=0;i<32&&!e.Armed;i++)e.Tick(.05f);
            if(Array.Exists(cardinal,e=>!e.Armed)){Debug.LogError("EMBER SMOKE FAIL: open arena target armed");Application.Quit(206);yield break;}
            for(int i=0;i<headings.Length;i++){Vector3 p=Quaternion.Euler(0,headings[i],0)*Vector3.forward*8+Vector3.up*1.1f;cardinal[i].transform.SetPositionAndRotation(p,Quaternion.LookRotation(new Vector3(-p.x,0,-p.z)));}
            for(int i=0;i<headings.Length;i++){
                Player.transform.rotation=Quaternion.Euler(0,headings[i],0);Player.View.transform.localRotation=Quaternion.identity;
                var viewport=Player.View.WorldToViewportPoint(cardinal[i].Aim);
                if(viewport.z<=0||viewport.x<.42f||viewport.x>.58f||!Presentation.VerifySmoke(true)||Arena.GetComponent<MeshCollider>()!=originalFloorCollider){Debug.LogError("EMBER SMOKE FAIL: open arena heading "+headings[i]);Application.Quit(207);yield break;}
                hud.Tick(GameTime,CurrentRecord);CaptureFrame(Path.Combine(directory,(57+i)+"-open-arena-"+headings[i]+".png"));
            }
            // Compare the three actual Open fog settings at identical camera and target positions.
            Player.ResetPlayer();Pool.ResetAll();Physics.SyncTransforms();var fogTargets=new[]{new Vector3(-1.05f,1.1f,3.8f),new Vector3(1.65f,1.1f,8f)};
            foreach(var pos in fogTargets)if(!Pool.SpawnEnemy(EnemyKind.SkullI,pos)){Debug.LogError("EMBER SMOKE FAIL: fog fixture spawn");Application.Quit(214);yield break;}
            var fogEnemies=FindObjectsByType<EnemyBase>(FindObjectsSortMode.None);
            if(fogEnemies.Length!=2){Debug.LogError("EMBER SMOKE FAIL: fog fixture enemies");Application.Quit(215);yield break;}
            for(int i=0;i<fogEnemies.Length;i++){var e=fogEnemies[i];for(int j=0;j<32&&!e.Armed;j++)e.Tick(.05f);e.transform.SetPositionAndRotation(fogTargets[i],Quaternion.LookRotation(new Vector3(-fogTargets[i].x,0,-fogTargets[i].z)));}
            Renderer.SetNightContext(true);Renderer.SetHdr(true);float lastOpenDensity=0;
            for(int preset=0;preset<3;preset++){
                Renderer.SetDarkness(preset);
                if(!Presentation.VerifySmoke(true)||RenderSettings.fogDensity<=lastOpenDensity){Debug.LogError("EMBER SMOKE FAIL: real open atmosphere preset "+preset);Application.Quit(216);yield break;}
                lastOpenDensity=RenderSettings.fogDensity;hud.Tick(GameTime,CurrentRecord);CaptureFrame(Path.Combine(directory,(62+preset)+"-open-fog-"+preset+".png"));
            }
            Renderer.SetHdr(false);if(!Presentation.VerifySmoke(true)){Debug.LogError("EMBER SMOKE FAIL: open atmosphere SDR");Application.Quit(217);yield break;}
            CaptureFrame(Path.Combine(directory,"65-open-fog-sdr.png"));Renderer.SetHdr(true);
            Pool.ResetAll();Powerups.Reset();Powerups.Place(RelicKind.Veil,new Vector3(-1.3f,0,3.8f));Powerups.Place(RelicKind.Haste,new Vector3(0,0,3.8f));Powerups.Place(RelicKind.Gravity,new Vector3(1.3f,0,3.8f));
            Renderer.SetDarkness(1);Player.View.transform.localRotation=Quaternion.Euler(12,0,0);hud.Tick(GameTime,CurrentRecord);CaptureFrame(Path.Combine(directory,"66-authored-relics.png"));Powerups.Reset();
            // Capture the real pooled pickup flashes at a consistent viewing distance.
            Pool.RelicBurst(new Vector3(-1.3f,1.3f,3.8f),RelicKind.Veil);
            Pool.RelicBurst(new Vector3(0,1.3f,3.8f),RelicKind.Haste);
            Pool.RelicBurst(new Vector3(1.3f,1.3f,3.8f),RelicKind.Gravity);
            CaptureFrame(Path.Combine(directory,"74-relic-bursts.png"));
            if(!Renderer.VerifySmokeOptics()){Debug.LogError("EMBER SMOKE FAIL: shot location, bloom response or reduced motion");Application.Quit(237);yield break;}
            Debug.Log("EMBER OPTICS PASS: projected muzzle and hit, bounded bloom, reduced motion reset");
            if(!Pool.VerifySmokeImpactLight()){Debug.LogError("EMBER SMOKE FAIL: pooled impact light and quality budgets");Application.Quit(236);yield break;}
            Debug.Log("EMBER IMPACT LIGHT PASS: pooled light, color, fade, low quality and reduced motion");
            Debug.Log("EMBER RELIC BURST PASS: three pooled pickup effects");
            Debug.Log("EMBER OPEN FOG PASS: all three real presets, HDR/SDR, same scene, authored relics");
            ResetRun();Presentation.SetMode(2);Player.ResetPlayer();Pool.ResetAll();Physics.SyncTransforms();Renderer.SetDarkness(1);
            if(!Presentation.VerifySmokeSunken()||Arena.GetComponent<MeshCollider>()!=originalFloorCollider){Debug.LogError("EMBER SMOKE FAIL: sunken city geometry or guard");Application.Quit(252);yield break;}
            if(!Pool.SpawnEnemy(EnemyKind.SkullI,new Vector3(-1,1.1f,5))){Debug.LogError("EMBER SMOKE FAIL: sunken city spawn");Application.Quit(253);yield break;}
            var drownedTarget=FindAnyObjectByType<EnemyBase>();for(int i=0;i<32&&drownedTarget&&!drownedTarget.Armed;i++)drownedTarget.Tick(.05f);
            if(!drownedTarget||!drownedTarget.Armed){Debug.LogError("EMBER SMOKE FAIL: sunken city combat");Application.Quit(254);yield break;}
            drownedTarget.transform.position=new Vector3(-1,1.1f,5);Player.transform.rotation=Quaternion.identity;Player.View.transform.localRotation=Quaternion.identity;hud.Tick(GameTime,CurrentRecord);
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"83-sunken-city-combat.png"));
            Renderer.SetDarkness(0);Player.transform.rotation=Quaternion.Euler(0,90,0);hud.Tick(GameTime,CurrentRecord);yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"84-sunken-city-ruins.png"));Renderer.SetDarkness(1);
            Debug.Log("EMBER SUNKEN CITY PASS: three batched meshes, authored Blender pillars, textured arches, floor ripple marks, same collider and live target");
            Pool.ResetAll();Player.ResetPlayer();Presentation.SetMode(0);if(!Presentation.VerifySmoke(false)||Arena.GetComponent<MeshCollider>()!=originalFloorCollider){Debug.LogError("EMBER SMOKE FAIL: cathedral style restore");Application.Quit(208);yield break;}
            Debug.Log("EMBER OPEN ARENA PASS: four cardinal target views, same physical floor and guard, reversible cathedral presentation");Pool.ResetAll();

            // Exercise the real render path, actual movement input and forecast
            // card for both weather kinds without waiting through a full run.
            Presentation.SetMode(1);Renderer.SetNightContext(true);Renderer.SetDarkness(1);
            Pool.ResetAll();Player.ResetPlayer();Player.TouchActivated();Player.TouchMove=Vector2.up;
            ArenaEvents.Reset(Random.Seed^0x426C6F6F);Weather.Reset(Random.Seed);
            for(int i=0;i<36;i++)Player.Tick(1f/60f);
            float clearDistance=Player.transform.position.z;
            Player.ResetPlayer();
            foreach(var kind in new[]{AbyssWeatherKind.AshenBlizzard,AbyssWeatherKind.BloodRain}){
                int weatherSeed=0;
                do{Weather.Reset(++weatherSeed);Weather.Advance(47,true,true,true);}while(Weather.Kind!=kind&&weatherSeed<10000);
                hud.Tick(GameTime,CurrentRecord);
                if(Weather.Kind!=kind||Weather.Phase!=AbyssWeatherPhase.Forecast||Weather.MoveMultiplier!=1||!hud.VerifySmokeArenaEvent()){Debug.LogError("EMBER SMOKE FAIL: weather forecast");Application.Quit(43);yield break;}
                Weather.Advance(50,true,true,false);Weather.Advance(53,true,true,false);
                Player.TouchMove=Vector2.up;for(int i=0;i<36;i++)Player.Tick(1f/60f);
                float stormDistance=Player.transform.position.z;
                if(stormDistance<=0||stormDistance>=clearDistance*.98f||!Renderer.VerifySmokeWeather()){Debug.LogError("EMBER SMOKE FAIL: weather motion, fog or GPU mesh "+kind+" "+clearDistance+" / "+stormDistance);Application.Quit(43);yield break;}
                Player.ResetPlayer();hud.Tick(GameTime,CurrentRecord);
                CaptureFrame(Path.Combine(directory,kind==AbyssWeatherKind.AshenBlizzard?"148-weather-ashen.png":"148-weather-blood.png"));
                Weather.Reset(Random.Seed);Renderer.RefreshPresentation();
            }
            Presentation.SetMode(0);Pool.ResetAll();Player.ResetPlayer();
            Debug.Log("EMBER WEATHER PASS: both forecasts, actual mobile travel slows, fog, pooled GPU particles and reduced motion");
            if(!Player.Weapon.VerifyAuthoredFocusModels()){Debug.LogError("EMBER SMOKE FAIL: five authored focus models/LOD");Application.Quit(50);yield break;}Debug.Log("EMBER FOCUS ART PASS: five original forms, high/low meshes and shared atlas");
            if(!Player.Weapon.VerifySmokeFocusLayers()){Debug.LogError("EMBER SMOKE FAIL: focus layer separation");Application.Quit(228);yield break;}
            Debug.Log("EMBER FOCUS LAYERS PASS: visible inlay separated from medallion plane");
            // Native Echo Stalker contract: imported art, finite pool, a visible
            // stationary tell, one pooled bolt and cancellation on despawn.
            Player.ResetPlayer();Player.View.transform.localRotation=Quaternion.identity;Physics.SyncTransforms();
            for(int i=0;i<4;i++)if(!Pool.SpawnEnemy(EnemyKind.EchoStalker,new Vector3(i-1.5f,1.5f,9f))){Debug.LogError("EMBER SMOKE FAIL: Echo pool capacity");Application.Quit(221);yield break;}
            if(Pool.CanSpawnEnemy(EnemyKind.EchoStalker)||Pool.ActiveEnemies!=4){Debug.LogError("EMBER SMOKE FAIL: Echo pool exceeds four");Application.Quit(222);yield break;}
            Pool.ResetAll();Pool.SpawnEnemy(EnemyKind.EchoStalker,new Vector3(0,1.5f,9f));var echo=FindAnyObjectByType<EchoStalker>();
            var authored=echo?echo.transform.Find("Body/Echo stalker authored shell"):null;
            if(!authored||authored.GetComponentsInChildren<MeshFilter>(true).Length<3){Debug.LogError("EMBER SMOKE FAIL: Echo authored mesh not imported");Application.Quit(223);yield break;}
            for(int i=0;i<200&&!echo.WindingUp;i++)echo.Tick(.04f);
            if(!echo.WindingUp||Pool.ActiveRiftBolts!=0){Debug.LogError("EMBER SMOKE FAIL: Echo tell missing or early bolt");Application.Quit(224);yield break;}
            var echoTell=echo.transform.position;for(int i=0;i<8;i++)echo.Tick(.02f);
            var echoDrift=echo.transform.position-echoTell;echoDrift.y=0;
            if(!echo.WindingUp||echoDrift.sqrMagnitude>.0001f||Pool.ActiveRiftBolts!=0){Debug.LogError("EMBER SMOKE FAIL: Echo stationary tell");Application.Quit(225);yield break;}
            hud.Tick(GameTime,CurrentRecord);CaptureFrame(Path.Combine(directory,"75-echo-stalker-tell.png"));
            for(int i=0;i<100&&echo.WindingUp;i++)echo.Tick(.04f);
            if(Pool.ActiveRiftBolts!=1||!Pool.VerifySmokeHostileArt(EnemyKind.EchoStalker)){Debug.LogError("EMBER SMOKE FAIL: Echo pooled bolt");Application.Quit(226);yield break;}
            CaptureFrame(Path.Combine(directory,"76-echo-stalker-cast.png"));Pool.ReturnEnemy(echo);
            if(Pool.ActiveRiftBolts!=0||Pool.ActiveEnemies!=0||!Pool.CanSpawnEnemy(EnemyKind.EchoStalker)){Debug.LogError("EMBER SMOKE FAIL: Echo pooled return");Application.Quit(227);yield break;}
            Debug.Log("EMBER ECHO PASS: actual imported mesh, four pooled stalkers, stationary tell, one bolt, cancellation and reuse");

            // A real encounter: warning, committed damaging charge and a pooled bolt.
            Restart();Pool.ResetAll();Pool.SpawnEnemy(EnemyKind.RuinHarbinger,new Vector3(0,1.2f,4.5f));
            var herald=FindAnyObjectByType<RuinHarbinger>();
            for(int i=0;i<200&&herald&&!herald.WindingUp;i++)herald.Tick(.04f);
            if(!herald||!herald.WindingUp||Pool.ActiveRiftBolts!=0){Debug.LogError("EMBER SMOKE FAIL: Mi-Go warning");Application.Quit(243);yield break;}
            hud.Tick(GameTime,CurrentRecord);CaptureFrame(Path.Combine(directory,"81-migo-warning.png"));
            int beforeHerald=Vitality.Hp;for(int i=0;i<150&&herald&&!herald.Fired;i++)herald.Tick(.04f);
            bool firedBolt=herald.Fired&&Pool.ActiveRiftBolts==1&&Pool.VerifySmokeHostileArt(EnemyKind.RuinHarbinger);
            for(int i=0;i<30&&herald&&herald.Charging;i++)herald.Tick(.04f);
            if(!firedBolt||Vitality.Hp>=beforeHerald){Debug.LogError("EMBER SMOKE FAIL: Mi-Go charge or bolt");Application.Quit(244);yield break;}
            Pool.ReturnEnemy(herald);if(Pool.ActiveRiftBolts!=0||!Pool.CanSpawnEnemy(EnemyKind.RuinHarbinger)){Debug.LogError("EMBER SMOKE FAIL: Mi-Go pool cleanup");Application.Quit(245);yield break;}
            Debug.Log("EMBER MYTHOS PASS: visible warning, damaging charge, interceptable bolt and pool cleanup");
            Restart();if(!Pool.VerifySmokeCovenantEnemies()){Debug.LogError("EMBER SMOKE FAIL: covenant enemies / imported art, single heal, weak split, cap");Application.Quit(247);yield break;}
            Debug.Log("EMBER COVENANT PASS: shared Blender geometry, real support windup and heal, ordinary split, weak-point cancellation, summon budget and pool return");
            // Capture real in-game authored enemies without changing the combat fixture.
            Pool.ResetAll();Player.ResetPlayer();Renderer.SetDarkness(0);
            if(!Pool.SpawnEnemy(EnemyKind.AbyssStitcher,new Vector3(-1.6f,1.3f,4.4f))||!Pool.SpawnEnemy(EnemyKind.RiftFission,new Vector3(1.6f,1.3f,4.4f))){Debug.LogError("EMBER SMOKE FAIL: covenant display fixture");Application.Quit(51);yield break;}
            var stitcher=Pool.EnemyForTacticalMap(0);var fission=Pool.EnemyForTacticalMap(1);for(int k=0;k<40&&(!stitcher.Armed||!fission.Armed);k++){if(!stitcher.Armed)stitcher.Tick(.05f);if(!fission.Armed)fission.Tick(.05f);}stitcher.transform.position=new Vector3(-1.6f,1.3f,4.4f);fission.transform.position=new Vector3(1.6f,1.3f,4.4f);Physics.SyncTransforms();if(!stitcher.Armed||!fission.Armed){Debug.LogError("EMBER SMOKE FAIL: unarmed covenant models");Application.Quit(51);yield break;}hud.Tick(GameTime,CurrentRecord);yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"101-covenant-models.png"));Pool.ResetAll();

            ResetRun();GameTime=15;for(int i=0;i<4;i++)Score.Kill();
            Vitality.TakeHit(30);int preSealHp=Vitality.Hp;int preSealXp=Rewards.Earned;ApplyCheckpoint();ApplyCheckpoint();
            hud.Tick(GameTime,CurrentRecord);
            if(!Prologue.CuesReady||Checkpoints.Completed!=1||Vitality.Hp!=preSealHp+8||Rewards.Earned!=preSealXp+18){Debug.LogError("EMBER SMOKE FAIL: checkpoint award or voice resources");Application.Quit(229);yield break;}
            CaptureFrame(Path.Combine(directory,"77-checkpoint.png"));
            Relics.Offer();if(!Relics.Choose(PerkKind.Focus)){Debug.LogError("EMBER SMOKE FAIL: synergy fixture");Application.Quit(230);yield break;}
            Relics.Offer();if(!Relics.Choose(PerkKind.Prism)||!Relics.HasSynergy(3)||Mathf.Abs(Relics.MagicScale-1.20f)>.001f){Debug.LogError("EMBER SMOKE FAIL: live synergy");Application.Quit(231);yield break;}
            Profile.abyssLore=0;Profile.RememberLore(0);var restoredLore=JsonUtility.FromJson<EmberProfile>(JsonUtility.ToJson(Profile));
            if(!restoredLore.KnowsLore(0)||restoredLore.KnowsLore(1)){Debug.LogError("EMBER SMOKE FAIL: lore JSON");Application.Quit(232);yield break;}
            Die("QA");if(!hud.VerifyLoreCodex()){Debug.LogError("EMBER SMOKE FAIL: lore codex");Application.Quit(233);yield break;}
            CaptureFrame(Path.Combine(directory,"78-lore-codex.png"));
            Debug.Log("EMBER ODYSSEY PASS: checkpoint single payout, twenty audio resources, live prism synergy, lore persistence and codex");
            if(!hud.VerifySmokeHeroMastery()){Debug.LogError("EMBER SMOKE FAIL: class mastery purchase");Application.Quit(240);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"80-class-mastery.png"));
            Restart();if(!hud.VerifySmokeLoreCaption()){Debug.LogError("EMBER SMOKE FAIL: new lore captions");Application.Quit(241);yield break;}
            int contractSeed=0;do{Contracts.Reset(++contractSeed,0,Rules.Gems,0);}while(Contracts.Kind!=0&&contractSeed<100);
            int objective=Contracts.Target,beforeContract=Rewards.Earned;for(int i=0;i<objective;i++)RegisterKill();
            if(Contracts.Completed!=1||Rewards.Earned<beforeContract+18){Debug.LogError("EMBER SMOKE FAIL: contract payout");Application.Quit(242);yield break;}
            Debug.Log("EMBER CLASS AND CONTRACT PASS: purchase, UI, bounded payout and new caption");
            Restart();for(int i=0;i<230;i++)Rules.Collect();
            if(Rules.Level!=4||Rules.Charges<4){Debug.LogError("EMBER SMOKE FAIL: alternate attack fixture");Application.Quit(236);yield break;}
            for(int i=0;i<5;i++){
                Pool.ResetAll();Player.Weapon.ResetWeapon();var form=(FocusMode)i;int charges=Rules.Charges;
                if(!Player.Weapon.SelectMode(form)){Debug.LogError("EMBER SMOKE FAIL: alternate form locked "+form);Application.Quit(237);yield break;}
                Player.Weapon.Tick(.016f,false,true);
                if(Pool.ActiveDaggers!=FocusAlternate.Count(form)||Rules.Charges!=charges-1){Debug.LogError("EMBER SMOKE FAIL: alternate projectile or cost "+form);Application.Quit(238);yield break;}
                Player.Weapon.Tick(.05f,false,true);
                if(Pool.ActiveDaggers!=FocusAlternate.Count(form)||Rules.Charges!=charges-1){Debug.LogError("EMBER SMOKE FAIL: alternate cooldown "+form);Application.Quit(239);yield break;}
            }
            if(!Pool.VerifySmokeProjectileAdmission()){Debug.LogError("EMBER SMOKE FAIL: projectile pool admission / paid homing");Application.Quit(239);yield break;}
            Debug.Log("EMBER PROJECTILE ADMISSION PASS: no ammo loss or phantom cast when full, whole volley resumes");
            Debug.Log("EMBER ALT FIRE PASS: five weapon forms, real pooled projectiles, charge cost and cooldown");
            Rules.GrantEventCharges(3);
            bool cacheCaptured=false;
            if(!WeaponDrops.VerifySmokeLifecycle(kind=>{hud.Tick(GameTime,CurrentRecord);CaptureFrame(Path.Combine(directory,"drop-"+kind+".png"));},(visible,position)=>{
                bool valid=hud.VerifySmokeCacheMap(visible,position);if(valid&&visible&&!cacheCaptured){cacheCaptured=true;CaptureFrame(Path.Combine(directory,"162-weapon-cache-map.png"));}return valid;
            })){Debug.LogError("EMBER SMOKE FAIL: weapon cache, casts or expiry");Application.Quit(239);yield break;}
            Debug.Log("EMBER DROP WEAPON PASS: real kill cadence, grounded pickup, three variants, paid alternates, expiry and immutable projectiles");
            Debug.Log("EMBER CACHE MAP PASS: actual announced cache position, collection and expiry");
            Restart();Pool.ResetAll();
            if(RunMode!=RunOptions.Survival){Debug.LogError("EMBER SMOKE FAIL: early hunt fixture mode");Application.Quit(239);yield break;}
            for(int i=0;i<6;i++){
                var target=SmokeCampaignEnemy(EnemyKind.SkullI,7);
                if(!SmokeCampaignKill(target)){Debug.LogError("EMBER SMOKE FAIL: early hunt kill");Application.Quit(239);yield break;}
            }
            TickGameplay(.016f,false,.016f);
            if(Score.Kills!=6||Relics.HuntDeaths!=6||Playing||!Relics.ChoicePending||Relics.OfferedCount!=3||WaveNumber!=1){Debug.LogError("EMBER SMOKE FAIL: early earned gift");Application.Quit(239);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"162-first-hunt-gift.png"));
            SelectPerk(Relics.OfferedAt(0));
            if(!Playing||Relics.Picks!=1||Relics.WaveOffer(2,PerkRandom,Player.Weapon.Mode,RunHero)){Debug.LogError("EMBER SMOKE FAIL: duplicated wave gift");Application.Quit(239);yield break;}
            Debug.Log("EMBER FIRST HUNT PASS: six real enemy deaths, three cards, one choice, no wave-two duplicate");
            // Actual chilled enemy and exactly one healing trigger for a perfect dodge.
            Restart();Relics.Offer();if(!Relics.Choose(PerkKind.Salt)){Debug.LogError("EMBER SMOKE FAIL: frost synergy salt");Application.Quit(40);yield break;}
            Relics.Offer();if(!Relics.Choose(PerkKind.Anchor)||!Relics.HasSynergy(7)){Debug.LogError("EMBER SMOKE FAIL: frost synergy anchor");Application.Quit(40);yield break;}
            Pool.ResetAll();Pool.SpawnEnemy(EnemyKind.SkullI,new Vector3(0,1.1f,4.0f));
            var frostTarget=FindAnyObjectByType<EnemyBase>();for(int i=0;i<32&&frostTarget&&!frostTarget.Armed;i++)frostTarget.Tick(.05f);
            if(!frostTarget||!frostTarget.Armed||!frostTarget.WeaponHit(FocusMode.Scythe,.10f,null,frostTarget.Aim)||Mathf.Abs(frostTarget.SmokeChillRemaining-1.65f)>.001f){Debug.LogError("EMBER SMOKE FAIL: real frost duration");Application.Quit(40);yield break;}
            frostTarget.Tick(.05f);hud.Tick(GameTime,CurrentRecord);yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"86-frost-anchor.png"));
            Restart();Relics.Offer();if(!Relics.Choose(PerkKind.Harvest)){Debug.LogError("EMBER SMOKE FAIL: counter synergy harvest");Application.Quit(41);yield break;}
            Relics.Offer();if(!Relics.Choose(PerkKind.Counterpulse)||!Relics.HasSynergy(8)){Debug.LogError("EMBER SMOKE FAIL: counter synergy unlock");Application.Quit(41);yield break;}
            Vitality.TakeHit(30);int counterHp=Vitality.Hp;
            if(!Dash.Begin()){Debug.LogError("EMBER SMOKE FAIL: counter dash");Application.Quit(41);yield break;}EnemyContact(Player.transform.position);EnemyContact(Player.transform.position);
            if(Vitality.Hp!=counterHp+6){Debug.LogError("EMBER SMOKE FAIL: counter healing once");Application.Quit(41);yield break;}
            for(int i=0;i<4;i++)Dash.Tick(.05f);Dash.Refresh();if(!Dash.Begin()){Debug.LogError("EMBER SMOKE FAIL: consecutive dash");Application.Quit(41);yield break;}EnemyContact(Player.transform.position);EnemyContact(Player.transform.position);hud.Tick(GameTime,CurrentRecord);
            if(Vitality.Hp!=counterHp+12||!hud.VerifySmokeCounterHeal(6)||!hud.VerifySmokeResourceColors()){Debug.LogError("EMBER SMOKE FAIL: counter HUD or resources");Application.Quit(41);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"87-blood-counter-hud.png"));
            Debug.Log("EMBER NEW SYNERGIES PASS: real frost duration, one heal per dodge, consecutive dodge, cue and resource colours");
            // Live attack path: actual wound, blocked attack, then armed target with real damage.
            Restart();Pool.ResetAll();int rallyCapacity=Vitality.Capacity;
            Vitality.TakeHit(34);int rallyBefore=Vitality.Hp;
            Pool.SpawnEnemy(EnemyKind.SkullI,new Vector3(0,1.1f,4f));var rallyTarget=FindAnyObjectByType<EnemyBase>();
            if(!rallyTarget||rallyTarget.Armed||rallyTarget.WeaponHit(FocusMode.Daggers,.25f,null,rallyTarget.Aim)||Vitality.Hp!=rallyBefore){Debug.LogError("EMBER SMOKE FAIL: rally blocked attack");Application.Quit(42);yield break;}
            hud.SetTouch(true);hud.Tick(GameTime,CurrentRecord);if(!hud.VerifySmokeRally(20)){Debug.LogError("EMBER SMOKE FAIL: rally wound rail");Application.Quit(42);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"88-rally-wound.png"));
            for(int i=0;i<32&&rallyTarget&&!rallyTarget.Armed;i++)rallyTarget.Tick(.05f);
            if(!rallyTarget||!rallyTarget.Armed||!rallyTarget.WeaponHit(FocusMode.Daggers,.25f,null,rallyTarget.Aim)||Vitality.Hp<=rallyBefore||Vitality.Hp>rallyBefore+4){Debug.LogError("EMBER SMOKE FAIL: rally actual damage");Application.Quit(42);yield break;}
            int recovered=Vitality.Hp-rallyBefore;hud.Tick(GameTime,CurrentRecord);if(!hud.VerifySmokeRally(20-recovered)){Debug.LogError("EMBER SMOKE FAIL: rally recovered rail");Application.Quit(42);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"89-rally-heal.png"));
            Vitality.Tick(2.6f);hud.Tick(GameTime,CurrentRecord);if(!hud.VerifySmokeRally(0)||Vitality.Hp!=rallyBefore+recovered){Debug.LogError("EMBER SMOKE FAIL: rally expiry");Application.Quit(42);yield break;}
            Restart();hud.Tick(GameTime,CurrentRecord);if(Vitality.Hp!=rallyCapacity||!hud.VerifySmokeRally(0)){Debug.LogError("EMBER SMOKE FAIL: rally fresh run");Application.Quit(42);yield break;}
            Debug.Log("EMBER RALLY PASS: live blocked and effective hits, capped healing, recoverable HUD, expiry and restart");
            Restart();Pool.ResetAll();for(int i=0;i<10;i++)RegisterKill();
            if(!CombatBell.Ready||TryCombatBell()||!CombatBell.Ready){Debug.LogError("EMBER SMOKE FAIL: empty combat bell");Application.Quit(43);yield break;}
            GameTime=60;if(!Pool.PrepareSmokeResonance(out var bellNear,out var bellFar,out var bellElite)){Debug.LogError("EMBER SMOKE FAIL: bell targets");Application.Quit(43);yield break;}GameTime=0;
            Pause();if(TryCombatBell()||!CombatBell.Ready){Debug.LogError("EMBER SMOKE FAIL: paused bell");Application.Quit(43);yield break;}BeginOrRestart();
            if(!CombatBell.Ready){Debug.LogError("EMBER SMOKE FAIL: bell lost on resume");Application.Quit(43);yield break;}
            hud.SetTouch(true);hud.Tick(GameTime,CurrentRecord);yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"90-bell-ready.png"));
            float preBellSanity=Sanity.Value;
            if(!hud.VerifySmokeBellPress()||CombatBell.Affected!=3||Mathf.Abs(Sanity.Value-Mathf.Max(0,preBellSanity-8))>.01f||bellNear.SmokeStagger<.59f||bellFar.SmokeStagger>0||bellElite.SmokeResonanceMark<3.99f||Pool.ActiveRiftBolts!=1||!Pool.VerifySmokeBellRing()||TryCombatBell()){Debug.LogError("EMBER SMOKE FAIL: combat bell effects count="+CombatBell.Affected+" bolts="+Pool.ActiveRiftBolts);Application.Quit(43);yield break;}
            hud.Tick(GameTime,CurrentRecord);if(!hud.VerifySmokeBellCue()){Debug.LogError("EMBER SMOKE FAIL: combat bell cue");Application.Quit(43);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"91-bell-resonance.png"));
            float eliteBefore=bellElite.HealthFraction;
            if(!bellElite.WeaponHit(FocusMode.Daggers,.1f,null,bellElite.Aim)||bellElite.SmokeResonanceMark!=0||bellElite.HealthFraction>=eliteBefore){Debug.LogError("EMBER SMOKE FAIL: bell mark consumption");Application.Quit(43);yield break;}
            Restart();if(CombatBell.Charge!=0||Pool.VerifySmokeBellRing()){Debug.LogError("EMBER SMOKE FAIL: bell reset");Application.Quit(43);yield break;}
            Debug.Log("EMBER COMBAT BELL PASS: independent charge, empty/pause guard, real mobile pointer, radius, hostile bolt, elite mark, sanity cost, ring and reset");
            // Live run build: a real ALT cast, real Bell targets and separate charge pools.
            Restart();Pool.ResetAll();for(int i=0;i<230;i++)Rules.Collect();
            Relics.Offer();if(!Relics.Choose(PerkKind.AbyssRhythm)){Debug.LogError("EMBER SMOKE FAIL: rhythm gift");Application.Quit(43);yield break;}
            Relics.Offer();if(!Relics.Choose(PerkKind.QuietBell)||!Relics.HasSynergy(9)||!Player.Weapon.SelectMode(FocusMode.Lance)){Debug.LogError("EMBER SMOKE FAIL: bell build recipe");Application.Quit(43);yield break;}
            int giftAmmo=Rules.Charges;Player.Weapon.Tick(.016f,false,true);
            if(Rules.Charges!=giftAmmo-1||Player.Weapon.AltReady>.001f){Debug.LogError("EMBER SMOKE FAIL: live ALT resource spend");Application.Quit(43);yield break;}
            Player.Weapon.Tick(.20f,false,false);float heldAlt=Player.Weapon.AltReady;
            if(Mathf.Abs(heldAlt-.25f/FocusAlternate.Cooldown(FocusMode.Lance))>.001f||TryCombatBell()||Player.Weapon.AltReady!=heldAlt){Debug.LogError("EMBER SMOKE FAIL: live ALT recovery and uncharged bell");Application.Quit(43);yield break;}
            for(int i=0;i<10;i++)CombatBell.Kill(false);
            if(TryCombatBell()||Player.Weapon.AltReady!=heldAlt||!CombatBell.Ready){Debug.LogError("EMBER SMOKE FAIL: empty Bell must not renew ALT");Application.Quit(43);yield break;}
            GameTime=60;if(!Pool.PrepareSmokeResonance(out _,out _,out _)){Debug.LogError("EMBER SMOKE FAIL: echo bell targets");Application.Quit(43);yield break;}GameTime=0;
            hud.Tick(GameTime,CurrentRecord);if(!hud.VerifySmokeQuietBellLabel()){Debug.LogError("EMBER SMOKE FAIL: echo Bell displayed actual cost");Application.Quit(43);yield break;}
            Pause();if(TryCombatBell()||Player.Weapon.AltReady!=heldAlt){Debug.LogError("EMBER SMOKE FAIL: paused Bell must not renew ALT");Application.Quit(43);yield break;}BeginOrRestart();
            float quietSanity=Sanity.Value;giftAmmo=Rules.Charges;
            if(!TryCombatBell()||Player.Weapon.AltReady<.999f||CombatBell.Ready||Rules.Charges!=giftAmmo||Mathf.Abs(Sanity.Value-Mathf.Max(0,quietSanity-5))>.001f){Debug.LogError("EMBER SMOKE FAIL: echo Bell atomic refresh, separate charge and quiet cost");Application.Quit(43);yield break;}
            Player.Weapon.Tick(.016f,false,true);
            if(Rules.Charges!=giftAmmo-1||Player.Weapon.AltReady>.001f||TryCombatBell()||Player.Weapon.AltReady>.001f){Debug.LogError("EMBER SMOKE FAIL: echo Bell may not grant a free ALT or refresh twice");Application.Quit(43);yield break;}
            Restart();if(Relics.Rank(PerkKind.AbyssRhythm)!=0||Relics.Rank(PerkKind.QuietBell)!=0||Relics.HasSynergy(9)||Relics.BellSanityCost!=8){Debug.LogError("EMBER SMOKE FAIL: echo Bell fresh run");Application.Quit(43);yield break;}
            Debug.Log("EMBER ECHO BELL PASS: live ALT recovery, valid Bell only, separate charge, quiet cost, no repeated refresh and restart");
            Die("QA");if(!SetRunOptions(RunOptions.Expedition,0)){Debug.LogError("EMBER SMOKE FAIL: expedition selector");Application.Quit(44);yield break;}
            Restart();int pilgrimageDeaths=Profile.deaths,pilgrimageBank=Profile.credits;int[] expeditionKills={8,14,20},expeditionSeconds={15,25,35};
            if(!Expedition.Enabled||Expedition.Act!=1||Presentation.Mode!=0||SetRunOptions(0,0)){Debug.LogError("EMBER SMOKE FAIL: act start");Application.Quit(44);yield break;}
            for(int act=0;act<3;act++){
                // Accept the legitimate wave gift if it opened between the acts.
                if(state==State.PerkChoice&&Relics.ChoicePending)SelectPerk(Relics.OfferedAt(0));
                if(!Playing){Debug.LogError("EMBER SMOKE FAIL: expedition act not resumed "+act);Application.Quit(44);yield break;}
                GameTime+=expeditionSeconds[act];for(int i=0;i<expeditionKills[act];i++)RegisterKill();
                if(!Expedition.Advance(GameTime,Score.Kills,Rewards.Bosses)||Expedition.Phase!=ExpeditionPhase.Boss){Debug.LogError("EMBER SMOKE FAIL: expedition goal "+act);Application.Quit(44);yield break;}
                director.Tick(GameTime);if(!Pool.VerifySmokeExpeditionBossDefeat(Expedition.Boss)){Debug.LogError("EMBER SMOKE FAIL: expedition actual boss "+act);Application.Quit(44);yield break;}
                OpenExpeditionPortals();hud.Tick(GameTime,CurrentRecord);bool portalLayout=Pool.VerifySmokePortalLayout(act==2),portalMap=hud.VerifySmokeMapGoals(act==2?1:2);if(!portalLayout||Pool.ActiveEnemies!=0||Pool.ActiveRiftBolts!=0||!portalMap){Debug.LogError($"EMBER SMOKE FAIL: expedition portal safety act={act} layout={portalLayout} enemies={Pool.ActiveEnemies} bolts={Pool.ActiveRiftBolts} map={portalMap}");Application.Quit(44);yield break;}
                float oldClock=GameTime;TickExpeditionPortal(.01f);if(GameTime!=oldClock||Expedition.Phase!=ExpeditionPhase.Portal){Debug.LogError("EMBER SMOKE FAIL: portal idle");Application.Quit(44);yield break;}
                if(act==0){yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"92-expedition-portal.png"));}
                int oldHp=Vitality.Hp;int oldXp=Rewards.Earned;int oldGems=Rules.Gems;
                Player.Body.enabled=false;Player.transform.position=new Vector3(act==0?5:act==1?-5:0,.12f,6);Player.Body.enabled=true;Physics.SyncTransforms();TickExpeditionPortal(.01f);
                if(state==State.PerkChoice&&Relics.ChoicePending){SelectPerk(Relics.OfferedAt(0));TickExpeditionPortal(.01f);}
                if(act<2){
                    if(Expedition.Act!=act+2||Expedition.Phase!=ExpeditionPhase.Hunt||GameTime!=oldClock||Rules.Gems<oldGems||Rewards.Earned<oldXp+(act==0?40:10)||Presentation.Mode!=(act==0?2:1)||Expedition.Risky!=(act==0)||act==1&&Vitality.Hp<oldHp){Debug.LogError("EMBER SMOKE FAIL: expedition travel "+act+" actualAct="+Expedition.Act+" phase="+Expedition.Phase+" clock="+GameTime+"/"+oldClock+" gems="+Rules.Gems+"/"+oldGems+" xp="+Rewards.Earned+"/"+oldXp+" style="+Presentation.Mode+" risk="+Expedition.Risky+" hp="+Vitality.Hp+"/"+oldHp+" playing="+Playing+" position="+Player.transform.position);Application.Quit(44);yield break;}
                    hud.Tick(GameTime,CurrentRecord);yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,act==0?"93-expedition-sunken.png":"94-expedition-void.png"));
                }else if(Playing||Expedition.Phase!=ExpeditionPhase.Complete||Profile.deaths!=pilgrimageDeaths||Profile.credits<=pilgrimageBank||Profile.Records(RunOptions.Expedition,0,RunDay,RunHero).Length==0){Debug.LogError("EMBER SMOKE FAIL: expedition extraction");Application.Quit(44);yield break;}
            }
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"95-expedition-victory.png"));
            if(!SetRunOptions(0,0)){Debug.LogError("EMBER SMOKE FAIL: return to old mode");Application.Quit(44);yield break;}Restart();if(Expedition.Enabled||RunMode!=RunOptions.Survival){Debug.LogError("EMBER SMOKE FAIL: old mode restored");Application.Quit(44);yield break;}
            Debug.Log("EMBER EXPEDITION PASS: three real bosses, world portals, frozen choice timer, scene transitions, routes, extraction and separated record");
            if(Playing)Die("QA");if(!SetRunOptions(RunOptions.Campaign,0)||!SelectCampaignMission(0)||!hud.VerifySmokeMissionMenu()){Debug.LogError("EMBER SMOKE FAIL: campaign selection screen");Application.Quit(46);yield break;}
            Restart();hud.Tick(GameTime,CurrentRecord);yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"99-campaign-hud.png"));
            if(!VerifyWideMapSmoke()){Debug.LogError("EMBER SMOKE FAIL: C36 live floor/controller/edge");Application.Quit(49);yield break;}
            if(!VerifySmokeCampaign()){Debug.LogError("EMBER SMOKE FAIL: campaign objectives, bosses, stars, profile");Application.Quit(46);yield break;}
            Debug.Log("EMBER CAMPAIGN PASS: nine missions, actual kill/pickup/bell/evade hooks, exact boss gates, profile JSON and isolated rankings");
            if(!CampaignC42Preview.RunSmoke(Resources.Load<Material>("OpenBasaltAnchor"),Assets.Metal,out string c42Error)){Debug.LogError("EMBER SMOKE FAIL: isolated C42 loader: "+c42Error);Application.Quit(49);yield break;}
            Debug.Log("EMBER C42 LOADER PASS: native isolated disk, 32 colliders, ramp and terrace raycasts, coherent LOD and teardown");
            // New authored world: actual URP mesh, texture channels, portal-safe geometry and map-specific rune.
            Pool.ResetAll();Player.ResetPlayer();Presentation.SetMode(3);Renderer.SetQuality(2);Renderer.SetDarkness(0);hud.SetTouch(false);hud.Tick(GameTime,CurrentRecord);
            if(!Presentation.VerifySmokeLibrary()||Renderer.QualityChoice!=2||Arena.GetComponent<MeshCollider>()!=originalFloorCollider){Debug.LogError("EMBER SMOKE FAIL: library geometry and materials");Application.Quit(45);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"96-library-geometry.png"));
            Renderer.SetQuality(3);if(!Renderer.VerifySmokeRichSurface()){Debug.LogError("EMBER SMOKE FAIL: ultra AO and relief");Application.Quit(45);yield break;}Renderer.SetDarkness(1);
            TickLibraryClock(.01f);GameTime+=18.1f;TickLibraryClock(.01f);if(ArchiveClock.Phase!=ArenaEventPhase.Warning){Debug.LogError("EMBER SMOKE FAIL: archive warning");Application.Quit(45);yield break;}
            GameTime+=3.1f;TickLibraryClock(.01f);if(ArchiveClock.Phase!=ArenaEventPhase.Active||!Presentation.VerifySmokeLibraryRune()){Debug.LogError("EMBER SMOKE FAIL: archive active rune");Application.Quit(45);yield break;}
            Player.transform.rotation=Quaternion.LookRotation(new Vector3(ArchiveClock.X,0,ArchiveClock.Z));hud.SetTouch(true);hud.Tick(GameTime,CurrentRecord);yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"97-library-ultra-rune.png"));
            Player.Body.enabled=false;Player.transform.position=new Vector3(ArchiveClock.X,.12f,ArchiveClock.Z);Player.Body.enabled=true;Physics.SyncTransforms();Sanity.Hit(34);float archiveSanity=Sanity.Value;int archiveXp=Rewards.Earned;
            for(int i=0;i<30;i++){GameTime+=.05f;TickLibraryClock(.05f);}
            if(!ArchiveClock.Rewarded||Sanity.Value<=archiveSanity||Rewards.Earned!=archiveXp+10){Debug.LogError("EMBER SMOKE FAIL: archive real reward");Application.Quit(45);yield break;}
            Presentation.SetMode(0);TickLibraryClock(.05f);Renderer.SetQuality(2);Player.ResetPlayer();if(Presentation.LibraryActive||!Presentation.VerifySmoke(false)||!Presentation.VerifySmokeSurfaceRelief(false)){Debug.LogError("EMBER SMOKE FAIL: library restoration");Application.Quit(45);yield break;}
            Debug.Log("EMBER LIBRARY PASS: eight authored modules, normal/albedo atlas, safe guard, unique real rune and reward, PC-only URP AO/relief and reversible old styles");
            Pool.ResetAll();if(!Player.Weapon.VerifySmokeRitualAperture()){Debug.LogError("EMBER SMOKE FAIL: weapon aperture, motion guard or projectile");Application.Quit(46);yield break;}
            Player.Weapon.ResetWeapon();Pool.ResetAll();Player.Weapon.Tick(.016f,true,false);hud.Tick(GameTime,CurrentRecord);
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"98-combat-aperture.png"));
            Player.Weapon.ResetWeapon();Pool.ResetAll();
            Debug.Log("EMBER COMBAT ART PASS: live projectile, animated opening, stable view, reduced motion and reset; interactive phantoms and settled debris");
            Debug.Log("EMBER CINEMATIC PASS: supported POM floor, stock mobile fallback, horizon gaze and motion guard, horizontal bell wave, bounded fog and grade");
            if(!Renderer.VerifySmokeTextureFormats()){Debug.LogError("EMBER SMOKE FAIL: texture format or mip streaming");Application.Quit(48);yield break;}Debug.Log("EMBER TEXTURE TECHNOLOGY PASS: platform formats, resident POM maps and distant world mip streaming");
            // Native first-person and projectile evidence for each existing form.
            Restart();Renderer.SetDarkness(0);for(int i=0;i<230&&Rules.Level<4;i++)Rules.Collect();
            if(Rules.Level!=4){Debug.LogError("EMBER SMOKE FAIL: authored focus showcase unlock");Application.Quit(50);yield break;}
            for(int i=0;i<5;i++){
                Pool.ResetAll();Player.Weapon.ResetWeapon();Player.ResetPlayer();
                if(!Player.Weapon.SelectMode((FocusMode)i)){Debug.LogError("EMBER SMOKE FAIL: authored showcase selection "+i);Application.Quit(50);yield break;}
                Player.Weapon.Tick(.016f,true,false);hud.Tick(GameTime,CurrentRecord);yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"102-focus-"+i+".png"));
            }
            Player.Weapon.ResetWeapon();Pool.ResetAll();
            Debug.Log("EMBER FOCUS SHOWCASE PASS: 5 rendered authored forms and fantasy projectiles");
            // Real pooled enemies, visible elite and a rear target. Map owns no physics state.
            Pool.ResetAll();Player.ResetPlayer();Renderer.SetDarkness(2);GameTime=60;
            var mapEye=Player.View.transform.position;var mapForward=Player.View.transform.forward;
            var mapVisible=mapEye+mapForward*4.5f;var mapHidden=mapEye-mapForward*4.5f;var mapDistant=mapEye+mapForward*(Mathf.Min(ArenaRules.Radius,Renderer.Sight)+1.2f);
            if(!Pool.SpawnEnemy(EnemyKind.SkullI,mapVisible,EliteAffix.Carapace)||!Pool.SpawnEnemy(EnemyKind.SkullI,mapHidden)||!Pool.SpawnEnemy(EnemyKind.SkullI,mapDistant)){
                Debug.LogError("EMBER SMOKE FAIL: minimap enemy setup");Application.Quit(50);yield break;}
            var mapElite=Pool.EnemyForTacticalMap(0);var mapRear=Pool.EnemyForTacticalMap(1);var mapFar=Pool.EnemyForTacticalMap(2);if(mapElite.Mutation!=EliteAffix.Carapace){Debug.LogError("EMBER SMOKE FAIL: elite fixture not enabled");Application.Quit(50);yield break;}
            for(int i=0;i<40&&(!mapElite.Armed||!mapRear.Armed||!mapFar.Armed);i++){if(!mapElite.Armed)mapElite.Tick(.05f);if(!mapRear.Armed)mapRear.Tick(.05f);if(!mapFar.Armed)mapFar.Tick(.05f);}
            mapElite.transform.position=mapVisible;mapRear.transform.position=mapHidden;mapFar.transform.position=mapDistant;Physics.SyncTransforms();hud.Tick(GameTime,CurrentRecord);
            if(!hud.VerifySmokeTacticalMap(mapElite.Aim,mapRear.Aim,mapFar.Aim)){Debug.LogError("EMBER SMOKE FAIL: visible minimap markers or layout");Application.Quit(50);yield break;}
            yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"100-tactical-minimap.png"));Pool.ResetAll();
            for(int i=0;i<CampaignCatalog.ActCount;i++){
                var mission=CampaignCatalog.At(i*3);Presentation.SetExpeditionStyle(mission.Scene);Renderer.SetDarkness(1);if(!Prologue.VerifyCampaignCinematic(mission,()=>CaptureFrame(Path.Combine(directory,"148-cinematic-"+i+".png")))){Debug.LogError("EMBER SMOKE FAIL: campaign cinematic " +i);Application.Quit(51);yield break;}
            }
            Presentation.SetExpeditionStyle(-1);Debug.Log("EMBER CAMPAIGN CINEMATICS PASS: three actual camera sequences, modal input and restored camera; no run time changes");
            if(!Presentation.VerifySmokeOssified()){Debug.LogError("EMBER SMOKE FAIL: actual ossified material integration");Application.Quit(52);yield break;}
            Presentation.SetMode(2);Renderer.SetQuality(3);Renderer.SetDarkness(1);Player.ResetPlayer();hud.Tick(GameTime,CurrentRecord);yield return new WaitForEndOfFrame();CaptureFrame(Path.Combine(directory,"149-ossified-pbr.png"));Presentation.SetMode(0);
            Debug.Log("EMBER OSSIFIED PBR PASS: real shared maps on arena masonry and drowned gate batch");
            Debug.Log("EMBER SMOKE PASS: menu, arsenal, settings, movement, projectiles, nine enemy kinds, gem, relic, ward, perk, delayed Oracle, protected boss cue, control presets, palette, adaptive aspect, pointer routing, visible streaks, combo, directional threat, lance, scythe, boss rage, ambient controls, paced waves, summon cap, immediate input, imported skull and queued summons, focus ring, homing button lock/last charge/quiet time, 22 enemy desktop stress, sky and high resolution mesh fidelity, death, restart");Application.Quit(0);
        }
        // QA capture is entirely inside Unity; no desktop/window screenshot.
        void CaptureFrame(string path)
        {
            var canvases=Array.FindAll(FindObjectsByType<Canvas>(FindObjectsInactive.Exclude),c=>c.isRootCanvas);
            var cameraObject=new GameObject("QA compositor");var uiCamera=cameraObject.AddComponent<Camera>();uiCamera.enabled=false;uiCamera.orthographic=true;uiCamera.orthographicSize=360;uiCamera.clearFlags=CameraClearFlags.SolidColor;uiCamera.backgroundColor=Color.black;uiCamera.cullingMask=1<<31;uiCamera.nearClipPlane=.1f;uiCamera.farClipPlane=100;uiCamera.transform.position=new Vector3(0,0,-10);
            var rt=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);rt.Create();uiCamera.targetTexture=rt;
            var layerMap=new System.Collections.Generic.Dictionary<GameObject,int>();
            var priorCamera=new Camera[canvases.Length];var priorMode=new RenderMode[canvases.Length];var priorDistance=new float[canvases.Length];
            RenderTexture previous=RenderTexture.active;
            try{
                Player.View.Render();
                for(int i=0;i<canvases.Length;i++){
                    var c=canvases[i];priorMode[i]=c.renderMode;priorCamera[i]=c.worldCamera;priorDistance[i]=c.planeDistance;
                    foreach(var node in c.GetComponentsInChildren<Transform>(true)){layerMap[node.gameObject]=node.gameObject.layer;node.gameObject.layer=31;}
                    c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=uiCamera;c.planeDistance=1;
                }
                Canvas.ForceUpdateCanvases();hud.ReflowMenu();Canvas.ForceUpdateCanvases();
                if(!hud.VerifySmokeMenuBounds()){Debug.LogError("EMBER SMOKE FAIL: menu outside safe area");Application.Quit(43);return;}
                if(!hud.VerifyCaptureCaptionLayout()){Debug.LogError("EMBER SMOKE FAIL: captions overlap in compositor");Application.Quit(187);return;}
                if(path.EndsWith("44-bell-fork.png",StringComparison.Ordinal))Debug.Log("EMBER CAPTION COMPOSITOR PASS: actual composed frame layout");
                uiCamera.Render();RenderTexture.active=rt;
                var frame=new Texture2D(1280,720,TextureFormat.RGB24,false);frame.ReadPixels(new Rect(0,0,1280,720),0,0);frame.Apply();
                File.WriteAllBytes(path,frame.EncodeToPNG());Destroy(frame);
            }finally{
                RenderTexture.active=previous;
                for(int i=0;i<canvases.Length;i++){var c=canvases[i];c.renderMode=priorMode[i];c.worldCamera=priorCamera[i];c.planeDistance=priorDistance[i];}
                foreach(var e in layerMap)e.Key.layer=e.Value;
                uiCamera.targetTexture=null;rt.Release();Destroy(rt);Destroy(cameraObject);Canvas.ForceUpdateCanvases();hud.ReflowMenu();if(!hud.VerifyCaptureCaptionLayout()){Debug.LogError("EMBER SMOKE FAIL: caption geometry after compositor restore");Application.Quit(188);}
            }
        }
        // Profile selection is run-local and never alters legacy constants, scores or saves.
        public bool WideCampaignArena {get;private set;}
        public float ActiveArenaRadius=>WideCampaignArena?CampaignWideRules.Radius:ArenaRules.Radius;
        public float ActiveSafeRadius=>WideCampaignArena?CampaignWideRules.SafeRadius:MobileAssistRules.SafeRadius;
        public bool ClampArena(ref float x,ref float z)=>WideCampaignArena?CampaignWideRules.Clamp(ref x,ref z):MobileAssistRules.Clamp(ref x,ref z);
        public bool RecoverArena(ref float x,ref float y,ref float z)=>WideCampaignArena?CampaignWideRules.Recover(ref x,ref y,ref z):MobileAssistRules.Recover(ref x,ref y,ref z);
        public bool AtArenaFloor(float x,float z)=>WideCampaignArena?CampaignWideRules.AtFloor(x,z):ArenaRules.AtFloor(x,z);
        int terrainScene;
        // Cosmetic samples use the same height profile as the mesh without physics queries.
        public float VisualGround(float x,float z)=>WideCampaignArena?CampaignWideRules.Height(x,z,terrainScene):0;
        public float MovementLimit(float original)=>CampaignWideRules.MovementLimit(original,WideCampaignArena);
        readonly Mesh[] wideFloorMeshes=new Mesh[4];
        MeshCollider arenaFloorCollider;
        Transform arenaCliff;
        public float ArenaGround(float x,float z){
            if(!WideCampaignArena||!CampaignWideRules.AtFloor(x,z))return 0;
            return arenaFloorCollider.Raycast(new Ray(new Vector3(x,4,z),Vector3.down),out var hit,6)?hit.point.y:0;
        }
        public bool WideTerrainStops(Vector3 from,Vector3 delta,out float fraction){
            fraction=1;float length=delta.magnitude;if(!WideCampaignArena||length<.0001f)return false;
            if(!arenaFloorCollider.Raycast(new Ray(from,delta/length),out var hit,length))return false;fraction=hit.distance/length;return true;
        }
        Mesh BuildWideFloor(int scene){
            // Half-metre radial spacing and denser angular sampling keep the
            // broad terrace transitions smooth without exceeding 16-bit indices.
            const int rings=CampaignWideRules.FloorRings,segments=192;
            var mesh=Assets.Own(new Mesh{name="C36 continuous outer strata "+scene});
            var v=new Vector3[1+rings*segments];var uv=new Vector2[v.Length];var idx=new int[segments*3+(rings-1)*segments*6];
            uv[0]=new Vector2(12,12);int k=0;
            for(int j=1;j<=rings;j++)for(int i=0;i<segments;i++){
                float radius=CampaignWideRules.RingRadius(j);
                float angle=i*Mathf.PI*2/segments,x=radius*Mathf.Cos(angle),z=radius*Mathf.Sin(angle);
                int here=1+(j-1)*segments+i,next=1+(j-1)*segments+(i+1)%segments;
                v[here]=new Vector3(x,CampaignWideRules.Height(x,z,scene),z);uv[here]=new Vector2(x*.49f+12,z*.49f+12);
                if(j==1){idx[k++]=0;idx[k++]=next;idx[k++]=here;}
                else{int inner=here-segments,innerNext=next-segments;idx[k++]=inner;idx[k++]=innerNext;idx[k++]=here;idx[k++]=innerNext;idx[k++]=next;idx[k++]=here;}
            }
            mesh.vertices=v;mesh.uv=uv;mesh.triangles=idx;mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;
        }
        void ApplyArenaProfile(bool wide,int scene){
            WideCampaignArena=wide;int index=terrainScene=Mathf.Clamp(scene,0,3);
            Mesh mesh=Assets.Platform;
            if(wide){if(!wideFloorMeshes[index])wideFloorMeshes[index]=BuildWideFloor(index);mesh=wideFloorMeshes[index];}
            Arena.GetComponent<MeshFilter>().sharedMesh=mesh;arenaFloorCollider.sharedMesh=mesh;
            float scale=ActiveArenaRadius/ArenaRules.Radius;
            if(arenaCliff)arenaCliff.localScale=new Vector3(scale,1,scale);
            GuardRing.transform.localScale=new Vector3(ActiveSafeRadius/MobileAssistRules.SafeRadius,1,ActiveSafeRadius/MobileAssistRules.SafeRadius);
            Presentation.SetWideArena(wide);Physics.SyncTransforms();
        }
        void BuildArena()
        {
            Arena=Assets.MeshObject(transform,"Arena floor",Assets.Platform,Assets.Stone,Vector3.zero);Arena.GetComponent<Renderer>().receiveShadows=true;arenaFloorCollider=Arena.AddComponent<MeshCollider>();arenaFloorCollider.sharedMesh=Assets.Platform;arenaCliff=Assets.MeshObject(transform,"Stone platform cliff edge",Assets.StoneRim,Assets.Stone,Vector3.zero).transform;
            ArenaScenery.Build(transform,Assets);
            ArenaDressing.Build(transform,Assets);
            // Soft global directional fill keeps silhouettes readable without flattening the night.
            var fill=new GameObject("Moonlit soft fill");fill.transform.SetParent(transform,false);fill.transform.rotation=Quaternion.Euler(48,-35,0);
            var ambient=fill.AddComponent<Light>();ambient.type=LightType.Directional;ambient.color=new Color(1f,.83f,.68f);ambient.intensity=1.24f;ambient.shadows=LightShadows.Soft;ambient.shadowStrength=.73f;ambient.shadowBias=.045f;ambient.shadowNormalBias=.25f;var rim=new GameObject("Cold rim light");rim.transform.SetParent(transform,false);rim.transform.rotation=Quaternion.Euler(25,145,0);var fillLight=rim.AddComponent<Light>();fillLight.type=LightType.Directional;fillLight.color=new Color(.36f,.64f,1f);fillLight.intensity=.78f;
            // Four atmospheric low-intensity beacons: depth cues, not obstacles.
            for(int i=0;i<4;i++){float a=i*Mathf.PI/2+.5f;var node=new GameObject("Arena beacon");node.transform.SetParent(transform,false);node.transform.localPosition=new Vector3(Mathf.Cos(a)*19,2.4f,Mathf.Sin(a)*19);RetroAssets.Glow(node.transform,i%2==0?new Color(.75f,.2f,.07f):new Color(.08f,.38f,.46f),13,1.6f);}
            // Dim runes form a safe origin marker; no hidden colliders.
            GuardRing=new GameObject("Runic protective boundary");GuardRing.transform.SetParent(transform,false);
            var border=GuardRing.AddComponent<LineRenderer>();border.useWorldSpace=false;border.loop=true;border.positionCount=96;
            border.sharedMaterial=Assets.ProjectileCyan;border.startWidth=border.endWidth=.035f;
            border.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;border.receiveShadows=false;
            for(int i=0;i<96;i++){float a=i*Mathf.PI*2/96;border.SetPosition(i,new Vector3(Mathf.Cos(a)*MobileAssistRules.SafeRadius,.055f,Mathf.Sin(a)*MobileAssistRules.SafeRadius));}
        }
        public void ActivateTouch(){if(hud)hud.SetTouch(true);Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
        public void ReplayPrologue(){if(initialized&&MainMenu)Prologue.TryPlay(null,true);}
        public void BeginOrRestart()
        {
            if(!initialized||Prologue.Active||startup.Active)return;
            // Do not re-enter the intro selector from the completion callback.
            // In "always" mode that recursively replayed the same prologue forever.
            if(MainMenu&&Prologue.TryPlay(StartRunAfterIntro))return;
            StartRunAfterIntro();
        }
        void StartRunAfterIntro(){
            if(!initialized||Prologue.Active||startup.Active)return;
            bool newRun=state==State.Dead||state==State.Ready;if(newRun){ResetRun();}
            state=State.Playing;Player.EnsureArenaPosition();Showcase.SetVisible(false);Player.Hand.gameObject.SetActive(true);Time.timeScale=1;AudioListener.pause=false;
            if(!Player.TouchMode){Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}else{Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
            hud.ScreenState("","",false);if(newRun)BeginRunPresentation();
        }
        void SmokeVisitSeal(int seal){
            if(!SmokeMode)return;
            Player.Body.enabled=false;Player.transform.position=Bell.Position(seal)+Vector3.up*.12f;
            Player.Body.enabled=true;Physics.SyncTransforms();Bell.Tick(GameTime);
        }
        public void Restart()
        {
            if(!initialized)return;
            ResetRun();
            #if UNITY_WEBGL
            if(!Player.TouchMode&&Cursor.lockState!=CursorLockMode.Locked){state=State.Ready;hud.ScreenState("Gotowy na kolejną próbę.","GRAJ",true);return;}
#endif
            state=State.Playing;Showcase.SetVisible(false);Player.Hand.gameObject.SetActive(true);AudioListener.pause=false;hud.ScreenState("","",false);
            if(!Player.TouchMode){Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}BeginRunPresentation();
        }
        void BeginRunPresentation(){
            if(Campaign!=null)Prologue.TryCampaign(Campaign.Mission);
            else Prologue.BeginMode(RunMode);
        }
        void ResetRun()
        {
            Player.EndFixedInput();campaignClock.Reset();pendingCampaignUltimate=pendingCampaignBell=false;Time.timeScale=1;AudioListener.pause=false;if(Prologue)Prologue.ResetNarration();RunHero=Profile.selectedHero;Ultimate.Reset(RunHero,Profile.HeroAffinityRank(RunHero));CombatBell.Reset();archiveInMap=false;Presentation.HideLibraryRune();Sanity.Reset();Renderer.ClearSanityEffects();RunMode=SelectedMode;Campaign=null;campaignGems=campaignBells=campaignDamage=0;campaignBoss=null;if(RunMode==RunOptions.Campaign){Profile.RepairCampaign();if(!CampaignSession.TryStart(Profile.campaign,SelectedCampaignMission,out var mission)){SelectedCampaignMission=0;CampaignSession.TryStart(Profile.campaign,0,out mission);}Campaign=mission;}ApplyArenaProfile(Campaign!=null,Campaign!=null?Campaign.Mission.Scene:0);Expedition.Reset(RunMode==RunOptions.Expedition);portalsShown=portalArmed=false;Presentation.SetExpeditionStyle(Campaign!=null?Campaign.Mission.Scene:Expedition.Enabled?Expedition.Scene:-1);RunDifficulty=SelectedDifficulty;RunDay=RunOptions.Day(DateTime.UtcNow);Random.Reseed(RunMode==RunOptions.Daily?RunOptions.DailySeed(RunDay):NewRunSeed());PerkRandom.Reseed(Random.Seed^0x636F7273);ArenaEvents.Reset(Random.Seed^0x426C6F6F);Weather.Reset(Random.Seed);Pool.ResetAll();if(WeaponDrops)WeaponDrops.Reset();Audio.ResetAudio();Rules.Reset();Relics.StartRun(Profile.activeSigil);Dash.Reset();Rewards.Begin();Diagnostics.Reset();diagnosticCap=diagnosticWidth=diagnosticHeight=0;diagnosticPicks=diagnosticLevel=-1;Stages.Reset();Checkpoints.Reset();Lore.Reset(Random.Seed^0x4c4f5245);Vitality.Reset(Profile.StartingHp+HeroRules.Hp(RunHero));for(int i=0;i<Profile.StartingGems;i++)Rules.Collect();if(Profile.StartingWard||HeroRules.Ward(RunHero))Relics.GrantStartWard();Score.Reset();Contracts.Reset(Random.Seed^0x434f4e54,0,Rules.Gems,0);Renderer.ResetEclipse();Powerups.Reset();Bell.Reset();GameTime=0;slowLeft=0;HomingAccumulator=0;Player.ResetPlayer();Player.Weapon.ResetWeapon();Player.Weapon.SelectMode(HeroRules.StartForm(RunHero));if(Campaign!=null)Player.BeginFixedInput();director.Reset();hud.ClearHitFeedback();hud.Tick(0,CurrentRecord);Physics.SyncTransforms();
        }
        void Update()
        {
            if(!initialized||benchmarkActive)return;
            if(!Playing&&Campaign!=null)ClearCampaignInput();
            if(startup.Active){startup.Tick(Time.unscaledDeltaTime);return;}
            Presentation.Refresh();
            Renderer.SetNightContext(!MainMenu&&!Prologue.Active);if(Prologue.Active){Prologue.Tick(Time.unscaledDeltaTime);return;}
            Showcase.SetVisible(MainMenu);Showcase.Tick(Time.unscaledTime);
            if(Player.Hand.gameObject.activeSelf==MainMenu)Player.Hand.gameObject.SetActive(!MainMenu);
            if(Input.touchCount>0&&!Player.TouchMode)Player.TouchActivated();
            if(Input.GetKeyDown(KeyCode.R)){
                if(Playing)Pause();
                else if(state==State.Paused)Retire();
                else if(MainMenu)BeginOrRestart();else if(AtRest)Restart();
                return;
            }
            if(state==State.Paused&&Input.GetKeyDown(KeyCode.Escape)){BeginOrRestart();return;}
            if(state==State.PerkChoice){
                if(Input.GetKeyDown(KeyCode.Tab)){Redraw();return;}
                if(Input.GetKeyDown(KeyCode.P)){hud.TogglePacts();return;}
                int slots=hud.PactMode?3:Relics.OfferedCount;
                for(int i=0;i<slots;i++)if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))){if(hud.PactMode)SelectPact((PactKind)(i+1));else SelectPerk(Relics.OfferedAt(i));break;}
                return;
            }
            if(state!=State.Playing)return;
            if(Input.GetKeyDown(KeyCode.Escape)&&!Player.TouchMode){Pause();return;}
            if(!Player.TouchMode&&Cursor.lockState!=CursorLockMode.Locked){Pause();return;}
            if(Expedition.Enabled&&Expedition.Phase==ExpeditionPhase.Portal){TickExpeditionPortal(ArenaRules.ClampFrame(Time.deltaTime));return;}
            if(Input.GetKeyDown(KeyCode.U)||!Player.TouchMode&&Input.GetMouseButtonDown(2))RequestUltimate();if(Input.GetKeyDown(KeyCode.B))RequestCombatBell();
            float frameScale=Time.timeScale;
            if(slowLeft>0){slowLeft-=Time.unscaledDeltaTime;if(slowLeft<=0)Time.timeScale=1;}
            if(GameTime>=3f){
                int cap=Application.targetFrameRate,w=Renderer.Width,h=Renderer.Height;
                if(cap!=diagnosticCap||w!=diagnosticWidth||h!=diagnosticHeight){Diagnostics.ResetFrames();diagnosticCap=cap;diagnosticWidth=w;diagnosticHeight=h;}
                Diagnostics.Frame(Time.unscaledDeltaTime);
            }
            if(Campaign==null){TickGameplay(ArenaRules.ClampFrame(Time.deltaTime),false,Time.unscaledDeltaTime);return;}
            Player.CaptureFixedInput();
            campaignClock.BeginFrame(Time.unscaledDeltaTime,frameScale,false);
            while(Playing&&campaignClock.TryStep(out var step)){
                TickCampaignStep(step,frameScale);
                if(!Playing){ClearCampaignInput();break;}
            }
            hud.Tick(GameTime,CurrentRecord);
        }
        void ClearCampaignInput(){campaignClock.DiscardPending();Player.ClearFixedInput();pendingCampaignUltimate=pendingCampaignBell=false;}
        public void RequestUltimate(){if(!Playing)return;if(Campaign!=null)pendingCampaignUltimate=true;else TryUltimate();}
        public void RequestCombatBell(){if(!Playing)return;if(Campaign!=null)pendingCampaignBell=true;else TryCombatBell();}
        void TickCampaignStep(float step,float scale){
            if(pendingCampaignUltimate){pendingCampaignUltimate=false;TryUltimate();}
            if(pendingCampaignBell){pendingCampaignBell=false;TryCombatBell();}
            if(Playing)TickGameplay(step,true,step/Mathf.Max(.01f,scale));
        }
        void TickGameplay(float dt,bool fixedTick,float unscaledStep){
            GameTime+=dt;Score.Tick(dt);
            var eventChange=ArenaEvents.Advance(GameTime);if(eventChange==ArenaEventTransition.Warning){Audio.Play(Sfx.SpawnBass,Player.transform.position,.4f,.78f,true);Prologue.PlayCue(6);}else if(eventChange==ArenaEventTransition.Started)Audio.Play(Sfx.GemChime,Player.transform.position,.72f,.62f,true);else if(eventChange==ArenaEventTransition.Ended)Prologue.PlayCue(7);
            Weather.Advance(GameTime,Presentation&&Presentation.Mode==1&&Campaign==null,ArenaEvents.Phase==ArenaEventPhase.Idle,eventChange==ArenaEventTransition.Ended);
            ApplyArenaEventEffects();
            if(Campaign==null&&!Expedition.Enabled&&Stages.Advance(GameTime,Rewards.Bosses,RunMode)){Rewards.Milestone();Vitality.Heal(20);Audio.Play(Sfx.LevelUpChord,Player.transform.position,.8f,.86f,true);hud.MarkStage();if(RunMode!=RunOptions.Rush)Prologue.PlayMilestone(Stages.Stage);}
            if(Campaign==null&&!Expedition.Enabled)ApplyCheckpoint();
            TickLore();
            CheckRedrawGoal();
            if(RunMode==RunOptions.Survival&&Relics.FirstHuntOffer(WaveNumber,PerkRandom,Player.Weapon.Mode,RunHero)){OpenPerks();return;}
            if(Relics.WaveOffer(WaveNumber,PerkRandom,Player.Weapon.Mode,RunHero)){OpenPerks();return;}
            if(WeaponDrops)WeaponDrops.Tick(dt);
            if(fixedTick)Player.TickFixed(dt,unscaledStep);else Player.Tick(dt);if(!Playing)return;
            Relics.Tick(dt);Vitality.Tick(dt);Powerups.Tick(dt);director.Tick(GameTime);if(Campaign==null&&!Expedition.Enabled)Bell.Tick(GameTime);Pool.Tick(dt);if(Playing&&Expedition.Enabled){Expedition.Advance(GameTime,Score.Kills,Rewards.Bosses);if(Expedition.Phase==ExpeditionPhase.Portal)OpenExpeditionPortals();}
            if(Playing){
                var pos=Player.transform.position;
                var nearest=Pool.NearestEnemy(pos);
                float proximity=nearest?Mathf.Clamp01(1-Vector3.Distance(nearest.Aim,pos)/12):0;
                float danger=AtmosphereRules.ThreatIntensity(ArenaControlRules.EdgeDanger(pos.x,pos.z),proximity,Pool.ActiveBoss!=null);
                Sanity.Advance(dt,danger,Pool.ActiveBoss!=null);
                Renderer.UpdateSanity(dt,Sanity.TakePulse());
                Audio.UpdateAtmosphere(dt,Mathf.Clamp01(.2f+GameTime/180+danger*.35f),danger,Prologue.Talking||Bell.Talking);
                Renderer.Eclipse(dt,GameTime,Pool.ActiveBoss!=null,Score.Overdrive,Player.ReduceMotion);
            }
            if(Playing&&(!Expedition.Enabled||Expedition.Phase!=ExpeditionPhase.Portal))TickLibraryClock(dt);
            ObserveProgress();
            TickCampaign();
            if(!fixedTick)hud.Tick(GameTime,CurrentRecord);
        }
        // Smoke fixture uses real pooled enemies, accepted WeaponHit deaths, and
        // physical GemPickup collision. Only elapsed time is advanced directly.
        EnemyBase SmokeCampaignEnemy(EnemyKind kind,float distance){
            if(!SmokeMode||!Playing)return null;
            var p=Player.transform.position;
            if(!Pool.SpawnEnemy(kind,p+new Vector3(0,1.3f,distance)))return null;
            var enemy=Array.Find(FindObjectsByType<EnemyBase>(FindObjectsSortMode.None),e=>e.Active&&e.Kind==kind);
            if(!enemy)return null;
            for(int i=0;i<35&&!enemy.Armed;i++){enemy.transform.position=p+new Vector3(0,1.3f,distance);enemy.Tick(.05f);}
            return enemy.Armed?enemy:null;
        }
        bool SmokeCampaignKill(EnemyBase enemy){
            if(!enemy||!SmokeMode)return false;
            var weak=Array.Find(enemy.GetComponentsInChildren<EnemyHitbox>(true),x=>x.isWeakPoint);
            var p=Player.transform.position;
            int before=Score.Kills;
            for(int i=0;i<190&&enemy.Active;i++){
                enemy.transform.position=p+new Vector3(0,1.55f,16);enemy.Tick(.05f);
                if(enemy.Armed)enemy.WeaponHit(FocusMode.Daggers,1000,weak,weak?weak.transform.position:enemy.Aim);
            }
            return !enemy.Active&&Score.Kills==before+1;
        }
        bool VerifyWideMapSmoke(){
            if(!SmokeMode||!WideCampaignArena||arenaFloorCollider.sharedMesh==Assets.Platform)return false;
            Pool.ResetAll();
            var floorMesh=arenaFloorCollider.sharedMesh;
            if(!floorMesh||Arena.GetComponent<MeshFilter>().sharedMesh!=floorMesh)return false;
            var extent=floorMesh.bounds.extents;
            if(Mathf.Abs(extent.x-CampaignWideRules.Radius)>.001f||
               Mathf.Abs(extent.z-CampaignWideRules.Radius)>.001f)return false;
            // Validate three actual elevation bands against the shared physics mesh.
            float inner=CampaignWideRules.Height(17.5f,0,0),middle=CampaignWideRules.Height(25,0,0),outer=CampaignWideRules.Height(31.5f,0,0);
            if(inner<.27f||inner>.34f||middle<.62f||middle>.74f||outer<.38f||outer>.46f)return false;
            float high=0;for(int a=0;a<8;a++){float angle=a*Mathf.PI/4f,x=30*Mathf.Cos(angle),z=30*Mathf.Sin(angle);if(!arenaFloorCollider.Raycast(new Ray(new Vector3(x,4,z),Vector3.down),out var hit,6))return false;high=Mathf.Max(high,hit.point.y);}
            if(high<.36f||high>.47f||arenaFloorCollider.Raycast(new Ray(new Vector3(37,4,0),Vector3.down),out _,6))return false;
            Player.Body.enabled=false;Player.transform.position=new Vector3(26,ArenaGround(26,0)+.38f,0);Player.Body.enabled=true;
            Physics.SyncTransforms();float start=Player.transform.position.x;
            for(int i=0;i<60;i++)Player.Body.Move(new Vector3(.1f,-.08f,0));
            if(Player.transform.position.x<start+5||Player.transform.position.y<-.01f)return false;
            for(int i=0;i<8;i++){float angle=i*Mathf.PI/4;Player.Body.enabled=false;Player.transform.position=new Vector3(37*Mathf.Cos(angle),.2f,37*Mathf.Sin(angle));Player.Body.enabled=true;
                if(!Player.EnsureArenaPosition()||new Vector2(Player.transform.position.x,Player.transform.position.z).magnitude>ActiveSafeRadius+.01f)return false;}
            Player.ResetPlayer();Physics.SyncTransforms();
            // The same ground query must keep the actual pooled ground enemies on
            // the raised surface after their normal telegraph and movement ticks.
            Pool.ResetAll();
            float spiderX=24.8f,spiderZ=0,spiderGround=ArenaGround(spiderX,spiderZ);
            if(!Pool.SpawnEnemy(EnemyKind.Spider,new Vector3(spiderX,spiderGround+.49f,spiderZ)))return false;
            var spider=Pool.EnemyForTacticalMap(0);
            for(int i=0;i<36&&spider&&spider.Active;i++)spider.Tick(.05f);
            if(!spider||spider.transform.position.y-ArenaGround(spider.transform.position.x,spider.transform.position.z)<.20f)return false;
            Pool.ResetAll();
            if(!Pool.SpawnEnemy(EnemyKind.BellPriest,new Vector3(25,ArenaGround(25,0)+1.75f,0)))return false;
            var priest=Pool.EnemyForTacticalMap(0) as BellPriest;
            for(int i=0;i<32&&priest&&priest.Active;i++)priest.Tick(.05f);
            if(!priest||!priest.Armed||priest.transform.position.x<21||!priest.VerifyWard())return false;
            Pool.ResetAll();
            float mawX=24.8f,mawGround=ArenaGround(mawX,0);
            if(!Pool.SpawnEnemy(EnemyKind.Maw,new Vector3(mawX,mawGround+.77f,0)))return false;
            var maw=Pool.EnemyForTacticalMap(0);
            for(int i=0;i<36&&maw&&maw.Active;i++)maw.Tick(.05f);
            if(!maw||maw.transform.position.y-ArenaGround(maw.transform.position.x,maw.transform.position.z)<.70f)return false;
            Pool.ResetAll();Player.ResetPlayer();Physics.SyncTransforms();
            Debug.Log("EMBER C36 MAP PASS: three terrace heights, player traversal, grounded spider/maw, outer guard and shared floor raycasts");
            return true;
        }
        bool VerifySmokeCampaign(){
            if(!SmokeMode)return false;
            if(Playing)Die("QA");
            Profile.campaign=new CampaignProgress();
            int records=Profile.topRuns.Length,variants=Profile.variantRuns.Length;
            if(!SetRunOptions(RunOptions.Campaign,0)||SelectCampaignMission(1))return false;
            // Exercise the real campaign TickGameplay adapter at three frame cadences.
            foreach(int cadence in new[]{30,60,120}){
                if(!SelectCampaignMission(0))return false;Restart();
                for(int frame=0;frame<cadence&&Playing;frame++){
                    campaignClock.BeginFrame(1.0/cadence,1,false);
                    while(Playing&&campaignClock.TryStep(out var step))TickCampaignStep(step,1);
                }
                if(!Playing||campaignClock.Ticks!=60||Mathf.Abs(GameTime-1)>.001f||campaignClock.DroppedSeconds>.001)return false;
                Pause();ClearCampaignInput();
                if(campaignClock.Available!=0||pendingCampaignUltimate||pendingCampaignBell)return false;
                BeginOrRestart();if(!Playing)return false;Die("QA");
            }
            Debug.Log("EMBER FIXED CAMPAIGN PASS: native 30/60/120 cadence, exactly 60 gameplay ticks, pause resets debt and input");
            for(int id=0;id<CampaignCatalog.Count;id++){
                if(!SelectCampaignMission(id))return false;
                Restart();var run=Campaign;var m=run.Mission;
                if(!Playing||RunMode!=RunOptions.Campaign||Expedition.Enabled||Presentation.Mode!=m.Scene||run.Phase!=CampaignPhase.Hunting)return false;
                if(SetRunOptions(0,0)||SelectCampaignMission(id))return false;
                director.Tick(GameTime);if(Pool.ActiveBoss)return false;
                // Real contact loss and perfect dodge are attributed exactly once.
                if(id==0){Vitality.Reset(Vitality.Capacity);for(int tries=0;tries<3&&campaignDamage==0;tries++){Relics.Tick(1.2f);EnemyContact(Player.transform.position,20);}if(campaignDamage<=0)return false;}
                for(int k=0;k<m.Kills;k++){
                    Pool.ResetAll();var target=SmokeCampaignEnemy(EnemyKind.SkullI,16);
                    if(!SmokeCampaignKill(target))return false;
                    if(m.Bells>0&&(k+1)%10==0){
                        Pool.ResetAll();var nearby=SmokeCampaignEnemy(EnemyKind.SkullI,4);
                        if(!nearby||!TryCombatBell())return false;
                    }
                }
                for(int g=0;g<m.Gems;g++){
                    Pool.ResetAll();int prior=campaignGems;
                    Pool.SpawnGem(Player.transform.position+Vector3.up*.92f);Pool.Tick(0);
                    if(campaignGems!=prior+1)return false;
                    if(state==State.PerkChoice&&Relics.ChoicePending)SelectPerk(Relics.OfferedAt(0));
                    if(!Playing)return false;
                }
                for(int e=0;e<m.Evades;e++){
                    for(int t=0;t<5;t++)Dash.Tick(.05f);Dash.Refresh();
                    if(!Dash.Begin())return false;
                    EnemyContact(Player.transform.position);EnemyContact(Player.transform.position);
                    if(Dash.PerfectEvades!=e+1)return false;
                }
                Pool.ResetAll();GameTime=m.Seconds;TickCampaign();
                if(m.Boss.HasValue){
                    if(!Playing||run.Phase!=CampaignPhase.BossReady)return false;
                    director.Tick(GameTime);if(!Pool.ActiveBoss||Pool.ActiveBoss.Kind!=m.Boss.Value)return false;
                    if(!SmokeCampaignKill(Pool.ActiveBoss))return false;
                    GameTime+=5;TickCampaign();
                }
                if(Playing||run.Phase!=CampaignPhase.Complete||!run.Committed||Profile.campaign.Completed!=id+1||Profile.campaign.StarsAt(id)<2)return false;
                if(Profile.topRuns.Length!=records||Profile.variantRuns.Length!=variants||Profile.BankCampaign(run,out _))return false;
            }
            var restored=JsonUtility.FromJson<EmberProfile>(JsonUtility.ToJson(Profile));
            if(restored==null)return false;restored.Repair();
            if(restored.campaign.Completed!=9||restored.campaign.TotalStars<18||restored.campaign.BestMillisAt(8)<=0)return false;
            // Aborted retry does not remove stars or create a ranking record.
            if(!SelectCampaignMission(0))return false;Restart();Die("QA");
            if(Campaign.Phase!=CampaignPhase.Failed||Profile.campaign.Completed!=9||Profile.topRuns.Length!=records||Profile.variantRuns.Length!=variants)return false;
            if(!SetRunOptions(RunOptions.Survival,0))return false;Restart();
            return Playing&&Campaign==null&&!Expedition.Enabled&&!WideCampaignArena&&arenaFloorCollider.sharedMesh==Assets.Platform&&Mathf.Abs(GuardRing.transform.localScale.x-1)<.001f;
        }
        void TickCampaign(){
            if(!Playing||Campaign==null)return;
            Campaign.Sample(new CampaignTelemetry(GameTime,Score.Kills,campaignGems,Dash.PerfectEvades,campaignBells,campaignDamage));
            if(campaignBoss.HasValue){
                Campaign.DefeatBoss(campaignBoss.Value);campaignBoss=null;
            }
            if(Campaign.Phase==CampaignPhase.Complete)FinishRun("MISJA UKOŃCZONA",true);
        }
        void TickLibraryClock(float dt){
            if(!Presentation.LibraryActive){if(archiveInMap)Presentation.HideLibraryRune();archiveInMap=false;return;}
            if(!archiveInMap){ArchiveClock.Reset(Random.Seed^0x4c494252,GameTime);archiveInMap=true;}
            var transition=ArchiveClock.Advance(GameTime);
            if(transition==ArenaEventTransition.Warning)Audio.Play(Sfx.SpawnBass,Player.transform.position,.3f,.9f,true);
            if(transition==ArenaEventTransition.Started)Audio.Play(Sfx.GemChime,Player.transform.position,.55f,.83f,true);
            if(ArchiveClock.Hold(ArchiveClock.Contains(Player.transform.position.x,Player.transform.position.z),dt)){
                Sanity.ArchiveInsight();Rewards.Checkpoint(10);Audio.Play(Sfx.LevelUpChord,Player.transform.position,.65f,.92f,true);
            }
            Presentation.UpdateLibraryRune(ArchiveClock);
        }
        void OpenExpeditionPortals(){
            if(WeaponDrops)WeaponDrops.CancelPickup();
            if(portalsShown)return;portalsShown=true;Pool.ClearExpeditionThreats();Pool.ShowExpeditionPortals(Expedition.FinalAct);
            portalArmed=!Pool.PortalAt(Player.transform.position,out _);Audio.Play(Sfx.LevelUpChord,Player.transform.position,.8f,.86f,true);
        }
        void TickExpeditionPortal(float dt){
            OpenExpeditionPortals();Time.timeScale=1;slowLeft=0;
            Player.Tick(dt);if(!Playing)return;Pool.Tick(dt);if(!Playing)return;
            bool inside=Pool.PortalAt(Player.transform.position,out var route);
            if(!inside)portalArmed=true;
            if(inside&&portalArmed&&Expedition.TryChoose(route,out int heal,out int xp)){
                portalArmed=portalsShown=false;Rewards.Checkpoint(xp);Vitality.Heal(heal);Pool.ResetAll();Powerups.Reset();
                if(Expedition.Phase==ExpeditionPhase.Complete){FinishRun("PIELGRZYMKA UKOŃCZONA",true);return;}
                Player.ResetPlayer();Dash.Refresh();Vitality.Tick(RunVitality.RallyWindow);Presentation.SetExpeditionStyle(Expedition.Scene);Physics.SyncTransforms();Audio.Play(Sfx.LevelUpChord,Player.transform.position,.78f,1.12f,true);
            }
            hud.Tick(GameTime,CurrentRecord);
        }
        void ObserveProgress(){
            if(Playing&&Campaign==null){int contractReward=Contracts.Advance(Score.Kills,Rules.Gems,Dash.PerfectEvades);if(contractReward>0){Rewards.Checkpoint(contractReward);hud.MarkContract(contractReward);Audio.Play(Sfx.LevelUpChord,Player.transform.position,.48f,1.08f,true);}}
            bool evolved=false;
            if(Diagnostics.FirstEvolution<0&&(diagnosticPicks!=Relics.Picks||diagnosticLevel!=Rules.Level)){diagnosticPicks=Relics.Picks;diagnosticLevel=Rules.Level;int mask=Relics.EvolutionMask;for(int i=0;i<EvolutionRules.Forms;i++)if((mask&(1<<i))!=0&&HeroRules.FormAllowed((FocusMode)i,Rules.Level,RunHero)){evolved=true;break;}}
            Diagnostics.Observe(GameTime,evolved,Ultimate.Ready,Rewards.Preview(GameTime));
        }
        void TickLore(){
            if(SmokeMode)return;
            int index=Lore.Next(GameTime,Prologue.CanLore&&!Pool.ActiveBoss&&ArenaEvents.Phase==ArenaEventPhase.Idle&&!Bell.Rules.Visible,Profile.abyssLore);
            if(index<0)return;
            Prologue.PlayLore(index);
            bool discovered=Profile.RememberLore(index);if(discovered)SaveProfile();hud.MarkLore(index,discovered);
        }
        void ApplyCheckpoint(){
            if(!Checkpoints.Advance(GameTime,Score.Kills,Rewards.Bosses,RunMode))return;
            Rewards.Checkpoint(Checkpoints.Reward);Vitality.Heal(Checkpoints.Healing);Dash.Refresh();
            Audio.Play(Sfx.LevelUpChord,Player.transform.position,.7f,1.08f,true);hud.MarkCheckpoint();
            Prologue.PlayCue(Checkpoints.Final?4:3);
        }
        void EventGem(int slot){
            float a=(slot*137.5f+Mathf.Abs(Random.Seed%360))*Mathf.Deg2Rad;float radius=7+slot%3*2;var center=Player.transform.position;var point=Vector2.ClampMagnitude(new Vector2(center.x+Mathf.Cos(a)*radius,center.z+Mathf.Sin(a)*radius),19.5f);Pool.SpawnGem(new Vector3(point.x,.8f,point.y));
        }
        void ApplyArenaEventEffects(){
            if(ArenaEvents.TryGemPulse())EventGem(ArenaEvents.RainEmitted);
            if(ArenaEvents.TakeOvercharge()){int granted=Rules.GrantEventCharges(4);for(int i=granted;i<4;i++)EventGem(i+1);Dash.Refresh();Audio.Play(Sfx.LevelUpChord,Player.transform.position,.65f,.92f,true);}
        }
        public bool TryCombatBell(){
            if(!Playing||!CombatBell.Ready)return false;
            var pos=Player.transform.position+Vector3.up*.8f;
            int affected=Pool.ResonanceTargets(pos);
            if(!CombatBell.TryCast(affected,GameTime))return false;
            if(Campaign!=null)campaignBells++;
            Presentation.PulseBasaltBell(GameTime);
            Pool.RingBell(pos);Sanity.SpendResonance(Relics.BellSanityCost);Player.Weapon.RefreshAlternateAfterBell();Audio.Play(Sfx.BellStrike,pos,.82f,1,true);
            return true;
        }
        public bool TryUltimate()
        {
            if(!Playing||Expedition.Enabled&&Expedition.Phase==ExpeditionPhase.Portal||!Ultimate.Ready||Ultimate.Hero!=RunHero)return false;
            if(RunHero==0&&Sanity.Value>=99.99f)return false;
            // Do not spend a ready spell if its pooled objects cannot be allocated.
            bool awakened=Relics.Awakened(RunHero);
            int lanceSpan=awakened?2:1;
            if(RunHero==2&&!Pool.CanSpawnDaggers(8)||RunHero==3&&!Pool.CanSpawnDaggers(lanceSpan*2+1)||RunHero==4&&!Pool.CanSpawnDaggers(9)||RunHero==6&&!Pool.CanSpawnGems(6))return false;
            if(!Ultimate.Spend())return false;
            Diagnostics.Cast(GameTime);
            var eye=Player.View.transform;
            var pos=Player.transform.position;
            int recovered=0;
            switch(RunHero){
                case 0:if(awakened)Pool.SoulPulse(pos);float before=Sanity.Value;Sanity.Shelter();Sanity.Shelter();recovered=Mathf.RoundToInt(Sanity.Value-before);break;
                case 1:if(awakened)Relics.Prime();Dash.Refresh();Relics.Activate(RelicKind.Haste);Relics.Activate(RelicKind.Veil);Pool.Impact(pos+Vector3.up*.5f,Assets.ProjectileCyan,1.8f);break;
                case 2:
                    for(int i=0;i<8;i++){var dir=Quaternion.AngleAxis(i*45f,Vector3.up)*Player.transform.forward;Pool.SpawnDagger(eye.position+dir*.65f,dir,awakened,2.4f,i==0,FocusMode.StormOrb);}
                    Pool.Impact(pos+Vector3.up*.5f,Assets.ProjectileAmber,2.2f);break;
                case 3:
                    Relics.GrantStartWard();
                    for(int i=-lanceSpan;i<=lanceSpan;i++){var dir=Quaternion.AngleAxis(i*8f,eye.up)*eye.forward;Pool.SpawnDagger(eye.position+dir*.65f,dir,false,3.8f,i==0,FocusMode.Lance);}
                    Pool.Impact(pos+Vector3.up*.5f,Assets.ProjectileCyan,1.7f);break;
                case 4:
                    if(awakened)Dash.Refresh();
                    int beforeHeal=Vitality.Hp;Vitality.Heal(35);recovered=Vitality.Hp-beforeHeal;
                    for(int i=0;i<9;i++){var dir=Quaternion.AngleAxis(Mathf.Lerp(-37,37,i/8f),eye.up)*eye.forward;Pool.SpawnDagger(eye.position+dir*.65f,dir,false,1.4f,i==4,FocusMode.Scythe);}
                    Pool.Impact(pos+Vector3.up*.5f,Assets.ProjectileGreen,1.8f);break;
                case 5:if(awakened)Relics.GrantStartWard();Pool.SoulPulse(pos);Pool.OrbSplash(pos+Vector3.up*.8f,null,4f*Relics.MagicScale*ArenaEvents.MagicScale*HeroRules.Splash(RunHero),3.2f);Relics.Activate(RelicKind.Gravity);break;
                case 6:if(awakened)Relics.Activate(RelicKind.Haste);for(int i=0;i<6;i++)EventGem(i);Relics.Activate(RelicKind.Gravity);Pool.Impact(pos+Vector3.up*.5f,Assets.ProjectileAmber,1.6f);break;
            }
            Ultimate.RecordFeedback(GameTime,recovered);Pool.ClassSigil(pos,RunHero);
            Pool.Sparks(pos+Vector3.up*.65f,Player.ReduceMotion?3:12);
            Audio.Play(Sfx.LevelUpChord,pos,.7f,1.12f,true);if(!Player.ReduceMotion)Player.Kick(.7f);return true;
        }
        bool ApplyTideGem(bool danger,Vector3 position){
            if(!Playing||Vitality.Hp<=0||Vitality.Hp>=Vitality.Capacity||!ArenaEvents.TideGem(danger))return false;
            Vitality.Heal(6);Pool.Sparks(position,8);return true;
        }
        public void CollectGem(Vector3 p)
        {
            if(Playing){if(Campaign!=null)campaignGems++;Ultimate.Gem();Sanity.Gem();}
            var near=Pool.NearestEnemy(Player.transform.position);
            bool danger=near&&(near.Aim-Player.transform.position).sqrMagnitude<=25;
            if(Profile.activeSigil==2)Relics.Prime();
            if(danger){
                Pool.Impact(p,Assets.ProjectileAmber,.48f);
                hud.RiskPickup();
                if(Profile.activeSigil==3)Vitality.Heal(4);ApplyTideGem(true,p);
            }
            Audio.Play(Sfx.GemChime,p,.65f,danger?1.38f:.95f+Rules.Level*.055f);hud.MarkGem();
            bool levelUp=false;
            for(int i=0;i<HeroRules.GemCount(RunHero);i++){
                Rewards.Gem(danger&&i==0);levelUp|=Rules.Collect();
            }
            if(levelUp){Vitality.Heal(25);Audio.Play(Sfx.LevelUpChord,p,.8f,1,true);Pool.Sparks(p,20);Player.Kick(2.2f);
                Relics.Draft(PerkRandom,Player.Weapon.Mode,RunHero);if(Relics.ChoicePending)OpenPerks();
            }
            ObserveProgress();
        }
        void CheckRedrawGoal(){
            if(Relics.EarnRedraw(RunMode,Score.Kills,Rewards.Bosses,Dash.PerfectEvades,Expedition.Act,campaignGems))
                Audio.Play(Sfx.GemChime,Player.transform.position,.4f,1.35f,true);
        }
        void OpenPerks()
        {
            CheckRedrawGoal();

            state=State.PerkChoice;slowLeft=0;Time.timeScale=0;Player.CancelDashInput();
            Player.TouchFire=Player.TouchHoming=false;Player.TouchMove=Player.TouchLook=Vector2.zero;
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;hud.ShowPerks();
        }
        public void SelectPerk(PerkKind perk)
        {
            int before=Relics.SynergyMask;if(state!=State.PerkChoice||!Relics.Choose(perk))return;
            int bonus=Rewards.DiscoveryBonus(Relics.SynergyMask,Relics.EvolutionMask);
            if(bonus>0)hud.MarkBonus(bonus);
            FinishDraft(perk==PerkKind.Ward?25:10);if(Relics.SynergyMask!=before)Prologue.PlayCue(5);
        }
        public void SelectPact(PactKind kind)
        {
            if(state!=State.PerkChoice||!Relics.ChoosePact(kind))return;FinishDraft(10);
        }
        void FinishDraft(int heal){state=State.Playing;ObserveProgress();Vitality.Heal(heal);Time.timeScale=1;slowLeft=.24f;Time.timeScale=.26f;
            if(!Player.TouchMode){Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}hud.ScreenState("","",false);
        }
        public void RegisterKill(bool boss=false,EnemyKind? type=null,bool confirmedEnemyDeath=false)
        {
            if(confirmedEnemyDeath&&Playing&&RunMode==RunOptions.Survival&&WaveNumber==1)Relics.RecordHuntDeath();
            if(Playing&&Rewards.CounterBonus(Dash.PerfectEvades,Dash.Riposte)>0)hud.MarkBonus(4);
            if(Playing){Ultimate.Kill(boss);CombatBell.Kill(boss);Sanity.Kill(boss);if(boss)Prologue.PlayCue(2);}Score.Kill();Rewards.Kill(boss,Score.Combo,type);if(Playing&&Campaign!=null&&Campaign.Phase==CampaignPhase.BossReady&&boss&&type.HasValue&&Campaign.Mission.Boss==type)campaignBoss=type;if(boss&&Expedition.Enabled&&Expedition.Advance(GameTime,Score.Kills,Rewards.Bosses)&&Expedition.Phase==ExpeditionPhase.Portal)Pool.NeutralizeHostileBolts();Vitality.Heal(Relics.ChainHealing(Score.Combo));if(boss)Vitality.Heal(40);int kills=Score.Kills;Vitality.Heal(HeroRules.KillHeal(RunHero));if(HeroRules.RenewDash(RunHero,kills))Dash.Refresh();if(HeroRules.RenewWard(RunHero,kills))Relics.GrantStartWard();if(HeroRules.SoulPulse(RunHero,kills)){Pool.SoulPulse(Player.transform.position);Audio.Play(Sfx.EnemyDeflect,Player.transform.position,.7f,.82f,true);}
            if(Playing&&ArenaEvents.HuntKill(boss)){if(Rules.GrantEventCharges(1)==0)EventGem(Score.Kills);Audio.Play(Sfx.LevelUpChord,Player.transform.position,.4f,1.08f,true);}
            if(Playing)ObserveProgress();
            if(Score.Combo==RunScore.OverdriveThreshold)
                Audio.Play(Sfx.LevelUpChord,Player.transform.position,.48f,1.3f,true);
        }
        public bool HitFeedback(bool weak=false)=>hud.MarkHit(weak);public void ShowEnemyDamage(int owner,Vector3 position,float amount,bool critical){if(Playing)Vitality.RallyFromHit(amount);if(hud)hud.ShowDamage(owner,position,amount,critical);}
        public void EnemyContact(Vector3 position,int damage=34)
        {
            if(!Playing||Expedition.Enabled&&Expedition.Phase==ExpeditionPhase.Portal)return;
            int evadeCount=Dash.PerfectEvades;
            if(Dash.Evade()){
                if(Dash.PerfectEvades!=evadeCount){
                    if(Profile.activeCore==3)Player.Weapon.CounterSalvo();
                    if(Relics.Rank(PerkKind.Counterpulse)>0)Pool.SoulPulse(Player.transform.position);
                    int beforeHeal=Vitality.Hp;Vitality.Heal(Relics.PerfectEvadeHeal);int healed=Vitality.Hp-beforeHeal;
                    if(healed>0){hud.MarkCounterHeal(healed);Audio.Play(Sfx.GemChime,Player.transform.position,.46f,1.15f,true);}
                    Pool.Sparks(position,10);Audio.Play(Sfx.EnemyDeflect,position,.68f,1.32f);
                }
                return;
            }
            bool fresh=Relics.Remaining(RelicKind.Veil)>0||Relics.WardReady;
            if(Vitality.Grace>0)return;
            if(!Relics.AbsorbContact()){
                int hpBefore=Vitality.Hp;
                if(!Vitality.TakeHit(Expedition.Incoming(ArenaEvents.IncomingDamage(Relics.IncomingDamage(RunOptions.ContactDamage(damage,RunDifficulty))))))return;
                if(Campaign!=null)campaignDamage=(int)Math.Min(int.MaxValue,(long)campaignDamage+Math.Max(0,hpBefore-Vitality.Hp));
                Sanity.Hit(hpBefore-Vitality.Hp);
                if(Vitality.Hp<=0){Die("DOTYK CIEMNOŚCI");return;}
                Audio.Play(Sfx.EnemyHit,Player.transform.position,.7f,.7f,true);
                Player.Kick(Player.ReduceMotion?0:1.6f);return;
            }
            if(fresh){Pool.Sparks(position,12);Audio.Play(Sfx.EnemyDeflect,position,.8f);Player.Kick(2);}
        }
        public void Die(string why)
        {
            if(Playing)FinishRun(why);
        }
        public void Retire()
        {
            if(state==State.Paused)FinishRun("OFIARA OTCHŁANI");
        }
        void FinishRun(string why,bool victory=false)
        {
            if(Campaign!=null&&!victory)Campaign.Fail();
            ObserveProgress();Bell.Stop();state=State.Dead;Pool.HideExpeditionPortals();Presentation.SetExpeditionStyle(-1);CombatBell.Reset();Renderer.ClearSanityEffects();Vitality.End();Time.timeScale=0;slowLeft=0;
            AudioListener.pause=false;Pool.StopEnemyAudio();Audio.ResetAudio();Audio.Play(victory?Sfx.LevelUpChord:Sfx.PlayerDeath,Player.transform.position,.8f,1,true);
            int earnedAchievements=0;
            CampaignReceipt campaignReceipt=default;bool campaignSaved=false;
            bool banked=Rewards.Bank(Profile,GameTime,Score.PeakCombo,!victory,RunHero);
            if(Campaign!=null){
                if(victory)campaignSaved=Profile.BankCampaign(Campaign,out campaignReceipt);
                if(campaignSaved&&campaignReceipt.Next==Campaign.Mission.Index+1)SelectedCampaignMission=campaignReceipt.Next;
                if(banked||campaignSaved)SaveProfile();
            }else if(banked){if(RunMode==0&&RunDifficulty==0&&RunHero==0)Profile.bestStage=Math.Max(Profile.bestStage,Stages.Stage);Profile.AddRecord(new ArenaRunRecord{seconds=GameTime,wave=WaveNumber,stage=ResultStage,kills=Score.Kills,combo=Score.PeakCombo,bosses=Rewards.Bosses,tier=Rules.Level,gems=Rules.Gems,score=RankedScore,mode=RunMode,difficulty=RunDifficulty,day=RunDay,hero=RunHero});earnedAchievements=Profile.UnlockAchievements(GameTime,ResultStage,Relics.Picks,Dash.PerfectEvades);SaveProfile();}
            if(!SmokeMode&&RunMode==0&&RunDifficulty==0&&RunHero==0&&GameTime>best){best=GameTime;PlayerPrefs.SetFloat(BestKey,best);PlayerPrefs.Save();}
            hud.Tick(GameTime,CurrentRecord);
            string classGain=Rewards.ClassXpEarned>0?"  •  XP KLASY +"+Rewards.ClassXpEarned+(Rewards.ClassCreditsEarned>0?" / PREMIA +"+Rewards.ClassCreditsEarned+" PD":""):"";
            if(Campaign!=null){
                string result=why+" / "+Campaign.Mission.Name+"\n"+(campaignSaved?"GWIAZDKI "+campaignReceipt.Stars+"/3   |   NAJLEPSZE "+campaignReceipt.NewBestStars+"/3   |   PREMIA +"+campaignReceipt.Credits+" PD":"MISJA NIEUKOŃCZONA")+"\n+"+Rewards.Earned+" PD za próbę / SALDO "+Profile.credits+" PD";
                result+=classGain;
                if(campaignSaved&&Profile.campaign.Completed==CampaignCatalog.Count)result+="\nKAMPANIA UKOŃCZONA / "+Profile.campaign.TotalStars+"/27 GWIAZD";
                hud.ScreenState(result,campaignSaved&&SelectedCampaignMission!=Campaign.Mission.Index?"NASTĘPNA MISJA":"JESZCZE RAZ",true);
                Cursor.lockState=CursorLockMode.None;Cursor.visible=true;return;
            }
            string gain=Rewards.LevelsGained>0?"   •   AWANS +"+Rewards.LevelsGained:"";if(earnedAchievements>0)gain+="  •  ODZN. +"+earnedAchievements;
            gain+=classGain;hud.ScreenState(why+"   /   +"+Rewards.Earned+" PD   •   SALDO "+Profile.credits+" PD"+gain+"\nRANGA "+RunRanking.Rank(RankedScore)+" / "+RankedScore+" PKT  •  "+RunRanking.MedalName(GameTime)+"  •  ETAP "+Math.Min(ResultStage,Expedition.Enabled?ExpeditionFlow.ActCount:5)+(Expedition.Enabled?"/3":"/5")+"  •  Pokonani "+Score.Kills+"    •    Seria ×"+Score.PeakCombo+"    •    Klejnoty "+Rules.Gems,"JESZCZE RAZ",true);
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        }
        public void TogglePause(){if(Playing)Pause();else if(state==State.Paused)BeginOrRestart();}
        void Pause()
        {
            if(!Playing)return;state=State.Paused;Player.CancelDashInput();slowLeft=0;Time.timeScale=0;AudioListener.pause=true;
            Player.TouchFire=Player.TouchHoming=false;Player.TouchMove=Player.TouchLook=Vector2.zero;
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;hud.ScreenState(Player.TouchMode?"PAUZA":"PAUZA    /    Esc  •  wróć      R  •  zakończ próbę","WZNÓW",true);
        }
        void OnApplicationFocus(bool focus){if(!SmokeMode&&!focus&&initialized)Pause();}
        void OnApplicationPause(bool paused){if(!SmokeMode&&paused&&initialized)Pause();}
        void OnDestroy(){Time.timeScale=1;AudioListener.pause=false;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
    }
}
