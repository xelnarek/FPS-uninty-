#pragma once
// Authored luminaires use centimetres/lumens and a bounded arena light budget.
// Shared constants let us regression-test the actual settings without a GPU.
namespace EmberLighting
{
constexpr int PracticalCount=6, ShaftCount=2, DirectionalCount=2;
constexpr float WarmLumens=5200.f, ColdLumens=3100.f, PracticalRadius=1780.f;
constexpr float ShaftLumens=5700.f, ShaftRadius=3100.f;
constexpr float KeyLux=3.5f, FillLux=.82f;
constexpr float FogDensity=.020f, FogFalloff=.48f;
constexpr float FloorFogDensity=.027f, FloorFogFalloff=1.35f;
constexpr float FogStart=220.f, FogDistance=7400.f;
constexpr float ExposureBias=.12f, Bloom=.30f, BloomThreshold=1.25f;
constexpr float AshRed=3.1f, AshRedSurge=7.f;
constexpr bool Valid()
{
    return PracticalCount==6 && ShaftCount==2 && DirectionalCount==2 &&
           WarmLumens>ColdLumens && ColdLumens>0 && ShaftLumens<6500 &&
           PracticalRadius<2000 && ShaftRadius<3500 &&
           KeyLux>FillLux*3 && FogDensity>0 && FloorFogDensity>FogDensity &&
           FloorFogFalloff>FogFalloff && FogStart>150 && FogDistance<=7600 &&
           ExposureBias>=0 && ExposureBias<=.3f && Bloom<.42f && BloomThreshold>=1.f;
}
static_assert(Valid());
}
