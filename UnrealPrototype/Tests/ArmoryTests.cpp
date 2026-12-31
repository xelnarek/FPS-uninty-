#include "../Source/EmberUE/EmberArmory.h"
#include <cassert>
#include <cstdio>
#include <array>
#include <algorithm>
#include <cmath>
#include <cstdint>
using namespace EmberArmory;
using EmberRun::Calling;
using EmberRun::Focus;
int main(){
    int n=0;auto check=[&](bool v){++n;assert(v);};
    check(Next(Slot::Star,31,false,1)==Slot::Censer);
    check(Next(Slot::Censer,31,false,1)==Slot::Grimoire);
    check(Next(Slot::Grimoire,31,false,1)==Slot::Orb);
    check(Next(Slot::Orb,31,false,-1)==Slot::Grimoire);
    check(Next(Slot::Star,31,true,1)==Slot::Orb);
    check(Next(Slot::Star,15,false,1)==Slot::Orb);
    check(Next(Slot::Star,23,false,1)==Slot::Orb);
    check(Next(Slot::Star,7,false,1)==Slot::Orb);
    for(int r=0;r<4;++r)for(int f=0;f<3;++f){
        const auto role=Calling(r);const auto slot=Slot(f);const auto form=Focus(f);
        const auto old=EmberCalling::Weapon(role,form);const auto s=Recipe(role,slot,Attack::Primary,0);
        check(old.Count==s.Spell.Count&&old.Speed==s.Spell.Speed&&old.Damage==s.Spell.Damage&&old.Delay==s.Spell.Delay&&old.Radius==s.Spell.Radius);
        check(s.Range==EmberCalling::Range(role,form)&&s.Push==EmberCalling::Push(role,form));
        check(s.ExtraPierces==(form==Focus::Lance?1:0)&&s.Falloff==1.f);
        if(form==Focus::Orb)for(float distance:{0.f,50.f,219.f,220.f,279.f,280.f})check(Splash(s,distance,false)==EmberCalling::Splash(role,distance,false));
        EmberRun::Trial trial;trial.Role=role;trial.Ranks[int(EmberRun::Gift::Haste)]=10000;
        check(Interval(trial,slot,Attack::Primary,0)==EmberCalling::CastInterval(trial,form));
    }
    // Area impulse uses the frozen cast recipe, not the current weapon or a
    // generic constant. Keep the legacy Orb primary push exactly unchanged.
    for(int r=0;r<4;++r){
        const auto orb=Recipe(Calling(r),Slot::Orb,Attack::Primary,0);
        for(float distance:{0.f,50.f,219.f,220.f,279.f,280.f}){
            const float weight=Splash(orb,distance,false);
            check(SplashPush(orb,weight)==weight*48.f);
        }
    }
    constexpr auto legacy=Recipe(Calling::Warden,Slot::Orb,Attack::Primary,0);
    constexpr auto heavy=Recipe(Calling::Warden,Slot::Orb,Attack::Special,2);
    constexpr auto censer=Recipe(Calling::Warden,Slot::Censer,Attack::Primary,0);
    check(SplashPush(heavy,.4f)>SplashPush(legacy,.4f));
    check(SplashPush(censer,.4f)<SplashPush(legacy,.4f));
    check(SplashPush(censer,-.1f)==0.f&&SplashPush(censer,0.f)==0.f);
    check(SplashPush(censer,2.f)==SplashPush(censer,censer.SplashPower));
    for(int role=0;role<4;++role)for(int slot=0;slot<5;++slot)for(int mode=0;mode<3;++mode)for(int rank=0;rank<=2;++rank){
        const auto spec=Recipe(Calling(role),Slot(slot),Attack(mode),rank);
        check(SplashPush(spec,Splash(spec,0.f,true))==0.f);
        check(SplashPush(spec,Splash(spec,spec.SplashRadius,false))==0.f);
        const float center=SplashPush(spec,Splash(spec,0.f,false));
        const float middle=SplashPush(spec,Splash(spec,spec.SplashRadius*.5f,false));
        check(center>=0.f&&center<=95.f&&std::isfinite(center));
        check(middle>=0.f&&middle<=center);
        if(spec.SplashRadius>0.f){check(center>0.f&&std::abs(middle-center*.5f)<.001f);}
        else check(center==0.f&&SplashPush(spec,1.f)==0.f);
    }
    const auto grim=Recipe(Calling::Warden,Slot::Grimoire,Attack::Primary,0);
    check(grim.Spell.Count==1&&grim.ExtraPierces==2&&grim.Range==4600&&grim.Falloff==.8f);
    check(CanPierce(grim,0)&&CanPierce(grim,1)&&!CanPierce(grim,2));
    check(HitScale(grim,0)==1&&HitScale(grim,1)==.8f&&std::abs(HitScale(grim,2)-.64f)<.00001f);
    for(int slot=0;slot<5;++slot){
        const auto s=Slot(slot);Mastery m;
        check(!m.Credit(s,EmberRun::Gift::Talon,false)&&!m.Credit(s,EmberRun::Gift::Blood,true));
        check(m.Credit(s,EmberRun::Gift::Talon,true)&&m.Level(s)==1);
        check(m.Credit(s,EmberRun::Gift::Haste,true)&&m.Level(s)==2);
        check(!m.Credit(s,EmberRun::Gift::Talon,true)&&m.Level(Next(s,31,false,1))==0);
        const auto a=Recipe(Calling::Warden,s,Attack::Alternate,0),b=Recipe(Calling::Warden,s,Attack::Alternate,1);
        check(a.SplashRadius!=b.SplashRadius||a.ExtraPierces!=b.ExtraPierces||a.Spell.Count!=b.Spell.Count);
        const auto c=Recipe(Calling::Warden,s,Attack::Special,1),d=Recipe(Calling::Warden,s,Attack::Special,2);
        check(c.SplashRadius!=d.SplashRadius||c.ExtraPierces!=d.ExtraPierces||c.Spell.Radius!=d.Spell.Radius||c.Range!=d.Range);
        m={};check(m.Level(s)==0);
    }
    for(int r=0;r<4;++r)for(int slot=0;slot<5;++slot)for(int mode=0;mode<3;++mode)for(int rank=0;rank<=2;++rank){
        const auto s=Recipe(Calling(r),Slot(slot),Attack(mode),rank);
        check(s.Spell.Count>0&&s.Spell.Count<=9&&s.Spell.Damage>0&&s.Range>0);
        check(s.ExtraPierces>=0&&s.ExtraPierces<=2&&s.SplashPower>=0&&s.SplashPower<=.65f);
        check(Spread(s,0)==-Spread(s,s.Spell.Count-1));
        check((mode==2)==(s.SpecialCooldown>0.f));
        check(!CanCast(0,0,0,false,Attack(mode),24,s));
        check(!CanCast(0,1,0,true,Attack(mode),24,s));
        check(!CanCast(0,0,0,true,Attack(mode),s.Spell.Count-1,s));
        check(CanCast(0,0,0,true,Attack(mode),s.Spell.Count,s));
        check(CanCast(0,0,1,true,Attack(mode),24,s)==(mode!=2));
    }
    int peak=0;std::uint64_t casts=0,specials=0,blockedPool=0;
    for(int role=0;role<4;++role)for(int rank:{0,10000})for(int timing=0;timing<7;++timing)for(int pattern=0;pattern<7;++pattern){
        EmberRun::Trial trial;trial.Role=Calling(role);trial.Ranks[int(EmberRun::Gift::Haste)]=rank;
        struct Particle{float Travel=0,Flash=0;};std::array<Particle,24> pool{};
        float age=0,next=0,special=0;unsigned shot=0;
        for(int frame=0;frame<9000;++frame){
            const float dt=timing==0?1.f/240:timing==1?1.f/144:timing==2?1.f/60:timing==3?1.f/30:timing==4?1.f/10:timing==5?(frame%3==0?.1f:.009f):(frame%11==0?.17f:.017f);
            age+=dt;
            const int count=role==3?3:5;
            const auto slot=pattern<5?Slot(pattern%count):Slot((shot*1103515245u+12345u)%unsigned(count));
            const auto mode=pattern==5?Attack::Primary:(shot%9==8&&age>=special?Attack::Special:shot%2?Attack::Alternate:Attack::Primary);
            const auto spec=Recipe(trial.Role,slot,mode,2);
            int available=0;for(auto& b:pool)if(b.Travel<=0&&b.Flash<=0)++available;
            if(age>=next&&(mode!=Attack::Special||age>=special)&&available<spec.Spell.Count)++blockedPool;
            if(CanCast(age,next,special,true,mode,available,spec)){
                if(mode==Attack::Special){check(age>=special);special=age+spec.SpecialCooldown;++specials;}
                next=age+Interval(trial,slot,mode,2);++shot;++casts;
                int left=spec.Spell.Count;for(auto& b:pool)if(left&&b.Travel<=0&&b.Flash<=0){b.Travel=spec.Range/spec.Spell.Speed;b.Flash=0;--left;}
                check(left==0);int active=0;for(auto& b:pool)if(b.Travel>0||b.Flash>0)++active;peak=std::max(peak,active);
            }
            for(auto& b:pool){if(b.Flash>0){b.Flash=std::max(0.f,b.Flash-dt);continue;}if(b.Travel<=0)continue;b.Travel-=dt;if(b.Travel<=0)b.Flash=.16f;}
        }
    }
    check(peak<=24&&specials>0&&casts>5000&&blockedPool==0);
    std::printf("EMBER ARMORY RULES PASS: %d checks, %llu casts, %llu specials, peak %d/24, pool blocks %llu\n",n,(unsigned long long)casts,(unsigned long long)specials,peak,(unsigned long long)blockedPool);
}
