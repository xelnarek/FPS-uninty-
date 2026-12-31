#include "../Source/EmberUE/EmberPressure.h"
#include "../Source/EmberUE/EmberEnemyRules.h"
#include "../Source/EmberUE/EmberEclipseRules.h"
#include <algorithm>
#include <array>
#include <cassert>
#include <cmath>
#include <cstdio>
#include <limits>
#include <vector>
using namespace EmberPressure;
static_assert(HordeCap(0)==4 && HordeCap(6)==7 && HordeCap(15)==12 && HordeCap(30)==16 && HordeCap(45)==20 && HordeCap(60)==22 && HordeCap(90)==26 && HordeCap(150)==34 && HordeCap(240)==42 && HordeCap(420)==48);
static_assert(BenchmarkCount(22)==22 && BenchmarkCount(48)==48 && BenchmarkCount(99)==0 && BenchmarkCount(0)==0);
static_assert(EnemyKind(1,1)==0&&EnemyKind(2,2.6f)==1&&EnemyKind(3,4.2f)==0&&EnemyKind(4,5.8f)==2);
static_assert(Pursuit(0)<Pursuit(90)&&Pursuit(90)<Pursuit(360)&&Pursuit(360)==Pursuit(720));
static_assert(Vitality(0)==1&&Vitality(60)==1&&Vitality(480)>1.8f&&Vitality(900)==Vitality(480));
static_assert(TellGap(0,false)>TellGap(300,false)&&TellGap(300,false)>.1f);
static_assert(Release(5,0)==1.6f&&Release(400,0)<.5f);
static_assert(LeadSeconds(1,15)>LeadSeconds(0,15)&&LeadSeconds(1,15)<=.46f);
static_assert(FlankFactor(4,20,900,175)>FlankFactor(0,20,900,165));
static_assert(RangedRetreat(0)==0&&RangedRetreat(2)==450&&RangedRetreat(6)==560);

