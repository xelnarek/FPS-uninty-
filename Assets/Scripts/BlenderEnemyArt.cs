using System;
using System.IO;
using UnityEngine;

namespace EmberArena
{
    // One bounded, shared mesh per Blender export. The source files and
    // reproducible exporter live in Art/Blender; existing hand-coded shells
    // remain the graceful fallback. Never creates colliders or gameplay data.
    public static class BlenderEnemyArt
    {
        public static Mesh Load(string resource,int budget,Vector3 limit)=>LoadResource("BlenderEnemies/"+resource,budget,limit);
        public static Mesh LoadResource(string resourcePath,int budget,Vector3 limit)
        {
            var asset=Resources.Load<TextAsset>(resourcePath);
            if(!asset)return null;
            byte[] data=asset.bytes;
            if(data==null||data.Length<12)return null;
            using(var stream=new MemoryStream(data,false))
            using(var input=new BinaryReader(stream))
            {
                if(input.ReadUInt32()!=0x314D4555u)return null; // UEM1
                uint vertexCount=input.ReadUInt32(),indexCount=input.ReadUInt32();
                if(vertexCount<3||vertexCount>budget||indexCount<3||
                   indexCount%3!=0||indexCount>budget*12||
                   12L+16L*vertexCount+2L*indexCount!=data.Length)return null;
                int count=(int)vertexCount,indices=(int)indexCount;
                var positions=new Vector3[count];var normals=new Vector3[count];var uv=new Vector2[count];
                var triangles=new int[indices];
                for(int i=0;i<count;i++){
                    var p=new Vector3(input.ReadInt16(),input.ReadInt16(),input.ReadInt16())*.0001f;
                    if(Mathf.Abs(p.x)>limit.x+.001f||Mathf.Abs(p.y)>limit.y+.001f||Mathf.Abs(p.z)>limit.z+.001f)return null;
                    var n=new Vector3(input.ReadInt16(),input.ReadInt16(),input.ReadInt16())/32767f;
                    if(n.sqrMagnitude<.96f||n.sqrMagnitude>1.04f)return null;
                    positions[i]=p;normals[i]=n.normalized;
                    uv[i]=new Vector2(input.ReadUInt16(),input.ReadUInt16())/65535f;
                }
                for(int i=0;i<indices;i++){int index=input.ReadUInt16();if(index>=count)return null;triangles[i]=index;}
                var mesh=new Mesh{name="Blender: "+resourcePath};mesh.vertices=positions;
                mesh.normals=normals;mesh.uv=uv;mesh.triangles=triangles;
                mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;
            }
        }
        public static Texture2D Plating(string resource)
        {
            var texture=Resources.Load<Texture2D>("BlenderEnemies/"+resource+"Plating");
            return texture&&texture.width==texture.height&&(texture.width==512||texture.width==1024)?texture:null;
        }
    }
}
