using UnityEngine;
using UnityEngine.Rendering;

namespace EmberArena
{
    // Fixed world-space cosmic silhouettes. No physics, enemy AI or per-frame allocations.
    public sealed class AbyssWatchers:MonoBehaviour
    {
        sealed class Figure
        {
            public Transform root,head,eye,iris;
            public readonly Transform[] tendrils=new Transform[8];
            public readonly Quaternion[] rest=new Quaternion[8];
            public MeshRenderer[] renderers;
            public Vector3 anchor;
            public float height;
        }
        readonly Figure[] figures=new Figure[WatcherRules.Count];
        GameLoopManager game;
        Material skin,veins,eyeMaterial;
        bool ready;
        static readonly int SkyEyeId=Shader.PropertyToID("_EyePose");
        Material skyEyeMaterial;Vector4 skyEye;bool skyEyeSet;
        public void Setup(GameLoopManager owner,RetroAssets assets)
        {
            game=owner;
            var shader=Resources.Load<Shader>("WatcherSkin");
            if(!shader||!shader.isSupported)return;
            skin=assets.Own(new Material(shader));skin.SetColor("_Base",new Color(.045f,.023f,.069f));skin.SetColor("_Rim",new Color(.20f,.105f,.34f));
            veins=assets.Own(new Material(shader));veins.SetColor("_Base",new Color(.035f,.023f,.047f));veins.SetColor("_Rim",new Color(.12f,.29f,.30f));
            eyeMaterial=assets.Own(new Material(shader));eyeMaterial.SetColor("_Base",new Color(.28f,.055f,.022f));eyeMaterial.SetColor("_Rim",new Color(.89f,.45f,.13f));
            for(int i=0;i<figures.Length;i++)figures[i]=Build(assets,i);
            ready=true;
        }
        static Transform Part(RetroAssets a,Transform p,string name,Mesh mesh,Material mat,Vector3 position,Vector3 scale,Quaternion rotation)
        {
            var obj=a.MeshObject(p,name,mesh,mat,position);var r=obj.GetComponent<MeshRenderer>();
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            var t=obj.transform;t.localScale=scale;t.localRotation=rotation;return t;
        }
        Figure Build(RetroAssets a,int index)
        {
            var f=new Figure();
            float rad=WatcherRules.Angle(index)*Mathf.Deg2Rad;
            f.height=22.3f+index*2f;
            f.anchor=new Vector3(Mathf.Sin(rad)*WatcherRules.Radius,f.height,Mathf.Cos(rad)*WatcherRules.Radius);
            f.root=new GameObject("Obserwator Wieczności "+(index+1)).transform;f.root.SetParent(transform,false);
            f.root.position=f.anchor;f.root.rotation=Quaternion.LookRotation(-new Vector3(f.anchor.x,0,f.anchor.z),Vector3.up);
            f.head=new GameObject("Żywa twarz").transform;f.head.SetParent(f.root,false);
            // Ridges, mantle and asymmetrical crest give the eye a body rather than a sky decal.
            Part(a,f.head,"Żebrowana czaszka",a.VeilShell,skin,new Vector3(0,0,0),new Vector3(5.3f,4.7f,4.0f),Quaternion.identity);
            Part(a,f.head,"Suchy pancerz",a.SquidShell,veins,new Vector3(0,3.8f,-.5f),new Vector3(7.4f,5.1f,5.9f),Quaternion.identity);
            for(int side=-1;side<=1;side+=2)
            {
                Part(a,f.head,"Płetwa korony",a.Tendril,veins,new Vector3(side*3.5f,4.4f,-.3f),new Vector3(6.7f,8.0f,5.4f),Quaternion.Euler(0,side==-1?180:0,180+side*25));
                Part(a,f.head,"Policzek",a.SquidShell,skin,new Vector3(side*3.5f,-.55f,.5f),new Vector3(3.0f,3.6f,3.2f),Quaternion.Euler(0,0,side*27f));
            }
            // An elongated obsidian eye socket and a warm, active slit.
            Part(a,f.head,"Oprawa oka",a.OracleShell,skin,new Vector3(0,.35f,3.2f),new Vector3(4.1f,1.52f,1.85f),Quaternion.identity);
            f.eye=Part(a,f.head,"Tęczówka",a.OracleShell,eyeMaterial,new Vector3(0,.42f,4.25f),new Vector3(3.0f,1.02f,.60f),Quaternion.identity);
            f.iris=Part(a,f.head,"Źrenica",a.OracleShell,skin,new Vector3(0,.42f,4.72f),new Vector3(.35f,.86f,.33f),Quaternion.identity);
            for(int i=0;i<f.tendrils.Length;i++)
            {
                float a0=(i+.45f)*Mathf.PI*2/f.tendrils.Length;
                float length=9.6f+(i%3)*1.3f;
                f.rest[i]=Quaternion.Euler(Mathf.Sin(a0)*25,Mathf.Cos(a0)*24,Mathf.Cos(a0)*28);
                f.tendrils[i]=Part(a,f.head,"Macka "+(i+1),a.Tendril,i%2==0?skin:veins,
                   new Vector3(Mathf.Cos(a0)*3.1f,-4f-length*.28f,Mathf.Sin(a0)*2.1f),new Vector3(5.0f,length,4.6f),f.rest[i]);
            }
            f.renderers=f.root.GetComponentsInChildren<MeshRenderer>(true);f.root.gameObject.SetActive(false);return f;
        }
        void LateUpdate(){UpdateSkyEye();if(ready)Pose();}
        // Tiny shader-only gaze derived from bounded arena position and run state.
        // No camera rotation coupling, new object, light or framebuffer effect.
        public static Vector4 SkyEyePose(Vector3 position,float sanity,int wave,bool reduced,bool desktopDetail){
            Vector2 gaze=new Vector2(.986f*position.x-.166f*position.z,.96f*(position.y-1.6f)-.27f*(.166f*position.x+.986f*position.z));
            gaze=Vector2.ClampMagnitude(gaze*(.175f/ArenaRules.Radius),.175f);
            float threat=Mathf.Clamp01((1-Mathf.Clamp01(sanity/100f))*.76f+Mathf.Clamp01((wave-1)/12f)*.24f);
            return new Vector4(reduced?0:gaze.x,reduced?0:gaze.y,threat,desktopDetail?1:0);
        }
        void UpdateSkyEye(){
            if(!game||!game.Player||!game.Renderer)return;
            Material sky=RenderSettings.skybox;if(!sky||!sky.HasProperty(SkyEyeId))return;
            bool detail=!Application.isMobilePlatform&&game.Renderer.Quality>=2;
            bool reduced=game.Player.ReduceMotion;
            bool active=game.Playing&&(!game.Prologue||!game.Prologue.Active);
            Vector4 next=active?SkyEyePose(game.Player.transform.position,game.Sanity.Value,game.WaveNumber,reduced,detail):
                game.MainMenu||!skyEyeSet?new Vector4(0,0,0,detail?1:0):new Vector4(reduced?0:skyEye.x,reduced?0:skyEye.y,skyEye.z,detail?1:0);
            if(active&&skyEyeSet&&!reduced){float k=Mathf.Clamp01(Time.deltaTime*6);next.x=Mathf.Lerp(skyEye.x,next.x,k);next.y=Mathf.Lerp(skyEye.y,next.y,k);next.z=Mathf.Lerp(skyEye.z,next.z,k);}
            if(sky!=skyEyeMaterial||!skyEyeSet||(next-skyEye).sqrMagnitude>.000002f){skyEyeMaterial=sky;skyEye=next;skyEyeSet=true;sky.SetVector(SkyEyeId,next);}
        }
        public bool VerifySmokeSkyEye(){
            UpdateSkyEye();if(!game.SmokeMode||!skyEyeSet||!skyEyeMaterial)return false;
            Vector4 v=skyEyeMaterial.GetVector(SkyEyeId);
            return v.x*v.x+v.y*v.y<=.175f*.175f+.0001f&&v.z>=0&&v.z<=1&&(!game.Player.ReduceMotion||Mathf.Abs(v.x)+Mathf.Abs(v.y)<.0001f)&&(!Application.isMobilePlatform||v.w==0);
        }
        void Pose()
        {
            bool visible=game.Playing&&!game.Prologue.Active&&(!game.Presentation||!game.Presentation.OpenActive);
            float time=WatcherRules.Motion(game.GameTime,game.Player.ReduceMotion);
            float focus=WatcherRules.Arousal(game.GameTime,game.Sanity.Value,game.Pool.ActiveBoss!=null);
            // Leave all objects already allocated, and stop updates outside the combat scene.
            foreach(var f in figures)
            {
                if(f.root.gameObject.activeSelf!=visible)f.root.gameObject.SetActive(visible);
                if(!visible)continue;
                float offset=f.height*.42f;
                f.root.position=f.anchor+Vector3.up*(Mathf.Sin(time*.27f+offset)*.48f);
                Vector3 dir=game.Player.transform.position-f.root.position;dir.y=0;
                f.root.rotation=Quaternion.LookRotation(dir.normalized,Vector3.up);
                float breath=game.Player.ReduceMotion?0:Mathf.Sin(time*.62f+offset)*.028f;
                f.head.localScale=Vector3.one*(1+breath);
                f.head.localRotation=Quaternion.Euler(9+Mathf.Sin(time*.22f+offset)*3,0,0);
                f.eye.localScale=new Vector3(3,Mathf.Lerp(.54f,1.12f,focus),.60f);
                f.iris.localScale=new Vector3(.35f,Mathf.Lerp(.43f,.95f,focus),.33f);
                for(int i=0;i<f.tendrils.Length;i++)
                {
                    float wave=time*.55f+i*.71f+offset;
                    f.tendrils[i].localRotation=f.rest[i]*Quaternion.Euler(Mathf.Sin(wave)*7,Mathf.Cos(wave)*6,Mathf.Cos(wave*.81f)*8);
                }
            }
        }
        public Quaternion SmokePose()
        {
            if(!ready||!game.SmokeMode)return Quaternion.identity;
            Pose();return figures[0].tendrils[0].localRotation;
        }
        public bool VerifySmoke()
        {
            if(!ready||!game.SmokeMode||!game.Playing)return false;Pose();
            foreach(var f in figures){
                if(!f.root.gameObject.activeSelf||f.renderers.Length<12||f.renderers.Length>20||f.root.GetComponentInChildren<Collider>()||f.root.GetComponentInChildren<EnemyBase>()||f.root.GetComponentInChildren<Light>())return false;
                foreach(var renderer in f.renderers){
                    var b=renderer.bounds;float x=Mathf.Max(0,Mathf.Max(b.min.x,-b.max.x)),z=Mathf.Max(0,Mathf.Max(b.min.z,-b.max.z));
                    if(x*x+z*z<=ArenaRules.Radius*ArenaRules.Radius||renderer.shadowCastingMode!=ShadowCastingMode.Off)return false;
                }
            }
            foreach(var f in figures){
                Vector3 where=game.Player.View.WorldToViewportPoint(f.head.position);
                if(where.z>0&&where.x>.05f&&where.x<.95f&&where.y>.05f&&where.y<.95f)return true;
            }
            return false;
        }
    }
}
