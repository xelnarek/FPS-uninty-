#include "../Source/EmberUE/EmberCardUI.h"
#include <cassert>
#include <cstdio>
constexpr bool Layout(){
    using namespace EmberFlow;
    for(Screen Page:{Screen::Calling,Screen::Draft,Screen::Talents,Screen::Main,Screen::Paused,Screen::Results,Screen::Settings,Screen::VideoConfirm,Screen::RitualUrn,Screen::RitualCleared}){
        for(int I=0;I<MenuCount(Page);++I){
            const auto B=MenuRect(Page,I);
            if(!B.Inside(960,540))return false;
            if((Page==Screen::Calling||Page==Screen::Draft||Page==Screen::Talents||Page==Screen::RitualUrn)&&!EmberCardUI::SectionsFit(B))return false;
            for(int J=I+1;J<MenuCount(Page);++J)if(B.Overlap(MenuRect(Page,J)))return false;
            for(auto D:{Viewport(1280,720),Viewport(1920,1080),Viewport(2560,1080),Viewport(800,600)}){
                if(Hit(Page,D,D.X(B.X+B.W/2),D.Y(B.Y+B.H/2))!=I)return false;
            }
        }
    }
    return true;
}
static_assert(Layout());
constexpr bool MainMenuViewports(){
    using namespace EmberCardUI;using namespace EmberFlow;
    for(const Rect Size:{Rect{0,0,1280,720},Rect{0,0,1920,1080},Rect{0,0,2560,1080},Rect{0,0,800,600},Rect{0,0,960,540}}){
        const Viewport V(Size.W,Size.H);
        for(const auto B:{MainReadingPanel,MainBookPanel,MainTitle,MainRecord}){
            const Rect Actual{V.X(B.X),V.Y(B.Y),B.W*V.Scale,B.H*V.Scale};
            if(!Actual.Inside(Size.W,Size.H))return false;
        }
        // Every visible card is clickable; the Book and margin cannot trigger a command.
        for(int I=0;I<MenuCount(Screen::Main);++I){
            const auto B=MenuRect(Screen::Main,I);
            if(Hit(Screen::Main,V,V.X(B.X+2),V.Y(B.Y+2))!=I||
               Hit(Screen::Main,V,V.X(B.X+B.W-2),V.Y(B.Y+B.H-2))!=I)return false;
        }
        if(Hit(Screen::Main,V,V.X(MainBookPanel.X+20),V.Y(MainBookPanel.Y+20))!=-1||
           Hit(Screen::Main,V,V.X(MainReadingPanel.X+10),V.Y(MainReadingPanel.Y+10))!=-1)return false;
    }
    State S;
    constexpr Command Commands[]={Command::Start,Command::Settings,Command::Quit,Command::StartRitual};
    for(auto Cmd:Commands){if(S.Current()!=Cmd)return false;S.Move(1);}
    return S.Selected==0&&S.Current()==Command::Start;
}
static_assert(EmberCardUI::MainMenuFits()&&MainMenuViewports());

