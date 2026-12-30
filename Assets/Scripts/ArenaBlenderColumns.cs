using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace EmberArena
{
    // Authored in Blender, loaded once and batched. The procedural stonework remains
    // the fallback for an old/missing/corrupt resource. No gameplay or physics changes.
    public static class ArenaBlenderColumns
    {
        const string ResourceRoot="BlenderWorld/";
        const string BatchName="Blender Riven Cathedral columns";
        const int Instances=12,MaxVertices=5000,MaxIndices=9000;
        static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        static bool Finite(Vector3 v)=>Finite(v.x)&&Finite(v.y)&&Finite(v.z);
        static bool Decode(TextAsset source,out Vector3[] vertices,out Vector3[] normals,out Vector2[] uv,out int[] indices)
        {
            vertices=null;normals=null;uv=null;indices=null;
            if(!source)return false;
            var bytes=source.bytes;
            if(bytes==null||bytes.Length<12||bytes[0]!=82||bytes[1]!=67||bytes[2]!=87||bytes[3]!=49)return false;
            try{
                using(var stream=new MemoryStream(bytes,false))using(var reader=new BinaryReader(stream)){
                    stream.Position=4;
                    int count=reader.ReadInt32(),indexCount=reader.ReadInt32();
                    if(count<1000||count>MaxVertices||indexCount<3000||indexCount>MaxIndices||indexCount%3!=0||bytes.Length!=12+count*32+indexCount*2)return false;
                    var pos=new Vector3[count];var norm=new Vector3[count];var tex=new Vector2[count];var tri=new int[indexCount];
                    for(int i=0;i<count;i++){
                        var p=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                        var n=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                        var t=new Vector2(reader.ReadSingle(),reader.ReadSingle());
                        if(!Finite(p)||!Finite(n)||!Finite(t.x)||!Finite(t.y)||Mathf.Abs(p.x)>1.7f||Mathf.Abs(p.z)>1.7f||p.y< -1.6f||p.y>14||n.sqrMagnitude<.90f||n.sqrMagnitude>1.10f||t.x<0||t.x>1||t.y<0||t.y>1)return false;
                        pos[i]=p;norm[i]=n;tex[i]=t;
                    }
                    for(int i=0;i<indexCount;i++){tri[i]=reader.ReadUInt16();if(tri[i]>=count)return false;}
                    for(int i=0;i<indexCount;i+=3){
                        var cross=Vector3.Cross(pos[tri[i+1]]-pos[tri[i]],pos[tri[i+2]]-pos[tri[i]]);
                        if(cross.sqrMagnitude<1e-14f||Vector3.Dot(cross,norm[tri[i]]+norm[tri[i+1]]+norm[tri[i+2]])<=0)return false;
                    }
                    vertices=pos;normals=norm;uv=tex;indices=tri;return true;
                }
            }catch(EndOfStreamException){return false;}catch(IOException){return false;}
        }
        public static bool TryBuild(Transform parent,RetroAssets assets)
        {
            var albedo=Resources.Load<Texture2D>(ResourceRoot+"RivenColumnAlbedo");
            var normal=Resources.Load<Texture2D>(ResourceRoot+"RivenColumnNormal");
            if(!albedo||!normal||albedo.width<512||normal.width<256||!Decode(Resources.Load<TextAsset>(ResourceRoot+"RivenColumn"),out var source,out var sourceNormals,out var sourceUv,out var sourceTriangles))return false;
            int nv=source.Length,ni=sourceTriangles.Length;
            var vertices=new Vector3[nv*Instances];var normals=new Vector3[vertices.Length];var uv=new Vector2[vertices.Length];var triangles=new int[ni*Instances];
            for(int i=0;i<Instances;i++){
                float angle=i*Mathf.PI*2/Instances;
                var radial=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                var rotation=Quaternion.LookRotation(radial,Vector3.up);
                Vector3 center=radial*28.7f;
                int offset=i*nv;
                for(int j=0;j<nv;j++){
                    // Subtle rotation-locked spire height accents are all authored; scale
                    // only the upper crown, while the arch spring at y≈8 remains unchanged.
                    var p=source[j];float stretch=1f-(i%3)*.025f;
                    if(p.y>8.62f)p.y=8.62f+(p.y-8.62f)*stretch;
                    var n=sourceNormals[j];if(source[j].y>8.62f)n.y/=stretch;
                    p=center+rotation*p;
                    if(p.x*p.x+p.z*p.z<(ArenaRules.Radius+1.5f)*(ArenaRules.Radius+1.5f))return false;
                    vertices[offset+j]=p;normals[offset+j]=(rotation*n).normalized;uv[offset+j]=sourceUv[j];
                }
                for(int j=0;j<ni;j++)triangles[i*ni+j]=sourceTriangles[j]+offset;
            }
            var mesh=assets.Own(new Mesh{name=BatchName});mesh.vertices=vertices;mesh.normals=normals;mesh.uv=uv;
            mesh.SetTriangles(triangles,0);mesh.RecalculateTangents();mesh.RecalculateBounds();
            var mat=assets.Surface(new Color(.98f,.95f,.95f),new Color(.024f,.018f,.012f));
            mat.mainTexture=albedo;mat.SetFloat("_Metallic",.12f);ArenaMaterialPipeline.SetSmoothness(mat,.28f);
            mat.EnableKeyword("_NORMALMAP");mat.SetTexture("_BumpMap",normal);mat.SetFloat("_BumpScale",.65f);
            var piece=assets.MeshObject(parent,BatchName,mesh,mat,Vector3.zero);
            var renderer=piece.GetComponent<MeshRenderer>();renderer.shadowCastingMode=ShadowCastingMode.On;renderer.receiveShadows=true;
            return true;
        }
        // Called by native smoke after BuildArena; unlike a source flag this verifies the actual live mesh,
        // importer textures, single static draw batch and absence of physics/light side effects.
        public static bool Verify(Transform parent)
        {
            if(!parent)return false;
            Transform root=parent.Find("Cathedral of the Empty Sky");if(!root)return false;
            Transform piece=root.Find(BatchName);if(!piece)return false;
            var filter=piece.GetComponent<MeshFilter>();var renderer=piece.GetComponent<MeshRenderer>();
            if(!filter||!filter.sharedMesh||!renderer||!renderer.sharedMaterial)return false;
            var mesh=filter.sharedMesh;var material=renderer.sharedMaterial;
            if(mesh.vertexCount<12000||mesh.vertexCount>60000||mesh.vertexCount%Instances!=0||mesh.subMeshCount!=1||mesh.GetIndexCount(0)>108000)return false;
            var normal=material.GetTexture("_BumpMap");
            if(!material.mainTexture||!normal||material.mainTexture.width<512||normal.width<256||!material.IsKeywordEnabled("_NORMALMAP"))return false;
            foreach(var p in mesh.vertices)if(p.x*p.x+p.z*p.z<(ArenaRules.Radius+1.5f)*(ArenaRules.Radius+1.5f))return false;
            return piece.GetComponentsInChildren<Collider>(true).Length==0&&piece.GetComponentsInChildren<Light>(true).Length==0&&piece.GetComponentsInChildren<MeshRenderer>(true).Length==1;
        }
    }
}
