#include "EmberRitualMind.h"
#include "EmberCalling.h"
#include "EmberArena.h"

float AEmberArenaMode::RitualCastMultiplier()const{
    const bool Live=BellRuntimeLive();const float Base=RitualMind.Cast(Live,RitualMagicMultiplier());
    return Live?EmberRitualBridge::PactCast(Base,Ritual.ActiveRisk()):Base;
}
float AEmberArenaMode::ObserverStress(const AEmberRunner* Runner)const{
    return bRitual?RitualMind.Stress():Runner?Runner->Trial.Dread:0.f;
}
void AEmberArenaMode::UpdateRitualMind(AEmberRunner* Runner,float Dt){
    if(!Runner||!BellRuntimeLive())return;
    const FVector P=Runner->GetActorLocation();const double Light=EmberRitualMind::Ratio(RitualPracticals,{P.X,P.Y,P.Z});
    if(RitualMind.Tick(Dt,true,Light,EmberRitualBridge::Rules(Ritual.ActiveRisk()).BrightRecovery))Cue(TEXT("Surge"),&P,.45f);
}
FString AEmberArenaMode::MindHudText()const{
    if(!bRitual)return FString();
    return FString::Printf(TEXT("POCZ %.0f ŚW %.0f"),RitualMind.Sanity(),100*RitualMind.Light());
}
FString AEmberArenaMode::MindTag()const{
    if(!bRitual)return FString();
    using O=EmberRitualMind::Outcome;
    if(BellEye.Current()==EmberBellEye::Phase::Apotheosis&&(RitualMind.Current()==O::Schism||RitualMind.Current()==O::Resolve))return TEXT("MOC:APO");
    switch(RitualMind.Current()){
        case O::Schism:return TEXT("MOC−15%");case O::Eclipse:return TEXT("ODN.ŚW×½");case O::Resolve:return TEXT("MOC+15%");case O::Clarity:return TEXT("POCZ+25");default:return FMath::IsNearlyEqual(RitualMind.Cast(BellRuntimeLive(),RitualMagicMultiplier()),EmberRitualMind::DarkBonus,.001f)?TEXT("MROK+12% MOC"):TEXT("");
    }
}
FString AEmberArenaMode::MindNotice()const{
    if(!bRitual||RitualMind.Current()==EmberRitualMind::Outcome::None)return FString();
    using O=EmberRitualMind::Outcome;const TCHAR* Name=TEXT("");
    switch(RitualMind.Current()){
        case O::Schism:Name=TEXT("OBŁĘD / ROZDARCIE −15% MOC");break;
        case O::Eclipse:Name=TEXT("OBŁĘD / ZAĆMIENIE ODZYSK ŚW. ×½");break;
        case O::Resolve:Name=TEXT("CNOTA / HART +15% MOC");break;
        case O::Clarity:Name=TEXT("CNOTA / OLŚNIENIE +25 POCZ.");break;
        default:break;
    }
    return FString::Printf(TEXT("PRÓBA UMYSŁU | %s | %.1fs"),Name,RitualMind.EffectLeft());
}
bool AEmberArenaMode::VerifyRitualMindRuntime(AEmberRunner* Runner){
    if(!bNativeSmoke||!Runner||!bRitual||!CanPlay())return false;
    // Actual successfully placed primitives supply the sample positions and
    // authored attenuation values. Tested player positions are reachable r3200.
    for(const auto& Light:RitualPracticals){if(!Light.Ready||std::abs(std::hypot(Light.Position.X,Light.Position.Y)-3290)>1.)return false;
        const FVector P(Light.Position.X*3200/3290,Light.Position.Y*3200/3290,88);Runner->SetActorLocation(P,false);UpdateRitualMind(Runner,.1f);
        if(RitualMind.Light()<EmberRitualMind::BrightThreshold)return false;}
    Runner->SetActorLocation(FVector(0,0,88),false);UpdateRitualMind(Runner,.1f);
    if(RitualMind.Light()>=EmberRitualMind::DarkThreshold||!FMath::IsNearlyEqual(RitualCastMultiplier(),EmberRitualMind::DarkBonus,.001f))return false;
    const float Expected=Runner->Trial.Power()*EmberArmory::Recipe(Runner->Trial.Role,Runner->Armament,EmberArmory::Attack::Primary,Runner->WeaponMastery.Level(Runner->Armament)).Spell.Damage*EmberRitualMind::DarkBonus;
    if(!Runner->ShootForSmoke())return false;bool Found=false;
    for(const auto& Bolt:Runner->Bolts)if(Bolt.Range>0){if(!FMath::IsNearlyEqual(Bolt.Power,Expected,.001f))return false;Found=true;}
    if(!Found)return false;
    for(int I=0;I<2000&&RitualMind.Trials()==0;++I)UpdateRitualMind(Runner,.1f);
    if(RitualMind.Trials()!=1||RitualMind.Current()==EmberRitualMind::Outcome::None||ObserverStress(Runner)!=RitualMind.Stress())return false;
    const double Prior=RitualMind.Sanity(),Time=RitualMind.EffectLeft();HandleMenu(EmberFlow::Command::Escape);UpdateRitualMind(Runner,.1f);
    if(Prior!=RitualMind.Sanity()||Time!=RitualMind.EffectLeft())return false;HandleMenu(EmberFlow::Command::Resume);
    for(int I=0;I<1000;++I)UpdateRitualMind(Runner,.1f);
    if(RitualMind.Trials()!=1||RitualMind.Armed())return false;
    const auto& Warm=RitualPracticals[0];Runner->SetActorLocation(FVector(Warm.Position.X*3200/3290,Warm.Position.Y*3200/3290,88),false);
    for(int I=0;I<600;++I)UpdateRitualMind(Runner,.1f);
    if(!RitualMind.Armed()||RitualMind.Sanity()<EmberRitualMind::RearmSanity)return false;
    // Keep remaining Ritual/bell fixture independent: fresh actual run reset.
    ResetArenaRun(Runner);ApplyFlowInput(Runner);
    if(!CanPlay()||RitualMind.Sanity()!=100||RitualMind.Trials()!=0||Runner->HasBolt())return false;
    UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE RITUAL MIND PASS: actual six practicals and dark cast, seeded depletion, pause, bright recovery/rearm, run reset"));return true;
}
