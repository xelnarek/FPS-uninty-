#include "../Source/EmberUE/EmberEclipseRules.h"
#include <cassert>
#include <cstdint>
#include <iostream>
#include <limits>
using namespace EmberEclipse;
int main(){
 int checks=0; auto check=[&](bool ok){++checks;assert(ok);};
 check(TargetSeconds>=900&&TargetSeconds<=1200);
 check(AshAward(0,0,0,0)==0);check(AshAward(42,3,2,1)==198);
 check(AshAward(10,2,1,0)==49);
 check(!AshAward(-1,0,1,0));check(!AshAward(0,0,6,0));check(!AshAward(std::numeric_limits<std::int64_t>::max(),0,1,0));
 check(AshAward(MaxCount,MaxCount,5,MaxCount)==73000375);check(!AshAward(0,MaxCount+1,0,0));check(!AshAward(0,0,-1,0));
 check(PDThreshold(1)==120);check(PDThreshold(2)==228);check(PDThreshold(3)==372);check(!PDThreshold(0));check(!PDThreshold(MaxLevel+1));
 for(int l=2;l<=MaxLevel;++l)check(*PDThreshold(l)>*PDThreshold(l-1));
 for(std::uint32_t seed=0;seed<256;++seed){
   Ritual a(seed), b(seed);std::uint64_t id=1;
   check(a.Stage()==1&&a.State()==Phase::Active&&a.ActiveRisk()==Risk::Count);check(!a.ChooseUrn(1));check(!a.BeginEndless());
   for(int stage=1;stage<=StageCount;++stage){
     check(a.Stage()==stage&&a.State()==Phase::Active);check(a.ActiveRisk()==(stage>1?a.Selected(stage-1):Risk::Count));const auto goal=Goal(stage);
     check(!a.Report(stage+1,id,Event::Kill));check(!a.Report(stage,id,Event::Boss));
     for(int k=0;k<goal.Kills;++k){check(a.Report(stage,id,Event::Kill));check(!a.Report(stage,id,Event::Kill));check(b.Report(stage,id,Event::Kill));++id;}
     for(int k=0;k<goal.Seals;++k){check(a.Report(stage,id,Event::Seal));check(b.Report(stage,id,Event::Seal));++id;}
     check(a.State()==Phase::Active);check(!a.GateSpawned(stage,goal.GateKind));
     a.Tick(goal.Seconds,false);b.Tick(goal.Seconds,false);check(a.Elapsed()==0);
     a.Tick(std::numeric_limits<double>::quiet_NaN(),true);check(a.Elapsed()==0);
     for(int sec=0;sec<goal.Seconds;++sec){for(int step=0;step<10;++step){a.Tick(.1,true);b.Tick(.1,true);}}
     if(goal.GateKind!=Gate::None){
       check(a.State()==Phase::AwaitGate);check(!a.Report(stage,id,goal.GateKind==Gate::Miniboss?Event::Miniboss:Event::Boss));
       check(!a.GateSpawned(stage,goal.GateKind==Gate::Miniboss?Gate::Boss:Gate::Miniboss));
       check(a.GateSpawned(stage,goal.GateKind));check(!a.GateSpawned(stage,goal.GateKind));check(b.GateSpawned(stage,goal.GateKind));
       check(a.Report(stage,id,goal.GateKind==Gate::Miniboss?Event::Miniboss:Event::Boss));
       check(b.Report(stage,id,goal.GateKind==Gate::Miniboss?Event::Miniboss:Event::Boss));++id;
     }
     check(a.State()==Phase::Urn&&a.Completed()==stage&&a.ActiveRisk()==Risk::Count);check(!a.ChooseUrn(-1));check(!a.ChooseUrn(3));
     const auto o=a.Offer();check(o==b.Offer()&&o[0]!=o[1]&&o[0]!=o[2]&&o[1]!=o[2]);
     // Old generator sampled arbitrary gifts and can omit entire tactical routes.
     auto family=[](Risk r){return (r==Risk::BloodDebt||r==Risk::GraveSight)?0:(r==Risk::AshHaste||r==Risk::ColdEmber)?1:2;};
     check(family(o[0])!=family(o[1])&&family(o[1])!=family(o[2])&&family(o[0])!=family(o[2]));
     check(a.ChooseUrn(0)&&b.ChooseUrn(0));check(!a.ChooseUrn(0));check(a.Selected(stage)==o[0]);
   }
   check(a.State()==Phase::Cleared&&a.Completed()==StageCount&&a.BeginEndless());check(!a.BeginEndless());
   check(a.State()==Phase::Endless&&a.Completed()==StageCount&&a.ActiveRisk()==Risk::Count);a.Fail();check(a.State()==Phase::Failed&&a.Completed()==StageCount);
 }
 Ritual noKills(42);for(int i=0;i<2000;++i)noKills.Tick(.1,true);check(noKills.State()==Phase::Active&&noKills.Completed()==0);
 check(!noKills.Report(1,0,Event::Kill));check(noKills.Report(1,8,Event::Kill));check(!noKills.Report(1,7,Event::Kill));check(!noKills.Report(2,9,Event::Kill));
 noKills.Tick(10000,true);check(noKills.Elapsed()<201);
 Ritual fail(5);fail.Fail();check(fail.State()==Phase::Failed&&!fail.Report(1,1,Event::Kill));fail.Tick(.1,true);check(fail.Elapsed()==0);
 std::cout<<"EMBER ECLIPSE RULES PASS: "<<checks<<" checks (5 stages, gate spawn/defeat, deterministic urn, pause/death, exact economy)\n";
}
