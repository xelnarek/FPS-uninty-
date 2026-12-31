#include "../Source/EmberUE/EmberFlow.h"
using namespace EmberFlow;
constexpr bool Flow(){
    State S;
    if(S.Page!=Screen::Main||S.CanSimulate()||MenuCount(S.Page)!=4)return false;
    if(S.Apply(Command::Resume)!=Effect::None||S.Page!=Screen::Main)return false;
    if(S.Apply(Command::Escape)!=Effect::None||S.Page!=Screen::Main)return false;
    if(S.Apply(Command::Settings)!=Effect::None||S.Page!=Screen::Settings||MenuCount(S.Page)!=14)return false;
    if(S.Apply(Command::Quality)!=Effect::Quality||S.Apply(Command::Sensitivity)!=Effect::Sensitivity)return false;
    if(S.Apply(Command::Start)!=Effect::None||S.Page!=Screen::Settings)return false;
    if(S.Apply(Command::Back)!=Effect::None||S.Page!=Screen::Main)return false;
    if(S.Apply(Command::Start)!=Effect::None||S.Page!=Screen::Calling||S.CanSimulate())return false;
    if(S.Apply(Command::Escape)!=Effect::None||S.Page!=Screen::Main)return false;
    S.Apply(Command::Start);S.Move(2);
    if(S.Apply(S.Current())!=Effect::ResetRun||!S.CanSimulate())return false;
    if(S.Apply(Command::LevelUp)!=Effect::None||S.CanSimulate()||S.Page!=Screen::Draft)return false;
    S.Apply(Command::Escape);S.Apply(Command::Retry);
    if(S.Page!=Screen::Draft||S.Apply(S.Current())!=Effect::AcceptGift||!S.CanSimulate())return false;
    if(S.Apply(Command::Escape)!=Effect::None||S.Page!=Screen::Paused||S.CanSimulate())return false;
    if(S.Apply(Command::Settings)!=Effect::None||S.CanSimulate()||S.Page!=Screen::Settings)return false;
    if(S.Apply(Command::Escape)!=Effect::None||S.Page!=Screen::Paused)return false;
    if(S.Apply(Command::Resume)!=Effect::None||!S.CanSimulate())return false;
    if(S.Apply(Command::Finish)!=Effect::RecordResult||S.Page!=Screen::Results||S.CanSimulate())return false;
    if(S.Apply(Command::Finish)!=Effect::None)return false;
    if(S.Apply(Command::Retry)!=Effect::ResetRun||!S.CanSimulate())return false;
    if(S.Apply(Command::Escape)!=Effect::None||S.Page!=Screen::Paused)return false;
    if(S.Apply(Command::MainMenu)!=Effect::ResetMenu||S.Page!=Screen::Main)return false;
    if(S.Apply(Command::Quit)!=Effect::Quit)return false;
    return true;
}
constexpr bool Benchmark(){
    State S;S.Initialize(true);
    constexpr Command Commands[]={Command::Start,Command::Escape,Command::Retry,Command::Settings,Command::Quit,Command::Finish};
    for(auto Cmd:Commands){
        if(S.Apply(Cmd)!=Effect::None||S.Page!=Screen::Benchmark||S.CanSimulate())return false;
    }
    return MenuCount(S.Page)==0;
}
constexpr bool Navigation(){
    State S;
    S.Move(-1);if(S.Selected!=MenuCount(Screen::Main)-1||S.Current()!=Command::StartRitual)return false;
    S.Move(1);if(S.Selected!=0||S.Current()!=Command::Start)return false;
    S.Apply(Command::Settings);S.Move(13);if(S.Current()!=Command::Back)return false;
    S.Apply(S.Current());return S.Page==Screen::Main;
}
constexpr bool Layout(){
    constexpr Screen Pages[]={Screen::Main,Screen::Calling,Screen::Draft,Screen::Talents,Screen::Paused,Screen::Results,Screen::Settings,Screen::VideoConfirm,Screen::RitualUrn,Screen::RitualCleared};
    for(auto P:Pages){
        int Count=MenuCount(P);
        for(int I=0;I<Count;++I){
            auto R=MenuRect(P,I);if(!R.Inside(960,540))return false;
            for(int J=0;J<I;++J)if(R.Overlap(MenuRect(P,J)))return false;
            constexpr Viewport Areas[]={Viewport(1920,1080),Viewport(1280,720),Viewport(2560,1080),Viewport(800,600),Viewport(960,540)};
            for(auto V:Areas){
                if(Hit(P,V,V.X(R.X+R.W/2),V.Y(R.Y+R.H/2))!=I)return false;
            }
        }
    }
    return Hit(Screen::Main,Viewport(2560,1080),0,100)==-1 && Hit(Screen::Main,Viewport(0,0),100,100)==-1;
}
constexpr bool Records(){
    SessionBest B;B.Record(15,4);B.Record(12,7);B.Record(30,2);
    return B.Seconds==30&&B.Kills==7&&NextIndex(0,4,-1)==3&&NextIndex(3,4,1)==0;
}
static_assert(Flow());static_assert(Benchmark());static_assert(Navigation());static_assert(Layout());static_assert(Records());

