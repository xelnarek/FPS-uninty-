// Original bounded parallax/height shading for Ember Abyss WetBasalt.
// URP 17.6 LitInput remains the single source of material/PBR definitions.
// Macro aliases only intercept the two stock hooks; no modified package files.
#ifndef EMBER_BASALT_POM_INCLUDED
#define EMBER_BASALT_POM_INCLUDED

#define _NORMALMAP 1
#define _PARALLAXMAP 1
#define _METALLICSPECGLOSSMAP 1
#define _OCCLUSIONMAP 1
#define _ENVIRONMENTREFLECTIONS_OFF 1
#define ApplyPerPixelDisplacement EmberStockDisplacement
#define InitializeStandardLitSurfaceData EmberStockInitialize
#include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
#undef ApplyPerPixelDisplacement
#undef InitializeStandardLitSurfaceData

float _EmberBasaltBellPulse; // global visual-only envelope; not a material property

float EmberHeight(float2 uv,float2 gx,float2 gy)
{
    // Original data map is RGB grayscale, linear and tiled; URP uses green.
    return SAMPLE_TEXTURE2D_GRAD(_ParallaxMap,sampler_ParallaxMap,uv,gx,gy).g;
}

float EmberFootprintFade(float2 gx,float2 gy)
{
    // 1K height atlas: fade when one screen pixel covers 3..10 height texels.
    return 1.0-smoothstep(3.0,10.0,1024.0*max(length(gx),length(gy)));
}

void ApplyPerPixelDisplacement(half3 directionTS,inout float2 uv)
{
    float3 v=normalize((float3)directionTS+float3(0,0,1e-6));
    float2 gx=ddx(uv),gy=ddy(uv);
    float fade=smoothstep(.08,.24,v.z)*EmberFootprintFade(gx,gy);
    if(fade<.005 || _Parallax<=0) return;
    float2 ray=v.xy/max(v.z,.24)*min((float)_Parallax,.04)*fade;
    float rayLen=length(ray);
    ray*=min(1.0,.07/max(rayLen,1e-5)); // bounded grazing offsets
    int steps=(int)lerp(20.0,8.0,saturate(v.z));
    float dz=rcp((float)steps);
    float depth=0,previousDepth=0;
    float2 origin=uv+ray*.5,sampleUV=origin,previousUV=origin;
    float error=1.0-EmberHeight(sampleUV,gx,gy),previousError=error;
    // Search along the ray through the depth volume, not a single normal offset.
    [loop] for(int i=0;i<20;i++)
    {
        if(i>=steps || error<=0) break;
        previousUV=sampleUV;
        previousDepth=depth;
        previousError=error;
        depth+=dz;
        sampleUV=origin-ray*depth;
        error=1.0-EmberHeight(sampleUV,gx,gy)-depth;
    }
    // Interpolate the two samples bracketing the first surface crossing.
    float w=saturate(previousError/max(previousError-error,1e-6));
    uv=lerp(previousUV,sampleUV,w);
}

#if defined(EMBER_BASALT_FORWARD)
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#ifndef REQUIRES_WORLD_SPACE_POS_INTERPOLATOR
#define REQUIRES_WORLD_SPACE_POS_INTERPOLATOR
#endif
#define EMBER_MACRO_TWO_SAMPLES
#include "SurfaceMacroVariation.hlsl"

// Additional local relief horizon evaluation from the actual height field.
// A fixed 6-sample light ray estimates the main-light visibility: no extra
// shadow maps, no artificial geometric occluders, no per-light nested loops.
float EmberLocalSelfVisibility(float2 uv,float height,float3 lightTS,float depthScale,float2 gx,float2 gy)
{
    float fade=smoothstep(.08,.26,lightTS.z)*EmberFootprintFade(gx,gy);
    if(fade<.005 || depthScale<=0) return 1;
    float2 ray=lightTS.xy/max(lightTS.z,.26)*min(depthScale,.04)*fade;
    float span=1.0-height;
    float hit=0;
    [unroll] for(int i=1;i<=6;i++)
    {
        float rise=span*((float)i*(1.0/6.0));
        float block=EmberHeight(uv+ray*rise,gx,gy)-height-rise;
        hit=max(hit,smoothstep(.008,.045,block));
    }
    return 1.0-.45*hit*fade;
}

void EmberInitializeSurface(float2 uv,out SurfaceData data,float3 normalWS,half4 tangentWS,float3 positionWS)
{
    EmberStockInitialize(uv,data);
    float2 gx=ddx(uv),gy=ddy(uv);
    float fade=EmberFootprintFade(gx,gy);
    float h=EmberHeight(uv,gx,gy);
    float ao=SAMPLE_TEXTURE2D_GRAD(_OcclusionMap,sampler_OcclusionMap,uv,gx,gy).g;

    // Mask needs both the authored crack AO and a genuine local height valley.
    // AO rejects normal mineral patches/pits; height rejects purely painted marks.
    const float r=.006;
    float lip=max(max(EmberHeight(uv+float2(r,0),gx,gy),EmberHeight(uv-float2(r,0),gx,gy)),max(EmberHeight(uv+float2(0,r),gx,gy),EmberHeight(uv-float2(0,r),gx,gy)));
    float valley=smoothstep(.018,.075,lip-h);
    float crack=(1.0-smoothstep(.57,.74,ao))*valley*fade;

    float3 n=normalize(normalWS),t=normalize((float3)tangentWS.xyz);
    float3 b=normalize(cross(n,t))*tangentWS.w;
    Light key=GetMainLight();
    float3 lightTS=float3(dot(key.direction,t),dot(key.direction,b),dot(key.direction,n));
    float visibility=EmberLocalSelfVisibility(uv,h,lightTS,_Parallax,gx,gy);
    visibility=lerp(1,visibility,saturate(max(key.color.r,max(key.color.g,key.color.b))));
    // Keep stock URP direct/indirect PBR. This is a conservative local
    // cavity visibility approximation, not physically traced world shadows.
    EmberApplySurfaceMacro(positionWS,n,half3(.014951,.019713,.024440)*_BaseColor.rgb,.78h,data.albedo,data.smoothness);
    data.albedo*=visibility;
    data.occlusion*=lerp(1.0,visibility,.75);
    // Only displaced cracks emit; not the surface as a whole. Scene tint from
    // the cloned Lit material preserves appearance of the individual arenas.
    float p=saturate(_EmberBasaltBellPulse);
    float3 glow=float3(1.35,.20,.035)*(.035+1.15*p)+_EmissionColor.rgb;
    data.emission=glow*crack;
}
#define InitializeStandardLitSurfaceData(uv,data) EmberInitializeSurface(uv,data,input.normalWS,input.tangentWS,input.positionWS)
#endif
#endif
