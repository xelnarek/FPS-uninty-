#pragma once
#include <array>
#include <cmath>
#include <cstdint>
#include <optional>

namespace EmberEclipse
{
// Independent campaign foundation; no calls into legacy Trial, Flow, saves or RNG.
inline constexpr int StageCount=5,MaxLevel=10000;
inline constexpr std::int64_t MaxCount=1000000;
enum class Gate { None,Miniboss,Boss };
enum class Phase { Active,AwaitGate,Urn,Cleared,Endless,Failed };
enum class Event { Kill,Seal,Miniboss,Boss };
enum class Risk { BloodDebt,AshHaste,HollowWard,GraveSight,SilentBell,ColdEmber,Count };
enum class PactKind { None,Blood,Cinder,Hunt };
constexpr PactKind Kind(Risk R){
    switch(R){
        case Risk::BloodDebt:case Risk::GraveSight:return PactKind::Blood;
        case Risk::AshHaste:case Risk::ColdEmber:return PactKind::Cinder;
        case Risk::HollowWard:case Risk::SilentBell:return PactKind::Hunt;
        default:return PactKind::None;
    }
}
struct StageGoal{int Seconds,Kills,Seals;Gate GateKind;};
// Minimum active-play gates sum to 960 s (16 min). Gate fights and player
// deliberation may extend the run; no auto-completion or forced timeouts.
inline constexpr std::array<StageGoal,StageCount> Goals{{
    {150,24,0,Gate::None}, {180,32,3,Gate::None}, {180,40,0,Gate::Miniboss},
    {210,40,4,Gate::None}, {240,55,2,Gate::Boss}
}};
inline constexpr int TargetSeconds=150+180+180+210+240;
constexpr StageGoal Goal(int stage){return stage>=1&&stage<=StageCount?Goals[stage-1]:StageGoal{0,0,0,Gate::None};}
static_assert(TargetSeconds>=15*60&&TargetSeconds<=20*60);
// Formula takes completed ritual stage count (0..5). Kills/seals/bosses are
// authoritative nonnegative counters, not untrusted profile or UI values.
// This helper computes only; the eventual reward bank must choose and persist
// one final result transaction. No award at all is made in this module.
inline std::optional<std::int64_t> AshAward(std::int64_t kills,std::int64_t seals,int completed,std::int64_t bosses){
    if(kills<0||kills>MaxCount||seals<0||seals>MaxCount||bosses<0||bosses>MaxCount||completed<0||completed>StageCount)return std::nullopt;
    return kills+12*seals+15*std::int64_t(completed)*completed+60*bosses;
}
inline std::optional<std::int64_t> PDThreshold(int level){
    if(level<1||level>MaxLevel)return std::nullopt;
    const std::int64_t n=level-1;return 120+90*n+18*n*n;
}
constexpr std::uint32_t Mix(std::uint32_t x){x^=x>>16;x*=0x7feb352du;x^=x>>15;x*=0x846ca68bu;x^=x>>16;return x;}
using RiskOffer=std::array<Risk,3>;
constexpr RiskOffer Risks(std::uint32_t seed,int stage){
    // One variant of each tactical family, then shuffle the three positions.
    std::uint32_t state=Mix(seed^(0x9e3779b9u*std::uint32_t(stage)));
    RiskOffer pool{{(state&1u)?Risk::BloodDebt:Risk::GraveSight,
                    (state&2u)?Risk::AshHaste:Risk::ColdEmber,
                    (state&4u)?Risk::HollowWard:Risk::SilentBell}};
    RiskOffer result{};
    for(int i=0;i<3;++i){state=Mix(state+0x9e3779b9u);const int pick=i+int(state%std::uint32_t(pool.size()-i));result[i]=pool[pick];pool[pick]=pool[i];}
    return result;
}
class Ritual
{
    std::uint32_t Seed=0;std::uint64_t LastEvent=0;
    int Current=1,Done=0,Kills=0,Seals=0;
    std::int64_t TotalKills=0,TotalSeals=0,TotalBosses=0;
    double Seconds=0; Phase Status=Phase::Active;bool Spawned=false;
    std::array<Risk,StageCount> Selections{{Risk::Count,Risk::Count,Risk::Count,Risk::Count,Risk::Count}};
    void Complete(){Done=Current;Status=Phase::Urn;}
    void Evaluate(){
        if(Status!=Phase::Active)return;
        const auto g=Goal(Current);
        if(Seconds+1e-6<g.Seconds||Kills<g.Kills||Seals<g.Seals)return;
        if(g.GateKind==Gate::None)Complete();else Status=Phase::AwaitGate;
    }
public:
    explicit Ritual(std::uint32_t seed=0):Seed(seed){}
    int Stage()const{return Current;} int Completed()const{return Done;}
    Phase State()const{return Status;} double Elapsed()const{return Seconds;}
    int StageKills()const{return Kills;} int StageSeals()const{return Seals;}
    std::int64_t Killed()const{return TotalKills;} std::int64_t Sealed()const{return TotalSeals;} std::int64_t Bosses()const{return TotalBosses;}
    // Real active simulation time only. Discard excess hitch time, pause, draft,
    // menus, urns and terminal states. No state transition on invalid tick.
    void Tick(double dt,bool canSimulate){
        if(!canSimulate||!std::isfinite(dt)||dt<=0||(Status!=Phase::Active&&Status!=Phase::AwaitGate))return;
        Seconds+=dt>.1?.1:dt;if(Seconds>3600.)Seconds=3600.;Evaluate();
    }
    bool NeedsGate()const{return Status==Phase::AwaitGate&&!Spawned;}
    // Called ONLY after actual runtime actor creation succeeds. Failed spawn
    // leaves NeedsGate() true so no stage deadlock on transient allocation error.
    bool GateSpawned(int stage,Gate gate){if(!NeedsGate()||stage!=Current||gate==Gate::None||gate!=Goal(Current).GateKind)return false;Spawned=true;return true;}
    // Serial is assigned by the authoritative runtime event queue; stale-stage,
    // reordered, zero or repeated events are refused. No replay/UI event should
    // call this. Actor-specific dedup belongs to the runtime producer.
    bool Report(int stage,std::uint64_t serial,Event event){
        if(stage!=Current||serial<=LastEvent||(Status!=Phase::Active&&Status!=Phase::AwaitGate))return false;
        if(event==Event::Kill){if(TotalKills>=MaxCount)return false;++TotalKills;++Kills;}
        else if(event==Event::Seal){if(TotalSeals>=MaxCount)return false;++TotalSeals;++Seals;}
        else if(event==Event::Miniboss||event==Event::Boss){
            const Gate gate=event==Event::Miniboss?Gate::Miniboss:Gate::Boss;
            if(Status!=Phase::AwaitGate||!Spawned||Goal(Current).GateKind!=gate)return false;
            ++TotalBosses;LastEvent=serial;Complete();return true;
        }else return false;
        LastEvent=serial;Evaluate();return true;
    }
    RiskOffer Offer()const{return Status==Phase::Urn?Risks(Seed,Current):RiskOffer{{Risk::Count,Risk::Count,Risk::Count}};}
    Risk Selected(int stage)const{return stage>=1&&stage<=StageCount?Selections[stage-1]:Risk::Count;}
    // The chosen pact acts on the following stage only (including its gate), not
    // in the urn, final result or Endless. Stage one has no predecessor.
    Risk ActiveRisk()const{return Current>1&&(Status==Phase::Active||Status==Phase::AwaitGate)?Selected(Current-1):Risk::Count;}
    // Exactly one choice per completed stage, including the final urn. Selection
    // is data for the future runtime, not a fictional active perk application.
    bool ChooseUrn(int index){
        if(Status!=Phase::Urn||index<0||index>=3)return false;
        Selections[Current-1]=Offer()[index];
        if(Current==StageCount){Status=Phase::Cleared;return true;}
        ++Current;Kills=Seals=0;Seconds=0;Spawned=false;Status=Phase::Active;return true;
    }
    bool BeginEndless(){if(Status!=Phase::Cleared)return false;Status=Phase::Endless;return true;}
    // A failed attempt can retain completed stages as a result summary, but
    // failure never opens another stage, urn, or Endless. No persistence here.
    void Fail(){if(Status!=Phase::Cleared)Status=Phase::Failed;}
};
}
