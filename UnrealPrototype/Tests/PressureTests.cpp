#include "../Source/EmberUE/EmberPressure.h"
#include "../Source/EmberUE/EmberEnemyRules.h"
using namespace EmberPressure;
static_assert(HordeCap(0)==8 && HordeCap(15)==12 && HordeCap(45)==18 && HordeCap(90)==26 && HordeCap(150)==34 && HordeCap(240)==42 && HordeCap(420)==48);
static_assert(BenchmarkCount(22)==22 && BenchmarkCount(48)==48 && BenchmarkCount(99)==0 && BenchmarkCount(0)==0);
constexpr bool Check(int Start, int End){
    for(int Tick=Start;Tick<End;++Tick){
        float T=Tick*.1f;
        if(HordeCap(T)<HordeCap(T-.1f)||SpawnInterval(T)>SpawnInterval(T-.1f)||SpawnInterval(T)<.43f||HordeCap(T)>48)return false;
        for(int I=1;I<=60;++I){
            int Kind=EnemyKind(I,T);if(Kind<0||Kind>=EmberEnemyRules::VariantCount||(T<12&&Kind>1)||(T<30&&Kind>=3)||(T<60&&Kind>=4)||(T<90&&Kind>=5)||(T<210&&Kind>=5)||(T<300&&Kind>=6))return false;
        }
    }
    return true;
}
static_assert(Check(0,1000));static_assert(Check(1000,2000));static_assert(Check(2000,3000));static_assert(Check(3000,4000));static_assert(Check(4000,5000));static_assert(Check(5000,6000));static_assert(Check(6000,7200));
static_assert(EnemyKind(10,209)!=5&&EnemyKind(10,210)==5);
static_assert(EnemyKind(12,299)!=6&&EnemyKind(12,300)==6);
static_assert(Pursuit(0)<Pursuit(90)&&Pursuit(90)<Pursuit(360)&&Pursuit(360)==Pursuit(720));
static_assert(Vitality(0)==1&&Vitality(480)>1.8f&&Vitality(900)==Vitality(480));
static_assert(TellGap(0,false)>TellGap(300,false)&&TellGap(300,false)>.1f);
static_assert(Release(5,0)>1.5f&&Release(400,0)<.5f);
static_assert(EliteSpawn(10,24.f)&&!EliteSpawn(9,24.f));
