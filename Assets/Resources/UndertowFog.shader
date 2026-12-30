Shader "Ember/UndertowFog" {
 Properties { _MainTex ("Drifting salt", 2D) = "white" {} _Drift ("Drift", Float)=0 _Tide ("Tide", Float)=0 }
 // URP pass port; retain the original Built-in subshader exactly for rollback.
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline"  "Queue"="Transparent-20" "RenderType"="Transparent" "IgnoreProjector"="True" }
 Pass { Name "EmberURP" Tags { "LightMode"="SRPDefaultUnlit" }
  ZWrite Off ZTest LEqual Cull Off Blend SrcAlpha OneMinusSrcAlpha
  HLSLPROGRAM
  #pragma vertex vert
  #pragma fragment frag
 #pragma target 3.0
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
  CBUFFER_START(UnityPerMaterial)
  float _Drift, _Tide;
  CBUFFER_END
  struct app { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
  struct screen { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
  screen vert(app v) {
    screen o;
    o.pos=TransformObjectToHClip(v.vertex.xyz);
    o.uv=v.uv;
    return o;
  }
  half4 frag(screen i):SV_Target {
    half n=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv+float2(_Drift*.019,0)).r;
    half w=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv*float2(2.0,1.3)+float2(-_Drift*.03,_Drift*.011)).r;
    half mist=n*.68+w*.32;
    half bank=1-smoothstep(.22,.62,i.uv.y+.21*(.5-mist));
    half band=floor(saturate(mist)*9)*.125;
    half3 tint=lerp(half3(.014,.009,.038),half3(.057,.129,.15),band);
    tint+=_Tide*half3(.059,.004,.021);
    return half4(tint,bank*saturate(.64+.55*mist+_Tide*.14));
  }
  ENDHLSL
 }
 }

 SubShader {
 Tags { "Queue"="Transparent-20" "RenderType"="Transparent" "IgnoreProjector"="True" }
 Pass {
  ZWrite Off ZTest LEqual Cull Off Blend SrcAlpha OneMinusSrcAlpha
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
  sampler2D _MainTex;
  float _Drift, _Tide;
  struct app { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
  struct screen { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
  screen vert(app v) {
    screen o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.uv=v.uv;
    return o;
  }
  fixed4 frag(screen i):SV_Target {
    half n=tex2D(_MainTex,i.uv+float2(_Drift*.019,0)).r;
    half w=tex2D(_MainTex,i.uv*float2(2.0,1.3)+float2(-_Drift*.03,_Drift*.011)).r;
    half mist=n*.68+w*.32;
    half bank=1-smoothstep(.22,.62,i.uv.y+.21*(.5-mist));
    half band=floor(saturate(mist)*9)*.125;
    half3 tint=lerp(half3(.014,.009,.038),half3(.057,.129,.15),band);
    tint+=_Tide*half3(.059,.004,.021);
    return fixed4(tint,bank*saturate(.64+.55*mist+_Tide*.14));
  }
  ENDCG
 }
 }
 Fallback Off
}
