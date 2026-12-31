#include "../Source/EmberUE/EmberLighting.h"
#include "../Source/EmberUE/EmberGrimLook.h"
#include <limits>
using namespace EmberLighting;
static_assert(Valid());
static_assert(PracticalCount + ShaftCount + DirectionalCount == 10);
static_assert(FogDistance > 2 * PracticalRadius);
static_assert(FloorFogDensity > FogDensity);
static_assert(ShaftRadius < 3490.f);
static_assert(BloomThreshold > 1.f);

// The existing ten authored lights are unchanged by default, while an explicit
// native A/B may add only one bounded direct fill.
static_assert(FloorFillValid());
static_assert(!FloorFillEligible(true,false));
static_assert(!FloorFillEligible(false,true));
static_assert(FloorFillEligible(true,true));
static_assert(PracticalCount + ShaftCount + DirectionalCount + FloorFillCount == 11);
static_assert(FloorFillGroundRadius > 2000.f && FloorFillGroundRadius < 2010.f);
static_assert(FloorFillPeakLuxEstimate > 9.f && FloorFillPeakLuxEstimate < 10.f);


// Optional grading never rewrites baseline photometry, gameplay luminaires,
// fog density or setting-dependent quality. Sharp source guards compare the
// bounded spectral changes against the existing lights.
namespace Look=EmberGrimLook;
constexpr float Abs(float V){return V<0?-V:V;}
constexpr bool RelativeColorSafe(){
    return Abs(Look::Luma(Look::Warm)-Look::Luma({1.f,.43f,.19f}))<.07f&&
           Abs(Look::Luma(Look::Cold)-Look::Luma({.66f,.74f,.85f}))<.07f&&
           Abs(Look::Luma(Look::Shaft)-Look::Luma({.77f,.81f,.86f}))<.07f&&
           Abs(Look::Luma(Look::Key)-Look::Luma({.78f,.84f,.94f}))<.07f&&
           Abs(Look::Luma(Look::Fill)-Look::Luma({.60f,.64f,.70f}))<.07f;
}
constexpr bool AshBounded(){
    for(int I=-100;I<=200;++I){
        const auto C=Look::Ash(I*.01f);
        if(!Look::LightSafe(C,.1f,5.f)||C.R<=C.G||C.G<=C.B)return false;
    }
    const auto Nan=Look::Ash(std::numeric_limits<float>::quiet_NaN());
    const auto Inf=Look::Ash(std::numeric_limits<float>::infinity());
    const auto Neg=Look::Ash(-std::numeric_limits<float>::infinity());
    return Nan.R==Look::Ash(0.f).R&&Inf.R==Look::Ash(1.f).R&&Neg.R==Look::Ash(0.f).R;
}
static_assert(Look::Valid()&&RelativeColorSafe()&&AshBounded());
static_assert(Look::Exposure<=ExposureBias&&Look::Bloom<Bloom&&Look::BloomThreshold>BloomThreshold);
static_assert(Look::Eclipse.R<19.f*.40f&&Look::Ash(1.f).R<(AshRed+AshRedSurge)*.5f);
static_assert(WarmLumens==5200.f&&ColdLumens==3100.f&&KeyLux==3.5f&&FillLux==.82f);
static_assert(FogDensity==.020f&&FloorFogDensity==.027f&&FogFalloff==.48f&&FloorFogFalloff==1.35f);
