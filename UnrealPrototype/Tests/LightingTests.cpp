#include "../Source/EmberUE/EmberLighting.h"
using namespace EmberLighting;
static_assert(Valid());
static_assert(PracticalCount + ShaftCount + DirectionalCount == 10);
static_assert(FogDistance > 2 * PracticalRadius);
static_assert(FloorFogDensity > FogDensity);
static_assert(ShaftRadius < 3490.f);
static_assert(BloomThreshold > 1.f);
