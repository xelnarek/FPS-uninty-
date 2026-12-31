#pragma once
#include "EmberEclipseRules.h"
#include "EmberBellEye.h"
#include "EmberRun.h"
#include "EmberEnemyRules.h"
namespace EmberRitualBridge {
// Permanent rank is the reward from the selected urn; tradeoffs act on
// the following stage, never by silently changing unrelated legacy Dread.
struct Pact{EmberRun::Gift Gift;};
constexpr Pact Effect(EmberEclipse::Risk risk){using R=EmberEclipse::Risk;using G=EmberRun::Gift;
 switch(risk){case R::BloodDebt:return {G::Blood};case R::AshHaste:return {G::Haste};case R::HollowWard:return {G::Ward};case R::GraveSight:return {G::Talon};case R::SilentBell:return {G::Step};case R::ColdEmber:return {G::Sanity};default:return {G::Count};}}
inline bool ApplyPact(EmberRun::Trial& trial,float& health,EmberEclipse::Risk risk){
 const auto p=Effect(risk);if(p.Gift==EmberRun::Gift::Count||trial.Choosing||!std::isfinite(health)||health<=0)return false;
 const float priorMax=trial.MaxHP();++trial.Ranks[int(p.Gift)];
 health=EmberRun::Clamp(health+trial.MaxHP()-priorMax,0.f,trial.MaxHP());
 if(p.Gift==EmberRun::Gift::Sanity)trial.Dread=0; // same gift as the ordinary draft
 return true;
}
struct StageRules {float Incoming=1.f,Cast=1.f;double BrightRecovery=1.;float KillHeal=0.f;bool SealCharge=true;};
constexpr StageRules Rules(EmberEclipse::Risk risk){using K=EmberEclipse::PactKind;
 switch(EmberEclipse::Kind(risk)){
    case K::Blood:return {1.20f,1.f,1.,3.f,true};
    case K::Cinder:return {1.f,1.20f,.60,0.f,true};
    case K::Hunt:return {1.10f,1.f,1.,0.f,false};
    default:return {};
 }
}
constexpr float PactCast(float base,EmberEclipse::Risk risk){
 // Existing Apotheosis remains the exclusive maximum instead of stacking.
 return base>=EmberBellEye::DamageBoost-.0001f?base:base*Rules(risk).Cast;
}
inline float HealAfterDefeat(float health,float max,EmberEclipse::Risk risk){
 if(!std::isfinite(health)||!std::isfinite(max)||health<=0||max<=0)return 0.f;
 return EmberRun::Clamp(health+Rules(risk).KillHeal,0,max);
}
// Authoritative caller supplies a successful Ritual event serial and actual
// defeated actor distance. Even a far/full-cap event is consumed, so it
// cannot be replayed with a different distance or after ringing the bell.
class HuntCharge {
 int Stage=0,Count=0;std::uint64_t LastSerial=0;
public:
 static constexpr int KillsPerCharge=4;
 static constexpr double Distance=600.;
 void Reset(int stage=0){Stage=stage>=2&&stage<=EmberEclipse::StageCount?stage:0;Count=0;LastSerial=0;}
 int Progress()const{return Count;}
 bool Defeat(int stage,EmberEclipse::Risk risk,std::uint64_t serial,double distance,int stored){
   if(!Stage||stage!=Stage||EmberEclipse::Kind(risk)!=EmberEclipse::PactKind::Hunt||serial<=LastSerial)return false;
   LastSerial=serial;
   if(!std::isfinite(distance)||distance<0||distance>Distance||stored<0||stored>=EmberBellEye::MaxCharges)return false;
   if(++Count<KillsPerCharge)return false;
   Count=0;return true;
 }
};
constexpr int Archetype(EmberEclipse::Gate gate){return gate==EmberEclipse::Gate::Miniboss?3:2;}
constexpr EmberEnemyRules::Spec GateSpec(EmberEnemyRules::Spec base,EmberEclipse::Gate gate){
 if(gate==EmberEclipse::Gate::None)return base;
 base.Health*=gate==EmberEclipse::Gate::Boss?9.f:6.f;base.Speed*=.82f;base.Windup*=1.24f;
 base.Damage*=gate==EmberEclipse::Gate::Boss?1.48f:1.28f;base.ImpactRadius*=gate==EmberEclipse::Gate::Boss?1.25f:1.12f;
 return base;
}
}
