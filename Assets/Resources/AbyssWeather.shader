Shader "Ember/AbyssWeather" {
 Properties { _WeatherTime ("Elapsed", Float)=0 _WeatherKind ("Rain", Float)=0 _WeatherIntensity ("Intensity", Float)=0 }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+15" "RenderType"="Transparent" }
 Pass {
 Tags { "LightMode"="SRPDefaultUnlit" }
 ZWrite Off ZTest LEqual Cull Off Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float _WeatherTime,_WeatherKind,_WeatherIntensity;
 CBUFFER_END
 struct app { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
 struct vary {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half fade:TEXCOORD1;};
 vary vert(app v){
  vary o;float rain=_WeatherKind;
  float3 origin=mul(unity_ObjectToWorld,float4(0,0,0,1)).xyz;
  float3 p=frac(v.vertex.xyz + _WeatherTime*lerp(float3(.39,-.09,.075),float3(.025,-.67,.022),rain)-float3(origin.x/24,0,origin.z/24));
  p=float3((p.x-.5)*24,p.y*7+.15,(p.z-.5)*24);
  float3 center=TransformObjectToWorld(p);
  float3 view=TransformWorldToView(center);
  float d=length(view);
  o.fade=smoothstep(1.7,3.8,d)*(1-smoothstep(9,14,d))*smoothstep(.15,.55,p.y)*(1-smoothstep(6.6,7.15,p.y));
  float2 q=v.uv-.5;
  float size=.65+.35*v.vertex.z;
  view.xy+=float2(q.x*lerp(.19,.035,rain)+q.y*lerp(.17,.032,rain),q.y*lerp(.07,.55,rain))*size;
  o.pos=mul(UNITY_MATRIX_P,float4(view,1));o.uv=v.uv;return o;
 }
 half4 frag(vary i):SV_Target {
  half2 q=abs(i.uv-.5)*2;
  half shape=(1-smoothstep(.15,1,q.x))*(1-smoothstep(.25,1,q.y));
  return half4(lerp(half3(.33,.31,.32),half3(.58,.035,.026),_WeatherKind),shape*i.fade*_WeatherIntensity*lerp(.43,.58,_WeatherKind));
 }
 ENDHLSL
 }
 }
 SubShader {
 Tags { "Queue"="Transparent+15" "RenderType"="Transparent" }
 Pass {
 ZWrite Off ZTest LEqual Cull Off Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float _WeatherTime,_WeatherKind,_WeatherIntensity;
 struct app { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
 struct vary {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half fade:TEXCOORD1;};
 vary vert(app v){
  vary o;float rain=_WeatherKind;
  float3 origin=mul(unity_ObjectToWorld,float4(0,0,0,1)).xyz;
  float3 p=frac(v.vertex.xyz + _WeatherTime*lerp(float3(.39,-.09,.075),float3(.025,-.67,.022),rain)-float3(origin.x/24,0,origin.z/24));
  p=float3((p.x-.5)*24,p.y*7+.15,(p.z-.5)*24);
  float3 center=mul(unity_ObjectToWorld,float4(p,1)).xyz;
  float3 view=mul(UNITY_MATRIX_V,float4(center,1)).xyz;
  float d=length(view);
  o.fade=smoothstep(1.7,3.8,d)*(1-smoothstep(9,14,d))*smoothstep(.15,.55,p.y)*(1-smoothstep(6.6,7.15,p.y));
  float2 q=v.uv-.5;
  float size=.65+.35*v.vertex.z;
  view.xy+=float2(q.x*lerp(.19,.035,rain)+q.y*lerp(.17,.032,rain),q.y*lerp(.07,.55,rain))*size;
  o.pos=mul(UNITY_MATRIX_P,float4(view,1));o.uv=v.uv;return o;
 }
 half4 frag(vary i):SV_Target {
  half2 q=abs(i.uv-.5)*2;
  half shape=(1-smoothstep(.15,1,q.x))*(1-smoothstep(.25,1,q.y));
  return half4(lerp(half3(.33,.31,.32),half3(.58,.035,.026),_WeatherKind),shape*i.fade*_WeatherIntensity*lerp(.43,.58,_WeatherKind));
 }
 ENDCG
 }
 }
 Fallback Off
}