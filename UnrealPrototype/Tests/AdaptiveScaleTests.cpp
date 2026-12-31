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
    for(int dynamic=0;dynamic<4;++dynamic)for(int settings=0;settings<2;++settings)
    for(int present=0;present<2;++present)for(int readOnly=0;readOnly<2;++readOnly)
    for(unsigned priority: {0u,2u,3u,9u})for(int tsr=0;tsr<2;++tsr){
        const bool dynamicOn=NativeDynamic(settings,dynamic);
        const bool writable=Writable(present,readOnly,priority,2u);
        check(dynamicOn==(settings||dynamic>=2));check(writable==(present&&!readOnly&&priority<=2u));
        check(FixedScale(tsr,dynamicOn,writable)==(tsr&&!dynamicOn&&writable));
        const auto label=Describe(present,tsr,dynamicOn,writable,true,false,false,true,125.f,125.f);
        check((label==ScaleLabel::SuperActive)==(present&&tsr&&!dynamicOn&&writable));
        check(Describe(present,tsr,dynamicOn,writable,false,true,true,true,95.f,95.f)==
              (present&&tsr&&!dynamicOn&&writable?ScaleLabel::AutoActive:label));
    }
    check(Describe(true,true,false,true,true,false,false,false,125,125)==ScaleLabel::SuperInactive);
    check(Describe(true,true,false,true,true,false,false,true,125,100)==ScaleLabel::SuperInactive);
    check(Describe(true,true,false,true,false,true,true,true,95,100)==ScaleLabel::AutoInactive);
    check(Describe(true,true,false,true,false,false,false,true,100,125)==ScaleLabel::Manual);
    check(Describe(true,true,true,true,true,false,false,true,125,125)==ScaleLabel::Dynamic);
    check(Describe(true,false,false,true,true,false,false,true,125,125)==ScaleLabel::NotTSR);
    check(Describe(true,true,false,false,true,false,false,true,125,125)==ScaleLabel::Locked);
    check(!ReadbackMatches(125,std::numeric_limits<float>::quiet_NaN()));
    check(!ReadbackMatches(125,124.5f)&&ReadbackMatches(125,125.01f));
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
