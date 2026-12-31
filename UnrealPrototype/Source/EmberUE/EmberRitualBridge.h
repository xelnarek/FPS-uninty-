#pragma once
#include "EmberEclipseRules.h"
#include "EmberRun.h"
#include "EmberEnemyRules.h"
namespace EmberRitualBridge {
struct Pact{EmberRun::Gift Gift; float HealthCostFraction, DreadDelta;};
constexpr Pact Effect(EmberEclipse::Risk risk){using R=EmberEclipse::Risk;using G=EmberRun::Gift;
 switch(risk){case R::BloodDebt:return {G::Blood,.10f,0};case R::AshHaste:return {G::Haste,0,20};case R::HollowWard:return {G::Ward,0,20};case R::GraveSight:return {G::Talon,.15f,0};case R::SilentBell:return {G::Step,0,15};case R::ColdEmber:return {G::Sanity,.15f,-20};default:return {G::Count,0,0};}}
inline bool ApplyPact(EmberRun::Trial& trial,float& health,EmberEclipse::Risk risk){
 const auto p=Effect(risk);if(p.Gift==EmberRun::Gift::Count||!std::isfinite(health)||health<=0)return false;
 const float priorMax=trial.MaxHP();++trial.Ranks[int(p.Gift)];
 health=EmberRun::Clamp(health+trial.MaxHP()-priorMax-priorMax*p.HealthCostFraction,1.f,trial.MaxHP());
 trial.Dread=EmberRun::Clamp(trial.Dread+p.DreadDelta,0,100);return true;
}
constexpr int Archetype(EmberEclipse::Gate gate){return gate==EmberEclipse::Gate::Miniboss?3:2;}
constexpr EmberEnemyRules::Spec GateSpec(EmberEnemyRules::Spec base,EmberEclipse::Gate gate){
 if(gate==EmberEclipse::Gate::None)return base;
 base.Health*=gate==EmberEclipse::Gate::Boss?9.f:6.f;base.Speed*=.82f;base.Windup*=1.24f;
 base.Damage*=gate==EmberEclipse::Gate::Boss?1.48f:1.28f;base.ImpactRadius*=gate==EmberEclipse::Gate::Boss?1.25f:1.12f;
 return base;
}
}
