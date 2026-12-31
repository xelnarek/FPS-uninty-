#pragma once
// Opt-in art direction for matched native A/B. No intensity, fog density,
// renderer flags or gameplay state are changed by this profile.
namespace EmberGrimLook
{
struct RGB {float R,G,B;};
struct RGBA {float R,G,B,W;};
constexpr float Exposure=.04f,Bloom=.18f,BloomThreshold=1.65f;
constexpr float FilmSlope=.88f,FilmToe=.50f,FilmShoulder=.34f,FilmWhiteClip=.025f;
// A restrained global lift, with selective cool shadows and warmer shoulder.
// Keep shadow gain away from zero: the grade must not crush missing floor data.
constexpr RGBA Saturation{1.02f,.99f,.94f,.96f};
constexpr RGBA ShadowSaturation{.94f,.96f,.91f,.86f};
constexpr RGBA ShadowGamma{1.03f,1.025f,1.045f,1.03f};
constexpr RGBA ShadowGain{.98f,.94f,1.02f,1.f};
constexpr RGBA MidtoneGain{.98f,1.025f,.99f,1.f};
constexpr RGBA MidtoneSaturation{1.02f,1.07f,.97f,1.03f};
constexpr RGBA HighlightGain{1.025f,.99f,.93f,1.f};
constexpr RGBA HighlightSaturation{1.f,.98f,.93f,.90f};

// Light spectra only. The six Ritual practical lumens/radii, two shafts,
// two directionals and density snapshot remain authoritative in EmberLighting.
constexpr RGB Warm{.98f,.46f,.28f},Cold{.66f,.79f,.72f};
constexpr RGB Shaft{.75f,.84f,.79f},Key{.79f,.87f,.82f},Fill{.62f,.56f,.68f};
constexpr RGB Fog{.018f,.012f,.021f},DirectionalFog{.045f,.034f,.028f};
constexpr int FogAlbedoR=141,FogAlbedoG=136,FogAlbedoB=150;
// The existing black-sun Fresnel material defaults to (19,3.1,.45). Set a
// separate material instance in this profile rather than rewriting the asset.
constexpr RGB Eclipse{6.5f,1.65f,.38f};
constexpr float Saturate(float F){return !(F>=0.f)?0.f:F>1.f?1.f:F;}
constexpr RGB Ash(float Surge){
    const float S=Saturate(Surge);
    return {1.8f+3.0f*S,.54f+.82f*S,.14f+.06f*S};
}
constexpr bool Within(float V,float Le,float Hi){return V>=Le&&V<=Hi;}
constexpr bool LightSafe(RGB C,float Lo,float Hi){return Within(C.R,Lo,Hi)&&Within(C.G,Lo,Hi)&&Within(C.B,Lo,Hi);}
constexpr bool GradeSafe(RGBA C){return Within(C.R,.80f,1.10f)&&Within(C.G,.80f,1.10f)&&Within(C.B,.80f,1.10f)&&Within(C.W,.80f,1.10f);}
constexpr float Luma(RGB C){return .2126f*C.R+.7152f*C.G+.0722f*C.B;}
constexpr bool Valid(){
    return Within(Exposure,0,.12f)&&Within(Bloom,.10f,.30f)&&Within(BloomThreshold,1.25f,2.f)&&
        Within(FilmSlope,.80f,.92f)&&Within(FilmToe,.43f,.57f)&&Within(FilmShoulder,.28f,.42f)&&Within(FilmWhiteClip,.0f,.035f)&&
        GradeSafe(Saturation)&&GradeSafe(ShadowSaturation)&&GradeSafe(ShadowGamma)&&GradeSafe(ShadowGain)&&
        GradeSafe(MidtoneGain)&&GradeSafe(MidtoneSaturation)&&GradeSafe(HighlightGain)&&GradeSafe(HighlightSaturation)&&
        ShadowGain.B>ShadowGain.R&&ShadowGain.R>ShadowGain.G&&MidtoneGain.G>MidtoneGain.R&&
        HighlightGain.R>HighlightGain.G&&HighlightGain.G>HighlightGain.B&&
        LightSafe(Warm,.20f,1.f)&&LightSafe(Cold,.50f,1.f)&&LightSafe(Shaft,.50f,1.f)&&
        LightSafe(Key,.50f,1.f)&&LightSafe(Fill,.50f,1.f)&&
        LightSafe(Fog,.008f,.025f)&&LightSafe(DirectionalFog,.02f,.06f)&&
        Warm.R>Warm.G&&Warm.G>Warm.B&&Cold.G>Cold.B&&Cold.B>Cold.R&&
        Key.G>Key.R&&Key.G>Key.B&&Fill.B>Fill.R&&Fill.R>Fill.G&&Fog.B>Fog.R&&Fog.R>Fog.G&&
        // New light spectra preserve broadly similar energy, not extra brightness.
        Luma(Warm)>.48f&&Luma(Warm)<.58f&&Luma(Cold)>.70f&&Luma(Cold)<.80f&&
        Luma(Key)>.80f&&Luma(Key)<.90f&&Luma(Fill)>.55f&&Luma(Fill)<.65f&&
        FogAlbedoR>=128&&FogAlbedoR<=160&&FogAlbedoG>=128&&FogAlbedoG<=160&&FogAlbedoB>=128&&FogAlbedoB<=160&&
        LightSafe(Eclipse,.2f,7.f)&&Eclipse.R>Eclipse.G&&Eclipse.G>Eclipse.B&&
        LightSafe(Ash(0.f),.1f,2.f)&&LightSafe(Ash(1.f),.1f,5.f)&&Luma(Ash(1.f))>Luma(Ash(0.f));
}
static_assert(Valid());
}
