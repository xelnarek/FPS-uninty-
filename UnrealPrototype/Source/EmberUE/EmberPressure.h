#pragma once
#include <cmath>
namespace EmberPressure {
    constexpr int Wave(float Seconds){return 1+int(Seconds/25.f);}
    // Readable opening, then mixed opposition well before the first minute.
    // The existing 48 actor ceiling, late schedule and one-release cadence remain.
    constexpr int HordeCap(float S){return S<6?4:S<15?7:S<30?12:S<45?16:S<60?20:S<90?22:S<150?26:S<240?34:S<420?42:48;}
    constexpr float SpawnInterval(float S){return S<6?1.6f:S<15?1.42f:S<30?1.12f:S<45?.98f:S<60?.87f:S<90?.83f:S<150?.72f:S<240?.57f:.46f;}
    // Catch-up is still one actor at a time; no burst debt after a hitch.
    constexpr int Floor(float S){
        return S<8?0:S<18?3:S<30?5:S<45?7:S<60?9:S<100?11:S<150?13:
            int(HordeCap(S)*(S<240?.66f:S<420?.74f:.8f));
    }
    constexpr float Release(float S,int Alive){
        const float Regular=SpawnInterval(S);
        const float CatchUp=S<18?1.1f:S<45?.82f:S<90?.68f:S<150?.52f:.48f;
        return Alive<Floor(S)&&CatchUp<Regular?CatchUp:Regular;
    }
    constexpr float Ramp(float Age,float Start,float Duration){
        return Age<=Start?0.f:Age>=Start+Duration?1.f:(Age-Start)/Duration;
    }
    constexpr float Pursuit(float Age){
        return 1.03f+.32f*Ramp(Age,0,65)+.55f*Ramp(Age,90,270);
    }
    constexpr float Vitality(float Age){
        return 1.f+.35f*Ramp(Age,60,150)+.55f*Ramp(Age,210,270);
    }
    constexpr float TellGap(float Age,bool Ranged){
        // No acceleration of shared attack reservations or warning time.
        return Ranged?1.35f-.92f*Ramp(Age,45,210):.60f-.47f*Ramp(Age,15,225);
    }
    struct Director{
        float NextClose=0,NextFar=0;
        bool Reserve(float Age,bool Ranged){
            float& Next=Ranged?NextFar:NextClose;
            if(Age<Next)return false;
            Next=Age+TellGap(Age,Ranged);return true;
        }
    };
    constexpr int EnemyKind(int Spawn,float S){
        if(Spawn<1)return 0;
        // The first four successfully spawned actors are guaranteed distinct
        // melee, committed rush, and locked-area caster patterns.
        constexpr int Opening[]={0,1,0,2};
        if(Spawn<=4)return Opening[Spawn-1];
        constexpr int Warmup[]={0,1,0,2,1,0};
        constexpr int Mixed[]={0,1,2,3,1,0,2,3};
        constexpr int Hazard[]={0,4,2,4,0,3,1,2,1};
        constexpr int Heavy[]={0,1,2,5,4,3,1,0,2,4};
        constexpr int Full[]={0,1,2,4,0,5,6,3,1,2,4};
        const int I=Spawn-1;
        return S<15?Warmup[I%6]:S<25?Mixed[I%8]:S<42?Hazard[I%9]:
               S<45?Heavy[I%10]:Full[I%11];
    }
    // Approach prediction is capped and never changes committed strike paths.
    constexpr float LeadSeconds(int Kind,float Age){
        const float Max=Kind==1?.46f:Kind==4?.39f:Kind==2||Kind==6?.09f:Kind==3||Kind==5?.12f:.18f;
        return Max*Ramp(Age,Kind==1?0.f:3.f,Kind==1?18.f:27.f);
    }
    constexpr float FlankFactor(int Kind,float Age,float Distance,float Trigger){
        const float Max=Kind==4?.70f:Kind==1?.48f:Kind==0?.33f:Kind==2||Kind==6?.18f:.12f;
        return Max*Ramp(Distance,Trigger,530.f)*Ramp(Age,2,18);
    }
    constexpr float RangedRetreat(int Kind){return Kind==2?450.f:Kind==6?560.f:0.f;}
    // Ordinary early encounters anchor around the player, never within 12m
    // or beyond the interior 31m spawn boundary. Late ordinary spawns keep
    // the established 29m arena ring. Ritual gates use their original path.
    constexpr int SpawnAttempts=12;
    constexpr float SpawnMinDistance=1200.f, SpawnBoundary=3100.f, LegacyRing=2900.f;
    constexpr float EarlySpawnDistance(int Kind){
        return Kind==1?1550.f:Kind==2?1470.f:Kind==3?1500.f:Kind==4?1600.f:
               Kind==5?1450.f:Kind==6?1750.f:1450.f;
    }
    struct Anchor {float X=0,Y=0;bool Valid=false;};
    inline Anchor SpawnCandidate(float Age,int Spawn,int Kind,int Try,float PlayerX,float PlayerY,float FacingDegrees){
        if(!std::isfinite(Age)||Age<0||Spawn<1||Kind<0||Kind>6||Try<0||Try>=SpawnAttempts||
            !std::isfinite(PlayerX)||!std::isfinite(PlayerY)||!std::isfinite(FacingDegrees))return {};
        const bool Early=Age<90.f;
        constexpr float OpeningOffset[]={20.f,-65.f,95.f,-30.f};
        const float Offset=Spawn<=4?OpeningOffset[Spawn-1]:
            std::fmod(float(Spawn-1)*137.f+std::fmod(Age,360.f)*7.f,360.f);
        const float Angle=(Early?std::fmod(FacingDegrees,360.f)+Offset:
            std::fmod(float(Spawn-1)*137.f,360.f))+float(Try)*137.f;
        const float A=Angle*.017453292519943295f;
        const float R=Early?EarlySpawnDistance(Kind):LegacyRing;
        const float X=(Early?PlayerX:0.f)+std::cos(A)*R,Y=(Early?PlayerY:0.f)+std::sin(A)*R;
        const float Dx=X-PlayerX,Dy=Y-PlayerY;
        return {X,Y,X*X+Y*Y<=SpawnBoundary*SpawnBoundary&&Dx*Dx+Dy*Dy>=SpawnMinDistance*SpawnMinDistance};
    }
    constexpr int BenchmarkCount(int Requested){return Requested==22||Requested==48?Requested:0;}
}
