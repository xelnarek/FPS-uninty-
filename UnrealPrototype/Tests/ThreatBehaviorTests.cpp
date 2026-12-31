#include "../Source/EmberUE/EmberThreatBehavior.h"
#include "../Source/EmberUE/EmberPressure.h"
#include <cassert>
#include <cmath>
#include <cstdio>
#include <initializer_list>
#include <limits>
int main(){
 using namespace EmberThreatBehavior;
 using namespace EmberEnemyRules;
 int Checks=0;const auto Check=[&](bool Ok){assert(Ok);++Checks;};
 const auto Eq=[](float A,float B){return std::abs(A-B)<.003f;};
 for(int K=0;K<VariantCount;++K){
    const auto Old=Get(K),Gate=SpecFor(K,false),Ordinary=SpecFor(K,true);
    // Ritual gate inputs remain exactly the old Spec, with no ordinary behavior.
    Check(Old.Health==Gate.Health&&Old.Speed==Gate.Speed&&Old.Trigger==Gate.Trigger&&Old.StopRange==Gate.StopRange&&
     Old.Windup==Gate.Windup&&Old.StrikeTime==Gate.StrikeTime&&Old.Recovery==Gate.Recovery&&
     Old.ImpactRadius==Gate.ImpactRadius&&Old.Vertical==Gate.Vertical&&Old.Damage==Gate.Damage&&
     Old.RushSpeed==Gate.RushSpeed&&Old.SelfDestruct==Gate.SelfDestruct);
    Check(Ordinary.Health==Old.Health&&Ordinary.Damage==Old.Damage&&Ordinary.Windup==Old.Windup);
    Check(!LingeringZone(K,false)&&!ReverseAfterRecovery(K,false)&&Recovery(K,false,50,1,1,.1f).Seconds==0);
    Check(ApproachFlank(K,400,220,.2f,false)==.2f&&RetreatBand(K,123,false)==123&&OrbitScale(K,false)==.42f);
 }
 Check(SpecFor(Id(Kind::Oracle),true).StrikeTime==.55f&&Get(Id(Kind::Oracle)).StrikeTime==.12f);
 Check(LingeringZone(Id(Kind::Oracle),true)&&!LingeringZone(Id(Kind::AshWisp),true));
 Check(ApproachFlank(Id(Kind::Maw),440,220,.1f,true)>.80f);
 Check(ApproachFlank(Id(Kind::Maw),220,220,.1f,true)==.1f&&ApproachFlank(Id(Kind::Maw),1000,220,.1f,true)==.1f);
 Check(RetreatBand(Id(Kind::Oracle),450,true)==650&&RetreatBand(Id(Kind::AshWisp),560,true)==780);
 Check(OrbitScale(Id(Kind::AshWisp),true)>OrbitScale(Id(Kind::Oracle),true));
 Check(ReverseAfterRecovery(Id(Kind::AshWisp),true)&&!ReverseAfterRecovery(Id(Kind::Maw),true));
 for(float Dt:{.0083333f,.0166667f,.0333333f,.05f,.1f,.5f}){
  for(int K:{Id(Kind::Maw),Id(Kind::Oracle),Id(Kind::AshWisp)}){
   const auto S=SpecFor(K,true);
   const float Window=K==Id(Kind::Maw)?.46f:K==Id(Kind::Oracle)?.82f:.68f;
   AttackClock Clock;Check(Clock.Begin(S));float Moved=0,Seconds=0,Rush=0;
   int Releases=0,Reverses=0;
   for(int I=0;I<3000&&Clock.State!=Phase::Pursuit;++I){
    if(K==Id(Kind::Maw))Rush+=S.RushSpeed*Clock.StrikeStep(Dt);
    if(Clock.State==Phase::Recovery){
     const auto M=Recovery(K,true,250,Clock.Left,S.Recovery,Dt);
     Check(M.Seconds>=0&&M.Seconds<=SafeDt(Dt)+.0001f);
     Check(M.Retreat*M.Retreat+M.Orbit*M.Orbit<=1.0001f);
     Seconds+=M.Seconds;Moved+=S.Speed*M.Seconds*std::hypot(M.Retreat,M.Orbit);
    }
    const auto E=Clock.Advance(Dt,S);
    if(E==Transition::Released)++Releases;
    if(E==Transition::Recovered&&ReverseAfterRecovery(K,true))++Reverses;
   }
   Check(Clock.State==Phase::Pursuit&&Releases==1&&Eq(Seconds,Window));
   Check(Moved>5&&Moved<=S.Speed*Window+.01f);
   Check(Reverses==(K==Id(Kind::AshWisp)?1:0));
   if(K==Id(Kind::Maw))Check(Eq(Rush,221.f));
  }
  // An ordinary Oracle can hit a runner entering the fixed warned zone
  // after release; staying in the zone cannot cause a second hit.
  const auto S=SpecFor(Id(Kind::Oracle),true);
  AttackClock C;Check(C.Begin(S));
  for(int I=0;I<500&&C.State==Phase::Tell;++I){
   Check(!C.ConsumeImpact());C.Advance(Dt,S);
  }
  Check(C.State==Phase::Strike);
  Check(!Within((S.ImpactRadius+1)*(S.ImpactRadius+1),0,S.ImpactRadius,S.Vertical));
  float Delay=0;int Hits=0;
  while(C.State==Phase::Strike){
   if(Delay>=.18f&&Within(100.f*100.f,0,S.ImpactRadius,S.Vertical)&&C.ConsumeImpact())++Hits;
   Delay+=C.StrikeStep(Dt);C.Advance(Dt,S);
  }
  Check(Hits==1&&Eq(Delay,S.StrikeTime)&&!C.ConsumeImpact());
  // Avoiding the entire zone deals precisely zero.
  C.Reset();Check(C.Begin(S));Hits=0;
  for(int I=0;I<800&&C.State!=Phase::Pursuit;++I){
   if(C.State==Phase::Strike&&Within((S.ImpactRadius+10)*(S.ImpactRadius+10),0,S.ImpactRadius,S.Vertical)&&C.ConsumeImpact())++Hits;
   C.Advance(Dt,S);
  }
  Check(Hits==0);
  // One heal only on the ordinary priest's actual release, not every strike tick.
  const auto Priest=SpecFor(Id(Kind::BellPriest),true);
  C.Reset();Check(C.Begin(Priest));float HP=1.5f;int Heals=0;
  for(int I=0;I<1000&&C.State!=Phase::Pursuit;++I){
   if(C.Advance(Dt,Priest)==Transition::Released){
    HP+=SupportHeal(Id(Kind::Knight),true,true,HP,3.f);++Heals;
   }
  }
  Check(Heals==1&&Eq(HP,2.4f));
 }
 Check(Recovery(Id(Kind::Maw),true,1,.1f,.95f,.1f).Seconds==0);
 Check(RecoverySlice(1,1,.4f,std::numeric_limits<float>::quiet_NaN())==0);
 Check(RecoverySlice(-1,1,.4f,.1f)==0);
 Check(SupportScanCap==EmberPressure::HordeCap(10000)&&SupportScanInterval>=.4f);
 Check(SupportInRange(SupportRadius*SupportRadius,SupportVertical,SupportRadius));
 Check(!SupportInRange((SupportRadius+.1f)*(SupportRadius+.1f),0,SupportRadius));
 Check(!SupportInRange(1,SupportVertical+.1f,SupportRadius));
 Check(SupportHeal(Id(Kind::Knight),true,true,1,3)==.3f*3.f);
 Check(SupportHeal(Id(Kind::CinderGolem),true,true,.1f,8)==1.6f);
 Check(SupportHeal(Id(Kind::Knight),true,true,2.9f,3)==0.f);
 Check(SupportHeal(Id(Kind::Knight),true,false,1,3)==0.f);
 Check(SupportHeal(Id(Kind::Knight),false,true,1,3)==0.f);
 Check(SupportHeal(Id(Kind::BellPriest),true,true,1,4)==0.f);
 Check(SupportHeal(Id(Kind::Shatterling),true,true,.5f,2)==0.f);
 Check(SupportHeal(Id(Kind::Knight),true,true,0,3)==0.f);
 Check(SupportHeal(Id(Kind::Knight),true,true,1,-1)==0.f);
 Check(SupportHeal(Id(Kind::Knight),true,true,1,std::numeric_limits<float>::quiet_NaN())==0.f);
 Check(SupportPriority(100,1,3)>SupportPriority(30000,1,3));
 std::printf("EMBER THREAT BEHAVIORS PASS: %d checks (distinct ordinary movement, bounded 221cm rush, Oracle one-hit lingering area, one capped priest heal, gate exclusions, Wisp reversal)\n",Checks);
}
