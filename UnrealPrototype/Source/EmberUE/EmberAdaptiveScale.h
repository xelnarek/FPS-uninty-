#pragma once
#include <cmath>
namespace EmberAdaptive
{
// Opt-in controller for an ordinary fixed screen-percentage path, not Unreal's
// platform-specific Dynamic Resolution or a hardware benchmark. All inputs are
// wall-clock observations. A failed scale probe restores the preceding scale.
inline constexpr int Steps[]={100,95,90,85,80,75,70,67};
inline constexpr int Count=sizeof(Steps)/sizeof(Steps[0]);
inline constexpr double TargetMs=1000./60., WindowMs=2000.;
inline bool Eligible(bool requested,bool supersampling,bool tsr,bool nativeDynamic,
                     bool scaleAvailable,float low,float high,float limit)
{
    return requested&&!supersampling&&tsr&&!nativeDynamic&&scaleAvailable&&std::isfinite(low)&&std::isfinite(high)&&
           low<=67.01f&&high>=99.99f&&std::isfinite(limit)&&(limit==0.f||limit>=59.f);
}
// Shared fixed-scale guard. UE flags are decoded at the callsite.
constexpr bool NativeDynamic(bool settingsEnabled,int operationMode){return settingsEnabled||operationMode>=2;}
constexpr bool Writable(bool present,bool readOnly,unsigned priority,unsigned gamePriority){
    return present&&!readOnly&&priority<=gamePriority;
}
constexpr bool FixedScale(bool tsr,bool nativeDynamic,bool writable){return tsr&&!nativeDynamic&&writable;}
inline bool ReadbackMatches(float requested,float readback){
    return std::isfinite(requested)&&std::isfinite(readback)&&std::fabs(requested-readback)<=.1f;
}
enum class ScaleLabel { Missing,Dynamic,NotTSR,Locked,Manual,SuperActive,SuperInactive,AutoActive,AutoInactive };
inline ScaleLabel Describe(bool present,bool tsr,bool nativeDynamic,bool writable,bool superRequested,
                           bool autoRequested,bool autoEligible,bool owned,float requested,float readback){
    if(!present||!std::isfinite(readback)||readback<=0)return ScaleLabel::Missing;
    if(nativeDynamic)return ScaleLabel::Dynamic;
    if(!tsr)return ScaleLabel::NotTSR;
    if(!writable)return ScaleLabel::Locked;
    if(superRequested)return owned&&ReadbackMatches(125.f,readback)?ScaleLabel::SuperActive:ScaleLabel::SuperInactive;
    if(autoRequested)return autoEligible&&owned&&ReadbackMatches(requested,readback)?ScaleLabel::AutoActive:ScaleLabel::AutoInactive;
    return ScaleLabel::Manual;
}
enum class Reason { None, DownProbe, UpProbe, ProbeRejected };
struct Decision { bool Changed=false; int Percent=100; Reason Why=Reason::None; };
class Controller
{
    enum class Probe{None,Down,Up};
    int Index=0,DownStreak=0,UpStreak=0,Hold=0,Prior=0,ProbeWindows=0;
    int Frames=0,Slow=0;
    double Sum=0,PriorMean=0,ProbeMean=0,ProbeSlow=0;
    Probe Pending=Probe::None;
    void ClearWindow(){Frames=Slow=0;Sum=0;}
    void ClearStreaks(){DownStreak=UpStreak=0;}
    Decision Begin(Probe which,int index,double mean){
        Prior=Index;Index=index;PriorMean=mean;Pending=which;ProbeMean=ProbeSlow=0;ProbeWindows=0;ClearStreaks();
        return {true,Percent(),which==Probe::Down?Reason::DownProbe:Reason::UpProbe};
    }
    Decision Evaluate(double mean,double fraction){
        if(Pending!=Probe::None){
            ProbeMean+=mean;ProbeSlow+=fraction;
            if(++ProbeWindows<2)return {};
            const double after=ProbeMean*.5,slow=ProbeSlow*.5;
            const bool pass=Pending==Probe::Down?(after<=17.2||after<=PriorMean*.95):(after<=18.0&&slow<=.5);
            Pending=Probe::None;ClearStreaks();
            if(!pass){Index=Prior;Hold=8;return {true,Percent(),Reason::ProbeRejected};}
            return {};
        }
        if(Hold>0){--Hold;ClearStreaks();return {};}
        const bool overloaded=mean>18.5&&fraction>=.65;
        const bool stable=mean<=17.2&&fraction<=.1;
        DownStreak=overloaded?DownStreak+1:0;UpStreak=stable?UpStreak+1:0;
        if(DownStreak>=2&&Index<Count-1)return Begin(Probe::Down,Index+1,mean);
        if(UpStreak>=4&&Index>0)return Begin(Probe::Up,Index-1,mean);
        // Bound streak counters even indefinitely at the scale ceiling/floor.
        if(DownStreak>2)DownStreak=2;
        if(UpStreak>4)UpStreak=4;
        return {};
    }
public:
    int Percent()const{return Steps[Index];}
    void Reset(){*this=Controller{};}
    // Freeze the current visible scale. Never carry partial timing evidence or
    // probe comparisons across a modal pause, setting change, or loading screen.
    void Suspend(){ClearWindow();ClearStreaks();Pending=Probe::None;ProbeWindows=0;ProbeMean=ProbeSlow=0;}
    Decision Sample(double FrameMs){
        if(!std::isfinite(FrameMs)||FrameMs<1.||FrameMs>100.){ClearWindow();return {};}
        Sum+=FrameMs;++Frames;if(FrameMs>18.3)++Slow;
        if(Sum<WindowMs)return {};
        if(Frames<16){ClearWindow();return {};}
        const double mean=Sum/Frames,fraction=double(Slow)/Frames;ClearWindow();return Evaluate(mean,fraction);
    }
};
static_assert(Steps[0]==100&&Steps[Count-1]==67);
}
