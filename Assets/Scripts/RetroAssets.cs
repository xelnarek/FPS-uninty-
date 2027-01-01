using System.Collections.Generic;
using UnityEngine;

namespace EmberArena
{
    public sealed class RetroAssets : MonoBehaviour
    {
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>(32);
        public Material ContactShadow;public Mesh ContactQuad;public Material SkullEmberEye,SkullVoidEye;
        public Material Stone, Bone, RelicBone, RelicElite, Ember, Amber, Violet, Metal, Ash, Obsidian, Verdigris;
        public Material ProjectileEmber,ProjectileAmber,ProjectileViolet,ProjectileCyan,ProjectileGreen,ProjectileCore;
        public Mesh Diadem,ForkedCrown,Helix,ShardSpine;
        public Mesh EliteArmorGlyph,EliteFrenzyGlyph,EliteBloodGlyph;
        public Material SquidPlating,SpiderPlating,OraclePlating,VeilPlating,TidePlating,CentipedePlating;
        public Material MawPlating,KnightPlating,KnightGuardPlating;
        public Mesh MawShell,KnightShell,KnightGuardShell;
        public Mesh MothShell,MothWingLeft,MothWingRight;
        public Mesh StitcherShell,FissionShell;public Material StitcherPlating,FissionPlating;public bool ImportedCovenantEnemies{get;private set;}
        public Mesh BellPriestShell,ShatterlingShell;public Material BellPriestPlating,ShatterlingPlating;
        Mesh bellHigh,bellLow,shatterHigh,shatterLow;
        public bool ImportedThreatArt{get;private set;}
        public bool ImportedCombatArmor{get;private set;}
        public bool ImportedBlenderShells{get;private set;}
        public Mesh Crescent,ImpactStar;
        public Mesh Dagger, Gem, Platform, Ring, IrisRim, SkullShell, SquidShell, SpiderShell, CentipedeShell, VeilShell, OracleShell, TideShell, Tendril, StoneRim;
        public ProjectileVisualLibrary ProjectileArt{get;private set;}
        public NightmareArt Nightmare{get;private set;}
        public Mesh WeaponRepeaterProjectile,WeaponGravityProjectile,WeaponSoulProjectile;
        public Material WeaponRepeaterMaterial,WeaponGravityMaterial,WeaponSoulMaterial;
        public Font Font { get; private set; } public bool ImportedSkull{get;private set;}
        public void Build()
        {
            Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (!Font) Font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            Stone = Surface(new Color(.66f,.62f,.60f),new Color(.035f,.028f,.033f));
            Bone = Surface(new Color(.82f,.72f,.60f),new Color(.14f,.085f,.04f));
            Ember = Surface(new Color(.82f,.12f,.06f),new Color(2.4f,.12f,.035f));
            Amber = Surface(new Color(.95f,.48f,.10f),new Color(2.2f,.65f,.06f));
            Violet = Surface(new Color(.42f,.16f,.67f),new Color(.7f,.13f,1.8f));
            Metal = Surface(new Color(.14f,.20f,.22f), new Color(.035f,.09f,.12f));
            Ash = Surface(new Color(.31f,.29f,.30f),new Color(.13f,.08f,.1f));
            Obsidian=Surface(new Color(.12f,.105f,.15f),new Color(.030f,.018f,.042f));
            Verdigris=Surface(new Color(.16f,.34f,.33f),new Color(.02f,.15f,.12f));
            Texture2D boneGrain=Grain("Weathered ossuary",0);Texture2D chitinGrain=Grain("Living chitin",1);Texture2D metalGrain=Grain("Tarnished ritual metal",2);Bone.mainTexture=boneGrain;Ash.mainTexture=chitinGrain;Verdigris.mainTexture=chitinGrain;Obsidian.mainTexture=metalGrain;Metal.mainTexture=metalGrain;
            var patina=Resources.Load<Texture2D>("ElderMetal");
            var patinaNormals=Resources.Load<Texture2D>("ElderMetalNormal");
            if(patina){
                Metal.mainTexture=Verdigris.mainTexture=patina;
                Metal.color=new Color(.58f,.64f,.68f);Verdigris.color=new Color(.46f,.88f,.84f);
                if(patinaNormals&&Metal.HasProperty("_BumpMap")){
                    foreach(var metal in new[]{Metal,Verdigris}){
                        metal.SetTexture("_BumpMap",patinaNormals);metal.EnableKeyword("_NORMALMAP");
                        metal.SetFloat("_BumpScale",.51f);
                    }
                }
            }
            ArenaMaterialPipeline.SetSmoothness(Metal,.58f);Metal.SetFloat("_Metallic",.72f);
            ArenaMaterialPipeline.SetSmoothness(Obsidian,.52f);Obsidian.SetFloat("_Metallic",.44f);
            ArenaMaterialPipeline.SetSmoothness(Verdigris,.38f);Verdigris.SetFloat("_Metallic",.24f);IrisRim=Own(EldritchModels.Torus());ProjectileEmber=Unlit(new Color(1,.27f,.045f));ProjectileAmber=Unlit(new Color(1,.72f,.08f));ProjectileViolet=Unlit(new Color(.8f,.42f,1));ProjectileCyan=Unlit(new Color(.25f,.9f,1));ProjectileGreen=Unlit(new Color(.28f,1,.48f));ProjectileCore=Unlit(new Color(1,.97f,.78f));
            Texture2D tiles = Own(new Texture2D(128,128,TextureFormat.RGBA32,false));
            tiles.name="Procedural stone"; tiles.filterMode=FilterMode.Point; tiles.wrapMode=TextureWrapMode.Repeat;
            var px = new Color32[128*128];var rng=new System.Random(263);
            for(int y=0;y<128;y++)for(int x=0;x<128;x++)
            {
                int xx=(x+(y/32%2)*16)%32,yy=y%32;int n=rng.Next(0,22);bool seam=xx<2||yy<2;
                byte v=(byte)(seam?27+n/3:86+n);
                px[x+y*128]=new Color32(v,(byte)(v+5),(byte)(v+9),255);
            }
            tiles.SetPixels32(px);tiles.Apply(false,true);
            var sourced=Resources.Load<Texture2D>("ArenaStone");Stone.mainTexture=sourced?sourced:tiles;
            if(!sourced)Stone.color=new Color(.48f,.46f,.50f);
            var normal=Resources.Load<Texture2D>("ArenaStoneNormal");
            if(normal&&Stone.HasProperty("_BumpMap")){Stone.EnableKeyword("_NORMALMAP");Stone.SetTexture("_BumpMap",normal);Stone.SetFloat("_BumpScale",.84f);}
            ArenaMaterialPipeline.SetSmoothness(Stone,.23f);
            var shadowShader=Resources.Load<Shader>("ContactShadow");
            if(shadowShader&&shadowShader.isSupported){ContactShadow=Own(new Material(shadowShader));ContactQuad=Own(MakeContactQuad());}
            Crescent=Own(SpellMesh(false));ImpactStar=Own(SpellMesh(true));
            Dagger=Own(Crystal("Ember shard",.075f,.33f));Gem=Own(Crystal("Heart gem",.17f,.22f));
            Diadem=Own(Crown(5,.47f,.18f));
            ForkedCrown=Own(Crown(7,.5f,.4f));
            ShardSpine=Own(Crown(9,.65f,.52f));
            Helix=Own(Streak());ProjectileArt=new ProjectileVisualLibrary(this);
            WeaponRepeaterProjectile=Own(WeaponDropArt.RepeaterProjectile());
            WeaponGravityProjectile=Own(WeaponDropArt.GravityProjectile());
            WeaponSoulProjectile=Own(WeaponDropArt.SoulProjectile());
            WeaponRepeaterMaterial=Surface(new Color(.12f,.58f,.78f),new Color(.14f,1.35f,2.1f));
            WeaponGravityMaterial=Surface(new Color(.22f,.13f,.42f),new Color(.62f,.18f,1.8f));
            WeaponSoulMaterial=Surface(new Color(.10f,.42f,.25f),new Color(.16f,1.45f,.68f));
            Platform=Own(Disk(ArenaRules.Radius,96));Ring=Own(Annulus());
                        var imported=Resources.Load<Mesh>("RelicSkull");var skullColor=Resources.Load<Texture2D>("RelicSkullColor");var skullNormal=Resources.Load<Texture2D>("RelicSkullNormal");
            ImportedSkull=imported&&skullColor;SkullShell=ImportedSkull?imported:Own(EldritchModels.Skull());
            RelicBone=Surface(new Color(.96f,.86f,.72f),new Color(.045f,.027f,.014f));RelicElite=Surface(new Color(.60f,.68f,.78f),new Color(.07f,.035f,.09f));
            SkullEmberEye=Surface(new Color(.34f,.055f,.012f),new Color(1.8f,.17f,.025f));SkullVoidEye=Surface(new Color(.12f,.045f,.22f),new Color(.42f,.11f,.95f));
            if(ImportedSkull){foreach(var mat in new[]{RelicBone,RelicElite}){mat.mainTexture=skullColor;ArenaMaterialPipeline.SetSmoothness(mat,.17f);if(skullNormal&&mat.HasProperty("_BumpMap")){mat.SetTexture("_BumpMap",skullNormal);mat.EnableKeyword("_NORMALMAP");mat.SetFloat("_BumpScale",.94f);}}}
            var squid=BlenderEnemyArt.Load("Squid",2500,new Vector3(.675f,.8f,.60f));
            var spider=BlenderEnemyArt.Load("Spider",2500,new Vector3(.54f,.35f,.455f));
            var oracle=BlenderEnemyArt.Load("Oracle",2500,new Vector3(.95f,.95f,.80f));
            var squidColor=BlenderEnemyArt.Plating("Squid");var spiderColor=BlenderEnemyArt.Plating("Spider");var oracleColor=BlenderEnemyArt.Plating("Oracle");
            var veil=BlenderEnemyArt.Load("Veil",2500,new Vector3(1.22f,1.22f,.89f));
            var tide=BlenderEnemyArt.Load("Tide",2300,new Vector3(.675f,.8f,.60f));
            var centipede=BlenderEnemyArt.Load("Centipede",1050,new Vector3(.52f,.32f,.41f));
            var veilColor=BlenderEnemyArt.Plating("Veil");var tideColor=BlenderEnemyArt.Plating("Tide");var centipedeColor=BlenderEnemyArt.Plating("Centipede");
            ImportedBlenderShells=squid&&spider&&oracle&&veil&&tide&&centipede&&squidColor&&spiderColor&&oracleColor&&veilColor&&tideColor&&centipedeColor;
            SquidShell=Own(squid?squid:EldritchModels.Squid());SpiderShell=Own(spider?spider:EldritchModels.Spider());
            CentipedeShell=Own(centipede?centipede:EldritchModels.Centipede());VeilShell=Own(veil?veil:EldritchModels.Veil());OracleShell=Own(oracle?oracle:EldritchModels.Oracle());TideShell=tide?Own(tide):SquidShell;
            SquidPlating=squid&&squidColor?Plating("Squid",squidColor,new Color(.022f,.075f,.058f),.24f,.43f):Verdigris;
            SpiderPlating=spider&&spiderColor?Plating("Spider",spiderColor,new Color(.09f,.033f,.021f),.14f,.39f):Ash;
            OraclePlating=oracle&&oracleColor?Plating("Oracle",oracleColor,new Color(.030f,.021f,.076f),.38f,.46f):Obsidian;
            VeilPlating=veil&&veilColor?Plating("Veil",veilColor,new Color(.046f,.024f,.062f),.54f,.43f):Obsidian;
            TidePlating=tide&&tideColor?Plating("Tide",tideColor,new Color(.020f,.065f,.066f),.34f,.42f):Verdigris;
            CentipedePlating=centipede&&centipedeColor?Plating("Centipede",centipedeColor,new Color(.044f,.030f,.018f),.31f,.39f):Metal;
            // Distinct original threat silhouettes. Shared resources keep the same gameplay envelopes.
            bellHigh=BlenderEnemyArt.Load("BellPriestHigh",1800,new Vector3(.65f,.8f,.60f));
            bellLow=BlenderEnemyArt.Load("BellPriestLow",650,new Vector3(.65f,.8f,.60f));
            shatterHigh=BlenderEnemyArt.Load("ShatterlingHigh",1800,new Vector3(.54f,.35f,.455f));
            shatterLow=BlenderEnemyArt.Load("ShatterlingLow",650,new Vector3(.54f,.35f,.455f));
            foreach(var threat in new[]{bellHigh,bellLow,shatterHigh,shatterLow})if(threat)Own(threat);
            var bellColor=BlenderEnemyArt.Plating("BellPriest");var shatterColor=BlenderEnemyArt.Plating("Shatterling");
            bool mobile=Application.isMobilePlatform;
            var bell=mobile?bellLow:bellHigh;var shatter=mobile?shatterLow:shatterHigh;
            ImportedThreatArt=bellHigh&&bellLow&&shatterHigh&&shatterLow&&bellColor&&shatterColor;
            BellPriestShell=bell&&bellColor?bell:SquidShell;
            ShatterlingShell=shatter&&shatterColor?shatter:SpiderShell;
            BellPriestPlating=bell&&bellColor?Plating("BellPriest",bellColor,new Color(.07f,.035f,.016f),.61f,.58f):Bone;
            ShatterlingPlating=shatter&&shatterColor?Plating("Shatterling",shatterColor,new Color(.06f,.018f,.012f),.32f,.64f):Obsidian;
            // Original 1.42 armor retains the prior gameplay envelopes and all hitboxes.
            var maw=BlenderEnemyArt.Load("Maw",2000,new Vector3(.54f,.35f,.455f));
            var knight=BlenderEnemyArt.Load("Knight",2100,new Vector3(1.22f,1.22f,.89f));
            var knightGuard=BlenderEnemyArt.Load("KnightGuard",1100,new Vector3(.57f,.43f,.20f));
            var mawColor=BlenderEnemyArt.Plating("Maw");var knightColor=BlenderEnemyArt.Plating("Knight");var knightGuardColor=BlenderEnemyArt.Plating("KnightGuard");
            ImportedCombatArmor=maw&&knight&&knightGuard&&mawColor&&knightColor&&knightGuardColor;
            MawShell=maw?Own(maw):SpiderShell;KnightShell=knight?Own(knight):VeilShell;
            KnightGuardShell=knightGuard?Own(knightGuard):null;
            MawPlating=maw&&mawColor?Plating("Maw",mawColor,new Color(.052f,.023f,.015f),.23f,.42f):Ash;
            KnightPlating=knight&&knightColor?Plating("Knight",knightColor,new Color(.027f,.042f,.052f),.50f,.47f):Obsidian;
            KnightGuardPlating=knightGuard&&knightGuardColor?Plating("KnightGuard",knightGuardColor,new Color(.022f,.049f,.044f),.61f,.48f):Metal;
            var stitcher=BlenderEnemyArt.Load("StitcherAnatomy",7500,new Vector3(.64f,.86f,.585f));
            var fission=BlenderEnemyArt.Load("FissionAnatomy",8500,new Vector3(.74f,.61f,.55f));
            var stitcherColor=BlenderEnemyArt.Plating("StitcherAnatomy");var fissionColor=BlenderEnemyArt.Plating("FissionAnatomy");
            ImportedCovenantEnemies=stitcher&&fission&&stitcherColor&&fissionColor;
            StitcherShell=stitcher?Own(stitcher):OracleShell;FissionShell=fission?Own(fission):MawShell;
            StitcherPlating=stitcher&&stitcherColor?Plating("StitcherAnatomy",stitcherColor,new Color(.018f,.06f,.045f),.31f,.40f):Verdigris;
            FissionPlating=fission&&fissionColor?Plating("FissionAnatomy",fissionColor,new Color(.065f,.018f,.028f),.25f,.42f):Ash;
            var armor=BlenderEnemyArt.Load("EliteArmor",700,new Vector3(.33f,.34f,.12f));
            var frenzy=BlenderEnemyArt.Load("EliteFrenzy",700,new Vector3(.33f,.34f,.12f));
            var blood=BlenderEnemyArt.Load("EliteBlood",700,new Vector3(.33f,.34f,.12f));
            EliteArmorGlyph=armor?Own(armor):Gem;EliteFrenzyGlyph=frenzy?Own(frenzy):Dagger;EliteBloodGlyph=blood?Own(blood):ImpactStar;
            MothShell=Own(EldritchModels.MothThorax());MothWingLeft=Own(EldritchModels.MothWing(-1));MothWingRight=Own(EldritchModels.MothWing(1));
            Tendril=Own(EldritchModels.Tendril());StoneRim=Own(EldritchModels.PlatformEdge(ArenaRules.Radius));
            Nightmare=new NightmareArt(this);
        }
        Material Plating(string resource,Texture2D atlas,Color glow,float metallic,float gloss){
            var mat=Surface(new Color(1f,1f,1f),glow);mat.mainTexture=atlas;
            if(mat.HasProperty("_Metallic"))mat.SetFloat("_Metallic",metallic);
            ArenaMaterialPipeline.SetSmoothness(mat,gloss);
            var normal=Resources.Load<Texture2D>("BlenderEnemies/"+resource+"Normal");
            if(normal&&mat.HasProperty("_BumpMap")){
                mat.SetTexture("_BumpMap",normal);mat.EnableKeyword("_NORMALMAP");
                mat.SetFloat("_BumpScale",.87f);
            }
            var packed=Resources.Load<Texture2D>("BlenderEnemies/"+resource+"Packed");
            if(packed&&packed.width==packed.height&&(packed.width==256||packed.width==512)&&mat.HasProperty("_MetallicGlossMap")&&mat.HasProperty("_OcclusionMap")){
                // Packed map authored from the original atlas's groove/inlay UVs.
                // Its alpha is already authored as actual smoothness; no extra fixed multiplier.
                ArenaMaterialPipeline.ApplyPackedSurface(mat,packed,1,.75f);
            }
            return mat;
        }
        static bool VerifyPackedArmor(Material material,int expected){
            if(!material||!material.HasProperty("_MetallicGlossMap")||!material.HasProperty("_OcclusionMap"))return false;
            var map=material.GetTexture("_MetallicGlossMap");
            return map&&map==material.GetTexture("_OcclusionMap")&&map.width==expected&&map.height==expected&&
                material.IsKeywordEnabled(ArenaMaterialPipeline.IsUniversalMaterial(material)?"_METALLICSPECGLOSSMAP":"_METALLICGLOSSMAP");
        }
        // Native smoke verifies that the authored membrane is actually closed,
        // manifold and finite, not two coincident planes.
        static bool ClosedMothWing(Mesh mesh){
            var v=mesh.vertices;var triangles=mesh.triangles;var edges=new Dictionary<long,int>();
            var directions=new Dictionary<long,int>();
            foreach(var p in v)if(float.IsNaN(p.x)||float.IsNaN(p.y)||float.IsNaN(p.z)||float.IsInfinity(p.x)||float.IsInfinity(p.y)||float.IsInfinity(p.z))return false;
            for(int i=0;i<triangles.Length;i+=3){
                int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
                if(Vector3.Cross(v[b]-v[a],v[c]-v[a]).sqrMagnitude<1e-12f)return false;
                for(int j=0;j<3;j++){
                    int from=triangles[i+j],to=triangles[i+(j+1)%3];long key=((long)Mathf.Min(from,to)<<32)|((uint)Mathf.Max(from,to));
                    edges.TryGetValue(key,out int n);directions.TryGetValue(key,out int d);
                    edges[key]=n+1;directions[key]=d+(from<to?1:-1);
                }
            }
            foreach(var edge in edges)if(edge.Value!=2||directions[edge.Key]!=0)return false;return true;
        }
        bool VerifyMothArt(){
            return MothShell&&MothShell!=SpiderShell&&MothShell.vertexCount<1200&&MothWingLeft&&MothWingRight&&
                MothWingLeft!=MothWingRight&&MothWingLeft.vertexCount==374&&MothWingRight.vertexCount==374&&
                MothWingLeft.GetIndexCount(0)==2232&&MothWingRight.GetIndexCount(0)==2232&&
                MothWingLeft.bounds.max.x<.002f&&MothWingRight.bounds.min.x>-.002f&&
                Mathf.Abs(MothWingRight.bounds.max.x-1.4f)<.002f&&ClosedMothWing(MothWingLeft)&&ClosedMothWing(MothWingRight);
        }
        public bool VerifyThreatArt(){
            if(!ImportedThreatArt||BellPriestShell==SquidShell||ShatterlingShell==SpiderShell)return false;
            bool mobile=Application.isMobilePlatform;
            bool ok=BellPriestShell==(mobile?bellLow:bellHigh)&&ShatterlingShell==(mobile?shatterLow:shatterHigh)&&
                bellHigh.vertexCount==1353&&bellLow.vertexCount==378&&shatterHigh.vertexCount==1800&&shatterLow.vertexCount==648&&
                bellHigh.GetIndexCount(0)==7680&&bellLow.GetIndexCount(0)==2040&&shatterHigh.GetIndexCount(0)==2808&&shatterLow.GetIndexCount(0)==1008&&
                (bellHigh.bounds.size-bellLow.bounds.size).sqrMagnitude<.0004f&&(shatterHigh.bounds.size-shatterLow.bounds.size).sqrMagnitude<.004f&&
                VerifyArmorTexture(BellPriestPlating,512)&&VerifyArmorTexture(ShatterlingPlating,512)&&
                VerifyPackedArmor(BellPriestPlating,256)&&VerifyPackedArmor(ShatterlingPlating,256);
            if(ok)Debug.Log("EMBER THREAT ART PASS: bell + 6 volcanic shards, platform LOD and aligned PBR maps");
            return ok;
        }
        public bool VerifyBlenderArt(){
            int bossAtlas=Application.isMobilePlatform?512:1024;
            return VerifyThreatArt()&&VerifyMothArt()&&VerifyPackedArmor(SquidPlating,256)&&VerifyPackedArmor(SpiderPlating,256)&&VerifyPackedArmor(CentipedePlating,256)&&
                VerifyPackedArmor(MawPlating,256)&&VerifyPackedArmor(KnightPlating,256)&&VerifyPackedArmor(KnightGuardPlating,256)&&
                VerifyPackedArmor(OraclePlating,512)&&VerifyPackedArmor(VeilPlating,512)&&VerifyPackedArmor(TidePlating,512)&&
                ImportedBlenderShells&&ImportedCombatArmor&&MawShell!=SpiderShell&&KnightShell!=VeilShell&&KnightGuardShell&&
                MawShell.vertexCount==1562&&KnightShell.vertexCount==1496&&KnightGuardShell.vertexCount==778&&
                VerifyArmorTexture(MawPlating,512)&&VerifyArmorTexture(KnightPlating,512)&&VerifyArmorTexture(KnightGuardPlating,512)&&SquidShell.vertexCount==1662&&SpiderShell.vertexCount==1452&&OracleShell.vertexCount==1980&&
                VeilShell.vertexCount==2133&&TideShell.vertexCount==1806&&CentipedeShell.vertexCount==805&&TideShell!=SquidShell&&
                VerifyArmorTexture(SquidPlating,512)&&VerifyArmorTexture(SpiderPlating,512)&&VerifyArmorTexture(CentipedePlating,512)&&VerifyArmorTexture(OraclePlating,bossAtlas)&&VerifyArmorTexture(VeilPlating,bossAtlas)&&VerifyArmorTexture(TidePlating,bossAtlas)&&
                EliteArmorGlyph!=Gem&&EliteFrenzyGlyph!=Dagger&&EliteBloodGlyph!=ImpactStar;
        }
        public bool VerifyCovenantArt(){
            int size=Application.isMobilePlatform?512:1024;
            return ImportedCovenantEnemies&&StitcherShell!=OracleShell&&FissionShell!=MawShell&&StitcherShell.vertexCount==6015&&FissionShell.vertexCount==7451&&VerifyArmorTexture(StitcherPlating,size)&&VerifyArmorTexture(FissionPlating,size);
        }
        static bool VerifyArmorTexture(Material mat,int size){
            if(!mat||!mat.mainTexture||mat.mainTexture.width!=size||mat.mainTexture.height!=size||!mat.HasProperty("_BumpMap"))return false;
            var normal=mat.GetTexture("_BumpMap");
            return normal&&normal.width==size/2&&normal.height==size/2&&mat.IsKeywordEnabled("_NORMALMAP");
        }
        static Mesh MakeContactQuad(){
            var m=new Mesh{name="Shared soft ground contact"};
            m.vertices=new[]{new Vector3(-1,0,-1),new Vector3(-1,0,1),new Vector3(1,0,1),new Vector3(1,0,-1)};
            m.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
            m.triangles=new[]{0,1,2,0,2,3};m.RecalculateBounds();return m;
        }
        public T Own<T>(T resource) where T:UnityEngine.Object { owned.Add(resource);return resource; }
        Texture2D Grain(string name,int kind)
        {
            const int w=256;var tex=Own(new Texture2D(w,w,TextureFormat.RGBA32,true));tex.name=name;
            tex.wrapMode=TextureWrapMode.Repeat;tex.filterMode=FilterMode.Trilinear;tex.anisoLevel=2;
            var px=new Color32[w*w];var rng=new System.Random(184+kind);
            for(int y=0;y<w;y++)for(int x=0;x<w;x++){
                float u=x/(float)w,v=y/(float)w;
                float coarse=Mathf.PerlinNoise(u*4+kind*7,v*4+2),fine=Mathf.PerlinNoise(u*19+3,v*19+kind*3),grain=(float)rng.NextDouble();
                float veins=Mathf.Pow(Mathf.Abs(Mathf.Sin((u+coarse*.14f)*Mathf.PI*14+Mathf.Sin(v*10)*1.3f)),.32f);
                float tone=kind==0?.58f+.30f*coarse+.10f*fine:kind==1?.40f+.34f*coarse+.16f*veins:.60f+.23f*coarse+.10f*fine;
                tone=Mathf.Clamp01(tone+(grain-.5f)*.09f);
                var color=kind==0?new Color(tone,tone*.94f,tone*.81f):kind==1?new Color(tone*.77f,tone,tone*.91f):new Color(tone,tone*.94f,tone*.87f);
                px[x+y*w]=(Color32)color;
            }
            tex.SetPixels32(px);tex.Apply(true,true);return tex;
        }
        Material Unlit(Color color){Shader shader=ArenaMaterialPipeline.UnlitShader();if(!shader)throw new System.InvalidOperationException("Missing unlit shader for selected pipeline");var material=Own(new Material(shader));ArenaMaterialPipeline.SetBaseColor(material,color);return material;}
        public Material Surface(Color baseColor,Color glow)
        {
            var anchor=Resources.Load<Material>("ArenaShaderAnchor");
            Shader sh=ArenaMaterialPipeline.LitShader(anchor);
            if(!sh)throw new System.InvalidOperationException("Missing lit shader for selected pipeline");
            var mat=Own(new Material(sh));
            ArenaMaterialPipeline.SetBaseColor(mat,baseColor);
            if(mat.HasProperty("_EmissionColor")){mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",glow);}
            ArenaMaterialPipeline.SetSmoothness(mat,.15f);
            return mat;
        }
        // A single ridged strip, flared into individual backward curving chisels.
        static Mesh Crown(int count,float radius,float length){
            const int steps=5,faces=6;
            var v=new Vector3[count*(steps+1)*(faces+1)];
            var uv=new Vector2[v.Length];var tri=new int[count*steps*faces*6];int t=0;
            for(int k=0;k<count;k++){
                float angle=(k/(count-1f)-.5f)*2.65f;
                var y=new Vector3(Mathf.Sin(angle),Mathf.Cos(angle),0);
                var x=new Vector3(y.y,-y.x,0);
                for(int j=0;j<=steps;j++){
                    float u=j/(float)steps,w=(1-u*.97f)*.075f;
                    var centre=y*(radius-.11f+u*length*(k%2==0?1:.64f))+Vector3.forward*(.17f-u*u*length*.84f);
                    for(int i=0;i<=faces;i++){
                        float a=i*2*Mathf.PI/faces;
                        int index=(k*(steps+1)+j)*(faces+1)+i;
                        v[index]=centre+(x*Mathf.Cos(a)+Vector3.forward*Mathf.Sin(a))*w;
                        uv[index]=new Vector2(i/(float)faces,u);
                        if(j==steps||i==faces)continue;
                        int b=index+faces+1;
                        tri[t++]=index;tri[t++]=b;tri[t++]=index+1;
                        tri[t++]=index+1;tri[t++]=b;tri[t++]=b+1;
                    }
                }
            }
            var m=new Mesh{name="Crown of salt",vertices=v,uv=uv,triangles=tri};
            m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();return m;
        }
        // Three intertwined rails taper down the flight axis. Shared by the entire pool.
        static Mesh Streak(){
            const int steps=9;
            var v=new Vector3[3*(steps+1)*2];var tri=new int[steps*3*12];int n=0;
            for(int k=0;k<3;k++)for(int j=0;j<=steps;j++){
                float u=j/(float)steps,a=k*2.0943951f+u*4.6f;
                var along=new Vector3(0,.33f-u*.66f,0);
                var wing=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(1-u);
                int i=(k*(steps+1)+j)*2;
                v[i]=along+wing*.028f;v[i+1]=along+wing*.106f;
                if(j==steps)continue;
                tri[n++]=i;tri[n++]=i+1;tri[n++]=i+2;tri[n++]=i+1;tri[n++]=i+3;tri[n++]=i+2;
                for(int q=0;q<6;q++){tri[n]=tri[n-1-2*q];n++;}
            }
            var mesh=new Mesh{name="Triple helix trail",vertices=v,triangles=tri};
            mesh.RecalculateBounds();return mesh;
        }
        static Mesh Crystal(string name,float r,float l)
        {
            var mesh=new Mesh{name=name};
            var p=new[]{new Vector3(0,l,0),new Vector3(r,0,0),new Vector3(0,0,r),new Vector3(-r,0,0),new Vector3(0,0,-r),new Vector3(0,-l,0)};
            var verts=new Vector3[24];var indices=new int[24];int n=0;
            for(int i=0;i<4;i++){int a=i+1,b=(i+1)%4+1;verts[n++]=p[0];verts[n++]=p[b];verts[n++]=p[a];verts[n++]=p[5];verts[n++]=p[a];verts[n++]=p[b];}
            for(int i=0;i<indices.Length;i++)indices[i]=i;
            var uv=new Vector2[verts.Length];
            for(int i=0;i<uv.Length;i+=3){uv[i]=new Vector2(.5f,1);uv[i+1]=Vector2.zero;uv[i+2]=Vector2.right;}
            mesh.vertices=verts;mesh.uv=uv;mesh.triangles=indices;mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;
        }
        // Paired front/back faces survive both camera-facing flashes and banking blades.
        static Mesh SpellMesh(bool star){
            int n=star?12:18;
            var v=new Vector3[n*4];var tri=new int[n*12];
            Vector3 Arc(float t,float depth){
                float x=t*2-1;
                return new Vector3(x*.25f,.19f*(1-x*x)-.1f-depth*(1-x*x),0);
            }
            Vector3 Ray(float angle,float length)=>Quaternion.Euler(0,0,angle)*Vector3.up*length;
            for(int i=0;i<n;i++){
                int j=i*4;
                if(star){
                    float a=360f*i/n;
                    v[j]=Ray(a-9,.31f);v[j+1]=Ray(a,.18f);
                    v[j+2]=Ray(a+9,.31f);v[j+3]=Ray(a,i%3==0?1:.62f);
                }else{
                    float t=(float)i/n,u=(float)(i+1)/n;
                    v[j]=Arc(t,0);v[j+1]=Arc(u,0);v[j+2]=Arc(u,.085f);v[j+3]=Arc(t,.085f);
                }
                int k=i*12;
                tri[k]=j;tri[k+1]=j+1;tri[k+2]=j+2;tri[k+3]=j;tri[k+4]=j+2;tri[k+5]=j+3;
                for(int q=0;q<6;q++)tri[k+6+q]=tri[k+5-q];
            }
            var m=new Mesh{name=star?"Rozbłysk":"Ostrze sierpa"};
            var uv=new Vector2[v.Length];
            for(int i=0;i<v.Length;i++)uv[i]=new Vector2(.5f+.5f*v[i].x,.5f+.5f*v[i].y);
            m.vertices=v;m.uv=uv;m.triangles=tri;
            var normals=new Vector3[v.Length];for(int i=0;i<v.Length;i++)normals[i]=Vector3.back;
            m.normals=normals;m.RecalculateTangents();m.RecalculateBounds();return m;
        }
        static Mesh Annulus()
        {
            const int n=48;var mesh=new Mesh{name="Ritual warning ring"};var v=new Vector3[n*2];var tri=new int[n*6];
            for(int i=0;i<n;i++){float a=i*2*Mathf.PI/n;Vector3 dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));v[i*2]=dir*.86f;v[i*2+1]=dir;}
            for(int i=0;i<n;i++){int a=i*2,b=((i+1)%n)*2;int k=i*6;tri[k]=a;tri[k+1]=b;tri[k+2]=a+1;tri[k+3]=a+1;tri[k+4]=b;tri[k+5]=b+1;}
            mesh.vertices=v;mesh.triangles=tri;mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        static Mesh Disk(float radius,int count)
        {
            var mesh=new Mesh{name="Round obsidian arena"};var v=new Vector3[count+1];var uv=new Vector2[count+1];var idx=new int[count*3];
            uv[0]=new Vector2(12,12);
            for(int i=0;i<count;i++){float a=i*Mathf.PI*2/count;v[i+1]=new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius);uv[i+1]=new Vector2(v[i+1].x*.49f+12,v[i+1].z*.49f+12);idx[i*3]=0;idx[i*3+1]=(i+1)%count+1;idx[i*3+2]=i+1;}
            mesh.vertices=v;mesh.uv=uv;mesh.triangles=idx;mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;
        }
        public GameObject MeshObject(Transform parent,string name,Mesh mesh,Material mat,Vector3 pos)
        {
            var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.localPosition=pos;
            g.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=g.AddComponent<MeshRenderer>();renderer.sharedMaterial=mat;renderer.shadowCastingMode=(mesh==SkullShell||mesh==SquidShell||mesh==SpiderShell||mesh==CentipedeShell||mesh==VeilShell||mesh==OracleShell||mesh==TideShell||mesh==BellPriestShell||mesh==ShatterlingShell)?UnityEngine.Rendering.ShadowCastingMode.On:UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;return g;
        }
        public GameObject Primitive(Transform parent,PrimitiveType type,string name,Material mat,Vector3 pos,Vector3 scale)
        {
            var g=GameObject.CreatePrimitive(type);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=scale;
            var col=g.GetComponent<Collider>();if(col){col.enabled=false;Destroy(col);}
            var r=g.GetComponent<Renderer>();r.sharedMaterial=mat;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;return g;
        }
        public static Light Glow(Transform t,Color color,float radius,float intensity)
        {
            var l=t.gameObject.AddComponent<Light>();l.type=LightType.Point;l.color=color;l.range=radius;l.intensity=intensity;l.shadows=LightShadows.None;l.bounceIntensity=0;l.renderMode=LightRenderMode.Auto;return l;
        }
        void OnDestroy(){for(int i=owned.Count-1;i>=0;i--)if(owned[i])Destroy(owned[i]);owned.Clear();}
    }
}
