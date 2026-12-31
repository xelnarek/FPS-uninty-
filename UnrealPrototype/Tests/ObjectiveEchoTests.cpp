#include "../Source/EmberUE/EmberRun.h"
#include "../Source/EmberUE/EmberEclipseRules.h"
#include "../Source/EmberUE/EmberFlow.h"
#include <cassert>
#include <cstdio>

int main(){
    using namespace EmberRun;
    using namespace EmberEclipse;
    int checks=0;const auto check=[&](bool v){++checks;assert(v);};
    constexpr int SealTotal=Goal(1).Seals+Goal(2).Seals+Goal(3).Seals+Goal(4).Seals+Goal(5).Seals;
    static_assert(SealTotal==9);
    for(unsigned roll=0;roll<120;++roll){
        Trial T;T.Combo=3;T.Peak=4;T.ChainLeft=2;T.Dread=20;T.XP=3;
        check(!T.CreditSealEcho(0,roll)&&!T.CreditSealEcho(-1,roll)&&!T.CreditSealEcho(10,roll));
        check(T.CreditSealEcho(1,roll)&&T.XP==0&&T.Level==2&&T.Choosing);
        check(T.Combo==3&&T.Peak==4&&T.ChainLeft==2&&T.Dread==20);
        check(T.Choices[0]!=T.Choices[1]&&T.Choices[0]!=T.Choices[2]&&T.Choices[1]!=T.Choices[2]);
        const auto first=T.Choices[0],second=T.Choices[1],third=T.Choices[2];
        for(int serial=2;serial<=SealTotal;++serial){
            check(T.CreditSealEcho(serial,roll)&&T.XP==serial-1);
            check(!T.CreditSealEcho(serial,roll)&&!T.CreditSealEcho(serial-1,roll)&&T.XP==serial-1);
            check(T.Choices[0]==first&&T.Choices[1]==second&&T.Choices[2]==third&&T.Level==2&&T.Choosing);
        }
        check(!T.OpenPendingDraft(roll)&&T.Choose(0)&&!T.Choose(0));
        check(T.OpenPendingDraft(roll)&&T.Level==3&&T.XP==2&&T.Choosing);
        check(T.Choose(0)&&!T.OpenPendingDraft(roll)&&T.XP==2&&T.LastSealEcho==9);
        check(T.Combo==3&&T.Peak==4&&T.ChainLeft==2);
        Trial Gap;check(Gap.CreditSealEcho(3,roll)&&Gap.XP==1&&Gap.LastSealEcho==3&&!Gap.CreditSealEcho(2,roll));
        T={};check(T.XP==0&&T.LastSealEcho==0&&T.CreditSealEcho(1,roll));
    }
    // Real ritual event sequencing: final seal of stage2 opens Urn and a draft
    // simultaneously; the draft consumes its reward without losing the urn.
    Ritual R(12);std::uint64_t serial=0;
    for(int stage=1;stage<=2;++stage){
        const auto goal=Goal(stage);
        for(int i=0;i<goal.Kills;++i)check(R.Report(stage,++serial,Event::Kill));
        for(int i=0;i<goal.Seconds*10;++i)R.Tick(.1,true);
        if(stage==1)check(R.State()==Phase::Urn&&R.ChooseUrn(0));
    }
    Trial T;EmberFlow::State F;F.Page=EmberFlow::Screen::Running;T.XP=1;
    for(int i=0;i<3;++i){
        check(R.Report(2,++serial,Event::Seal)&&T.CreditSealEcho(int(R.Sealed()),7));
        const int xp=T.XP;
        check(!R.Report(2,serial,Event::Seal)&&!T.CreditSealEcho(int(R.Sealed()),7)&&T.XP==xp);
    }
    check(R.State()==Phase::Urn&&T.Choosing&&T.Level==2&&T.XP==0);
    F.Apply(EmberFlow::Command::LevelUp);check(F.Page==EmberFlow::Screen::Draft);
    check(F.Apply(EmberFlow::Command::Choose)==EmberFlow::Effect::AcceptGift&&T.Choose(0));
    check(F.Page==EmberFlow::Screen::Running&&R.State()==Phase::Urn&&R.ChooseUrn(0)&&R.Stage()==3);
    check(T.LastSealEcho==3&&T.XP==0);
    const auto award=AshAward(R.Killed(),R.Sealed(),R.Completed(),R.Bosses());
    check(award&&*award==56+36+60);
    std::printf("EMBER OBJECTIVE ECHO RULES PASS: %d checks, unique seals, deferred drafts, shared choices, stage/urn, unchanged Book formula\n",checks);
}
