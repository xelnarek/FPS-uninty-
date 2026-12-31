using UnityEngine;
using UnityEngine.Rendering;
namespace EmberArena
{
    // One static batched mesh per supported budget, only one active draw.
    // GPU moves the seeded quads; no emit/allocate/recycle in Update.
    public sealed class AbyssWeatherEffects : System.IDisposable
    {
        readonly int[] budgets={48,80,112,160,256};
        readonly Mesh[] meshes=new Mesh[5];
        readonly GameObject root;
        readonly MeshFilter filter;
        readonly Material material;
        int budgetIndex=-1;
        static readonly int PhaseId=Shader.PropertyToID("_WeatherTime"),KindId=Shader.PropertyToID("_WeatherKind"),IntensityId=Shader.PropertyToID("_WeatherIntensity");
        public bool Ready=>root&&material;
        public bool Visible=>Ready&&root.activeSelf;
        public int Count=>budgetIndex<0?0:budgets[budgetIndex];
        public AbyssWeatherEffects()
        {
            var shader=Resources.Load<Shader>("AbyssWeather");
            if(!shader||!shader.isSupported)return;
            root=new GameObject("Bounded Abyss weather",typeof(MeshFilter),typeof(MeshRenderer));
            filter=root.GetComponent<MeshFilter>();
            material=new Material(shader){name="Abyss weather pooled GPU motes"};
            var renderer=root.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            for(int i=0;i<budgets.Length;i++)meshes[i]=Build(budgets[i]);
            root.SetActive(false);
        }
        static Mesh Build(int count)
        {
            var rng=new ArenaRandom(0x41534852);var vertices=new Vector3[count*4];var uv=new Vector2[count*4];var triangles=new int[count*6];
            for(int i=0;i<count;i++){
                var seed=new Vector3(rng.Value,rng.Value,rng.Value);int v=i*4,t=i*6;
                vertices[v]=vertices[v+1]=vertices[v+2]=vertices[v+3]=seed;
                uv[v]=new Vector2(0,0);uv[v+1]=new Vector2(0,1);uv[v+2]=new Vector2(1,1);uv[v+3]=new Vector2(1,0);
                triangles[t]=v;triangles[t+1]=v+1;triangles[t+2]=v+2;triangles[t+3]=v;triangles[t+4]=v+2;triangles[t+5]=v+3;
            }
            var mesh=new Mesh{name="Weather pool "+count};mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=triangles;mesh.bounds=new Bounds(Vector3.zero,new Vector3(30,18,30));mesh.UploadMeshData(true);return mesh;
        }
        public void Sync(AbyssWeatherClock clock,Vector3 position,bool show,bool reduced,bool mobile,int quality)
        {
            if(!Ready)return;
            bool visible=show&&!reduced&&clock.Intensity>.001f;
            if(visible!=root.activeSelf)root.SetActive(visible);
            if(!visible)return;
            int count=AbyssWeatherClock.ParticleBudget(mobile,quality);
            int i=0;while(i<budgets.Length-1&&budgets[i]!=count)i++;
            if(budgetIndex!=i){filter.sharedMesh=meshes[i];budgetIndex=i;}
            root.transform.position=new Vector3(position.x,0,position.z);
            material.SetFloat(PhaseId,clock.Elapsed);material.SetFloat(KindId,clock.Kind==AbyssWeatherKind.BloodRain?1:0);material.SetFloat(IntensityId,clock.Intensity);
        }
        public void Dispose()
        {
            if(root)Object.Destroy(root);if(material)Object.Destroy(material);
            foreach(var mesh in meshes)if(mesh)Object.Destroy(mesh);
        }
    }
}