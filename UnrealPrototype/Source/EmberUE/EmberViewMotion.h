#pragma once
#include <algorithm>
#include <cmath>
namespace EmberViewMotion {
constexpr float Pi=3.14159265358979323846f;
inline float Unit(float X){return std::clamp(X,-1.f,1.f);}
inline float DtClamp(float Dt){return std::isfinite(Dt)?std::clamp(Dt,0.f,.10f):0.f;}
struct Spring {
    float Pos=0,Vel=0;
    void Impulse(float V){Vel=std::clamp(Vel+V,-120.f,120.f);}
    void Step(float Target,float Dt,float W){
        const float T=DtClamp(Dt),X=Pos-Target,B=Vel+W*X,E=std::exp(-W*T);
        Pos=Target+(X+B*T)*E;
        Vel=(Vel-W*B*T)*E;
    }
};
struct FitPose {float Distance,Right,Down,Radius;};
inline FitPose Fit(float Fov,float Aspect,float Recoil,float Right,float Down){
    const float H=std::tan(std::clamp(Fov,60.f,125.f)*Pi/360.f);
    const float V=H/std::clamp(Aspect,1.1f,4.f);
    const float X=84.f-5.f*std::clamp(Recoil,0.f,1.f);
    const float M=.16f*std::min(H,V);
    return {X,X*H*std::clamp(Right,.53f,.65f),X*V*std::clamp(Down,.48f,.61f),X*M/(1.f+M)};
}
struct Motion {
    Spring Recoil,Land,Switch,Side,Pitch,Yaw,Roll,Lift,Speed;
    float Phase=0;bool WasGrounded=false,Started=false;
    void Reset(){*this=Motion{};}
    void Cast(float Power){Recoil.Impulse(30.f+25.f*std::clamp(Power,0.f,1.8f));}
    void Swap(){Switch.Impulse(24.f);}
    void Update(float Move,float Lateral,float Vertical,float LookX,float LookY,bool Grounded,bool Dash,float Dt){
        Dt=DtClamp(Dt);if(Dt<=0)return;
        if(Started&&Grounded&&!WasGrounded)Land.Impulse(24.f);
        Started=true;WasGrounded=Grounded;
        Move=std::clamp(Move,0.f,1.f);
        Phase=std::fmod(Phase+Dt*(1.9f+6.6f*Move),2.f*Pi);
        Recoil.Step(0,Dt,18); Land.Step(0,Dt,13); Switch.Step(0,Dt,14);
        Speed.Step(Grounded?Move:0,Dt,11);
        Side.Step(Unit(Lateral)*.65f-Unit(LookX)*.35f,Dt,11);
        Pitch.Step(Unit(LookY)*.45f-Unit(Vertical)*.35f,Dt,11);
        Yaw.Step(-Unit(LookX)*.65f,Dt,12);
        Roll.Step(Unit(Lateral)*.40f+(Dash?.42f:0),Dt,12);
        Lift.Step(-Unit(Vertical)*.45f+(Dash?.32f:0),Dt,12);
    }
};
inline float Smooth(float T){T=std::clamp(T,0.f,1.f);return T*T*(3.f-2.f*T);}
}
