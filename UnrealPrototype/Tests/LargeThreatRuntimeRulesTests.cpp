#include "../Source/EmberUE/EmberSegmentPath.h"
#include <cassert>
#include <cstdio>
int main(){
 using namespace EmberSegmentPath;
 using namespace EmberEnemyRules;
 static_assert(VariantCount==7&&TotalVariantCount==12);
 static_assert(int(Kind::Centipede)==7&&int(Kind::NightmareColossus)==8);
 int Count=0;
 for(int Age=0;Age<500;++Age)for(int Ordinal=1;Ordinal<=100;++Ordinal)for(int Alive:{0,47,48}){
  const int K=SpecialKind(3,Ordinal,float(Age),Alive,0,0,true);
  assert(SpecialKind(3,Ordinal,float(Age),Alive,0,0,false)==3);
  assert(K==3||(K==Centipede&&Age>=100&&Ordinal%11==0&&Alive<48)||(K==Giant&&Age>=180&&Ordinal%19==0&&Alive<48));
  assert(SpecialKind(3,Ordinal,float(Age),Alive,MaxCentipedes,MaxGiants,true)==3);++Count;
 }
 const Lane L=CaptureLane({0,0},{1,0});
 assert(L.Valid&&LaneContains(L,{120,105})&&!LaneContains(L,{120,106})&&!LaneContains(L,{-1,0})&&!LaneContains(L,{396,0}));
 for(float Dt:{.0166667f,.033333f,.05f,.10f,.5f}){
   auto S=Get(Centipede);AttackClock Clock;assert(Clock.Begin(S));float Travel=0;int Hits=0;Track T;assert(T.Reset({0,0},{1,0}));
   for(int I=0;I<1000&&Clock.State!=Phase::Pursuit;++I){
      const auto Before=Positions(T);const float Step=Clock.StrikeStep(Dt),Delta=LaneStep(L,Travel,Step);Travel+=Delta;
      assert(T.Append({Travel,0}));const auto After=Positions(T);
      if(Step>0&&LaneContains(L,{220,0})&&AnySegmentContact(Before,After,{220,0},40,79.8f)&&Clock.ConsumeImpact())++Hits;
      assert(!LaneContains(L,{-100,0}));Clock.Advance(Dt,S);++Count;
   }
   assert(Clock.State==Phase::Pursuit&&Hits==1&&std::abs(Travel-MaxLaneTravel)<.02f);
   S=Get(Giant);assert(Clock.Begin(S));Hits=0;
   for(int I=0;I<1000&&Clock.State!=Phase::Pursuit;++I){
       if(Clock.Advance(Dt,S)==Transition::Released&&GiantFanContains({0,0},{1,0},{300,0},-95)&&Clock.ConsumeImpact())++Hits;
       assert(!GiantFanContains({0,0},{1,0},{0,250},0));++Count;
   }
   assert(Clock.State==Phase::Pursuit&&Hits==1);
 }
 std::printf("EMBER LARGE THREAT RULES PASS: %d admission/clock checks, late caps, missing assets, shared bounded damage, warned lane and giant flank\n",Count);
}
