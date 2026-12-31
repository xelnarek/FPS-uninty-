#include "../Source/EmberUE/EmberLighting.h"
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
