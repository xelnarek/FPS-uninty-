#pragma once
namespace EmberPressure {
    constexpr int Wave(float Seconds){return 1+int(Seconds/25.f);}
    constexpr int HordeCap(float S){return S<15?6:S<45?12:S<90?18:S<150?26:S<240?34:S<420?42:48;}
    constexpr float SpawnInterval(float S){return S<15?2.45f:S<45?1.32f:S<90?.9f:S<150?.72f:S<240?.57f:.46f;}
    // Unity HordePressureRules: rebuild depleted packs one spawn at a time.
    constexpr int Floor(float S){
        return S<12?0:S<30?3:S<60?5:S<100?9:S<150?13:
            int(HordeCap(S)*(S<240?.66f:S<420?.74f:.8f));
    }
    constexpr float Release(float S,int Alive){
        const float Regular=SpawnInterval(S);
        const float CatchUp=S<30?.85f:S<90?.63f:S<150?.52f:.48f;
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
    constexpr int EnemyKind(int Spawn,float S){return S<15?0:S<45?(Spawn%4==0?1:0):S<90?(Spawn%5==0?2:Spawn%3==0?1:0):S>=150&&Spawn%7==6?4:Spawn%7==3?3:Spawn%3;}
    constexpr int BenchmarkCount(int Requested){return Requested==22||Requested==48?Requested:0;}
}
