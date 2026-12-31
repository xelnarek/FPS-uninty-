#pragma once
#include "EmberSegmentPath.h"
namespace EmberNightmare {
using EmberSegmentPath::Vec;
using EmberSegmentPath::Direction;
using EmberSegmentPath::Length;
using EmberSegmentPath::Dot;
using EmberSegmentPath::Finite;
inline constexpr int Bone=9,Mother=10,Reaper=11;
inline constexpr float ChannelRadius=235.f,ChannelRate=9.f,ChannelMax=18.f,InterruptDamage=2.5f;
inline constexpr float LeapDistance=410.f,LeapHeight=95.f,LeapRadius=135.f,LeapDuration=.48f;
constexpr int Cap(int Kind){return Kind==Mother?1:2;}
constexpr int Select(int Existing,int Ordinal,float Age,int Active,int Bones,int Mothers,int Reapers,bool Assets){
    if(!Assets||Active>=48||Ordinal<=4)return Existing;
    if(Age>=85&&Ordinal%13==0&&Reapers<Cap(Reaper))return Reaper;
    if(Age>=75&&Ordinal%17==0&&Mothers<Cap(Mother))return Mother;
    if(Age>=55&&Ordinal%9==0&&Bones<Cap(Bone))return Bone;
    return Existing;
}
inline float GuardDamage(Vec Facing,Vec IncomingFrom,EmberEnemyRules::Phase Phase,bool Weak){
    if(Weak||Phase==EmberEnemyRules::Phase::Recovery||Phase==EmberEnemyRules::Phase::Strike||!Finite(IncomingFrom)||Length(IncomingFrom)<1e-4f)return 1.f;
    return Dot(Direction(Facing),Direction(IncomingFrom))>=.5f?.35f:1.f;
}
inline bool BashContains(Vec Origin,Vec Facing,Vec Player,float DeltaZ){
    if(!Finite(Origin)||!Finite(Facing)||!Finite(Player)||!std::isfinite(DeltaZ)||std::abs(DeltaZ)>125)return false;
    const Vec D=Player-Origin;const float R=Length(D);
    return R<=270.f&&(R<1e-4f||Dot(Direction(Facing),Direction(D))>=.5f);
}
struct Channel{
    float DrainTotal=0,Hits=0;
    bool Broken=false;
    void Reset(){*this=Channel{};}
    bool Interrupt(float Damage,EmberEnemyRules::Phase Phase){
        if(Broken||(Phase!=EmberEnemyRules::Phase::Tell&&Phase!=EmberEnemyRules::Phase::Strike)||!std::isfinite(Damage)||Damage<=0)return false;
        Hits+=Damage;if(Hits<InterruptDamage)return false;Broken=true;return true;
    }
    float Drain(float Dt,bool Inside,bool Live){
        if(Broken||!Inside||!Live)return 0;
        const float Loss=std::min(ChannelMax-DrainTotal,ChannelRate*EmberEnemyRules::SafeDt(Dt));DrainTotal+=Loss;return Loss;
    }
};
inline bool ChannelContains(Vec Origin,Vec Player,float DeltaZ){return Finite(Origin)&&Finite(Player)&&std::isfinite(DeltaZ)&&std::abs(DeltaZ)<=155.f&&Length(Player-Origin)<=ChannelRadius;}
inline EmberSegmentPath::Lane CaptureLeap(Vec Origin,Vec Facing){
    using namespace EmberSegmentPath;
    if(!InBounds(Origin)||!Finite(Facing))return {};
    const Vec U=Direction(Facing);const float Along=Dot(Origin,U),Disc=Along*Along+CenterLimit*CenterLimit-Dot(Origin,Origin);
    if(Disc<0)return {};
    const float Distance=std::min(LeapDistance,std::max(0.f,-Along+std::sqrt(Disc)));
    return {Origin,U,Distance,Distance>=100.f};
}
inline float LeapTravel(const EmberSegmentPath::Lane& L,float Used,float Dt){return L.Valid&&std::isfinite(Used)&&Used>=0?std::min(std::max(0.f,L.Travel-Used),L.Travel/LeapDuration*EmberEnemyRules::SafeDt(Dt)):0.f;}
inline float LeapElevation(float Fraction){return LeapHeight*std::sin(EmberSegmentPath::Pi*std::clamp(Fraction,0.f,1.f));}
inline bool LandingContains(Vec Planned,Vec Actual,Vec Player,float DeltaZ){return Finite(Planned)&&Finite(Actual)&&Finite(Player)&&std::isfinite(DeltaZ)&&std::abs(DeltaZ)<=115&&Length(Actual-Planned)<=75&&Length(Player-Actual)<=LeapRadius;}
}
