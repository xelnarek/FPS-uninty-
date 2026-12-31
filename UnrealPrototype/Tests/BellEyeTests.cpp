#include "../Source/EmberUE/EmberBellEye.h"
#include <cassert>
#include <iostream>
#include <limits>
using namespace EmberBellEye;
int main(){int checks=0; auto check=[&](bool ok){++checks;assert(ok);};
 State s;check(s.Charges()==0&&!s.Ring(true,true)&&s.Multiplier(true)==1);
 check(!s.CreditSeal(1,0)&&!s.CreditSeal(2,-1)&&!s.CreditSeal(2,3));
 check(s.CreditSeal(2,0)&&!s.CreditSeal(2,0)&&s.Charges()==1);
 check(!s.Ring(false,true)&&!s.Ring(true,false)&&s.Charges()==1);
 check(s.CreditSeal(2,1)&&s.CreditSeal(2,2)&&s.Charges()==2);check(!s.CreditSeal(2,2));
 check(s.Ring(true,true)&&s.Charges()==1&&s.Current()==Phase::Eye);check(!s.Ring(true,true)&&s.Charges()==1);
 const double left=s.Remaining();s.Tick(100,false,true);check(s.Remaining()==left&&s.Progress()==0);
 s.Tick(std::numeric_limits<double>::quiet_NaN(),true,true);check(s.Remaining()==left);
 for(int i=0;i<20;++i)s.Tick(.1,true,false);
 check(s.Progress()==0);
 for(int i=0;i<20;++i)s.Tick(.1,true,true);
 check(s.Progress()>49&&s.Progress()<51);
 for(int i=0;i<20;++i)s.Tick(.1,true,false);
 check(s.Progress()>49&&s.Progress()<51);
 for(int i=0;i<20;++i)s.Tick(.1,true,true);
 check(s.Current()==Phase::Apotheosis&&s.Progress()==100&&s.Multiplier(true)==1.55f&&s.Multiplier(false)==1);
 check(!s.Ring(true,true)&&s.Charges()==1);s.Tick(999,false,true);check(s.Multiplier(true)==1.55f);
 for(int i=0;i<80;++i)s.Tick(.1,true,false);
 check(s.Current()==Phase::Idle&&s.Progress()==0&&s.Multiplier(true)==1);
 check(s.Ring(true,true)&&s.Charges()==0);for(int i=0;i<100;++i)s.Tick(.1,true,false);
 check(s.Current()==Phase::Idle&&s.Progress()==0);
 check(s.CreditSeal(4,0));s.Reset();check(s.Charges()==0&&s.Current()==Phase::Idle&&s.CreditSeal(2,0));
 check(s.Ring(true,true));for(int i=0;i<98;++i)s.Tick(.1,true,false);
 s.Tick(999,true,true);check(s.Current()==Phase::Eye&&s.Progress()<3);
 s.Tick(.1,true,true);check(s.Current()==Phase::Idle&&s.Multiplier(true)==1);
 for(int i=0;i<360;++i){const double a=i*3.141592653589793/180.;for(double r:{0.,500.,1800.,2800.,3490.}){const Point p{r*std::cos(a),r*std::sin(a)};for(const Point f:{Point{1,0},Point{0,0},Point{-1,1}}){const auto z=Zone(p,f);check(z.has_value()&&Norm(*z)+ZoneRadius<PlayerRadius&&Dist(p,*z)>=300&&Dist(p,*z)<=900);check(Inside(*z,*z,88));check(!Inside(*z,{z->X+ZoneRadius+1,z->Y},88));check(!Inside(*z,*z,300));}}}
 check(!Zone({std::numeric_limits<double>::infinity(),0},{1,0}));check(!Zone({3500,0},{1,0}));
 std::cout<<"EMBER BELL EYE RULES PASS: "<<checks<<" checks (unique seal charge, failed Q, timed occupancy/apotheosis, pause, expiry, reset, all radial anchors)\n";
}
