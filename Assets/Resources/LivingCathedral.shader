Shader "Ember/LivingCathedral" {
 Properties { _Phase ("Pulse phase", Float)=0 _Attention ("Attention", Range(0,1))=.42 }
 // URP pass port; retain the original Built-in subshader exactly for rollback.
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline"  "Queue"="Geometry" "RenderType"="Opaque" }
 Pass { Name "EmberURP" Tags { "LightMode"="SRPDefaultUnlit" }
  ZWrite On Cull Off
  HLSLPROGRAM
  #pragma vertex vert
  #pragma fragment frag
 #pragma target 3.0
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  CBUFFER_START(UnityPerMaterial)
  half _Phase, _Attention;
  CBUFFER_END
  struct app { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; };
  struct screen { float4 pos:SV_POSITION; half3 normal:TEXCOORD0; half2 uv:TEXCOORD1; };
  screen vert(app v) {
    screen o;
    half pulse=.5+.5*sin(v.uv.x*13-_Phase*2+v.uv.y);
    v.vertex.xyz+=v.normal*(pulse*.045);
    o.pos=TransformObjectToHClip(v.vertex.xyz);
    o.normal=TransformObjectToWorldNormal(v.normal);o.uv=v.uv;
    return o;
  }
  half4 frag(screen i):SV_Target {
    half pulse=.5+.5*sin(i.uv.x*13-_Phase*2+i.uv.y);
    pulse=pulse*pulse*pulse;
    half ridge=.78+.22*sin(i.uv.x*48+i.uv.y);
    half light=.55+.45*saturate(dot(normalize(i.normal),normalize(half3(.35,.8,.42))));
    half3 baseColor=half3(.12,.023,.047)*ridge*light;
    half3 vein=lerp(half3(.47,.055,.085),half3(.65,.21,.105),_Attention);
    return half4(baseColor+vein*(.19+_Attention*.8)*pulse,1);
  }
  ENDHLSL
 }
 }

 SubShader {
 Tags { "Queue"="Geometry" "RenderType"="Opaque" }
 Pass {
  ZWrite On Cull Off
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
  half _Phase, _Attention;
  struct app { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; };
  struct screen { float4 pos:SV_POSITION; half3 normal:TEXCOORD0; half2 uv:TEXCOORD1; };
  screen vert(app v) {
    screen o;
    half pulse=.5+.5*sin(v.uv.x*13-_Phase*2+v.uv.y);
    v.vertex.xyz+=v.normal*(pulse*.045);
    o.pos=UnityObjectToClipPos(v.vertex);
    o.normal=UnityObjectToWorldNormal(v.normal);o.uv=v.uv;
    return o;
  }
  fixed4 frag(screen i):SV_Target {
    half pulse=.5+.5*sin(i.uv.x*13-_Phase*2+i.uv.y);
    pulse=pulse*pulse*pulse;
    half ridge=.78+.22*sin(i.uv.x*48+i.uv.y);
    half light=.55+.45*saturate(dot(normalize(i.normal),normalize(half3(.35,.8,.42))));
    half3 baseColor=half3(.12,.023,.047)*ridge*light;
    half3 vein=lerp(half3(.47,.055,.085),half3(.65,.21,.105),_Attention);
    return fixed4(baseColor+vein*(.19+_Attention*.8)*pulse,1);
  }
  ENDCG
 }
 }
 Fallback Off
}
