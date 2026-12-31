Shader "Ember/ContactShadow" {
 Properties { _Opacity ("Shadow opacity", Range(0,1))=.35 _Penumbra ("Altitude penumbra", Range(0,1))=0 }
 // Both passes darken underlying ground light instead of painting a purple disc.
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline"  "Queue"="Transparent-20" "RenderType"="Transparent" "IgnoreProjector"="True" }
  Pass { Name "EmberURP" Tags { "LightMode"="SRPDefaultUnlit" }
   Blend DstColor Zero
   ColorMask RGB
   ZWrite Off ZTest LEqual Cull Off
   Offset -1,-1
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
 #pragma target 3.0
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
  half _Opacity, _Penumbra;
  CBUFFER_END
   float4 _EmberContactAtmosphere; // density, squared, enabled
   struct app { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
   struct v2f { float4 pos : SV_POSITION; half2 uv : TEXCOORD0; half fog:TEXCOORD1; };
   v2f vert(app v){v2f o;o.pos=TransformObjectToHClip(v.vertex.xyz);o.uv=v.uv;float depth=max(0,-TransformWorldToView(TransformObjectToWorld(v.vertex.xyz)).z);float x=depth*max(0,_EmberContactAtmosphere.x);o.fog=lerp(1,exp2(-1.442695*x*lerp(1,x,_EmberContactAtmosphere.y)),_EmberContactAtmosphere.z);return o;}
   half4 frag(v2f i):SV_Target {
    half2 p=i.uv*2-1;
        half r2=dot(p,p);
    half broad=saturate(1-r2);broad*=broad;
    half core=saturate(1-r2*2.7);core*=core;
    half fade=lerp(broad,core,.62-.42*saturate(_Penumbra));
    half shade=1-saturate(fade*_Opacity*i.fog);
    return half4(shade,shade,shade,1);
   }
   ENDHLSL
  }
 }

 SubShader {
  Tags { "Queue"="Transparent-20" "RenderType"="Transparent" "IgnoreProjector"="True" }
  Pass {
   Blend DstColor Zero
   ColorMask RGB
   ZWrite Off ZTest LEqual Cull Off
   Offset -1,-1
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float4 _EmberContactAtmosphere;
   half _Opacity, _Penumbra;
   struct app { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
   struct v2f { float4 pos : SV_POSITION; half2 uv : TEXCOORD0; half fog:TEXCOORD1; };
   v2f vert(app v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;float depth=max(0,-UnityObjectToViewPos(v.vertex).z);float x=depth*max(0,_EmberContactAtmosphere.x);o.fog=lerp(1,exp2(-1.442695*x*lerp(1,x,_EmberContactAtmosphere.y)),_EmberContactAtmosphere.z);return o;}
   fixed4 frag(v2f i):SV_Target {
    half2 p=i.uv*2-1;
        half r2=dot(p,p);
    half broad=saturate(1-r2);broad*=broad;
    half core=saturate(1-r2*2.7);core*=core;
    half fade=lerp(broad,core,.62-.42*saturate(_Penumbra));
    half shade=1-saturate(fade*_Opacity*i.fog);
    return fixed4(shade,shade,shade,1);
   }
   ENDCG
  }
 }
 Fallback Off
}
