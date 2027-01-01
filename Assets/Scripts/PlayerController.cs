using UnityEngine;

namespace EmberArena
{
    public sealed class PlayerController : MonoBehaviour
    {
        public GameLoopManager Game;
        public Camera View;
        public CharacterController Body;
        public Transform Hand;
        public DaggerWeapon Weapon;
        public bool forceMobileControls;
        public Vector2 TouchMove, TouchLook;
        bool touchFire,touchHoming,fixedInputActive;
        readonly PlayerFixedInput fixedInput=new PlayerFixedInput();
        public bool TouchFire{get=>touchFire;set{if(fixedInputActive&&touchFire!=value)fixedInput.Push(SimulationAction.Fire,value);touchFire=value;}}
        public bool TouchHoming{get=>touchHoming;set{if(fixedInputActive&&touchHoming!=value)fixedInput.Push(SimulationAction.Alternate,value);touchHoming=value;}}
        public bool TouchMode { get; private set; } public int AssistLevel{get;private set;}
        public bool AutoFire{get;private set;}
        public void ToggleAutoFire(){
            if(!Game.Playing)return;
            AutoFire=!AutoFire;
            if(!Game.SmokeMode){PlayerPrefs.SetInt("emberarena.autofire",AutoFire?1:0);PlayerPrefs.Save();}
        }
        public bool AimAssist=>AssistLevel>0;
        float freeLook;bool struckEdge;
        public bool SafeArena=>true; public bool GuardVisible{get;private set;} public bool AssistLocked=>assistTarget&&assistTarget.Armed; EnemyBase assistTarget; bool aimPreferenceSet;
        public Vector3 Velocity { get; private set; }
        public float LookSensitivity {get;private set;}=1;
        public bool ReduceMotion {get;private set;}
        public bool InvertY {get;private set;}
        public float FieldOfView {get;private set;}=86;
        public float TouchOpacity {get;private set;}=.78f;
        public int TouchLayout {get;private set;}
        public int Palette{get;private set;}public string PaletteName=>new[]{"OBSYDIAN","MIEDŹ","SZMARAGD","AMETYST"}[Palette];
        Material bracerStyle;static readonly Color[] paletteColors={new Color(.07f,.065f,.08f),new Color(.46f,.23f,.08f),new Color(.08f,.42f,.29f),new Color(.39f,.17f,.52f)};
        public float groundFriction=MotionRules.GroundFriction, groundAccel=MotionRules.GroundAcceleration, airAccel=MotionRules.AirAcceleration, moveSpeed=MotionRules.GroundSpeed, gravity=24, jumpSpeed=MotionRules.JumpSpeed;
        float pitch,jumpBuffer,shake,coyote,bobPhase;Vector2 handSway;readonly Transform[] fingers=new Transform[4],distalFingers=new Transform[4];
        // One reusable hard-surface articulated scale replaces five smooth balls.
        static Mesh GauntletScale(){
            var outline=new[]{new Vector2(-.83f,-.48f),new Vector2(.83f,-.48f),new Vector2(1f,0),new Vector2(.64f,.60f),new Vector2(0,.85f),new Vector2(-.64f,.6f),new Vector2(-1,0)};
            int n=outline.Length;var v=new Vector3[n*3+2];var uv=new Vector2[v.Length];float[] h={-.15f,.01f,.45f},factor={.85f,1,.62f};
            for(int j=0;j<3;j++)for(int i=0;i<n;i++){var o=outline[i]*factor[j];v[j*n+i]=new Vector3(o.x,h[j],o.y);uv[j*n+i]=new Vector2(o.x*.45f+.5f,o.y*.45f+.5f);}
            int floor=n*3,tip=floor+1;v[floor]=new Vector3(0,h[0],0);v[tip]=new Vector3(0,h[2],.2f);uv[floor]=uv[tip]=Vector2.one*.5f;
            var tr=new int[n*18];int k=0;
            for(int i=0;i<n;i++){int b=(i+1)%n;tr[k++]=floor;tr[k++]=i;tr[k++]=b;for(int j=0;j<2;j++){int a=j*n+i,c=j*n+b,d=(j+1)*n+b,e=(j+1)*n+i;tr[k++]=a;tr[k++]=d;tr[k++]=c;tr[k++]=a;tr[k++]=e;tr[k++]=d;}tr[k++]=tip;tr[k++]=2*n+b;tr[k++]=2*n+i;}
            var mesh=new Mesh{name="Forged dorsal gauntlet scale",vertices=v,uv=uv,triangles=tr};mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;
        }
        public void Setup(GameLoopManager game,RetroAssets assets)
        {
            Game=game;FieldOfView=ArenaControlRules.Fov(PlayerPrefs.GetFloat("emberarena.fov",86));InvertY=PlayerPrefs.GetInt("emberarena.invertY",0)!=0;TouchLayout=ArenaControlRules.Layout(PlayerPrefs.GetInt("emberarena.touchLayout",0));TouchOpacity=ArenaControlRules.Opacity(PlayerPrefs.GetFloat("emberarena.touchOpacity",.78f));LookSensitivity=ArenaControlRules.Sensitivity(PlayerPrefs.GetFloat("emberarena.sensitivity",1));ReduceMotion=PlayerPrefs.GetInt("emberarena.reduceMotion",0)!=0;Body=gameObject.AddComponent<CharacterController>();Body.height=1.75f;Body.radius=.34f;Body.center=new Vector3(0,.875f,0);Body.stepOffset=.32f;Body.minMoveDistance=0;
            var c=new GameObject("First person").transform;c.SetParent(transform,false);c.localPosition=new Vector3(0,1.56f,0);
            View=c.gameObject.AddComponent<Camera>();View.fieldOfView=FieldOfView;c.gameObject.AddComponent<AudioListener>();
            Hand=new GameObject("Articulated ember gauntlet").transform;Hand.SetParent(c,false);Hand.localPosition=new Vector3(.43f,-.48f,.94f);Hand.localScale=Vector3.one*.81f;Hand.localRotation=Quaternion.Euler(8,-7,11);
            var forearm=assets.Primitive(Hand,PrimitiveType.Capsule,"Tapered leather forearm",assets.Ash,new Vector3(0,-.045f,-.23f),new Vector3(.14f,.155f,.14f));forearm.transform.localRotation=Quaternion.Euler(90,0,0);
            var palm=assets.Primitive(Hand,PrimitiveType.Sphere,"Armored fingerless palm",assets.Obsidian,new Vector3(0,0,.035f),new Vector3(.205f,.13f,.29f));palm.transform.localRotation=Quaternion.Euler(8,0,10);
            for(int i=0;i<4;i++){
                var joint=new GameObject("Finger joint "+i).transform;joint.SetParent(Hand,false);joint.localPosition=new Vector3(-.083f+i*.054f,.012f,.16f);fingers[i]=joint;
                var proximal=assets.Primitive(joint,PrimitiveType.Capsule,"Glove first phalanx",assets.Ash,new Vector3(0,0,.043f),new Vector3(.045f,.055f,.045f));proximal.transform.localRotation=Quaternion.Euler(90,0,0);
                var knuckle=assets.Primitive(joint,PrimitiveType.Sphere,"Copper knuckle guard",assets.Metal,new Vector3(0,.024f,.074f),new Vector3(.046f,.035f,.055f));
                var distal=new GameObject("Finger distal joint "+i).transform;distal.SetParent(joint,false);distal.localPosition=new Vector3(0,0,.074f);distalFingers[i]=distal;
                var tip=assets.Primitive(distal,PrimitiveType.Capsule,"Curved finger tip",assets.Obsidian,new Vector3(0,-.018f,.034f),new Vector3(.038f,.045f,.038f));tip.transform.localRotation=Quaternion.Euler(115,0,0);
                var claw=assets.MeshObject(distal,"Small glint of talon",assets.Dagger,assets.Metal,new Vector3(0,-.032f,.071f));claw.transform.localRotation=Quaternion.Euler(110,0,0);claw.transform.localScale=new Vector3(.20f,.14f,.20f);
            }
            var thumb=assets.Primitive(Hand,PrimitiveType.Capsule,"Articulated thumb",assets.Ash,new Vector3(-.13f,-.013f,.06f),new Vector3(.06f,.09f,.06f));thumb.transform.localRotation=Quaternion.Euler(65,32,-35);
            var wrist=assets.Primitive(Hand,PrimitiveType.Capsule,"Rounded engraved gauntlet cuff",assets.Obsidian,new Vector3(0,-.045f,-.16f),new Vector3(.24f,.126f,.20f));wrist.transform.localRotation=Quaternion.Euler(90,0,12);bracerStyle=assets.Own(new Material(assets.Obsidian));wrist.GetComponent<Renderer>().sharedMaterial=bracerStyle;SetPalette(0,Game.BestTime,false);SetPalette(PlayerPrefs.GetInt("emberarena.palette",0),Game.BestTime,false);
            for(int i=-1;i<=1;i+=2){var inlay=assets.MeshObject(Hand,"Copper guard",assets.Dagger,assets.Metal,new Vector3(i*.11f,.025f,-.13f));inlay.transform.localScale=new Vector3(.43f,.36f,.48f);}
                        for(int j=0;j<3;j++){var seam=assets.MeshObject(Hand,"Chased bronze wrist band",assets.IrisRim,assets.Metal,new Vector3(0,-.039f,-.23f+j*.060f));seam.transform.localRotation=Quaternion.Euler(90,0,0);seam.transform.localScale=new Vector3(.113f,.10f,.09f);}
            var dorsalMesh=assets.Own(GauntletScale());for(int j=0;j<5;j++){var plate=assets.MeshObject(Hand,"Overlapping dorsal scales",dorsalMesh,j==0?assets.Metal:assets.Verdigris,new Vector3(0,.061f,-.07f+j*.040f));plate.transform.localScale=new Vector3(.08f,.055f,.036f);plate.transform.localRotation=Quaternion.Euler(0,0,(j-2)*3);}
            var emblem=assets.MeshObject(Hand,"Gauntlet rune",assets.Gem,assets.Verdigris,new Vector3(0,.063f,-.16f));emblem.transform.localScale=new Vector3(.28f,.12f,.29f);
            Weapon=gameObject.AddComponent<DaggerWeapon>();Weapon.Setup(game,this,assets);
            AutoFire=!Game.SmokeMode&&PlayerPrefs.GetInt("emberarena.autofire",0)==1;
            TouchMode=forceMobileControls||Application.isMobilePlatform||SystemInfo.deviceType==DeviceType.Handheld;aimPreferenceSet=!Game.SmokeMode&&PlayerPrefs.HasKey("emberarena.aimassist");AssistLevel=Game.SmokeMode?(TouchMode?2:0):
                PlayerPrefs.GetInt("emberarena.aimassist",TouchMode?1:0)==0?0:Mathf.Clamp(PlayerPrefs.GetInt("emberarena.assistlevel",2),1,3);
            GuardVisible=Game.SmokeMode||PlayerPrefs.GetInt("emberarena.safearena",1)!=0;if(Game.GuardRing)Game.GuardRing.SetActive(GuardVisible);
            if(Application.isMobilePlatform){Screen.autorotateToPortrait=false;Screen.autorotateToPortraitUpsideDown=false;Screen.autorotateToLandscapeLeft=true;Screen.autorotateToLandscapeRight=true;Screen.orientation=ScreenOrientation.AutoRotation;}
            ResetPlayer();
        }
        public void TouchActivated(){TouchMode=true;if(!aimPreferenceSet)AssistLevel=2;Game.ActivateTouch();}
        public void SetAimAssist(bool value)=>SetAssistLevel(value?2:0);
        public void SetAssistLevel(int level){
            AssistLevel=Mathf.Clamp(level,0,3);aimPreferenceSet=true;assistTarget=null;freeLook=0;
            if(Game.SmokeMode)return;
            PlayerPrefs.SetInt("emberarena.aimassist",AimAssist?1:0);
            PlayerPrefs.SetInt("emberarena.assistlevel",AssistLevel);PlayerPrefs.Save();
        }
        public void SetSafeArena(bool value){GuardVisible=value;if(Game.GuardRing)Game.GuardRing.SetActive(value);if(!Game.SmokeMode){PlayerPrefs.SetInt("emberarena.safearena",value?1:0);PlayerPrefs.Save();}}
        bool dashRequested;
        Vector3 dashDirection;
        public void QueueDash(){if(Game.Playing){if(fixedInputActive)fixedInput.Push(SimulationAction.Dash);else dashRequested=true;}}
        public void QueueWeaponCycle(){if(fixedInputActive){if(Game.Playing)fixedInput.Push(SimulationAction.CycleWeapon);}else Weapon.CycleMode();}
        public void CancelDashInput(){dashRequested=false;}
        // Always enforce the mathematical edge, even if the player hides the glowing ring.
        public bool EnsureArenaPosition(){
            var p=transform.position;float x=p.x,y=p.y,z=p.z;
            if(!Game.RecoverArena(ref x,ref y,ref z))return false;
            Body.enabled=false;transform.position=new Vector3(x,y,z);Body.enabled=true;Velocity=Vector3.zero;FrameDisplacement=Vector3.zero;Physics.SyncTransforms();return true;
        }
        public void ResolveBodyPush(Vector3 push){
            if(!Game.Playing||!Body.enabled)return;
            push.y=0;var before=transform.position;var after=before+Vector3.ClampMagnitude(push,.65f);
            if(SafeArena){float x=after.x,z=after.z;Game.ClampArena(ref x,ref z);after.x=x;after.z=z;}
            Body.Move(after-before);FrameDisplacement+=transform.position-before;
        }
        public void QueueJump(){if(fixedInputActive){if(Game.Playing)fixedInput.Push(SimulationAction.Jump);}else jumpBuffer=MotionRules.JumpBuffer;}
        public Vector3 FrameDisplacement {get; private set;}
        public void ResetPlayer()
        {
            if(Body)Body.enabled=false;transform.position=new Vector3(0,.12f,0);transform.rotation=Quaternion.identity;
            if(Body)Body.enabled=true;
            ClearFixedInput();CancelDashInput();dashDirection=FrameDisplacement=Vector3.zero;assistTarget=null;
            assistTarget=null;freeLook=0;Velocity=Vector3.zero;pitch=jumpBuffer=shake=coyote=bobPhase=0;handSway=Vector2.zero;TouchMove=TouchLook=Vector2.zero;TouchFire=TouchHoming=false;
            if(View){View.fieldOfView=FieldOfView;View.transform.localRotation=Quaternion.identity;View.transform.localPosition=new Vector3(0,1.56f,0);}
        }
        public void SetSensitivity(float value){LookSensitivity=ArenaControlRules.Sensitivity(value);PlayerPrefs.SetFloat("emberarena.sensitivity",LookSensitivity);PlayerPrefs.Save();}
        public void SetReduceMotion(bool value){ReduceMotion=value;if(!Game.SmokeMode){PlayerPrefs.SetInt("emberarena.reduceMotion",value?1:0);PlayerPrefs.Save();}if(value&&Game.Renderer)Game.Renderer.ClearSanityEffects();}
        bool SetPalette(int value,float best,bool persist){if(value<0||value>=paletteColors.Length||!AtmosphereRules.PaletteUnlocked(value,best))return false;Palette=value;bracerStyle.color=paletteColors[value];if(persist&&!Game.SmokeMode){PlayerPrefs.SetInt("emberarena.palette",Palette);PlayerPrefs.Save();}return true;}
        public void CyclePalette(){SetPalette(AtmosphereRules.NextPalette(Palette,Game.BestTime),Game.BestTime,true);}
        public string NextPaletteHint=>Game.BestTime<30?"30s":Game.BestTime<60?"60s":Game.BestTime<120?"120s":"MAX";
        public bool VerifySmokePalette(){if(!Game.SmokeMode)return false;int before=Palette;bool ok=!SetPalette(3,0,false)&&SetPalette(2,60,false)&&bracerStyle.color==paletteColors[2];SetPalette(before,Game.BestTime,false);return ok;}
        public void SetFov(float value){FieldOfView=ArenaControlRules.Fov(value);View.fieldOfView=FieldOfView;if(!Game.SmokeMode){PlayerPrefs.SetFloat("emberarena.fov",FieldOfView);PlayerPrefs.Save();}}
        public void SetInvertY(bool value){InvertY=value;if(!Game.SmokeMode){PlayerPrefs.SetInt("emberarena.invertY",value?1:0);PlayerPrefs.Save();}}
        public void SetTouchLayout(int value){TouchLayout=ArenaControlRules.Layout(value);if(!Game.SmokeMode){PlayerPrefs.SetInt("emberarena.touchLayout",TouchLayout);PlayerPrefs.Save();}}
        public void SetTouchOpacity(float value){TouchOpacity=ArenaControlRules.Opacity(value);if(!Game.SmokeMode){PlayerPrefs.SetFloat("emberarena.touchOpacity",TouchOpacity);PlayerPrefs.Save();}}
        public void Kick(float amount){shake=Mathf.Max(shake,amount*(ReduceMotion?.24f:1f));}
        public void DaggerJump(Vector3 direction)
        {
            float downward=Vector3.Dot(direction,Vector3.down);if(downward<=.42f)return;
            var v=Velocity;v.y=Mathf.Min(17,Mathf.Max(v.y,0)+11.8f+downward*3.1f);v-=new Vector3(direction.x,0,direction.z)*5.5f;Velocity=v;Kick(2.4f);
        }
        public void PoseHand(float dt,bool firing,float recoil,float spring=0)
        {
            float motion=ReduceMotion?.2f:1f;float flow=Velocity.magnitude;float arc=Mathf.Sin(bobPhase)*Mathf.Min(1,flow/8)*motion;
            float slip=Game.Dash.Remaining/RiftStep.Duration*motion;
            float stress=Mathf.Clamp01((55f-Game.Sanity.Value)/55f)*motion;
            float time=Game.GameTime;
            float tremor=(Mathf.Sin(time*27f)+.36f*Mathf.Sin(time*41f))*stress;
            float bend=TouchMode?8f:12f;
            // Directly animate the hand, never the player's targeting camera.
            Quaternion pose=Quaternion.Euler(8-spring*bend*motion+arc*2+slip*27+tremor*1.8f,
                -7+handSway.x*1.6f*motion,11+handSway.y*.7f*motion+arc*2-slip*32+spring*3.1f*motion+tremor);
            Hand.localRotation=Quaternion.Slerp(Hand.localRotation,pose,1-Mathf.Exp(-dt*22));
            for(int i=0;i<fingers.Length;i++)if(fingers[i]){
                bool casting=i==0;
                float curl=22+(firing?(casting?12f:5f):0)+(casting?spring*34f:recoil*9f)*motion+Mathf.Sin(time*3+i*.8f)*2*motion;
                fingers[i].localRotation=Quaternion.Slerp(fingers[i].localRotation,Quaternion.Euler(curl,(i-1.5f)*3,0),1-Mathf.Exp(-dt*24));
                if(distalFingers[i])distalFingers[i].localRotation=Quaternion.Euler(8+(casting?spring*36f:recoil*7f)*motion,0,0);
            }
        }
        int ReadModeEdge(){
            if(Input.GetKeyDown(KeyCode.Q))return -2;
            if(Input.GetKeyDown(KeyCode.Alpha1))return (int)FocusMode.Daggers;
            if(Input.GetKeyDown(KeyCode.Alpha2))return (int)FocusMode.Lance;
            if(Input.GetKeyDown(KeyCode.Alpha3))return (int)FocusMode.Scythe;
            if(Input.GetKeyDown(KeyCode.Alpha4))return (int)FocusMode.EmberStar;
            if(Input.GetKeyDown(KeyCode.Alpha5))return (int)FocusMode.StormOrb;
            if(!TouchMode){float scroll=Input.mouseScrollDelta.y;if(scroll>.05f)return -2;if(scroll<-.05f)return -3;}
            return -1;
        }
        PlayerInputFrame CaptureFrameInput(){
            int mode=ReadModeEdge();
            Vector2 look=TouchMode?TouchLook*(.19f*MobileDisplayRules.TouchLookScale(Mathf.RoundToInt(Screen.safeArea.height))):new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"))*2.15f;
            look*=LookSensitivity;TouchLook=Vector2.zero;
            Vector2 axis=TouchMode?TouchMove:new Vector2((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0));
            bool dash=dashRequested||Input.GetKeyDown(KeyCode.F)||Input.GetKeyDown(KeyCode.LeftControl);
            dashRequested=false;
            return new PlayerInputFrame(axis.x,axis.y,look.x,look.y,TouchMode?TouchFire:Input.GetMouseButton(0),
                TouchMode?TouchHoming:Input.GetMouseButton(1)||Input.GetKey(KeyCode.E)||Input.GetKey(KeyCode.LeftShift),dash,Input.GetKeyDown(KeyCode.Space),mode);
        }
        bool CanReadInput(){
            if(Input.touchCount>0&&!TouchMode)TouchActivated();
            if(!Game.Playing){TouchLook=Vector2.zero;return false;}
            return TouchMode||Cursor.lockState==CursorLockMode.Locked;
        }
        // Legacy survival path: poll once, simulate once, retain original timing.
        public void Tick(float dt){
            if(!CanReadInput())return;
            SimulateInput(dt,Time.unscaledDeltaTime,CaptureFrameInput());
        }
        public void BeginFixedInput(){
            if(fixedInputActive)return;
            fixedInput.Clear();dashRequested=false;fixedInputActive=true;
        }
        public void EndFixedInput(){
            ClearFixedInput();fixedInputActive=false;
        }
        public void ClearFixedInput(){
            fixedInput.Clear();dashRequested=false;
            if(fixedInputActive){TouchMove=TouchLook=Vector2.zero;touchFire=touchHoming=false;jumpBuffer=0;}
        }
        // Called once per render frame, before scheduled steps. Event-system
        // touch press/release transitions already arrive through property setters.
        public void CaptureFixedInput(){
            if(!fixedInputActive||!CanReadInput())return;
            var input=CaptureFrameInput();
            fixedInput.Capture(input.MoveX,input.MoveY,input.LookX,input.LookY,input.Fire,input.Alternate);
            if(input.Dash)fixedInput.Push(SimulationAction.Dash);
            if(input.Jump)fixedInput.Push(SimulationAction.Jump);
            if(input.Mode==-2)fixedInput.Push(SimulationAction.CycleWeapon);
            else if(input.Mode==-3)fixedInput.Push(SimulationAction.CycleWeaponBackward);
            else if(input.Mode>=0)fixedInput.Push((SimulationAction)((int)SimulationAction.SelectDaggers+input.Mode));
            if(!TouchMode&&Input.GetMouseButtonDown(0))fixedInput.Push(SimulationAction.Fire);
            if(!TouchMode&&(Input.GetMouseButtonDown(1)||Input.GetKeyDown(KeyCode.E)||Input.GetKeyDown(KeyCode.LeftShift)))fixedInput.Push(SimulationAction.Alternate);
        }
        // No Input or Time calls in this simulation path; rendering/skills remain
        // owned by the outer loop. unscaledStep represents this simulated slice.
        public void TickFixed(float dt,float unscaledStep){
            if(fixedInputActive&&Game.Playing)SimulateInput(dt,unscaledStep,fixedInput.Consume());
        }
        void SimulateInput(float dt,float unscaledStep,PlayerInputFrame input){
            if(input.Mode==-2)Weapon.CycleMode();
            else if(input.Mode==-3)Weapon.CycleModeBackward();
            else if(input.Mode>=0)Weapon.SelectMode((FocusMode)input.Mode);
            Vector2 look=new Vector2(input.LookX,input.LookY);
            handSway=Vector2.Lerp(handSway,Vector2.ClampMagnitude(look,10),Mathf.Min(1,dt*12));
            transform.Rotate(0,look.x,0);
            pitch=Mathf.Clamp(pitch-(InvertY?-look.y:look.y),-88f,88f);
            shake=Mathf.MoveTowards(shake,0,16f*dt);float wave=Mathf.Sin(Game.GameTime*77)*shake;
            float flatSpeed=new Vector2(Velocity.x,Velocity.z).magnitude;bobPhase+=dt*Mathf.Min(14,flatSpeed*1.25f);float bob=(ReduceMotion?.006f:.035f)*Mathf.Clamp01(flatSpeed/8)*(Body.isGrounded?1:0);
            View.transform.localPosition=Vector3.Lerp(View.transform.localPosition,new Vector3(Mathf.Sin(bobPhase*.5f)*bob*.5f,1.56f+Mathf.Sin(bobPhase)*bob,0),Mathf.Min(1,dt*14));
            View.transform.localRotation=Quaternion.Euler(pitch+wave,0,wave*.3f);
            Vector2 axis=Vector2.ClampMagnitude(new Vector2(input.MoveX,input.MoveY),1);
            Vector3 wish=transform.right*axis.x+transform.forward*axis.y;
            if(input.Dash&&Game.Dash.Begin(Game.Profile.DashSeconds)){
                struckEdge=false;
                dashDirection=wish.sqrMagnitude>.04f?wish.normalized:transform.forward;
                Game.Pool.Sparks(transform.position+Vector3.up*.48f,7);
                Game.Audio.Play(Sfx.HomingShot,transform.position,.53f,.72f,true);
                Kick(1.05f);
            }
            float dashStep=Game.Dash.Tick(dt);
            if(input.Jump)jumpBuffer=MotionRules.JumpBuffer;
            jumpBuffer=Mathf.Max(0,jumpBuffer-dt);
            bool ground=Body.isGrounded&&Velocity.y<=0;if(ground)coyote=MotionRules.CoyoteWindow;else coyote=Mathf.Max(0,coyote-dt);
            Vector3 v=Velocity,flat=new Vector3(v.x,0,v.z);
            if(ground){float speed=flat.magnitude;if(speed>0){float dec=Mathf.Max(speed,2)*groundFriction*dt;flat*=Mathf.Max(0,speed-dec)/speed;}if(v.y<=0)v.y=-1f;}
            float speedMax=moveSpeed*Game.Relics.SpeedMultiplier*Game.Profile.Agility*HeroRules.Speed(Game.RunHero);
            float weather=Game.Weather.MoveMultiplier;float desired=MotionRules.WishSpeed(ground,wish.magnitude,speedMax)*weather;float add=desired-Vector3.Dot(flat,wish.normalized);
            if(add>0)flat+=wish.normalized*Mathf.Min(add,(ground?groundAccel:airAccel)*desired*dt);
            flat=Vector3.ClampMagnitude(flat,19.5f*weather);
            if(MotionRules.CanJump(jumpBuffer,ground,coyote)){v.y=jumpSpeed;jumpBuffer=coyote=0;}
            else if(!ground)v.y-=gravity*Game.ArenaEvents.Gravity*dt;
            v.x=flat.x;v.z=flat.z;
            // Do not compound dash distance with the current strafe velocity.
            Vector3 step=dashStep>0?dashDirection*dashStep+Vector3.up*(v.y*dt):v*dt;
            var previous=transform.position;
            if(SafeArena){
                Vector3 goal=previous+step;float x=goal.x,z=goal.z;
                if(Game.ClampArena(ref x,ref z)){
                    if(dashStep>0&&!struckEdge){
                        struckEdge=true;
                        Game.Pool.Impact(previous+Vector3.up*.62f,Game.Assets.ProjectileCyan,.85f);
                        Game.Audio.Play(Sfx.EnemyDeflect,previous,.42f,1.35f,true);
                        if(Game.Relics.Rank(PerkKind.Breakwater)>0)Game.Pool.SoulPulse(previous);
                    }
                    step.x=x-previous.x;step.z=z-previous.z;
                    var normal=new Vector3(x,0,z).normalized;float outward=Vector3.Dot(v,normal);if(outward>0)v-=normal*outward;
                }
            }
            step=Game.Pool.ResolvePlayerStep(previous,step,out var bodyContact,out var bodyNormal);
            if(bodyContact){
                Game.EnemyContact(bodyContact.transform.position,bodyContact.CollisionDamage);
                if(!Game.Playing)return;
                float into=Vector3.Dot(v,bodyNormal);if(into<0)v-=bodyNormal*into;
                if(SafeArena){float x=previous.x+step.x,z=previous.z+step.z;Game.ClampArena(ref x,ref z);step.x=x-previous.x;step.z=z-previous.z;}
            }
            var hit=Body.Move(step);
            bool recovered=EnsureArenaPosition();if(recovered)v=Vector3.zero;
            FrameDisplacement=recovered?Vector3.zero:transform.position-previous;
            if((hit&CollisionFlags.Above)!=0&&v.y>0)v.y=0;Velocity=v;
            if(ArenaRules.FallDeath(transform.position.y)){Game.Die("VOID");return;}
            bool fire=input.Fire;
            bool homing=input.Alternate;
            // Soft, visible-target tracking. Deliberate swipes take precedence over any assist.
            float turnRate=look.magnitude/Mathf.Max(.005f,unscaledStep);
            freeLook=turnRate>38?.17f:Mathf.Max(0,freeLook-unscaledStep);
            if(AimAssist&&freeLook<=0&&Game.Pool.TryAimTarget(View.transform.position,View.transform.forward,assistTarget,out var target,AssistLevel)){
                assistTarget=target;Vector3 dir=target.Aim-View.transform.position;
                if(dir.sqrMagnitude>.001f){
                    Quaternion desiredRotation=Quaternion.LookRotation(dir);
                    float speed=(fire||homing?175f:92f)*(AssistLevel==1?.5f:AssistLevel==3?1.38f:1f)
                        *Mathf.Clamp01(1-turnRate/38);
                    if(fire||homing){
                        var lead=target.Travel*MobileAssistRules.LeadTime(dir.magnitude,Weapon.Mode,homing);
                        desiredRotation=Quaternion.LookRotation(dir+Vector3.ClampMagnitude(lead,dir.magnitude*.19f));
                    }
                    float error=Quaternion.Angle(View.transform.rotation,desiredRotation);
                    speed=Mathf.Min(speed,error*(AssistLevel==1?7:16));
                    float yaw=Mathf.MoveTowardsAngle(transform.eulerAngles.y,desiredRotation.eulerAngles.y,dt*speed);
                    transform.rotation=Quaternion.Euler(0,yaw,0);
                    float targetPitch=Mathf.DeltaAngle(0,desiredRotation.eulerAngles.x);
                    pitch=Mathf.Clamp(Mathf.MoveTowards(pitch,targetPitch,dt*speed*.72f),-88,88);
                    View.transform.localRotation=Quaternion.Euler(pitch+wave,0,wave*.3f);
                }
            }else assistTarget=null;
            float speedFov=ReduceMotion?0:Mathf.Clamp01(flatSpeed/12f)*5+(Game.Dash.Dodging?3:0);
            View.fieldOfView=Mathf.Lerp(View.fieldOfView,Mathf.Min(110,FieldOfView+speedFov),Mathf.Min(1,dt*7));
            bool automatic=false;
            if(TouchMode&&AutoFire&&!fire&&!homing&&freeLook<=0&&Game.Playing){
                // With assist off the player still aims by hand. AUTO never rotates the view.
                EnemyBase candidate=assistTarget;
                if(!AimAssist)Game.Pool.TryAimTarget(View.transform.position,View.transform.forward,null,out candidate,1);
                if(candidate&&candidate.Armed){
                    Vector3 delta=candidate.Aim-View.transform.position;
                    float distance=delta.magnitude;
                    automatic=MobileAssistRules.AutoShot(AutoFire,fire,homing,Vector3.Dot(View.transform.forward,delta.normalized),distance,Game.Renderer.Sight);
                }
            }
            Weapon.Tick(dt,fire||automatic,homing,automatic);
        }
    }
}
