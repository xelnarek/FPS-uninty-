#pragma once
#include "EmberEclipseRules.h"
#include <array>
#include <cmath>
#include <optional>
namespace EmberBellEye {
inline constexpr int MaxCharges=2;
inline constexpr double EyeSeconds=10.,FillSeconds=4.,ApotheosisSeconds=8.;
inline constexpr float DamageBoost=1.55f;
inline constexpr double PlayerRadius=3490.,ZoneRadius=200.,ZoneDistance=550.,CenterLimit=2800.;
struct Point{double X=0,Y=0;};
inline bool Finite(Point p){return std::isfinite(p.X)&&std::isfinite(p.Y);}
inline double Norm(Point p){return std::hypot(p.X,p.Y);}
inline double Dist(Point a,Point b){return Norm({a.X-b.X,a.Y-b.Y});}
// Preserves the proven flat 36m arena, never the dormant expanded terrain.
// Real collision floor verification and visible marker creation are still
// required by the runtime before this candidate can consume a charge.
inline std::optional<Point> Zone(Point player,Point forward){
 if(!Finite(player)||!Finite(forward)||Norm(player)>PlayerRadius+1e-6)return std::nullopt;
 double n=Norm(forward);if(n<1e-6){forward={1,0};n=1;}
 Point p{player.X+ZoneDistance*forward.X/n,player.Y+ZoneDistance*forward.Y/n};
 if(Norm(p)>CenterLimit){n=Norm(player);if(n<1e-6)return std::nullopt;p={player.X-ZoneDistance*player.X/n,player.Y-ZoneDistance*player.Y/n};if(Norm(p)>CenterLimit){const double r=Norm(p);p.X*=CenterLimit/r;p.Y*=CenterLimit/r;}}
 return Norm(p)+ZoneRadius<PlayerRadius&&Dist(p,player)>=300&&Dist(p,player)<=900?std::optional<Point>(p):std::nullopt;
}
inline bool Inside(Point center,Point player,double playerHeightAboveGround){return Finite(center)&&Finite(player)&&std::isfinite(playerHeightAboveGround)&&Dist(center,player)<=ZoneRadius&&playerHeightAboveGround>=45&&playerHeightAboveGround<=150;}
enum class Phase{Idle,Eye,Apotheosis};
class State {
 int Stored=0; std::array<unsigned,EmberEclipse::StageCount> SealMask{};
 Phase CurrentPhase=Phase::Idle;double Left=0,Fill=0;
public:
 void Reset(){*this=State{};}
 int Charges()const{return Stored;} Phase Current()const{return CurrentPhase;}
 double Remaining()const{return Left;}
 double Progress()const{return CurrentPhase==Phase::Apotheosis?100.:100.*Fill/FillSeconds;}
 float Multiplier(bool active)const{return active&&CurrentPhase==Phase::Apotheosis?DamageBoost:1.f;}
 bool CreditSeal(int stage,int index){
   if(stage<1||stage>EmberEclipse::StageCount||index<0||index>=EmberEclipse::Goal(stage).Seals||index>=32)return false;
   const unsigned bit=1u<<index;if(SealMask[stage-1]&bit)return false;SealMask[stage-1]|=bit;
   if(Stored<MaxCharges)++Stored;
   return true;
 }
 // Caller must have consumed the authoritative HuntCharge event. No overflow or deferred charge.
 bool CreditHunt(){if(Stored>=MaxCharges)return false;++Stored;return true;}
 bool CanRing(bool live)const{return live&&Stored>0&&CurrentPhase==Phase::Idle;}
 bool Ring(bool live,bool zoneVerified){if(!CanRing(live)||!zoneVerified)return false;--Stored;CurrentPhase=Phase::Eye;Left=EyeSeconds;Fill=0;return true;}
 void Tick(double dt,bool live,bool inside){
   if(!live||CurrentPhase==Phase::Idle||!std::isfinite(dt)||dt<=0)return;
   double step=dt>.1?.1:dt;if(step>Left)step=Left;
   Left-=step;
   if(CurrentPhase==Phase::Eye&&inside){Fill+=step;if(Fill>=FillSeconds-1e-8){Fill=FillSeconds;CurrentPhase=Phase::Apotheosis;Left=ApotheosisSeconds;return;}}
   if(Left<=1e-8){CurrentPhase=Phase::Idle;Left=Fill=0;}
 }
};
}
