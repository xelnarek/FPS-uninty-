#include "../Source/EmberUE/EmberVideoModes.h"
using namespace EmberVideo;
constexpr bool Modes(){
    Catalog Raw;Raw.Add({1280,720});Raw.Add({1920,1080});Raw.Add({2560,1440});Raw.Add({2560,1080});Raw.Add({1920,1080});Raw.Add({-1,1080});Raw.Add({100,100});
    if(Raw.Count!=4||NativeLimit({2560,1440},{2560,1440},{1280,720},Raw)!=Size{2560,1440})return false;
    Catalog Exclusive;for(int I=0;I<Raw.Count;++I)Exclusive.Add(Raw.Items[I],{2560,1440});
    if(!Exclusive.Contains({2560,1080})||!Exclusive.Contains({1920,1080})||Exclusive.Next({1280,720},{2560,1440})!=Size{1920,1080})return false;
    Catalog Window;Window.Add({1280,720},{2560,1400});Window.Add({1920,1080},{2560,1400});Window.Add({2560,1440},{2560,1400});
    if(Window.Count!=2||NextMode(Mode::Borderless,true)!=Mode::Exclusive||NextMode(Mode::Borderless,false)!=Mode::Windowed)return false;
    const auto Border=ForMode(Mode::Borderless,{1280,720},{2560,1440},Window,Exclusive);
    if(Border.Resolution!=Size{2560,1440}||CycleResolution(Border,{2560,1440},Window,Exclusive)!=Border)return false;
    const auto Ex=ForMode(Mode::Exclusive,{1280,720},{2560,1440},Window,Exclusive);
    if(Ex.WindowMode!=Mode::Exclusive||CycleResolution(Ex,{2560,1440},Window,Exclusive).Resolution!=Size{1920,1080})return false;
    Catalog Monitor1080;Monitor1080.Add({3840,2160},NativeLimit({1920,1080},{3840,2160},{1280,720},Raw));Monitor1080.Add({1920,1080},{1920,1080});
    if(Monitor1080.Count!=1||!Monitor1080.Contains({1920,1080}))return false;
    Catalog Empty;
    return ForMode(Mode::Exclusive,{1280,720},{1920,1080},Window,Empty).WindowMode==Mode::Borderless&&NativeLimit({}, {}, {1280,720},Empty)==Size{1280,720}&&NativeLimit({}, {}, {},Empty)==Size{1280,720};
}
static_assert(Modes());
