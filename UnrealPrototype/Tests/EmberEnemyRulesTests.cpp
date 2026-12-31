#include "../Source/EmberUE/EmberEnemyRules.h"
#include "../Source/EmberUE/EmberRun.h"
#include "../Source/EmberUE/EmberPressure.h"
#include <cassert>
#include <cmath>
#include <cstdio>
#include <initializer_list>
int main(){
 using namespace EmberEnemyRules;
 // Weapon cadence is deliberately slower and role-specific.
 assert(EmberRun::Weapon(EmberRun::Focus::Star).Count==3);
 assert(EmberRun::Weapon(EmberRun::Focus::Star).Speed<4500.f);
 assert(EmberRun::Weapon(EmberRun::Focus::Lance).Delay>EmberRun::Weapon(EmberRun::Focus::Orb).Delay);
 EmberRun::Trial warden,seer,revenant;
 warden.Role=EmberRun::Calling::Warden;
 seer.Role=EmberRun::Calling::Seer;
 revenant.Role=EmberRun::Calling::Revenant;
 assert(warden.Interval()>seer.Interval()&&seer.Interval()>revenant.Interval());
 assert(warden.Interval()>.7f&&seer.Interval()>.6f&&revenant.Interval()>.5f);
 warden.Ranks[int(EmberRun::Gift::Haste)]=4;
 assert(warden.Interval()<.5f&&warden.Interval()>.3f);
 assert(warden.MaxHP()>revenant.MaxHP()&&revenant.MaxHP()>seer.MaxHP());
 assert(seer.Power()>warden.Power()&&warden.Power()>revenant.Power());
 assert(warden.GiftSynergy(EmberRun::Gift::Ward));
 assert(seer.GiftSynergy(EmberRun::Gift::Talon));
 assert(revenant.GiftSynergy(EmberRun::Gift::Blood));
 assert(warden.GiftRarity(EmberRun::Gift::Ward)==1);
 assert(seer.GiftRarity(EmberRun::Gift::Talon)==1);
 static_assert(VariantCount==7 && int(Kind::Knight)==0 && int(Kind::Maw)==1 && int(Kind::Oracle)==2 && int(Kind::BellPriest)==3 && int(Kind::Shatterling)==4 && int(Kind::CinderGolem)==5 && int(Kind::AshWisp)==6);
 const auto knight=Get(0),maw=Get(1),oracle=Get(2),priest=Get(3),shatter=Get(4),golem=Get(5),wisp=Get(6);
 assert(knight.Windup>maw.Windup && maw.RushSpeed>0 && knight.RushSpeed==0);
 assert(oracle.Trigger>priest.Trigger && oracle.ImpactRadius<priest.ImpactRadius && shatter.SelfDestruct && !priest.SelfDestruct);
 assert(golem.Health>shatter.Health&&golem.Speed<knight.Speed&&golem.Windup>wisp.Windup);
 assert(wisp.Trigger>oracle.Trigger&&wisp.Speed<oracle.Speed&&!golem.SelfDestruct&&!wisp.SelfDestruct);
 assert(Within(100.f*100.f,115.f,100.f,115.f));
 assert(!Within(10001.f,0.f,100.f,115.f));
 assert(!Within(1.f,115.001f,100.f,115.f));
 assert(TurnRate(0)>0&&TurnRate(1)>TurnRate(2)&&TurnRate(4)>TurnRate(3));
 assert(TurnAlpha(0.f,7.f)==0.f&&TurnAlpha(NAN,7.f)==0.f);
 assert(TurnAlpha(.016f,7.f)>0.f&&TurnAlpha(.016f,7.f)<1.f);
 assert(TurnAlpha(.05f,7.f)>TurnAlpha(.016f,7.f));
 assert(TurnAlpha(.016f,12.f)>TurnAlpha(.016f,7.f));
 assert(TurnAlpha(.016f,NAN)==0.f&&TurnAlpha(.016f,0.f)==0.f);
 // Restore prior 221 cm rush regression across regular and hitch-sized frames.
 for(float frame:{.0166667f,.0333333f,.05f,.10f,.5f}){
   AttackClock c;assert(c.Begin(maw));float distance=0;int impacts=0;
   for(int i=0;i<500&&c.State!=Phase::Pursuit;i++){
     const float travel=c.StrikeStep(frame);distance+=maw.RushSpeed*travel;
     if(travel>0&&c.ConsumeImpact())++impacts;
     c.Advance(frame,maw);
   }
   assert(c.State==Phase::Pursuit&&std::abs(distance-maw.StrikeTime*maw.RushSpeed)<.01f&&impacts==1);
 }
 assert(MotionAlpha(.1f)>MotionAlpha(.05f));
 assert(std::abs((1.f-MotionAlpha(.05f))*(1.f-MotionAlpha(.05f))-(1.f-MotionAlpha(.1f)))<.00001f);
 // Seven unique tell IDs, seven unique crests, separate lifecycle markers.
 bool used[FxCrest+VariantCount]={};
 assert(VisualStyle(-1,false,false,true,false,false)==-1&&VisualStyle(VariantCount,false,false,true,false,false)==-1);
 assert(VisualStyle(0,false,false,false,false,false)==-1&&VisualTintIndex(-1)==-1);
 for(int id=0;id<VariantCount;++id){
   const int tell=VisualStyle(id,false,false,true,true,true),crest=VisualStyle(id,false,false,false,false,true);
   assert(tell==id&&crest==FxCrest+id&&!used[tell]&&!used[crest]);
   used[tell]=used[crest]=true;
   assert(VisualTintIndex(tell)==id&&VisualTintIndex(crest)==id);
   assert(VisualStyle(id,false,false,false,true,true)==FxHit);
   assert(VisualStyle(id,false,true,true,true,true)==FxStrike);
   assert(VisualStyle(id,true,true,true,true,true)==FxDeath);
 }
 for(int id:{FxHit,FxStrike,FxDeath}){assert(!used[id]&&VisualTintIndex(id)==id);used[id]=true;}
 for(bool present:used)assert(present);
 assert(VisualTintIndex(FxCrest+VariantCount)==-1);
 assert(!Within(NAN,0.f,100.f,115.f) && !Within(-1.f,0.f,100.f,115.f));
 AttackClock clock; assert(clock.State==Phase::Pursuit && clock.Begin(maw));
 assert(!clock.Begin(maw)&&clock.Advance(NAN,maw)==Transition::None&&clock.Advance(-1.f,maw)==Transition::None);
 assert(clock.Advance(10.f,maw)==Transition::None); // a hitch cannot bypass the warning
 for(int i=0;i<20&&clock.State==Phase::Tell;i++)clock.Advance(.05f,maw);
 assert(clock.State==Phase::Strike&&clock.ConsumeImpact()&&!clock.ConsumeImpact());
 for(int i=0;i<50&&clock.State!=Phase::Pursuit;i++)clock.Advance(.10f,maw);
 assert(clock.State==Phase::Pursuit&&clock.Begin(maw));
 clock.Reset();assert(clock.State==Phase::Pursuit&&!clock.ConsumeImpact());
 for(int kind=0;kind<VariantCount;kind++){
   auto spec=Get(kind); assert(spec.Health>0&&spec.Speed>0&&spec.Windup>=.40f&&spec.Recovery>=.80f);
   AttackClock c;assert(c.Begin(spec));int events=0,hits=0;
   for(int i=0;i<300&&c.State!=Phase::Pursuit;i++){if(c.Advance(.05f,spec)==Transition::Released)events++;if(c.ConsumeImpact())hits++;}
   assert(c.State==Phase::Pursuit&&events==1&&hits==1);
 }
 int seen[VariantCount]={}; for(int i=0;i<700;i++){
   const auto early=EmberPressure::EnemyKind(i,5);
   const auto mixed=EmberPressure::EnemyKind(i,45);
   assert(early>=0&&early<=1);
   assert(mixed>=0&&mixed<=3);
   assert(EmberPressure::EnemyKind(i,89)<5);
   assert(EmberPressure::EnemyKind(i,149)!=4);
   assert(EmberPressure::EnemyKind(10,209)!=5&&EmberPressure::EnemyKind(10,209)!=6);
   assert(EmberPressure::EnemyKind(10,210)==5);
   assert(EmberPressure::EnemyKind(12,299)!=6&&EmberPressure::EnemyKind(12,300)==6);
   auto k=EmberPressure::EnemyKind(i,420);assert(k>=0&&k<VariantCount);seen[k]++;
 }
 for(auto n:seen)assert(n>25&&n<350);
 assert(EmberPressure::EliteSpawn(10,24)&&!EmberPressure::EliteSpawn(9,24));
 assert(EmberPressure::HordeCap(5)==8&&EmberPressure::SpawnInterval(5)<2.f);
 assert(EmberPressure::TellGap(250,false)>.25f&&EmberPressure::TellGap(250,true)>.7f);
 assert(EmberPressure::HordeCap(10000)==48&&EmberPressure::BenchmarkCount(22)==22&&EmberPressure::BenchmarkCount(48)==48&&EmberPressure::BenchmarkCount(47)==0);
 puts("EMBER ENEMY RULES PASS: seven IDs, distinct rhythms, radius/vertical boundary, long frames, one impact, reset, deterministic late selection and 48 cap");
}
