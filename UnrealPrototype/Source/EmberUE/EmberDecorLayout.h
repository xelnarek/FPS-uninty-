#pragma once
#include <array>
#include <cmath>

namespace EmberDecor
{
    // Match Tools/abyss-architecture.mjs arc path: 41 m radius,
    // straight chord and peaked 8.85..17.75 m curve. Mount is embedded
    // 22 cm into the real arch cross section; mesh pivots are at hung top.
    struct Mount { int Arch; double Along; double Scale; bool Censer; };
    inline constexpr std::array<Mount,9> Mounts{{
        {0,.5,1.05,true},{3,.5,.96,true},{7,.5,1.10,true},{10,.5,1.0,true},
        {1,.13,1.04,false},{2,.86,.92,false},{5,.18,1.13,false},{8,.83,1.02,false},{11,.11,.93,false}
    }};
    struct Pose { double X,Y,Z,Yaw; };
    inline Pose Anchor(const Mount& m)
    {
        constexpr double Pi=3.14159265358979323846;
        const double a=m.Arch*2*Pi/12,b=a+2*Pi/12;
        const double x=4100*((1-m.Along)*std::cos(a)+m.Along*std::cos(b));
        const double y=4100*((1-m.Along)*std::sin(a)+m.Along*std::sin(b));
        const double z=885+890*std::sqrt(1-std::abs(2*m.Along-1))-22;
        // glTF horizontal X becomes UE lateral axis: face toward/beyond center,
        // lateral width aligned with arch chord. Cloth has both physical faces.
        return {x,y,z,(a+b)*90/Pi};
    }
}
