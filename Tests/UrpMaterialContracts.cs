// Run inside the live Unity project: unity command script eval --file Tests/UrpMaterialContracts.cs
var builtIn=new UnityEngine.Material(UnityEngine.Shader.Find("Standard"));
var urp=new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit"));
var packed=new UnityEngine.Texture2D(2,2);
int checks=0;
void Check(bool ok,string name){if(!ok)throw new System.Exception("Material contract: "+name);checks++;}
try{
    var tint=new UnityEngine.Color(.2f,.4f,.7f,1f);
    EmberArena.ArenaMaterialPipeline.SetBaseColor(builtIn,tint);
    EmberArena.ArenaMaterialPipeline.SetBaseColor(urp,tint);
    Check(builtIn.GetColor("_Color")==tint,"Built-in visible tint");
    Check(urp.GetColor("_BaseColor")==tint,"URP visible tint");
    EmberArena.ArenaMaterialPipeline.SetSmoothness(builtIn,.15f);
    EmberArena.ArenaMaterialPipeline.SetSmoothness(urp,.15f);
    Check(UnityEngine.Mathf.Abs(builtIn.GetFloat("_Glossiness")-.15f)<.001f,"Built-in smoothness");
    Check(UnityEngine.Mathf.Abs(urp.GetFloat("_Smoothness")-.15f)<.001f,"URP physical smoothness");
    Check(UnityEngine.Mathf.Abs(EmberArena.ArenaMaterialPipeline.GetSmoothness(urp)-.15f)<.001f,"Read active URP smoothness");
    Check(UnityEngine.Mathf.Abs(EmberArena.ArenaMaterialPipeline.GetSmoothness(builtIn)-.15f)<.001f,"Read active Built-in smoothness");
    EmberArena.ArenaMaterialPipeline.ApplyPackedSurface(builtIn,packed,.42f,.7f);
    EmberArena.ArenaMaterialPipeline.ApplyPackedSurface(urp,packed,.42f,.7f);
    Check(builtIn.GetTexture("_MetallicGlossMap")==packed&&builtIn.GetTexture("_OcclusionMap")==packed,"Built-in packed maps");
    Check(urp.GetTexture("_MetallicGlossMap")==packed&&urp.GetTexture("_OcclusionMap")==packed,"URP packed maps");
    Check(builtIn.IsKeywordEnabled("_METALLICGLOSSMAP")&&!builtIn.IsKeywordEnabled("_METALLICSPECGLOSSMAP"),"Built-in packed keyword");
    Check(urp.IsKeywordEnabled("_METALLICSPECGLOSSMAP")&&!urp.IsKeywordEnabled("_METALLICGLOSSMAP"),"URP packed keyword");
    Check(UnityEngine.Mathf.Abs(builtIn.GetFloat("_GlossMapScale")-.42f)<.001f,"Built-in packed scale");
    Check(UnityEngine.Mathf.Abs(urp.GetFloat("_Smoothness")-.42f)<.001f,"URP packed scale");
    Check(UnityEngine.Mathf.Abs(builtIn.GetFloat("_OcclusionStrength")-.7f)<.001f&&UnityEngine.Mathf.Abs(urp.GetFloat("_OcclusionStrength")-.7f)<.001f,"Occlusion strengths");
    EmberArena.ArenaMaterialPipeline.DisableEnvironmentReflections(builtIn);
    EmberArena.ArenaMaterialPipeline.DisableEnvironmentReflections(urp);
    Check(builtIn.IsKeywordEnabled("_GLOSSYREFLECTIONS_OFF"),"Built-in environment reflection disable");
    Check(urp.IsKeywordEnabled("_ENVIRONMENTREFLECTIONS_OFF"),"URP environment reflection disable");
    if(!EmberArena.ArenaMaterialPipeline.IsUniversal){Check(EmberArena.ArenaMaterialPipeline.LitShader(urp).name=="Standard","Built-in rejects wrong URP anchor");Check(EmberArena.ArenaMaterialPipeline.UnlitShader().name=="Unlit/Color","Built-in unlit selection");}
    else{Check(EmberArena.ArenaMaterialPipeline.LitShader(builtIn).name=="Universal Render Pipeline/Lit","URP rejects wrong Built-in anchor");Check(EmberArena.ArenaMaterialPipeline.UnlitShader().name=="Universal Render Pipeline/Unlit","URP unlit selection");}
    return new { status="PASS",checks,pipeline=EmberArena.ArenaMaterialPipeline.IsUniversal?"URP":"Built-in"};
} finally { UnityEngine.Object.DestroyImmediate(builtIn); UnityEngine.Object.DestroyImmediate(urp); UnityEngine.Object.DestroyImmediate(packed); }
