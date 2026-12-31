#include "../Source/EmberUE/EmberRitualBridge.h"
#include "../Source/EmberUE/EmberFlow.h"
#include <cassert>
#include <cmath>
#include <iostream>
int main(){using namespace EmberEclipse;using namespace EmberRitualBridge;using namespace EmberFlow;
 State flow;assert(MenuCount(Screen::Main)==4&&Item(Screen::Main,0)==Command::Start&&Item(Screen::Main,1)==Command::Settings&&Item(Screen::Main,2)==Command::Quit&&Item(Screen::Main,3)==Command::StartRitual);flow.Apply(Command::StartRitual);assert(flow.Page==Screen::Calling);assert(flow.Apply(Command::Choose)==EmberFlow::Effect::ResetRun&&flow.CanSimulate());
 flow.Page=Screen::RitualUrn;assert(!flow.CanSimulate()&&flow.Apply(Command::Choose)==EmberFlow::Effect::None&&flow.Page==Screen::RitualUrn);
 for(int role=0;role<4;++role)for(int risk=0;risk<int(Risk::Count);++risk){EmberRun::Trial trial;trial.Role=EmberRun::Calling(role);trial.Dread=50;float hp=trial.MaxHP()*.5f;const auto p=EmberRitualBridge::Effect(Risk(risk));const float before=hp, priorMax=trial.MaxHP();assert(ApplyPact(trial,hp,Risk(risk)));assert(trial.Rank(p.Gift)==1&&hp>=1&&hp<=trial.MaxHP());assert(std::abs(hp-(before+trial.MaxHP()-priorMax-priorMax*p.HealthCostFraction))<.001f);assert(trial.Dread==50+p.DreadDelta);}
 EmberRun::Trial dead;float hp=0;assert(!ApplyPact(dead,hp,Risk::BloodDebt));hp=1;assert(ApplyPact(dead,hp,Risk::GraveSight)&&hp==1);
 for(Gate gate:{Gate::Miniboss,Gate::Boss}){const auto base=EmberEnemyRules::Get(Archetype(gate));auto boss=GateSpec(base,gate);assert(boss.Health>=6*base.Health&&boss.Windup>base.Windup&&boss.ImpactRadius>base.ImpactRadius&&boss.Damage>base.Damage&&!boss.SelfDestruct);assert(GateSpec(base,Gate::None).Health==base.Health);}
 std::cout<<"EMBER RITUAL BRIDGE PASS: optional flow, 24 actual pact effects, nonlethal cost and distinct gate stats\n";
}
