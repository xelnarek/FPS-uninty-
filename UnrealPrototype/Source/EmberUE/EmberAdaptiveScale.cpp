#include "EmberAdaptiveScale.h"
#include "EmberArena.h"
#include "Engine/Engine.h"
#include "Engine/GameViewportClient.h"
#include "GameFramework/GameUserSettings.h"
#include "HAL/IConsoleManager.h"
#include "HAL/PlatformTime.h"
#include "UnrealClient.h"

bool AEmberArenaMode::NativeDynamicScale()const
{
    const auto* Settings=UGameUserSettings::GetGameUserSettings();
    const auto* Dynamic=IConsoleManager::Get().FindConsoleVariable(TEXT("r.DynamicRes.OperationMode"));
    return EmberAdaptive::NativeDynamic(Settings&&Settings->IsDynamicResolutionEnabled(),Dynamic?Dynamic->GetInt():0);
}
bool AEmberArenaMode::ScreenPercentageWritable()const
{
    const auto* Scale=IConsoleManager::Get().FindConsoleVariable(TEXT("r.ScreenPercentage"));
    const uint32 Flags=Scale?uint32(Scale->GetFlags()):0;
    return EmberAdaptive::Writable(Scale!=nullptr,(Flags&uint32(ECVF_ReadOnly))!=0,
        Flags&uint32(ECVF_SetByMask),uint32(ECVF_SetByGameSetting));
}
bool AEmberArenaMode::ManualSupersampleSupported()const
{
    const auto* Method=IConsoleManager::Get().FindConsoleVariable(TEXT("r.AntiAliasingMethod"));
    return UGameUserSettings::GetGameUserSettings()&&
        EmberAdaptive::FixedScale(Method&&Method->GetInt()==4,NativeDynamicScale(),ScreenPercentageWritable());
}
bool AEmberArenaMode::WriteScreenPercentage(float Value)
{
    if(NativeDynamicScale()||!ScreenPercentageWritable()||!FMath::IsFinite(Value)||Value<=0)return false;
    auto* Scale=IConsoleManager::Get().FindConsoleVariable(TEXT("r.ScreenPercentage"));if(!Scale)return false;
    Scale->Set(Value,ECVF_SetByGameSetting);
    return EmberAdaptive::ReadbackMatches(Value,Scale->GetFloat());
}
bool AEmberArenaMode::AutoScaleSupported()const
{
    auto* Settings=UGameUserSettings::GetGameUserSettings();if(!Settings)return false;
    const auto* Method=IConsoleManager::Get().FindConsoleVariable(TEXT("r.AntiAliasingMethod"));
    float N=0,V=100,L=0,H=100;Settings->GetResolutionScaleInformationEx(N,V,L,H);
    return EmberAdaptive::Eligible(true,false,Method&&Method->GetInt()==4,
        NativeDynamicScale(),ScreenPercentageWritable(),L,H,Settings->GetFrameRateLimit());
}

bool AEmberArenaMode::ApplyAdaptiveScale(int32 Percent)
{
    if(!bAutoRenderScaleRequested||bSuperSampleRequested||bAutoScaleBlocked||!AutoScaleSupported())return false;
    auto* Scale=IConsoleManager::Get().FindConsoleVariable(TEXT("r.ScreenPercentage"));if(!Scale)return false;
    const float Value=float(FMath::Clamp(Percent,67,100));
    if(!WriteScreenPercentage(Value)){
        bAutoScaleBlocked=true; // higher-priority cvar override: don't fight it
        UE_LOG(LogTemp,Display,TEXT("EMBER AUTO SCALE unavailable: requested %.0f actual %.1f"),Value,Scale->GetFloat());
        return false;
    }
    bOwnScreenPercentage=true;
    return true;
}

