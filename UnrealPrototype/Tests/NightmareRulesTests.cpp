#include "../Source/EmberUE/EmberNightmareRules.h"
#include "../Source/EmberUE/EmberRun.h"
#include "../Source/EmberUE/EmberRitualMind.h"
#include <cassert>
#include <cstdio>
int main(){
 using namespace EmberNightmare;
 using namespace EmberEnemyRules;
 static_assert(VariantCount==7&&TotalVariantCount==12&&int(Kind::BoneBreaker)==9&&int(Kind::WhisperMother)==10&&int(Kind::GraveReaper)==11);
 int Count=0;
 for(int Age=0;Age<400;++Age)for(int Ordinal=1;Ordinal<=100;++Ordinal)for(int Active:{0,47,48}){
    const int K=Select(2,Ordinal,float(Age),Active,0,0,0,true);
    assert(K==2||(K==Bone&&Age>=55&&Ordinal%9==0&&Active<48)||(K==Mother&&Age>=75&&Ordinal%17==0&&Active<48)||(K==Reaper&&Age>=85&&Ordinal%13==0&&Active<48));
    assert(Select(2,Ordinal,float(Age),Active,2,1,2,true)==2);
    assert(Select(2,Ordinal,float(Age),Active,0,0,0,false)==2);++Count;
 }
 for(int A=0;A<360;++A){
    const float Rad=A*EmberSegmentPath::Pi/180.f;const Vec P{std::cos(Rad),std::sin(Rad)};
    const float G=GuardDamage({1,0},P,Phase::Pursuit,false);
    if(P.X>.5001f)assert(G==.35f);else if(P.X<.4999f)assert(G==1.f);
    assert(GuardDamage({1,0},P,Phase::Recovery,false)==1.f&&GuardDamage({1,0},P,Phase::Tell,true)==1.f);
    if(std::abs(P.X-.5f)>.00001f){assert(BashContains({0,0},{1,0},P*200.f,0)==(P.X>=.5f));}
    ++Count;
 }
 assert(!BashContains({0,0},{1,0},{280,0},0)&&!BashContains({0,0},{1,0},{20,0},126)&&!BashContains({0,0},{1,0},{-20,0},0));
 assert(GuardDamage({1,0},{0,0},Phase::Pursuit,false)==1.f);
 for(float Dt:{.0166667f,.033333f,.05f,.10f,.5f}){
    Channel C;EmberRun::Trial T;EmberRitualMind::State Mind;AttackClock A;auto S=Get(Mother);assert(A.Begin(S));
    float Drain=0;for(int I=0;I<1000&&A.State!=Phase::Pursuit;++I){
       float Step=A.StrikeStep(Dt);float Loss=C.Drain(Step,true,true);Drain+=Loss;T.AddDread(Loss);Mind.ApplyPressure(Loss,true);A.Advance(Dt,S);++Count;
    }
    assert(std::abs(Drain-18.f)<.002f&&std::abs(T.Dread-18.f)<.002f&&std::abs(Mind.Sanity()-82.f)<.002f&&T.XP==0);
    C.Reset();assert(C.Drain(.1f,false,true)==0&&C.Drain(.1f,true,false)==0);
    assert(!C.Interrupt(1.25f,Phase::Tell)&&C.Interrupt(1.25f,Phase::Strike)&&C.Drain(.1f,true,true)==0&&!C.Interrupt(100,Phase::Tell));
    assert(!Mind.ApplyPressure(NAN,true)&&!Mind.ApplyPressure(.5,false));
    assert(ChannelContains({0,0},{235,0},155)&&!ChannelContains({0,0},{236,0},155)&&!ChannelContains({0,0},{235,0},156));
    S=Get(Reaper);A.Reset();assert(A.Begin(S));const auto L=CaptureLeap({0,0},{1,0});float Travel=0,Peak=0;int Landed=0;
    for(int I=0;I<1000&&A.State!=Phase::Pursuit;++I){
       float Step=A.StrikeStep(Dt);if(Step>0){Travel+=LeapTravel(L,Travel,Step);float F=std::clamp(1.f-(A.Left-Step)/S.StrikeTime,0.f,1.f);Peak=std::max(Peak,LeapElevation(F));
        if(F>=.9999f&&LandingContains({410,0},{Travel,0},{410,110},43)&&A.ConsumeImpact())++Landed;}
       A.Advance(Dt,S);++Count;
    }
    assert(std::abs(Travel-410.f)<.002f&&Peak>80&&Landed==1);
    assert(!LandingContains({410,0},{310,0},{310,0},0)&&!LandingContains({410,0},{410,0},{410,136},0));
 }
 assert(!CaptureLeap({3380,0},{1,0}).Valid);
 std::printf("EMBER NIGHTMARE RULES PASS: %d admission/guard/channel/leap checks, 12 stable IDs, bounded Dread and Ritual sanity, one warned landing\n",Count);
}
