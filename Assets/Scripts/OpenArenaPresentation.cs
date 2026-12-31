using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

namespace EmberArena
{
    // Minimal 360-degree arena presentation. It swaps only visuals; floor and
    // guard ring keep their original collider, radius, heading and behavior.
    public sealed class OpenArenaPresentation : MonoBehaviour
    {
        GameLoopManager game;
        GameObject cathedral,dressing,openMarks,openRuins,sunkenCity,sunkenPillars,sunkenGates;
        Renderer floor,rim;
        Material originalFloor,originalRim,openStone,sunkenStone;
        readonly List<GameObject> beacons=new List<GameObject>(4);
        int appliedMode=-1;
        int preferredMode,expeditionStyle=-1;public int Mode=>expeditionStyle>=0?expeditionStyle:preferredMode;
        public bool OpenActive {get;private set;} public bool SunkenActive {get;private set;}
        public bool HasBasaltPbr {get;private set;}
        public string Name=>Mode==2?"ZATOPIONE MIASTO":Mode==1?"OTCHŁAŃ":"KATEDRA";
        public void Setup(GameLoopManager owner,RetroAssets assets)
        {
            game=owner;
            cathedral=transform.Find("Cathedral of the Empty Sky")?.gameObject;
            dressing=transform.Find("Cathedral field dressing")?.gameObject;
            floor=game.Arena.GetComponent<Renderer>();originalFloor=floor.sharedMaterial;
            var cliff=transform.Find("Stone platform cliff edge");if(cliff){rim=cliff.GetComponent<Renderer>();if(rim)originalRim=rim.sharedMaterial;}
            foreach(Transform node in transform)if(node.name=="Arena beacon")beacons.Add(node.gameObject);
            var basalt=Resources.Load<Material>("OpenBasaltAnchor");
            HasBasaltPbr=ArenaMaterialPipeline.MatchesLit(basalt)&&basalt.mainTexture&&basalt.GetTexture("_BumpMap")&&basalt.GetTexture("_MetallicGlossMap");
            openStone=assets.Own(new Material(HasBasaltPbr?basalt:originalFloor){name="Open abyss dark slate"});
            // Keep the dark authored basalt while letting nearby combat lights
            // pick out its normal-map relief on the higher quality presets.
            openStone.color=HasBasaltPbr?new Color(.86f,.86f,.86f,1f):new Color(.30f,.285f,.275f,1f);
            openStone.SetColor("_EmissionColor",Color.black);
            openStone.DisableKeyword("_EMISSION");
            openStone.SetFloat("_Metallic",0f);
            ArenaMaterialPipeline.DisableEnvironmentReflections(openStone);
                        sunkenStone=assets.Own(new Material(openStone){name="Flooded city sea-slate"});
            sunkenStone.color=new Color(.95f,1,.97f,1);sunkenStone.EnableKeyword("_EMISSION");sunkenStone.SetColor("_EmissionColor",new Color(.025f,.054f,.049f));
            SetSurfaceQuality(game.Renderer.Quality,Application.isMobilePlatform);
            sunkenCity=new GameObject("Sunken city skyline");sunkenCity.transform.SetParent(transform,false);
            openMarks=new GameObject("Open abyss flat markings");openMarks.transform.SetParent(transform,false);
            var dim=assets.Surface(new Color(.10f,.095f,.09f),new Color(.008f,.007f,.006f));
            var edge=assets.Surface(new Color(.45f,.29f,.17f),new Color(.24f,.11f,.039f));
            MakeRibbons(assets,openMarks.transform,"Dim equal-distance rings",dim,new[]{8f,15f},.035f);
            MakeRibbons(assets,openMarks.transform,"Dim physical cliff edge",dim,new[]{23.55f},.045f);
            MakeRibbons(assets,openMarks.transform,"Continuous playable edge",edge,new[]{MobileAssistRules.SafeRadius},.065f);
            // Reuse the authored, already-batched Blender columns as distant
            // ruined silhouettes. One renderer, no collision or added lights.
            var authored=cathedral?cathedral.transform.Find("Blender Riven Cathedral columns"):null;
            if(authored){
                var source=authored.GetComponent<MeshFilter>();var sourceRenderer=authored.GetComponent<MeshRenderer>();
                if(source&&source.sharedMesh&&sourceRenderer&&sourceRenderer.sharedMaterial){
                    openRuins=new GameObject("Abyss ruined skyline",typeof(MeshFilter),typeof(MeshRenderer));openRuins.transform.SetParent(transform,false);
                    openRuins.transform.localRotation=Quaternion.Euler(0,15,0);openRuins.GetComponent<MeshFilter>().sharedMesh=source.sharedMesh;
                    var material=assets.Own(new Material(sourceRenderer.sharedMaterial){name="Abyss weathered ruins"});
                    material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",new Color(.045f,.021f,.012f));
                    var renderer=openRuins.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
                    // Re-use the original Blender mesh and texture atlas instead of duplicating it.
                    sunkenPillars=assets.MeshObject(sunkenCity.transform,"Flooded Blender pillars",source.sharedMesh,assets.Own(new Material(sourceRenderer.sharedMaterial){name="Drowned teal masonry"}),new Vector3(0,-1.7f,0));
                    sunkenPillars.transform.localScale=new Vector3(1,.70f,1);sunkenPillars.transform.localRotation=Quaternion.Euler(0,7.5f,0);
                    var pillarRenderer=sunkenPillars.GetComponent<MeshRenderer>();pillarRenderer.sharedMaterial.color=new Color(.30f,.58f,.56f);pillarRenderer.sharedMaterial.EnableKeyword("_EMISSION");pillarRenderer.sharedMaterial.SetColor("_EmissionColor",new Color(.018f,.12f,.10f));pillarRenderer.shadowCastingMode=ShadowCastingMode.Off;pillarRenderer.receiveShadows=false;
                }
            }
            sunkenGates=BuildSunkenGates(sunkenCity.transform,assets,openStone);var tideLine=assets.Surface(new Color(.07f,.25f,.22f),new Color(.013f,.064f,.057f));MakeRibbons(assets,sunkenCity.transform,"Submerged ripple rings",tideLine,new[]{5.8f,11.8f,17.8f},.047f);preferredMode=game.SmokeMode?0:OpenArenaRules.Mode(PlayerPrefs.GetInt("emberarena.arenaStyle",1));
            Refresh();
        }
        static void MakeRibbons(RetroAssets assets,Transform parent,string name,Material material,float[] radii,float halfWidth)
        {
            const int segments=128;var vertices=new Vector3[radii.Length*segments*2];var normals=new Vector3[vertices.Length];
            var uv=new Vector2[vertices.Length];var indices=new int[radii.Length*segments*6];
            for(int ring=0;ring<radii.Length;ring++){
                if(!OpenArenaRules.MarkInside(radii[ring],halfWidth))continue;
                int offset=ring*segments*2;
                for(int i=0;i<segments;i++){
                    float a=i*Mathf.PI*2/segments;var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    int j=offset+i*2,k=ring*segments*6+i*6,n=offset+((i+1)%segments)*2;
                    vertices[j]=radial*(radii[ring]-halfWidth)+Vector3.up*.039f;
                    vertices[j+1]=radial*(radii[ring]+halfWidth)+Vector3.up*.039f;
                    normals[j]=normals[j+1]=Vector3.up;uv[j]=new Vector2(0,i/(float)segments);uv[j+1]=new Vector2(1,i/(float)segments);
                    indices[k]=j;indices[k+1]=n;indices[k+2]=j+1;indices[k+3]=j+1;indices[k+4]=n;indices[k+5]=n+1;
                }
            }
            var mesh=assets.Own(new Mesh{name=name});mesh.vertices=vertices;mesh.normals=normals;mesh.uv=uv;mesh.triangles=indices;mesh.RecalculateBounds();
            var piece=assets.MeshObject(parent,name,mesh,material,Vector3.zero);var renderer=piece.GetComponent<Renderer>();renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        }
        // Closed, fractured waterfront arches and uneven towers in one static batch.
        // Authored positions never enter the playable disk; no physics or lights.
        static GameObject BuildSunkenGates(Transform parent,RetroAssets assets,Material stone){
            var verts=new List<Vector3>(4096);var uv=new List<Vector2>(4096);var indices=new List<int>(6144);
            void Prism(Vector3[] p){
                var center=Vector3.zero;foreach(var v in p)center+=v;center/=8;
                int[][] faces={new[]{0,1,2,3},new[]{4,7,6,5},new[]{0,4,5,1},new[]{1,5,6,2},new[]{2,6,7,3},new[]{3,7,4,0}};
                foreach(var face in faces){
                    int j=verts.Count;var a=p[face[0]];var b=p[face[1]];var c=p[face[2]];var d=p[face[3]];
                    if(Vector3.Dot(Vector3.Cross(b-a,c-a),(a+b+c+d)*.25f-center)<0){var swap=b;b=d;d=swap;}
                    verts.Add(a);verts.Add(b);verts.Add(c);verts.Add(d);
                    uv.Add(Vector2.zero);uv.Add(Vector2.right);uv.Add(Vector2.one);uv.Add(Vector2.up);
                    indices.Add(j);indices.Add(j+1);indices.Add(j+2);indices.Add(j);indices.Add(j+2);indices.Add(j+3);
                }
            }
            for(int i=0;i<8;i++){
                float angle=(i+.5f)*Mathf.PI*2/8,ring=31.5f+(i%2)*2.1f;
                Vector3 radial=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle)),tangent=Vector3.Cross(Vector3.up,radial);
                Vector3 W(float x,float y,float depth)=>radial*(ring+depth)+tangent*x+Vector3.up*y;
                void Block(float x,float y,float width,float height,float depth,float front,float depthOffset=0){
                    float l=x-width*.5f,r=x+width*.5f,b=y-height*.5f,t=y+height*.5f,lo=depthOffset-depth*.5f,hi=depthOffset+depth*.5f;
                    Prism(new[]{W(l,b,lo),W(r,b,lo),W(r,t,lo),W(l,t,lo),W(l,b,hi),W(r,b,hi),W(r,t,hi),W(l,t,hi)});
                }
                foreach(float sign in new[]{-1f,1f}){
                    Block(sign*3.1f,-.2f,1.9f,2.4f,2.6f,0);
                    Block(sign*3.1f,1.9f,1.18f,4.0f,1.75f,0);
                    Block(sign*3.1f,3.8f,1.65f,.50f,2.05f,0);
                    Block(sign*3.1f,4.12f,1.35f,.22f,1.8f,0);
                    // Stacked lintels and chipped crenellations give each gate a distinct height.
                    if((i+(sign>0?1:0))%3!=0)Block(sign*5.15f,1.1f,1.38f,4.9f+(i%3)*1.1f,1.45f,0,1.7f);
                }
                for(int k=0;k<11;k++){
                    if((i%3==0&&(k==4||k==5))||(i%3==1&&k==7))continue;
                    float a=k*Mathf.PI/11+.012f,b=(k+1)*Mathf.PI/11-.012f;
                    Vector3 Arc(float theta,float radius,float depth)=>W(Mathf.Cos(theta)*radius,3.86f+Mathf.Sin(theta)*radius,depth);
                    Prism(new[]{Arc(a,2.66f,-.73f),Arc(b,2.66f,-.73f),Arc(b,3.45f,-.73f),Arc(a,3.45f,-.73f),Arc(a,2.66f,.73f),Arc(b,2.66f,.73f),Arc(b,3.45f,.73f),Arc(a,3.45f,.73f)});
                }
            }
            var mesh=assets.Own(new Mesh{name="Eight fractured gates of the drowned city"});mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            var mat=assets.Surface(new Color(.48f,.74f,.68f),new Color(.035f,.24f,.20f));mat.name="Drowned carved basalt arches";mat.mainTexture=stone.mainTexture;if(stone.GetTexture("_BumpMap")){mat.SetTexture("_BumpMap",stone.GetTexture("_BumpMap"));mat.EnableKeyword("_NORMALMAP");mat.SetFloat("_BumpScale",.8f);}ArenaMaterialPipeline.SetSmoothness(mat,.24f);
            var gates=assets.MeshObject(parent,"Drowned waterfront arch batch",mesh,mat,Vector3.zero);
            gates.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;gates.GetComponent<MeshRenderer>().receiveShadows=false;
            return gates;
        }
        public void SetMode(int mode){preferredMode=OpenArenaRules.Mode(mode);if(!game.SmokeMode){PlayerPrefs.SetInt("emberarena.arenaStyle",preferredMode);PlayerPrefs.Save();}Refresh();}
        public void SetExpeditionStyle(int mode){expeditionStyle=mode<0?-1:OpenArenaRules.Mode(mode);Refresh();}
        public void SetSurfaceQuality(int quality,bool mobile){
            if(!openStone)return;
            bool specular=quality>=2;
            ArenaMaterialPipeline.SetSmoothness(openStone,OpenAtmosphereRules.BasaltSmoothness(quality,mobile));
            if(openStone.HasProperty("_SpecularHighlights"))openStone.SetFloat("_SpecularHighlights",specular?1f:0f);
            if(specular)openStone.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");else openStone.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            if(sunkenStone){ArenaMaterialPipeline.SetSmoothness(sunkenStone,specular?.32f:.12f);if(sunkenStone.HasProperty("_SpecularHighlights"))sunkenStone.SetFloat("_SpecularHighlights",specular?1:0);}
        }
        public void Refresh(){
            bool desired=OpenArenaRules.OpenDuringRun(Mode,game.MainMenu,game.Prologue&&game.Prologue.Active);
            int visual=desired?Mode:0;if(appliedMode==visual)return;appliedMode=visual;OpenActive=desired;SunkenActive=visual==2;
            if(cathedral)cathedral.SetActive(!desired);if(dressing)dressing.SetActive(!desired);if(openMarks)openMarks.SetActive(desired);if(openRuins)openRuins.SetActive(desired&&!SunkenActive);if(sunkenCity)sunkenCity.SetActive(SunkenActive);
            if(floor)floor.sharedMaterial=SunkenActive?sunkenStone:desired?openStone:originalFloor;if(rim)rim.sharedMaterial=SunkenActive?sunkenStone:desired?openStone:originalRim;
            foreach(var beacon in beacons)if(beacon)beacon.SetActive(!desired);
            if(game.Renderer)game.Renderer.RefreshPresentation();
        }
        public bool VerifySmokeSunken(){
            if(!game.SmokeMode||!SunkenActive||!OpenActive||!sunkenCity||!sunkenPillars||!sunkenGates||!sunkenCity.activeSelf||openRuins.activeSelf||cathedral.activeSelf||dressing.activeSelf||floor.sharedMaterial!=sunkenStone)return false;
            if(sunkenCity.GetComponentsInChildren<Collider>(true).Length!=0||sunkenCity.GetComponentsInChildren<Light>(true).Length!=0||sunkenCity.GetComponentsInChildren<MeshRenderer>(true).Length!=3)return false;
            var mesh=sunkenGates.GetComponent<MeshFilter>().sharedMesh;if(!mesh||mesh.vertexCount<1000||mesh.vertexCount>7000||!sunkenGates.GetComponent<MeshRenderer>().sharedMaterial.mainTexture)return false;
            foreach(var v in mesh.vertices)if(v.x*v.x+v.z*v.z<(ArenaRules.Radius+1)*(ArenaRules.Radius+1))return false;
            return floor.GetComponent<MeshCollider>().sharedMesh==game.Assets.Platform&&RenderSettings.fogColor.g>RenderSettings.fogColor.r&&RenderSettings.fogColor.b>RenderSettings.fogColor.r;
        }
        public bool VerifySmoke(bool expected){
            if(!game.SmokeMode||SunkenActive||(sunkenCity&&sunkenCity.activeSelf)||OpenActive!=expected||!cathedral||!dressing||!openMarks||!floor||openMarks.activeSelf!=expected||cathedral.activeSelf==expected||dressing.activeSelf==expected)return false;
            if(floor.sharedMaterial!=(expected?openStone:originalFloor)||!floor.GetComponent<MeshCollider>()||floor.GetComponent<MeshCollider>().sharedMesh!=game.Assets.Platform)return false;
            if(openMarks.GetComponentsInChildren<Collider>(true).Length!=0||openMarks.GetComponentsInChildren<Light>(true).Length!=0)return false;
            if(!openRuins||openRuins.activeSelf!=expected||openRuins.GetComponentsInChildren<Collider>(true).Length!=0||openRuins.GetComponentsInChildren<Light>(true).Length!=0||openRuins.GetComponentsInChildren<MeshRenderer>(true).Length!=1)return false;
            foreach(var filter in openMarks.GetComponentsInChildren<MeshFilter>(true))foreach(var v in filter.sharedMesh.vertices)if(v.x*v.x+v.z*v.z>=ArenaRules.Radius*ArenaRules.Radius)return false;
            foreach(var beacon in beacons)if(beacon.activeSelf==expected)return false;
            if(expected&&(openStone.GetColor("_EmissionColor")!=Color.black||Mathf.Abs(ArenaMaterialPipeline.GetSmoothness(openStone)-OpenAtmosphereRules.BasaltSmoothness(game.Renderer.Quality,Application.isMobilePlatform))>.01f||openStone.color.maxColorComponent>(HasBasaltPbr?.87f:.31f)))return false;
            return game.Renderer.VerifySmokeOpenAtmosphere(expected);
        }
    }
}
