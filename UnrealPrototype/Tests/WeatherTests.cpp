#include "../Source/EmberUE/EmberWeather.h"
#include <cassert>
#include <cmath>
#include <iostream>
#include <limits>
using namespace EmberWeather;
int main(){
    unsigned checks=0;
    auto check=[&](bool ok){++checks;assert(ok);};
    for(std::uint32_t seed=0;seed<128;++seed){
        State a,b;a.Reset(seed);b.Reset(seed);
        check(a.View().Stage==Phase::Calm&&a.View().Effect==Kind::Clear);
        check(a.View().Remaining>=16&&a.View().Remaining<=29);
        Kind last=Kind::Clear;Phase previous=Phase::Calm;unsigned forecasts=0,active=0;int kinds=0;
        for(int i=0;i<6400;++i){
            a.Advance(.125f,true);for(int k=0;k<2;++k)b.Advance(.0625f,true);
            auto v=a.View(),w=b.View();
            check(v.Stage==w.Stage&&v.Effect==w.Effect&&std::abs(v.Remaining-w.Remaining)<.003f&&std::abs(v.Strength-w.Strength)<.003f);
            check(v.Strength>=0&&v.Strength<=1&&std::isfinite(v.Remaining));
            if(v.Stage==Phase::Forecast){check(v.Strength==0&&v.Effect!=Kind::Clear&&v.Remaining<=ForecastSeconds);if(previous!=Phase::Forecast){++forecasts;check(v.Effect!=last);}}
            if(v.Stage==Phase::Active){check(v.Effect!=Kind::Clear&&v.Remaining<=MaxEpisode);if(previous!=Phase::Active){++active;check(previous==Phase::Forecast&&v.Strength<.02f);last=v.Effect;kinds|=1<<static_cast<int>(last);}}
            if(v.Stage==Phase::Calm)check(v.Strength==0&&v.Effect==Kind::Clear);
            auto p=Visual(v);check(p.FogScale>=1&&p.FogScale<=1.17f&&p.FloorFogScale>=1&&p.FloorFogScale<=1.33f&&p.Particles>=0&&p.Particles<=ParticleBudget);
            if(v.Stage!=Phase::Active)check(p.Particles==0&&p.FogScale==1.f&&p.FloorFogScale==1.f);
            previous=v.Stage;
            if(i%257==0){auto before=a.View();a.Advance(100.f,false);a.Advance(-1.f,true);a.Advance(std::numeric_limits<float>::quiet_NaN(),true);auto after=a.View();check(before.Stage==after.Stage&&before.Effect==after.Effect&&before.Strength==after.Strength&&before.Remaining==after.Remaining);}
        }
        check(forecasts>=12&&active>=12&&kinds==14);
        a.Reset(seed);b.Reset(seed);for(int i=0;i<200;++i){a.Advance(.1f,true);b.Advance(.1f,true);}check(a.View().Stage==b.View().Stage&&a.View().Remaining==b.View().Remaining);
        a.Disable();a.Advance(.2f,true);check(a.View().Effect==Kind::Clear&&!a.View().Enabled&&a.View().Strength==0);
        check(RunSeed(seed,1)!=RunSeed(seed,2));
    }
    check(ParticleBudget==64);
    check(ViewSafeScale(0)==0&&ViewSafeScale(250)==0&&ViewSafeScale(700)==1&&ViewSafeScale(10000)==1);
    check(ViewSafeScale(420)>0&&ViewSafeScale(420)<1&&ViewSafeScale(std::numeric_limits<float>::infinity())==0);
    // Hitch time is bounded to avoid a whole forecast being skipped by a single stall.
    State hitch;hitch.Reset(97);float prior=hitch.View().Remaining;hitch.Advance(100.f,true);check(std::abs(hitch.View().Remaining-(prior-.25f))<.0001f);
    std::cout << "EMBER WEATHER RULES PASS: " << checks << " checks / 128 seeds, forecast, duration, frame splits, pause, reset, budget and near-player fade\n";
}
