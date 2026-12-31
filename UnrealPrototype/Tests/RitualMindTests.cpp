#include "../Source/EmberUE/EmberRitualMind.h"
#include <cassert>
#include <iostream>
#include <limits>
using namespace EmberRitualMind;
int main(){int checks=0;auto check=[&](bool ok){++checks;assert(ok);};
 Emitters actual{};for(int i=0;i<6;++i){const double a=i*3.141592653589793/3.;actual[i]={{3290*std::cos(a),3290*std::sin(a),220},1780,i%2?3100.:5200.,true};}
 check(Ratio({}, {})==NeutralLight);const auto center=Ratio(actual,{0,0,88});check(center<DarkThreshold&&center>.10);
 for(int i=0;i<6;++i){const double a=i*3.141592653589793/3.;const Point p{3200*std::cos(a),3200*std::sin(a),88};check(Ratio(actual,p)>BrightThreshold);check(std::hypot(p.X,p.Y)<3490);}
 check(Ratio(actual,{std::numeric_limits<double>::quiet_NaN(),0,0})==NeutralLight);
 State st(1);check(st.Sanity()==100&&st.Light()==NeutralLight&&st.Cast(true,1)==1);
 st.Tick(100,false,center);check(st.Sanity()==100);st.Tick(std::numeric_limits<double>::quiet_NaN(),true,center);check(st.Sanity()==100);
 st.Tick(100,true,center);check(st.Sanity()>99.8&&st.Sanity()<100&&st.Cast(true,1)==1.12f);
 for(int i=0;i<50;++i)st.Tick(.1,true,center);
 const double before=st.Sanity();check(st.RestoreBell(true)&&st.Sanity()>before&&st.Sanity()<=100);check(!st.RestoreBell(false));
 int seen[4]={};
 for(std::uint32_t seed=0;seed<256;++seed){State s(seed),copy(seed);bool triggered=false;
   for(int i=0;i<2000&&s.Trials()==0;++i){triggered=s.Tick(.1,true,center);copy.Tick(.1,true,center);}
   check(triggered&&s.Trials()==1&&s.Current()==copy.Current());const auto outcome=s.Current();check(outcome!=Outcome::None);++seen[int(outcome)];
   check(s.Cast(false,1.55f)==1&&s.Cast(true,1.55f)==1.55f&&s.Cast(true,1)<=1.15f);
   if(outcome==Outcome::Schism)check(s.Cast(true,1)==.85f);
   if(outcome==Outcome::Resolve)check(s.Cast(true,1)==1.15f);
   if(outcome==Outcome::Clarity)check(s.Sanity()==25);
   const double at=s.Sanity(),time=s.EffectLeft();s.Tick(100,false,.95);check(s.Sanity()==at&&s.EffectLeft()==time);
   const double rate=s.RecoveryRate(.95);check(rate>=0&&rate<=2.4);if(outcome==Outcome::Eclipse)check(rate<1.2);
   for(int i=0;i<1000;++i)s.Tick(.1,true,center);
   check(s.Trials()==1&&!s.Armed()&&s.Sanity()==0&&s.Current()==Outcome::None);
   for(int i=0;i<120;++i)s.Tick(.1,true,.95);
   check(!s.Armed()&&s.Sanity()<35);
   for(int i=0;i<240;++i)s.Tick(.1,true,.95);
   check(s.Armed()&&s.Sanity()>=35&&s.Cast(true,1)==1);
   for(int i=0;i<2000&&s.Trials()==1;++i)s.Tick(.1,true,center);
   check(s.Trials()==2);s.Reset(seed);check(s.Sanity()==100&&s.Trials()==0&&s.Armed()&&s.Current()==Outcome::None);
 }
 for(int n:seen)check(n>30&&n<100);
 std::cout<<"EMBER RITUAL MIND RULES PASS: "<<checks<<" checks (six accessible practicals, light/dark, four deterministic outcomes, hysteresis, no stack, pause/reset)\n";
}
