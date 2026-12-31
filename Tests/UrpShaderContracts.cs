// Real GPU samples; temporary camera, quad, materials and URP assignment are removed/restored.
var oldGraphics=UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline;
var oldQuality=UnityEngine.QualitySettings.renderPipeline;
var oldSky=UnityEngine.RenderSettings.skybox;
var oldActive=UnityEngine.RenderTexture.active;
var oldContactAtmosphere=UnityEngine.Shader.GetGlobalVector("_EmberContactAtmosphere");
var target=UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>("Assets/Graphics/EmberURP.asset");
var names=new[]{"UI/EmberAbyss/CinematicGrade","Ember/AbyssHorizon","Ember/ContactShadow","Ember/Knell","Ember/LivingCathedral","Ember/PhantomVeil","Ember/UndertowFog","Ember/WatcherSkin"};
var failures=new System.Collections.Generic.List<string>();var results=new System.Collections.Generic.List<string>();
UnityEngine.GameObject cameraObject=null,quad=null;UnityEngine.RenderTexture rt=null;UnityEngine.Texture2D pixels=null;
try {
    UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline=target;UnityEngine.QualitySettings.renderPipeline=null;
    if(!EmberArena.ArenaMaterialPipeline.IsUniversal)throw new System.Exception("URP test selection failed");
    cameraObject=new UnityEngine.GameObject("Temporary URP QA camera");cameraObject.hideFlags=UnityEngine.HideFlags.HideAndDontSave;
    var camera=cameraObject.AddComponent<UnityEngine.Camera>();camera.enabled=false;camera.transform.position=new UnityEngine.Vector3(0,0,-3);camera.orthographic=true;camera.orthographicSize=.85f;camera.aspect=1;camera.nearClipPlane=.1f;camera.farClipPlane=50;camera.cullingMask=1<<30;camera.clearFlags=UnityEngine.CameraClearFlags.SolidColor;camera.backgroundColor=new UnityEngine.Color(.34f,.38f,.44f,1);camera.allowHDR=false;camera.allowMSAA=false;
    quad=UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Quad);quad.hideFlags=UnityEngine.HideFlags.HideAndDontSave;quad.layer=30;quad.transform.position=UnityEngine.Vector3.zero;quad.transform.localScale=UnityEngine.Vector3.one*1.35f;
    var mesh=quad.GetComponent<UnityEngine.MeshFilter>().mesh;var vertexColors=new UnityEngine.Color[mesh.vertexCount];for(int i=0;i<vertexColors.Length;i++)vertexColors[i]=UnityEngine.Color.white;mesh.colors=vertexColors;
    var rend=quad.GetComponent<UnityEngine.Renderer>();rend.enabled=false;
    rt=new UnityEngine.RenderTexture(64,64,24,UnityEngine.RenderTextureFormat.ARGB32);rt.Create();pixels=new UnityEngine.Texture2D(64,64,UnityEngine.TextureFormat.RGBA32,false);
    var req=new UnityEngine.Rendering.RenderPipeline.StandardRequest{destination=rt};
    await System.Threading.Tasks.Task.Delay(500);
    UnityEngine.Color Sample(){if(!UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(camera,req))throw new System.Exception("Render request unsupported");camera.SubmitRenderRequest(req);UnityEngine.RenderTexture.active=rt;pixels.ReadPixels(new UnityEngine.Rect(0,0,64,64),0,0);pixels.Apply();return pixels.GetPixel(32,32);}
    var baseline=Sample();
    UnityEngine.Shader.SetGlobalVector("_EmberContactAtmosphere",UnityEngine.Vector4.zero);
    foreach(var name in names){
        var shader=UnityEngine.Shader.Find(name);if(shader==null){failures.Add(name+": missing");continue;}
        var material=new UnityEngine.Material(shader);
        try{
            var tagId=new UnityEngine.Rendering.ShaderTagId("RenderPipeline");var tag=shader.FindSubshaderTagValue(0,tagId).name;
            if(shader.subshaderCount<2||tag!="UniversalPipeline"||shader.FindSubshaderTagValue(1,tagId).name!="")failures.Add(name+": dual renderer contract failed");
            if(material.HasProperty("_Opacity"))material.SetFloat("_Opacity",.8f);if(material.HasProperty("_Fade"))material.SetFloat("_Fade",.9f);if(material.HasProperty("_Color"))material.SetColor("_Color",new UnityEngine.Color(1,.7f,.4f,1));
            if(material.HasProperty("_MainTex"))material.SetTexture("_MainTex",UnityEngine.Texture2D.whiteTexture);if(material.HasProperty("_Tide"))material.SetFloat("_Tide",.4f);
            if(name=="Ember/AbyssHorizon"){rend.enabled=false;UnityEngine.RenderSettings.skybox=material;camera.clearFlags=UnityEngine.CameraClearFlags.Skybox;}
            else{camera.clearFlags=UnityEngine.CameraClearFlags.SolidColor;rend.sharedMaterial=material;rend.enabled=true;}
            UnityEditor.ShaderUtil.CompilePass(material,0,true);
            var center=Sample();
            if(name=="UI/EmberAbyss/CinematicGrade"){material.EnableKeyword("EMBER_DESKTOP_GLOW");material.SetFloat("_BloomStrength",.12f);UnityEditor.ShaderUtil.CompilePass(material,0,true);var glow=Sample();if(glow.r>.9f&&glow.b>.9f&&glow.g<.1f)failures.Add(name+": pink desktop variant");}
            if(name=="UI/EmberAbyss/CinematicGrade"){
                material.DisableKeyword("EMBER_DESKTOP_GLOW");material.SetFloat("_BloomStrength",0);material.EnableKeyword("EMBER_SURFACE_DETAIL");material.SetFloat("_SurfaceDetail",.26f);
                UnityEditor.ShaderUtil.CompilePass(material,0,true);var detail=Sample();
                if(detail.r>.9f&&detail.b>.9f&&detail.g<.1f)failures.Add(name+": pink surface detail variant");
                if(UnityEngine.Mathf.Abs(detail.r-center.r)+UnityEngine.Mathf.Abs(detail.g-center.g)+UnityEngine.Mathf.Abs(detail.b-center.b)>.04f)failures.Add(name+": flat detail sample changed");
            }
            if(name=="Ember/ContactShadow"){
                UnityEngine.Shader.SetGlobalVector("_EmberContactAtmosphere",new UnityEngine.Vector4(.75f,1,1,0));
                var fogged=Sample();UnityEngine.Shader.SetGlobalVector("_EmberContactAtmosphere",UnityEngine.Vector4.zero);
                float close=UnityEngine.Mathf.Abs(center.r-baseline.r)+UnityEngine.Mathf.Abs(center.g-baseline.g)+UnityEngine.Mathf.Abs(center.b-baseline.b);
                float distant=UnityEngine.Mathf.Abs(fogged.r-baseline.r)+UnityEngine.Mathf.Abs(fogged.g-baseline.g)+UnityEngine.Mathf.Abs(fogged.b-baseline.b);
                if(close<.025f||distant>close*.20f)failures.Add(name+": fog attenuation missing");
            }
            if(material.GetTag("RenderPipeline",false,"")!="UniversalPipeline"||material.FindPass("EmberURP")!=0)failures.Add(name+": URP pass not selected after actual render");
            foreach(var msg in UnityEditor.ShaderUtil.GetShaderMessages(shader))if(msg.severity.ToString()=="Error")failures.Add(name+": "+msg.message);
            if(UnityEditor.ShaderUtil.ShaderHasError(shader))failures.Add(name+": shader compile error");
            if(center.r>.9f&&center.b>.9f&&center.g<.1f)failures.Add(name+": error magenta");
            if(UnityEngine.Mathf.Abs(center.r-baseline.r)+UnityEngine.Mathf.Abs(center.g-baseline.g)+UnityEngine.Mathf.Abs(center.b-baseline.b)<.025f)failures.Add(name+": no visible center sample");
            results.Add(name+" tag="+tag+" center="+center.ToString());
        }finally{rend.enabled=false;UnityEngine.RenderSettings.skybox=oldSky;UnityEngine.Object.DestroyImmediate(material);}
    }
    return new {status=failures.Count==0?"PASS":"FAIL",checks=names.Length,device=UnityEngine.SystemInfo.graphicsDeviceType.ToString(),baseline=baseline.ToString(),failures=failures.ToArray(),results=results.ToArray()};
} finally { UnityEngine.Shader.SetGlobalVector("_EmberContactAtmosphere",oldContactAtmosphere);UnityEngine.RenderSettings.skybox=oldSky;UnityEngine.RenderTexture.active=oldActive;if(pixels!=null)UnityEngine.Object.DestroyImmediate(pixels);if(rt!=null){rt.Release();UnityEngine.Object.DestroyImmediate(rt);}if(quad!=null)UnityEngine.Object.DestroyImmediate(quad);if(cameraObject!=null)UnityEngine.Object.DestroyImmediate(cameraObject);UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline=oldGraphics;UnityEngine.QualitySettings.renderPipeline=oldQuality; }
