#include "../Source/EmberUE/EmberModularFloorRules.h"
#include <cassert>
#include <limits>
#include <iostream>
using namespace EmberModularFloor;
int main(){
    static_assert(Choose(false,false)==Request::Dry);
    static_assert(Choose(true,false)==Request::Wet);
    static_assert(Choose(false,true)==Request::Modular);
    static_assert(Choose(true,true)==Request::Conflict);
    assert(LocalBounds(-3600,-3600,-14,3600,3600,0));
    assert(WorldBounds(-3600,-3600,-13,3600,3600,1));
    assert(!LocalBounds(-36,-36,-.14,36,36,0));
    assert(!LocalBounds(-1800,-1800,-14,1800,1800,0));
    assert(!LocalBounds(-3600,-3600,0,3600,3600,14));
    assert(!LocalBounds(-3600,-3600,-14,3600,3600,1));
    assert(!WorldBounds(-3600,-3600,-14,3600,3600,0));
    assert(!WorldBounds(-3600,-3600,-12,3600,3600,2));
    assert(!LocalBounds(-3600,-3600,-14,3606,3600,0));
    assert(!LocalBounds(-3600,-3600,-14,3600,3600,std::numeric_limits<double>::quiet_NaN()));
    assert(!LocalBounds(-3600,-3600,-14,3600,3600,std::numeric_limits<double>::infinity()));
    std::cout<<"EMBER MODULAR FLOOR RULES PASS\n";
}
