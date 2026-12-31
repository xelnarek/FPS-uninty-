#pragma once
#include "EmberEnemyRules.h"
#include <algorithm>
#include <cmath>

namespace EmberThreatBehavior {
using EmberEnemyRules::Kind;
using EmberEnemyRules::Spec;
using EmberEnemyRules::SafeDt;
constexpr int Id(Kind K){return int(K);}
// Every rule here is for ordinary enemies only. Ritual gate stats and
// pursuit/attack clocks retain their prior exact behavior.
constexpr Spec SpecFor(int KindId,bool Ordinary){
    Spec S=EmberEnemyRules::Get(KindId);
    if(Ordinary&&KindId==Id(Kind::Oracle))S.StrikeTime=.55f;
    return S;
}
constexpr bool LingeringZone(int KindId,bool Ordinary){return Ordinary&&KindId==Id(Kind::Oracle);}
inline float ApproachFlank(int KindId,float Distance,float Trigger,float Previous,bool Ordinary){
    if(!Ordinary||KindId!=Id(Kind::Maw)||!std::isfinite(Distance)||!std::isfinite(Trigger))return Previous;
    // A flanking arc is visible immediately in the opening; commit only when
    // the original tell trigger is reached. At long range use normal pressure.
    const float Near=std::clamp((Distance-Trigger)/110.f,0.f,1.f);
    const float Far=std::clamp((980.f-Distance)/300.f,0.f,1.f);
    return std::max(Previous,.88f*Near*Far);
}
constexpr float RetreatBand(int KindId,float Previous,bool Ordinary){
    if(!Ordinary)return Previous;
    return KindId==Id(Kind::Oracle)?650.f:KindId==Id(Kind::AshWisp)?780.f:
           KindId==Id(Kind::BellPriest)?180.f:Previous;
}
constexpr float OrbitScale(int KindId,bool Ordinary){
    if(!Ordinary)return .42f;
    return KindId==Id(Kind::Oracle)?.29f:KindId==Id(Kind::AshWisp)?.66f:KindId==Id(Kind::BellPriest)?.36f:.42f;
}
constexpr bool ReverseAfterRecovery(int KindId,bool Ordinary){return Ordinary&&KindId==Id(Kind::AshWisp);}
struct RecoveryMotion {float Retreat=0,Orbit=0,Seconds=0;};
inline float RecoverySlice(float Left,float Duration,float Window,float Dt){
    if(!std::isfinite(Left)||!std::isfinite(Duration)||!std::isfinite(Window)||Left<=0||Duration<=0||Window<=0)return 0.f;
    const float Elapsed=std::clamp(Duration-Left,0.f,Duration);
    return std::min({SafeDt(Dt),Left,std::max(0.f,Window-Elapsed)});
}
inline RecoveryMotion Recovery(int KindId,bool Ordinary,float Distance,float Left,float Duration,float Dt){
    if(!Ordinary||!std::isfinite(Distance))return {};
    switch(KindId){
    case Id(Kind::Maw):return {Distance<390.f?.78f:.12f,.25f,RecoverySlice(Left,Duration,.46f,Dt)};
    case Id(Kind::Oracle):return {Distance<670.f?.64f:.0f,.26f,RecoverySlice(Left,Duration,.82f,Dt)};
    case Id(Kind::AshWisp):return {Distance<930.f?.55f:.12f,.80f,RecoverySlice(Left,Duration,.68f,Dt)};
    default:return {};
    }
}

// One ordinary wounded ally per actual priest release. No resurrection,
// no self/other priests or self-destructing units, no Ritual gate healing.
constexpr float SupportRadius=330.f, SupportSearchRadius=760.f, SupportVertical=180.f, SupportScanInterval=.42f;
constexpr int SupportScanCap=48;
constexpr bool CanBeSupported(int KindId,bool Ordinary,bool Alive){
    return Ordinary&&Alive&&KindId>=0&&KindId<EmberEnemyRules::VariantCount&&
           KindId!=Id(Kind::BellPriest)&&KindId!=Id(Kind::Shatterling);
}
inline float SupportNeed(float Current,float Maximum){
    if(!std::isfinite(Current)||!std::isfinite(Maximum)||Current<=0.f||Maximum<=0.f||Current>=Maximum)return 0.f;
    const float Missing=Maximum-Current;
    return Missing>=.15f*Maximum?Missing:0.f;
}
inline float SupportHeal(int KindId,bool Ordinary,bool Alive,float Current,float Maximum){
    if(!CanBeSupported(KindId,Ordinary,Alive))return 0.f;
    const float Missing=SupportNeed(Current,Maximum);
    return Missing>0.f?std::min({Missing,Maximum*.30f,1.6f}):0.f;
}
inline bool SupportInRange(float HorizontalSq,float DeltaZ,float Radius){
    return EmberEnemyRules::Within(HorizontalSq,DeltaZ,Radius,SupportVertical);
}
inline float SupportPriority(float HorizontalSq,float Current,float Maximum){
    if(!std::isfinite(HorizontalSq)||HorizontalSq<0||SupportNeed(Current,Maximum)<=0)return -1.f;
    // Prefer a nearby, meaningfully wounded ally, then deterministic actor iteration.
    return (Maximum-Current)/Maximum-.35f*HorizontalSq/(SupportSearchRadius*SupportSearchRadius);
}
}
