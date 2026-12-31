#include "EmberArena.h"
#include "EmberCalling.h"
#include "EmberCardUI.h"
#include "Internationalization/Text.h"
#include "GameFramework/PlayerController.h"
#include "GameFramework/GameUserSettings.h"
#include "Engine/Engine.h"
#include "Engine/GameViewportClient.h"
#include "GenericPlatform/GenericApplication.h"
#include "Widgets/SWindow.h"
#include "HAL/PlatformTime.h"
#include "HAL/IConsoleManager.h"
#include "Engine/Canvas.h"
#include "Engine/World.h"
#include "EngineUtils.h"
#include "Kismet/KismetSystemLibrary.h"
#include "Kismet/GameplayStatics.h"
#include "Misc/ConfigCacheIni.h"

#define LOCTEXT_NAMESPACE "EmberArenaCards"

namespace
{
EmberVideo::Size VideoSize(FIntPoint P){return {P.X,P.Y};}
FIntPoint EngineSize(EmberVideo::Size P){return {P.X,P.Y};}
EmberVideo::Mode VideoMode(EWindowMode::Type M){return M==EWindowMode::Fullscreen?EmberVideo::Mode::Exclusive:M==EWindowMode::Windowed?EmberVideo::Mode::Windowed:EmberVideo::Mode::Borderless;}
EWindowMode::Type EngineMode(EmberVideo::Mode M){return M==EmberVideo::Mode::Exclusive?EWindowMode::Fullscreen:M==EmberVideo::Mode::Windowed?EWindowMode::Windowed:EWindowMode::WindowedFullscreen;}
const TCHAR* ModeName(EmberVideo::Mode M){return M==EmberVideo::Mode::Exclusive?TEXT("PEŁNY EKRAN"):M==EmberVideo::Mode::Windowed?TEXT("OKNO"):TEXT("BEZ RAMEK");}
struct VideoOptions{EmberVideo::Size Native;EmberVideo::Catalog Window,Exclusive;};
VideoOptions FindVideoOptions(UGameUserSettings* Settings){
    using namespace EmberVideo;
    Catalog Raw;TArray<FIntPoint> Supported;
    if(UKismetSystemLibrary::GetSupportedFullscreenResolutions(Supported))for(const auto& P:Supported)Raw.Add(VideoSize(P));
    FDisplayMetrics Metrics;FDisplayMetrics::RebuildDisplayMetrics(Metrics);
    const FMonitorInfo* Monitor=nullptr;
    for(const auto& M:Metrics.MonitorInfo)if(M.bIsPrimary){Monitor=&M;break;}
    if(!Monitor&&Metrics.MonitorInfo.Num())Monitor=&Metrics.MonitorInfo[0];
    if(GEngine&&GEngine->GameViewport){
        if(const auto Window=GEngine->GameViewport->GetWindow()){
            const FVector2D Position=Window->GetPositionInScreen();const FVector2D WindowSize=Window->GetSizeInScreen();
            const FVector2D Center=Position+WindowSize*.5;
            for(const auto& M:Metrics.MonitorInfo){const auto& R=M.DisplayRect;
                if(Center.X>=R.Left&&Center.X<R.Right&&Center.Y>=R.Top&&Center.Y<R.Bottom){Monitor=&M;break;}}
        }
    }
    const Size Native=Monitor?Size{Monitor->NativeWidth,Monitor->NativeHeight}:Size{};
    const Size Maximum=Monitor?VideoSize(Monitor->MaxResolution):Size{};
    const Size Desktop{Metrics.PrimaryDisplayWidth,Metrics.PrimaryDisplayHeight};
    const Size Limit=NativeLimit(Native,Maximum,Desktop,Raw);
    VideoOptions Result;Result.Native=Valid(Native)?Native:Limit;
    for(int I=0;I<Raw.Count;++I)Result.Exclusive.Add(Raw.Items[I],Limit);
    // In exclusive mode Windows' current work area may shrink to the selected
    // low mode. The monitor native dimensions remain the recovery bound.
    Size WindowLimit={Result.Native.X-16,Result.Native.Y-72};
    if(Monitor&&Settings&&VideoMode(Settings->GetFullscreenMode())!=Mode::Exclusive){
        const auto& R=Monitor->WorkArea;const Size Work{R.Right-R.Left-16,R.Bottom-R.Top-48};
        if(Valid(Work))WindowLimit=Work;
    }
    if(!Valid(WindowLimit))WindowLimit=Result.Native;
    constexpr Size Common[]={{640,480},{800,600},{960,540},{1024,768},{1280,720},{1366,768},{1600,900},{1920,1080},{1920,1200},{2560,1080},{2560,1440},{3440,1440},{3840,2160}};
    for(const auto P:Common)Result.Window.Add(P,WindowLimit);
    for(int I=0;I<Raw.Count;++I)Result.Window.Add(Raw.Items[I],WindowLimit);
    Result.Window.Add(WindowLimit,WindowLimit);
    return Result;
}
const TCHAR* Threats[]={TEXT("Rycerz"),TEXT("Paszcza"),TEXT("Wyrocznia"),TEXT("Kapłan Dzwonu"),TEXT("Odłamek"),TEXT("Golem Żaru"),TEXT("Widmo Popiołu"),TEXT("Stonoga Otchłani"),TEXT("Koloss Koszmaru"),TEXT("Łamacz Kości"),TEXT("Matka Szeptów"),TEXT("Żniwiarz Grobowy")};
static_assert(sizeof(Threats)/sizeof(Threats[0])==EmberEnemyRules::TotalVariantCount,"Missing death threat label");
const TCHAR* Callings[]={TEXT("STRAŻNIK DZWONU"),TEXT("WIDZĄCA"),TEXT("POWRACAJĄCY"),TEXT("JOANNA Z RODU DARK")};
const TCHAR* Gifts[]={TEXT("DANINA KRWI"),TEXT("GORĄCZKA"),TEXT("SKÓRA KATEDRY"),
    TEXT("ZĄB GŁĘBIN"),TEXT("KROK W CIENIU"),TEXT("CISZA")};
const TCHAR* GraphicsName(int32 Quality)
{
    switch(Quality){
        case 0:return TEXT("NISKA");
        case 1:return TEXT("ŚREDNIA");
        case 2:return TEXT("WYSOKA");
        case 3:return TEXT("ULTRA");
        default:return TEXT("WŁASNA");
    }
}
}
void AEmberArenaMode::LoadControls()
{
    if(!GConfig)return;
    GConfig->GetFloat(TEXT("EmberInput"),TEXT("Sensitivity"),Sensitivity,GGameUserSettingsIni);
    GConfig->GetFloat(TEXT("EmberInput"),TEXT("HorizontalFov"),CameraFov,GGameUserSettingsIni);
    GConfig->GetFloat(TEXT("EmberInput"),TEXT("Volume"),Volume,GGameUserSettingsIni);
    GConfig->GetFloat(TEXT("EmberInput"),TEXT("Tempo"),Tempo,GGameUserSettingsIni);
    GConfig->GetBool(TEXT("EmberInput"),TEXT("SuperSample125"),bSuperSampleRequested,GGameUserSettingsIni);
    GConfig->GetBool(TEXT("EmberInput"),TEXT("AdaptiveScale60"),bAutoRenderScaleRequested,GGameUserSettingsIni);
    if(bSuperSampleRequested)bAutoRenderScaleRequested=false; // existing explicit 125% wins over inconsistent config
    if(bNativeSmoke||(Tempo!=1.f&&Tempo!=1.1f&&Tempo!=1.2f))Tempo=1.f;
    Volume=FMath::IsFinite(Volume)?FMath::Clamp(Volume,0.f,1.f):.7f;
    Sensitivity=FMath::IsFinite(Sensitivity)?FMath::Clamp(Sensitivity,.6f,1.8f):1.f;
    CameraFov=FMath::IsFinite(CameraFov)?FMath::Clamp(CameraFov,85.f,115.f):95.f;
    ApplyUserRenderScale();
}
void AEmberArenaMode::SaveControls()const
{
    if(!GConfig||GGameUserSettingsIni.IsEmpty())return;
    GConfig->SetFloat(TEXT("EmberInput"),TEXT("Sensitivity"),Sensitivity,GGameUserSettingsIni);
    GConfig->SetFloat(TEXT("EmberInput"),TEXT("HorizontalFov"),CameraFov,GGameUserSettingsIni);
    GConfig->SetFloat(TEXT("EmberInput"),TEXT("Volume"),Volume,GGameUserSettingsIni);
    GConfig->SetFloat(TEXT("EmberInput"),TEXT("Tempo"),Tempo,GGameUserSettingsIni);
    GConfig->SetBool(TEXT("EmberInput"),TEXT("SuperSample125"),bSuperSampleRequested,GGameUserSettingsIni);
    GConfig->SetBool(TEXT("EmberInput"),TEXT("AdaptiveScale60"),bAutoRenderScaleRequested,GGameUserSettingsIni);
    GConfig->Flush(false,GGameUserSettingsIni);
}
void AEmberArenaMode::ApplyFlowInput(AEmberRunner* Runner)
{
    if(!Runner||BenchmarkCount)return;
    Runner->ApplyControlSettings(Sensitivity,CameraFov);
    Runner->SetFlowActive(CanPlay());
    Runner->ShowHouse(Flow.Page);
    UGameplayStatics::SetGlobalTimeDilation(this,CanPlay()?Tempo:1.f);
    if(auto* PC=Cast<APlayerController>(Runner->GetController())){
        PC->bShowMouseCursor=!CanPlay();
        if(CanPlay()){
            FInputModeGameOnly Mode;Mode.SetConsumeCaptureMouseDown(true);PC->SetInputMode(Mode);
        }else{
            // Canvas HUD is not a Slate widget; unhandled mouse/key presses remain
            // available to the pawn, whose menu and gameplay handlers are gated.
            FInputModeGameAndUI Mode;Mode.SetHideCursorDuringCapture(false);
            Mode.SetLockMouseToViewportBehavior(EMouseLockMode::DoNotLock);PC->SetInputMode(Mode);
        }
    }
}
void AEmberArenaMode::ResetArenaRun(AEmberRunner* Runner)
{
    // Do not reopen the map: a retry reuses the authored arena and original pawn.
    // Destroy the old run's actors before enabling input or another spawn.
    for(TActorIterator<AEmberWraith> It(GetWorld());It;++It)It->Destroy();
    CombatPrevious=CombatSeconds=0;CombatFrames.Reset();
    Director=EmberPressure::Director{};
    Age=0.f;Wave=1;ActiveWraiths=0;SpawnNumber=0;NextSpawn=1.f;
    Runner->ResetRunState();
    ResetWeather();
    ResetRitual();
}
void AEmberArenaMode::MenuNavigate(int32 Direction){Flow.Move(Direction);}
void AEmberArenaMode::MenuConfirm(){HandleMenu(Flow.Page==EmberFlow::Screen::Intro?EmberFlow::Command::Escape:Flow.Current());}
void AEmberArenaMode::TrackCursor(APlayerController* PC)
{
    if(!PC||!EmberFlow::MenuCount(Flow.Page)||bNativeSmoke)return;
    float X=0,Y=0;
    if(!PC->GetMousePosition(X,Y)||LastCursor.Equals(FVector2D(X,Y),.5f))return;
    LastCursor=FVector2D(X,Y);
    int32 W=0,H=0;PC->GetViewportSize(W,H);
    const int32 Hit=EmberFlow::Hit(Flow.Page,EmberFlow::Viewport(float(W),float(H)),X,Y);
    if(Hit>=0)Flow.Selected=Hit;
}
void AEmberArenaMode::MenuClick()
{
    if(Flow.Page==EmberFlow::Screen::Intro){MenuConfirm();return;}
    if(EmberFlow::MenuCount(Flow.Page)==0)return;
    auto* PC=GetWorld()->GetFirstPlayerController();if(!PC)return;
    int32 W=0,H=0;float X=0,Y=0;PC->GetViewportSize(W,H);
    if(!PC->GetMousePosition(X,Y))return;
    const int32 Hit=EmberFlow::Hit(Flow.Page,EmberFlow::Viewport(float(W),float(H)),X,Y);
    if(Hit>=0){Flow.Selected=Hit;HandleMenu(Flow.Current());}
}
float AEmberArenaMode::ActualRenderScale()const
{
    // CVar readback/requested fixed percentage, not measured scene pixel throughput.
    if(auto* C=IConsoleManager::Get().FindConsoleVariable(TEXT("r.ScreenPercentage"))){const float V=C->GetFloat();if(V>0.f)return V;}
    if(auto* Settings=UGameUserSettings::GetGameUserSettings()){float N=0,Scale=100,Low=0,High=0;Settings->GetResolutionScaleInformationEx(N,Scale,Low,High);return Scale;}
    return 100.f;
}
void AEmberArenaMode::ApplyUserRenderScale()
{
    auto* Settings=UGameUserSettings::GetGameUserSettings();
    if(!Settings)return;
    AutoRenderScale.Suspend();AutoScalePrevious=AutoScaleWarmUntil=0;
    if(bSuperSampleRequested&&ManualSupersampleSupported()){
        // The normal saved scale stays within UGameUserSettings' own limits.
        Settings->SetResolutionScaleValueEx(100.f);Settings->ApplyNonResolutionSettings();
        if(ManualSupersampleSupported()&&WriteScreenPercentage(125.f)){bOwnScreenPercentage=true;return;}
    }
    if(bAutoRenderScaleRequested&&!bAutoScaleBlocked&&AutoScaleSupported()&&ApplyAdaptiveScale(AutoRenderScale.Percent()))return;
    if(bOwnScreenPercentage){
        // Restore only the value previously overridden by this game. Never
        // fight a read-only/higher-priority CVar or forced native dynamic mode.
        float N=0,Value=100,Low=0,High=0;Settings->GetResolutionScaleInformationEx(N,Value,Low,High);
        WriteScreenPercentage(Value);
        bOwnScreenPercentage=false;
    }
}
void AEmberArenaMode::CycleRenderScale()
{
    auto* Settings=UGameUserSettings::GetGameUserSettings();if(!Settings)return;
    const bool Supported=ManualSupersampleSupported();
    float N=0,Value=100,Low=0,High=100;Settings->GetResolutionScaleInformationEx(N,Value,Low,High);
    // Keep every existing manual scale and supersampling in the same order.
    // AUTO is an additional explicit choice after 125%; it starts at 100.
    if(!bAutoRenderScaleRequested&&bSuperSampleRequested&&AutoScaleSupported()){
        bSuperSampleRequested=false;bAutoRenderScaleRequested=true;bAutoScaleBlocked=false;AutoRenderScale.Reset();
        Settings->SetResolutionScaleValueEx(100.f);Settings->ApplyNonResolutionSettings();
    }else{
        const float Current=bAutoRenderScaleRequested||bSuperSampleRequested?125.f:ActualRenderScale();
        const float Next=EmberFlow::NextDisplayScale(Current,Low,High,Supported);
        bAutoRenderScaleRequested=false;bAutoScaleBlocked=false;AutoRenderScale.Reset();bSuperSampleRequested=Next>100.f;
        Settings->SetResolutionScaleValueEx(bSuperSampleRequested?100.f:Next);Settings->ApplyNonResolutionSettings();
    }
    ApplyUserRenderScale();Settings->SaveSettings();SaveControls();
}
void AEmberArenaMode::SyncVideoDraft()
{
    auto* Settings=UGameUserSettings::GetGameUserSettings();if(!Settings){bVideoDraft=false;return;}
    const auto Options=FindVideoOptions(Settings);
    VideoDraft=EmberVideo::ForMode(VideoMode(Settings->GetFullscreenMode()),VideoSize(Settings->GetScreenResolution()),Options.Native,Options.Window,Options.Exclusive);
    bVideoDraft=true;
}
void AEmberArenaMode::CancelResolution()
{
    if(ConfirmUntil==0)return;
    ConfirmUntil=0;
    if(auto* Settings=UGameUserSettings::GetGameUserSettings()){
        Settings->RevertVideoMode();
        // UE/window callbacks may change the confirmed settings while a mode
        // is being applied. Restore our own prior *actual* viewport snapshot.
        if(EmberVideo::Valid(VideoPrevious.Resolution)){
            Settings->SetScreenResolution(EngineSize(VideoPrevious.Resolution));Settings->SetFullscreenMode(EngineMode(VideoPrevious.WindowMode));
        }
        Settings->ApplyResolutionSettings(false);
        Settings->SetResolutionScaleValueEx(VideoPriorScale);Settings->ApplyNonResolutionSettings();ApplyUserRenderScale();
    }
    SyncVideoDraft();Flow.Page=EmberFlow::Screen::Settings;Flow.Selected=8;
}
void AEmberArenaMode::ConfirmResolution()
{
    if(ConfirmUntil<=0)return;
    if(FPlatformTime::Seconds()>=ConfirmUntil){CancelResolution();return;}
    if(auto* Settings=UGameUserSettings::GetGameUserSettings()){
        int32 W=0,H=0;if(auto* PC=GetWorld()->GetFirstPlayerController())PC->GetViewportSize(W,H);
        const EmberVideo::Size Actual{W,H};
        if(!EmberVideo::Valid(Actual)||VideoMode(Settings->GetFullscreenMode())!=VideoDraft.WindowMode||
            (VideoDraft.WindowMode!=EmberVideo::Mode::Borderless&&!(Actual==VideoDraft.Resolution))){CancelResolution();return;}
        // Borderless always follows the true OS desktop viewport, not a stale request.
        if(VideoDraft.WindowMode==EmberVideo::Mode::Borderless)Settings->SetScreenResolution(EngineSize(Actual));
        Settings->ConfirmVideoMode();Settings->SaveSettings();
    }
    ConfirmUntil=0;SyncVideoDraft();Flow.Page=EmberFlow::Screen::Settings;Flow.Selected=8;
}
void AEmberArenaMode::SwitchWindowMode()
{
    auto* Settings=UGameUserSettings::GetGameUserSettings();if(!Settings)return;
    if(!bVideoDraft)SyncVideoDraft();const auto Options=FindVideoOptions(Settings);
    VideoDraft=EmberVideo::ForMode(EmberVideo::NextMode(VideoDraft.WindowMode,Options.Exclusive.Count>0),VideoDraft.Resolution,Options.Native,Options.Window,Options.Exclusive);
}
void AEmberArenaMode::SwitchResolution()
{
    auto* Settings=UGameUserSettings::GetGameUserSettings();if(!Settings)return;
    if(!bVideoDraft)SyncVideoDraft();const auto Options=FindVideoOptions(Settings);
    if(VideoDraft.WindowMode==EmberVideo::Mode::Borderless){
        VideoDraft=EmberVideo::ForMode(EmberVideo::Mode::Windowed,VideoDraft.Resolution,Options.Native,Options.Window,Options.Exclusive);
        return;
    }
    VideoDraft=EmberVideo::CycleResolution(VideoDraft,Options.Native,Options.Window,Options.Exclusive);
}
void AEmberArenaMode::ApplyVideoDraft()
{
    auto* Settings=UGameUserSettings::GetGameUserSettings();if(!Settings||!bVideoDraft||ConfirmUntil>0)return;
    const auto Options=FindVideoOptions(Settings);
    VideoDraft=EmberVideo::ForMode(VideoDraft.WindowMode,VideoDraft.Resolution,Options.Native,Options.Window,Options.Exclusive);
    if(!EmberVideo::Valid(VideoDraft.Resolution))return;
    const FIntPoint Next=EngineSize(VideoDraft.Resolution);const EWindowMode::Type NextMode=EngineMode(VideoDraft.WindowMode);
    if(Settings->GetScreenResolution()==Next&&Settings->GetFullscreenMode()==NextMode)return;
    float Normalized=0,Low=0,High=0;
    Settings->GetResolutionScaleInformationEx(Normalized,VideoPriorScale,Low,High);
    int32 PreviousW=0,PreviousH=0;if(auto* PC=GetWorld()->GetFirstPlayerController())PC->GetViewportSize(PreviousW,PreviousH);
    EWindowMode::Type PreviousMode=Settings->GetFullscreenMode();
    if(GEngine&&GEngine->GameViewport){if(const auto Window=GEngine->GameViewport->GetWindow())PreviousMode=Window->GetWindowMode();}
    VideoPrevious={VideoMode(PreviousMode),{PreviousW,PreviousH}};
    if(!EmberVideo::Valid(VideoPrevious.Resolution))VideoPrevious.Resolution=VideoSize(Settings->GetScreenResolution());
    if(!EmberVideo::Valid(VideoPrevious.Resolution))return;
    Settings->SetScreenResolution(EngineSize(VideoPrevious.Resolution));Settings->SetFullscreenMode(EngineMode(VideoPrevious.WindowMode));
    Settings->ConfirmVideoMode(); // Snapshot the actually active previous mode.
    Settings->SetScreenResolution(Next);Settings->SetFullscreenMode(NextMode);
    Settings->ApplyResolutionSettings(false);
    Settings->SetResolutionScaleValueEx(VideoPriorScale);Settings->ApplyNonResolutionSettings();ApplyUserRenderScale();
    ConfirmUntil=FPlatformTime::Seconds()+15.;Flow.Page=EmberFlow::Screen::VideoConfirm;Flow.Selected=1; // default to safe revert
}
// Explicit Development-only smoke, never called in an ordinary run. Test
// windowed modes only so hardware desktop/exclusive settings aren't altered.
bool AEmberArenaMode::PrepareVideoSmoke()
{
    auto* Settings=UGameUserSettings::GetGameUserSettings();auto* PC=GetWorld()->GetFirstPlayerController();if(!Settings||!PC||!GEngine||!GEngine->GameViewport)return false;
    const auto Window=GEngine->GameViewport->GetWindow();if(!Window||Window->GetWindowMode()!=EWindowMode::Windowed)return false;
    int32 W=0,H=0;PC->GetViewportSize(W,H);VideoSmokeOriginal={EmberVideo::Mode::Windowed,{W,H}};
    if(!EmberVideo::Valid(VideoSmokeOriginal.Resolution))return false;
    Settings->SetFullscreenMode(EWindowMode::Windowed);Settings->SetScreenResolution(EngineSize(VideoSmokeOriginal.Resolution));
    float Normal=0,Low=0,High=0;Settings->GetResolutionScaleInformationEx(Normal,VideoSmokeScale,Low,High);VideoSmokeScale=ActualRenderScale();
    // Explicit test-only settings snapshot. Never toggle HDR output automatically.
    const bool PriorSuper=bSuperSampleRequested;const float OldNormalScale=Settings->GetResolutionScaleNormalized();
    if(ManualSupersampleSupported()){
        bSuperSampleRequested=true;ApplyUserRenderScale();
        if(FMath::Abs(ActualRenderScale()-125.f)>.1f||!bOwnScreenPercentage||!MenuLabel(EmberFlow::Command::RenderScale,0).Contains(TEXT("TSR 125% / CVAR 125%"))){bSuperSampleRequested=PriorSuper;Settings->SetResolutionScaleNormalized(OldNormalScale);Settings->ApplyNonResolutionSettings();ApplyUserRenderScale();return false;}
        UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE TSR PASS: output=%dx%d r.ScreenPercentage=%.0f requested_scene=%dx%d label=verified"),W,H,ActualRenderScale(),FMath::RoundToInt(W*1.25f),FMath::RoundToInt(H*1.25f));
    }
    bSuperSampleRequested=PriorSuper;Settings->SetResolutionScaleNormalized(OldNormalScale);Settings->ApplyNonResolutionSettings();ApplyUserRenderScale();
    if(FMath::Abs(ActualRenderScale()-VideoSmokeScale)>.5f)return false;
    UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE HDR STATUS supported=%d enabled=%d"),Settings->SupportsHDRDisplayOutput(),Settings->IsHDREnabled());
    const auto Options=FindVideoOptions(Settings);if(Options.Window.Count<2)return false;
    VideoSmokeTarget=EmberVideo::ForMode(EmberVideo::Mode::Windowed,VideoSmokeOriginal.Resolution,Options.Native,Options.Window,Options.Exclusive);
    if(VideoSmokeTarget==VideoSmokeOriginal)VideoSmokeTarget=EmberVideo::CycleResolution(VideoSmokeTarget,Options.Native,Options.Window,Options.Exclusive);
    if(VideoSmokeTarget==VideoSmokeOriginal||VideoSmokeTarget.WindowMode!=EmberVideo::Mode::Windowed)return false;
    VideoDraft=VideoSmokeTarget;bVideoDraft=true;HandleMenu(EmberFlow::Command::ApplyVideo);
    return Flow.Page==EmberFlow::Screen::VideoConfirm&&ConfirmUntil>FPlatformTime::Seconds();
}
bool AEmberArenaMode::VerifyVideoSmoke(bool bTarget)const
{
    auto* Settings=UGameUserSettings::GetGameUserSettings();auto* PC=GetWorld()->GetFirstPlayerController();if(!Settings||!PC)return false;
    int32 W=0,H=0;PC->GetViewportSize(W,H);float N=0,Scale=0,L=0,U=0;Settings->GetResolutionScaleInformationEx(N,Scale,L,U);
    const auto Expected=bTarget?VideoSmokeTarget:VideoSmokeOriginal;
    const bool Matches=EmberVideo::Selection{VideoMode(Settings->GetFullscreenMode()),{W,H}}==Expected&&FMath::Abs(ActualRenderScale()-VideoSmokeScale)<.5f;
    UE_LOG(LogTemp,Display,TEXT("EMBER VIDEO CHECK target=%d actual=%dx%d mode=%d scale=%.2f expected=%dx%d mode=%d scale=%.2f settings=%dx%d confirmed=%dx%d"),int32(bTarget),W,H,int32(VideoMode(Settings->GetFullscreenMode())),ActualRenderScale(),Expected.Resolution.X,Expected.Resolution.Y,int32(Expected.WindowMode),VideoSmokeScale,Settings->GetScreenResolution().X,Settings->GetScreenResolution().Y,Settings->GetLastConfirmedScreenResolution().X,Settings->GetLastConfirmedScreenResolution().Y);
    return Matches;
}
void AEmberArenaMode::RestoreVideoSmokeDraft(){VideoDraft=VideoSmokeOriginal;bVideoDraft=true;HandleMenu(EmberFlow::Command::ApplyVideo);}
void AEmberArenaMode::HandleMenu(EmberFlow::Command Command)
{
    if(BenchmarkCount)return;
    auto* PC=GetWorld()->GetFirstPlayerController();
    auto* Runner=PC?Cast<AEmberRunner>(PC->GetPawn()):nullptr;
    if(!Runner)return;
    const auto Before=Flow.Page;
    const int32 Pick=Flow.Selected;
    if(Before==EmberFlow::Screen::Main&&(Command==EmberFlow::Command::Start||Command==EmberFlow::Command::StartRitual))bRitual=Command==EmberFlow::Command::StartRitual;
    if(Before==EmberFlow::Screen::RitualUrn){
        if(Command==EmberFlow::Command::Choose)ChooseRitual(Runner,Pick);
        else if(Command==EmberFlow::Command::Escape){Ritual.Fail();PactHunt.Reset();DiscardBookRun();ResetBellEye();ResetRitualMind();Flow.Page=EmberFlow::Screen::Results;Flow.Selected=0;ApplyFlowInput(Runner);}
        return;
    }
    if(Before==EmberFlow::Screen::RitualCleared){
        if(Command==EmberFlow::Command::EnterEndless&&Ritual.BeginEndless()){PactHunt.Reset();Flow.Page=EmberFlow::Screen::Running;Flow.Selected=0;ApplyFlowInput(Runner);}
        else if(Command==EmberFlow::Command::Finish||Command==EmberFlow::Command::Escape){ResetBellEye();ResetRitualMind();Flow.Page=EmberFlow::Screen::Results;Flow.Selected=0;ApplyFlowInput(Runner);}
        return;
    }
    const auto Effect=Flow.Apply(Command);
    if(Before==EmberFlow::Screen::Intro&&Before!=Flow.Page){Runner->SetIntroCamera(1.f);UE_LOG(LogTemp,Display,TEXT("EMBER INTRO END at %.2f sec"),IntroTime);}
    if(Command!=EmberFlow::Command::Finish&&Command!=EmberFlow::Command::LevelUp&&
        (Before!=Flow.Page||Effect!=EmberFlow::Effect::None))Cue(TEXT("Select"),nullptr,.35f);
    auto* Settings=UGameUserSettings::GetGameUserSettings();
    switch(Effect){
        case EmberFlow::Effect::Resolution:SwitchResolution();break;
        case EmberFlow::Effect::WindowMode:SwitchWindowMode();break;
        case EmberFlow::Effect::ApplyVideo:ApplyVideoDraft();break;
        case EmberFlow::Effect::ConfirmVideo:ConfirmResolution();break;
        case EmberFlow::Effect::RevertVideo:CancelResolution();break;
        case EmberFlow::Effect::RenderScale:CycleRenderScale();break;
        case EmberFlow::Effect::AntiAliasing:
            if(Settings){Settings->SetAntiAliasingQuality(EmberFlow::NextAA(Settings->GetAntiAliasingQuality()));Settings->ApplyNonResolutionSettings();ApplyUserRenderScale();Settings->SaveSettings();}break;
        case EmberFlow::Effect::HDROutput:
            if(Settings&&Settings->SupportsHDRDisplayOutput()){
                Settings->EnableHDRDisplayOutput(!Settings->IsHDREnabled(),FMath::Clamp(Settings->GetMaximumHDRDisplayNits(),400,2000));Settings->SaveSettings();
            }break;
        case EmberFlow::Effect::Tempo:
            Tempo=Tempo<1.05f?1.1f:Tempo<1.15f?1.2f:1.f;SaveControls();break;
        case EmberFlow::Effect::Volume:
            Volume=Volume>=.99f?0.f:FMath::Min(1.f,Volume+.1f);SaveControls();break;
        case EmberFlow::Effect::Learn:{
            const float MaxBefore=Runner->Trial.MaxHP();
            if(Runner->Trial.Learn(Pick)){
                Runner->Health+=Runner->Trial.MaxHP()-MaxBefore;
                Cue(TEXT("Surge"),nullptr,.6f);
            }
            break;
        }
        case EmberFlow::Effect::AcceptGift:{
            const float MaxBefore=Runner->Trial.MaxHP();
            const auto Gift=Runner->Trial.Choosing&&Pick>=0&&Pick<3?Runner->Trial.Choices[Pick]:EmberRun::Gift::Count;
            const bool Accepted=Runner->Trial.Choose(Pick);
            Runner->WeaponMastery.Credit(Runner->Armament,Gift,Accepted);
            Runner->Health+=Runner->Trial.MaxHP()-MaxBefore;
            // Credits can accrue while a draft is pending; never discard the
            // remaining Echo or recursively invoke menu handlers.
            if(Accepted&&bRitual&&Runner->Trial.OpenPendingDraft(EmberEclipse::Mix(RitualSeed^uint32(Runner->Trial.Level)*0x85ebca6bu))){
                Flow.Page=EmberFlow::Screen::Draft;Flow.Selected=0;
            }
            break;
        }
        case EmberFlow::Effect::ResetRun:
            if(Before==EmberFlow::Screen::Calling)Runner->Trial.Role=EmberRun::Calling(Pick);
            ResetArenaRun(Runner);BeginBookRun();break;
        case EmberFlow::Effect::ResetMenu:bRitual=false;DiscardBookRun();ResetArenaRun(Runner);break;
        case EmberFlow::Effect::RecordResult:if(bRitual){Ritual.Fail();PactHunt.Reset();if(Runner->Health<=0.f&&Runner->bFallen)BankBookRun();else if(BookRunId)DiscardBookRun();ResetBellEye();ResetRitualMind();}else Best.Record(Age,Runner->Kills);break;
        case EmberFlow::Effect::Quit:UKismetSystemLibrary::QuitGame(this,PC,EQuitPreference::Quit,false);return;
        case EmberFlow::Effect::Sensitivity:Sensitivity=EmberFlow::CycleValue(Sensitivity,EmberFlow::Sensitivities,1);SaveControls();Runner->ApplyControlSettings(Sensitivity,CameraFov);break;
        case EmberFlow::Effect::Fov:CameraFov=EmberFlow::CycleValue(CameraFov,EmberFlow::Fovs,1);SaveControls();Runner->ApplyControlSettings(Sensitivity,CameraFov);break;
        case EmberFlow::Effect::Quality:
            if(Settings){float PriorScale=ActualRenderScale();
                // The transient AUTO scale is never serialized as the manual preference.
                if(bAutoRenderScaleRequested){float N=0,Low=0,High=0;Settings->GetResolutionScaleInformationEx(N,PriorScale,Low,High);}
                const int32 Q=Settings->GetOverallScalabilityLevel();Settings->SetOverallScalabilityLevel(EmberFlow::NextQuality(Q));
                // Quality presets must not silently lower the independently chosen render resolution.
                Settings->SetResolutionScaleValueEx(FMath::Min(PriorScale,100.f));Settings->ApplySettings(false);ApplyUserRenderScale();Settings->SaveSettings();}
            break;
        case EmberFlow::Effect::FrameCap:
            if(Settings){Settings->SetFrameRateLimit(EmberFlow::CycleValue(Settings->GetFrameRateLimit(),EmberFlow::FrameCaps,1));Settings->ApplyNonResolutionSettings();Settings->SaveSettings();}
            break;
        case EmberFlow::Effect::VSync:
            if(Settings){Settings->SetVSyncEnabled(!Settings->IsVSyncEnabled());Settings->ApplyNonResolutionSettings();Settings->SaveSettings();}
            break;
        default:break;
    }
    if(Before!=Flow.Page&&Flow.Page==EmberFlow::Screen::Settings)SyncVideoDraft();
    if(Before!=Flow.Page||Effect==EmberFlow::Effect::ResetRun||Effect==EmberFlow::Effect::ResetMenu||Effect==EmberFlow::Effect::Quality||Effect==EmberFlow::Effect::FrameCap||Effect==EmberFlow::Effect::VSync)ApplyFlowInput(Runner);
}
FString AEmberArenaMode::MenuLabel(EmberFlow::Command Command,int32 Index)const
{
    auto* Settings=UGameUserSettings::GetGameUserSettings();
    switch(Command){
        case EmberFlow::Command::WindowMode:return bVideoDraft?FString::Printf(TEXT("TRYB / %s"),ModeName(VideoDraft.WindowMode)):TEXT("TRYB / N/D");
        case EmberFlow::Command::Resolution:
            if(!bVideoDraft)return TEXT("ROZDZIELCZOŚĆ / N/D");
            if(VideoDraft.WindowMode==EmberVideo::Mode::Borderless)return TEXT("ROZDZIELCZOŚĆ / AUTO (PULPIT)");
            return FString::Printf(TEXT("ROZDZIELCZOŚĆ / %d x %d"),VideoDraft.Resolution.X,VideoDraft.Resolution.Y);
        case EmberFlow::Command::ApplyVideo:return TEXT("ZASTOSUJ TRYB I ROZDZIELCZOŚĆ");
        case EmberFlow::Command::ConfirmVideo:return FString::Printf(TEXT("ZACHOWAJ [%d s]"),FMath::Max(0,FMath::CeilToInt32(ConfirmUntil-FPlatformTime::Seconds())));
        case EmberFlow::Command::RevertVideo:return TEXT("COFNIJ ZMIANY");
        case EmberFlow::Command::RenderScale:{
            if(!Settings)return TEXT("SKALA / N/D");
            const auto* Scale=IConsoleManager::Get().FindConsoleVariable(TEXT("r.ScreenPercentage"));
            const auto* Method=IConsoleManager::Get().FindConsoleVariable(TEXT("r.AntiAliasingMethod"));
            const float Actual=Scale?Scale->GetFloat():0.f;
            using EmberAdaptive::ScaleLabel;
            const auto Status=EmberAdaptive::Describe(Scale!=nullptr,Method&&Method->GetInt()==4,
                NativeDynamicScale(),ScreenPercentageWritable(),bSuperSampleRequested,bAutoRenderScaleRequested,
                AutoScaleSupported()&&!bAutoScaleBlocked,bOwnScreenPercentage,float(AutoRenderScale.Percent()),Actual);
            switch(Status){
                case ScaleLabel::Missing:return TEXT("SKALA / BRAK ODCZYTU");
                case ScaleLabel::Dynamic:return FString::Printf(TEXT("DYNAMICZNA / CVAR %.0f%%"),Actual);
                case ScaleLabel::NotTSR:return FString::Printf(TEXT("BEZ TSR / CVAR %.0f%%"),Actual);
                case ScaleLabel::Locked:return FString::Printf(TEXT("SKALA ZEWN. / CVAR %.0f%%"),Actual);
                case ScaleLabel::SuperActive:return TEXT("TSR 125% / CVAR 125%");
                case ScaleLabel::SuperInactive:return FString::Printf(TEXT("125%% NIEAKT. / CVAR %.0f%%"),Actual);
                case ScaleLabel::AutoActive:return FString::Printf(TEXT("TSR AUTO 60 / CVAR %.0f%%"),Actual);
                case ScaleLabel::AutoInactive:return FString::Printf(TEXT("AUTO NIEAKT. / CVAR %.0f%%"),Actual);
                default:return FString::Printf(TEXT("SKALA TSR / CVAR %.0f%%"),Actual);
            }
        }
        case EmberFlow::Command::AntiAliasing:{
            if(!Settings)return TEXT("AA / N/D");const auto* Method=IConsoleManager::Get().FindConsoleVariable(TEXT("r.AntiAliasingMethod"));
            const auto* Quality=IConsoleManager::Get().FindConsoleVariable(TEXT("sg.AntiAliasingQuality"));const int32 Q=Quality?Quality->GetInt():Settings->GetAntiAliasingQuality();
            return FString::Printf(TEXT("%s / %s"),Method&&Method->GetInt()==4?TEXT("TSR AA"):TEXT("AA"),GraphicsName(Q));
        }
        case EmberFlow::Command::HDROutput:
            return !Settings||!Settings->SupportsHDRDisplayOutput()?TEXT("HDR / NIEDOSTĘPNY (SDR ACES)"):Settings->IsHDREnabled()?TEXT("HDR / WŁ."):TEXT("HDR / WYŁ. (SDR ACES)");
        case EmberFlow::Command::Tempo:return FString::Printf(TEXT("TEMPO WALKI / %.0f%%"),100.f*Tempo);
        case EmberFlow::Command::Volume:return FString::Printf(TEXT("DŹWIĘK / %.0f%%"),100.f*Volume);
        case EmberFlow::Command::StartRitual:return TEXT("RYTUAŁ ZAĆMIENIA");
        case EmberFlow::Command::EnterEndless:return TEXT("WALCZ DALEJ / ENDLESS");
        case EmberFlow::Command::Finish:return TEXT("ZAKOŃCZ RYTUAŁ");
        case EmberFlow::Command::Choose:
            if(Flow.Page==EmberFlow::Screen::RitualUrn){
                using K=EmberEclipse::PactKind;
                switch(EmberEclipse::Kind(PactOffer(Index))){case K::Blood:return TEXT("KRWAWA PRZYSIĘGA");case K::Cinder:return TEXT("CZARNY ŻAR");case K::Hunt:return TEXT("DZWON ŁOWCY");default:return TEXT("");}
            }
            if(Flow.Page==EmberFlow::Screen::Calling)return Callings[Index];
            if(FlowRunner.IsValid())return Gifts[int(FlowRunner->Trial.Choices[Index])];
            return TEXT("");
        case EmberFlow::Command::Start:return TEXT("ROZPOCZNIJ PRÓBĘ");
        case EmberFlow::Command::Resume:return TEXT("WZNÓW WALKĘ");
        case EmberFlow::Command::Retry:return TEXT("NOWA PRÓBA");
        case EmberFlow::Command::Settings:return TEXT("USTAWIENIA");
        case EmberFlow::Command::MainMenu:return TEXT("MENU GŁÓWNE");
        case EmberFlow::Command::Quit:return TEXT("ZAKOŃCZ GRĘ");
        case EmberFlow::Command::Quality:if(!Settings)return TEXT("JAKOŚĆ / N/D");return FString::Printf(TEXT("JAKOŚĆ / %s"),GraphicsName(Settings->GetOverallScalabilityLevel()));
        case EmberFlow::Command::Sensitivity:return FString::Printf(TEXT("CZUŁOŚĆ MYSZY / %.1f"),Sensitivity);
        case EmberFlow::Command::Fov:return FString::Printf(TEXT("POLE WIDZENIA / %.0f°"),CameraFov);
        case EmberFlow::Command::FrameCap:
            if(!Settings)return TEXT("LIMIT FPS / N/D");
            if(Settings->GetFrameRateLimit()<=0.f)return TEXT("LIMIT FPS / WYŁ.");
            return FString::Printf(TEXT("LIMIT FPS / %.0f"),Settings->GetFrameRateLimit());
        case EmberFlow::Command::VSync:return !Settings?TEXT("VSYNC / N/D"):Settings->IsVSyncEnabled()?TEXT("VSYNC / WŁ."):TEXT("VSYNC / WYŁ.");
        case EmberFlow::Command::Back:return TEXT("WRÓĆ");
        default:return TEXT("");
    }
}
void AEmberArenaHud::DrawHUD()
{
    Super::DrawHUD();if(!Canvas)return;
    auto* PC=GetOwningPlayerController();
    auto* R=PC?Cast<AEmberRunner>(PC->GetPawn()):nullptr;
    auto* G=GetWorld()->GetAuthGameMode<AEmberArenaMode>();
    if(!R||!G)return;
    const EmberFlow::Viewport V(float(Canvas->SizeX),float(Canvas->SizeY));
    if(V.Scale<=0.f)return;
    const FLinearColor Ink(.013f,.012f,.014f,.92f),Slate(.052f,.047f,.045f,.96f);
    // Bone = text, blood = danger/selection, patina = interaction/progression.
    const FLinearColor Gold(.69f,.28f,.22f),Ivory(.91f,.86f,.75f),Ice(.50f,.72f,.66f),Muted(.61f,.59f,.55f);
    UFont* Medium=GEngine?GEngine->GetMediumFont():nullptr;
    UFont* Large=GEngine?GEngine->GetLargeFont():nullptr;
    auto Plate=[&](float X,float Y,float W,float H,FLinearColor C){DrawRect(C,V.X(X),V.Y(Y),W*V.Scale,H*V.Scale);};
    auto Rule=[&](float X,float Y,float W,FLinearColor C){Plate(X,Y,W,1.35f,C);};
    auto Text=[&](const FString& Label,float X,float Y,float Size,FLinearColor C,float Width=0.f,UFont* Font=nullptr){
        Font=Font?Font:Medium;float Scale=V.Scale*Size,TW=0,TH=0;
        if(Width>0.f){GetTextSize(Label,TW,TH,Font,Scale);if(TW>Width*V.Scale)Scale*=Width*V.Scale/TW;}
        DrawText(Label,C,V.X(X),V.Y(Y),Font,Scale,false);
    };
    auto Center=[&](const FString& Label,EmberFlow::Rect Box,float Size,FLinearColor C,UFont* Font=nullptr){
        Font=Font?Font:Medium;float Scale=Size*V.Scale,TW=0,TH=0;
        GetTextSize(Label,TW,TH,Font,Scale);
        const float FitW=TW>0.f?(Box.W-24.f)*V.Scale/TW:1.f, FitH=TH>0.f?(Box.H-8.f)*V.Scale/TH:1.f;
        Scale*=FMath::Min(1.f,FMath::Min(FitW,FitH));GetTextSize(Label,TW,TH,Font,Scale);
        DrawText(Label,C,V.X(Box.X)+(Box.W*V.Scale-TW)*.5f,V.Y(Box.Y)+(Box.H*V.Scale-TH)*.5f,Font,Scale,false);
    };
    // Benchmark remains a distinct fixed-camera diagnostic mode, never a playable menu.
    if(G->BenchmarkCount){
        Plate(18,16,430,72,Ink);
        Text(TEXT("EMBER ABYSS / BENCHMARK"),30,25,1.1f,Gold,405);
        Text(FString::Printf(TEXT("OBIEKTY %d/%d | stała kamera | wynik w logu"),G->ActiveWraiths,G->BenchmarkCount),30,53,.9f,Ivory,405);
        return;
    }
    const auto& Flow=G->GetFlow();
    const FLinearColor Red(.95f,.25f,.19f);
    const auto& Trial=R->Trial;
    if(Flow.Page==EmberFlow::Screen::Intro){
        const float T=G->IntroTime;
        const float Cover=FMath::Max(1-FMath::SmoothStep(0.f,1.4f,T),FMath::SmoothStep(8.35f,9.f,T));
        DrawRect(FLinearColor(.006f,.003f,.009f,.35f+.65f*Cover),0,0,float(Canvas->SizeX),float(Canvas->SizeY));
        const float Reveal=FMath::SmoothStep(.55f,3.8f,T);
        const float Fade=1-FMath::SmoothStep(8.1f,8.85f,T);
        const FLinearColor Brass(.89f,.45f,.13f,Reveal*Fade);
        // Two counter-rotating engraved circles and the three seals of the pact.
        for(int32 Ring=0;Ring<2;++Ring){
            const float Radius=Ring?58.f:66.f;
            const float Spin=T*(Ring?-.12f:.08f);
            for(int32 I=0;I<int32(96*Reveal);++I){
                const float A=Spin+I*PI/48.f,B=A+PI/48.f;
                const float Tip=I%8==0?Radius-7:Radius;
                DrawLine(V.X(480+Radius*FMath::Cos(A)),V.Y(204+Radius*FMath::Sin(A)),
                    V.X(480+Tip*FMath::Cos(B)),V.Y(204+Tip*FMath::Sin(B)),Brass,1.1f*V.Scale);
            }
        }
        for(int32 I=0;I<3;++I){
            const float A=I*2*PI/3-PI*.5f,B=A+2*PI/3;
            DrawLine(V.X(480+45*FMath::Cos(A)),V.Y(204+45*FMath::Sin(A)),
                V.X(480+45*FMath::Cos(B)),V.Y(204+45*FMath::Sin(B)),Brass,2.f*V.Scale);
        }
        const float Beat=T<3.4f?T:T<6.2f?T-3.4f:T-6.2f;
        const float Opacity=FMath::SmoothStep(.05f,.58f,Beat)*Fade*
            (T<6.2f?1-FMath::SmoothStep(2.36f,2.78f,Beat):1.f);
        const TCHAR* Line=T<3.4f?TEXT("Dzwon pogrzebaliśmy pod morzem."):
            T<6.2f?TEXT("Tej nocy odezwał się pod naszymi stopami."):TEXT("EMBER ABYSS");
        Center(Line,{80,310,800,66},T<6.2f?1.32f:2.4f,FLinearColor(.97f,.84f,.63f,Opacity),Large);
        Text(TEXT("ENTER  /  POMIŃ"),796,502,.8f,Muted,145);
        return;
    }
    if(Flow.Page==EmberFlow::Screen::Running){
        if(R->DamageFlash>0)DrawRect(FLinearColor(.6f,.015f,.005f,R->DamageFlash*.35f),0,0,float(Canvas->SizeX),float(Canvas->SizeY));
        if(R->DamageFlash>0&&R->LastThreat>=0){
            const float Bearing=FMath::DegreesToRadians(R->DamageBearing-float(PC->GetControlRotation().Yaw)-90.f);
            const FLinearColor Signal(1,.08f,.025f,FMath::Min(1.f,R->DamageFlash*4.f));
            for(int32 I=-5;I<5;++I){
                const float A=Bearing+I*.052f,B=A+.052f;
                DrawLine(V.X(480+78*FMath::Cos(A)),V.Y(270+78*FMath::Sin(A)),
                    V.X(480+78*FMath::Cos(B)),V.Y(270+78*FMath::Sin(B)),Signal,3.f*V.Scale);
            }
        }
        using namespace EmberCardUI;
        // Shadow each measured glyph instead of blocking the view with opaque panels.
        // Screen-space positions match the same pure layout used by portable tests.
        auto HudLabel=[&](const FString& Label,EmberFlow::Rect B,float Size,FLinearColor C,bool Middle=false){
            if(Label.IsEmpty())return;
            float S=V.Scale*Size,TW=0,TH=0;
            GetTextSize(Label,TW,TH,Medium,S);
            if(TW<=0.f||TH<=0.f)return;
            S*=FMath::Min(1.f,FMath::Min((B.W-2.f)*V.Scale/TW,(B.H-2.f)*V.Scale/TH));
            GetTextSize(Label,TW,TH,Medium,S);
            const float X=V.X(B.X)+(Middle?(B.W*V.Scale-TW)*.5f:0.f),Y=V.Y(B.Y)+(B.H*V.Scale-TH)*.5f;
            DrawText(Label,FLinearColor(.006f,.004f,.007f,.96f),X+1.35f*V.Scale,Y+1.35f*V.Scale,Medium,S,false);
            DrawText(Label,C,X,Y,Medium,S,false);
        };
        auto Meter=[&](EmberFlow::Rect B,float Fraction,FLinearColor Color){
            Plate(B.X,B.Y,B.W,B.H,FLinearColor(.018f,.012f,.014f,.84f));
            Plate(B.X,B.Y,B.W*FMath::Clamp(Fraction,0.f,1.f),B.H,Color);
        };
        HudLabel(FString::Printf(TEXT("%.1f s   ·   FALA %d"),G->Age,G->Wave),TimerLabel,1.02f,Ivory);
        if(G->IsRitual()){
            HudLabel(FString::Printf(TEXT("PŻ %.0f/%.0f"),R->Health,Trial.MaxHP()),MindHealth,.84f,Ivory);
            HudLabel(G->MindHudText(),MindStatus,.76f,Ice);
        }else HudLabel(FString::Printf(TEXT("ŻYCIE %.0f/%.0f"),R->Health,Trial.MaxHP()),RegularHealth,.85f,Ivory);
        Meter(HealthTrack,R->Health/Trial.MaxHP(),Red);
        HudLabel(FString::Printf(TEXT("POKONANI %d"),R->Kills),KillsLabel,1.02f,Ivory);
        HudLabel(FString::Printf(TEXT("WROGOWIE %d  ·  SERIA %d"),G->ActiveWraiths,Trial.Combo),WaveLabel,.82f,Ivory);
        HudLabel(FString::Printf(TEXT("POZIOM %d  ·  ECHA %d/%d"),Trial.Level,Trial.XP,Trial.Goal()),ExperienceLabel,.83f,Ice);
        Meter(ExperienceTrack,float(Trial.XP)/Trial.Goal(),Ice);
        if(G->IsRitual()){
            const FString MindTag=G->MindTag();
            HudLabel(FString::Printf(TEXT("OBŁĘD %.0f%% %s %s"),Trial.Dread,Trial.Dread>=75?TEXT("RANY+25%"):TEXT(""),*MindTag),DreadLabel,.77f,Trial.Dread>=75?Red:Ivory);
        }else HudLabel(FString::Printf(TEXT("OBŁĘD %.0f%%  %s"),Trial.Dread,Trial.Dread>=75?TEXT("RANY +25%"):TEXT("")),DreadLabel,.77f,Trial.Dread>=75?Red:Ivory);
        HudLabel(Trial.Riposte>0?TEXT("RIPOSTA   +35%"):Trial.Recharge<=0?TEXT("F / UNIK GOTOWY"):
            FString::Printf(TEXT("F / UNIK %.1f s"),Trial.Recharge),EvadeLabel,.82f,Ice);
        if(Trial.Combo>=5)HudLabel(Trial.BurningChain()?TEXT("ŻAR SERII  ×1,44"):TEXT("SZAŁ  +25%"),ComboPanel,1.f,Red,true);
        const FString Forecast=G->WeatherNotice();
        if(!Forecast.IsEmpty())HudLabel(Forecast,ForecastPanel,.79f,Ivory,true);
        const FString RitualText=G->RitualNotice(),BellText=G->BellEyeNotice(),MindText=G->MindNotice();
        if(!RitualText.IsEmpty()){
            // Same shared stage row, no extra plate, no hidden Bell or Mind state.
            const bool Urgent=!BellText.IsEmpty()||!MindText.IsEmpty();
            const FString Label=!BellText.IsEmpty()?BellText:!MindText.IsEmpty()?MindText:FString::Printf(TEXT("%s | DZWON(Q) %d/2"),*RitualText,G->BellChargeCount());
            HudLabel(Label,RitualGoalPanel,.83f,Urgent?Red:Ice,true);
        }
        const FString PactText=G->PactNotice();if(!PactText.IsEmpty())HudLabel(PactText,PactPanel,.73f,Gold,true);
        if(R->HitMarker>0){
            for(int32 I=0;I<4;++I){
                const float X=I%2?1.f:-1.f,Y=I<2?1.f:-1.f;
                DrawLine(V.X(480+6*X),V.Y(270+6*Y),V.X(480+11*X),V.Y(270+11*Y),R->CriticalMarker>0?Red:Gold,2*V.Scale);
            }
        }
        DrawLine(V.X(473),V.Y(270),V.X(478),V.Y(270),Ivory,1.4f*V.Scale);
        DrawLine(V.X(482),V.Y(270),V.X(487),V.Y(270),Ivory,1.4f*V.Scale);
        DrawLine(V.X(480),V.Y(263),V.X(480),V.Y(268),Ivory,1.4f*V.Scale);
        DrawLine(V.X(480),V.Y(272),V.X(480),V.Y(277),Ivory,1.4f*V.Scale);
        const int32 Points=Trial.Points();
        HudLabel(Points>0?FString::Printf(TEXT("TAB / ROZWÓJ +%d"),Points):FString(TEXT("TAB / ROZWÓJ")),
            DevelopLabel,.88f,Points>0?Ice:Ivory);
        const TCHAR* Weapons[]={TEXT("KULA / WYBUCH"),TEXT("LANCA / PRZEBICIE"),TEXT("GWIAZDA / SALWA"),TEXT("KADZIELNICA / ŻAR"),TEXT("GRYMUAR / OTCHŁAŃ")};
        const TCHAR* Bolts[]={TEXT("KUSZA  /  ŻAR"),TEXT("KUSZA  /  CIERŃ"),TEXT("KUSZA  /  RÓJ")};
        if(R->IsJoanna()){
            const auto& Hunt=R->Hunt;
            const bool Open=Hunt.OpenLeft>0&&R->Exposed.IsValid()&&R->Exposed->Alive();
            const bool Mark=Hunt.MarkLeft>0&&R->Marked.IsValid()&&R->Marked->Alive();
            const FString HuntHint=Open?FString::Printf(TEXT("BEŁT +75%%   %.1f s"),Hunt.OpenLeft):
                R->Pursued.IsValid()?FString(TEXT("KLUSKA W POGONI")):
                Hunt.ReadyIn>0?FString::Printf(TEXT("KLUSKA   %.1f s"),Hunt.ReadyIn):
                Mark?FString(TEXT("E   /   BIERZ GO, KLUSKA!")):FString(TEXT("E   /   TRAF CEL KUSZĄ"));
            HudLabel(HuntHint,HuntPanel,.88f,Open||Mark?Ice:Ivory,true);
            const auto* Target=Open?R->Exposed.Get():Mark?R->Marked.Get():nullptr;
            if(Target){
                const FVector Pin=Project(Target->GetActorLocation()+FVector(0,0,115));
                if(Pin.Z>0)DrawLine(Pin.X-6*V.Scale,Pin.Y,Pin.X+6*V.Scale,Pin.Y,Open?Red:Gold,3*V.Scale);
            }
        }
        const int32 WeaponRank=R->WeaponMastery.Level(R->Armament);
        const auto Spec=EmberArmory::Recipe(Trial.Role,R->Armament,EmberArmory::Attack::Primary,WeaponRank).Spell;
        const TCHAR* FocusLabel=R->IsJoanna()?Bolts[int32(R->Form)]:Weapons[int32(R->Armament)];
        if(!R->IsJoanna()&&R->Armament==EmberArmory::BaseSlot(EmberCalling::StartingFocus(Trial.Role))){
            FocusLabel=Trial.Role==EmberRun::Calling::Warden?TEXT("LANCA / ODRZUT +50%"):
                Trial.Role==EmberRun::Calling::Seer?TEXT("KULA / WYBUCH 2,8 m"):TEXT("GWIAZDA / 7 / 19 m");
        }
        HudLabel(FString::Printf(TEXT("%s / %s"),G->IsRitual()?TEXT("X"):TEXT("Q"),FocusLabel),
            WeaponName,.90f,Ivory,true);
        HudLabel(FString::Printf(TEXT("OBR. %d × %.2f  ·  %.2f s"),Spec.Count,
            GiftMetric(Trial,EmberRun::Gift::Talon,R->Armament,G->RitualCastMultiplier()),
            GiftMetric(Trial,EmberRun::Gift::Haste,R->Armament)),WeaponStats,.75f,Ice,true);
        const auto Alt=EmberArmory::Recipe(Trial.Role,R->Armament,EmberArmory::Attack::Alternate,WeaponRank).Spell;
        const TCHAR* Specials[]={TEXT("IMPULS"),TEXT("PRZESZYCIE"),TEXT("KORONA"),TEXT("ŻAR"),TEXT("WIR")};
        const float Ready=FMath::Max(0.f,R->SpecialReadyAt()-G->Age);
        HudLabel(FString::Printf(TEXT("PPM %d×%.1f  ·  ŚPM %s %s  ·  RELIKT %d/2"),Alt.Count,Alt.Damage*Trial.Power()*G->RitualCastMultiplier(),Specials[int32(R->Armament)],Ready>0?*FString::Printf(TEXT("%.1fs"),Ready):TEXT("GOT."),WeaponRank),ArmoryModePanel,.77f,Ice,true);
        HudLabel(TEXT("WASD RUCH  ·  LPM STRZAŁ  ·  ROLKA BROŃ  ·  F UNIK"),MovementLabel,.73f,Ivory);
        HudLabel(TEXT("SPACJA SKOK  ·  ESC PAUZA"),PauseLabel,.73f,Ivory);
        return;
    }
    auto Seal=[&](float X,float Y,float Radius,int32 Sides,FLinearColor Color){
        auto Segment=[&](float A,float B,float R1,float R2){
            DrawLine(V.X(X+R1*FMath::Cos(A)),V.Y(Y+R1*FMath::Sin(A)),
                V.X(X+R2*FMath::Cos(B)),V.Y(Y+R2*FMath::Sin(B)),Color,1.3f*V.Scale);
        };
        for(int32 I=0;I<64;++I)Segment(I*PI/32,(I+1)*PI/32,Radius,Radius);
        for(int32 I=0;I<Sides;++I){
            const float A=I*2*PI/Sides-PI*.5f;
            Segment(A,A+2*PI/Sides,Radius*.82f,Radius*.82f);
            Segment(A,A,Radius*.58f,Radius*1.14f);
        }
        Plate(X-2,Y-2,4,4,Color);
    };
    auto Line=[&](float X,float Y,float X2,float Y2,FLinearColor Color,float Thickness=1.2f){
        DrawLine(V.X(X),V.Y(Y),V.X(X2),V.Y(Y2),Color,Thickness*V.Scale);
    };
    auto Frame=[&](EmberFlow::Rect B,bool Active){
        const auto Edge=Active?Gold:FLinearColor(.28f,.26f,.23f);
        Plate(B.X,B.Y,B.W,B.H,Active?FLinearColor(.085f,.035f,.032f,.97f):Ink);
        Rule(B.X+9,B.Y,B.W-18,Edge);Rule(B.X+9,B.Y+B.H-1,B.W-18,Edge);
        for(int32 Side=0;Side<2;++Side){
            const float X=Side?B.X+B.W-1:B.X;
            const float D=Side?-1.f:1.f;
            Line(X,B.Y+9,X,B.Y+B.H-9,Edge);
            Line(X,B.Y+9,X+D*9,B.Y,Edge);Line(X,B.Y+B.H-9,X+D*9,B.Y+B.H,Edge);
        }
        if(Active){Plate(B.X+3,B.Y+45,3,B.H-90,Gold);Plate(B.X+B.W-6,B.Y+45,3,B.H-90,Gold);}
    };
    auto Glyph=[&](float X,float Y,int32 Id,float Radius,FLinearColor C){
        // Each gift uses legible line art, not six copies of the same seal.
        auto S=[&](float A,float B,float D,float E){Line(X+A*Radius,Y+B*Radius,X+D*Radius,Y+E*Radius,C,2.f);};
        switch(Id){
            case 0: // blood drop
                S(0,-1,-.60f,.18f);S(-.60f,.18f,-.42f,.73f);S(-.42f,.73f,0,1);
                S(0,1,.42f,.73f);S(.42f,.73f,.60f,.18f);S(.60f,.18f,0,-1);break;
            case 1: // haste, lightning
                S(.2f,-1,-.65f,.13f);S(-.65f,.13f,.06f,.13f);S(.06f,.13f,-.15f,1);
                S(-.15f,1,.78f,-.24f);S(.78f,-.24f,.2f,-.24f);break;
            case 2: // ward, shield
                S(-.76f,-.78f,.76f,-.78f);S(.76f,-.78f,.60f,.42f);S(.60f,.42f,0,1);
                S(0,1,-.6f,.42f);S(-.6f,.42f,-.76f,-.78f);S(0,-.55f,0,.65f);break;
            case 3: // talon
                for(int32 I=0;I<3;++I){const float T=-.72f+I*.48f;S(T,-.83f,T+.42f,-.12f);S(T+.42f,-.12f,T-.12f,.83f);}break;
            case 4: // moving chevrons
                for(int32 I=0;I<3;++I){const float T=-.83f+I*.60f;S(T,-.60f,T+.48f,0);S(T+.48f,0,T,.60f);}break;
            default: // sanity, closed eye
                S(-1,0,-.5f,-.42f);S(-.5f,-.42f,.5f,-.42f);S(.5f,-.42f,1,0);
                S(1,0,.5f,.42f);S(.5f,.42f,-.5f,.42f);S(-.5f,.42f,-1,0);S(-.38f,.76f,.38f,-.76f);break;
        }
    };
    if(Flow.Page==EmberFlow::Screen::Main){
        using namespace EmberCardUI;
        // A single, static framed reading surface; leave the real 3D world visible.
        Frame(MainReadingPanel,false);
        Glyph(90,83,2,22,Ice);
        Text(LOCTEXT("MainEyebrow","KATEDRA POD MORZEM").ToString(),130,75,.85f,Muted,252);
        Text(TEXT("EMBER ABYSS"),MainTitle.X,MainTitle.Y,2.4f,Ivory,MainTitle.W,Large);
        Rule(69,193,307,Gold);
        Text(LOCTEXT("MainSubtitle","Próba przetrwania  /  wybierz powołanie").ToString(),69,200,.79f,Muted,335);
        const FText Notes[]={LOCTEXT("StartNote","Wybór bohatera i wejście na arenę"),
            LOCTEXT("SettingsNote","Obraz, wydajność, sterowanie i dźwięk"),LOCTEXT("QuitNote","Powrót do pulpitu"),LOCTEXT("RitualNote","Pięć etapów i dwie bramy")};
        static_assert(sizeof(Notes)/sizeof(Notes[0])==EmberFlow::MenuCount(EmberFlow::Screen::Main));
        for(int32 I=0;I<EmberFlow::MenuCount(Flow.Page);++I){
            const auto Box=EmberFlow::MenuRect(Flow.Page,I);
            const bool Active=Flow.Selected==I;
            const auto Edge=Active?Ivory:FLinearColor(.32f,.29f,.25f);
            Plate(Box.X,Box.Y,Box.W,Box.H,Active?FLinearColor(.19f,.045f,.036f,.98f):Slate);
            Rule(Box.X,Box.Y,Box.W,Edge);Rule(Box.X,Box.Y+Box.H-1.35f,Box.W,Edge);
            Plate(Box.X,Box.Y,Active?3.f:1.f,Box.H,Active?Gold:Edge);
            Plate(Box.X+Box.W-1,Box.Y,1,Box.H,Edge);
            // Shape and brightness as well as blood-red accent indicate focus.
            Line(Box.X+20,Box.Y+13,Box.X+28,Box.Y+22,Active?Ivory:Muted,Active?2.f:1.2f);
            Line(Box.X+28,Box.Y+22,Box.X+20,Box.Y+31,Active?Ivory:Muted,Active?2.f:1.2f);
            Text(G->MenuLabel(EmberFlow::Item(Flow.Page,I),I),Box.X+42,Box.Y+3,1.02f,Ivory,Box.W-50);
            Text(Notes[I].ToString(),Box.X+42,Box.Y+25,.68f,Active?Ice:Muted,Box.W-50);
        }
        Rule(69,438,307,Slate);
        Text(LOCTEXT("SessionRecord","REKORD TEJ SESJI").ToString(),69,446,.71f,Muted,320);
        Text(FString::Printf(TEXT("%.1f s   /   %d pokonanych"),G->GetBest().Seconds,G->GetBest().Kills),MainRecord.X,463,1.05f,Ivory,MainRecord.W);
        Text(TEXT("STRZAŁKI   /   ENTER   /   MYSZ"),69,498,.73f,Ice,310);
        Frame(MainBookPanel,false);Rule(566,409,344,Gold);
        Text(LOCTEXT("BookTitle","KSIĘGA POPIOŁÓW / RYTUAŁ").ToString(),566,390,.88f,Gold,344);
        Text(G->BookBalanceText().ToString(),566,424,.92f,Ivory,344);
        Text(G->BookProgressText().ToString(),566,451,.80f,Ice,344);
        Text(LOCTEXT("BookHint","PD trwałe · popiół do przyszłych rozliczeń").ToString(),566,479,.70f,Muted,344);
        return;
    }
    DrawRect(FLinearColor(.012f,.01f,.018f,.62f),0,0,float(Canvas->SizeX),float(Canvas->SizeY));
    if(Flow.Page==EmberFlow::Screen::RitualUrn){
        using namespace EmberCardUI;using K=EmberEclipse::PactKind;
        const bool Final=G->IsFinalUrn();
        Center(Final?LOCTEXT("FinalUrn","OSTATNI DAR ZAĆMIENIA").ToString():LOCTEXT("PactHeading","URNA · WYBIERZ PAKT").ToString(),{80,38,800,55},1.95f,Ivory,Large);
        Center(Final?LOCTEXT("FinalUrnSubtitle","Tylko trwały dar tej próby, bez nowego ryzyka dla Endless").ToString():
            FString::Printf(TEXT("ETAP %d/5 · DAR DO KOŃCA PRÓBY, WARUNKI TYLKO NASTĘPNEGO ETAPU"),G->PactNextStage()),{80,95,800,34},.98f,Ice);
        for(int32 I=0;I<3;++I){
            const auto Box=EmberFlow::MenuRect(Flow.Page,I);const PactLayout L(Box);const bool Active=Flow.Selected==I;
            const auto Risk=G->PactOffer(I);const auto Gift=EmberRitualBridge::Effect(Risk).Gift;
            if(Gift==EmberRun::Gift::Count)continue;
            Frame(Box,Active);
            Center(G->MenuLabel(EmberFlow::Command::Choose,I),L.Name,1.14f,Active?Ivory:Gold);
            Center(FString::Printf(TEXT("%s  %d → %d"),Gifts[int32(Gift)],Trial.Rank(Gift),Trial.Rank(Gift)+1),L.Gift,.87f,Ice);
            const FText GiftEffects[]={LOCTEXT("PactGiftBlood","+1 PŻ PO ZABÓJSTWIE"),LOCTEXT("PactGiftHaste","KRÓTSZY ODSTĘP STRZAŁÓW"),
                LOCTEXT("PactGiftWard","+18 MAKS. I OBECNYCH PŻ"),LOCTEXT("PactGiftTalon","+0,2 BAZOWEJ MOCY"),
                LOCTEXT("PactGiftStep","KRÓTSZE ODNOWIENIE UNIKU"),LOCTEXT("PactGiftSanity","OBŁĘD 0 · KOJENIE +3/ZAB.")};
            static_assert(sizeof(GiftEffects)/sizeof(GiftEffects[0])==EmberRun::GiftCount);
            Center(GiftEffects[int32(Gift)].ToString(),L.Rank,.79f,Ivory);
            Rule(Box.X+14,Box.Y+101,Box.W-28,Gold);
            if(Final){
                Center(LOCTEXT("FinalGainTag","NAGRODA").ToString(),L.GainTag,.76f,Ice);
                Center(LOCTEXT("FinalGain","Dar działa także w Endless").ToString(),L.Gain,.94f,Ivory);
                Center(LOCTEXT("FinalRiskTag","KONIEC RYTUAŁU").ToString(),L.RiskTag,.76f,Muted);
                Center(LOCTEXT("FinalRisk","BEZ DODATKOWEGO RYZYKA").ToString(),L.Risk,.88f,Ice);
            }else{
                Center(LOCTEXT("StageGainTag","ZYSK NASTĘPNEGO ETAPU").ToString(),L.GainTag,.76f,Ice);
                Center(LOCTEXT("StageRiskTag","CENA NASTĘPNEGO ETAPU").ToString(),L.RiskTag,.76f,Gold);
                switch(EmberEclipse::Kind(Risk)){
                    case K::Blood:
                        Center(LOCTEXT("PactBloodGain","+3 PŻ ZA ZABÓJSTWO").ToString(),L.Gain,.98f,Ivory);
                        Center(LOCTEXT("PactBloodRisk","OBRAŻENIA OD WROGÓW +20%").ToString(),L.Risk,.88f,Red);break;
                    case K::Cinder:
                        Center(LOCTEXT("PactCinderGain","MOC +20% POZA APOTEOZĄ").ToString(),L.Gain,.98f,Ivory);
                        Center(LOCTEXT("PactCinderRisk","ODZYSK POCZYTALNOŚCI").ToString(),L.Risk,.88f,Red);
                        Center(LOCTEXT("PactCinderRisk2","W ŚWIETLE −40%").ToString(),L.Risk2,.88f,Red);break;
                    case K::Hunt:
                        Center(LOCTEXT("PactHuntGain","1 ŁAD. Q / 4 ZAB. DO 6 M").ToString(),L.Gain,.96f,Ivory);
                        Center(LOCTEXT("PactHuntRisk","PIECZĘCIE NIE ŁADUJĄ Q").ToString(),L.Risk,.88f,Red);
                        Center(LOCTEXT("PactHuntRisk2","OBRAŻENIA OD WROGÓW +10%").ToString(),L.Risk2,.88f,Red);break;
                    default:break;
                }
            }
            Center(Active?LOCTEXT("PactAccept","ENTER / ZAPIECZĘTUJ").ToString():LOCTEXT("PactSelect","WYBIERZ").ToString(),L.Action,.88f,Active?Ivory:Muted);
        }
        Center(LOCTEXT("PactInput","MYSZ  /  STRZAŁKI  /  ENTER  /  ESC PORZUĆ RYTUAŁ").ToString(),{120,449,720,34},.88f,Ice);
        return;
    }
    if(Flow.Page==EmberFlow::Screen::Talents){
        const TCHAR* Names[]={TEXT("KREW"),TEXT("OTCHŁAŃ"),TEXT("CIEŃ")};
        const TCHAR* Nodes[][3]={
            {TEXT("+20 życia"),TEXT("+2 życia za zabójstwo"),TEXT("Obrażenia od wrogów −25%")},
            {TEXT("Moc pocisków +20%"),TEXT("Prędkość pocisków +35%"),TEXT("Dobijaj wrogów do 0,75 życia")},
            {TEXT("Odnowienie uniku −20%"),TEXT("Riposta trwa 3 sekundy"),TEXT("Idealny unik leczy 8 życia")}
        };
        Center(TEXT("ŚCIEŻKI OTCHŁANI"),{80,38,800,55},1.95f,Ivory,Large);
        Center(FString::Printf(TEXT("POZIOM %d    /    WOLNE PUNKTY %d"),Trial.Level,Trial.Points()),
            {80,95,800,34},1.05f,Gold);
        for(int32 I=0;I<3;++I){
            const auto B=EmberFlow::MenuRect(Flow.Page,I);
            const int32 Rank=Trial.Talents[I];
            const bool Active=Flow.Selected==I;
            Frame(B,Active);
            Center(Names[I],{B.X,B.Y+12,B.W,34},1.18f,Active?Gold:Ivory);
            for(int32 J=0;J<3;++J){
                const float Y=B.Y+81+J*58;
                if(J<2)Plate(B.X+26,Y+12,1,34,J<Rank?Gold:Muted);
                const auto Tint=J<Rank?Ivory:J==Rank&&Trial.Points()?Ice:Muted;
                Seal(B.X+26,Y,10,3+I,Tint);
                Text(Nodes[I][J],B.X+48,Y-9,.91f,Tint,B.W-57);
            }
            Center(Rank==3?TEXT("PEŁNIA MOCY"):Active&&Trial.Points()?TEXT("ENTER   /   ROZWIŃ"):TEXT(""),
                {B.X,B.Y+224,B.W,28},.85f,Gold);
        }
        Center(TEXT("PUNKT CO DRUGI POZIOM DO 18.   /   TAB LUB ESC  WRÓĆ"),
            {80,449,800,36},.92f,Muted);
        return;
    }
    if(Flow.Page==EmberFlow::Screen::Draft){
        using namespace EmberCardUI;
        const FText GiftType[]={LOCTEXT("BloodType","REGENERACJA"),LOCTEXT("HasteType","TEMPO"),
            LOCTEXT("WardType","OCHRONA"),LOCTEXT("TalonType","OBRAŻENIA"),LOCTEXT("StepType","MOBILNOŚĆ"),LOCTEXT("SanityType","POCZYTALNOŚĆ")};
        const FText Effect[]={LOCTEXT("BloodEffect","Leczenie za zabójstwo"),LOCTEXT("HasteEffect","Odstęp między strzałami tej broni"),
            LOCTEXT("WardEffect","Maksymalne życie"),LOCTEXT("TalonEffect","Obrażenia jednego pocisku"),
            LOCTEXT("StepEffect","Czas odnowienia uniku"),LOCTEXT("SanityEffect","Poziom obłędu")};
        const FText Context[]={LOCTEXT("BloodContext","Dodatkowe +1 PŻ za zabójstwo"),LOCTEXT("HasteContext","Powtarzanie: malejący przyrost"),
            LOCTEXT("WardContext","Natychmiast również +18 PŻ"),LOCTEXT("TalonContext","Wartość dla aktualnego stanu i broni"),
            LOCTEXT("StepContext","Minimum odnowienia: 0,45 s"),LOCTEXT("SanityContext","Każde zabójstwo koi o 3 więcej")};
        const FText ResonanceNames[]={LOCTEXT("BloodWardPair","KRWAWA TARCZA"),
            LOCTEXT("RipostePair","ECHO UNIKU"),LOCTEXT("ChainPair","ŻAR SERII")};
        const FText ResonanceEffects[]={LOCTEXT("BloodWardEffect","+3 PŻ/zabójstwo przy PŻ <50%"),
            LOCTEXT("RiposteEffect","Idealny unik: riposta 3 s, odnow. ≤1 s"),
            LOCTEXT("ChainEffect","Seria ≥5: moc +15%, czas serii 4 s")};
        static_assert(sizeof(ResonanceNames)/sizeof(ResonanceNames[0])==int(EmberRun::Resonance::Count));
        static_assert(sizeof(ResonanceEffects)/sizeof(ResonanceEffects[0])==int(EmberRun::Resonance::Count));
        static_assert(sizeof(GiftType)/sizeof(GiftType[0])==EmberRun::GiftCount);
        static_assert(sizeof(Effect)/sizeof(Effect[0])==EmberRun::GiftCount);
        static_assert(sizeof(Context)/sizeof(Context[0])==EmberRun::GiftCount);
        // Muted category accents are supplementary to the distinct glyph and text.
        const FLinearColor Accents[]={FLinearColor(.86f,.29f,.22f),FLinearColor(.82f,.62f,.32f),
            FLinearColor(.69f,.78f,.72f),FLinearColor(.89f,.46f,.23f),FLinearColor(.43f,.68f,.78f),FLinearColor(.63f,.55f,.81f)};
        const auto Value=[](EmberRun::Gift Gift,float N){
            switch(Gift){
                case EmberRun::Gift::Blood:return FString::Printf(TEXT("+%.1f PŻ"),N);
                case EmberRun::Gift::Haste:return FString::Printf(TEXT("%.3f s"),N);
                case EmberRun::Gift::Ward:return FString::Printf(TEXT("%.0f PŻ"),N);
                case EmberRun::Gift::Talon:return FString::Printf(TEXT("%.2f obr."),N);
                case EmberRun::Gift::Step:return FString::Printf(TEXT("%.2f s"),N);
                case EmberRun::Gift::Sanity:return FString::Printf(TEXT("%.0f%%"),N);
                default:return FString();
            }
        };
        Center(LOCTEXT("ChooseGift","WYBIERZ DAR OTCHŁANI").ToString(),{70,36,820,63},1.95f,Ivory,Large);
        Center(FString::Printf(TEXT("POZIOM %d  ·  KOSZT: JEDEN Z TRZECH DARÓW"),Trial.Level),{80,100,800,30},.94f,Ice);
        float MouseX=0,MouseY=0;
        const int32 Hover=PC->GetMousePosition(MouseX,MouseY)?EmberFlow::Hit(Flow.Page,V,MouseX,MouseY):-1;
        for(int32 I=0;I<EmberFlow::MenuCount(Flow.Page);++I){
            const auto B=EmberFlow::MenuRect(Flow.Page,I);
            const int32 Id=int32(Trial.Choices[I]);
            if(Id<0||Id>=EmberRun::GiftCount)continue;
            const auto Gift=EmberRun::Gift(Id);
            const bool Selected=Flow.Selected==I,Hovered=I==Hover;
            const auto L=DraftLayout(B);const auto Accent=Accents[Id];
            const auto After=GiftPreview(Trial,I);
            Frame(B,Selected);
            // Narrow engraved header; distinct glyph, engraved divider, clear selection.
            Plate(B.X+9,B.Y+9,B.W-18,3,Accent);
            Line(B.X+58,B.Y+12,B.X+58,B.Y+51,Accent);
            Glyph(B.X+33,B.Y+33,Id,17.f,Accent);
            Center(GiftType[Id].ToString(),L.Type,.85f,Accent);
            Center(Gifts[Id],L.Name,1.12f,Ivory);
            Rule(B.X+18,B.Y+97,B.W-36,Accent);
            Center(LOCTEXT("GiftBefore","TERAZ").ToString(),L.BeforeTag,.74f,Muted);
            Center(LOCTEXT("GiftAfter","PO WYBORZE").ToString(),L.AfterTag,.74f,Ice);
            const float Cast=G->RitualCastMultiplier();
            Center(Value(Gift,GiftMetric(Trial,Gift,R->Armament,Cast)),L.BeforeValue,1.03f,Ivory);
            Center(Value(Gift,GiftMetric(After,Gift,R->Armament,Cast)),L.AfterValue,1.07f,Ice);
            Line(B.X+B.W*.5f,B.Y+103,B.X+B.W*.5f,B.Y+149,FLinearColor(.27f,.25f,.21f));
            Center(Effect[Id].ToString(),L.Effect,.80f,Ivory);
            FString ContextLine=Context[Id].ToString();
            FString RankLine=FString::Printf(TEXT("RANGA %d → %d"),Trial.Ranks[Id],After.Ranks[Id]);
            bool CompletesPair=false;
            for(int32 J=0;J<int32(EmberRun::Resonance::Count);++J){
                const auto Pair=EmberRun::Resonance(J);
                if(!Trial.UnlocksResonance(Gift,Pair))continue;
                CompletesPair=true;
                ContextLine=ResonanceEffects[J].ToString();
                RankLine+=FString::Printf(TEXT("  ·  NOWY: %s"),*ResonanceNames[J].ToString());
            }
            if(R->WeaponMastery.CanCredit(R->Armament,Gift)){
                const int32 NextRank=R->WeaponMastery.Level(R->Armament)+1;
                if(!CompletesPair){
                    const TCHAR* RankOne[]={TEXT("PPM: większy wybuch"),TEXT("PPM: trzeci cel"),TEXT("PPM: pięć skupionych"),TEXT("PPM: wybuch 2,7 m"),TEXT("PPM: przebija cel")};
                    const TCHAR* RankTwo[]={TEXT("ŚPM: wybuch 4 m"),TEXT("ŚPM: silniejszy odrzut"),TEXT("ŚPM: zasięg 19 m"),TEXT("ŚPM: większy wybuch"),TEXT("ŚPM: trzeci cel")};
                    ContextLine=(NextRank==1?RankOne:RankTwo)[int32(R->Armament)];
                }
                RankLine+=FString::Printf(TEXT(" · BROŃ %d/2"),NextRank);
            }
            Center(ContextLine,L.Context,.76f,CompletesPair?Ice:Muted);
            Center(RankLine,L.Rank,.80f,CompletesPair?Ice:Accent);
            Plate(L.Action.X,L.Action.Y,L.Action.W,L.Action.H,Selected?FLinearColor(.22f,.055f,.042f,.98f):
                Hovered?FLinearColor(.10f,.085f,.07f,.96f):Slate);
            Rule(L.Action.X,L.Action.Y,L.Action.W,Selected?Ivory:Accent);
            Center(Selected?LOCTEXT("GiftAccept","ENTER / PRZYJMIJ").ToString():LOCTEXT("GiftFocus","WYBIERZ").ToString(),L.Action,.82f,Ivory);
        }
        Center(LOCTEXT("GiftInput","POZOSTAŁE DARY PRZEPADNĄ  /  MYSZ LUB STRZAŁKI + ENTER").ToString(),{120,449,720,34},.88f,Ice);
        return;
    }
    if(Flow.Page==EmberFlow::Screen::Calling){
        using namespace EmberCardUI;
        const FText Roles[]={LOCTEXT("WardenRole","LANCA / KONTROLA"),LOCTEXT("SeerRole","KULA / OBSZAR"),
            LOCTEXT("RevenantRole","GWIAZDA / 19 m"),LOCTEXT("JoannaRole","Kusza i ogar")};
        const FText Lore[]={LOCTEXT("WardenLore","Odrzut lancy +50%"),LOCTEXT("SeerLore","Promień wybuchu 2,8 m"),
            LOCTEXT("RevenantLore","7 poc. / +1,5 PŻ za pok."),LOCTEXT("JoannaLore","Oznacz cel, wezwij Kluskę.")};
        Center(LOCTEXT("ChooseCalling","WYBIERZ POWOŁANIE").ToString(),{70,36,820,63},1.95f,Ivory,Large);
        Center(LOCTEXT("CallingIntro","Cztery odrębne style. Wybór obowiązuje do końca próby.").ToString(),{80,100,800,30},.94f,Ice);
        for(int32 I=0;I<EmberFlow::MenuCount(Flow.Page);++I){
            const auto B=EmberFlow::MenuRect(Flow.Page,I);
            const bool Selected=Flow.Selected==I;
            Frame(B,Selected);
            const auto Accent=Selected?Ivory:Ice;
            const int32 ClassGlyph[]={2,3,4,0};
            Glyph(B.X+B.W*.5f,B.Y+70,ClassGlyph[I],22.f,Accent);
            const auto Preview=CallingPreview(I);
            Center(Roles[I].ToString(),CardSection(B,12,25),.75f,Ice);
            Center(Callings[I],CardSection(B,104,39),1.08f,Ivory);
            if(Preview.Role==EmberRun::Calling::Joanna){
                Center(FString::Printf(TEXT("%.0f PŻ  |  MOC x%.1f"),Preview.MaxHP(),Preview.Power()),
                    CardSection(B,146,29),.9f,Accent);
                Center(FString::Printf(TEXT("UNIK %.2f s  |  PŻ +%.1f"),Preview.Cooldown(),Preview.Leech()),
                    CardSection(B,180,21),.8f,Muted);
            }else{
                const auto Sig=EmberCalling::Weapon(Preview.Role,EmberCalling::StartingFocus(Preview.Role));
                Center(FString::Printf(TEXT("%.0f PŻ  |  %.2f OBR/POC"),Preview.MaxHP(),Preview.Power()*Sig.Damage),
                    CardSection(B,146,29),.9f,Accent);
                Center(FString::Printf(TEXT("STRZ. %.2fs  |  UNIK %.2fs"),EmberCalling::CastInterval(Preview,EmberCalling::StartingFocus(Preview.Role)),Preview.Cooldown()),
                    CardSection(B,180,21),.8f,Muted);
            }
            Center(Lore[I].ToString(),CardSection(B,204,22),.78f,Ivory);
            Center(Selected?LOCTEXT("ClassAccept","ENTER / GRAJ").ToString():LOCTEXT("ClassFocus","WYBIERZ").ToString(),
                CardSection(B,231,25),.8f,Selected?Ivory:Muted);
        }
        Center(LOCTEXT("CallingInput","MYSZ  /  STRZAŁKI  /  ENTER  /  ESC WRÓĆ").ToString(),{120,449,720,34},.88f,Ice);
        return;
    }
    Frame({32,32,418,476},false);Rule(56,62,368,Gold);
    Center(TEXT("EMBER ABYSS"),{56.f,71.f,368.f,42.f},1.6f,Gold,Large);
    const TCHAR* Subtitle=Flow.Page==EmberFlow::Screen::RitualUrn?TEXT("WYBIERZ PAKT / URNA"):Flow.Page==EmberFlow::Screen::RitualCleared?TEXT("RYTUAŁ ZAKOŃCZONY"):Flow.Page==EmberFlow::Screen::VideoConfirm?TEXT("POTWIERDŹ OBRAZ"):Flow.Page==EmberFlow::Screen::Paused?TEXT("PRÓBA WSTRZYMANA"):
        Flow.Page==EmberFlow::Screen::Results?(G->IsRitual()?TEXT("WYNIK RYTUAŁU"):TEXT("OTCHŁAŃ CIĘ POCHŁONĘŁA")):TEXT("USTAWIENIA PC");
    Text(Subtitle,56,117,.85f,Ivory,368);
    float MouseX=0,MouseY=0;const int32 Hover=PC->GetMousePosition(MouseX,MouseY)?EmberFlow::Hit(Flow.Page,V,MouseX,MouseY):-1;
    for(int32 I=0;I<EmberFlow::MenuCount(Flow.Page);++I){
        const auto B=EmberFlow::MenuRect(Flow.Page,I);bool Selected=I==Flow.Selected,Hovered=I==Hover;
        Plate(B.X,B.Y,B.W,B.H,Selected?FLinearColor(.21f,.064f,.052f,.98f):Hovered?FLinearColor(.11f,.10f,.085f,.98f):Slate);
        Plate(B.X,B.Y,3.f,B.H,Selected?Gold:FLinearColor(.23f,.14f,.10f));
        Rule(B.X+3.f,B.Y+B.H-1.f,B.W-3.f,Selected?Gold:Hovered?Muted:FLinearColor(.23f,.14f,.10f));
        Center(G->MenuLabel(EmberFlow::Item(Flow.Page,I),I),B,1.05f,Selected?Ivory:Ice);
    }
    // A real stage and live session data, not a feature list over a render lab.
    Plate(488,322,438,154,Ink);Rule(510,349,394,Gold);
    Text(Flow.Page==EmberFlow::Screen::Results?TEXT("WYNIK PRÓBY"):TEXT("ARENA OTCHŁANI"),510,329,.9f,Gold,394);
    if(G->IsRitual()&&(Flow.Page==EmberFlow::Screen::Results||Flow.Page==EmberFlow::Screen::RitualCleared)){
        Text(G->BookResultText().ToString(),510,358,.9f,Ivory,394);
        Text(G->BookBalanceText().ToString(),510,391,.85f,Ice,394);
        Text(G->BookProgressText().ToString(),510,415,.83f,Muted,394);
        Text(G->RitualNotice(),510,443,.72f,Muted,394);
    }else if(Flow.Page==EmberFlow::Screen::Settings||Flow.Page==EmberFlow::Screen::VideoConfirm){
        int32 ActualW=0,ActualH=0;PC->GetViewportSize(ActualW,ActualH);
        Text(FString::Printf(TEXT("AKTYWNY WIDOK / %d x %d"),ActualW,ActualH),510,360,.9f,Ivory,394);
        if(Flow.Page==EmberFlow::Screen::VideoConfirm){
            Text(TEXT("Brak potwierdzenia cofnie zmiany."),510,393,.95f,Gold,394);
            Text(TEXT("Zachowaj lub ESC, aby cofnac."),510,427,.8f,Muted,394);
        }else{
            Text(TEXT("Wybierz tryb, rozmiar i ZASTOSUJ."),510,393,.9f,Ice,394);
            Text(TEXT("CVAR to odczyt zadanej skali, nie pomiar pikseli."),510,427,.8f,Muted,394);
        }
    }else{
        Text(FString::Printf(TEXT("CZAS %.1f s   /   FALA %d"),G->Age,G->Wave),510,358,1.0f,Ivory,394);
        Text(FString::Printf(TEXT("POKONANI %d   /   ŻYCIE %.0f"),R->Kills,R->Health),510,391,.95f,Ice,394);
        if(Flow.Page==EmberFlow::Screen::Results&&R->LastThreat>=0&&R->LastThreat<EmberEnemyRules::TotalVariantCount)
            Text(FString::Printf(TEXT("Ostatni cios   /   %s   −%.1f PŻ"),Threats[R->LastThreat],R->LastDamage),510,424,.92f,Red,394);
        else if(G->IsRitual())Text(G->RitualNotice(),510,424,.83f,Muted,394);
        else Text(FString::Printf(TEXT("REKORD SESJI %.1f s   /   %d POKONANYCH"),G->GetBest().Seconds,G->GetBest().Kills),510,424,.83f,Muted,394);
    }
    Text(Flow.Page==EmberFlow::Screen::RitualUrn?TEXT("ENTER / PAKT  |  ESC / PORZUĆ RYTUAŁ"):TEXT("MYSZ / STRZAŁKI / ENTER / ESC"),56,477,.78f,Muted,368);
}

#undef LOCTEXT_NAMESPACE