constexpr bool GameplayGate(){
    State S;float Age=0;int Spawns=0,Chase=0;
    for(int I=0;I<12;++I){
        if(S.CanSimulate()){Age+=1.f;++Spawns;++Chase;}
    }
    if(Age!=0||Spawns||Chase)return false;
    S.Apply(Command::Start);S.Apply(Command::Choose);
    for(int I=0;I<10;++I)if(S.CanSimulate()){Age+=1.f;++Spawns;++Chase;}
    S.Apply(Command::Escape);
    for(int I=0;I<20;++I)if(S.CanSimulate()){Age+=1.f;++Spawns;++Chase;}
    if(Age!=10||Spawns!=10||Chase!=10)return false;
    S.Apply(Command::Resume);if(!S.CanSimulate())return false;
    S.Apply(Command::Finish);
    if(S.CanSimulate())return false;
    S.Initialize(true);return !S.CanSimulate();
}
static_assert(GameplayGate());
static_assert(NextQuality(2)==3&&NextQuality(3)==0&&NextQuality(-1)==2&&NextQuality(4)==2);
static_assert(CycleValue(95.f,Fovs,1)==105.f&&CycleValue(115.f,Fovs,1)==85.f);
static_assert(CycleValue(1.f,Sensitivities,1)==1.4f&&CycleValue(1.8f,Sensitivities,1)==.6f);
static_assert(CycleValue(144.f,FrameCaps,1)==0.f&&CycleValue(0.f,FrameCaps,1)==60.f&&CycleValue(77.f,FrameCaps,1)==60.f);

constexpr bool Intro(){
    State S;S.Page=Screen::Intro;
    S.Apply(Command::Start);
    if(S.Page!=Screen::Intro||S.CanSimulate()||MenuCount(S.Page))return false;
    S.Apply(Command::Escape);
    return S.Page==Screen::Main&&!S.CanSimulate();
}
static_assert(Intro());

static_assert(Item(Screen::Settings,6)==Command::WindowMode&&Item(Screen::Settings,7)==Command::Resolution&&Item(Screen::Settings,8)==Command::ApplyVideo&&Item(Screen::Settings,9)==Command::RenderScale);
static_assert(NextScale(75,50,100)==85&&NextScale(85,50,100)==100);
static_assert(NextScale(100,50,100)==67&&NextScale(100,80,100)==80);
constexpr bool TreeFlow(){
    State S;S.Apply(Command::Tree);
    if(S.Page!=Screen::Main)return false;
    S.Apply(Command::Start);S.Apply(Command::Choose);S.Apply(Command::Tree);
    if(S.CanSimulate()||S.Page!=Screen::Talents)return false;
    S.Move(-1);
    if(S.Selected!=2||S.Apply(S.Current())!=Effect::Learn)return false;
    S.Apply(Command::Escape);
    return S.CanSimulate();
}
static_assert(TreeFlow());

constexpr bool DarkHouseSelection(){
    State S;S.Apply(Command::Start);S.Move(-1);
    if(S.Selected!=3||S.Apply(S.Current())!=Effect::ResetRun)return false;
    S.Apply(Command::LevelUp);
    return MenuCount(S.Page)==3&&Item(S.Page,3)==Command::None;
}
static_assert(DarkHouseSelection());

constexpr bool VideoConfirmation(){State S; S.Page=Screen::Settings; if(S.Apply(Command::WindowMode)!=Effect::WindowMode||S.Apply(Command::Resolution)!=Effect::Resolution||S.Apply(Command::ApplyVideo)!=Effect::ApplyVideo)return false; S.Page=Screen::VideoConfirm; if(S.Apply(Command::Start)!=Effect::None||S.Apply(Command::Escape)!=Effect::RevertVideo||S.Apply(Command::ConfirmVideo)!=Effect::ConfirmVideo)return false;return !S.CanSimulate();}
static_assert(VideoConfirmation());

static_assert(Item(Screen::Settings,11)==Command::AntiAliasing&&Item(Screen::Settings,12)==Command::HDROutput);
static_assert(NextDisplayScale(100,50,100,true)==125&&NextDisplayScale(125,50,100,true)==67&&NextDisplayScale(100,50,100,false)==67);
static_assert(NextAA(2)==3&&NextAA(3)==2);
