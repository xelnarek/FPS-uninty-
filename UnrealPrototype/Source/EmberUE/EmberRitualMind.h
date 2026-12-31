#pragma once
#include "EmberEclipseRules.h"
#include <array>
#include <cmath>
#include <algorithm>
namespace EmberRitualMind {
inline constexpr double NeutralLight=.45, Ambient=.12,DarkThreshold=.30,BrightThreshold=.50;
inline constexpr float DarkBonus=1.12f,SchismPower=.85f,ResolvePower=1.15f,BellCap=1.55f;
inline constexpr double OutcomeSeconds=8.,RearmSeconds=20.,RearmSanity=35.,BellRestore=18.;
struct Point{double X=0,Y=0,Z=0;};
struct Emitter{Point Position{};double Radius=0,Lumens=0;bool Ready=false;};
using Emitters=std::array<Emitter,6>;
inline bool Finite(Point p){return std::isfinite(p.X)&&std::isfinite(p.Y)&&std::isfinite(p.Z);}
// Gameplay proxy from actual successfully placed practical light positions,
// authored attenuation radius/intensity; not a photometric or screen sample.
// Strongest local emitter, bounded quadratic falloff, stable ambient floor.
inline double Ratio(const Emitters& emitters,Point p){
 if(!Finite(p))return NeutralLight;
 double peak=0;bool valid=false;
 for(const auto&e:emitters){if(!e.Ready||!Finite(e.Position)||!std::isfinite(e.Radius)||!std::isfinite(e.Lumens)||e.Radius<=0||e.Lumens<=0)continue;valid=true;
   const double d=std::hypot(std::hypot(p.X-e.Position.X,p.Y-e.Position.Y),p.Z-e.Position.Z);
   const double edge=std::clamp(1.-d/e.Radius,0.,1.);const double contribution=edge*edge*std::clamp(e.Lumens/5200.,0.,1.);peak=std::max(peak,contribution);
 }
 return valid?Ambient+(1.-Ambient)*peak:NeutralLight; // fail neutral if no practicals spawned
}
enum class Outcome{Schism,Eclipse,Resolve,Clarity,None};
class State {
 std::uint32_t Seed=0,Count=0;double Value=100.,CurrentLight=NeutralLight,Left=0,Rearm=0;bool Ready=true;
 Outcome Trial=Outcome::None;
public:
 explicit State(std::uint32_t seed=0):Seed(seed){}
 void Reset(std::uint32_t seed){*this=State(seed);}
 double Sanity()const{return Value;}double Light()const{return CurrentLight;}double EffectLeft()const{return Left;}
 bool Armed()const{return Ready;}std::uint32_t Trials()const{return Count;}Outcome Current()const{return Trial;}
 float Stress()const{return float(100.-Value);}
 double RecoveryRate(double light)const{
   if(!std::isfinite(light)||light<BrightThreshold)return 0;
   const double base=1.2+1.2*std::clamp((light-BrightThreshold)/(1.-BrightThreshold),0.,1.);
   return Trial==Outcome::Eclipse?base*.5:base;
 }
 bool ApplyPressure(double loss,bool live){if(!live||!std::isfinite(loss)||loss<=0)return false;Value=std::max(0.,Value-std::min(loss,1.));return true;}
 bool RestoreBell(bool live){if(!live)return false;Value=std::min(100.,Value+BellRestore);return true;}
 // This is the single extra ritual cast multiplier. Apotheosis has exclusive
 // precedence (not multiplicative with darkness/virtue). No incoming modifier.
 float Cast(bool live,float bell)const{
   if(!live)return 1.f;
   if(std::isfinite(bell)&&bell>=BellCap-.0001f)return BellCap;
   if(Trial==Outcome::Schism)return SchismPower;
   if(Trial==Outcome::Resolve)return ResolvePower;
   return CurrentLight<DarkThreshold?DarkBonus:1.f;
 }
 bool Tick(double dt,bool live,double light,double brightRecoveryScale=1.){
   if(!live||!std::isfinite(dt)||dt<=0||!std::isfinite(light))return false;
   const double step=std::min(dt,.1);CurrentLight=std::clamp(light,0.,1.);
   Left=std::max(0.,Left-step);if(Left<=1e-8){Left=0;Trial=Outcome::None;}
   Rearm=std::max(0.,Rearm-step);
   if(CurrentLight<DarkThreshold){const double loss=.65+.65*(DarkThreshold-CurrentLight)/DarkThreshold;Value=std::max(0.,Value-loss*step);}
   else if(CurrentLight>=BrightThreshold)Value=std::min(100.,Value+RecoveryRate(CurrentLight)*step*(std::isfinite(brightRecoveryScale)?std::clamp(brightRecoveryScale,0.,1.):1.));
   if(!Ready&&Rearm<=1e-8&&Value>=RearmSanity)Ready=true;
   if(Ready&&Value<=1e-8){
     Value=0;Ready=false;Rearm=RearmSeconds;Left=OutcomeSeconds;++Count;
     Trial=Outcome(EmberEclipse::Mix(Seed^(Count*0x9e3779b9u))%4u);
     if(Trial==Outcome::Clarity)Value=25.;
     return true;
   }
   return false;
 }
};
}
