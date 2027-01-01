using UnityEngine;

namespace EmberArena
{
    // One immutable, shared authored mesh per fantasy form and quality choice.
    // These are strictly visual: no colliders, damage, movement or target logic.
    public sealed class ProjectileVisualLibrary
    {
        readonly Mesh[] high=new Mesh[5],mobile=new Mesh[5],fallback=new Mesh[5];
        readonly Material[] head=new Material[5];
        readonly Material core;
        readonly Mesh highTrail,mobileTrail;
        public ProjectileVisualLibrary(RetroAssets style){
            core=style.ProjectileCore;highTrail=style.Helix;
            string[] names={"Daggers","Lance","Scythe","EmberStar","StormOrb"};
            Vector3[] limits={new Vector3(.076f,.331f,.076f),new Vector3(.076f,.331f,.076f),new Vector3(.251f,.20f,.04f),new Vector3(1.001f,1.001f,.20f),new Vector3(.18f,.18f,.18f)};
            Color[] palette={new Color(.98f,.30f,.065f),new Color(.27f,.76f,.99f),new Color(.18f,.83f,.52f),new Color(1f,.68f,.13f),new Color(.68f,.36f,.97f)};
            fallback[0]=fallback[1]=style.Dagger;fallback[2]=style.Crescent;fallback[3]=style.ImpactStar;fallback[4]=style.Gem;
            for(int i=0;i<5;i++){
                string root="BlenderProjectiles/"+names[i];
                var h=BlenderEnemyArt.LoadResource(root+"High",1200,limits[i]);
                var l=BlenderEnemyArt.LoadResource(root+"Mobile",480,limits[i]);
                if(h)high[i]=style.Own(h);if(l)mobile[i]=style.Own(l);
                var color=palette[i];head[i]=style.Surface(color*.62f,color*.72f);
                head[i].name=names[i]+" • faceted spell";
                if(head[i].HasProperty("_Metallic"))head[i].SetFloat("_Metallic",.24f+i*.035f);
                ArenaMaterialPipeline.SetSmoothness(head[i],.52f);
            }
            mobileTrail=style.Own(BuildRibbon());
        }
        static int Index(FocusMode mode)=>Mathf.Clamp((int)mode,0,4);
        public Mesh Model(FocusMode mode,bool reduced){
            int i=Index(mode);return reduced?(mobile[i]?mobile[i]:fallback[i]):(high[i]?high[i]:mobile[i]?mobile[i]:fallback[i]);
        }
        public Material Head(FocusMode mode,bool reduced)=>Model(mode,reduced)==fallback[Index(mode)]?core:head[Index(mode)];
        public Mesh Trail(bool reduced)=>reduced?mobileTrail:highTrail;
        public bool Verified {
            get {
                for(int i=0;i<5;i++){
                    if(!high[i]||!mobile[i]||high[i]==mobile[i]||mobile[i].vertexCount>high[i].vertexCount||
                       mobile[i].GetIndexCount(0)/3>120||high[i].GetIndexCount(0)/3>300)return false;
                    for(int j=0;j<i;j++)if(high[i]==high[j]||mobile[i]==mobile[j])return false;
                }
                return mobileTrail&&mobileTrail.GetIndexCount(0)/3<=8;
            }
        }
        // Two crossed, tapered, double-sided ribbons replace the twisted wake
        // on phones/low presets, with the same normalized .66 m length.
        static Mesh BuildRibbon(){
            var v=new[]{new Vector3(-.106f,.33f,0),new Vector3(.106f,.33f,0),new Vector3(.01f,-.33f,0),new Vector3(-.01f,-.33f,0),
                new Vector3(0,.33f,-.106f),new Vector3(0,.33f,.106f),new Vector3(0,-.33f,.01f),new Vector3(0,-.33f,-.01f)};
            var tri=new[]{0,1,2,0,2,3,2,1,0,3,2,0,4,5,6,4,6,7,6,5,4,7,6,4};
            var mesh=new Mesh{name="Mobile spell ribbon",vertices=v,triangles=tri};
            mesh.RecalculateBounds();return mesh;
        }
    }
}
