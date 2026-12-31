#include "EmberArena.h"
#include "GameFramework/PlayerController.h"
#include "GameFramework/GameUserSettings.h"
#include "Engine/Engine.h"
#include "Engine/Canvas.h"
#include "Engine/World.h"
#include "EngineUtils.h"
#include "Kismet/KismetSystemLibrary.h"
#include "Misc/ConfigCacheIni.h"

namespace
{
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
    Sensitivity=FMath::IsFinite(Sensitivity)?FMath::Clamp(Sensitivity,.6f,1.8f):1.f;
    CameraFov=FMath::IsFinite(CameraFov)?FMath::Clamp(CameraFov,85.f,115.f):95.f;
}
void AEmberArenaMode::SaveControls()const
{
    if(!GConfig||GGameUserSettingsIni.IsEmpty())return;
    GConfig->SetFloat(TEXT("EmberInput"),TEXT("Sensitivity"),Sensitivity,GGameUserSettingsIni);
    GConfig->SetFloat(TEXT("EmberInput"),TEXT("HorizontalFov"),CameraFov,GGameUserSettingsIni);
    GConfig->Flush(false,GGameUserSettingsIni);
}
void AEmberArenaMode::ApplyFlowInput(AEmberRunner* Runner)
{
    if(!Runner||BenchmarkCount)return;
    Runner->ApplyControlSettings(Sensitivity,CameraFov);
    Runner->SetFlowActive(CanPlay());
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
    Age=0.f;Wave=1;ActiveWraiths=0;SpawnNumber=0;NextSpawn=1.f;
    Runner->ResetRunState();
}
void AEmberArenaMode::MenuNavigate(int32 Direction){Flow.Move(Direction);}
void AEmberArenaMode::MenuConfirm(){HandleMenu(Flow.Current());}
void AEmberArenaMode::MenuClick()
{
    if(EmberFlow::MenuCount(Flow.Page)==0)return;
    auto* PC=GetWorld()->GetFirstPlayerController();if(!PC)return;
    int32 W=0,H=0;float X=0,Y=0;PC->GetViewportSize(W,H);
    if(!PC->GetMousePosition(X,Y))return;
    const int32 Hit=EmberFlow::Hit(Flow.Page,EmberFlow::Viewport(float(W),float(H)),X,Y);
    if(Hit>=0){Flow.Selected=Hit;HandleMenu(Flow.Current());}
}
void AEmberArenaMode::HandleMenu(EmberFlow::Command Command)
{
    if(BenchmarkCount)return;
    auto* PC=GetWorld()->GetFirstPlayerController();
    auto* Runner=PC?Cast<AEmberRunner>(PC->GetPawn()):nullptr;
    if(!Runner)return;
    const auto Before=Flow.Page;
    const auto Effect=Flow.Apply(Command);
    auto* Settings=UGameUserSettings::GetGameUserSettings();
    switch(Effect){
        case EmberFlow::Effect::ResetRun:
        case EmberFlow::Effect::ResetMenu:ResetArenaRun(Runner);break;
        case EmberFlow::Effect::RecordResult:Best.Record(Age,Runner->Kills);break;
        case EmberFlow::Effect::Quit:UKismetSystemLibrary::QuitGame(this,PC,EQuitPreference::Quit,false);return;
        case EmberFlow::Effect::Sensitivity:Sensitivity=EmberFlow::CycleValue(Sensitivity,EmberFlow::Sensitivities,1);SaveControls();Runner->ApplyControlSettings(Sensitivity,CameraFov);break;
        case EmberFlow::Effect::Fov:CameraFov=EmberFlow::CycleValue(CameraFov,EmberFlow::Fovs,1);SaveControls();Runner->ApplyControlSettings(Sensitivity,CameraFov);break;
        case EmberFlow::Effect::Quality:
            if(Settings){const int32 Q=Settings->GetOverallScalabilityLevel();Settings->SetOverallScalabilityLevel(EmberFlow::NextQuality(Q));Settings->ApplySettings(false);Settings->SaveSettings();}
            break;
        case EmberFlow::Effect::FrameCap:
            if(Settings){Settings->SetFrameRateLimit(EmberFlow::CycleValue(Settings->GetFrameRateLimit(),EmberFlow::FrameCaps,1));Settings->ApplyNonResolutionSettings();Settings->SaveSettings();}
            break;
        case EmberFlow::Effect::VSync:
            if(Settings){Settings->SetVSyncEnabled(!Settings->IsVSyncEnabled());Settings->ApplyNonResolutionSettings();Settings->SaveSettings();}
            break;
        default:break;
    }
    if(Before!=Flow.Page||Effect==EmberFlow::Effect::ResetRun||Effect==EmberFlow::Effect::ResetMenu||Effect==EmberFlow::Effect::Quality||Effect==EmberFlow::Effect::FrameCap||Effect==EmberFlow::Effect::VSync)ApplyFlowInput(Runner);
}
FString AEmberArenaMode::MenuLabel(EmberFlow::Command Command)const
{
    const auto* Settings=UGameUserSettings::GetGameUserSettings();
    switch(Command){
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
    const FLinearColor Ink(.018f,.012f,.022f,.92f),Slate(.075f,.045f,.058f,.96f);
    const FLinearColor Gold(.92f,.58f,.26f),Ivory(.96f,.9f,.8f),Ice(.42f,.82f,.83f),Muted(.65f,.64f,.65f);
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
    if(Flow.Page==EmberFlow::Screen::Running){
        Plate(18,18,262,76,Ink);Rule(30,48,238,Gold);
        Text(FString::Printf(TEXT("%.1f s   /   FALA %d"),G->Age,G->Wave),30,24,1.1f,Gold,238);
        Text(FString::Printf(TEXT("ŻYCIE %.0f/100"),R->Health),30,55,.9f,Ivory,238);
        Plate(30,78,238,5,Slate);Plate(30,78,238*FMath::Clamp(R->Health/100.f,0.f,1.f),5,Ice);
        Plate(694,18,248,76,Ink);Rule(706,48,224,Gold);
        Text(FString::Printf(TEXT("POKONANI %d"),R->Kills),706,25,1.1f,Gold,224);
        Text(FString::Printf(TEXT("WROGOWIE %d"),G->ActiveWraiths),706,55,.9f,Ivory,224);
        DrawLine(V.X(473),V.Y(270),V.X(478),V.Y(270),Ivory,1.4f*V.Scale);
        DrawLine(V.X(482),V.Y(270),V.X(487),V.Y(270),Ivory,1.4f*V.Scale);
        DrawLine(V.X(480),V.Y(263),V.X(480),V.Y(268),Ivory,1.4f*V.Scale);
        DrawLine(V.X(480),V.Y(272),V.X(480),V.Y(277),Ivory,1.4f*V.Scale);
        Text(TEXT("WASD  /  LPM: IMPULS  /  SPACJA: SKOK  /  ESC: PAUZA"),22,508,.78f,Muted,910);
        return;
    }
    DrawRect(FLinearColor(.012f,.01f,.018f,.52f),0,0,float(Canvas->SizeX),float(Canvas->SizeY));
    Plate(32,32,418,476,Ink);Rule(56,62,368,Gold);
    Center(TEXT("EMBER ABYSS"),{56.f,71.f,368.f,42.f},1.6f,Gold,Large);
    const TCHAR* Subtitle=Flow.Page==EmberFlow::Screen::Main?TEXT("OTCHŁAŃ / ARENA PRZETRWANIA"):
        Flow.Page==EmberFlow::Screen::Paused?TEXT("PRÓBA WSTRZYMANA"):
        Flow.Page==EmberFlow::Screen::Results?TEXT("OTCHŁAŃ CIĘ POCHŁONĘŁA"):TEXT("USTAWIENIA PC");
    Text(Subtitle,56,117,.85f,Ivory,368);
    float MouseX=0,MouseY=0;const int32 Hover=PC->GetMousePosition(MouseX,MouseY)?EmberFlow::Hit(Flow.Page,V,MouseX,MouseY):-1;
    for(int32 I=0;I<EmberFlow::MenuCount(Flow.Page);++I){
        const auto B=EmberFlow::MenuRect(Flow.Page,I);bool Selected=I==Flow.Selected,Hovered=I==Hover;
        Plate(B.X,B.Y,B.W,B.H,Selected?FLinearColor(.24f,.105f,.055f,.98f):Hovered?FLinearColor(.14f,.09f,.07f,.98f):Slate);
        Plate(B.X,B.Y,3.f,B.H,Selected?Gold:FLinearColor(.23f,.14f,.10f));
        Rule(B.X+3.f,B.Y+B.H-1.f,B.W-3.f,Selected?Gold:Hovered?Muted:FLinearColor(.23f,.14f,.10f));
        Center(G->MenuLabel(EmberFlow::Item(Flow.Page,I)),B,1.05f,Selected?Gold:Ivory);
    }
    // A real stage and live session data, not a feature list over a render lab.
    Plate(488,322,438,154,Ink);Rule(510,349,394,Gold);
    Text(Flow.Page==EmberFlow::Screen::Results?TEXT("WYNIK PRÓBY"):TEXT("ARENA OTCHŁANI"),510,329,.9f,Gold,394);
    if(Flow.Page==EmberFlow::Screen::Main||Flow.Page==EmberFlow::Screen::Settings){
        Text(TEXT("Przetrwaj kolejne fale. Unikaj okrążenia."),510,360,.9f,Ivory,394);
        Text(FString::Printf(TEXT("REKORD SESJI  %.1f s  /  POKONANI %d"),G->GetBest().Seconds,G->GetBest().Kills),510,393,.95f,Ice,394);
        Text(Flow.Page==EmberFlow::Screen::Settings?TEXT("Wartości stosowane i zapisywane lokalnie."):TEXT("Rekord dotyczy zakończonych prób tej sesji."),510,427,.8f,Muted,394);
    }else{
        Text(FString::Printf(TEXT("CZAS %.1f s   /   FALA %d"),G->Age,G->Wave),510,358,1.0f,Ivory,394);
        Text(FString::Printf(TEXT("POKONANI %d   /   ŻYCIE %.0f"),R->Kills,R->Health),510,391,.95f,Ice,394);
        Text(FString::Printf(TEXT("REKORD SESJI %.1f s   /   %d POKONANYCH"),G->GetBest().Seconds,G->GetBest().Kills),510,424,.83f,Muted,394);
    }
    Text(TEXT("MYSZ / STRZAŁKI / ENTER / ESC"),56,477,.78f,Muted,368);
}