static_assert(EmberCardUI::HudFraction()<.145f);
static_assert(EmberCardUI::HudTrackFraction()<.002f&&EmberCardUI::HudLabelsFit());
static_assert(EmberCardUI::RitualHudFits()&&EmberCardUI::RitualHudFraction()<=.20f);
constexpr bool RitualViewports(){
 using namespace EmberCardUI;using namespace EmberFlow;
 for(const Rect size: {Rect{0,0,1280,720},Rect{0,0,1920,1080},Rect{0,0,2560,1080},Rect{0,0,800,600}}){
    const Viewport view(size.W,size.H);
    for(const Rect r:{TopLeft,TopRight,StatusLeft,StatusRight,Weapon,HuntPanel,Hint,ForecastPanel,RitualGoalPanel,PactPanel,MindHealth,MindStatus,RegularHealth,TimerLabel,HealthTrack,KillsLabel,WaveLabel,ExperienceLabel,ExperienceTrack,DreadLabel,EvadeLabel,ComboPanel,DevelopLabel,MovementLabel,PauseLabel,WeaponName,WeaponStats,ArmoryModePanel}){
       const Rect actual{view.X(r.X),view.Y(r.Y),r.W*view.Scale,r.H*view.Scale};if(!actual.Inside(size.W,size.H))return false;
    }
    if(RitualHudFraction()*960.f*540.f*view.Scale*view.Scale/(size.W*size.H)>.20f)return false;
 }
 return true;
}
static_assert(RitualViewports());
constexpr bool DraftViewports(){
    using namespace EmberCardUI;using namespace EmberFlow;
    for(const Rect Size:{Rect{0,0,1280,720},Rect{0,0,1920,1080},Rect{0,0,2560,1080},Rect{0,0,800,600}}){
        const Viewport V(Size.W,Size.H);
        for(int I=0;I<MenuCount(Screen::Draft);++I){
            const auto Card=MenuRect(Screen::Draft,I);const DraftLayout L(Card);
            if(!L.Fits(Card))return false;
            for(const auto R:{L.Type,L.Name,L.BeforeTag,L.AfterTag,L.BeforeValue,L.AfterValue,L.Effect,L.Context,L.Rank,L.Action}){
                if(Hit(Screen::Draft,V,V.X(R.X+R.W/2),V.Y(R.Y+R.H/2))!=I)return false;
                const Rect Actual{V.X(R.X),V.Y(R.Y),R.W*V.Scale,R.H*V.Scale};
                if(!Actual.Inside(Size.W,Size.H))return false;
            }
        }
        State S;S.Page=Screen::Draft;
        for(int I=0;I<3;++I){if(S.Selected!=I||S.Current()!=Command::Choose)return false;S.Move(1);}
        if(S.Selected!=0)return false;
    }
    return true;
}
static_assert(DraftViewports());
constexpr bool PactViewports(){
 using namespace EmberCardUI;using namespace EmberFlow;
 for(const Rect Size:{Rect{0,0,1280,720},Rect{0,0,1920,1080},Rect{0,0,2560,1080},Rect{0,0,800,600}}){
    const Viewport V(Size.W,Size.H);
    for(int I=0;I<MenuCount(Screen::RitualUrn);++I){
       const auto B=MenuRect(Screen::RitualUrn,I);const PactLayout L(B);
       if(!L.Fits(B))return false;
       for(const Rect R:{L.Name,L.Gift,L.Rank,L.GainTag,L.Gain,L.RiskTag,L.Risk,L.Risk2,L.Action}){
           if(Hit(Screen::RitualUrn,V,V.X(R.X+R.W/2),V.Y(R.Y+R.H/2))!=I)return false;
           const Rect Actual{V.X(R.X),V.Y(R.Y),R.W*V.Scale,R.H*V.Scale};
           if(!Actual.Inside(Size.W,Size.H))return false;
       }
    }
 }
 return true;
}
static_assert(PactViewports());
int main(){
    using namespace EmberRun;
    using namespace EmberCardUI;
    assert(CallingPreview(0).MaxHP()==125);
    assert(CallingPreview(1).MaxHP()==80&&CallingPreview(1).Power()>1.39f);
    assert(CallingPreview(2).MaxHP()==100&&CallingPreview(2).Cooldown()<2.f&&CallingPreview(2).Leech()==1.5f);
    assert(CallingPreview(3).MaxHP()==95);
    for(int I=0;I<GiftCount;++I){
        Trial T;T.Choosing=true;T.Choices[1]=Gift(I);T.Dread=80;T.Ranks[I]=2;
        const auto Preview=GiftPreview(T,1);
        assert(T.Ranks[I]==2&&T.Choosing&&T.Dread==80);
        assert(Preview.Ranks[I]==3&&!Preview.Choosing);
        switch(Gift(I)){
            case Gift::Blood:assert(Preview.Leech()==T.Leech()+1);break;
            case Gift::Haste:assert(Preview.Interval()<T.Interval());break;
            case Gift::Ward:assert(Preview.MaxHP()==T.MaxHP()+18);break;
            case Gift::Talon:assert(Preview.Power()>T.Power());break;
            case Gift::Step:assert(Preview.Cooldown()<T.Cooldown());break;
            case Gift::Sanity:assert(Preview.Dread==0);break;
            default:assert(false);
        }
    }
    int MetricChecks=0;
    for(int Role=0;Role<4;++Role)for(int F=0;F<3;++F)for(int Rank:{0,1,3,16,50})for(int I=0;I<GiftCount;++I){
        Trial T;T.Role=Calling(Role);T.Choosing=true;T.Choices[2]=Gift(I);T.Ranks[I]=Rank;
        T.Dread=80;T.Combo=5;T.Riposte=1;const auto Form=Focus(F);const auto Spec=EmberCalling::Weapon(T.Role,Form);
        const auto Preview=GiftPreview(T,2);
        const float Old=GiftMetric(T,Gift(I),Form,1.25f),Next=GiftMetric(Preview,Gift(I),Form,1.25f);
        assert(T.Ranks[I]==Rank&&T.Choosing&&T.Dread==80&&Preview.Ranks[I]==Rank+1&&!Preview.Choosing);
        switch(Gift(I)){
            case Gift::Blood:assert(Old==T.Leech()&&Next==Preview.Leech()&&Next>=Old);break;
            case Gift::Haste:assert(Old==EmberCalling::CastInterval(T,Form)&&Next==EmberCalling::CastInterval(Preview,Form)&&Next<=Old);break;
            case Gift::Ward:assert(Old==T.MaxHP()&&Next==Preview.MaxHP()&&Next==Old+18);break;
            case Gift::Talon:assert(Old==T.Power()*Spec.Damage*1.25f&&Next==Preview.Power()*Spec.Damage*1.25f&&Next>Old);break;
            case Gift::Step:assert(Old==T.Cooldown()&&Next==Preview.Cooldown()&&Next<=Old&&Next>=.45f);break;
            case Gift::Sanity:assert(Old==80&&Next==0);break;
            default:assert(false);
        }
        ++MetricChecks;
    }
    for(int Role=0;Role<3;++Role)for(int F=3;F<5;++F)for(int Rank:{0,1,3,16,50}){
        Trial T;T.Role=Calling(Role);T.Ranks[int(Gift::Haste)]=Rank;
        const auto SlotId=EmberArmory::Slot(F);
        const auto Recipe=EmberArmory::Recipe(T.Role,SlotId,EmberArmory::Attack::Primary,0);
        assert(GiftMetric(T,Gift::Talon,SlotId,1.25f)==T.Power()*Recipe.Spell.Damage*1.25f);
        assert(GiftMetric(T,Gift::Haste,SlotId)==EmberArmory::Interval(T,SlotId,EmberArmory::Attack::Primary,0));
        MetricChecks+=2;
    }
    std::printf("Gift metrics PASS %d actual class/form/rank cases; HUD track rectangles %.3f%% / footprint (not fill)\n",MetricChecks,HudTrackFraction()*100.f);
    std::printf("Card/HUD layout and 4 classes + 6 gift previews PASS; estimated base HUD %.2f%%; optional ritual %.2f%%\n",HudFraction()*100,RitualHudFraction()*100);
}
