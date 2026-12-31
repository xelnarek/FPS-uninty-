Shader "Ember/BellWave" {
 Properties { _PulseAge ("Wave age", Range(0,1)) = 0 _ReducedMotion ("Reduced motion", Range(0,1)) = 0 }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
 Pass {
 Name "GroundWave" Tags { "LightMode"="SRPDefaultUnlit" }
 ZWrite Off ZTest LEqual Cull Off Blend SrcAlpha One
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 2.0
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float _PulseAge,_ReducedMotion;
 CBUFFER_END
 struct app {float4 vertex:POSITION;};
 struct v2f {float4 pos:SV_POSITION; float2 radial:TEXCOORD0;};
 v2f vert(app v){v2f o;o.pos=TransformObjectToHClip(v.vertex.xyz);o.radial=v.vertex.xz;return o;}
 half4 frag(v2f i):SV_Target {
    float r=length(i.radial);
    float edge=smoothstep(.86,.89,r)*(1-smoothstep(.985,1.005,r));
    float front=exp2(-abs(r-.967)*105);
    float echo=exp2(-abs(r-.901)*78);
    float variation=.88+.12*sin(dot(i.radial,float2(25,33))-_PulseAge*4*(1-_ReducedMotion));
    float decay=1-saturate(_PulseAge);
    float alpha=edge*(front*.34+echo*.12)*decay*decay*variation*lerp(1,.64,_ReducedMotion);
    float3 tint=lerp(float3(.36,.20,.10),float3(1,.30,.055),front);
    return half4(tint,alpha);
 }
 ENDHLSL
 }
 }
 // Fallback is deliberately handled by the existing pooled ProjectileAmber
 // material if this URP shader isn't supported.
 Fallback Off
}
