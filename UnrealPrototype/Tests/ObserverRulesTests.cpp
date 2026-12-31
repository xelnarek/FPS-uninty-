#include "../Source/EmberUE/EmberObserverRules.h"
#include <cassert>
#include <limits>
#include <cstdio>
int main(){
    using namespace EmberObserver;
    Pose A,B;
    for(int I=0;I<60;++I)A.Advance(300,-150,100,1.f/60.f,true);
    for(int I=0;I<120;++I)B.Advance(300,-150,100,1.f/120.f,true);
    assert(std::abs(A.Yaw-B.Yaw)<.001f&&std::abs(A.Pitch-B.Pitch)<.001f&&std::abs(A.Pupil-B.Pupil)<.001f);
    assert(A.Yaw>0&&A.Yaw<MaxYaw&&A.Pitch<0&&A.Pitch>-MaxPitch&&A.Pupil>1.f&&A.Pupil<MaxPupil);
    const Pose Paused=A;A.Advance(-MaxYaw,MaxPitch,0,1.f,false);assert(A.Yaw==Paused.Yaw&&A.Pitch==Paused.Pitch&&A.Pupil==Paused.Pupil);
    Pose Hitch,Clamped;Hitch.Advance(20,12,100,7,true);Clamped.Advance(20,12,100,.1f,true);
    assert(Hitch.Yaw==Clamped.Yaw&&Hitch.Pupil==Clamped.Pupil);
    const float NaN=std::numeric_limits<float>::quiet_NaN();
    for(int I=0;I<10000;++I){A.Advance(I%2?NaN:180,-200,I%3?NaN:200,.01f,true);assert(std::isfinite(A.Yaw)&&std::isfinite(A.Pitch)&&std::isfinite(A.Pupil));assert(std::abs(A.Yaw)<=MaxYaw&&std::abs(A.Pitch)<=MaxPitch&&A.Pupil>=MinPupil&&A.Pupil<=MaxPupil);}
    std::puts("EMBER OBSERVER RULES PASS: exponential bounded gaze, Dread dilation, frame splits, pause, hitch and invalid input");
}
