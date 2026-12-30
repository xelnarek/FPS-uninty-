Shader "Ember/Knell" {
 Properties { _Color ("Ink", Color) = (1,.45,.05,1) }
 // URP pass port; retain the original Built-in subshader exactly for rollback.
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline"  "Queue"="Transparent-5" "RenderType"="Transparent" "IgnoreProjector"="True" }
 Pass { Name "EmberURP" Tags { "LightMode"="SRPDefaultUnlit" }
 Cull Off ZWrite Off ZTest LEqual Blend One One
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
  half4 _Color;
  CBUFFER_END
 struct appdata_full { float4 vertex:POSITION; half4 color:COLOR; };
 struct ToScreen { float4 pos:SV_POSITION; half4 weight:COLOR; };
 ToScreen vert(appdata_full v) { ToScreen o; o.pos=TransformObjectToHClip(v.vertex.xyz); o.weight=v.color; return o; }
 half4 frag(ToScreen i):SV_Target { return half4(_Color.rgb*i.weight.r+i.weight.g,0); }
 ENDHLSL
 }
 }

 SubShader {
 Tags { "Queue"="Transparent-5" "RenderType"="Transparent" "IgnoreProjector"="True" }
 Pass {
 Cull Off ZWrite Off ZTest LEqual Blend One One
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 fixed4 _Color;
 struct ToScreen { float4 pos:SV_POSITION; fixed4 weight:COLOR; };
 ToScreen vert(appdata_full v) { ToScreen o; o.pos=UnityObjectToClipPos(v.vertex); o.weight=v.color; return o; }
 fixed4 frag(ToScreen i):SV_Target { return fixed4(_Color.rgb*i.weight.r+i.weight.g,0); }
 ENDCG
 }
 }
 Fallback Off
}
