#pragma once
#include <cmath>
#include <cstdint>

// Presentation-only, engine-independent clock and private PRNG. Nothing in
// this namespace reads or writes gameplay RNG, records, health, or movement.
namespace EmberWeather
{
enum class Kind { Clear, AshBlizzard, BloodRain, ColdFog };
enum class Phase { Calm, Forecast, Active };
inline constexpr float ForecastSeconds=3.f, MaxEpisode=14.f, FadeSeconds=2.f;
inline constexpr int ParticleBudget=64;
constexpr float Clamp01(float x){return x<0.f?0.f:x>1.f?1.f:x;}
constexpr float Smooth(float x){const float t=Clamp01(x);return t*t*(3.f-2.f*t);}
// Avalanche: two neighboring run serials do not share nearby random states.
constexpr std::uint32_t RunSeed(std::uint32_t session,std::uint32_t run){
    std::uint32_t x=session^(run*0x9e3779b9u);x^=x>>16;x*=0x7feb352du;x^=x>>15;x*=0x846ca68bu;x^=x>>16;
    return x?x:0xa341316cu;
}
struct Snapshot { Phase Stage=Phase::Calm; Kind Effect=Kind::Clear; float Remaining=0.f,Strength=0.f; bool Enabled=false; };
class State
{
    std::uint32_t Random=1;
    Phase Stage=Phase::Calm;
    Kind Event=Kind::Clear, Last=Kind::Clear;
    float Remaining=0.f,Duration=0.f;
    bool Enabled=false;
    std::uint32_t Next(){Random^=Random<<13;Random^=Random>>17;Random^=Random<<5;return Random;}
    float Unit(){return float(Next()>>8)*(1.f/16777216.f);}
    float Range(float lo,float hi){return lo+(hi-lo)*Unit();}
    Kind Choose(){
        int n=int(Next()%3u)+1;
        if(Last!=Kind::Clear){n=int(Next()%2u)+1;if(n>=static_cast<int>(Last))++n;}
        return static_cast<Kind>(n);
    }
    void Change(){
        switch(Stage){
        case Phase::Calm:Event=Choose();Stage=Phase::Forecast;Remaining=Duration=ForecastSeconds;break;
        case Phase::Forecast:Stage=Phase::Active;Remaining=Duration=Range(10.f,MaxEpisode);break;
        case Phase::Active:Last=Event;Event=Kind::Clear;Stage=Phase::Calm;Remaining=Duration=Range(18.f,30.f);break;
        }
    }
public:
    void Reset(std::uint32_t seed){Random=seed?seed:0xa341316cu;Stage=Phase::Calm;Event=Last=Kind::Clear;Enabled=true;Remaining=Duration=Range(16.f,29.f);}
    void Disable(){Stage=Phase::Calm;Event=Last=Kind::Clear;Remaining=Duration=0;Enabled=false;}
    void Advance(float dt,bool running){
        if(!Enabled||!running||!std::isfinite(dt)||dt<=0)return;
        if(dt>.25f)dt=.25f; // never skip an entire forecast during a long hitch
        while(dt>=Remaining){dt-=Remaining;Change();}
        Remaining-=dt;
    }
    Snapshot View()const{
        float strength=0;
        if(Stage==Phase::Active){const float a=Smooth((Duration-Remaining)/FadeSeconds),b=Smooth(Remaining/FadeSeconds);strength=a<b?a:b;}
        return {Stage,Event,Remaining,strength,Enabled};
    }
};
struct VisualSample { float FogScale=1.f,FloorFogScale=1.f; int Particles=0; };
constexpr VisualSample Visual(Snapshot s){
    if(s.Stage!=Phase::Active)return {};
    const float t=Clamp01(s.Strength);
    // Never reduce the baseline fog start distance or increase max opacity.
    switch(s.Effect){
    case Kind::AshBlizzard:return {1.f+.08f*t,1.f+.14f*t,ParticleBudget};
    case Kind::BloodRain:return {1.f+.04f*t,1.f+.07f*t,48};
    case Kind::ColdFog:return {1.f+.16f*t,1.f+.32f*t,0};
    default:return {};
    }
}
inline float ViewSafeScale(float distance){return std::isfinite(distance)?Smooth((distance-250.f)/450.f):0.f;}
static_assert(ParticleBudget==64);
}
