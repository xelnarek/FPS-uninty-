#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
#if UNITY_ANDROID
using UnityEditor.Android;
#endif
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace EmberArena.Editor
{
    public sealed class ArenaTextureImport:AssetPostprocessor
    {
        // Apply platform formats to checked-in 3D surface textures only.
        internal static bool IsSurface(string path){
            return path.StartsWith("Assets/Art/MaterialLibrary/",StringComparison.Ordinal)||
                path.StartsWith("Assets/Resources/BlenderWorld/",StringComparison.Ordinal)||
                path.StartsWith("Assets/Resources/BlenderEnemies/",StringComparison.Ordinal)||
                path.StartsWith("Assets/Resources/BlenderRitual/",StringComparison.Ordinal);
        }
        internal static bool ConfigureSurface(TextureImporter t,string path){
            if(!IsSurface(path))return false;
            bool normal=t.textureType==TextureImporterType.NormalMap;
            // POM maps stay resident together; distant world meshes stream.
            bool stream=path.StartsWith("Assets/Resources/BlenderWorld/",StringComparison.Ordinal);
            bool changed=false;
            if(!t.mipmapEnabled){t.mipmapEnabled=true;changed=true;}
            if(t.streamingMipmaps!=stream){t.streamingMipmaps=stream;changed=true;}
            if(t.filterMode!=FilterMode.Trilinear){t.filterMode=FilterMode.Trilinear;changed=true;}
            int desktop=Mathf.Clamp(t.maxTextureSize,256,2048);
            int mobile=Mathf.Min(desktop,path.EndsWith("WetBasalt_Height.png",StringComparison.Ordinal)?256:1024);
            var formats=new[]{normal?TextureImporterFormat.BC5:TextureImporterFormat.BC7,TextureImporterFormat.ASTC_6x6};
            var names=new[]{"Standalone","Android"};
            for(int i=0;i<names.Length;i++){
                var p=t.GetPlatformTextureSettings(names[i]);int size=i==0?desktop:mobile;
                if(p.overridden&&p.format==formats[i]&&p.maxTextureSize==size&&p.textureCompression==TextureImporterCompression.Compressed&&p.compressionQuality==100)continue;
                p.name=names[i];p.overridden=true;p.format=formats[i];p.maxTextureSize=size;p.textureCompression=TextureImporterCompression.Compressed;p.compressionQuality=100;
                t.SetPlatformTextureSettings(p);changed=true;
            }
            return changed;
        }
        void OnPreprocessTexture()
        {
            if(IsSurface(assetPath)){ConfigureSurface((TextureImporter)assetImporter,assetPath);return;}
            if(!assetPath.StartsWith("Assets/Resources/ArenaStone")&&!assetPath.StartsWith("Assets/Resources/RelicSkull")&&!assetPath.StartsWith("Assets/Resources/ElderMetal"))return;
            var t=(TextureImporter)assetImporter;
            t.textureType=assetPath.Contains("Normal")?TextureImporterType.NormalMap:TextureImporterType.Default;
            t.mipmapEnabled=true;t.filterMode=FilterMode.Trilinear;t.wrapMode=TextureWrapMode.Repeat;t.anisoLevel=4;
            t.maxTextureSize=assetPath.StartsWith("Assets/Resources/ArenaStone")?512:assetPath.Contains("RelicSkull")?2048:1024;t.textureCompression=TextureImporterCompression.Compressed;
            if(assetPath.Contains("RelicSkull")){
                var mobile=t.GetPlatformTextureSettings("Android");mobile.name="Android";mobile.overridden=true;mobile.maxTextureSize=1024;mobile.format=TextureImporterFormat.Automatic;mobile.textureCompression=TextureImporterCompression.Compressed;t.SetPlatformTextureSettings(mobile);
            }
        }
    }
#if UNITY_ANDROID
    // Unity supplies the unityLibrary module directory. The launcher manifest
    // has highest merge priority and explicitly drops only INTERNET from any dependency.
    public sealed class ArenaOfflineAndroidBuild : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder=>int.MaxValue;
        public void OnPostGenerateGradleAndroidProject(string path){
            var dir=new DirectoryInfo(Path.GetFullPath(path));var library=dir.FullName;var parent=dir.Parent;
            if(!string.Equals(dir.Name,"unityLibrary",StringComparison.Ordinal)||parent==null)throw new BuildFailedException("Unexpected Android Gradle project path");
            var libManifest=Path.Combine(library,"src","main","AndroidManifest.xml");
            var appManifest=Path.Combine(parent.FullName,"launcher","src","main","AndroidManifest.xml");
            if(!File.Exists(libManifest)||!File.Exists(appManifest))throw new BuildFailedException("Missing generated Android manifest");
            File.WriteAllText(libManifest,OfflineAndroidManifest.Enforce(File.ReadAllText(libManifest),false));
            File.WriteAllText(appManifest,OfflineAndroidManifest.Enforce(File.ReadAllText(appManifest),true));
            Debug.Log("EMBER OFFLINE MANIFEST: INTERNET removed from generated library and forbidden in launcher merge");
        }
    }
