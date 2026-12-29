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
        public bool TouchFire, TouchHoming;
        public bool TouchMode { get; private set; }
        public Vector3 Velocity { get; private set; }
        public float LookSensitivity {get;private set;}=1;
        public bool ReduceMotion {get;private set;}
        public bool InvertY {get;private set;}
        public float FieldOfView {get;private set;}=86;
        public float TouchOpacity {get;private set;}=.78f;
        public int TouchLayout {get;private set;}
        public int Palette{get;private set;}public string PaletteName=>new[]{"OBSYDIAN","MIEDŹ","SZMARAGD","AMETYST"}[Palette];
        Material bracerStyle;static readonly Color[] paletteColors={new Color(.07f,.065f,.08f),new Color(.46f,.23f,.08f),new Color(.08f,.42f,.29f),new Color(.39f,.17f,.52f)};
        public float groundFriction=8, groundAccel=42, airAccel=15, moveSpeed=8.5f, gravity=24, jumpSpeed=8.1f;
        float pitch,jumpBuffer,shake;
        public void Setup(GameLoopManager game,RetroAssets assets)
        {
            Game=game;FieldOfView=ArenaControlRules.Fov(PlayerPrefs.GetFloat("emberarena.fov",86));InvertY=PlayerPrefs.GetInt("emberarena.invertY",0)!=0;TouchLayout=ArenaControlRules.Layout(PlayerPrefs.GetInt("emberarena.touchLayout",0));TouchOpacity=ArenaControlRules.Opacity(PlayerPrefs.GetFloat("emberarena.touchOpacity",.78f));LookSensitivity=Mathf.Clamp(PlayerPrefs.GetFloat("emberarena.sensitivity",1),.7f,1.35f);ReduceMotion=PlayerPrefs.GetInt("emberarena.reduceMotion",0)!=0;Body=gameObject.AddComponent<CharacterController>();Body.height=1.75f;Body.radius=.34f;Body.center=new Vector3(0,.875f,0);Body.stepOffset=.32f;Body.minMoveDistance=0;
            var c=new GameObject("First person").transform;c.SetParent(transform,false);c.localPosition=new Vector3(0,1.56f,0);
            View=c.gameObject.AddComponent<Camera>();View.fieldOfView=FieldOfView;c.gameObject.AddComponent<AudioListener>();
            Hand=new GameObject("Ember hand").transform;Hand.SetParent(c,false);Hand.localPosition=new Vector3(.43f,-.41f,.84f);
            var palm=assets.Primitive(Hand,PrimitiveType.Sphere,"Palm",assets.Ash,Vector3.zero,new Vector3(.20f,.22f,.33f));palm.transform.localRotation=Quaternion.Euler(18,0,20);
            for(int i=0;i<4;i++){var finger=assets.Primitive(Hand,PrimitiveType.Capsule,"Finger",assets.Ash,new Vector3(-.085f+i*.052f,.04f,.16f),new Vector3(.045f,.095f,.045f));finger.transform.localRotation=Quaternion.Euler(76,0,0);}
            var wrist=assets.Primitive(Hand,PrimitiveType.Cube,"Obsidian bracer",assets.Obsidian,new Vector3(0,-.06f,-.15f),new Vector3(.25f,.19f,.17f));wrist.transform.localRotation=Quaternion.Euler(4,0,14);bracerStyle=assets.Own(new Material(assets.Obsidian));wrist.GetComponent<Renderer>().sharedMaterial=bracerStyle;SetPalette(0,Game.BestTime,false);SetPalette(PlayerPrefs.GetInt("emberarena.palette",0),Game.BestTime,false);
            for(int i=-1;i<=1;i+=2){var inlay=assets.MeshObject(Hand,"Copper guard",assets.Dagger,assets.Amber,new Vector3(i*.105f,.025f,-.13f));inlay.transform.localScale=new Vector3(.5f,.4f,.55f);}
            Weapon=gameObject.AddComponent<DaggerWeapon>();Weapon.Setup(game,this,assets);
            TouchMode=forceMobileControls||Application.isMobilePlatform||SystemInfo.deviceType==DeviceType.Handheld;
            if(Application.isMobilePlatform){Screen.autorotateToPortrait=false;Screen.autorotateToPortraitUpsideDown=false;Screen.autorotateToLandscapeLeft=true;Screen.autorotateToLandscapeRight=true;Screen.orientation=ScreenOrientation.AutoRotation;}
            ResetPlayer();
        }
        public void TouchActivated(){TouchMode=true;Game.ActivateTouch();}
        public void QueueJump(){jumpBuffer=.14f;}
        public void RequestRestart(){Game.Restart();}
        public void ResetPlayer()
        {
            if(Body)Body.enabled=false;transform.position=new Vector3(0,.12f,0);transform.rotation=Quaternion.identity;
            if(Body)Body.enabled=true;
            Velocity=Vector3.zero;pitch=jumpBuffer=shake=0;TouchMove=TouchLook=Vector2.zero;TouchFire=TouchHoming=false;
            if(View)View.transform.localRotation=Quaternion.identity;
        }
        public void SetSensitivity(float value){LookSensitivity=Mathf.Clamp(value,.7f,1.35f);PlayerPrefs.SetFloat("emberarena.sensitivity",LookSensitivity);PlayerPrefs.Save();}
        public void SetReduceMotion(bool value){ReduceMotion=value;PlayerPrefs.SetInt("emberarena.reduceMotion",value?1:0);PlayerPrefs.Save();}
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
            if(Vector3.Dot(direction,Vector3.down)<=.42f)return;
            var v=Velocity;v.y=Mathf.Max(v.y,0)+11f;v-=new Vector3(direction.x,0,direction.z)*5.5f;Velocity=v;Kick(2.4f);
        }
        public void Tick(float dt)
        {
            if(Input.touchCount>0&&!TouchMode)TouchActivated();
            if(Input.GetKeyDown(KeyCode.R)){RequestRestart();return;}
            if(!Game.Playing){TouchLook=Vector2.zero;return;}
            if(!TouchMode&&Cursor.lockState!=CursorLockMode.Locked)return;
            if(Input.GetKeyDown(KeyCode.Q))Weapon.CycleMode();
            else if(Input.GetKeyDown(KeyCode.Alpha1))Weapon.SelectMode(FocusMode.Daggers);
            else if(Input.GetKeyDown(KeyCode.Alpha2))Weapon.SelectMode(FocusMode.Lance);
            else if(Input.GetKeyDown(KeyCode.Alpha3))Weapon.SelectMode(FocusMode.Scythe);
            Vector2 look=TouchMode?TouchLook*(.19f*MobileDisplayRules.TouchLookScale(Mathf.RoundToInt(Screen.safeArea.height))):new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"))*2.15f;
            look*=LookSensitivity;TouchLook=Vector2.zero;
            transform.Rotate(0,look.x,0);
            pitch=Mathf.Clamp(pitch-(InvertY?-look.y:look.y),-88f,88f);
            shake=Mathf.MoveTowards(shake,0,16f*dt);float wave=Mathf.Sin(Game.GameTime*77)*shake;
            View.transform.localRotation=Quaternion.Euler(pitch+wave,0,wave*.3f);
            Vector2 axis=TouchMode?TouchMove:new Vector2((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0));
            axis=Vector2.ClampMagnitude(axis,1);
            Vector3 wish=transform.right*axis.x+transform.forward*axis.y;
            if(Input.GetKeyDown(KeyCode.Space))QueueJump();
            jumpBuffer=Mathf.Max(0,jumpBuffer-dt);
            bool ground=Body.isGrounded;
            Vector3 v=Velocity,flat=new Vector3(v.x,0,v.z);
            if(ground){float speed=flat.magnitude;if(speed>0){float dec=Mathf.Max(speed,2)*groundFriction*dt;flat*=Mathf.Max(0,speed-dec)/speed;}if(v.y<=0)v.y=-1f;}
            float speedMax=moveSpeed*Game.Relics.SpeedMultiplier;
            float add=speedMax*wish.magnitude-Vector3.Dot(flat,wish.normalized);
            if(add>0)flat+=wish.normalized*Mathf.Min(add,(ground?groundAccel:airAccel)*speedMax*dt);
            flat=Vector3.ClampMagnitude(flat,22f);
            if(ground&&jumpBuffer>0){v.y=jumpSpeed;jumpBuffer=0;}
            else if(!ground)v.y-=gravity*dt;
            v.x=flat.x;v.z=flat.z;
            var hit=Body.Move(v*dt);if((hit&CollisionFlags.Above)!=0&&v.y>0)v.y=0;Velocity=v;
            if(ArenaRules.FallDeath(transform.position.y)){Game.Die("VOID");return;}
            bool fire=TouchMode?TouchFire:Input.GetMouseButton(0);
            bool homing=TouchMode?TouchHoming:Input.GetMouseButton(1)||Input.GetKey(KeyCode.E)||Input.GetKey(KeyCode.LeftShift);
            Weapon.Tick(dt,fire,homing);
        }
    }
}