void AEmberArenaMode::UpdateAdaptiveRenderScale()
{
    if(!bAutoRenderScaleRequested||bSuperSampleRequested)return; // manual 67/75/85/100/125 untouched
    if(BenchmarkCount||bNativeSmoke||bCombatProfile||!CanPlay()||ConfirmUntil>0||bAutoScaleBlocked||!AutoScaleSupported()||
       !GEngine||!GEngine->GameViewport||!GEngine->GameViewport->Viewport||!GEngine->GameViewport->Viewport->HasFocus()){
        AutoScalePrevious=AutoScaleWarmUntil=0;AutoRenderScale.Suspend();return;
    }
    const double Now=FPlatformTime::Seconds(); // real wall time, independent of combat time dilation
    if(!AutoScalePrevious){AutoScalePrevious=Now;AutoScaleWarmUntil=Now+2.;return;}
    const double Ms=(Now-AutoScalePrevious)*1000.;AutoScalePrevious=Now;
    if(Now<AutoScaleWarmUntil)return;
    if(!FMath::IsNearlyEqual(ActualRenderScale(),float(AutoRenderScale.Percent()),.1f)){
        // A menu/scalability operation may have restored the normal CVar. Reapply
        // only after returning to live gameplay; never during video confirmation.
        if(ApplyAdaptiveScale(AutoRenderScale.Percent()))AutoScaleWarmUntil=Now+.75;
        return;
    }
    const auto Decision=AutoRenderScale.Sample(Ms);
    if(!Decision.Changed)return;
    if(ApplyAdaptiveScale(Decision.Percent)){
        AutoScaleWarmUntil=Now+.75; // let TSR history settle before judging a probe
        UE_LOG(LogTemp,Display,TEXT("EMBER AUTO SCALE %.0f%% reason=%d target=60"),ActualRenderScale(),int32(Decision.Why));
    }
}

bool AEmberArenaMode::VerifyAdaptiveScaleRuntime()
{
    if(!bNativeSmoke)return false;
    if(!AutoScaleSupported()){
        UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE AUTO SCALE FALLBACK PASS: ineligible fixed TSR settings, no forced dynamic mode"));return true;
    }
    auto* Settings=UGameUserSettings::GetGameUserSettings();auto* Scale=IConsoleManager::Get().FindConsoleVariable(TEXT("r.ScreenPercentage"));
    if(!Settings||!Scale)return false;
    float N=0,SavedNormal=100,L=0,H=100;Settings->GetResolutionScaleInformationEx(N,SavedNormal,L,H);
    const float SavedActual=ActualRenderScale(),SavedCVar=Scale->GetFloat();
    const bool PriorAuto=bAutoRenderScaleRequested,PriorSuper=bSuperSampleRequested,PriorBlocked=bAutoScaleBlocked,PriorOwned=bOwnScreenPercentage;
    const auto PriorPolicy=AutoRenderScale;
    // Exercise the real CVar with a deterministic test-only policy trace, not
    // a fabricated hardware measurement and not a startup hardware benchmark.
    bAutoRenderScaleRequested=true;bSuperSampleRequested=false;bAutoScaleBlocked=false;AutoRenderScale.Reset();
    for(int I=0;I<160;++I)AutoRenderScale.Sample(25.);
    const bool Applied=AutoRenderScale.Percent()==95&&ApplyAdaptiveScale(95)&&FMath::IsNearlyEqual(ActualRenderScale(),95.f,.1f);
    bAutoRenderScaleRequested=PriorAuto;bSuperSampleRequested=PriorSuper;bAutoScaleBlocked=PriorBlocked;bOwnScreenPercentage=PriorOwned;AutoRenderScale=PriorPolicy;
    Scale->Set(SavedCVar,ECVF_SetByGameSetting); // restore exact actual scale without saving a test value
    float EndNormal=0;Settings->GetResolutionScaleInformationEx(N,EndNormal,L,H);
    AutoScalePrevious=AutoScaleWarmUntil=0;
    const bool Restored=FMath::IsNearlyEqual(Scale->GetFloat(),SavedCVar,.01f)&&FMath::IsNearlyEqual(ActualRenderScale(),SavedActual,.1f)&&FMath::IsNearlyEqual(EndNormal,SavedNormal,.01f);
    if(Applied&&Restored)UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE AUTO SCALE PASS: real 95%% CVar readback, restored %.1f%% and saved manual scale; synthetic policy trace"),SavedActual);
    return Applied&&Restored;
}
