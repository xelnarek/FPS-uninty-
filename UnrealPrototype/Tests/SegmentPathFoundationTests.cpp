#include "../Source/EmberUE/EmberSegmentPath.h"
#include <cassert>
#include <cmath>
#include <cstdio>
#include <initializer_list>
#include <limits>
int main(){
 using namespace EmberSegmentPath;
 int Checks=0;const auto Check=[&](bool Ok){assert(Ok);++Checks;};
 const auto Eq=[](float A,float B,float T=.025f){return std::abs(A-B)<T;};
 Check(Segments==9&&BodyInstances==8&&MaxCentipedes==2&&MaxGiants==1);
 Check(SafeSpawn({1000,0},{1,0},{2400,0})&&!SafeSpawn({3300,0},{1,0},{0,0}));
 Check(!SafeSpawn({1000,0},{1,0},{1000,0}));
 Track Straight;Check(Straight.Reset({-2000,0},{1,0}));
 for(int I=0;I<=900;++I){
  const float X=-2000.f+I*3.1f;Check(Straight.Append({X,0}));
  for(int S=0;S<Segments;++S){
   const auto P=Straight.Position(S),F=Straight.Tangent(S);
   Check(Eq(P.X,X-S*SegmentSpacing)&&Eq(P.Y,0));
   Check(Eq(Length(F),1)&&F.X>.99f);
  }
 }
 const auto Frozen=Positions(Straight);for(int I=0;I<120;++I){Check(Straight.Append(Straight.Head));}
 for(int S=0;S<Segments;++S)Check(Eq(Length(Straight.Position(S)-Frozen[S]),0));
 const auto Before=Straight.Head;Check(!Straight.Append(Before+Vec{91,0})&&Length(Straight.Head-Before)==0);
 Check(!Straight.Append({std::numeric_limits<float>::quiet_NaN(),0}));
 Check(!Straight.Append({3400,0}));
 // Gentle sinusoidal head steering produces a bounded, separated trail.
 for(float Frame:{.0083333f,.0166667f,.0333333f,.05f,.10f,.5f}){
  Track Snake;Check(Snake.Reset({-1000,0},{1,0}));
  float Yaw=0,Seconds=0;Vec Head=Snake.Head;int Changed=0;
  for(int I=0;I<400;++I){
   const float Dt=EmberEnemyRules::SafeDt(Frame);
   Seconds+=Dt;
   const float Next=SteerYaw(Yaw,15.f,Seconds,Frame);
   Check(std::abs(Wrap(Next-Yaw))<=74.f*Dt+.001f);
   if(std::abs(Next-Yaw)>.05f)++Changed;
   Yaw=Next;const Vec F{std::cos(Yaw*Pi/180),std::sin(Yaw*Pi/180)};
   // keep the trial path within the real center boundary
   const Vec New=Head+F*(90.f*Dt);
   if(!InBounds(New))break;
   Check(Snake.Append(New));Head=New;
   for(int S=1;S<Segments;++S){
    const float Gap=Length(Snake.Position(S-1)-Snake.Position(S));
    Check(Gap>65&&Gap<=SegmentSpacing+1.f);
    Check(InBounds(Snake.Position(S))&&Eq(Length(Snake.Tangent(S)),1,.005f));
   }
  }
  Check(Changed>5);
 }
 const auto Open=CaptureLane({0,0},{1,0});Check(Open.Valid&&Eq(Open.Travel,MaxLaneTravel));
 for(int I=0;I<4;++I){const Vec M=LaneMark(Open,I);Check(Eq(M.X,MaxLaneTravel*(I+1)/4.f)&&Eq(M.Y,0));}
 const auto Edge=CaptureLane({CenterLimit-90,0},{1,0});Check(Edge.Valid&&Eq(Edge.Travel,90,.1f));
 Check(!CaptureLane({CenterLimit-5,0},{1,0}).Valid);
 // Every valid step is bounded and the warning route has the same end at hitches.
 for(float Frame:{.0166667f,.0333333f,.05f,.10f,.5f}){
  float Travelled=0;for(int I=0;I<500&&Travelled<Open.Travel-.0001f;++I)Travelled+=LaneStep(Open,Travelled,Frame);
  Check(Eq(Travelled,Open.Travel));
 }
 Check(SweptCircle({-100,0},{100,0},{0,20},25));
 Check(!SweptCircle({-100,0},{100,0},{0,26},25));
 SegmentPositions A{},B{};for(int I=0;I<Segments;++I){A[I]={-100.f+I*4.f,0};B[I]={100.f+I*4.f,0};}
 Check(AnySegmentContact(A,B,{0,20},0)&&!AnySegmentContact(A,B,{0,20},SegmentVertical+.1f));
 Check(!AnySegmentContact(A,B,{0,LaneHalfWidth+30.f},0));
 // The real actor owns one AttackClock; nine segments must not award nine hits.
 auto Spec=EmberEnemyRules::Get(1);Spec.Windup=LaneWarningSeconds;Spec.StrikeTime=LaneStrikeSeconds;
 EmberEnemyRules::AttackClock C;Check(C.Begin(Spec));int Hits=0;
 for(int I=0;I<200&&C.State!=EmberEnemyRules::Phase::Pursuit;++I){
  if(C.State==EmberEnemyRules::Phase::Strike&&AnySegmentContact(A,B,{0,0},0)&&C.ConsumeImpact())++Hits;
  C.Advance(.05f,Spec);
 }
 Check(Hits==1);
 Check(GiantWarningSeconds>1.5f&&GiantRecoverySeconds>2.f);
 Check(GiantFanContains({0,0},{1,0},{300,0},0));
 Check(!GiantFanContains({0,0},{1,0},{-100,0},0));
 Check(!GiantFanContains({0,0},{1,0},{0,300},0));
 Check(!GiantFanContains({0,0},{1,0},{GiantFanRadius+1,0},0));
 Check(!GiantFanContains({0,0},{1,0},{100,0},171));
 std::printf("EMBER SEGMENT FOUNDATION PASS: %d checks (distance history, nine poses, stopped chain, curved track, edge-clipped locked lane, swept shared impact, directional giant fan; INACTIVE)\n",Checks);
}
