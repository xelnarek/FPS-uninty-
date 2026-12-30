#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace EmberArena.Editor
{
    public sealed class ArenaTextureImport:AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if(!assetPath.StartsWith("Assets/Resources/ArenaStone")&&!assetPath.StartsWith("Assets/Resources/RelicSkull")&&!assetPath.StartsWith("Assets/Resources/ElderMetal"))return;
            var t=(TextureImporter)assetImporter;
            t.textureType=assetPath.Contains("Normal")?TextureImporterType.NormalMap:TextureImporterType.Default;
            t.mipmapEnabled=true;t.filterMode=FilterMode.Trilinear;t.wrapMode=TextureWrapMode.Repeat;t.anisoLevel=4;
            t.maxTextureSize=assetPath.StartsWith("Assets/Resources/ArenaStone")?512:1024;t.textureCompression=TextureImporterCompression.Compressed;
        }
    }
    public static class ArenaBuild
    {
        const string ScenePath="Assets/Scenes/Arena.unity";
        [MenuItem("Tools/Ember Arena/Setup arena scene")]
        public static void Setup()
        {
            if(!File.Exists(ScenePath)) { Directory.CreateDirectory("Assets/Scenes");var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);EditorSceneManager.SaveScene(scene,ScenePath); }
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
            PlayerSettings.productName="Ember Abyss";PlayerSettings.companyName="Xelnarek";
            PlayerSettings.bundleVersion="1.26.0";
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
                    foreach(string name in new[]{"Standard","Diffuse","Sprites/Default","UI/Default","Unlit/Color"}){
                        var shader=Shader.Find(name);if(!shader)continue;bool found=false;
                        for(int i=0;i<shaders.arraySize;i++)if(shaders.GetArrayElementAtIndex(i).objectReferenceValue==shader){found=true;break;}
                        if(!found){int i=shaders.arraySize;shaders.InsertArrayElementAtIndex(i);shaders.GetArrayElementAtIndex(i).objectReferenceValue=shader;}
                    }
                    settings.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            Directory.CreateDirectory("Assets/Resources");
            foreach(string path in new[]{"Assets/Resources/RelicSkullColor.jpg","Assets/Resources/RelicSkullNormal.jpg","Assets/Resources/ElderMetal.jpg","Assets/Resources/ElderMetalNormal.jpg"}){
                var tex=AssetImporter.GetAtPath(path) as TextureImporter;if(!tex)continue;
                var type=path.Contains("Normal")?TextureImporterType.NormalMap:TextureImporterType.Default;
                if(tex.textureType!=type||tex.maxTextureSize!=1024||!tex.mipmapEnabled||tex.filterMode!=FilterMode.Trilinear){tex.textureType=type;tex.maxTextureSize=1024;tex.mipmapEnabled=true;tex.filterMode=FilterMode.Trilinear;tex.wrapMode=TextureWrapMode.Repeat;tex.textureCompression=TextureImporterCompression.Compressed;tex.SaveAndReimport();}
            }
            var anchor=AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/ArenaShaderAnchor.mat");
            if(!anchor){
                Shader standard=Shader.Find("Standard");
                if(!standard)throw new BuildFailedException("Built-in Standard shader not found.");
                anchor=new Material(standard);AssetDatabase.CreateAsset(anchor,"Assets/Resources/ArenaShaderAnchor.mat");
            }
            anchor.EnableKeyword("_EMISSION");anchor.EnableKeyword("_NORMALMAP");anchor.SetTexture("_BumpMap",Resources.Load<Texture2D>("ArenaStoneNormal"));anchor.SetColor("_EmissionColor",Color.white);EditorUtility.SetDirty(anchor);
            AssetDatabase.SaveAssets();
        }
        static void Build(BuildTarget target,string path)
        {
            Setup();string parent=Path.GetDirectoryName(path);if(!string.IsNullOrEmpty(parent))Directory.CreateDirectory(parent);
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName=path,target=target,options=BuildOptions.None});
            if(report.summary.result!=BuildResult.Succeeded)throw new BuildFailedException("Arena build: "+report.summary.result+" / errors "+report.summary.totalErrors);
            Debug.Log("VERIFIED BUILD "+target+" "+path+" bytes="+report.summary.totalSize);
        }
        [MenuItem("Tools/Ember Arena/Build Windows portable")]
        public static void Windows()
        {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone,"com.xelnarek.emberabyss");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
            Build(BuildTarget.StandaloneWindows64,"Builds/Windows/EmberAbyss.exe");
        }
        [MenuItem("Tools/Ember Arena/Build Android APK")]
        public static void Android()
        {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.xelnarek.emberabyss");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.bundleVersionCode=43;PlayerSettings.Android.useCustomKeystore=false;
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
