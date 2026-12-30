Shader "Ember/UndertowFog" {
 Properties { _MainTex ("Drifting salt", 2D) = "white" {} }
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
