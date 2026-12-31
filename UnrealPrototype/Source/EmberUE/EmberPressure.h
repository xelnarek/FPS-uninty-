#pragma once
namespace EmberPressure {
    constexpr int Wave(float Seconds){return 1+int(Seconds/25.f);}
    constexpr int HordeCap(float S){return S<15?6:S<45?12:S<90?18:S<150?26:S<240?34:S<420?42:48;}
    constexpr float SpawnInterval(float S){return S<15?1.6f:S<45?1.15f:S<90?.9f:S<150?.72f:S<240?.57f:.46f;}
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
    constexpr int EnemyKind(int Spawn,float S){return S<15?0:S<45?(Spawn%4==0?1:0):S<90?(Spawn%5==0?2:Spawn%3==0?1:0):S>=150&&Spawn%7==6?4:Spawn%7==3?3:Spawn%3;}
    constexpr int BenchmarkCount(int Requested){return Requested==22||Requested==48?Requested:0;}
}
