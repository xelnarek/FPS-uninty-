#pragma once
#include <cmath>

namespace EmberRun
{
enum class Focus { Orb, Lance, Star };
struct Spell {int Count;float Speed,Damage,Delay,Radius;};
constexpr Spell Weapon(Focus Form){
    return Form==Focus::Star?Spell{5,5350,.68f,2.4f,4.f}:
        Form==Focus::Lance?Spell{1,10500,2.25f,2.1f,6.f}:Spell{1,6400,1.f,1.f,5.f};
}
constexpr float Recoil(Focus F){return F==Focus::Lance?1.65f:F==Focus::Star?1.23f:.72f;}
constexpr float Push(Focus F){return F==Focus::Lance?76.f:F==Focus::Star?16.f:35.f;}
constexpr float Splash(float Distance,bool Direct){
    return Direct||Distance<0||Distance>=220?0.f:.65f*(1.f-Distance/220.f);
}
constexpr bool CanPierce(Focus F,bool AlreadyPierced){return F==Focus::Lance&&!AlreadyPierced;}
constexpr float Strike(float Power,bool Weak){return Power*(Weak?1.75f:1.f);}
constexpr float Spread(int I,int Count){return (I-.5f*(Count-1))*4.5f;}
enum class Path { Blood, Abyss, Shade };
constexpr int Branches=3, Depth=3;
enum class Calling { Warden, Seer, Revenant, Joanna };
enum class Gift { Blood, Haste, Ward, Talon, Step, Sanity, Count };
constexpr int GiftCount = int(Gift::Count);
// One fixed bonus per completed pair, regardless of gift ranks.
enum class Resonance { BloodWard, Riposte, Chain, Count };
struct ResonancePair { Gift First,Second; };
constexpr ResonancePair Pair(Resonance R){
    switch(R){
        case Resonance::BloodWard:return {Gift::Blood,Gift::Ward};
        case Resonance::Riposte:return {Gift::Step,Gift::Sanity};
        case Resonance::Chain:return {Gift::Haste,Gift::Talon};
        default:return {Gift::Count,Gift::Count};
    }
}
constexpr float DashDuration = .18f;
constexpr float Clamp(float X, float Min, float Max){return X < Min ? Min : X > Max ? Max : X;}

struct Hunt
{
    float ReadyIn=0, MarkLeft=0, OpenLeft=0;
    void Tick(float Dt){
        if(!std::isfinite(Dt)||Dt<=0)return;
        ReadyIn=Clamp(ReadyIn-Dt,0,6);
        MarkLeft=Clamp(MarkLeft-Dt,0,4);
        OpenLeft=Clamp(OpenLeft-Dt,0,3);
    }
    bool Send(bool Valid){
        if(!Valid||ReadyIn>0||MarkLeft<=0)return false;
        ReadyIn=6;MarkLeft=0;return true;
    }
    float Bolt(bool SameTarget){
        MarkLeft=4;
        if(!SameTarget||OpenLeft<=0)return 1.f;
        OpenLeft=0;return 1.75f;
    }
};

struct Trial
{
    Calling Role = Calling::Warden;
    int Level=1, XP=0, Combo=0, Peak=0;
    int LastSealEcho=0; // authoritative accepted ritual seal count; run-local only
    int Ranks[GiftCount]={};
    int Talents[Branches]={};
    int Points()const{
        const int Earned=Level/2;
        return (Earned>Branches*Depth?Branches*Depth:Earned)-Talents[0]-Talents[1]-Talents[2];
    }
    bool Has(Path Branch,int Tier)const{return Talents[int(Branch)]>=Tier;}
    bool Learn(int Branch){
        if(Choosing||Branch<0||Branch>=Branches||Points()<=0||Talents[Branch]>=Depth)return false;
        ++Talents[Branch];return true;
    }
    float BoltSpeed()const{return Has(Path::Abyss,2)?1.35f:1.f;}
    float Execute(float HP)const{return Has(Path::Abyss,3)&&HP>0&&HP<=.75f?0.f:HP;}
    float Dread=0, ChainLeft=0, DashLeft=0, Recharge=0, Riposte=0;
    bool Evaded=false;
    Gift Choices[3]={};
    bool Choosing=false;
    int Rank(Gift G)const{return Ranks[int(G)];}
    bool HasResonance(Resonance R)const{
        const auto P=Pair(R);
        return P.First!=Gift::Count&&Rank(P.First)>0&&Rank(P.Second)>0;
    }
    bool UnlocksResonance(Gift G,Resonance R)const{
        const auto P=Pair(R);
        if(P.First==Gift::Count||HasResonance(R))return false;
        return (G==P.First&&Rank(P.Second)>0)||(G==P.Second&&Rank(P.First)>0);
    }
    bool BurningChain()const{return Combo>=5&&HasResonance(Resonance::Chain);}
    float ChainDuration()const{return BurningChain()?4.f:2.8f;}
    float ResonancePower()const{return BurningChain()?1.15f:1.f;}
    float MaxHP()const{return (Role==Calling::Warden?125.f:Role==Calling::Seer?80.f:Role==Calling::Joanna?95.f:100.f)+18*Rank(Gift::Ward)+(Has(Path::Blood,1)?20.f:0.f);}
    float Cooldown()const{return Clamp((Role==Calling::Revenant?1.95f:2.6f)*(Has(Path::Shade,1)?.8f:1.f)/(1.f+.12f*Rank(Gift::Step)),.45f,2.6f);}
    float Interval()const{return .09f+.13f/(1.f+.22f*Rank(Gift::Haste));}
    float Power()const{
        const float Base=Role==Calling::Seer?1.4f:1.f;
        return (Base+.2f*Rank(Gift::Talon))*(Has(Path::Abyss,1)?1.2f:1.f)*(Combo>=5?1.25f:1.f)*(Riposte>0?1.35f:1.f)*ResonancePower();
    }
    int Goal()const{return 4+2*(Level-1);}
    float Leech()const{return (Role==Calling::Revenant?1.5f:0.f)+Rank(Gift::Blood)+(Has(Path::Blood,2)?2.f:0.f);}
    // Applied by Reward on an actual living player's kill, before the next gift choice.
    float ResonanceKillHealing(float CurrentHP)const{
        return CurrentHP>0&&CurrentHP<MaxHP()*.5f&&HasResonance(Resonance::BloodWard)?3.f:0.f;
    }
    float HealedAfterKill(float CurrentHP)const{
        if(!std::isfinite(CurrentHP)||CurrentHP<=0)return 0.f;
        return Clamp(CurrentHP+Leech()+ResonanceKillHealing(CurrentHP),0,MaxHP());
    }
    // External fear uses the existing run-local Dread, not physical damage or fake HP.
    void AddDread(float Amount){if(!Choosing&&std::isfinite(Amount)&&Amount>0)Dread=Clamp(Dread+Amount,0,100);}
    float DamageTaken(float Amount){
        if(DashLeft>0){
            if(!Evaded){
                Evaded=true;
                const bool Echo=HasResonance(Resonance::Riposte);
                Recharge=Clamp(Recharge,0,Echo?1.f:1.3f);
                Riposte=Echo||Has(Path::Shade,2)?3.f:1.7f;
                Dread=Clamp(Dread-(Echo?25.f:15.f),0,100);
            }
            return 0;
        }
        const float Damage=Amount*(Dread>=75?1.25f:1.f)*(Has(Path::Blood,3)?.75f:1.f);
        Dread=Clamp(Dread+Amount*.85f,0,100);
        return Damage;
    }
    bool StartStep(){
        if(Recharge>0||Choosing)return false;
        DashLeft=DashDuration;Recharge=Cooldown();Evaded=false;return true;
    }
    float Tick(float Dt){
        if(Choosing||!std::isfinite(Dt)||Dt<=0)return 0;
        ChainLeft=Clamp(ChainLeft-Dt,0,ChainDuration());if(ChainLeft==0)Combo=0;
        Recharge=Clamp(Recharge-Dt,0,2.6f);
        Riposte=Clamp(Riposte-Dt,0,3.f);
        const float Before=DashLeft/DashDuration;
        DashLeft=Clamp(DashLeft-Dt,0,DashDuration);
        const float After=DashLeft/DashDuration;
        return 365.f*(Before*Before-After*After);
    }
    bool OpenPendingDraft(unsigned Roll){
        if(Choosing||XP<Goal())return false;
        XP-=Goal();++Level;
        // A partial shuffle guarantees three different offers. Keep all ranks useful.
        int Pool[GiftCount]={};
        for(int I=0;I<GiftCount;++I)Pool[I]=I;
        for(int I=0;I<3;++I){
            int J=I+int(Roll%(GiftCount-I));Roll/=GiftCount-I;
            Choices[I]=Gift(Pool[J]);Pool[J]=Pool[I];
        }
        Choosing=true;return true;
    }
    bool Kill(int Value,unsigned Roll){
        if(Choosing)return false;
        ++Combo;if(Combo>Peak)Peak=Combo;ChainLeft=ChainDuration();
        Dread=Clamp(Dread-2-3*Rank(Gift::Sanity),0,100);
        XP+=Value;
        return OpenPendingDraft(Roll);
    }
    // Called only for an accepted unique seal. Award exactly one Echo, never
    // grant missed serials, affect combat streaks or replace an open draft.
    bool CreditSealEcho(int AcceptedTotal,unsigned Roll){
        if(AcceptedTotal<=LastSealEcho||AcceptedTotal>9)return false;
        LastSealEcho=AcceptedTotal;++XP;OpenPendingDraft(Roll);return true;
    }
    bool Choose(int Index){
        if(!Choosing||Index<0||Index>=3)return false;
        const Gift G=Choices[Index];++Ranks[int(G)];
        if(G==Gift::Sanity)Dread=0;
        Choosing=false;return true;
    }
};
}
