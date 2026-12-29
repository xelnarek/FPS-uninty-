Shader "Ember/AbyssHorizon" {
 SubShader {
 Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct appdata { float4 vertex:POSITION; };
 struct v2f { float4 pos:SV_POSITION; float3 ray:TEXCOORD0; };
 v2f vert(appdata v) { v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.ray=v.vertex.xyz; return o; }
 float hash(float2 p){return frac(sin(dot(p,float2(123.4,456.7)))*43758.5453);}
 float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
 fixed4 frag(v2f i):SV_Target {
 float3 d=normalize(i.ray);
 float2 p=float2(atan2(d.x,d.z)*2.1,d.y*5.5);
 float y=saturate(d.y*1.6+.16);
 float3 sky=lerp(float3(.185,.085,.126),float3(.038,.054,.112),y);
 float cloud=noise(p*2.7)*.55+noise(p*6.2)*.28+noise(p*13.8)*.17;
 float wisps=smoothstep(.35,.76,cloud)*exp(-abs(d.y-.11)*3.2);
 sky+=wisps*float3(.22,.15,.29);
 float3 sun=normalize(float3(.16,.18,.97));
 float a=acos(clamp(dot(d,sun),-.9999,.9999));
 float halo=exp(-a*7.0)*.37+exp(-abs(a-.115)*65)*.34;
 sky+=halo*float3(1,.38,.17);
 sky=lerp(sky,float3(.019,.013,.028),1-smoothstep(.106,.111,a));
 float2 grid=p*48;float2 id=floor(grid);float2 q=frac(grid)-.5;
 float star=step(.992,hash(id))*saturate(1-length(q)*6)*saturate(y*2)*(1-wisps);
 sky+=star*float3(.62,.67,.85);
 return fixed4(sky,1);
 }
 ENDCG
 }
 }
 Fallback Off
}