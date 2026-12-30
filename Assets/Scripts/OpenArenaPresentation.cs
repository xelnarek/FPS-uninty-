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
        GameObject cathedral,dressing,openMarks,openRuins;
        Renderer floor,rim;
        Material originalFloor,originalRim,openStone;
        readonly List<GameObject> beacons=new List<GameObject>(4);
        bool applied;
        public int Mode {get;private set;}
        public bool OpenActive {get;private set;}
        public bool HasBasaltPbr {get;private set;}
        public string Name=>Mode==1?"OTCHŁAŃ":"KATEDRA";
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
            SetSurfaceQuality(game.Renderer.Quality,Application.isMobilePlatform);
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
                }
            }
            Mode=game.SmokeMode?0:OpenArenaRules.Mode(PlayerPrefs.GetInt("emberarena.arenaStyle",1));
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
        public void SetMode(int mode){Mode=OpenArenaRules.Mode(mode);if(!game.SmokeMode){PlayerPrefs.SetInt("emberarena.arenaStyle",Mode);PlayerPrefs.Save();}Refresh();}
        public void SetSurfaceQuality(int quality,bool mobile){
            if(!openStone)return;
            bool specular=quality>=2;
            ArenaMaterialPipeline.SetSmoothness(openStone,OpenAtmosphereRules.BasaltSmoothness(quality,mobile));
            if(openStone.HasProperty("_SpecularHighlights"))openStone.SetFloat("_SpecularHighlights",specular?1f:0f);
            if(specular)openStone.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");else openStone.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        }
        public void Refresh(){
            bool desired=OpenArenaRules.OpenDuringRun(Mode,game.MainMenu,game.Prologue&&game.Prologue.Active);
            if(applied&&OpenActive==desired)return;applied=true;OpenActive=desired;
            if(cathedral)cathedral.SetActive(!desired);if(dressing)dressing.SetActive(!desired);if(openMarks)openMarks.SetActive(desired);if(openRuins)openRuins.SetActive(desired);
            if(floor)floor.sharedMaterial=desired?openStone:originalFloor;if(rim)rim.sharedMaterial=desired?openStone:originalRim;
            foreach(var beacon in beacons)if(beacon)beacon.SetActive(!desired);
            if(game.Renderer)game.Renderer.RefreshPresentation();
        }
        public bool VerifySmoke(bool expected){
            if(!game.SmokeMode||OpenActive!=expected||!cathedral||!dressing||!openMarks||!floor||openMarks.activeSelf!=expected||cathedral.activeSelf==expected||dressing.activeSelf==expected)return false;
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
