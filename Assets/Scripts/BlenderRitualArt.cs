using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
namespace EmberArena
{
    // Shared, authored render-only models. Construct once at game setup; no gameplay pickups,
    // hit volume or quality-budget mutations, and no new lights or colliders.
    public static class BlenderRitualArt
    {
        const string Resource="BlenderRitual/";
        static readonly string[] Names={"BellEye","BellShelter","BellHunt","RelicVeil","RelicHaste","RelicGravity"};
        static readonly Color[] Colors={new Color(.72f,.32f,.92f),new Color(.20f,.75f,.82f),new Color(.95f,.34f,.13f),new Color(.24f,.83f,.57f),new Color(.95f,.50f,.14f),new Color(.62f,.35f,.86f)};
        static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        static bool Finite(Vector3 v)=>Finite(v.x)&&Finite(v.y)&&Finite(v.z);
        static Mesh Decode(int id)
        {
            var asset=Resources.Load<TextAsset>(Resource+Names[id]);if(!asset)return null;
            var data=asset.bytes;if(data==null||data.Length<12)return null;
            try{
                using(var stream=new MemoryStream(data,false))using(var reader=new BinaryReader(stream)){
                    if(reader.ReadUInt32()!=0x31594C52u)return null; // RLY1
                    int count=reader.ReadInt32(),nIndices=reader.ReadInt32();
                    if(count<100||count>3000||nIndices<300||nIndices>7500||nIndices%3!=0||12L+32L*count+2L*nIndices!=data.Length)return null;
                    var vertices=new Vector3[count];var normals=new Vector3[count];var uv=new Vector2[count];var indices=new int[nIndices];
                    for(int i=0;i<count;i++){
                        var p=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());var n=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());var t=new Vector2(reader.ReadSingle(),reader.ReadSingle());
                        if(!Finite(p)||!Finite(n)||!Finite(t.x)||!Finite(t.y)||Mathf.Abs(p.x)>.75f||Mathf.Abs(p.z)>.75f||p.y<(id<3?-.01f:-.55f)||p.y>(id<3?1.85f:.6f)||n.sqrMagnitude<.96f||n.sqrMagnitude>1.04f||t.x<0||t.x>1||t.y<0||t.y>1)return null;
                        vertices[i]=p;normals[i]=n;uv[i]=t;
                    }
                    for(int i=0;i<nIndices;i++){indices[i]=reader.ReadUInt16();if(indices[i]>=count)return null;}
                    for(int i=0;i<nIndices;i+=3){int a=indices[i],b=indices[i+1],c=indices[i+2];var cross=Vector3.Cross(vertices[b]-vertices[a],vertices[c]-vertices[a]);if(cross.sqrMagnitude<=1e-16f||Vector3.Dot(cross,normals[a]+normals[b]+normals[c])<=0)return null;}
                    var mesh=new Mesh{name="Blender reliquary: "+Names[id]};mesh.vertices=vertices;mesh.normals=normals;mesh.uv=uv;mesh.triangles=indices;mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;
                }
            }catch(EndOfStreamException){return null;}catch(IOException){return null;}
        }
        public static bool TryMakeSet(RetroAssets assets,bool totem,out Mesh[] meshes,out Material[] materials)
        {
            meshes=null;materials=null;
            var albedo=Resources.Load<Texture2D>(Resource+"ReliquaryAlbedo");var normal=Resources.Load<Texture2D>(Resource+"ReliquaryNormal");var inlay=Resources.Load<Texture2D>(Resource+"ReliquaryEmission");
            if(!albedo||albedo.width!=512||!normal||normal.width!=256||!inlay||inlay.width!=512)return false;
            var result=new Mesh[3];var surfaces=new Material[3];int start=totem?0:3;
            for(int i=0;i<3;i++){
                var mesh=Decode(start+i);if(!mesh){foreach(var m in result)if(m)UnityEngine.Object.Destroy(m);return false;}result[i]=mesh;
            }
            for(int i=0;i<3;i++){
                assets.Own(result[i]);var mat=assets.Surface(new Color(.82f,.83f,.85f),Colors[start+i]*.91f);mat.name="Weathered reliquary "+Names[start+i];mat.mainTexture=albedo;
                mat.SetFloat("_Metallic",.16f);ArenaMaterialPipeline.SetSmoothness(mat,.32f);mat.EnableKeyword("_NORMALMAP");mat.SetTexture("_BumpMap",normal);mat.SetFloat("_BumpScale",.65f);
                mat.SetTexture("_EmissionMap",inlay);mat.EnableKeyword("_EMISSION");surfaces[i]=mat;
            }
            meshes=result;materials=surfaces;return true;
        }
        public static Transform MakeVisual(RetroAssets assets,Transform parent,Mesh mesh,Material mat)
        {
            var visual=assets.MeshObject(parent,mesh.name,mesh,mat,Vector3.zero);var renderer=visual.GetComponent<MeshRenderer>();renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;return visual.transform;
        }
        // Call from actual native QA after initialization, in both cathedral and open arena. Shared
        // geometry/atlas remains identical on low/high; no visual nodes allocated by Place or Tick.
        public static bool Verify(Transform visual,int id)
        {
            if(!visual||id<0||id>=Names.Length)return false;
            var f=visual.GetComponent<MeshFilter>();var r=visual.GetComponent<MeshRenderer>();
            if(!f||!f.sharedMesh||!r||!r.sharedMaterial||f.sharedMesh.name!="Blender reliquary: "+Names[id])return false;
            var mesh=f.sharedMesh;var mat=r.sharedMaterial;var normal=mat.GetTexture("_BumpMap");var emission=mat.GetTexture("_EmissionMap");
            return mesh.vertexCount>=100&&mesh.vertexCount<=3000&&mesh.subMeshCount==1&&mesh.GetIndexCount(0)<=7500&&mesh.bounds.extents.x<.75f&&mesh.bounds.extents.z<.75f&&
                mat.mainTexture&&mat.mainTexture.width==512&&normal&&normal.width==256&&emission&&emission.width==512&&mat.IsKeywordEnabled("_NORMALMAP")&&mat.IsKeywordEnabled("_EMISSION")&&
                r.shadowCastingMode==ShadowCastingMode.Off&&visual.GetComponentsInChildren<Collider>(true).Length==0&&visual.GetComponentsInChildren<Light>(true).Length==0;
        }
    }
}
