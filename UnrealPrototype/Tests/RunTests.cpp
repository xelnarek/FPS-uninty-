#include "../Source/EmberUE/EmberRun.h"
#include "../Source/EmberUE/EmberPressure.h"
#include <cassert>
#include <cstdio>
#include <initializer_list>

int main(){
    using namespace EmberRun;
    Trial Witch;Witch.Role=Calling::Joanna;assert(Witch.MaxHP()==95);
    Hunt H;assert(!H.Send(true));assert(H.Bolt(false)==1);
    assert(!H.Send(false)&&H.Send(true)&&!H.Send(true));
    H.OpenLeft=3;assert(H.Bolt(false)==1&&H.Bolt(true)==1.75f&&H.Bolt(true)==1);
    H.Tick(4);assert(H.MarkLeft==0&&!H.Send(true));
    H.Bolt(false);H.Tick(2);assert(H.Send(true));
    H.OpenLeft=3;H.Tick(3);assert(H.Bolt(true)==1);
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
    // A real five-kill chain earns a resonance, not just a changed card label.
    Trial ChainPair;ChainPair.Level=10;
    ChainPair.Ranks[int(Gift::Haste)]=1;ChainPair.Ranks[int(Gift::Talon)]=1;
    for(int I=1;I<=4;++I){assert(!ChainPair.Kill(1,0));assert(ChainPair.Combo==I);assert(std::abs(ChainPair.ChainLeft-2.8f)<.001f);}
    assert(!ChainPair.Kill(1,0)&&ChainPair.Combo==5);
    assert(std::abs(ChainPair.ChainLeft-4.f)<.001f);
    assert(std::abs(ChainPair.Power()-1.2f*1.25f*1.15f)<.001f);
    ChainPair.Tick(3.f);assert(ChainPair.Combo==5&&ChainPair.ChainLeft>.99f);
    ChainPair.Tick(1.001f);assert(ChainPair.Combo==0&&ChainPair.Peak==5);
    assert(std::abs(ChainPair.Power()-1.2f)<.001f);
    // Step + Sanity modifies the real perfect evade branch only, once per dash.
    Trial RipostePair;RipostePair.Ranks[int(Gift::Step)]=1;RipostePair.Ranks[int(Gift::Sanity)]=1;
    RipostePair.Dread=70.f;assert(RipostePair.StartStep());
    assert(RipostePair.DamageTaken(20)==0&&RipostePair.Evaded);
    assert(RipostePair.Recharge==1.f&&RipostePair.Riposte==3.f&&RipostePair.Dread==45.f);
    RipostePair.Tick(.05f);const float SavedRiposte=RipostePair.Riposte;
    assert(RipostePair.DamageTaken(20)==0&&RipostePair.Riposte==SavedRiposte&&RipostePair.Dread==45.f);
    // Rank pairs are order-independent; unlocking a card is distinct from upgrading it.
    const Resonance Resonances[]={Resonance::BloodWard,Resonance::Riposte,Resonance::Chain};
    const Gift First[]={Gift::Blood,Gift::Step,Gift::Haste};
    const Gift Second[]={Gift::Ward,Gift::Sanity,Gift::Talon};
    for(int Mask=0;Mask<(1<<GiftCount);++Mask){
        Trial A;for(int I=0;I<GiftCount;++I)A.Ranks[I]=(Mask>>I)&1;
        for(int R=0;R<3;++R){
            const bool F=A.Rank(First[R])>0,S=A.Rank(Second[R])>0;
            assert(A.HasResonance(Resonances[R])==(F&&S));
            for(int I=0;I<GiftCount;++I){
                const auto G=Gift(I);auto After=A;After.Choices[0]=G;After.Choosing=true;
                assert(After.Choose(0)&&!After.Choose(0));
                assert(A.UnlocksResonance(G,Resonances[R])==(!A.HasResonance(Resonances[R])&&After.HasResonance(Resonances[R])));
            }
            assert(!A.UnlocksResonance(Gift::Count,Resonances[R]));
        }
        assert(!A.HasResonance(Resonance::Count)&&!A.UnlocksResonance(Gift::Blood,Resonance::Count));
    }
    Trial BloodPair;BloodPair.Role=Calling::Revenant;
    BloodPair.Ranks[int(Gift::Blood)]=1;
    assert(BloodPair.ResonanceKillHealing(20)==0);
    BloodPair.Ranks[int(Gift::Ward)]=1;
    const float Half=BloodPair.MaxHP()*.5f;
    assert(BloodPair.ResonanceKillHealing(Half-.01f)==3);
    assert(BloodPair.ResonanceKillHealing(Half)==0&&BloodPair.ResonanceKillHealing(Half+.01f)==0);
    assert(BloodPair.ResonanceKillHealing(0)==0&&BloodPair.ResonanceKillHealing(-1)==0);
    assert(BloodPair.ResonanceKillHealing(NAN)==0);
    BloodPair.Ranks[int(Gift::Ward)]=9;BloodPair.Ranks[int(Gift::Blood)]=7;
    assert(BloodPair.ResonanceKillHealing(20)==3&&BloodPair.Leech()==8.5f);
    assert(BloodPair.HealedAfterKill(20)==31.5f);
    assert(BloodPair.HealedAfterKill(BloodPair.MaxHP()-1.f)==BloodPair.MaxHP());
    assert(BloodPair.HealedAfterKill(0)==0&&BloodPair.HealedAfterKill(-1)==0);
    assert(BloodPair.HealedAfterKill(NAN)==0);
    Trial UnpairedHeal;UnpairedHeal.Role=Calling::Revenant;
    assert(UnpairedHeal.HealedAfterKill(30)==31.5f&&UnpairedHeal.HealedAfterKill(0)==0);

    // Existing Shade talent still grants a 3-second riposte, never compounded to 4.3s.
    RipostePair.Talents[int(Path::Shade)]=3;
    RipostePair.Tick(5);assert(RipostePair.StartStep()&&RipostePair.DamageTaken(20)==0&&RipostePair.Riposte==3.f);
    Trial NoPair;NoPair.Ranks[int(Gift::Step)]=1;NoPair.Dread=70.f;
    assert(NoPair.StartStep()&&NoPair.DamageTaken(20)==0&&NoPair.Recharge==1.3f&&NoPair.Riposte==1.7f&&NoPair.Dread==55.f);
    Trial HighRank;HighRank.Level=100;HighRank.Ranks[int(Gift::Talon)]=10;HighRank.Ranks[int(Gift::Haste)]=10;
    for(int I=0;I<30;++I)assert(!HighRank.Kill(1,0));
    assert(HighRank.ChainLeft==4.f&&std::abs(HighRank.Power()-3.f*1.25f*1.15f)<.001f);
    HighRank=Trial{};assert(!HighRank.HasResonance(Resonance::Chain)&&HighRank.ChainLeft==0&&HighRank.Combo==0&&HighRank.Power()==1.f);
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
    puts("EMBER TRIAL PASS: classes, dash distance, perfect evade, panic, 120 drafts, 64 rank masks, resonance healing/evade/chain and horde floor");
}

using namespace EmberRun;
static_assert(Weapon(Focus::Orb).Count==1 && Weapon(Focus::Star).Count==5);
static_assert(Weapon(Focus::Lance).Speed>Weapon(Focus::Orb).Speed);
static_assert(Spread(0,5)==-Spread(4,5) && Spread(2,5)==0 && Spread(0,1)==0);
static_assert(Weapon(Focus::Lance).Damage>Weapon(Focus::Orb).Damage);
static_assert(Splash(0,true)==0 && Splash(220,false)==0 && Splash(10,false)>Splash(100,false));
static_assert(CanPierce(Focus::Lance,false)&&!CanPierce(Focus::Lance,true)&&!CanPierce(Focus::Star,false));
static_assert(Strike(2,true)==3.5f&&Strike(2,false)==2.f);
static_assert(Push(Focus::Lance)>Push(Focus::Orb)&&Recoil(Focus::Star)>Recoil(Focus::Orb));
