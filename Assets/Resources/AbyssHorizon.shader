Shader "Ember/AbyssHorizon" {
 Properties { _Eclipse ("Heat", Range(0,1)) = 0
 _Abyss ("Darkness", Range(0,1)) = 0
 _OpenArena ("Open arena", Range(0,1)) = 0
 _SunkenCity ("Sunken city", Range(0,1)) = 0
 _Library ("Library archive", Range(0,1)) = 0
 _SkyMotion ("Sky motion", Range(0,1)) = 1
 _SkyDetail ("Sky detail", Range(0,1)) = 1
 _EyePose ("Eye gaze / threat / detail", Vector) = (0,0,0,0) }
 // URP pass port; retain the original Built-in subshader exactly for rollback.
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline"  "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
 Cull Off ZWrite Off
 Pass { Name "EmberURP"
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
  float _Eclipse; float _Abyss; float _OpenArena; float _SunkenCity; float _Library; float _SkyMotion; float _SkyDetail; float4 _EyePose;
  CBUFFER_END
 struct appdata { float4 vertex:POSITION; };
 struct v2f { float4 pos:SV_POSITION; float3 ray:TEXCOORD0; };
 v2f vert(appdata v) { v2f o; o.pos=TransformObjectToHClip(v.vertex.xyz); o.ray=v.vertex.xyz; return o; }
 float hash(float2 p){return frac(sin(dot(p,float2(123.4,456.7)))*43758.5453);}
 float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
 #include "AbyssHorizonEye.hlsl"
 // Replace the existing omen, not a second sky object.
 float3 omen(float3 d){
    float3 direction=normalize(float3(.16,.18,.97));
    float3 fire=lerp(float3(1,.48,.12),float3(1,.22,.07),saturate(_Eclipse));
    return EmberSkyEye(d,direction,.115,fire,.48,_Time.y);
 }
 // The distant eclipse is part of the skybox: no extra objects, lights or textures.
 // Fade into the existing fog colour near the horizon so distant enemies remain legible.
 float3 openSky(float3 d){
    float horizon=smoothstep(.035,.18,d.y);
    float3 col=unity_FogColor.rgb*(1-.18*saturate(abs(d.y)*1.25));
    float time=_Time.y*saturate(_SkyMotion);
    float cloud=sin(d.x*7+d.z*4+time*.035)*cos(d.y*9-d.x*5-time*.025);
    col+=lerp(lerp(float3(.025,.008,.024),float3(.008,.045,.045),_SunkenCity),float3(.043,.014,.057),_Library)*(0.5+0.5*cloud)*horizon;
    float3 direction=normalize(float3(.59,.397,.95));
    float distance=length(d-direction),edge=abs(distance-.207);
    float disk=(1-smoothstep(.198,.208,distance))*horizon;
    col*=1-disk*.84;
    float halo=exp2(-edge*24);
    float3 gold=lerp(float3(1,.48,.12),float3(1,.19,.075),saturate(_Eclipse));
    gold=lerp(lerp(gold,float3(.26,.88,.79),_SunkenCity),float3(.92,.56,.98),_Library);
    col+=lerp(float3(.32,.055,.025),float3(.03,.24,.21),_SunkenCity)*halo*.30*horizon;
    // Backlight the existing ruins with a cold ash shelf, preserving the fog seam.
    float shelf=smoothstep(.012,.14,d.y)*(1-smoothstep(.17,.55,d.y))*(1-disk);
    float3 ash=lerp(float3(.085,.045,.112),float3(.02,.11,.13),_SunkenCity);
    col+=ash*shelf*(.60+.28*cloud);
    float penumbra=exp2(-edge*12.0)*horizon;
    col+=gold*penumbra*(.16+.11*cloud)*(1-.86*disk);
    if(_SkyDetail>.5 && distance<.38){
        float2 ray=(d.xy-direction.xy)/max(distance,.06);
        float rays=sin(ray.x*35+time*.12)*cos(ray.y*41-time*.09);
        float plume=smoothstep(.21,.225,distance)*(1-smoothstep(.23,.36,distance));
        col+=gold*plume*(.10+.085*rays)*penumbra;
    }
    col+=EmberSkyEye(d,direction,.207,gold,1.72,_Time.y)*horizon;
    if(_SkyDetail>.5){
        float2 grid=floor(d.xz*210+d.y*97);
        float star=step(.998,hash(grid))*smoothstep(.15,.55,d.y)*(1-disk);
        col+=star*float3(.16,.17,.22)*saturate(_SkyDetail);
    }
    return col;
 }
 half4 frag(v2f i):SV_Target {
 float3 d=normalize(i.ray);
 // Match opaque distance fog precisely at the horizon, with only a
 // subtle, darker zenith. No luminous cloud bank or directional skyline.
 if(_OpenArena>.5){return half4(openSky(d),1);}
 if(_Abyss>.01){float glow=pow(saturate(1-abs(d.y)*3),3);float halo=pow(saturate(dot(d,normalize(float3(.16,.18,.97)))),32);return half4(omen(d)*(.49-.22*_Abyss)+float3(.006,.004,.009)+float3(.025,.004,.006)*glow*(1-_Abyss*.5)+float3(.035,.008,.003)*halo*(1-_Abyss*.35),1);}
 float2 p=float2(atan2(d.x,d.z)*2.1,d.y*5.5);
 float y=saturate(d.y*1.6+.16);
 float3 sky=lerp(float3(.185,.085,.126),float3(.038,.054,.112),y);
 float2 wind=float2(_Time.y*.012,0);
 float cloud=noise(p*2.7+wind)*.55+noise(p*6.2+wind*1.7)*.28+noise(p*13.8-wind)*.17;
 float wisps=smoothstep(.35,.76,cloud)*exp(-abs(d.y-.11)*3.2);
 sky+=wisps*lerp(float3(.22,.15,.29),float3(.52,.105,.15),_Eclipse);
 // A second, lower cloud shelf creates a distinct horizon plane behind the arches.
 float shelfNoise=noise(p*float2(7.2,2.6)+wind*1.8);
 float shelf=smoothstep(.56,.80,shelfNoise)*exp(-abs(d.y-.028)*7.2);
 float horizonGlow=exp(-abs(d.y-.012)*25);
 sky+=shelf*lerp(float3(.095,.060,.125),float3(.23,.055,.030),_Eclipse)*.40;
 sky+=horizonGlow*lerp(float3(.022,.014,.045),float3(.055,.016,.009),_Eclipse);
 sky+=_Eclipse*float3(.23,.054,.03)*(1-y);
 float3 sun=normalize(float3(.16,.18,.97));
 // Angular chord avoids a per-fragment acos. Break the corona into solar
 // prominences with the same noise sample as the drifting ash.
 float a=length(d-sun);
 float filament=exp(-abs(a-.115-(cloud-.5)*.032)*145);
 sky+=float3(1,.51,.22)*filament*(.65+.35*cloud);
 sky+=float3(.055,.105,.15)*smoothstep(.42,.82,cloud)*saturate(d.y*2);
 float halo=exp(-a*7.0)*.37+exp(-abs(a-.115)*65)*.34;
 sky+=halo*float3(1,.38,.17)*(1+_Eclipse);
 sky=lerp(sky,float3(.019,.013,.028),1-smoothstep(.106,.111,a));
 float2 grid=p*48;float2 id=floor(grid);float2 q=frac(grid)-.5;
 float star=step(.992,hash(id))*saturate(1-length(q)*6)*saturate(y*2)*(1-wisps);
 sky+=star*float3(.76,.81,1);
 float2 motes=float2(p.x*11,p.y*6-_Time.y*.29);
 float2 seed=floor(motes);
 float2 fleckOffset=frac(motes)-.5;
 float ember=step(.93-.11*_Eclipse,hash(seed))*saturate(1-length(fleckOffset*float2(28,15)));
 sky+=float3(1,.40,.09)*ember*saturate(1-d.y*1.65);
 return half4(sky+omen(d),1);
 }
 ENDHLSL
 }
 }

 SubShader {
 Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float _Eclipse; float _Abyss; float _OpenArena; float _SunkenCity; float _Library; float _SkyMotion; float _SkyDetail; float4 _EyePose;
 struct appdata { float4 vertex:POSITION; };
 struct v2f { float4 pos:SV_POSITION; float3 ray:TEXCOORD0; };
 v2f vert(appdata v) { v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.ray=v.vertex.xyz; return o; }
 float hash(float2 p){return frac(sin(dot(p,float2(123.4,456.7)))*43758.5453);}
 float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
 #include "AbyssHorizonEye.hlsl"
 // Replace the existing omen, not a second sky object.
 float3 omen(float3 d){
    float3 direction=normalize(float3(.16,.18,.97));
    float3 fire=lerp(float3(1,.48,.12),float3(1,.22,.07),saturate(_Eclipse));
    return EmberSkyEye(d,direction,.115,fire,.48,_Time.y);
 }
 // The distant eclipse is part of the skybox: no extra objects, lights or textures.
 // Fade into the existing fog colour near the horizon so distant enemies remain legible.
 float3 openSky(float3 d){
    float horizon=smoothstep(.035,.18,d.y);
    float3 col=unity_FogColor.rgb*(1-.18*saturate(abs(d.y)*1.25));
    float time=_Time.y*saturate(_SkyMotion);
    float cloud=sin(d.x*7+d.z*4+time*.035)*cos(d.y*9-d.x*5-time*.025);
    col+=lerp(lerp(float3(.025,.008,.024),float3(.008,.045,.045),_SunkenCity),float3(.043,.014,.057),_Library)*(0.5+0.5*cloud)*horizon;
    float3 direction=normalize(float3(.16,.27,.95));
    float distance=length(d-direction),edge=abs(distance-.17);
    float disk=(1-smoothstep(.163,.171,distance))*horizon;
    col*=1-disk*.84;
    float halo=exp2(-edge*24);
    float3 gold=lerp(float3(1,.48,.12),float3(1,.19,.075),saturate(_Eclipse));
    gold=lerp(lerp(gold,float3(.26,.88,.79),_SunkenCity),float3(.92,.56,.98),_Library);
    col+=lerp(float3(.32,.055,.025),float3(.03,.24,.21),_SunkenCity)*halo*.30*horizon;
    col+=EmberSkyEye(d,direction,.17,gold,.86,_Time.y)*horizon;
    if(_SkyDetail>.5){
        float2 grid=floor(d.xz*210+d.y*97);
        float star=step(.998,hash(grid))*smoothstep(.15,.55,d.y)*(1-disk);
        col+=star*float3(.16,.17,.22)*saturate(_SkyDetail);
    }
    return col;
 }
 fixed4 frag(v2f i):SV_Target {
 float3 d=normalize(i.ray);
 // Match opaque distance fog precisely at the horizon, with only a
 // subtle, darker zenith. No luminous cloud bank or directional skyline.
 if(_OpenArena>.5){return fixed4(openSky(d),1);}
 if(_Abyss>.01){float glow=pow(saturate(1-abs(d.y)*3),3);float halo=pow(saturate(dot(d,normalize(float3(.16,.18,.97)))),32);return fixed4(omen(d)*(.49-.22*_Abyss)+float3(.006,.004,.009)+float3(.025,.004,.006)*glow*(1-_Abyss*.5)+float3(.035,.008,.003)*halo*(1-_Abyss*.35),1);}
 float2 p=float2(atan2(d.x,d.z)*2.1,d.y*5.5);
 float y=saturate(d.y*1.6+.16);
 float3 sky=lerp(float3(.185,.085,.126),float3(.038,.054,.112),y);
 float2 wind=float2(_Time.y*.012,0);
 float cloud=noise(p*2.7+wind)*.55+noise(p*6.2+wind*1.7)*.28+noise(p*13.8-wind)*.17;
 float wisps=smoothstep(.35,.76,cloud)*exp(-abs(d.y-.11)*3.2);
 sky+=wisps*lerp(float3(.22,.15,.29),float3(.52,.105,.15),_Eclipse);
 // A second, lower cloud shelf creates a distinct horizon plane behind the arches.
 float shelfNoise=noise(p*float2(7.2,2.6)+wind*1.8);
 float shelf=smoothstep(.56,.80,shelfNoise)*exp(-abs(d.y-.028)*7.2);
 float horizonGlow=exp(-abs(d.y-.012)*25);
 sky+=shelf*lerp(float3(.095,.060,.125),float3(.23,.055,.030),_Eclipse)*.40;
 sky+=horizonGlow*lerp(float3(.022,.014,.045),float3(.055,.016,.009),_Eclipse);
 sky+=_Eclipse*float3(.23,.054,.03)*(1-y);
 float3 sun=normalize(float3(.16,.18,.97));
 // Angular chord avoids a per-fragment acos. Break the corona into solar
 // prominences with the same noise sample as the drifting ash.
 float a=length(d-sun);
 float filament=exp(-abs(a-.115-(cloud-.5)*.032)*145);
 sky+=float3(1,.51,.22)*filament*(.65+.35*cloud);
 sky+=float3(.055,.105,.15)*smoothstep(.42,.82,cloud)*saturate(d.y*2);
 float halo=exp(-a*7.0)*.37+exp(-abs(a-.115)*65)*.34;
 sky+=halo*float3(1,.38,.17)*(1+_Eclipse);
 sky=lerp(sky,float3(.019,.013,.028),1-smoothstep(.106,.111,a));
 float2 grid=p*48;float2 id=floor(grid);float2 q=frac(grid)-.5;
 float star=step(.992,hash(id))*saturate(1-length(q)*6)*saturate(y*2)*(1-wisps);
 sky+=star*float3(.76,.81,1);
 float2 motes=float2(p.x*11,p.y*6-_Time.y*.29);
 float2 seed=floor(motes);
 float2 fleckOffset=frac(motes)-.5;
 float ember=step(.93-.11*_Eclipse,hash(seed))*saturate(1-length(fleckOffset*float2(28,15)));
 sky+=float3(1,.40,.09)*ember*saturate(1-d.y*1.65);
 return fixed4(sky+omen(d),1);
 }
 ENDCG
 }
 }
 Fallback Off
}