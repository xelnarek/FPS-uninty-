#include "../Source/EmberUE/EmberRun.h"
#include "../Source/EmberUE/EmberPressure.h"
#include <cassert>
#include <cstdio>
#include <initializer_list>

int main(){
    using namespace EmberRun;
    Trial T;
    assert(T.MaxHP()==125 && T.Power()==1);
    T.Role=Calling::Seer;assert(T.MaxHP()==80 && T.Power()>1);
    T.Role=Calling::Revenant;assert(T.Leech()>0 && T.Cooldown()<2);
    assert(T.DamageTaken(90)==90 && T.Dread>=75 && T.DamageTaken(10)==12.5f);
    assert(T.StartStep()&&!T.StartStep());
    assert(T.DamageTaken(18)==0 && T.Riposte>0 && T.Dread<75);
    float D=T.Dread;assert(T.DamageTaken(18)==0 && T.Dread==D);
    for(float Dt:{.005f,.016f,.033f,.1f,.4f}){
        Trial A;assert(A.StartStep());
        float Distance=0;
        for(int I=0;I<100;++I)Distance+=A.Tick(Dt);
        assert(std::abs(Distance-365.f)<.001f);
    }
    bool Seen[6][6][6]={};
    for(unsigned Seed=0;Seed<120;++Seed){
        Trial A;assert(!A.Kill(1,Seed)&&!A.Kill(2,Seed)&&A.Kill(2,Seed));
        assert(A.XP==1&&A.Level==2&&A.Choosing&&!A.StartStep());
        int I=int(A.Choices[0]),J=int(A.Choices[1]),K=int(A.Choices[2]);
        assert(I!=J&&J!=K&&I!=K&&!Seen[I][J][K]);Seen[I][J][K]=true;
        A.Tick(10);assert(A.Combo==3&&!A.Kill(2,Seed));
        assert(!A.Choose(3)&&A.Choose(0)&&!A.Choose(1)&&A.Ranks[I]==1);
        A.Kill(1,Seed);A.Kill(1,Seed);assert(A.Combo==5&&A.Power()>=1.25f);
        A.Tick(2.81f);assert(!A.Combo&&A.Peak==5);
    }
    Trial B;
    assert(!B.Learn(0)&&B.Points()==0);
    for(int I=0;I<9;++I){
        B.Level=2*(I+1);assert(B.Points()==1&&!B.Learn(-1)&&!B.Learn(3));
        assert(B.Learn(I/3)&&!B.Learn(I/3)&&B.Points()==0);
    }
    B.Level=100;
    assert(B.Points()==0&&B.MaxHP()==145&&B.Leech()==2&&B.DamageTaken(20)==15);
    assert(B.Power()>1&&B.BoltSpeed()>1&&B.Execute(.75f)==0&&B.Execute(.76f)>0);
    assert(B.StartStep()&&B.DamageTaken(5)==0&&B.Riposte==3);
    using namespace EmberPressure;
    for(int I=0;I<7200;++I){
        float S=I*.1f;
        assert(Floor(S)<=HordeCap(S)&&Release(S,0)<=SpawnInterval(S));
        assert(Release(S,HordeCap(S))==SpawnInterval(S));
    }
    assert(Release(60,0)<Release(60,12));
    puts("EMBER TRIAL PASS: classes, dash distance, perfect evade, panic, 120 drafts, combo and horde floor");
}

using namespace EmberRun;
static_assert(Weapon(Focus::Orb).Count==1 && Weapon(Focus::Star).Count==5);
static_assert(Weapon(Focus::Lance).Speed>Weapon(Focus::Orb).Speed);
static_assert(Spread(0,5)==-Spread(4,5) && Spread(2,5)==0 && Spread(0,1)==0);
static_assert(Weapon(Focus::Lance).Damage>Weapon(Focus::Orb).Damage);
