#include "../Source/EmberUE/EmberAdaptiveScale.h"
#include <cassert>
#include <iostream>
#include <limits>
using namespace EmberAdaptive;
int main(){
    int checks=0;
    auto check=[&](bool ok){++checks;assert(ok);};
    check(Eligible(true,false,true,false,true,50.f,100.f,60.f));
    check(!Eligible(false,false,true,false,true,50,100,60));
    check(!Eligible(true,true,true,false,true,50,100,60));
    check(!Eligible(true,false,false,false,true,50,100,60));
    check(!Eligible(true,false,true,true,true,50,100,60));
    check(!Eligible(true,false,true,false,false,50,100,60));
    check(!Eligible(true,false,true,false,true,70,100,60));
    check(!Eligible(true,false,true,false,true,50,90,60));
    check(!Eligible(true,false,true,false,true,50,100,30));
    check(Eligible(true,false,true,false,true,50,100,0));
    check(Eligible(true,false,true,false,true,50,100,144));
    Controller p;auto feed=[&](double ms,int n){Decision d{};for(int i=0;i<n;++i){auto next=p.Sample(ms);if(next.Changed)d=next;check(p.Percent()>=67&&p.Percent()<=100);}return d;};
    check(p.Percent()==100);feed(16.6667,1200);check(p.Percent()==100);
    for(int i=0;i<20;++i){feed(1000,1);feed(16.67,80);p.Suspend();}check(p.Percent()==100);
    feed(std::numeric_limits<double>::quiet_NaN(),10);feed(-1,5);check(p.Percent()==100);
    feed(25,159);check(p.Percent()==100);auto d=feed(25,1);check(d.Changed&&d.Percent==95&&d.Why==Reason::DownProbe);
    d=feed(25,160);check(d.Changed&&d.Percent==100&&d.Why==Reason::ProbeRejected);
    feed(25,400);check(p.Percent()==100);
    p.Reset();feed(25,160);check(p.Percent()==95);feed(22,184);check(p.Percent()==95);
    feed(22,184);check(p.Percent()==90);
    feed(19,212);check(p.Percent()==90);
    feed(16.6667,480);check(p.Percent()==95);feed(16.6667,240);check(p.Percent()==95);
    p.Reset();feed(25,160);feed(16.67,240);check(p.Percent()==95);
    feed(16.67,480);check(p.Percent()==100);d=feed(25,160);check(d.Changed&&d.Percent==95&&d.Why==Reason::ProbeRejected);
    p.Reset();for(int i=0;i<40;++i){feed(28,145);feed(20,201);}check(p.Percent()>=67&&p.Percent()<=100);
    p.Reset();for(int i=0;i<20000;++i){const double r=p.Percent()/100.;feed(80.*r*r,1);}check(p.Percent()==67);
    p.Reset();p.Sample(25);p.Suspend();check(p.Percent()==100);p.Reset();check(p.Percent()==100);
    std::cout<<"EMBER AUTO SCALE RULES PASS: "<<checks<<" checks (opt-in/TSR/dynamic guard, 67-100, sustained probes, CPU-like rejection, recovery, pause/hitches)\n";
}
