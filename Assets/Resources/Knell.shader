Shader "Ember/Knell" {
 Properties { _Color ("Ink", Color) = (1,.45,.05,1) }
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
