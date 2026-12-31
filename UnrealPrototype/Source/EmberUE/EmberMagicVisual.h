#pragma once
#include <algorithm>
#include <cmath>
namespace EmberMagicVisual {
struct Profile { float HeadLength,HeadWidth,TrailLength,TrailWidth,CorePower,CoronaPower; };
constexpr Profile Style(int Form){
    return Form==1?Profile{42,6,142,3.8f,5.5f,2.1f}:Form==2?Profile{18,7,48,3.5f,4.7f,1.8f}:Profile{27,13,72,8,5.2f,2.6f};
}
inline float TrailLength(Profile P,float Distance){return std::clamp(Distance,0.f,P.TrailLength);}
constexpr float ImpactLife(bool Death){return Death?.28f:.16f;}
constexpr float ImpactRadius(int Form,bool Enemy,bool Death){
    return (Form==0?34.f:Form==1?25.f:17.f)*(Enemy?1.f:.65f)*(Death?1.5f:1.f);
}
inline float Envelope(float Progress){const float T=1.f-std::clamp(Progress,0.f,1.f);return T*T;}
inline float SparkSize(float Progress,bool Death){return (Death?4.8f:3.f)*Envelope(Progress);}
constexpr int ImpactSlots=8;
}
