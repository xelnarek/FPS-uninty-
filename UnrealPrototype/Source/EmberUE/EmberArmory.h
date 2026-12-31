#pragma once
#include "EmberCalling.h"
#include <array>
#include <cmath>

namespace EmberArmory {
enum class Slot { Orb,Lance,Star,Censer,Grimoire };
enum class Attack { Primary,Alternate,Special };
inline constexpr int SlotCount=5;
inline constexpr unsigned BaseMask=7,ExtraMask=24;
constexpr bool Valid(Slot S){return int(S)>=0&&int(S)<SlotCount;}
constexpr unsigned Availability(unsigned Mask,bool Joanna){
    Mask&=BaseMask|ExtraMask;
    return Joanna||(Mask&ExtraMask)!=ExtraMask?Mask&BaseMask:Mask;
}
constexpr bool Available(Slot S,unsigned Mask,bool Joanna){return Valid(S)&&(Availability(Mask,Joanna)&(1u<<int(S)))!=0;}
constexpr Slot BaseSlot(EmberRun::Focus F){return Slot(int(F));}
constexpr EmberRun::Focus Style(Slot S){
    return S==Slot::Lance||S==Slot::Grimoire?EmberRun::Focus::Lance:S==Slot::Star?EmberRun::Focus::Star:EmberRun::Focus::Orb;
}
constexpr Slot Next(Slot Current,unsigned Mask,bool Joanna,int Direction){
    const int Start=Valid(Current)?int(Current):0;
    for(int I=1;I<=SlotCount;++I){const int N=(Start+(Direction<0?-I:I)+SlotCount)%SlotCount;
        if(Available(Slot(N),Mask,Joanna))return Slot(N);}
    return Current;
}
struct Mastery {
    std::array<int,SlotCount> Ranks{};
    constexpr int Level(Slot S)const{return Valid(S)?Ranks[int(S)]:0;}
    constexpr bool CanCredit(Slot S,EmberRun::Gift G)const{
        return Valid(S)&&Level(S)<2&&(G==EmberRun::Gift::Talon||G==EmberRun::Gift::Haste);
    }
    bool Credit(Slot S,EmberRun::Gift G,bool Accepted){if(!Accepted||!CanCredit(S,G))return false;++Ranks[int(S)];return true;}
};
struct ShotSpec {
    EmberRun::Spell Spell{1,6400,1,1,5};
    float Range=3700,SpreadStep=4.5f,Push=35,SplashRadius=0,SplashPower=0;
    int ExtraPierces=0;
    float Falloff=1.f,FireFloor=0,SpecialCooldown=0;
};
constexpr ShotSpec Recipe(EmberRun::Calling Role,Slot S,Attack Mode,int Rank){
    using EmberRun::Focus;
    if(!Valid(S)||(Role==EmberRun::Calling::Joanna&&int(S)>=3))S=Slot::Orb;
    const auto F=Style(S);
    const bool Relic=Rank>=1,Awakened=Rank>=2;
    if(Mode==Attack::Primary){
        if(S==Slot::Censer)return {{3,5400,.48f,1.5f,4.2f},1800,10,22,160,.40f,0,1.f,.20f,0};
        if(S==Slot::Grimoire)return {{1,7600,2.05f,2.f,4.5f},4600,0,38,0,0,2,.8f,.18f,0};
        return {EmberCalling::Weapon(Role,F),EmberCalling::Range(Role,F),4.5f,EmberCalling::Push(Role,F),
            F==Focus::Orb?(Role==EmberRun::Calling::Seer?280.f:220.f):0.f,F==Focus::Orb?.65f:0.f,
            F==Focus::Lance?1:0,1.f,0,0};
    }
    if(Mode==Attack::Alternate){
        switch(S){
            case Slot::Orb:return {{2,6800,.62f,1.45f,4.5f},2800,8,25,Relic?220.f:180.f,Relic?.45f:.40f,0,1.f,.22f,0};
            case Slot::Lance:return {{2,9800,1.1f,2.3f,4.5f},3100,Relic?2.f:4.f,55,0,0,Relic?2:1,Relic?.65f:1.f,.23f,0};
            case Slot::Star:return {{Relic?5:3,7800,Relic?.50f:.84f,1.8f,4},3000,2.25f,20,0,0,0,1.f,.28f,0};
            case Slot::Censer:return {{1,4800,1.48f,1.65f,7},2200,0,45,Relic?270.f:230.f,.52f,0,1.f,.23f,0};
            case Slot::Grimoire:return {{1,12000,1.52f,1.65f,3.8f},4600,0,25,0,0,Relic?1:0,.65f,.18f,0};
        }
    }
    if(Mode==Attack::Special){
        switch(S){
            case Slot::Orb:return {{1,4200,3.f,1,7},1800,0,60,Awakened?400.f:340.f,.65f,0,1.f,1.f,8.f};
            case Slot::Lance:return {{1,10500,3.8f,1,Awakened?8.f:6.f},5200,0,Awakened?150.f:110.f,0,0,2,.76f,1.f,9.5f};
            case Slot::Star:return {{9,6300,.78f,1,4},Awakened?1900.f:1400.f,Awakened?4.5f:6.f,18,0,0,0,1.f,1.f,8.f};
            case Slot::Censer:return {{5,5000,.82f,1,4.5f},1400,8,30,Awakened?225.f:180.f,.38f,0,1.f,1.f,8.f};
            case Slot::Grimoire:return {{3,7500,1.35f,1,4},3700,5.5f,40,0,0,Awakened?2:1,Awakened?.72f:.75f,1.f,9.5f};
        }
    }
    return {};
}
inline float Interval(const EmberRun::Trial& T,Slot S,Attack Mode,int Rank){
    const auto Spec=Recipe(T.Role,S,Mode,Rank);
    if(Mode==Attack::Special)return Spec.FireFloor;
    if(Mode==Attack::Primary&&int(S)<3)return EmberCalling::CastInterval(T,Style(S));
    const float Seconds=T.Interval()*Spec.Spell.Delay;
    return Seconds<Spec.FireFloor?Spec.FireFloor:Seconds;
}
constexpr float Spread(const ShotSpec& S,int I){return (I-.5f*(S.Spell.Count-1))*S.SpreadStep;}
constexpr float Splash(const ShotSpec& S,float Distance,bool Direct){
    return Direct||Distance<0||S.SplashRadius<=0||Distance>=S.SplashRadius?0.f:S.SplashPower*(1.f-Distance/S.SplashRadius);
}
// Shape area force with the same per-cast Push as the direct hit. The legacy
// primary Orb (Push 35) retains its proven 48-unit splash scale exactly.
constexpr float SplashPush(const ShotSpec& S,float Weight){
    if(!(Weight>0.f)||!(S.Push>0.f)||!(S.SplashRadius>0.f)||!(S.SplashPower>0.f))return 0.f;
    return (Weight>S.SplashPower?S.SplashPower:Weight)*(48.f*(S.Push/35.f));
}
constexpr bool CanPierce(const ShotSpec& S,int Used){return Used>=0&&Used<2&&Used<S.ExtraPierces;}
constexpr float HitScale(const ShotSpec& S,int Used){return Used<=0?1.f:Used==1?S.Falloff:S.Falloff*S.Falloff;}
inline bool CanCast(float Age,float NextPrimary,float NextSpecial,bool Live,Attack Mode,int AvailableSlots,const ShotSpec& S){
    return Live&&std::isfinite(Age)&&std::isfinite(NextPrimary)&&std::isfinite(NextSpecial)&&
        Age>=0&&Age>=NextPrimary&&AvailableSlots>=S.Spell.Count&&S.Spell.Count>0&&S.Spell.Count<=9&&
        ((Mode==Attack::Primary||Mode==Attack::Alternate)||(Mode==Attack::Special&&Age>=NextSpecial&&S.SpecialCooldown>0.f));
}
}
