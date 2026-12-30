Shader "Ember/WatcherSkin" {
 Properties { _Base ("Base", Color)=(.045,.023,.069,1) _Rim ("Rim", Color)=(.20,.105,.34,1) }
 // URP pass port; retain the original Built-in subshader exactly for rollback.
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline"  "Queue"="Geometry" "RenderType"="Opaque" }
 Pass { Name "EmberURP" Tags { "LightMode"="SRPDefaultUnlit" }
  ZWrite On Cull Back
  HLSLPROGRAM
  #pragma vertex vert
  #pragma fragment frag
 #pragma target 3.0
  #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
  CBUFFER_START(UnityPerMaterial)
  half4 _Base,_Rim;
  CBUFFER_END
  struct app { float4 vertex:POSITION; float3 normal:NORMAL; };
  struct screen { float4 pos:SV_POSITION; float3 normal:TEXCOORD0; float3 world:TEXCOORD1; float3 local:TEXCOORD2; };
  screen vert(app v) {
    screen o;
    o.pos=TransformObjectToHClip(v.vertex.xyz);
    o.normal=TransformObjectToWorldNormal(v.normal);
    o.world=TransformObjectToWorld(v.vertex.xyz);
    o.local=v.vertex.xyz;
    return o;
  }
  half4 frag(screen i):SV_Target {
    half3 n=normalize(i.normal);
    half rim=1-saturate(dot(n,normalize(GetCameraPositionWS()-i.world)));
    rim=rim*rim;
    half ridges=.5+.5*sin(i.local.y*37+i.local.x*27+i.local.z*7);
    half moon=saturate(dot(n,normalize(float3(-.25,.78,.44))));
    half3 tint=_Base.rgb*(.76+.41*moon+.12*ridges)+_Rim.rgb*(rim*.52+.06*moon+.025*ridges);
    return half4(tint,1);
  }
  ENDHLSL
 }
 }

 SubShader {
 Tags { "Queue"="Geometry" "RenderType"="Opaque" }
 Pass {
  ZWrite On Cull Back
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
  fixed4 _Base,_Rim;
  struct app { float4 vertex:POSITION; float3 normal:NORMAL; };
  struct screen { float4 pos:SV_POSITION; float3 normal:TEXCOORD0; float3 world:TEXCOORD1; float3 local:TEXCOORD2; };
  screen vert(app v) {
    screen o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.normal=UnityObjectToWorldNormal(v.normal);
    o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.local=v.vertex.xyz;
    return o;
  }
  fixed4 frag(screen i):SV_Target {
    half3 n=normalize(i.normal);
    half rim=1-saturate(dot(n,normalize(_WorldSpaceCameraPos-i.world)));
    rim=rim*rim;
    half ridges=.5+.5*sin(i.local.y*37+i.local.x*27+i.local.z*7);
    half moon=saturate(dot(n,normalize(float3(-.25,.78,.44))));
    half3 tint=_Base.rgb*(.76+.41*moon+.12*ridges)+_Rim.rgb*(rim*.52+.06*moon+.025*ridges);
    return fixed4(tint,1);
  }
  ENDCG
 }
 }
 Fallback Off
}
