using UnityEngine;
using UnityEngine.Rendering;

namespace EmberArena
{
    // Shared names for the two renderers. URP keeps legacy hidden properties,
    // but lighting reads _Smoothness, not _Glossiness.
    public static class ArenaMaterialPipeline
    {
        public const string UrpLit="Universal Render Pipeline/Lit";
        public const string UrpUnlit="Universal Render Pipeline/Unlit";
        public static bool IsUniversal => GraphicsSettings.currentRenderPipeline!=null && GraphicsSettings.currentRenderPipeline.GetType().FullName=="UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset";
        public static bool IsUniversalMaterial(Material material)=>material&&material.shader&&material.shader.name.StartsWith("Universal Render Pipeline/",System.StringComparison.Ordinal);
        public static bool MatchesLit(Material material)=>material&&material.shader&&(IsUniversal?material.shader.name==UrpLit:material.shader.name=="Standard");
        public static Shader LitShader(Material anchor=null)
        {
            if(MatchesLit(anchor))return anchor.shader;
            if(IsUniversal)return Shader.Find(UrpLit);
            return Shader.Find("Standard")??Shader.Find("Diffuse")??Shader.Find("Sprites/Default");
        }
        public static Shader UnlitShader()=>IsUniversal?Shader.Find(UrpUnlit):Shader.Find("Unlit/Color")??Shader.Find("Sprites/Default");
        public static void SetBaseColor(Material material,Color color)
        {
            if(material.HasProperty("_BaseColor"))material.SetColor("_BaseColor",color);
            else if(material.HasProperty("_Color"))material.SetColor("_Color",color);
        }
        public static void SetSmoothness(Material material,float value)
        {
            if(material.HasProperty("_Smoothness"))material.SetFloat("_Smoothness",value);
            else if(material.HasProperty("_Glossiness"))material.SetFloat("_Glossiness",value);
        }
        public static float GetSmoothness(Material material)=>material.HasProperty("_Smoothness")?material.GetFloat("_Smoothness"):material.HasProperty("_Glossiness")?material.GetFloat("_Glossiness"):0f;
        public static void ApplyPackedSurface(Material material,Texture packed,float smoothness,float occlusion)
        {
            material.SetTexture("_MetallicGlossMap",packed);material.SetTexture("_OcclusionMap",packed);
            material.SetFloat("_OcclusionStrength",occlusion);
            if(IsUniversalMaterial(material)){material.DisableKeyword("_METALLICGLOSSMAP");material.EnableKeyword("_METALLICSPECGLOSSMAP");SetSmoothness(material,smoothness);}
            else{material.DisableKeyword("_METALLICSPECGLOSSMAP");material.EnableKeyword("_METALLICGLOSSMAP");material.SetFloat("_GlossMapScale",smoothness);}
        }
        public static void DisableEnvironmentReflections(Material material)
        {
            if(IsUniversalMaterial(material)){if(material.HasProperty("_EnvironmentReflections"))material.SetFloat("_EnvironmentReflections",0f);material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");}
            else{if(material.HasProperty("_GlossyReflections"))material.SetFloat("_GlossyReflections",0f);material.EnableKeyword("_GLOSSYREFLECTIONS_OFF");}
        }
    }
}
