#pragma once
#include <algorithm>
#include <array>
#include <cmath>

namespace EmberMagicVisual {
// These dimensions are visual centimetres only. Collision, power, range,
// cadence and all hit queries continue to use EmberRun::Weapon.
struct Profile { float HeadLength,HeadWidth,TrailLength,TrailWidth,CorePower,CoronaPower,SpinPerMetre,CastLight; };
constexpr Profile Style(int Form){
    return Form==1?Profile{31,6,104,3.0f,1.35f,1.65f,32,280}:
           Form==2?Profile{15,9,38,3.6f,1.25f,1.40f,160,230}:
                   Profile{19,15,62,5.0f,1.45f,1.55f,85,310};
}
inline float Finite(float Value,float Fallback=0.f){return std::isfinite(Value)?Value:Fallback;}
inline float Clamp01(float T){return std::clamp(Finite(T),0.f,1.f);}
inline float Smooth(float T){T=Clamp01(T);return T*T*(3.f-2.f*T);}
inline float TrailLength(Profile P,float Distance){return std::clamp(Finite(Distance),0.f,P.TrailLength);}
// Smooth cosmetic join from the hand to the true logical bolt. No simulation input.
constexpr float MaxVisualOffset=70.f;
inline float LaunchOffsetWeight(float Distance){return 1.f-Smooth(Finite(Distance)/105.f);}
inline float SpinDegrees(Profile P,float Distance){return std::fmod(std::clamp(Finite(Distance),0.f,100000.f)*.01f*P.SpinPerMetre,360.f);}
inline int LongestAxis(std::array<float,3> Size){
    return Size[1]>Size[0]&&Size[1]>=Size[2]?1:Size[2]>Size[0]&&Size[2]>Size[1]?2:0;
}
inline std::array<float,3> FitScale(std::array<float,3> Size,int Axis,float Length,float Width){
    Axis=std::clamp(Axis,0,2);
    for(float& V:Size)V=std::max(1.f,Finite(V,1.f));
    const float SafeLength=std::clamp(Finite(Length),0.f,160.f);
    const float SafeWidth=std::clamp(Finite(Width),0.f,100.f);
    const float CrossSize=std::max(Size[(Axis+1)%3],Size[(Axis+2)%3]);
    std::array<float,3> Out{SafeWidth/CrossSize,SafeWidth/CrossSize,SafeWidth/CrossSize};
    Out[Axis]=SafeLength/Size[Axis];return Out;
}
constexpr float ImpactLife(bool Death){return Death?.24f:.14f;}
constexpr float ImpactRadius(int Form,bool Enemy,bool Death){
    return (Form==0?22.f:Form==1?18.f:14.f)*(Enemy?1.f:.65f)*(Death?1.35f:1.f);
}
inline float Envelope(float Progress){const float T=1.f-Clamp01(Progress);return T*T;}
inline float SparkSize(float Progress,bool Death){return (Death?2.5f:1.75f)*Envelope(Progress);}
struct ImpactDimensions {float Length,Width;};
inline ImpactDimensions ImpactShape(int Form,float Radius,float T){
    T=Clamp01(T);const float Width=std::clamp(Finite(Radius),0.f,40.f)*(.38f+1.35f*std::sin(3.14159265f*T))*std::pow(1.f-T,1.08f);
    return {Width*(Form==1?.72f:Form==2?.85f:1.f),Width};
}
inline float CoreFraction(int Form,bool Bow,float Recoil){
    const float Base=Bow?.033f:Form==1?.047f:Form==2?.043f:.063f;
    return Base*(.70f+.75f*Clamp01(Recoil));
}
constexpr int ImpactSlots=8;
constexpr int SparkPools=3;
constexpr int SparksPerPool=16;
constexpr int SparkSlots=SparkPools*SparksPerPool;
}
