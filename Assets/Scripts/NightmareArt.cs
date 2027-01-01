using UnityEngine;
using UnityEngine.Rendering;

namespace EmberArena
{
    // One shared authored mesh per species, built once (including bestiary).
    // No colliders, gameplay state, per-frame allocations or additional lights.
    public sealed class NightmareArt
    {
        readonly Mesh[] bodies=new Mesh[22];
        readonly Mesh[] bolts=new Mesh[6];
        readonly Mesh[] fragments=new Mesh[3];
        readonly Material[] hostile=new Material[6];
        readonly RetroAssets assets;
        readonly Material detail;
        static readonly EnemyKind[] Casters={EnemyKind.Squid,EnemyKind.OracleBoss,EnemyKind.Wraith,EnemyKind.TideLord,EnemyKind.EchoStalker,EnemyKind.RuinHarbinger};
        public NightmareArt(RetroAssets owner)
        {
            assets=owner;
            detail=owner.Surface(Color.white,Color.black);
            var atlas=Resources.Load<Texture2D>("NightmareArt/DetailAlbedo");
            var normal=Resources.Load<Texture2D>("NightmareArt/DetailNormal");
            var packed=Resources.Load<Texture2D>("NightmareArt/DetailPacked");
            detail.mainTexture=atlas;
            if(normal&&detail.HasProperty("_BumpMap")){
                detail.SetTexture("_BumpMap",normal);detail.SetFloat("_BumpScale",.87f);detail.EnableKeyword("_NORMALMAP");
            }
            if(packed)ArenaMaterialPipeline.ApplyPackedSurface(detail,packed,1,.8f);
            for(int i=0;i<bodies.Length;i++){
                var m=BlenderEnemyArt.LoadResource("NightmareArt/"+(EnemyKind)i,2400,new Vector3(1.6f,1.65f,1.6f));
                if(m)bodies[i]=owner.Own(m);
            }
            // All hostile colours stay in the red/orange warning family; don't confuse them with player spells.
            var colors=new[]{new Color(.83f,.15f,.065f),new Color(.95f,.28f,.06f),new Color(.81f,.13f,.19f),
                new Color(.93f,.20f,.10f),new Color(.75f,.08f,.055f),new Color(1,.34f,.09f)};
            for(int i=0;i<bolts.Length;i++){
                var m=BlenderEnemyArt.LoadResource("NightmareArt/Bolt"+Casters[i],2400,Vector3.one*.29f);
                if(m)bolts[i]=owner.Own(m);
                hostile[i]=owner.Surface(colors[i],colors[i]*1.3f);
                ArenaMaterialPipeline.SetSmoothness(hostile[i],.35f);
            }
            var fragmentNames=new[]{"FragmentBone","FragmentArmor","FragmentIchor"};
            for(int i=0;i<fragmentNames.Length;i++){
                var m=BlenderEnemyArt.LoadResource("NightmareArt/"+fragmentNames[i],2400,Vector3.one*.22f);
                if(m)fragments[i]=owner.Own(m);
            }
        }
        public Mesh Fragment(int family)=>fragments[Mathf.Clamp(family,0,2)]?fragments[Mathf.Clamp(family,0,2)]:assets.Dagger;
        public void Attach(Transform body,EnemyKind kind,Transform animatedShell=null)
        {
            int id=(int)kind;if((uint)id>=bodies.Length||!bodies[id])return;
            var g=assets.MeshObject(body,"Nightmare anatomy / "+kind,bodies[id],detail,Vector3.zero);
            // Preserve authored Visual-space placement, then follow shell animation
            // (skull head tilt, swinging bell, squid mantle breathing).
            if(animatedShell&&animatedShell!=body)g.transform.SetParent(animatedShell,true);
            var r=g.GetComponent<Renderer>();r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=true;
        }
        public bool VerifyBody(EnemyBase enemy){
            int id=(int)enemy.Kind,count=0;
            foreach(var filter in enemy.GetComponentsInChildren<MeshFilter>(true)){
                if(!filter.name.StartsWith("Nightmare anatomy / "))continue;
                if(filter.sharedMesh!=bodies[id]||filter.GetComponent<Collider>()||filter.GetComponent<Light>()||
                   filter.GetComponent<Renderer>().sharedMaterial!=detail)return false;
                count++;
            }
            return count==(enemy.Kind==EnemyKind.Centipede?9:1);
        }
        public int BoltIndex(EnemyKind kind){for(int i=0;i<Casters.Length;i++)if(Casters[i]==kind)return i;return 0;}
        public Mesh BoltMesh(int index)=>bolts[index]?bolts[index]:assets.Gem;
        public Material BoltMaterial(int index)=>hostile[index];
        public bool Verified{
            get{
                if(!detail.mainTexture||!detail.GetTexture("_BumpMap")||!detail.GetTexture("_MetallicGlossMap"))return false;
                foreach(var m in bodies)if(!m||m.vertexCount>2400)return false;
                foreach(var m in bolts)if(!m||m.vertexCount>2400)return false;
                foreach(var m in fragments)if(!m||m.vertexCount>2400)return false;
                return true;
            }
        }
    }
}
