#include "../Source/EmberUE/EmberRun.h"
#include "../Source/EmberUE/EmberPressure.h"
#include <cassert>
#include <cstdio>
#include <initializer_list>

int main(){
    using namespace EmberRun;
    Trial Witch;Witch.Role=Calling::Joanna;assert(Witch.MaxHP()==102);
    Hunt H;assert(!H.Send(true));assert(H.Bolt(false)==1);
    assert(!H.Send(false)&&H.Send(true)&&!H.Send(true));
    H.OpenLeft=3;assert(H.Bolt(false)==1&&H.Bolt(true)==1.75f&&H.Bolt(true)==1);
    H.Tick(4);assert(H.MarkLeft==0&&!H.Send(true));
    H.Bolt(false);H.Tick(2);assert(H.Send(true));
    H.OpenLeft=3;H.Tick(3);assert(H.Bolt(true)==1);
    Trial T;
    assert(T.MaxHP()==140 && T.Power()==1.14f);
    T.Role=Calling::Seer;assert(T.MaxHP()==84 && T.Power()>1);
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
    assert(B.Points()==0&&B.MaxHP()==160&&B.Leech()==2&&B.DamageTaken(20)==15);
    assert(B.Power()>1&&B.BoltSpeed()>1&&B.Execute(.75f)==0&&B.Execute(.76f)>0);
    assert(B.StartStep()&&B.DamageTaken(5)==0&&B.Riposte==3);
    using namespace EmberPressure;
    Director DirectorTest;
    assert(DirectorTest.Reserve(10,false)&&!DirectorTest.Reserve(10,false)&&DirectorTest.Reserve(10,true));
    assert(!DirectorTest.Reserve(10.3f,false)&&DirectorTest.Reserve(11,false));
    for(int I=0;I<7200;++I){
        float S=I*.1f;
        assert(Floor(S)<=HordeCap(S)&&Release(S,0)<=SpawnInterval(S));
        assert(Release(S,HordeCap(S))==SpawnInterval(S));
    }
    assert(Release(60,0)<Release(60,12));
    puts("EMBER TRIAL PASS: classes, dash distance, perfect evade, panic, 120 drafts, combo and horde floor");
}

using namespace EmberRun;
static_assert(Weapon(Focus::Orb).Count==1 && Weapon(Focus::Star).Count==3);
static_assert(Weapon(Focus::Lance).Speed>Weapon(Focus::Orb).Speed && Weapon(Focus::Star).Speed<4500.f);
static_assert(Spread(0,5)==-Spread(4,5) && Spread(2,5)==0 && Spread(0,1)==0);
static_assert(Weapon(Focus::Lance).Damage>Weapon(Focus::Orb).Damage);
static_assert(Splash(0,true)==0 && Splash(220,false)==0 && Splash(10,false)>Splash(100,false));
static_assert(CanPierce(Focus::Lance,false)&&!CanPierce(Focus::Lance,true)&&!CanPierce(Focus::Star,false));
static_assert(Strike(2,true)==3.5f&&Strike(2,false)==2.f);
static_assert(Push(Focus::Lance)>Push(Focus::Orb)&&Recoil(Focus::Star)>Recoil(Focus::Orb));
