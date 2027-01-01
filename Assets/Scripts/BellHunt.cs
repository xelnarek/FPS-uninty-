using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace EmberArena
{
    // One world-space mesh per sigil, one for its floor engraving. No colliders.
    internal sealed class BellGlyph
    {
        readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<Color> colors=new List<Color>();
        readonly List<int> indices=new List<int>();
        static readonly Color Ink=new Color(.9f,.09f,0), Shadow=new Color(.16f,0,0), Edge=new Color(1,.48f,0);
        static Vector3 Rad(float a,float r)=>new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r,0);
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color inner,Color outer){
            int k=vertices.Count;
            vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
            colors.Add(inner);colors.Add(inner);colors.Add(outer);colors.Add(outer);
            indices.Add(k);indices.Add(k+1);indices.Add(k+2);indices.Add(k);indices.Add(k+2);indices.Add(k+3);
        }
        void Arc(int n,float inner,float outer,Color a,Color b,float coverage=1){
            float step=Mathf.PI*2/n;
            for(int i=0;i<n;i++){
                float s=i*step,t=s+step*coverage;
                Quad(Rad(s,inner),Rad(t,inner),Rad(t,outer),Rad(s,outer),a,b);
            }
        }
        void Bar(Vector3 a,Vector3 b,float w){
            Vector3 off=Vector3.Cross(b-a,Vector3.forward).normalized*w;
            Quad(a+off,a-off,b-off,b+off,Edge,Ink);
        }
        void Shard(float a,float baseRadius,float height,float width){
            Vector3 p=Rad(a,baseRadius),side=Rad(a+Mathf.PI*.5f,width);
            Vector3 tip=Rad(a,height);
            Vector3 front=p-Vector3.forward*width*1.6f,back=p+Vector3.forward*width;
            Quad(p-side,front,tip,tip,Shadow,Ink);
            Quad(front,p+side,tip,tip,Edge,Ink);
            Quad(p+side,back,tip,tip,Shadow,Ink);
            Quad(back,p-side,tip,tip,Ink,Edge);
        }
        public Mesh Make(RetroAssets assets,int seal,float strength=1){
            if(seal<0){
                Arc(64,.1f,.88f,Color.clear,Shadow);
                Arc(64,.88f,.92f,Edge,Ink);Arc(64,.92f,1.08f,Shadow,Color.clear);
                Arc(12,.6f,.63f,Ink,Shadow,.81f);Arc(36,.72f,.81f,Ink,Ink,.19f);
                for(int i=0;i<6;i++)Shard(i*Mathf.PI/3,.49f,.85f,.08f);
            }else{
                Arc(48,.78f,.825f,Shadow,Ink);
                Arc(12,.87f,.9f,Edge,Ink,.65f);
                for(int i=0;i<12;i++)Shard(i*Mathf.PI/6,.93f,i%3==0?1.32f:1.04f,.086f);
                if(seal==0){
                    for(int i=0;i<16;i++){
                        float a=i*Mathf.PI/8,b=(i+1)*Mathf.PI/8;
                        Bar(Vector3.Scale(Rad(a,.67f),new Vector3(1,.52f,1)),Vector3.Scale(Rad(b,.67f),new Vector3(1,.52f,1)),.039f);
                    }
                    Shard(Mathf.PI/2,0,.32f,.11f);Shard(-Mathf.PI/2,0,.32f,.11f);
                }else if(seal==1){
                    for(int sign=-1;sign<=1;sign+=2){
                        Vector3 corner=new Vector3(.46f*sign,.31f,0),hip=new Vector3(.36f*sign,-.22f,0);
                        Bar(Vector3.up*.51f,corner,.052f);Bar(corner,hip,.05f);Bar(hip,Vector3.down*.57f,.055f);
                    }
                    Bar(Vector3.up*.28f,Vector3.down*.23f,.055f);Bar(Vector3.left*.21f,Vector3.right*.21f,.055f);
                }else{
                    for(int sign=-1;sign<=1;sign+=2){
                        float a=Mathf.PI/2+.73f*sign;
                        Shard(a,-.32f,.72f,.105f);Bar(Rad(a,-.64f),Rad(a,-.27f),.055f);
                        Vector3 h=Rad(a,-.31f),side=Rad(a+Mathf.PI*.5f,.22f);
                        Bar(h-side,h+side,.045f);
                    }
                }
            }
            var m=assets.Own(new Mesh{name="Bronze intaglio "+seal});
            if(strength<1)for(int i=0;i<colors.Count;i++)colors[i]*=strength;
            m.SetVertices(vertices);m.SetColors(colors);m.SetTriangles(indices,0);m.RecalculateBounds();
            m.UploadMeshData(true);return m;
        }
    }

    public sealed class BellHunt
    {
        public readonly BellRitual Rules=new BellRitual();
        readonly GameLoopManager game;
        readonly Transform[] roots=new Transform[3],crests=new Transform[3],circles=new Transform[3];
        readonly AudioClip[] lines=new AudioClip[8];
        readonly AudioSource voice;
        readonly Queue<int> queue=new Queue<int>(4);
        public const string VoiceKey="emberarena.knell.voice";
        public bool VoiceOn {get;private set;}
        public int CurrentLine {get;private set;}=-1;
        public bool HasArt {get;private set;}
        public bool AuthoredAltars {get;private set;}
        public bool HasVoices=>System.Array.TrueForAll(lines,c=>c&&c.length>1);
        public bool Talking=>voice&&voice.isPlaying;
        public bool Speaking=>CurrentLine>=0;
        public bool VerifyAltarArt(){
            if(!AuthoredAltars)return false;
            for(int i=0;i<3;i++)if(!BlenderRitualArt.Verify(crests[i],i)||!circles[i]||roots[i].GetComponentsInChildren<Collider>(true).Length!=0||roots[i].GetComponentsInChildren<Light>(true).Length!=0)return false;
            return true;
        }
        public Vector3 Position(int seal)=>roots[seal].position;
        public bool Showing(int seal)=>roots[seal].gameObject.activeSelf;
        float speakUntil,firstLine;
        int cadence;
        public BellHunt(GameLoopManager owner){
            game=owner;
            voice=owner.gameObject.AddComponent<AudioSource>();voice.playOnAwake=false;
            voice.priority=8;voice.spatialBlend=0;
            VoiceOn=game.SmokeMode||PlayerPrefs.GetInt(VoiceKey,1)!=0;
            for(int i=0;i<lines.Length;i++)lines[i]=Resources.Load<AudioClip>("Knell"+(i+1));
            var a=owner.Assets;var shader=Resources.Load<Shader>("Knell");
            HasArt=shader&&shader.isSupported;
            AuthoredAltars=BlenderRitualArt.TryMakeSet(a,true,out var authoredMeshes,out var authoredMaterials);
            var ground=new BellGlyph().Make(a,-1,AuthoredAltars ? .61f : 1f);
            for(int i=0;i<3;i++){
                Color c=i==0?new Color(.84f,.32f,1):i==1?new Color(.08f,.88f,1):new Color(1,.28f,.045f);
                var ink=HasArt?a.Own(new Material(shader){color=c}):i==0?a.ProjectileViolet:i==1?a.ProjectileCyan:a.ProjectileEmber;
                roots[i]=new GameObject("Bell seal "+i).transform;roots[i].SetParent(owner.transform,false);
                circles[i]=a.MeshObject(roots[i],"Engraving",ground,ink,Vector3.up*.044f).transform;
                circles[i].localScale=Vector3.one*(BellRitual.Radius/.92f);
                if(AuthoredAltars)crests[i]=BlenderRitualArt.MakeVisual(a,roots[i],authoredMeshes[i],authoredMaterials[i]);
                else{
                    crests[i]=a.MeshObject(roots[i],"Votive seal",new BellGlyph().Make(a,i),ink,Vector3.up*1.45f).transform;
                    crests[i].localScale=Vector3.one*.77f;
                }
                roots[i].gameObject.SetActive(false);
            }
            Reset();
        }
        public void SetVoice(bool active){
            VoiceOn=active;if(!active)voice.Stop();
            if(!game.SmokeMode){PlayerPrefs.SetInt(VoiceKey,active?1:0);PlayerPrefs.Save();}
        }
        public void Stop(){
            voice.Stop();queue.Clear();CurrentLine=-1;
            foreach(var root in roots)root.gameObject.SetActive(false);
        }
        public void Reset(){Stop();Rules.Reset();firstLine=1.1f;cadence=0;speakUntil=0;}
        void Speak(float time){
            if(time>=firstLine){
                firstLine=float.PositiveInfinity;
                if((game.Profile.bellLore&2)==0){queue.Enqueue(0);queue.Enqueue(1);}
            }
            voice.volume=VoiceOn?game.Audio.SfxVolume*.95f:0;
            if(CurrentLine>=0){
                if(time<speakUntil||voice.isPlaying)return;
                CurrentLine=-1;
            }
            if(queue.Count==0||game.Prologue.Narrating)return;
            CurrentLine=queue.Dequeue();
            var clip=lines[CurrentLine];
            speakUntil=time+Mathf.Max(3.1f,clip?clip.length+.15f:4.5f);
            if(VoiceOn&&clip&&!game.SmokeMode&&voice.volume>0){voice.clip=clip;voice.Play();}
        }
        void Place(int seal,Vector3 p){
            p.y=0;p=Vector3.ClampMagnitude(p,game.MovementLimit(20.8f));
            p.y=game.ArenaGround(p.x,p.z);roots[seal].position=p;
            if(AuthoredAltars){var towards=game.Player.transform.position-Position(seal);towards.y=0;if(towards.sqrMagnitude>.0001f)crests[seal].rotation=Quaternion.LookRotation(-towards);}
            roots[seal].gameObject.SetActive(true);
        }
        void Present(Vector3 pos){
            var flat=new Vector3(pos.x,0,pos.z);
            Vector3 dir=flat.sqrMagnitude>100?-flat.normalized:game.Player.transform.forward;
            var tilt=Quaternion.AngleAxis(((game.Random.Seed+cadence++)&1)==0?18:-18,Vector3.up);
            Place(0,flat+tilt*dir*8.6f);
            game.Audio.Play(Sfx.SpawnBass,Position(0),.61f,.69f);
        }
        void Collect(int id,float time){
            if(!Rules.Touch(id,time))return;
            var p=Position(id);
            foreach(var r in roots)r.gameObject.SetActive(false);
            game.Pool.Impact(p+Vector3.up*.6f,id==0?game.Assets.ProjectileViolet:id==1?game.Assets.ProjectileCyan:game.Assets.ProjectileEmber,1.6f);
            game.Pool.Sparks(p+Vector3.up*.7f,9);
            if(id==0){
                var forward=p.sqrMagnitude>100?-p.normalized:game.Player.transform.forward;
                Place(1,p+Quaternion.AngleAxis(-36,Vector3.up)*forward*8.3f);
                Place(2,p+Quaternion.AngleAxis(36,Vector3.up)*forward*8.3f);
                game.Audio.Play(Sfx.AbyssWhisper,p,.61f,.82f,true);
                game.Profile.Remember(Rules.Lore);
                queue.Enqueue(cadence==1?2:5);
            }else{
                game.Rewards.Seal();game.Pool.SoulPulse(p);
                if(id==1){game.Vitality.Heal(25);game.Sanity.Shelter();game.Relics.Activate(RelicKind.Veil);}
                int prior=game.Profile.bellLore;
                game.Profile.Remember(Rules.Lore);
                queue.Enqueue(id==1?3:4);
                if((prior&16)==0&&(game.Profile.bellLore&16)!=0){queue.Enqueue(6);queue.Enqueue(7);}
                game.Audio.Play(Sfx.GemChime,p,.76f,id==1?1.28f:.63f,true);
            }
        }
        public void Tick(float time){
            if(!game.Playing)return;
            var pos=game.Player.transform.position;
            var prior=Rules.State;
            Rules.Advance(time);
            if(prior!=Rules.State){
                if(Rules.State==TollState.Calling)Present(pos);
                if(!Rules.Active)foreach(var r in roots)r.gameObject.SetActive(false);
            }
            if(Rules.Active){
                Vector3 travel=game.Player.FrameDisplacement;
                for(int i=0;i<3;i++){
                    if(!Showing(i))continue;
                    var gap=pos-travel-Position(i);
                    if(pos.y<2.6f&&BellRitual.Crossed(gap.x,gap.z,travel.x,travel.z)){
                        Collect(i,time);break;
                    }
                }
                float t=game.Player.ReduceMotion?0:time;
                for(int i=0;i<3;i++){
                    if(!Showing(i))continue;
                    circles[i].localRotation=Quaternion.Euler(90,t*(i==1?21:-21),0);
                    if(!AuthoredAltars){
                        var to=game.Player.View.transform.position-Position(i);to.y=0;
                        if(to.sqrMagnitude>.0001f)crests[i].rotation=Quaternion.LookRotation(-to);
                        crests[i].localPosition=Vector3.up*(1.38f+.11f*Mathf.Sin(t*2.6f));
                    }
                }
            }
            if(Rules.Shots>0)game.Pool.HuntPair(game.Player.View.transform.position,game.Player.transform.right,Rules,time);
            Speak(time);
        }
    }
}
