#include "../Source/EmberUE/EmberCalling.h"
#include <cassert>
#include <cstdio>
#include <array>
#include <algorithm>
#include <cmath>
#include <cstdint>

using EmberRun::Calling;
using EmberRun::Focus;
int main(){
    int n=0;auto check=[&](bool v){++n;assert(v);};
    check(EmberCalling::StartingFocus(Calling::Warden)==Focus::Lance);
    check(EmberCalling::StartingFocus(Calling::Seer)==Focus::Orb);
    check(EmberCalling::StartingFocus(Calling::Revenant)==Focus::Star);
    check(EmberCalling::StartingFocus(Calling::Joanna)==Focus::Orb);
    check(EmberCalling::Push(Calling::Warden,Focus::Lance)==1.5f*EmberRun::Push(Focus::Lance));
    check(EmberCalling::Splash(Calling::Seer,250.f,false)>0);
    check(EmberCalling::Splash(Calling::Seer,280.f,false)==0);
    check(EmberCalling::Splash(Calling::Seer,0.f,true)==0);
    check(EmberCalling::Splash(Calling::Warden,250.f,false)==0);
    const auto Rev=EmberCalling::Weapon(Calling::Revenant,Focus::Star);
    check(Rev.Count==7&&Rev.Count<24);
    check(EmberCalling::Range(Calling::Revenant,Focus::Star)==1900.f);
    check(EmberRun::Spread(0,Rev.Count)==-13.5f&&EmberRun::Spread(6,Rev.Count)==13.5f);
    for(int r=0;r<4;++r)for(int f=0;f<3;++f){
        const auto role=Calling(r);const auto form=Focus(f);
        const auto old=EmberRun::Weapon(form),now=EmberCalling::Weapon(role,form);
        const bool signature=r<3&&form==EmberCalling::StartingFocus(role);
        if(!signature){
            check(old.Count==now.Count&&old.Speed==now.Speed&&old.Damage==now.Damage&&old.Delay==now.Delay&&old.Radius==now.Radius);
            check(EmberCalling::Push(role,form)==EmberRun::Push(form));
            check(EmberCalling::Range(role,form)==3700.f);
        }
        check(now.Count<=7&&now.Count>0&&now.Delay>0&&now.Speed>0);
        EmberRun::Trial trial;trial.Role=role;
        check(std::abs(EmberCalling::CastInterval(trial,form)-trial.Interval()*now.Delay)<.00001f);
        trial.Ranks[int(EmberRun::Gift::Haste)]=10000;
        const float extreme=EmberCalling::CastInterval(trial,form);
        check(role==Calling::Revenant&&form==Focus::Star?extreme==.27f:extreme==trial.Interval()*now.Delay);
        // Same-form full-contact potential DPS within 2%; don't inflate combat.
        const float delta=now.Count*now.Damage/now.Delay/(old.Count*old.Damage/old.Delay);
        check(delta>=.98f&&delta<=1.02f);
        if(r!=1)for(float distance:{0.f,50.f,219.f,220.f,279.f})check(EmberCalling::Splash(role,distance,false)==EmberRun::Splash(distance,false));
    }
    // Actual Pulse-before-TickBolts order, last-travel impact with full .16s
    // slot lifetime. Worst-case haste and no early deaths, mixed frame periods.
    int peak=0,signaturePeak=0;std::uint64_t casts=0;
    for(int rank:{0,1,5,20,100,10000})
    for(int timing=0;timing<7;++timing)for(int mixed=0;mixed<6;++mixed){
        EmberRun::Trial trial;trial.Role=Calling::Revenant;trial.Ranks[int(EmberRun::Gift::Haste)]=rank;
        struct Slot{float Life=0,Flash=0;};std::array<Slot,24> pool{};
        float age=0,next=0;int shot=0;
        for(int frame=0;frame<9000;++frame){
            float dt=timing==0?1.f/240:timing==1?1.f/144:timing==2?1.f/60:timing==3?1.f/30:timing==4?1.f/10:timing==5?(frame%3==0?.1f:.009f):(frame%11==0?.17f:.017f);
            age+=dt;
            const auto form=mixed==0?Focus::Star:mixed==1?(shot%4<3?Focus::Star:Focus::Orb):
                mixed==2?Focus((unsigned(shot)*1103515245u+12345u)%3):
                mixed==3?(shot%2?Focus::Star:Focus::Orb):
                mixed==4?(shot%4==0?Focus::Star:Focus::Orb):(shot%4==0?Focus::Star:Focus::Lance);
            const auto spec=EmberCalling::Weapon(trial.Role,form);
            if(age>=next){
                int available=0;for(auto& b:pool)if(b.Life<=0&&b.Flash<=0)++available;
                check(available>=spec.Count);
                next=age+EmberCalling::CastInterval(trial,form);++shot;++casts;
                int remaining=spec.Count;for(auto& b:pool)if(remaining&&b.Life<=0&&b.Flash<=0){b.Life=EmberCalling::Range(trial.Role,form)/spec.Speed;b.Flash=0;--remaining;}
                check(remaining==0);
                int active=0;for(auto& b:pool)if(b.Life>0||b.Flash>0)++active;peak=std::max(peak,active);if(!mixed)signaturePeak=std::max(signaturePeak,active);
            }
            for(auto& b:pool){if(b.Flash>0){b.Flash=std::max(0.f,b.Flash-dt);continue;}if(b.Life<=0)continue;b.Life-=dt;if(b.Life<=0)b.Flash=.16f;}
        }
    }
    check(peak<=22&&signaturePeak<=14);
    std::printf("EMBER CALLING LOADOUT RULES PASS: %d checks, %llu casts, peak pool %d/24 (signature %d/24)\n",n,static_cast<unsigned long long>(casts),peak,signaturePeak);
}