#endif
    public static class ArenaBuild
    {
        const string ScenePath="Assets/Scenes/Arena.unity";
        [MenuItem("Tools/Ember Arena/Setup arena scene")]
        public static void Setup()
        {
            if(!File.Exists(ScenePath)) { Directory.CreateDirectory("Assets/Scenes");var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);EditorSceneManager.SaveScene(scene,ScenePath); }
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
            PlayerSettings.productName="Ember Abyss";PlayerSettings.companyName="Xelnarek";
            PlayerSettings.bundleVersion="1.61.0";
            PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait=false;PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
            PlayerSettings.allowedAutorotateToLandscapeLeft=true;PlayerSettings.allowedAutorotateToLandscapeRight=true;
            PlayerSettings.runInBackground=false;PlayerSettings.fullScreenMode=FullScreenMode.FullScreenWindow;
            // Keep shader variants available for materials created at runtime.
            var graphics=AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if(graphics.Length>0){
                var settings=new SerializedObject(graphics[0]);var shaders=settings.FindProperty("m_AlwaysIncludedShaders");
                if(shaders!=null&&shaders.isArray){
                    foreach(string name in (ArenaMaterialPipeline.IsUniversal?new[]{ArenaMaterialPipeline.UrpLit,ArenaMaterialPipeline.UrpUnlit,"Sprites/Default","UI/Default"}:new[]{"Standard","Diffuse","Sprites/Default","UI/Default","Unlit/Color"})){
                        var shader=Shader.Find(name);if(!shader)continue;bool found=false;
                        for(int i=0;i<shaders.arraySize;i++)if(shaders.GetArrayElementAtIndex(i).objectReferenceValue==shader){found=true;break;}
                        if(!found){int i=shaders.arraySize;shaders.InsertArrayElementAtIndex(i);shaders.GetArrayElementAtIndex(i).objectReferenceValue=shader;}
                    }
                    settings.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            Directory.CreateDirectory("Assets/Resources");
            // Recorded speech is kept as build source outside Assets; Unity assigns
            // import metadata locally and the player loads it by resource name.
            for(int i=6;i<12;i++){
                string source="SourceAudio/Lore/EmberLore"+i+".ogg",target="Assets/Resources/EmberLore"+i+".ogg";
                if(!File.Exists(source))throw new BuildFailedException("Missing offline narration: "+source);
                File.Copy(source,target,true);
                AssetDatabase.ImportAsset(target,ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
            }
            foreach(string path in new[]{"Assets/Resources/RelicSkullColor.jpg","Assets/Resources/RelicSkullNormal.jpg","Assets/Resources/ElderMetal.jpg","Assets/Resources/ElderMetalNormal.jpg"}){
                var tex=AssetImporter.GetAtPath(path) as TextureImporter;if(!tex)continue;
                var type=path.Contains("Normal")?TextureImporterType.NormalMap:TextureImporterType.Default;
                int size=path.Contains("RelicSkull")?2048:1024;var mobile=tex.GetPlatformTextureSettings("Android");
                bool needsMobile=path.Contains("RelicSkull")&&(!mobile.overridden||mobile.maxTextureSize!=1024);
                if(tex.textureType!=type||tex.maxTextureSize!=size||!tex.mipmapEnabled||tex.filterMode!=FilterMode.Trilinear||needsMobile){tex.textureType=type;tex.maxTextureSize=size;tex.mipmapEnabled=true;tex.filterMode=FilterMode.Trilinear;tex.wrapMode=TextureWrapMode.Repeat;tex.textureCompression=TextureImporterCompression.Compressed;if(needsMobile){mobile.name="Android";mobile.overridden=true;mobile.maxTextureSize=1024;mobile.format=TextureImporterFormat.Automatic;mobile.textureCompression=TextureImporterCompression.Compressed;tex.SetPlatformTextureSettings(mobile);}tex.SaveAndReimport();}
            }
            var anchor=AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/ArenaShaderAnchor.mat");
            if(!anchor){
                Shader standard=ArenaMaterialPipeline.LitShader();
                if(!standard)throw new BuildFailedException("Selected pipeline Lit shader not found.");
                anchor=new Material(standard);AssetDatabase.CreateAsset(anchor,"Assets/Resources/ArenaShaderAnchor.mat");
            }
            if(!ArenaMaterialPipeline.MatchesLit(anchor)){var current=ArenaMaterialPipeline.LitShader();if(!current)throw new BuildFailedException("Selected Lit shader not found.");anchor.shader=current;}
            anchor.EnableKeyword("_EMISSION");anchor.EnableKeyword("_NORMALMAP");anchor.SetTexture("_BumpMap",Resources.Load<Texture2D>("ArenaStoneNormal"));anchor.SetColor("_EmissionColor",Color.white);EditorUtility.SetDirty(anchor);
            foreach(var guid in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Art/MaterialLibrary","Assets/Resources/BlenderWorld","Assets/Resources/BlenderEnemies","Assets/Resources/BlenderRitual"})){
                string path=AssetDatabase.GUIDToAssetPath(guid);var tex=AssetImporter.GetAtPath(path) as TextureImporter;
                if(tex&&ArenaTextureImport.ConfigureSurface(tex,path))tex.SaveAndReimport();
            }
            Debug.Log("EMBER TEXTURE IMPORT: BC7/BC5 standalone; ASTC6x6 Android; distant world mip streaming.");
            // Keep the original PBR maps referenced by one build-generated material.
            // Their tracked import settings carry platform-specific texture limits.
            var basaltPath="Assets/Resources/OpenBasaltAnchor.mat";
            var basalt=AssetDatabase.LoadAssetAtPath<Material>(basaltPath);
            if(!basalt){
                var standard=ArenaMaterialPipeline.LitShader();
                if(!standard)throw new BuildFailedException("Selected pipeline Lit shader not found for basalt.");
                basalt=new Material(standard);AssetDatabase.CreateAsset(basalt,basaltPath);
            }
            if(!ArenaMaterialPipeline.MatchesLit(basalt)){var current=ArenaMaterialPipeline.LitShader();if(!current)throw new BuildFailedException("Selected Lit shader not found for basalt.");basalt.shader=current;}
            var albedo=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/MaterialLibrary/WetBasalt_Albedo.png");
            var normal=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/MaterialLibrary/WetBasalt_Normal.png");
            var packed=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/MaterialLibrary/WetBasalt_MetalAO_Smooth.png");
            if(!albedo||!normal||!packed)throw new BuildFailedException("Basalt PBR source maps are missing.");
            basalt.mainTexture=albedo;basalt.SetTexture("_BumpMap",normal);basalt.SetFloat("_BumpScale",.65f);basalt.EnableKeyword("_NORMALMAP");
            ArenaMaterialPipeline.ApplyPackedSurface(basalt,packed,.42f,.7f);
            var height=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/MaterialLibrary/WetBasalt_Height.png");
            if(!height||height.width<256||!basalt.HasProperty("_ParallaxMap"))throw new BuildFailedException("Matched basalt height map or URP parallax property missing.");
            basalt.SetTexture("_ParallaxMap",height);basalt.SetFloat("_Parallax",.026f);basalt.EnableKeyword("_PARALLAXMAP");
            EditorUtility.SetDirty(basalt);
            // One embedded Lit material, used on visible stone fragments and drowned arches.
            var ossifiedPath="Assets/Resources/OssifiedStoneAnchor.mat";
            var ossified=AssetDatabase.LoadAssetAtPath<Material>(ossifiedPath);
            if(!ossified){ossified=new Material(ArenaMaterialPipeline.LitShader());AssetDatabase.CreateAsset(ossified,ossifiedPath);}
            if(!ArenaMaterialPipeline.MatchesLit(ossified))ossified.shader=ArenaMaterialPipeline.LitShader();
            var ossifiedColor=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/MaterialLibrary/OssifiedStone_Albedo.png");
            var ossifiedNormal=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/MaterialLibrary/OssifiedStone_Normal.png");
            var ossifiedPacked=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/MaterialLibrary/OssifiedStone_MetalAO_Smooth.png");
            if(!ossifiedColor||!ossifiedNormal||!ossifiedPacked)throw new BuildFailedException("Missing ossified stone PBR maps");
            ossified.mainTexture=ossifiedColor;ossified.SetTexture("_BumpMap",ossifiedNormal);ossified.SetFloat("_BumpScale",.78f);ossified.EnableKeyword("_NORMALMAP");
            ArenaMaterialPipeline.SetBaseColor(ossified,new Color(.65f,.58f,.52f));ArenaMaterialPipeline.ApplyPackedSurface(ossified,ossifiedPacked,.42f,.85f);ArenaMaterialPipeline.SetSmoothness(ossified,.42f);ArenaMaterialPipeline.DisableEnvironmentReflections(ossified);EditorUtility.SetDirty(ossified);
            // Keep the post-processing variants in player builds even though the
            // active volume is configured at runtime for each quality preset.
            var postPath="Assets/Resources/EmberPostAnchor.asset";
            var post=AssetDatabase.LoadAssetAtPath<VolumeProfile>(postPath);
            if(!post){post=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(post,postPath);}
            if(!post.TryGet<Bloom>(out var bloom)){bloom=post.Add<Bloom>(true);AssetDatabase.AddObjectToAsset(bloom,post);}
            if(!post.TryGet<Tonemapping>(out var tone)){tone=post.Add<Tonemapping>(true);AssetDatabase.AddObjectToAsset(tone,post);}
            if(!post.TryGet<FilmGrain>(out var grain)){grain=post.Add<FilmGrain>(true);AssetDatabase.AddObjectToAsset(grain,post);}
            bloom.intensity.Override(.3f);tone.mode.Override(TonemappingMode.ACES);grain.intensity.Override(.08f);
            EditorUtility.SetDirty(bloom);EditorUtility.SetDirty(tone);EditorUtility.SetDirty(grain);EditorUtility.SetDirty(post);
            AssetDatabase.SaveAssets();
        }
        static void Build(BuildTarget target,string path)
        {
            Setup();string parent=Path.GetDirectoryName(path);if(!string.IsNullOrEmpty(parent))Directory.CreateDirectory(parent);
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName=path,target=target,options=BuildOptions.CompressWithLz4HC});
            if(report.summary.result!=BuildResult.Succeeded)throw new BuildFailedException("Arena build: "+report.summary.result+" / errors "+report.summary.totalErrors);
            Debug.Log("VERIFIED BUILD "+target+" "+path+" bytes="+report.summary.totalSize);
        }
        [MenuItem("Tools/Ember Arena/Build Windows portable")]
        public static void Windows()
        {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone,"com.xelnarek.emberabyss");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64,false);PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[]{UnityEngine.Rendering.GraphicsDeviceType.Direct3D11});
            Build(BuildTarget.StandaloneWindows64,"Builds/Windows/EmberAbyss.exe");
        }
        [MenuItem("Tools/Ember Arena/Build Android APK")]
        public static void Android()
        {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.xelnarek.emberabyss");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.bundleVersionCode=80;PlayerSettings.Android.useCustomKeystore=false;PlayerSettings.Android.forceInternetPermission=false;
            EditorUserBuildSettings.buildAppBundle=false;
            Build(BuildTarget.Android,"Builds/Android/EmberAbyss.apk");
        }
        [MenuItem("Tools/Ember Arena/Build WebGL (optional)")]
        public static void Web()
        {
            PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Disabled;
            Build(BuildTarget.WebGL,"Builds/WebGL");
        }
    }
}
#endif
