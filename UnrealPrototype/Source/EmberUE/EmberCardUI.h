#pragma once
#include "EmberFlow.h"
#include "EmberRun.h"
#include "EmberCalling.h"
#include "EmberArmory.h"

namespace EmberCardUI
{
// All coordinates share EmberFlow::Viewport and its real click hit rectangles.
constexpr EmberFlow::Rect TopLeft{18,18,204,51},TopRight{742,18,200,44};
constexpr EmberFlow::Rect StatusLeft{18,72,204,47},StatusRight{742,66,200,18};
constexpr EmberFlow::Rect Weapon{730,480,212,36},HuntPanel{730,455,212,20},Hint{18,464,350,48};
constexpr EmberFlow::Rect TimerLabel{20,18,202,20},RegularHealth{20,40,200,18},MindHealth{20,40,90,18},MindStatus{114,40,106,18};
constexpr EmberFlow::Rect HealthTrack{20,61,200,3},KillsLabel{744,18,198,20},WaveLabel{744,40,198,18};
constexpr EmberFlow::Rect ExperienceLabel{20,72,202,19},ExperienceTrack{20,94,200,2},DreadLabel{20,98,202,20};
constexpr EmberFlow::Rect EvadeLabel{744,66,198,18},ComboPanel{392,18,176,20};
constexpr EmberFlow::Rect ForecastPanel{296,48,368,21},RitualGoalPanel{235,73,490,25},PactPanel{235,100,490,18};
constexpr EmberFlow::Rect DevelopLabel{20,464,348,16},MovementLabel{20,481,348,14},PauseLabel{20,497,348,15};
constexpr EmberFlow::Rect WeaponName{730,480,212,18},WeaponStats{730,499,212,17};
constexpr EmberFlow::Rect ArmoryModePanel{520,432,422,20};
constexpr float Area(EmberFlow::Rect R){return R.W*R.H;}
constexpr float HudFraction()
{
    // Upper-bound footprint of all ordinary labels, including actual key hints.
    // No filled zones are drawn; only the two narrow meter tracks use rectangles.
    return (Area(TopLeft)+Area(TopRight)+Area(StatusLeft)+Area(StatusRight)+
            Area(Weapon)+Area(HuntPanel)+Area(Hint)+Area(ComboPanel)+Area(ArmoryModePanel))/(960.f*540.f);
}
static_assert(HudFraction()<.15f);
constexpr bool RitualHudFits(){
    const EmberFlow::Rect controls[]={TopLeft,TopRight,StatusLeft,StatusRight,Weapon,HuntPanel,Hint,ComboPanel,ForecastPanel,RitualGoalPanel,ArmoryModePanel,PactPanel};
    constexpr int N=int(sizeof(controls)/sizeof(controls[0]));
    for(int i=0;i<N;++i){if(!controls[i].Inside(960,540))return false;for(int j=i+1;j<N;++j)if(controls[i].Overlap(controls[j]))return false;}
    return true;
}
constexpr float RitualHudFraction(){return HudFraction()+(Area(ForecastPanel)+Area(RitualGoalPanel)+Area(PactPanel))/(960.f*540.f);}
constexpr float HudTrackFraction(){return (Area(HealthTrack)+Area(ExperienceTrack))/(960.f*540.f);}
static_assert(RitualHudFits()&&RitualHudFraction()<=.20f&&HudTrackFraction()<.002f);
// Main reading slab deliberately leaves the live arena and Book unobstructed.
constexpr EmberFlow::Rect MainReadingPanel{42,48,372,474},MainBookPanel{550,382,376,126};
constexpr EmberFlow::Rect MainTitle{66,123,338,62},MainRecord{69,438,335,72};
constexpr bool ContainsRect(EmberFlow::Rect A,EmberFlow::Rect B){
    return B.X>=A.X&&B.Y>=A.Y&&B.X+B.W<=A.X+A.W&&B.Y+B.H<=A.Y+A.H;
}
constexpr bool HudLabelsFit(){
    return ContainsRect(TopLeft,TimerLabel)&&ContainsRect(TopLeft,RegularHealth)&&ContainsRect(TopLeft,MindHealth)&&ContainsRect(TopLeft,MindStatus)&&
        !MindHealth.Overlap(MindStatus)&&ContainsRect(TopLeft,HealthTrack)&&
        ContainsRect(TopRight,KillsLabel)&&ContainsRect(TopRight,WaveLabel)&&
        ContainsRect(StatusLeft,ExperienceLabel)&&ContainsRect(StatusLeft,ExperienceTrack)&&ContainsRect(StatusLeft,DreadLabel)&&
        ContainsRect(StatusRight,EvadeLabel)&&ContainsRect(Hint,DevelopLabel)&&ContainsRect(Hint,MovementLabel)&&
        ContainsRect(Hint,PauseLabel)&&ContainsRect(Weapon,WeaponName)&&ContainsRect(Weapon,WeaponStats)&&
        !DevelopLabel.Overlap(MovementLabel)&&!MovementLabel.Overlap(PauseLabel)&&!WeaponName.Overlap(WeaponStats);
}
static_assert(HudLabelsFit());
constexpr bool MainMenuFits(){
    using namespace EmberFlow;
    if(!MainReadingPanel.Inside(960,540)||!MainBookPanel.Inside(960,540)||
       MainReadingPanel.Overlap(MainBookPanel)||!ContainsRect(MainReadingPanel,MainTitle)||
       !ContainsRect(MainReadingPanel,MainRecord)||MenuCount(Screen::Main)!=4)return false;
    for(int I=0;I<MenuCount(Screen::Main);++I){
        const auto B=MenuRect(Screen::Main,I);
        if(!ContainsRect(MainReadingPanel,B)||B.Overlap(MainTitle)||B.Overlap(MainRecord)||
           B.Overlap(MainBookPanel))return false;
        for(int J=I+1;J<MenuCount(Screen::Main);++J)if(B.Overlap(MenuRect(Screen::Main,J)))return false;
    }
    return true;
}
static_assert(MainMenuFits());
constexpr EmberFlow::Rect CardSection(EmberFlow::Rect B,float Y,float H)
{
    return {B.X+10,B.Y+Y,B.W-20,H};
}
constexpr bool SectionsFit(EmberFlow::Rect B)
{
    const auto A=CardSection(B,12,25),I=CardSection(B,41,58),N=CardSection(B,104,39),
        S=CardSection(B,146,29),E=CardSection(B,180,48),F=CardSection(B,231,25);
    return A.Inside(960,540)&&I.Inside(960,540)&&N.Inside(960,540)&&
           S.Inside(960,540)&&E.Inside(960,540)&&F.Inside(960,540)&&
           F.Y+F.H<=B.Y+B.H&&!A.Overlap(I)&&!I.Overlap(N)&&!N.Overlap(S)&&!S.Overlap(E)&&!E.Overlap(F);
}
struct PactLayout {
    EmberFlow::Rect Name,Gift,Rank,GainTag,Gain,RiskTag,Risk,Risk2,Action;
    constexpr PactLayout(EmberFlow::Rect B):Name(CardSection(B,12,34)),Gift(CardSection(B,50,24)),
        Rank(CardSection(B,76,23)),GainTag(CardSection(B,104,19)),Gain(CardSection(B,125,27)),
        RiskTag(CardSection(B,157,19)),Risk(CardSection(B,178,24)),Risk2(CardSection(B,204,21)),Action(CardSection(B,232,25)){}
    constexpr bool Fits(EmberFlow::Rect B)const{
        const EmberFlow::Rect rows[]={Name,Gift,Rank,GainTag,Gain,RiskTag,Risk,Risk2,Action};
        constexpr int N=int(sizeof(rows)/sizeof(rows[0]));
        for(int i=0;i<N;++i){if(!ContainsRect(B,rows[i]))return false;
            for(int j=i+1;j<N;++j)if(rows[i].Overlap(rows[j]))return false;}
        return true;
    }
};
static_assert(PactLayout(EmberFlow::MenuRect(EmberFlow::Screen::RitualUrn,0)).Fits(EmberFlow::MenuRect(EmberFlow::Screen::RitualUrn,0)));
struct DraftLayout {
    EmberFlow::Rect Type,Name,BeforeTag,AfterTag,BeforeValue,AfterValue,Effect,Context,Rank,Action;
    constexpr DraftLayout(EmberFlow::Rect B):
        Type{B.X+65,B.Y+14,B.W-77,34},Name{B.X+10,B.Y+63,B.W-20,34},
        BeforeTag{B.X+10,B.Y+100,(B.W-30)*.5f,18},AfterTag{B.X+B.W*.5f+5,B.Y+100,(B.W-30)*.5f,18},
        BeforeValue{BeforeTag.X,B.Y+119,BeforeTag.W,32},AfterValue{AfterTag.X,B.Y+119,AfterTag.W,32},
        Effect{B.X+10,B.Y+156,B.W-20,23},Context{B.X+10,B.Y+181,B.W-20,21},
        Rank{B.X+10,B.Y+205,B.W-20,20},Action{B.X+10,B.Y+231,B.W-20,25}{}
    constexpr bool Fits(EmberFlow::Rect B)const{
        const EmberFlow::Rect rows[]={Type,Name,BeforeTag,AfterTag,BeforeValue,AfterValue,Effect,Context,Rank,Action};
        for(int i=0;i<10;++i){if(!ContainsRect(B,rows[i]))return false;
            for(int j=i+1;j<10;++j)if(rows[i].Overlap(rows[j]))return false;}
        return true;
    }
};
static_assert(DraftLayout(EmberFlow::MenuRect(EmberFlow::Screen::Draft,0)).Fits(EmberFlow::MenuRect(EmberFlow::Screen::Draft,0)));
inline float GiftMetric(const EmberRun::Trial& T,EmberRun::Gift G,EmberArmory::Slot S,float CastMultiplier=1.f){
    const auto Spec=EmberArmory::Recipe(T.Role,S,EmberArmory::Attack::Primary,0).Spell;
    switch(G){
        case EmberRun::Gift::Blood:return T.Leech();
        case EmberRun::Gift::Haste:return EmberArmory::Interval(T,S,EmberArmory::Attack::Primary,0);
        case EmberRun::Gift::Ward:return T.MaxHP();
        case EmberRun::Gift::Talon:return T.Power()*Spec.Damage*CastMultiplier;
        case EmberRun::Gift::Step:return T.Cooldown();
        case EmberRun::Gift::Sanity:return T.Dread;
        default:return 0.f;
    }
}
inline float GiftMetric(const EmberRun::Trial& T,EmberRun::Gift G,EmberRun::Focus F,float CastMultiplier=1.f){return GiftMetric(T,G,EmberArmory::BaseSlot(F),CastMultiplier);}
inline EmberRun::Trial CallingPreview(int Id)
{
    EmberRun::Trial Result;
    Result.Role=EmberRun::Calling(Id<0||Id>3?0:Id);
    return Result;
}
inline EmberRun::Trial GiftPreview(const EmberRun::Trial& Before,int Index)
{
    // Do not change the live trial or create fake values.
    auto After=Before;
    if(Index>=0&&Index<3)After.Choose(Index);
    return After;
}
}
