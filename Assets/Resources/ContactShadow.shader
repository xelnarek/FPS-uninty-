Shader "Ember/ContactShadow" {
 Properties { _Opacity ("Shadow opacity", Range(0,1))=.35 }
 // URP pass port; retain the original Built-in subshader exactly for rollback.
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline"  "Queue"="Transparent-20" "RenderType"="Transparent" "IgnoreProjector"="True" }
  Pass { Name "EmberURP" Tags { "LightMode"="SRPDefaultUnlit" }
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off ZTest LEqual Cull Off
   Offset -1,-1
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
 #pragma target 3.0
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
  half _Opacity;
  CBUFFER_END
   struct app { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
   struct v2f { float4 pos : SV_POSITION; half2 uv : TEXCOORD0; };
   v2f vert(app v){v2f o;o.pos=TransformObjectToHClip(v.vertex.xyz);o.uv=v.uv;return o;}
   half4 frag(v2f i):SV_Target {
    half2 p=i.uv*2-1;
    half fade=saturate(1-dot(p,p));fade=fade*fade;
    return half4(.012,.009,.023,fade*_Opacity);
   }
   ENDHLSL
  }
 }

 SubShader {
  Tags { "Queue"="Transparent-20" "RenderType"="Transparent" "IgnoreProjector"="True" }
  Pass {
   Blend SrcAlpha OneMinusSrcAlpha
   ZWrite Off ZTest LEqual Cull Off
   Offset -1,-1
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   half _Opacity;
   struct app { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
   struct v2f { float4 pos : SV_POSITION; half2 uv : TEXCOORD0; };
   v2f vert(app v){v2f o;o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o;}
   fixed4 frag(v2f i):SV_Target {
    half2 p=i.uv*2-1;
    half fade=saturate(1-dot(p,p));fade=fade*fade;
    return fixed4(.012,.009,.023,fade*_Opacity);
   }
   ENDCG
  }
 }
 Fallback Off
}
