#pragma once
#include <cmath>

namespace EmberRun
{
enum class Calling { Warden, Seer, Revenant };
enum class Gift { Blood, Haste, Ward, Talon, Step, Sanity, Count };
constexpr int GiftCount = int(Gift::Count);
constexpr float DashDuration = .18f;
constexpr float Clamp(float X, float Min, float Max){return X < Min ? Min : X > Max ? Max : X;}

struct Trial
{
    Calling Role = Calling::Warden;
    int Level=1, XP=0, Combo=0, Peak=0;
    int Ranks[GiftCount]={};
    float Dread=0, ChainLeft=0, DashLeft=0, Recharge=0, Riposte=0;
    bool Evaded=false;
    Gift Choices[3]={};
    bool Choosing=false;
    int Rank(Gift G)const{return Ranks[int(G)];}
    float MaxHP()const{return (Role==Calling::Warden?125.f:Role==Calling::Seer?80.f:100.f)+18*Rank(Gift::Ward);}
    float Cooldown()const{return (Role==Calling::Revenant?1.95f:2.6f)/(1.f+.12f*Rank(Gift::Step));}
    float Interval()const{return .09f+.13f/(1.f+.22f*Rank(Gift::Haste));}
    float Power()const{
        const float Base=Role==Calling::Seer?1.4f:1.f;
        return (Base+.2f*Rank(Gift::Talon))*(Combo>=5?1.25f:1.f)*(Riposte>0?1.35f:1.f);
    }
    int Goal()const{return 4+2*(Level-1);}
    float Leech()const{return (Role==Calling::Revenant?1.5f:0.f)+Rank(Gift::Blood);}
    float DamageTaken(float Amount){
        if(DashLeft>0){
            if(!Evaded){Evaded=true;Recharge=Clamp(Recharge,0,1.3f);Riposte=1.7f;Dread=Clamp(Dread-15,0,100);}
            return 0;
        }
        const float Damage=Amount*(Dread>=75?1.25f:1.f);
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
        Riposte=Clamp(Riposte-Dt,0,1.7f);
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
