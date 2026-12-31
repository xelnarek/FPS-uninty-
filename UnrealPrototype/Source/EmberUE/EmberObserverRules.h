#pragma once
#include <algorithm>
#include <cmath>
namespace EmberObserver {
constexpr float MaxYaw=23.f,MaxPitch=18.f,MinPupil=.92f,MaxPupil=1.62f;
inline float Safe(float Value,float Fallback=0.f){return std::isfinite(Value)?Value:Fallback;}
inline float Clamp(float V,float A,float B){return std::clamp(Safe(V),A,B);}
struct Pose {
    float Yaw=0.f,Pitch=0.f,Pupil=1.f;
    void Advance(float TargetYaw,float TargetPitch,float Dread,float Dt,bool Active){
        if(!Active||!std::isfinite(Dt)||Dt<=0)return;
        // A capped, exponential response cannot snap after a long frame.
        const float T=std::min(Dt,.1f),A=1.f-std::exp(-2.2f*T),B=1.f-std::exp(-1.3f*T);
        Yaw=Clamp(Yaw+(Clamp(TargetYaw,-MaxYaw,MaxYaw)-Yaw)*A,-MaxYaw,MaxYaw);
        Pitch=Clamp(Pitch+(Clamp(TargetPitch,-MaxPitch,MaxPitch)-Pitch)*A,-MaxPitch,MaxPitch);
        const float Target=MinPupil+(MaxPupil-MinPupil)*Clamp(Dread/100.f,0.f,1.f);
        Pupil=Clamp(Pupil+(Target-Pupil)*B,MinPupil,MaxPupil);
    }
};
}
