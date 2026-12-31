using System.IO;
using UnityEngine;

namespace EmberArena
{
    // Bounded original Blender UEM1 geometry. Only viewmodel rendering data,
    // never a projectile mesh, collision body or aim transform.
    public static class BlenderFocusArt
    {
        public static Mesh Load(string resource,int budget){
            var asset=Resources.Load<TextAsset>("BlenderFocus/"+resource);
            if(!asset)return null;
            byte[] data=asset.bytes;if(data==null||data.Length<12)return null;
            using(var stream=new MemoryStream(data,false))
            using(var input=new BinaryReader(stream)){
                if(input.ReadUInt32()!=0x314D4555u)return null;
                uint vertexCount=input.ReadUInt32(),indexCount=input.ReadUInt32();
                if(vertexCount<3||vertexCount>budget||indexCount<3||indexCount%3!=0||indexCount>budget*12||
                   12L+16L*vertexCount+2L*indexCount!=data.Length)return null;
                int count=(int)vertexCount,indices=(int)indexCount;
                var positions=new Vector3[count];var normals=new Vector3[count];var uv=new Vector2[count];var triangles=new int[indices];
                for(int i=0;i<count;i++){
                    var p=new Vector3(input.ReadInt16(),input.ReadInt16(),input.ReadInt16())*.0001f;
                    if(Mathf.Abs(p.x)>1.5f||Mathf.Abs(p.y)>(resource.StartsWith("Orb",System.StringComparison.Ordinal)?.81f:.4f)||Mathf.Abs(p.z)>2.2f)return null;
                    var n=new Vector3(input.ReadInt16(),input.ReadInt16(),input.ReadInt16())/32767f;
                    if(n.sqrMagnitude<.96f||n.sqrMagnitude>1.04f)return null;
                    positions[i]=p;normals[i]=n.normalized;
                    uv[i]=new Vector2(input.ReadUInt16(),input.ReadUInt16())/65535f;
                }
                for(int i=0;i<indices;i++){int index=input.ReadUInt16();if(index>=count)return null;triangles[i]=index;}
                var mesh=new Mesh{name="Blender Focus: "+resource};mesh.vertices=positions;
                mesh.normals=normals;mesh.uv=uv;mesh.triangles=triangles;mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;
            }
        }
        public static Material CreateMaterial(RetroAssets a){
            var color=Resources.Load<Texture2D>("BlenderFocus/FocusAlbedo");
            var normal=Resources.Load<Texture2D>("BlenderFocus/FocusNormal");
            var ao=Resources.Load<Texture2D>("BlenderFocus/FocusAO");
            if(!color||!normal||!ao)return null;
            var mat=a.Surface(Color.white,new Color(.022f,.012f,.008f));mat.mainTexture=color;
            if(mat.HasProperty("_Metallic"))mat.SetFloat("_Metallic",.64f);
            ArenaMaterialPipeline.SetSmoothness(mat,.36f);
            if(mat.HasProperty("_BumpMap")){
                mat.SetTexture("_BumpMap",normal);mat.EnableKeyword("_NORMALMAP");
                if(mat.HasProperty("_BumpScale"))mat.SetFloat("_BumpScale",.65f);
            }
            if(mat.HasProperty("_OcclusionMap")){
                mat.SetTexture("_OcclusionMap",ao);mat.EnableKeyword("_OCCLUSIONMAP");
                if(mat.HasProperty("_OcclusionStrength"))mat.SetFloat("_OcclusionStrength",.78f);
            }
            return mat;
        }
    }
}