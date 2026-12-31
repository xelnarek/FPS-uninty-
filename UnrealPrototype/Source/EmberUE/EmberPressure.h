#pragma once
namespace EmberPressure {
    constexpr int Wave(float Seconds){return 1+int(Seconds/25.f);}
    constexpr int HordeCap(float S){return S<15?8:S<45?12:S<90?18:S<150?26:S<240?34:S<420?42:48;}
    constexpr float SpawnInterval(float S){return S<15?1.65f:S<45?1.18f:S<90?.82f:S<150?.68f:S<240?.54f:.43f;}
    // Rebuild depleted packs one spawn at a time; introduce mixed enemy roles earlier.
    constexpr int Floor(float S){
        return S<10?0:S<24?3:S<50?6:S<90?9:S<150?13:
            int(HordeCap(S)*(S<240?.66f:S<420?.74f:.8f));
    }
    constexpr float Release(float S,int Alive){
        const float Regular=SpawnInterval(S);
        const float CatchUp=S<24?.95f:S<90?.72f:S<150?.58f:.45f;
        return Alive<Floor(S)&&CatchUp<Regular?CatchUp:Regular;
    }
    constexpr float Ramp(float Age,float Start,float Duration){
        return Age<=Start?0.f:Age>=Start+Duration?1.f:(Age-Start)/Duration;
    }
    constexpr float Pursuit(float Age){
        return .95f+.40f*Ramp(Age,10,80)+.55f*Ramp(Age,90,270);
    }
    constexpr float Vitality(float Age){
        return 1.f+.35f*Ramp(Age,60,150)+.55f*Ramp(Age,210,270);
    }
    constexpr float TellGap(float Age,bool Ranged){
        return Ranged?1.25f-.48f*Ramp(Age,35,210):.58f-.28f*Ramp(Age,15,225);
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
        if(S<12)return Spawn%4==3?1:0;
        if(S<30)return Spawn%7==6?2:Spawn%3==1?1:0;
        if(S<60)return Spawn%9==8?3:Spawn%5==4?2:Spawn%3==1?1:0;
        if(S<90)return Spawn%10==9?4:Spawn%7==6?3:Spawn%5==4?2:Spawn%3==1?1:0;
        if(S>=300&&Spawn%13==12)return 6;
        if(S>=210&&Spawn%11==10)return 5;
        if(S>=150&&Spawn%7==6)return 4;
        if(Spawn%9==8)return 3;
        return Spawn%5==4?2:Spawn%3==1?1:0;
    }
    constexpr bool EliteSpawn(int Spawn,float S){
        return S>=24.f&&(Spawn%11==10||(S>=180.f&&Spawn%8==7));
    }
    constexpr int BenchmarkCount(int Requested){return Requested==22||Requested==48?Requested:0;}
}
