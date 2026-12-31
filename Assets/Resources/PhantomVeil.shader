Shader "Ember/PhantomVeil" {
 Properties { _Fade ("Opacity", Range(0,1)) = 0 _Ink ("Ink", Float) = 0 }
 // URP pass port; retain the original Built-in subshader exactly for rollback.
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline"  "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
 Pass { Name "EmberURP" Tags { "LightMode"="SRPDefaultUnlit" }
  ZWrite Off ZTest LEqual Cull Back Blend SrcAlpha OneMinusSrcAlpha
  HLSLPROGRAM
  #pragma vertex vert
  #pragma fragment frag
 #pragma target 3.0
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  CBUFFER_START(UnityPerMaterial)
  float _Fade, _Ink;
  CBUFFER_END
  struct app { float4 vertex:POSITION; float3 normal:NORMAL; };
  struct screen { float4 pos:SV_POSITION; float3 normal:TEXCOORD0; float3 world:TEXCOORD1; };
  screen vert(app v) {
    screen o;
    float3 distorted=v.vertex.xyz;distorted.x+=sin(v.vertex.y*11+_Time.y*2.7)*.055*(1-_Ink);
    o.pos=TransformObjectToHClip(distorted);
    o.normal=TransformObjectToWorldNormal(v.normal);
    o.world=TransformObjectToWorld(v.vertex.xyz);
    return o;
  }
  half4 frag(screen i):SV_Target {
    half rim=1-saturate(abs(dot(normalize(i.normal),normalize(GetCameraPositionWS()-i.world))));
    rim=rim*rim;
    half bands=.81+.12*sin(i.world.y*17+_Time.y*1.6);
    half3 rgb=lerp(half3(.025,.013,.043),half3(.53,.46,.66),rim);
    rgb=lerp(rgb,lerp(half3(.008,.003,.018),half3(.24,.11,.34),rim),_Ink);
    return half4(rgb,saturate((.27+.58*rim)*bands*_Fade));
  }
  ENDHLSL
 }
 }

 SubShader {
 Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
 Pass {
  ZWrite Off ZTest LEqual Cull Back Blend SrcAlpha OneMinusSrcAlpha
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
  float _Fade, _Ink;
  struct app { float4 vertex:POSITION; float3 normal:NORMAL; };
  struct screen { float4 pos:SV_POSITION; float3 normal:TEXCOORD0; float3 world:TEXCOORD1; };
  screen vert(app v) {
    screen o;
    float4 distorted=v.vertex;distorted.x+=sin(v.vertex.y*11+_Time.y*2.7)*.055*(1-_Ink);
    o.pos=UnityObjectToClipPos(distorted);
    o.normal=UnityObjectToWorldNormal(v.normal);
    o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    return o;
  }
  fixed4 frag(screen i):SV_Target {
    half rim=1-saturate(abs(dot(normalize(i.normal),normalize(_WorldSpaceCameraPos-i.world))));
    rim=rim*rim;
    half bands=.81+.12*sin(i.world.y*17+_Time.y*1.6);
    half3 rgb=lerp(half3(.025,.013,.043),half3(.53,.46,.66),rim);
    rgb=lerp(rgb,lerp(half3(.008,.003,.018),half3(.24,.11,.34),rim),_Ink);
    return fixed4(rgb,saturate((.27+.58*rim)*bands*_Fade));
  }
  ENDCG
 }
 }
 Fallback Off
}
