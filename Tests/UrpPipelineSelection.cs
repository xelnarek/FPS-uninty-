// Temporary assignment in the disposable editor, restored even if the contract fails.
var beforeGraphics=UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline;
var beforeQuality=UnityEngine.QualitySettings.renderPipeline;
var target=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>("Assets/Graphics/EmberURP.asset");
if(target==null)throw new System.Exception("URP asset missing");
var stale=new UnityEngine.Material(UnityEngine.Shader.Find("Standard"));
try {
    UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline=target;
    UnityEngine.QualitySettings.renderPipeline=null;
    if(!EmberArena.ArenaMaterialPipeline.IsUniversal)throw new System.Exception("Active pipeline is not URP");
    if(EmberArena.ArenaMaterialPipeline.MatchesLit(stale))throw new System.Exception("URP accepted old Standard anchor");
    if(EmberArena.ArenaMaterialPipeline.LitShader(stale).name!="Universal Render Pipeline/Lit")throw new System.Exception("URP Lit selection failed");
    if(EmberArena.ArenaMaterialPipeline.UnlitShader().name!="Universal Render Pipeline/Unlit")throw new System.Exception("URP Unlit selection failed");
    return new {status="PASS",checks=4,pipeline="URP temporary",restored=true};
} finally { UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline=beforeGraphics;UnityEngine.QualitySettings.renderPipeline=beforeQuality;UnityEngine.Object.DestroyImmediate(stale); }
