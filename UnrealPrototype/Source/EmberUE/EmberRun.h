#pragma once
#include <cmath>

namespace EmberRun
{
enum class Focus { Orb, Lance, Star };
struct Spell {int Count;float Speed,Damage,Delay,Radius;};
constexpr Spell Weapon(Focus Form){
    // Slower, readable volleys: one heavy blast, one deliberate piercer,
    // or a controlled three-shard fan rather than a constant bullet hose.
    return Form==Focus::Star?Spell{3,3900,.76f,1.55f,7.f}:
        Form==Focus::Lance?Spell{1,6200,2.8f,1.42f,9.f}:Spell{1,4200,1.35f,1.f,12.f};
}
constexpr float Recoil(Focus F){return F==Focus::Lance?1.65f:F==Focus::Star?1.23f:.72f;}
constexpr float Push(Focus F){return F==Focus::Lance?88.f:F==Focus::Star?28.f:58.f;}
struct ImpactProfile { int Sparks,Blood,Stains; float Speed,Knockback,FlashScale,FlashDuration; };
constexpr ImpactProfile CombatFeedback(Focus F){
    return F==Focus::Lance?ImpactProfile{20,24,4,820.f,88.f,1.05f,.15f}:
        F==Focus::Star?ImpactProfile{11,12,2,520.f,28.f,.68f,.13f}:
        ImpactProfile{16,20,3,600.f,58.f,.88f,.18f};
}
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
    bool GiftSynergy(Gift G)const{
        return (Role==Calling::Warden&&G==Gift::Ward)||
            (Role==Calling::Seer&&G==Gift::Talon)||
            (Role==Calling::Revenant&&G==Gift::Blood)||
            (Role==Calling::Joanna&&G==Gift::Haste);
    }
    // A card's tier reflects its next rank and whether it completes the
    // selected calling's build. 0=common, 1=rare, 2=epic, 3=legendary.
    int GiftRarity(Gift G)const{
        const int Next=Rank(G)+1;
        const int Base=Next>=6?2:Next>=3?1:0;
        const int Tier=Base+(GiftSynergy(G)?1:0);
        return Tier>3?3:Tier;
    }
    float MaxHP()const{
        const float Base=Role==Calling::Warden?140.f:Role==Calling::Seer?84.f:Role==Calling::Joanna?102.f:108.f;
        const float Ward=GiftSynergy(Gift::Ward)?22.f:18.f;
        return Base+Ward*Rank(Gift::Ward)+(Has(Path::Blood,1)?20.f:0.f);
    }
    float Cooldown()const{
        const float Base=Role==Calling::Revenant?1.8f:Role==Calling::Seer?2.35f:Role==Calling::Joanna?2.45f:2.75f;
        return Clamp(Base*(Has(Path::Shade,1)?.8f:1.f)/(1.f+.12f*Rank(Gift::Step)),.55f,2.8f);
    }
    float Interval()const{
        // Slow, weighty base cadence. Haste is a meaningful build choice,
        // not permission to turn the game into a continuous projectile hose.
        const float Base=Role==Calling::Warden?.72f:Role==Calling::Seer?.61f:Role==Calling::Joanna?.64f:.55f;
        const float Synergy=GiftSynergy(Gift::Haste)?.10f:0.f;
        return Clamp(Base/(1.f+.14f*Rank(Gift::Haste)+Synergy),.30f,.82f);
    }
    float Power()const{
        const float Base=Role==Calling::Seer?1.38f:Role==Calling::Warden?1.14f:Role==Calling::Joanna?1.10f:.96f;
        const float Talent=GiftSynergy(Gift::Talon)?.27f:.20f;
        return (Base+Talent*Rank(Gift::Talon))*(Has(Path::Abyss,1)?1.2f:1.f)*(Combo>=5?1.25f:1.f)*(Riposte>0?1.35f:1.f);
    }
    int Goal()const{return 4+2*(Level-1);}
    float Leech()const{
        const float Base=Role==Calling::Revenant?2.f:0.f;
        const float Blood=GiftSynergy(Gift::Blood)?1.15f:1.f;
        return Base+Blood*Rank(Gift::Blood)+(Has(Path::Blood,2)?2.f:0.f);
    }
    float DamageTaken(float Amount){
        if(DashLeft>0){
            if(!Evaded){Evaded=true;Recharge=Clamp(Recharge,0,1.3f);Riposte=Has(Path::Shade,2)?3.f:1.7f;Dread=Clamp(Dread-15,0,100);}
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
        ChainLeft=Clamp(ChainLeft-Dt,0,2.8f);if(ChainLeft==0)Combo=0;
        Recharge=Clamp(Recharge-Dt,0,2.6f);
        Riposte=Clamp(Riposte-Dt,0,3.f);
        const float Before=DashLeft/DashDuration;
        DashLeft=Clamp(DashLeft-Dt,0,DashDuration);
        const float After=DashLeft/DashDuration;
        return 365.f*(Before*Before-After*After);
    }
    bool Kill(int Value,unsigned Roll){
        if(Choosing)return false;
        ++Combo;if(Combo>Peak)Peak=Combo;ChainLeft=2.8f;
        Dread=Clamp(Dread-2-3*Rank(Gift::Sanity),0,100);
        XP+=Value;
        if(XP<Goal())return false;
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
    bool Choose(int Index){
        if(!Choosing||Index<0||Index>=3)return false;
        const Gift G=Choices[Index];++Ranks[int(G)];
        if(G==Gift::Sanity)Dread=0;
        Choosing=false;return true;
    }
};
}
