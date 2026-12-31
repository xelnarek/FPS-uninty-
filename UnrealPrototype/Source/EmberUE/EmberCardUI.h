#pragma once
#include "EmberFlow.h"
#include "EmberRun.h"

namespace EmberCardUI
{
// All coordinates share EmberFlow::Viewport and its real click hit rectangles.
constexpr EmberFlow::Rect TopLeft{18,18,224,64},TopRight{718,18,224,64};
constexpr EmberFlow::Rect StatusLeft{18,88,224,42},StatusRight{718,88,224,30};
constexpr EmberFlow::Rect Weapon{718,474,224,42},HuntPanel{718,438,224,30},Hint{18,474,300,42};
constexpr EmberFlow::Rect MindHealth{28,46,90,20},MindStatus{124,46,108,20};
static_assert(!MindHealth.Overlap(MindStatus)&&MindHealth.X>=TopLeft.X&&MindStatus.X+MindStatus.W<=TopLeft.X+TopLeft.W&&MindHealth.Y+MindHealth.H<=TopLeft.Y+TopLeft.H&&MindStatus.Y+MindStatus.H<=TopLeft.Y+TopLeft.H);
constexpr EmberFlow::Rect ForecastPanel{296,77,368,27},RitualGoalPanel{250,109,460,25};
constexpr float Area(EmberFlow::Rect R){return R.W*R.H;}
constexpr float HudFraction()
{
    return (Area(TopLeft)+Area(TopRight)+Area(StatusLeft)+Area(StatusRight)+
            Area(Weapon)+Area(HuntPanel)+Area(Hint)+176*32.f)/(960.f*540.f);
}
static_assert(HudFraction()<.20f);
constexpr bool RitualHudFits(){
    const EmberFlow::Rect controls[]={TopLeft,TopRight,StatusLeft,StatusRight,Weapon,HuntPanel,Hint,ForecastPanel,RitualGoalPanel};
    for(int i=0;i<9;++i){if(!controls[i].Inside(960,540))return false;for(int j=i+1;j<9;++j)if(controls[i].Overlap(controls[j]))return false;}
    return true;
}
constexpr float RitualHudFraction(){return HudFraction()+(Area(ForecastPanel)+Area(RitualGoalPanel))/(960.f*540.f);}
static_assert(RitualHudFits()&&RitualHudFraction()<=.195f);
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
