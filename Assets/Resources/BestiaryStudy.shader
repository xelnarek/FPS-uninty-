Shader "Ember/BestiaryStudy" {
 Properties { _StudyTexture ("Original albedo",2D)="white" {} _StudyColor("Original tint", Color)=(1,1,1,1) _StudyEmission("Original emission",Color)=(0,0,0,1) }
 SubShader {
  Tags { "RenderType"="Opaque" "Queue"="Geometry" }
  Pass {
   ZWrite On ZTest LEqual Cull Off Blend Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #include "UnityCG.cginc"
   sampler2D _StudyTexture;
   float4 _StudyTexture_ST;
   float4 _StudyColor, _StudyEmission;
   float4x4 _StudyMvp, _StudyNormal;
   struct app { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
   struct v2f { float4 pos : SV_POSITION; float3 normal : TEXCOORD0; float2 uv : TEXCOORD1; };
   v2f vert(app v){v2f o;o.pos=mul(_StudyMvp,v.vertex);o.normal=normalize(mul((float3x3)_StudyNormal,v.normal));o.uv=TRANSFORM_TEX(v.uv,_StudyTexture);return o;}
   fixed4 frag(v2f i):SV_Target {
    float3 n=normalize(i.normal);
    float key=saturate(dot(n,normalize(float3(-.6,.8,.65))));
    float fill=saturate(dot(n,normalize(float3(.8,.3,-.6))));
    float rim=pow(1-saturate(abs(n.z)),3);
    float3 baseCol=tex2D(_StudyTexture,i.uv).rgb*_StudyColor.rgb;
    float3 result=baseCol*(.55+key*.95+fill*.45)+float3(.075,.085,.10)*(.5+rim)+saturate(_StudyEmission.rgb)*.55;
    return fixed4(saturate(result),1);
   }
   ENDCG
  }
 }
 Fallback Off
}