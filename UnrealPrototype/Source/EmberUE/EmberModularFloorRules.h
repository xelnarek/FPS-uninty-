#pragma once
#include <cmath>
namespace EmberModularFloor {
enum class Request { Dry, Wet, Modular, Conflict };
constexpr Request Choose(bool Wet,bool Modular) {
    return Wet&&Modular?Request::Conflict:Modular?Request::Modular:Wet?Request::Wet:Request::Dry;
}
inline bool Near(double a,double b,double tolerance){return std::isfinite(a)&&std::abs(a-b)<=tolerance;}
inline bool LocalBounds(double MinX,double MinY,double MinZ,double MaxX,double MaxY,double MaxZ) {
    return Near(MinX,-3600,5)&&Near(MinY,-3600,5)&&Near(MinZ,-14,.3)&&
        Near(MaxX,3600,5)&&Near(MaxY,3600,5)&&Near(MaxZ,0,.2);
}
inline bool WorldBounds(double MinX,double MinY,double MinZ,double MaxX,double MaxY,double MaxZ) {
    // Translation only: the existing floor visual is at world Z=+1cm.
    return LocalBounds(MinX,MinY,MinZ-1,MaxX,MaxY,MaxZ-1);
}
}