namespace Previous {
constexpr int Cap(float S){return S<15?6:S<45?12:S<90?18:S<150?26:S<240?34:S<420?42:48;}
constexpr float Interval(float S){return S<15?2.45f:S<45?1.32f:S<90?.9f:S<150?.72f:S<240?.57f:.46f;}
constexpr int PopFloor(float S){return S<12?0:S<30?3:S<60?5:S<100?9:S<150?13:int(Cap(S)*(S<240?.66f:S<420?.74f:.8f));}
constexpr float Release(float S,int Alive){const float r=Interval(S),catchup=S<30?.85f:S<90?.63f:S<150?.52f:.48f;return Alive<PopFloor(S)&&catchup<r?catchup:r;}
constexpr float Speed(float Age){return .95f+.40f*Ramp(Age,10,80)+.55f*Ramp(Age,90,270);}
constexpr int Kind(int Spawn,float S){
    if(S<15)return 0;
    if(S<45)return Spawn%4==0?1:0;
    if(S<90)return Spawn%5==0?2:Spawn%3==0?1:0;
    if(S>=300&&Spawn%13==12)return 6;
    if(S>=210&&Spawn%11==10)return 5;
    if(S>=150&&Spawn%7==6)return 4;
    return Spawn%7==3?3:Spawn%3;
}
}
struct Sample {
    std::array<float,7> first;
    std::array<int,3> counts{},diversity{};
    int alive=0,spawned=0,kills=0,maxAlive=0;
    float firstContact=10000,first24=10000;
    Sample(){first.fill(10000);}
};
float Contact(float time,int type,float distance,bool old){
    auto Spec=EmberEnemyRules::Get(type);
    return time+std::max(0.f,distance-Spec.Trigger)/(Spec.Speed*(old?Previous::Speed(time):Pursuit(time)))+Spec.Windup;
}
Sample Encounter(bool old,bool kills,bool ritualMode,float killInterval=3.f){
    Sample R; std::vector<float> arrivals;
    float next=1.f,killNext=8.f;unsigned serial=0;
    EmberEclipse::Ritual ritual(123);
    // 20Hz source scheduling model. No real gameplay damage or kill claims.
    // Stationary-target contact estimate is conservative for ranged weapon hits.
    for(int tick=1;tick<=3000;++tick){
        const float T=tick*.05f;
        if(ritualMode){
            ritual.Tick(.05,true);
            if(ritual.State()!=EmberEclipse::Phase::Active)break;
        }
        if(kills&&T+1e-4f>=killNext){
            const auto I=std::min_element(arrivals.begin(),arrivals.end());
            if(I!=arrivals.end()&&*I<=T){
                arrivals.erase(I);--R.alive;++R.kills;if(R.kills==24)R.first24=T;
                if(ritualMode)assert(ritual.Report(1,++serial,EmberEclipse::Event::Kill));
            }
            killNext=T+killInterval;
        }
        if(T+1e-4f>=next){
            const int cap=old?Previous::Cap(T):HordeCap(T);
            if(R.alive<cap){
                ++R.spawned;++R.alive;
                const int k=old?Previous::Kind(R.spawned,T):EnemyKind(R.spawned,T);
                R.first[k]=std::min(R.first[k],T);
                const float arrival=Contact(T,k,old||T>=90.f?LegacyRing:EarlySpawnDistance(k),old);
                R.firstContact=std::min(R.firstContact,arrival);arrivals.push_back(arrival);
            }
            next=T+(old?Previous::Release(T,R.alive):Release(T,R.alive));
            assert(next>T); // no catch-up burst, regardless of zero kills
            assert(R.alive<=cap);
        }
        R.maxAlive=std::max(R.maxAlive,R.alive);
        for(int i=0;i<3;++i)if(tick==(i==0?400:i==1?600:1200)){
            R.counts[i]=R.spawned;
            R.diversity[i]=int(std::count_if(R.first.begin(),R.first.end(),[T](float f){return f<=T;}));
        }
    }
    if(ritualMode){
        const auto goal=EmberEclipse::Goal(1);
        assert(goal.Seconds==150&&goal.Kills==24&&goal.GateKind==EmberEclipse::Gate::None);
        assert(ritual.StageKills()>=goal.Kills&&R.kills>=goal.Kills);
        assert(ritual.State()==EmberEclipse::Phase::Urn); // stage1 remains guarded by real kill events and time
        assert(!ritual.NeedsGate());
    }
    return R;
}
int main(){
    for(int Tick=0;Tick<7200;++Tick){
        const float T=Tick*.1f;
        assert(HordeCap(T)>=HordeCap(T-.1f)&&HordeCap(T)<=48);
        assert(SpawnInterval(T)<=SpawnInterval(T-.1f)&&SpawnInterval(T)>=.46f);
        assert(Floor(T)>=0&&Floor(T)<=HordeCap(T));
        for(int Alive=0;Alive<=48;++Alive)assert(Release(T,Alive)>=.46f&&Release(T,Alive)<=SpawnInterval(T));
        for(int I=1;I<=60;++I){
            int k=EnemyKind(I,T);assert(k>=0&&k<EmberEnemyRules::VariantCount);
            assert(!(T<15&&k>2)&&!(T<25&&k>3)&&!(T<42&&k>4)&&!(T<45&&k>5));
        }
    }
    const auto old=Encounter(true,false,false),now=Encounter(false,false,false);
    const auto oldSkill=Encounter(true,true,true),newSkill=Encounter(false,true,true);
    const auto oldSlow=Encounter(true,true,true,5.f),newSlow=Encounter(false,true,true,5.f);
    std::printf("schedule old/new counts %d/%d %d/%d %d/%d; first kinds %.2f %.2f %.2f %.2f %.2f %.2f %.2f\n",old.counts[0],now.counts[0],old.counts[1],now.counts[1],old.counts[2],now.counts[2],now.first[0],now.first[1],now.first[2],now.first[3],now.first[4],now.first[5],now.first[6]); std::fflush(stdout);
    assert(now.first[0]==1.f&&now.first[1]<3.f&&now.first[2]<6.f);
    assert(now.first[3]<20.f&&now.first[4]<35.f&&now.first[5]<50.f&&now.first[6]<50.f);
    assert(now.diversity[0]>=4&&now.diversity[1]>=4&&now.diversity[2]==7);
    assert(now.firstContact<10.f&&old.firstContact>16.f);
    assert(Contact(now.first[1],1,EarlySpawnDistance(1),false)<10.f);
    assert(Contact(now.first[2],2,EarlySpawnDistance(2),false)<12.f);
    assert(now.counts[0]>=old.counts[0]&&now.counts[1]>=old.counts[1]&&now.counts[2]>old.counts[2]);
    assert(newSkill.kills>=24&&newSkill.kills>=oldSkill.kills);
    assert(newSlow.kills>=24&&newSlow.first24<=oldSlow.first24);
    assert(newSkill.maxAlive<=26); // cap through first ritual stage
    int tested=0;
    for(float age:{0.f,20.f,45.f,89.f,90.f,720.f})for(int kind=0;kind<7;++kind)
        for(int radius=0;radius<=3490;radius+=349)for(int a=0;a<360;a+=30)
            for(int facing=0;facing<360;facing+=60)for(int seq:{1,2,3,4,10,31}){
                const float rad=a*.01745329252f,px=radius*std::cos(rad),py=radius*std::sin(rad);
                bool valid=false;
                for(int attempt=0;attempt<SpawnAttempts;++attempt){
                    auto point=SpawnCandidate(age,seq,kind,attempt,px,py,float(facing));
                    if(!point.Valid)continue;
                    valid=true;
                    assert(std::hypot(point.X,point.Y)<=SpawnBoundary+.01f);
                    assert(std::hypot(point.X-px,point.Y-py)>=SpawnMinDistance-.01f);
                    if(age<90)assert(std::abs(std::hypot(point.X-px,point.Y-py)-EarlySpawnDistance(kind))<.02f);
                }
                assert(valid);++tested;
            }
    auto first=SpawnCandidate(1,1,0,0,0,0,0);
    assert(first.Valid&&first.X>1300&&first.Y>0);
    assert(!SpawnCandidate(-1,1,0,0,0,0,0).Valid);
    assert(!SpawnCandidate(1,1,0,SpawnAttempts,0,0,0).Valid);
    assert(!SpawnCandidate(1,1,0,0,std::numeric_limits<float>::quiet_NaN(),0,0).Valid);
    assert(EmberEnemyRules::Get(1).Windup>=.4f&&EmberEnemyRules::Get(2).Windup>=1.f);
    std::printf("EMBER EARLY PRESSURE PASS: old/new no-kill 20s=%d/%d 30s=%d/%d 60s=%d/%d; diversity=%d/%d,%d/%d,%d/%d; stationary first possible contact old/new %.2f/%.2fs; ritual 150s model old/new kills=%d/%d; %d anchor cases\n",
        old.counts[0],now.counts[0],old.counts[1],now.counts[1],old.counts[2],now.counts[2],
        old.diversity[0],now.diversity[0],old.diversity[1],now.diversity[1],old.diversity[2],now.diversity[2],
        old.firstContact,now.firstContact,oldSkill.kills,newSkill.kills,tested);
    std::printf("EMBER RITUAL AVAILABILITY: first24 at 3s-service old/new %.2f/%.2fs; 5s-service %.2f/%.2fs, slower kills %d/%d\n",oldSkill.first24,newSkill.first24,oldSlow.first24,newSlow.first24,oldSlow.kills,newSlow.kills);
    std::printf("EMBER EARLY FIRST ENEMY TIMES Knight=%.2f Maw=%.2f Oracle=%.2f Bell=%.2f Shatter=%.2f Golem=%.2f Wisp=%.2f\n",now.first[0],now.first[1],now.first[2],now.first[3],now.first[4],now.first[5],now.first[6]);
}
