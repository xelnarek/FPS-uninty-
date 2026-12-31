#include "../Source/EmberUE/EmberRitualBridge.h"
#include "../Source/EmberUE/EmberFlow.h"
#include "../Source/EmberUE/EmberRitualMind.h"
#include "../Source/EmberUE/EmberArmory.h"
#include <limits>
#include <cassert>
#include <cmath>
#include <iostream>
int main(){using namespace EmberEclipse;using namespace EmberRitualBridge;using namespace EmberFlow;
 State flow;assert(MenuCount(Screen::Main)==4&&Item(Screen::Main,0)==Command::Start&&Item(Screen::Main,1)==Command::Settings&&Item(Screen::Main,2)==Command::Quit&&Item(Screen::Main,3)==Command::StartRitual);flow.Apply(Command::StartRitual);assert(flow.Page==Screen::Calling);assert(flow.Apply(Command::Choose)==EmberFlow::Effect::ResetRun&&flow.CanSimulate());
 flow.Page=Screen::RitualUrn;assert(!flow.CanSimulate()&&flow.Apply(Command::Choose)==EmberFlow::Effect::None&&flow.Page==Screen::RitualUrn);
 // Permanent rank is the disclosed gift. No invisible legacy Dread costs or final-urn HP sacrifice.
 for(int role=0;role<4;++role)for(int risk=0;risk<int(Risk::Count);++risk){
   EmberRun::Trial trial;trial.Role=EmberRun::Calling(role);trial.Dread=50;float hp=trial.MaxHP()*.5f;
   const auto p=EmberRitualBridge::Effect(Risk(risk));const float before=hp,priorMax=trial.MaxHP();
   assert(ApplyPact(trial,hp,Risk(risk))&&trial.Rank(p.Gift)==1&&hp>=1&&hp<=trial.MaxHP());
   assert(std::abs(hp-(before+trial.MaxHP()-priorMax))<.001f);
   assert(trial.Dread==(p.Gift==EmberRun::Gift::Sanity?0.f:50.f));
 }
 EmberRun::Trial dead;float hp=0;assert(!ApplyPact(dead,hp,Risk::BloodDebt));hp=1;
 assert(ApplyPact(dead,hp,Risk::GraveSight)&&hp==1);dead.Choosing=true;
 assert(!ApplyPact(dead,hp,Risk::BloodDebt));
 // Each risk family changes actual stage-rule inputs and remains neutral outside that stage.
 for(auto R:{Risk::BloodDebt,Risk::GraveSight}){
   const auto E=Rules(R);assert(Kind(R)==PactKind::Blood&&E.Incoming==1.20f&&E.Cast==1&&E.BrightRecovery==1&&E.KillHeal==3&&E.SealCharge);
   assert(HealAfterDefeat(20,100,R)==23&&HealAfterDefeat(99,100,R)==100&&HealAfterDefeat(0,100,R)==0);
 }
 for(auto R:{Risk::AshHaste,Risk::ColdEmber}){
   const auto E=Rules(R);assert(Kind(R)==PactKind::Cinder&&E.Incoming==1&&E.Cast==1.20f&&E.BrightRecovery==.60&&E.KillHeal==0&&E.SealCharge);
   assert(std::abs(PactCast(1.12f,R)-1.344f)<.001f&&PactCast(EmberBellEye::DamageBoost,R)==EmberBellEye::DamageBoost);
   EmberRitualMind::State A(8),B(8);for(int I=0;I<300;++I){A.Tick(.1,true,.12);B.Tick(.1,true,.12);}
   assert(std::abs(A.Sanity()-B.Sanity())<.001);const double Prior=A.Sanity();
   for(int I=0;I<100;++I){A.Tick(.1,true,.8);B.Tick(.1,true,.8,E.BrightRecovery);}
   assert(std::abs((B.Sanity()-Prior)/(A.Sanity()-Prior)-.60)<.001&&B.Light()==A.Light());
 }
 for(auto R:{Risk::HollowWard,Risk::SilentBell}){
   const auto E=Rules(R);assert(Kind(R)==PactKind::Hunt&&E.Incoming==1.10f&&E.Cast==1&&E.BrightRecovery==1&&E.KillHeal==0&&!E.SealCharge);
   HuntCharge H;H.Reset(2);EmberBellEye::State Bell;
   assert(!H.Defeat(1,R,1,400,0)&&!H.Defeat(2,R,0,400,0));
   assert(!H.Defeat(2,R,2,601,0)&&H.Progress()==0);
   assert(!H.Defeat(2,R,2,400,0)&&H.Progress()==0); // far kill cannot be replayed closer
   assert(!H.Defeat(2,R,3,std::numeric_limits<double>::quiet_NaN(),0)&&H.Progress()==0);
   for(int i=1;i<=3;++i)assert(!H.Defeat(2,R,3+i,600,0)&&H.Progress()==i);
   assert(H.Defeat(2,R,7,600,0)&&H.Progress()==0&&Bell.CreditHunt()&&Bell.Charges()==1);
   assert(!H.Defeat(2,R,7,500,1));
   for(int i=1;i<=3;++i)assert(!H.Defeat(2,R,7+i,450,1));
   assert(H.Defeat(2,R,11,450,1)&&Bell.CreditHunt()&&Bell.Charges()==2);
   assert(!Bell.CreditHunt()&&Bell.Charges()==2);
   for(int i=0;i<20;++i)assert(!H.Defeat(2,R,12+i,300,2)&&H.Progress()==0);
   H.Reset(3);assert(!H.Defeat(2,R,32,300,0)&&H.Progress()==0);
   assert(!H.Defeat(3,Risk::BloodDebt,33,300,0)&&H.Progress()==0);
   assert(!H.Defeat(3,R,34,400,0)&&H.Progress()==1);
   H.Reset(0);assert(!H.Defeat(3,R,35,400,0)&&H.Progress()==0);
 }
 // Pact modulation is separate from the actual Armory recipe and its per-slot
 // earned mastery. Every class/available slot/attack/rank uses the same cast
 // multiplier, without touching range/interval/stock initial class power.
 int PactArmoryCases=0;
 for(int role=0;role<4;++role)for(int slot=0;slot<EmberArmory::SlotCount;++slot){
   using namespace EmberArmory;
   const auto S=Slot(slot);const bool Joanna=role==int(EmberRun::Calling::Joanna);
   if(!Available(S,31,Joanna))continue;
   for(int rank=0;rank<=2;++rank)for(int mode=0;mode<3;++mode){
     EmberRun::Trial T;T.Role=EmberRun::Calling(role);Mastery M;
     for(int i=0;i<rank;++i)assert(M.Credit(S,EmberRun::Gift::Haste,true));
     const auto MBefore=M.Ranks;const auto Spec=Recipe(T.Role,S,Attack(mode),M.Level(S));
     const float Cadence=Interval(T,S,Attack(mode),M.Level(S));
     const float Base=T.Power()*Spec.Spell.Damage;
     for(float Multiplier:{.85f,1.f,1.12f,1.15f,EmberBellEye::DamageBoost}){
       const float NeutralPower=Base*Multiplier;
       for(auto R:{Risk::Count,Risk::BloodDebt,Risk::HollowWard,Risk::AshHaste,Risk::ColdEmber}){
         const bool Cinder=Kind(R)==PactKind::Cinder&&Multiplier!=EmberBellEye::DamageBoost;
         assert(std::abs(Base*PactCast(Multiplier,R)-NeutralPower*(Cinder?1.20f:1.f))<.001f);
         assert(M.Ranks==MBefore&&Interval(T,S,Attack(mode),M.Level(S))==Cadence);
         const auto After=Recipe(T.Role,S,Attack(mode),M.Level(S));
         assert(After.Spell.Count==Spec.Spell.Count&&After.Spell.Damage==Spec.Spell.Damage&&After.Range==Spec.Range&&After.ExtraPierces==Spec.ExtraPierces);
         ++PactArmoryCases;
       }
     }
     // Accepted urn gift changes Trial rank only, never the separately owned relic rank.
     float Hp=T.MaxHP()*.5f;assert(ApplyPact(T,Hp,Risk::GraveSight)&&M.Ranks==MBefore);
   }
 }
 assert(PactArmoryCases==4050);
 std::cout<<"EMBER PACT ARMORY RULES PASS: "<<PactArmoryCases<<" class/slot/mode/rank/multiplier cases; no mastery credit or recipe/cadence mutation\n";
 const auto Neutral=Rules(Risk::Count);assert(Neutral.Incoming==1&&Neutral.Cast==1&&Neutral.BrightRecovery==1&&Neutral.KillHeal==0&&Neutral.SealCharge);
 assert(PactCast(1.12f,Risk::Count)==1.12f&&HealAfterDefeat(20,100,Risk::Count)==20);
 for(Gate gate:{Gate::Miniboss,Gate::Boss}){const auto base=EmberEnemyRules::Get(Archetype(gate));auto boss=GateSpec(base,gate);assert(boss.Health>=6*base.Health&&boss.Windup>base.Windup&&boss.ImpactRadius>base.ImpactRadius&&boss.Damage>base.Damage&&!boss.SelfDestruct);assert(GateSpec(base,Gate::None).Health==base.Health);}
 std::cout<<"EMBER RITUAL BRIDGE PASS: optional flow, 24 permanent gifts, three stage effects, actual kill-heal, spell power/recovery, Hunt charge and gate stats\n";
}
