#pragma once
#include "EmberRun.h"

namespace EmberCalling {
// All three old focuses remain selectable. A calling's starting focus has its
// own mechanically distinct signature: off-focus and Joanna retain base rules.
constexpr EmberRun::Focus StartingFocus(EmberRun::Calling Role){
    using EmberRun::Calling;using EmberRun::Focus;
    return Role==Calling::Warden?Focus::Lance:Role==Calling::Revenant?Focus::Star:Focus::Orb;
}
constexpr EmberRun::Spell Weapon(EmberRun::Calling Role,EmberRun::Focus Form){
    using EmberRun::Calling;using EmberRun::Focus;
    if(Role==Calling::Warden&&Form==Focus::Lance)return {1,10500,2.4f,2.25f,6.f};
    if(Role==Calling::Seer&&Form==Focus::Orb)return {1,6400,1.10f,1.10f,5.f};
    if(Role==Calling::Revenant&&Form==Focus::Star)return {7,5350,.49f,2.4f,4.f};
    return EmberRun::Weapon(Form);
}
constexpr float Range(EmberRun::Calling Role,EmberRun::Focus Form){
    // Wide seven-projectile volley is deliberately close-mid range. It also
    // prevents excessive long-lived bolts at the existing high-Haste floor.
    return Role==EmberRun::Calling::Revenant&&Form==EmberRun::Focus::Star?1900.f:3700.f;
}
inline float CastInterval(const EmberRun::Trial& Trial,EmberRun::Focus Form){
    const float Seconds=Trial.Interval()*Weapon(Trial.Role,Form).Delay;
    // Leave room for other focused projectiles while switching at extreme Haste.
    return Trial.Role==EmberRun::Calling::Revenant&&Form==EmberRun::Focus::Star&&Seconds<.27f?.27f:Seconds;
}
constexpr float Push(EmberRun::Calling Role,EmberRun::Focus Form){
    return EmberRun::Push(Form)*(Role==EmberRun::Calling::Warden&&Form==EmberRun::Focus::Lance?1.5f:1.f);
}
constexpr float Splash(EmberRun::Calling Role,float Distance,bool Direct){
    if(Role!=EmberRun::Calling::Seer)return EmberRun::Splash(Distance,Direct);
    // Primary/direct target still excluded; no double-hit or extra pierce path.
    return Direct||Distance<0||Distance>=280?0.f:.65f*(1.f-Distance/280.f);
}
}
