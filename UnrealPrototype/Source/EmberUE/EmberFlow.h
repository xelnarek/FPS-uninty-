#pragma once
#include <initializer_list>

// Engine-independent menu/arena contract. Logical HUD coordinates are also used
// for mouse hit tests, so scaling cannot diverge from interactive controls.
namespace EmberFlow
{
enum class Screen { Intro, Main, Calling, Draft, Talents, Running, Paused, Results, Settings, Benchmark, VideoConfirm, RitualUrn, RitualCleared };
enum class Command { None, Start, Choose, LevelUp, Tree, Resume, Retry, Settings, MainMenu, Quit, Back, Escape, Finish, Quality, Sensitivity, Fov, FrameCap, VSync, Volume, Resolution, RenderScale, Tempo, WindowMode, ApplyVideo, ConfirmVideo, RevertVideo, AntiAliasing, HDROutput, StartRitual, EnterEndless };
enum class Effect { None, Learn, AcceptGift, ResetRun, ResetMenu, RecordResult, Quit, Quality, Sensitivity, Fov, FrameCap, VSync, Volume, Resolution, RenderScale, Tempo, WindowMode, ApplyVideo, ConfirmVideo, RevertVideo, AntiAliasing, HDROutput };

constexpr int MenuCount(Screen P){
    return P==Screen::Calling?4:P==Screen::Talents||P==Screen::Draft||P==Screen::RitualUrn?3:P==Screen::RitualCleared?2:P==Screen::Main?4:P==Screen::Paused?4:P==Screen::Results?3:P==Screen::Settings?14:P==Screen::VideoConfirm?2:0;
}
constexpr Command Item(Screen P,int I){
    if(I<0||I>=MenuCount(P))return Command::None;
    switch(P){
        case Screen::Calling:case Screen::Talents:case Screen::Draft:case Screen::RitualUrn:return Command::Choose;
        case Screen::Main: return I==0?Command::Start:I==1?Command::Settings:I==2?Command::Quit:Command::StartRitual;
        case Screen::RitualCleared:return I==0?Command::EnterEndless:Command::Finish;
        case Screen::Paused: return I==0?Command::Resume:I==1?Command::Retry:I==2?Command::Settings:Command::MainMenu;
        case Screen::Results:return I==0?Command::Retry:I==1?Command::MainMenu:Command::Settings;
        case Screen::Settings:return I==0?Command::Quality:I==1?Command::Sensitivity:I==2?Command::Fov:I==3?Command::FrameCap:I==4?Command::VSync:I==5?Command::Volume:I==6?Command::WindowMode:I==7?Command::Resolution:I==8?Command::ApplyVideo:I==9?Command::RenderScale:I==10?Command::Tempo:I==11?Command::AntiAliasing:I==12?Command::HDROutput:Command::Back;
        case Screen::VideoConfirm:return I==0?Command::ConfirmVideo:Command::RevertVideo;
        default:return Command::None;
    }
}
constexpr int NextIndex(int I,int N,int Delta){
    if(N<=0)return 0;
    int V=(I%N+Delta%N)%N;
    return V<0?V+N:V;
}
inline constexpr float Sensitivities[]={.6f,1.f,1.4f,1.8f};
inline constexpr float Fovs[]={85.f,95.f,105.f,115.f};
inline constexpr float FrameCaps[]={0.f,60.f,90.f,120.f,144.f};
constexpr float Abs(float V){return V<0?-V:V;}
template<int N> constexpr float CycleValue(float Value,const float (&Choices)[N],int DefaultIndex)
{
    for(int I=0;I<N;++I)if(Abs(Value-Choices[I])<.01f)return Choices[(I+1)%N];
    return Choices[DefaultIndex];
}
constexpr float NextScale(float Current,float Minimum,float Maximum){
    for(float Value: {67.f,75.f,85.f,100.f})
        if(Value>=Minimum&&Value<=Maximum&&Value>Current+.5f)return Value;
    return Maximum<67.f?Maximum:Minimum>67.f?Minimum:67.f;
}
constexpr float NextDisplayScale(float Current,float Minimum,float Maximum,bool SupportsSuper){
    return SupportsSuper&&Current>=99.5f&&Current<124.5f?125.f:Current>=124.5f?NextScale(100.f,Minimum,Maximum):NextScale(Current,Minimum,Maximum);
}
constexpr int NextAA(int Current){return Current==2?3:2;}
constexpr int NextQuality(int Current){return Current>=0&&Current<=3?NextIndex(Current,4,1):2;}
struct State
{
    Screen Page=Screen::Main;
    Screen ReturnFromSettings=Screen::Main;
    int Selected=0;
    constexpr void Initialize(bool Benchmark){Page=Benchmark?Screen::Benchmark:Screen::Main;ReturnFromSettings=Screen::Main;Selected=0;}
    constexpr bool CanSimulate()const{return Page==Screen::Running;}
    constexpr void Move(int Direction){Selected=NextIndex(Selected,MenuCount(Page),Direction);}
    constexpr Command Current()const{return Item(Page,Selected);}
    constexpr Effect Apply(Command C){
        if(Page==Screen::Benchmark||Page==Screen::RitualUrn||Page==Screen::RitualCleared)return Effect::None;
        if(Page==Screen::VideoConfirm){if(C==Command::ConfirmVideo)return Effect::ConfirmVideo;if(C==Command::RevertVideo||C==Command::Escape)return Effect::RevertVideo;return Effect::None;}
        if(Page==Screen::Intro){
            if(C==Command::Escape)Page=Screen::Main;
            return Effect::None;
        }
        if(Page==Screen::Talents){
            if(C==Command::Escape||C==Command::Tree){Page=Screen::Running;Selected=0;}
            else if(C==Command::Choose&&Current()==Command::Choose)return Effect::Learn;
            return Effect::None;
        }
        if(C==Command::Tree&&Page==Screen::Running){Page=Screen::Talents;Selected=0;return Effect::None;}
        if(C==Command::Escape){
            if(Page==Screen::Calling){Page=Screen::Main;Selected=0;return Effect::None;}
            if(Page==Screen::Running){Page=Screen::Paused;Selected=0;return Effect::None;}
            if(Page==Screen::Paused)C=Command::Resume;
            else if(Page==Screen::Settings)C=Command::Back;
            else if(Page==Screen::Results)C=Command::MainMenu;
        }
        if(C==Command::Finish&&Page==Screen::Running){Page=Screen::Results;Selected=0;return Effect::RecordResult;}
        if((C==Command::Start||C==Command::StartRitual)&&Page==Screen::Main){Page=Screen::Calling;Selected=0;return Effect::None;}
        if(C==Command::LevelUp&&Page==Screen::Running){Page=Screen::Draft;Selected=0;return Effect::None;}
        if(C==Command::Choose&&Current()==Command::Choose){
            const auto Result=Page==Screen::Calling?Effect::ResetRun:Effect::AcceptGift;
            Page=Screen::Running;Selected=0;return Result;
        }
        if(C==Command::Resume&&Page==Screen::Paused){Page=Screen::Running;Selected=0;return Effect::None;}
        if(C==Command::Retry&&(Page==Screen::Paused||Page==Screen::Results)){Page=Screen::Running;Selected=0;return Effect::ResetRun;}
        if(C==Command::Settings&&(Page==Screen::Main||Page==Screen::Paused||Page==Screen::Results)){
            ReturnFromSettings=Page;Page=Screen::Settings;Selected=0;return Effect::None;
        }
        if(C==Command::MainMenu&&(Page==Screen::Paused||Page==Screen::Results)){
            Page=Screen::Main;Selected=0;return Effect::ResetMenu;
        }
        if(C==Command::Quit&&Page==Screen::Main)return Effect::Quit;
        if(Page==Screen::Settings){
            switch(C){
                case Command::Back: Page=ReturnFromSettings;Selected=0;return Effect::None;
                case Command::Quality:return Effect::Quality;
                case Command::Sensitivity:return Effect::Sensitivity;
                case Command::Fov:return Effect::Fov;
                case Command::FrameCap:return Effect::FrameCap;
                case Command::VSync:return Effect::VSync;
                case Command::Volume:return Effect::Volume;
                case Command::Resolution:return Effect::Resolution;
                case Command::WindowMode:return Effect::WindowMode;
                case Command::ApplyVideo:return Effect::ApplyVideo;
                case Command::AntiAliasing:return Effect::AntiAliasing;
                case Command::HDROutput:return Effect::HDROutput;
                case Command::RenderScale:return Effect::RenderScale;
                case Command::Tempo:return Effect::Tempo;
                default:break;
            }
        }
        return Effect::None;
    }
};
struct SessionBest{
    float Seconds=0;int Kills=0;
    constexpr void Record(float Age,int Count){if(Age>Seconds)Seconds=Age;if(Count>Kills)Kills=Count;}
};
constexpr float Min(float A,float B){return A<B?A:B;}
struct Rect{
    float X,Y,W,H;
    constexpr bool Contains(float PX,float PY)const{return PX>=X&&PY>=Y&&PX<X+W&&PY<Y+H;}
    constexpr bool Inside(float Width,float Height)const{return X>=0&&Y>=0&&X+W<=Width&&Y+H<=Height&&W>0&&H>0;}
    constexpr bool Overlap(Rect R)const{return X<R.X+R.W&&X+W>R.X&&Y<R.Y+R.H&&Y+H>R.Y;}
};
struct Viewport{
    float Scale,OffsetX,OffsetY;
    constexpr Viewport(float W,float H):Scale(W>0&&H>0?Min(W/960.f,H/540.f):0.f),OffsetX((W-960.f*Scale)*.5f),OffsetY((H-540.f*Scale)*.5f){}
    constexpr float X(float V)const{return OffsetX+V*Scale;}
    constexpr float Y(float V)const{return OffsetY+V*Scale;}
};
constexpr Rect MenuRect(Screen P,int Index){
    if(P==Screen::Calling)return {26.f+Index*230.f,148.f,218.f,265.f};
    if(P==Screen::Talents||P==Screen::Draft||P==Screen::RitualUrn)return {54.f+Index*292.f,148.f,268.f,265.f};
    if(P==Screen::Main)return {68.f,232.f+Index*49.f,310.f,42.f};
    if(P==Screen::Settings){if(Index==11||Index==12)return {510.f,141.f+(Index-11)*35.f,394.f,29.f};return {56.f,139.f+(Index==13?11:Index)*27.f,368.f,25.f};}
    return {56.f,178.f+Index*56.f,368.f,48.f};
}
constexpr int Hit(Screen P,Viewport V,float MouseX,float MouseY){
    if(V.Scale<=0)return -1;
    const float X=(MouseX-V.OffsetX)/V.Scale,Y=(MouseY-V.OffsetY)/V.Scale;
    for(int I=0;I<MenuCount(P);++I)if(MenuRect(P,I).Contains(X,Y))return I;
    return -1;
}
}
