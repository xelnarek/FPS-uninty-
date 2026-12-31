#pragma once
#include <cmath>
namespace EmberEnemyRules {
    enum class Kind { Knight=0,Maw=1,Oracle=2,BellPriest=3,Shatterling=4,CinderGolem=5,AshWisp=6 };
    constexpr int VariantCount=7;
    struct Spec {
        float Health,Speed,Trigger,StopRange,Windup,StrikeTime,Recovery,ImpactRadius,Vertical,Damage,RushSpeed;
        bool SelfDestruct;
    };
    constexpr Spec Get(int Id){
        switch(Id){
        case 1:return {5.2f,290,220,88,.55f,.42f,1.05f,112,115,14,730,false};
        case 2:return {7.f,145,1050,720,1.10f,.12f,2.05f,190,115,14,0,false};
        case 3:return {6.f,150,340,235,1.15f,.12f,2.45f,340,115,15,0,false};
        case 4:return {3.8f,300,175,92,.98f,.12f,1.25f,270,115,20,0,true};
        case 5:return {15.f,110,260,128,1.30f,.24f,2.05f,250,150,22,0,false};
        case 6:return {6.f,135,1320,890,1.18f,.18f,2.10f,245,180,16,0,false};
        default:return {4.5f,200,165,84,.82f,.14f,1.15f,108,115,13,0,false};
        }
    }
    inline bool Within(float HorizontalSq,float DeltaZ,float Radius,float Height){
        return std::isfinite(HorizontalSq)&&std::isfinite(DeltaZ)&&std::isfinite(Radius)&&std::isfinite(Height)&&
            HorizontalSq>=0&&Radius>0&&Height>=0&&HorizontalSq<=Radius*Radius&&std::abs(DeltaZ)<=Height;
    }
    inline float SafeDt(float Dt){return std::isfinite(Dt)&&Dt>0?(Dt<.10f?Dt:.10f):0.f;}
    // Exponential response keeps enemy facing smooth and frame-rate independent.
    constexpr float TurnRate(int Id){
        switch(Id){
        case 1:return 12.f;
        case 2:return 4.5f;
        case 3:return 5.5f;
        case 4:return 8.f;
        case 5:return 3.8f;
        case 6:return 8.5f;
        default:return 7.f;
        }
    }
    inline float TurnAlpha(float Dt,float Rate){
        const float D=SafeDt(Dt);
        if(D<=0||!std::isfinite(Rate)||Rate<=0)return 0.f;
        return 1.f-std::exp(-Rate*D);
    }
    inline float MotionAlpha(float Dt){return TurnAlpha(Dt,10.f);}
    // Disjoint style ranges: every species has a unique tell and idle crest.
    constexpr int FxHit=VariantCount, FxStrike=FxHit+1, FxDeath=FxStrike+1, FxCrest=FxDeath+1;
    constexpr int VisualStyle(int Id,bool Dying,bool Strike,bool Tell,bool Hit,bool Crest){
        if(Id<0||Id>=VariantCount)return -1;
        return Dying?FxDeath:Strike?FxStrike:Tell?Id:Hit?FxHit:Crest?FxCrest+Id:-1;
    }
    constexpr int VisualTintIndex(int Style){
        return Style>=FxCrest&&Style<FxCrest+VariantCount?Style-FxCrest:
            Style>=0&&Style<FxCrest?Style:-1;
    }
    enum class Phase { Pursuit,Tell,Strike,Recovery };
    enum class Transition { None,Released,Recovered };
    // One phase transition per tick. Large frames deliberately slow the ritual
    // rather than skipping a readable warning or executing back-to-back hits.
    struct AttackClock {
        Phase State=Phase::Pursuit;
        float Left=0;
        bool Spent=false;
        void Reset(){State=Phase::Pursuit;Left=0;Spent=false;}
        bool Begin(const Spec& S){if(State!=Phase::Pursuit)return false;State=Phase::Tell;Left=S.Windup;Spent=false;return true;}
        // Only consume the remaining committed strike time; call before Advance.
        float StrikeStep(float Dt)const{const float D=SafeDt(Dt);return State==Phase::Strike&&Left>0?(Left<D?Left:D):0.f;}
        Transition Advance(float Dt,const Spec& S){
            const float D=SafeDt(Dt);
            if(State==Phase::Pursuit||D<=0)return Transition::None;
            Left-=D;if(Left>0.00001f)return Transition::None;
            if(State==Phase::Tell){State=Phase::Strike;Left=S.StrikeTime;return Transition::Released;}
            if(State==Phase::Strike){State=Phase::Recovery;Left=S.Recovery;return Transition::None;}
            Reset();return Transition::Recovered;
        }
        bool ConsumeImpact(){if(State!=Phase::Strike||Spent)return false;Spent=true;return true;}
    };
}
