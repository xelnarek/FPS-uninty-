// Original world-space material breakup for existing tiled Ember surfaces.
// Include AFTER URP Core/LitInput; caller binds one shared linear mask texture.
// No change to canonical albedo/normal/height texels, POM UVs or AO.
#ifndef EMBER_SURFACE_MACRO_VARIATION_INCLUDED
#define EMBER_SURFACE_MACRO_VARIATION_INCLUDED
TEXTURE2D(_EmberSurfaceMacro);
SAMPLER(sampler_EmberSurfaceMacro);

float2 EmberMacroPlane(float3 p,float3 n)
{
    // One projection, chosen by dominant surface normal. For straight floors
    // and walls this avoids stretched vertical streaks without mobile triplanar
    // costs. Use cautiously on complex curved creatures.
    float3 a=abs(n);
    return a.y>=max(a.x,a.z)?p.xz:a.x>=a.z?p.zy:p.xy;
}

void EmberApplySurfaceMacro(float3 positionWS,half3 geometricNormalWS,half3 averageLinearAlbedo,half strength,inout half3 albedo,inout half smoothness)
{
    strength=saturate(strength);
    if(strength<.001)return;
    float2 p=EmberMacroPlane(positionWS,geometricNormalWS);
    float2 uv=p*.072; // about 14m per repeat, versus ~2m canonical micro tile
    half4 mask=SAMPLE_TEXTURE2D(_EmberSurfaceMacro,sampler_EmberSurfaceMacro,uv);
#if defined(EMBER_MACRO_TWO_SAMPLES)
    // Only opt into on PC Ultra. Incommensurate world scale/rotation suppresses
    // identical recurring patch placement on the larger C42 floor.
    float2 rotated=float2(dot(p,float2(.7986,-.6018)),dot(p,float2(.6018,.7986)));
    half4 secondary=SAMPLE_TEXTURE2D(_EmberSurfaceMacro,sampler_EmberSurfaceMacro,rotated*.046+float2(.37,.69));
    mask=lerp(mask,secondary,.34h);
#endif
    // Physically plausible pigment / local moisture variation; contrast
    // suppression is anchored to the source texture's measured mean, not an
    // unrelated color. Leave normal, AO and height untouched.
    half gain=lerp(1.0h,.54h+.92h*mask.r,strength);
    half contrast=1-.70h*mask.a*strength;
    albedo=lerp(max(averageLinearAlbedo,0),albedo,contrast)*gain;
    half deposit=mask.b*.20h*strength;
    albedo*=lerp(half3(1,1,1),half3(1.06,.96,.89),deposit);
    albedo=saturate(albedo);
    smoothness=saturate(smoothness+(mask.g-.5h)*.24h*strength);
}
#endif
