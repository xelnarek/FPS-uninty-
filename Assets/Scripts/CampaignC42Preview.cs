using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace EmberArena
{
    // Deliberately dormant: no Awake/Start auto-creation and no GameLoop hook.
    // Test/preview object is far beyond gameplay and inactive by default.
    // Actual campaign activation requires profile-aware routing and collisions.
    public sealed class CampaignC42Preview:MonoBehaviour
    {
        public const string ResourceRoot="CampaignC42/";
        public static readonly Vector3 IsolatedOrigin=new Vector3(512,0,512);
        static CampaignC42Preview current;
        readonly List<Mesh> owned=new List<Mesh>();
        readonly Dictionary<string,Collider> solids=new Dictionary<string,Collider>();
        readonly GameObject[] visualRoots=new GameObject[2];
        GameObject collisionRoot;
        Material stoneMat,bronzeMat;
        MeshCollider disk;
        CampaignC42Manifest manifest;
        bool disposed;
        public int VisualLod{get;private set;}
        public bool IsInactive=>!gameObject.activeSelf;
        public int SolidCount=>solids.Count;

        // The caller supplies canonical shared material references. The loader
        // does not mutate them or silently invent PatinatedBronze if unavailable.
        public static bool TryBuildInactive(Material stone,Material bronze,int lod,out CampaignC42Preview preview,out string error)
        {
            preview=null;error=null;
            if(current){error="a C42 preview already exists";return false;}
            if(!stone||!bronze||!stone.shader||!bronze.shader||!stone.shader.isSupported||!bronze.shader.isSupported||stone==bronze||lod<0||lod>1)
            {error="valid distinct shared materials and LOD 0/1 required";return false;}
            var text=Resources.Load<TextAsset>(ResourceRoot+"CampaignC42");
            if(!text){error="CampaignC42 manifest missing";return false;}
            CampaignC42Manifest data;
            try{data=JsonUtility.FromJson<CampaignC42Manifest>(text.text);}
            catch(Exception e){error="manifest parse: "+e.Message;return false;}
            if(data==null){error="empty manifest";return false;}
            if(!data.Validate(out error))return false;
            GameObject root=null;CampaignC42Preview built=null;
            try
            {
                root=new GameObject("C42 isolated preview (inactive)");
                root.SetActive(false);root.transform.SetPositionAndRotation(IsolatedOrigin,Quaternion.identity);
                built=root.AddComponent<CampaignC42Preview>();current=built;built.manifest=data;built.stoneMat=stone;built.bronzeMat=bronze;
                if(!built.Build(out error)){built.DisposeInactive();return false;}
                if(!built.SetVisualLod(lod)){error="invalid LOD";built.DisposeInactive();return false;}
                preview=built;return true;
            }
            catch(Exception e)
            {
                error="C42 preview build: "+e.Message;
                if(built)built.DisposeInactive();else if(root)Release(root);
                return false;
            }
        }
        static GameObject Child(Transform parent,string name)
        {
            var g=new GameObject(name);g.transform.SetParent(parent,false);return g;
        }
        Mesh Own(Mesh mesh){owned.Add(mesh);return mesh;}
        bool Build(out string error)
        {
            visualRoots[0]=Child(transform,"C42 High visual meshes");
            visualRoots[1]=Child(transform,"C42 Low visual meshes");
            collisionRoot=Child(transform,"C42 separate collision volumes");
            foreach(var c in manifest.visualChunks)
            {
                string key=ResourceRoot+Path.GetFileNameWithoutExtension(c.file);
                var asset=Resources.Load<TextAsset>(key);
                if(!asset){error="missing chunk "+key;return false;}
                if(!CampaignC42Payload.TryDecode(asset.bytes,c.vertices,c.indices,out var payload,out error))
                {error=key+": "+error;return false;}
                var mesh=Own(new Mesh{name=c.file});int v=payload.VertexCount;var pos=new Vector3[v];var norm=new Vector3[v];var uv=new Vector2[v];
                for(int i=0;i<v;i++)
                {
                    int j=i*8;var r=payload.Records;pos[i]=new Vector3(r[j],r[j+1],r[j+2]);norm[i]=new Vector3(r[j+3],r[j+4],r[j+5]);uv[i]=new Vector2(r[j+6],r[j+7]);
                }
                mesh.vertices=pos;mesh.normals=norm;mesh.uv=uv;mesh.triangles=payload.Indices;mesh.RecalculateTangents();mesh.RecalculateBounds();
                var node=Child(visualRoots[c.lod].transform,c.zone+" / "+c.material);
                node.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=node.AddComponent<MeshRenderer>();renderer.sharedMaterial=c.material=="Stone"?stoneMat:bronzeMat;
                renderer.shadowCastingMode=c.zone=="Floor"||c.lod==1?ShadowCastingMode.Off:ShadowCastingMode.On;renderer.receiveShadows=true;
                mesh.UploadMeshData(true); // visual meshes need not remain CPU readable
            }
            // Separate collision disk (not the artistic rim/floor/inlay mesh).
            var diskNode=Child(collisionRoot.transform,"C42 floor physics disk");
            disk=diskNode.AddComponent<MeshCollider>();disk.sharedMesh=Own(MakeDisk(manifest.floorCollision.radius,manifest.floorCollision.segments));
            foreach(var s in manifest.colliders)
            {
                var node=Child(collisionRoot.transform,s.id);
                node.transform.localPosition=new Vector3(s.center[0],s.center[1],s.center[2]);node.transform.localRotation=Quaternion.Euler(0,s.yaw,0);
                Collider collider;
                if(s.kind=="box")
                {
                    var b=node.AddComponent<BoxCollider>();b.size=new Vector3(s.size[0],s.size[1],s.size[2]);collider=b;
                }
                else
                {
                    var m=node.AddComponent<MeshCollider>();m.sharedMesh=Own(MakeWedge(s));collider=m;
                }
                solids.Add(s.id,collider);
            }
            error=null;return true;
        }

        static Mesh MakeDisk(float radius,int n)
        {
            var v=new Vector3[n+1];var tris=new int[n*3];
            for(int i=0;i<n;i++)
            {
                float a=i*Mathf.PI*2/n;v[i+1]=new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius);
                tris[3*i]=0;tris[3*i+1]=(i+1)%n+1;tris[3*i+2]=i+1;
            }
            var m=new Mesh{name="C42 convex-outline flat physics disk"};m.vertices=v;m.triangles=tris;m.RecalculateBounds();return m;
        }
        static Mesh MakeWedge(CampaignC42Manifest.Solid s)
        {
            float x=s.width*.5f,z=s.length*.5f,y0=s.highAtPositiveZ?0:s.rise,y1=s.highAtPositiveZ?s.rise:0;
            var v=new[]{new Vector3(-x,s.bottom,-z),new Vector3(x,s.bottom,-z),new Vector3(x,s.bottom,z),new Vector3(-x,s.bottom,z),
                        new Vector3(-x,y0,-z),new Vector3(x,y0,-z),new Vector3(x,y1,z),new Vector3(-x,y1,z)};
            var tris=new List<int>(36);Vector3 center=Vector3.zero;foreach(var p in v)center+=p;center/=8;
            void Quad(int a,int b,int c,int d)
            {
                Vector3 n=Vector3.Cross(v[b]-v[a],v[c]-v[a]);if(Vector3.Dot(n,(v[a]+v[b]+v[c]+v[d])*.25f-center)<0){int swap=b;b=d;d=swap;}
                tris.Add(a);tris.Add(b);tris.Add(c);tris.Add(a);tris.Add(c);tris.Add(d);
            }
            Quad(0,1,2,3);Quad(4,5,6,7);Quad(0,1,5,4);Quad(1,2,6,5);Quad(2,3,7,6);Quad(3,0,4,7);
            var mesh=new Mesh{name=s.id+" physics wedge"};mesh.vertices=v;mesh.SetTriangles(tris,0);mesh.RecalculateBounds();return mesh;
        }

        // LOD changes only the two visual groups; physics nodes never swap.
        public bool SetVisualLod(int lod)
        {
            if(disposed||lod<0||lod>1||!visualRoots[0]||!visualRoots[1])return false;
            VisualLod=lod;visualRoots[0].SetActive(lod==0);visualRoots[1].SetActive(lod==1);return true;
        }
        bool VerifyGroups(out string error)
        {
            if(!disk||solids.Count!=CampaignC42Manifest.SolidCount||collisionRoot.GetComponentsInChildren<Collider>(true).Length!=solids.Count+1||
                collisionRoot.GetComponentsInChildren<Renderer>(true).Length!=0)
            {error="separate collision root/count";return false;}
            for(int lod=0;lod<2;lod++)
            {
                var root=visualRoots[lod];var renders=root.GetComponentsInChildren<MeshRenderer>(true);
                if(renders.Length!=CampaignC42Manifest.ChunksPerLod||root.GetComponentsInChildren<Collider>(true).Length!=0){error="visual count/collider LOD"+lod;return false;}
                foreach(var r in renders)
                    if(!r.sharedMaterial||r.sharedMaterial!=stoneMat&&r.sharedMaterial!=bronzeMat||!r.GetComponent<MeshFilter>()||!r.GetComponent<MeshFilter>().sharedMesh)
                    {error="visual shared material/mesh";return false;}
            }
            foreach(var c in solids.Values)if(!c||c.isTrigger){error="bad solid collider";return false;}
            error=null;return true;
        }
        static bool SceneRay(Vector3 origin,Vector3 direction,float max,Collider want,out RaycastHit hit)
            =>Physics.Raycast(origin,direction,out hit,max,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&hit.collider==want;

        // Explicit smoke only. The preview is activated synchronously at an
        // off-map position, never attached to a production arena/game loop.
        // Raycast all terrain and verify both visual choices; ALWAYS dispose.
        public static bool RunSmoke(Material stone,Material bronze,out string error)
        {
            if(!TryBuildInactive(stone,bronze,0,out var preview,out error))return false;
            return preview.VerifyAndDispose(out error);
        }
        public bool VerifyAndDispose(out string error)
        {
            error=null;
            try
            {
                if(disposed||!IsInactive||Vector3.Distance(transform.position,IsolatedOrigin)>.001f){error="preview must be inactive and isolated";return false;}
                if(!VerifyGroups(out error))return false;
                gameObject.SetActive(true);Physics.SyncTransforms();
                if(!SceneRay(IsolatedOrigin+Vector3.up*3,Vector3.down,5,disk,out var floorHit)||Mathf.Abs(floorHit.point.y-IsolatedOrigin.y)>.025f)
                {error="floor raycast";return false;}
                foreach(var s in manifest.colliders)
                {
                    var collider=solids[s.id];var t=collider.transform;
                    if(s.kind=="wedge")
                    {
                        foreach(float f in new[]{.25f,.75f})
                        {
                            float z=(f-.5f)*s.length,y=(s.highAtPositiveZ?f:1-f)*s.rise;
                            Vector3 sample=t.TransformPoint(new Vector3(0,0,z));
                            if(!SceneRay(sample+Vector3.up*3,Vector3.down,5,collider,out var hit)||Mathf.Abs(hit.point.y-(t.position.y+y))>.035f||
                                Mathf.Abs(Vector3.Angle(hit.normal,Vector3.up)-s.slopeDegrees)>.5f)
                            {error="ramp raycast "+s.id;return false;}
                        }
                    }
                    else if(s.id.EndsWith("_terrace",StringComparison.Ordinal))
                    {
                        Vector3 target=t.TransformPoint(new Vector3(0,s.size[1]*.5f,0));
                        if(!SceneRay(target+Vector3.up*2,Vector3.down,4,collider,out var hit)||Mathf.Abs(hit.point.y-target.y)>.025f)
                        {error="terrace raycast "+s.id;return false;}
                    }
                    else if(s.id.Contains("_cover_"))
                    {
                        Vector3 start=t.TransformPoint(new Vector3(s.size[0]*.5f+1,0,0));
                        if(!SceneRay(start,-t.right,1.8f,collider,out var hit)||Mathf.Abs(hit.distance-1)>.035f)
                        {error="cover raycast "+s.id;return false;}
                    }
                }
                for(int lod=0;lod<2;lod++)
                {
                    if(!SetVisualLod(lod)||!visualRoots[lod].activeInHierarchy||visualRoots[1-lod].activeInHierarchy||!VerifyGroups(out error))
                    {if(error==null)error="LOD switching";return false;}
                    // Terrain geometry is independent of the current render LOD.
                    Physics.SyncTransforms();
                    if(!SceneRay(IsolatedOrigin+Vector3.up*3,Vector3.down,5,disk,out _)){error="LOD changed floor collision";return false;}
                }
                gameObject.SetActive(false);Physics.SyncTransforms();
                if(SceneRay(IsolatedOrigin+Vector3.up*3,Vector3.down,5,disk,out _)){error="inactive preview still has collision";return false;}
                return true;
            }
            catch(Exception e){error="C42 native smoke: "+e.Message;return false;}
            finally{DisposeInactive();}
        }
        static void Release(UnityEngine.Object obj)
        {
            if(!obj)return;if(Application.isPlaying)UnityEngine.Object.Destroy(obj);else UnityEngine.Object.DestroyImmediate(obj);
        }
        void ClearOwned(){foreach(var mesh in owned)Release(mesh);owned.Clear();solids.Clear();}
        public void DisposeInactive()
        {
            if(disposed)return;disposed=true;gameObject.SetActive(false);Physics.SyncTransforms();
            ClearOwned();if(current==this)current=null;Release(gameObject);
        }
        void OnDestroy(){ClearOwned();if(current==this)current=null;}
    }
}
