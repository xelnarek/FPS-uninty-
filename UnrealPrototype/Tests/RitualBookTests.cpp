#include "../Source/EmberUE/EmberRitualBook.h"
#include "../Source/EmberUE/EmberFlow.h"
#include <cassert>
#include <cstdio>
using namespace EmberRitualBook;
int main(){
    int n=0;auto check=[&](bool v){++n;assert(v);};
    Profile p{};check(Valid(p));check(Level(p.XP)==1);check(NextPD(p.XP)==120);
    const auto r=Reserve(p);check(r.has_value());check(r->Run==1&&r->Revision==1);
    check(!Bank(p,1,1,0,0,0,false).has_value());
    check(!Bank(*r,1,0,0,0,0,false).has_value());
    auto b=Bank(*r,1,20,3,2,1,true);check(b.has_value());check(b->Ash==176&&b->XP==176);check(Level(b->XP)==2);check(NextPD(b->XP)==228-56);
    check(!Bank(*b,1,20,3,2,1,true));check(Decode(Encode(*b))==b);
    auto r2=Reserve(*b);check(r2&&r2->Run==2);check(!Bank(*r2,1,20,3,2,1,true));
    auto b2=Bank(*r2,2,0,0,0,0,true);check(b2&&b2->Ash==b->Ash);
    auto e=Encode(*b);for(size_t i=0;i<e.size();++i){auto bad=e;bad[i]^=0x40;check(!Decode(bad));}
    auto old=Decode(Encode(*r));auto latest=Decode(Encode(*b));check(old&&latest);
    auto j=Select({true,old},{true,latest});check(j.Writable&&j.Slot==1&&j.Value==*b);
    j=Select({false,{}},{true,latest});check(!j.Writable); // Missing slot after >1 revision: possible loss.
    j=Select({true,{}},{true,latest});check(!j.Writable&&j.Value==*b);
    j=Select({false,{}},{false,{}});check(j.Writable&&j.Slot==-1);
    j=Select({true,{}},{false,{}});check(!j.Writable);
    j=Select({true,latest},{true,latest});check(!j.Writable);
    check(!Bank(*r,1,-1,0,0,0,true));check(!Bank(*r,1,0,10,0,0,true));
    for(std::uint64_t i=0;i<1000;++i){auto a=Reserve(p);check(a.has_value());auto next=Bank(*a,a->Run,int(i%200),0,0,0,true);check(next.has_value());check(next->Revision==p.Revision+2);check(!Bank(*next,a->Run,0,0,0,0,true));p=*next;}
    std::uint64_t xp=0;for(int l=1;l<EmberEclipse::MaxLevel;++l){check(Threshold(l)==xp);check(Level(xp)==l);const auto cost=EmberEclipse::PDThreshold(l);check(cost&&NextPD(xp)==std::uint64_t(*cost));xp+=*cost;check(Level(xp-1)==l);}
    check(Level(xp)==EmberEclipse::MaxLevel&&NextPD(xp)==0);
    auto future=Encode(*b);Put(future,8,2);Put(future,56,Checksum(future));check(!Decode(future));
    auto invalid=Encode(Profile{99,1,1,80,40});check(!Decode(invalid));
    j=Select({true,*r},{false,{}});check(j.Writable&&j.Value==*r);
    auto skipped=*b;skipped.Revision=4;skipped.Run=3;check(Valid(skipped));j=Select({true,*r},{true,skipped});check(!j.Writable);
    auto stale=*b;stale.Ash=0;stale.XP=0;j=Select({true,*r},{true,stale});check(j.Writable); // zero legitimate first reward.
    auto badJump=*b;badJump.Ash=badJump.XP=MaxBalance;j=Select({true,*r},{true,badJump});check(!j.Writable);
    const EmberFlow::Rect BookPanel{550,382,376,126};check(BookPanel.Inside(960,540));check(EmberFlow::MenuCount(EmberFlow::Screen::Main)==4);
    for(int i=0;i<4;++i)check(!BookPanel.Overlap(EmberFlow::MenuRect(EmberFlow::Screen::Main,i)));
    std::printf("EMBER RITUAL BOOK RULES PASS: %d checks\\n",n);
}
