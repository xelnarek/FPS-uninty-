#include "EmberArena.h"
#include "GameFramework/PlayerController.h"
#include "GameFramework/GameUserSettings.h"
#include "Engine/Engine.h"
#include "HAL/PlatformTime.h"
#include "Engine/Canvas.h"
#include "Engine/World.h"
#include "EngineUtils.h"
#include "Kismet/KismetSystemLibrary.h"
#include "Kismet/GameplayStatics.h"
#include "Misc/ConfigCacheIni.h"

namespace
{
const TCHAR* Threats[]={TEXT("Rycerz"),TEXT("Paszcza"),TEXT("Wyrocznia"),TEXT("Kapłan Dzwonu"),TEXT("Odłamek"),TEXT("Golem Żaru"),TEXT("Widmo Popiołu")};
static_assert(sizeof(Threats)/sizeof(Threats[0])==EmberEnemyRules::VariantCount,"Missing death threat label");
const TCHAR* Callings[]={TEXT("STRAŻNIK DZWONU"),TEXT("WIDZĄCA"),TEXT("POWRACAJĄCY"),TEXT("JOANNA Z RODU DARK")};
const TCHAR* Gifts[]={TEXT("KREW ŻĄDA SPŁATY"),TEXT("GORĄCZKA ZEGARA"),TEXT("SKÓRA KATEDRY"),
    TEXT("ZĄB GŁĘBIN"),TEXT("KROK W CIENIU"),TEXT("CISZA W GŁOWIE")};
const TCHAR* Promises[]={TEXT("Zabójstwa przywracają życie. Powracający odzyskuje go więcej."),
    TEXT("Skraca odstęp między kolejnymi salwami."),
    TEXT("Maksymalne i bieżące życie rosną o 18; Strażnik zyskuje 22."),
    TEXT("Moc pocisków rośnie o 0,20; Widząca otrzymuje 0,27."),
    TEXT("Skraca czas odnowienia uniku."),
    TEXT("Wybór zeruje obłęd. Zabójstwa obniżają go mocniej.")};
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
    if(bNativeSmoke||(Tempo!=1.f&&Tempo!=1.1f&&Tempo!=1.2f))Tempo=1.f;
    Volume=FMath::IsFinite(Volume)?FMath::Clamp(Volume,0.f,1.f):.7f;
    Sensitivity=FMath::IsFinite(Sensitivity)?FMath::Clamp(Sensitivity,.6f,1.8f):1.f;
    CameraFov=FMath::IsFinite(CameraFov)?FMath::Clamp(CameraFov,85.f,115.f):95.f;
}
void AEmberArenaMode::SaveControls()const
{
    if(!GConfig||GGameUserSettingsIni.IsEmpty())return;
    GConfig->SetFloat(TEXT("EmberInput"),TEXT("Sensitivity"),Sensitivity,GGameUserSettingsIni);
    GConfig->SetFloat(TEXT("EmberInput"),TEXT("HorizontalFov"),CameraFov,GGameUserSettingsIni);
    GConfig->SetFloat(TEXT("EmberInput"),TEXT("Volume"),Volume,GGameUserSettingsIni);
    GConfig->SetFloat(TEXT("EmberInput"),TEXT("Tempo"),Tempo,GGameUserSettingsIni);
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
void AEmberArenaMode::CancelResolution()
{
    if(ConfirmUntil==0)return;
    ConfirmUntil=0;
    if(auto* Settings=UGameUserSettings::GetGameUserSettings()){
        Settings->RevertVideoMode();
        Settings->ApplyResolutionSettings(false);
    }
}

void AEmberArenaMode::SwitchResolution()
{
    auto* Settings=UGameUserSettings::GetGameUserSettings();
    if(!Settings)return;
    if(ConfirmUntil>0){
        Settings->ConfirmVideoMode();
        Settings->SaveSettings();
        ConfirmUntil=0;
        return;
    }
    const FIntPoint Current=Settings->GetScreenResolution();
    const FIntPoint Desktop=Settings->GetDesktopResolution();
    if(Desktop.X<=0||Desktop.Y<=0)return;
    TArray<FIntPoint> Modes;
    UKismetSystemLibrary::GetSupportedFullscreenResolutions(Modes);
    Modes.RemoveAll([Desktop](const FIntPoint& Size){
        if(Size.X<1280||Size.Y<720||Size.X>Desktop.X||Size.Y>Desktop.Y)return true;
        return FMath::Abs(float(Size.X)/Size.Y-float(Desktop.X)/Desktop.Y)>.02f;
    });
    Modes.AddUnique(Desktop);
    Modes.Sort([](const FIntPoint& A,const FIntPoint& B){return A.X==B.X?A.Y<B.Y:A.X<B.X;});
    const int32 At=Modes.IndexOfByKey(Current);
    const auto Next=At==INDEX_NONE?Desktop:Modes[(At+1)%Modes.Num()];
    if(Next.X<=0||Next.Y<=0||Next==Current)return;
    Settings->ConfirmVideoMode();
    Settings->SetScreenResolution(Next);
    Settings->SetFullscreenMode(Next==Desktop?EWindowMode::WindowedFullscreen:EWindowMode::Fullscreen);
    Settings->ApplyResolutionSettings(false);
    ConfirmUntil=FPlatformTime::Seconds()+15.;
}

void AEmberArenaMode::HandleMenu(EmberFlow::Command Command)
{
    if(BenchmarkCount)return;
    auto* PC=GetWorld()->GetFirstPlayerController();
    auto* Runner=PC?Cast<AEmberRunner>(PC->GetPawn()):nullptr;
    if(!Runner)return;
    if(ConfirmUntil>0&&Command!=EmberFlow::Command::Resolution){
        CancelResolution();
        if(Command==EmberFlow::Command::Escape)return;
    }
    const auto Before=Flow.Page;
    const int32 Pick=Flow.Selected;
    const auto Effect=Flow.Apply(Command);
    if(Before==EmberFlow::Screen::Intro&&Before!=Flow.Page){Runner->SetIntroCamera(1.f);UE_LOG(LogTemp,Display,TEXT("EMBER INTRO END at %.2f sec"),IntroTime);}
    if(Command!=EmberFlow::Command::Finish&&Command!=EmberFlow::Command::LevelUp&&
        (Before!=Flow.Page||Effect!=EmberFlow::Effect::None))Cue(TEXT("Select"),nullptr,.35f);
    auto* Settings=UGameUserSettings::GetGameUserSettings();
    switch(Effect){
        case EmberFlow::Effect::Resolution:SwitchResolution();break;
        case EmberFlow::Effect::RenderScale:
            if(Settings){
                float Normalized=0,Value=0,Low=0,High=0;
                Settings->GetResolutionScaleInformationEx(Normalized,Value,Low,High);
                Settings->SetResolutionScaleValueEx(EmberFlow::NextScale(Value,Low,High));
                Settings->ApplyNonResolutionSettings();Settings->SaveSettings();
            }
            break;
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
            Runner->Trial.Choose(Pick);
            Runner->Health+=Runner->Trial.MaxHP()-MaxBefore;
            break;
        }
        case EmberFlow::Effect::ResetRun:
            if(Before==EmberFlow::Screen::Calling)Runner->Trial.Role=EmberRun::Calling(Pick);
            ResetArenaRun(Runner);break;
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
FString AEmberArenaMode::MenuLabel(EmberFlow::Command Command,int32 Index)const
{
    auto* Settings=UGameUserSettings::GetGameUserSettings();
    switch(Command){
        case EmberFlow::Command::Resolution:{
            if(!Settings)return TEXT("ROZDZIELCZOŚĆ / N/D");
            const FIntPoint Size=Settings->GetScreenResolution();
            if(ConfirmUntil>0)return FString::Printf(TEXT("ZACHOWAJ %d x %d ?  [%d s]"),Size.X,Size.Y,FMath::CeilToInt32(ConfirmUntil-FPlatformTime::Seconds()));
            return FString::Printf(TEXT("ROZDZIELCZOŚĆ / %d x %d"),Size.X,Size.Y);
        }
        case EmberFlow::Command::RenderScale:{
            if(!Settings)return TEXT("SKALA TSR / N/D");
            float Normalized=0,Value=0,Low=0,High=0;
            Settings->GetResolutionScaleInformationEx(Normalized,Value,Low,High);
            return FString::Printf(TEXT("SKALA TSR / %.0f%%"),Value);
        }
        case EmberFlow::Command::Tempo:return FString::Printf(TEXT("TEMPO WALKI / %.0f%%"),100.f*Tempo);
        case EmberFlow::Command::Volume:return FString::Printf(TEXT("DŹWIĘK / %.0f%%"),100.f*Volume);
        case EmberFlow::Command::Choose:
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
    const FLinearColor Red(.94f,.19f,.095f);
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
        if(R->DamageFlash>0)DrawRect(FLinearColor(.6f,.015f,.005f,R->DamageFlash*.65f),0,0,float(Canvas->SizeX),float(Canvas->SizeY));
        if(R->DamageFlash>0&&R->LastThreat>=0){
            const float Bearing=FMath::DegreesToRadians(R->DamageBearing-float(PC->GetControlRotation().Yaw)-90.f);
            const FLinearColor Signal(1,.08f,.025f,FMath::Min(1.f,R->DamageFlash*4.f));
            for(int32 I=-5;I<5;++I){
                const float A=Bearing+I*.052f,B=A+.052f;
                DrawLine(V.X(480+78*FMath::Cos(A)),V.Y(270+78*FMath::Sin(A)),
                    V.X(480+78*FMath::Cos(B)),V.Y(270+78*FMath::Sin(B)),Signal,3.f*V.Scale);
            }
        }
        Plate(18,18,262,76,Ink);Rule(30,48,238,Gold);
        Text(FString::Printf(TEXT("%.1f s   /   FALA %d"),G->Age,G->Wave),30,24,1.1f,Gold,238);
        Text(FString::Printf(TEXT("ŻYCIE %.0f/%.0f"),R->Health,Trial.MaxHP()),30,55,.9f,Ivory,238);
        Plate(30,78,238,5,Slate);Plate(30,78,238*FMath::Clamp(R->Health/Trial.MaxHP(),0.f,1.f),5,Ice);
        Plate(694,18,248,76,Ink);Rule(706,48,224,Gold);
        Text(FString::Printf(TEXT("POKONANI %d"),R->Kills),706,25,1.1f,Gold,224);
        Text(FString::Printf(TEXT("WROGOWIE %d   /   SERIA %d"),G->ActiveWraiths,Trial.Combo),706,55,.9f,Ivory,224);
        Plate(18,96,262,53,Ink);
        Text(FString::Printf(TEXT("POZIOM %d    /    ECHA %d / %d"),Trial.Level,Trial.XP,Trial.Goal()),30,99,.82f,Gold,238);
        Plate(30,119,238,3,Slate);Plate(30,119,238.f*Trial.XP/Trial.Goal(),3,Gold);
        Text(FString::Printf(TEXT("OBŁĘD %.0f%%   %s"),Trial.Dread,Trial.Dread>=75?TEXT("RANY +25%"):TEXT("")),30,125,.78f,Trial.Dread>=75?Red:Muted,238);
        Plate(694,96,248,32,Ink);
        Text(Trial.Riposte>0?TEXT("RIPOSTA   +35%"):Trial.Recharge<=0?TEXT("UNIK GOTOWY"):
            FString::Printf(TEXT("UNIK   %.1f s"),Trial.Recharge),706,101,.82f,Ice,224);
        if(Trial.Combo>=5)Center(TEXT("SZAŁ  +25%"),{392,40,176,32},1.f,Red);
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
        Text(Points>0?FString::Printf(TEXT("TAB   /   ROZWÓJ   +%d"),Points):FString(TEXT("TAB   /   ROZWÓJ")),
            22,474,.88f,Points>0?Gold:Muted,300);
        const TCHAR* Weapons[]={TEXT("KULA  /  WYBUCH"),TEXT("LANCA  /  PRZEBICIE"),TEXT("GWIAZDA  /  SALWA")};
        const TCHAR* Bolts[]={TEXT("KUSZA  /  ŻAR"),TEXT("KUSZA  /  CIERŃ"),TEXT("KUSZA  /  RÓJ")};
        if(R->IsJoanna()){
            const auto& Hunt=R->Hunt;
            const bool Open=Hunt.OpenLeft>0&&R->Exposed.IsValid()&&R->Exposed->Alive();
            const bool Mark=Hunt.MarkLeft>0&&R->Marked.IsValid()&&R->Marked->Alive();
            const FString Hint=Open?FString::Printf(TEXT("BEŁT +75%%   %.1f s"),Hunt.OpenLeft):
                R->Pursued.IsValid()?FString(TEXT("KLUSKA W POGONI")):
                Hunt.ReadyIn>0?FString::Printf(TEXT("KLUSKA   %.1f s"),Hunt.ReadyIn):
                Mark?FString(TEXT("E   /   BIERZ GO, KLUSKA!")):FString(TEXT("E   /   TRAF CEL KUSZĄ"));
            Plate(694,433,248,34,Ink);
            Center(Hint,{694,433,248,34},.88f,Open||Mark?Gold:Ivory);
            const auto* Target=Open?R->Exposed.Get():Mark?R->Marked.Get():nullptr;
            if(Target){
                const FVector Pin=Project(Target->GetActorLocation()+FVector(0,0,115));
                if(Pin.Z>0)DrawLine(Pin.X-6*V.Scale,Pin.Y,Pin.X+6*V.Scale,Pin.Y,Open?Red:Gold,3*V.Scale);
            }
        }
        Plate(694,473,248,44,Ink);
        Center(FString::Printf(TEXT("Q   /   %s"),(R->IsJoanna()?Bolts:Weapons)[int32(R->Form)]),{694,473,248,44},.96f,Gold);
        Text(TEXT("WASD   /   LPM  STRZAŁ   /   F  UNIK   /   SPACJA  SKOK   /   ESC  PAUZA"),22,502,.78f,Muted,646);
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
    if(Flow.Page==EmberFlow::Screen::Main){
        const float Clock=float(FPlatformTime::Seconds());
        const float Breath=.5f+.5f*FMath::Sin(Clock*.82f);
        // Keep the 3D arena visible, but give the menu a controlled dark reading area.
        for(int32 I=0;I<80;++I){
            const float Alpha=.94f*(1.f-FMath::SmoothStep(26.f,78.f,float(I)));
            Plate(I*9.f,0,9.3f,540,FLinearColor(.009f,.006f,.013f,Alpha));
        }
        Plate(42,36,397,462,FLinearColor(.006f,.004f,.009f,.58f));
        Plate(55,58,2,414,FLinearColor(.56f,.31f,.16f,.48f));
        Plate(423,58,2,414,FLinearColor(.22f,.15f,.12f,.42f));
        Rule(56,58,368,FLinearColor(.62f,.35f,.17f,.72f));
        Rule(56,472,368,Slate);

        // A slow eclipse seal fills the otherwise empty half of the title screen.
        // It is intentionally a HUD-only ornament and never adds gameplay actors.
        const float Cx=706.f,Cy=236.f;
        for(int32 I=0;I<128;++I){
            const float A0=2.f*PI*I/128.f+Clock*.018f;
            const float A1=2.f*PI*(I+1)/128.f+Clock*.018f;
            const float Radius=136.f+3.f*FMath::Sin(Clock*.55f+I*.11f);
            const FLinearColor Ring(.68f,.34f,.16f,.16f+.08f*Breath);
            DrawLine(V.X(Cx+Radius*FMath::Cos(A0)),V.Y(Cy+Radius*FMath::Sin(A0)),
                V.X(Cx+Radius*FMath::Cos(A1)),V.Y(Cy+Radius*FMath::Sin(A1)),Ring,1.25f*V.Scale);
            if(I%4==0){
                const float Inner=I%16==0?Radius-15.f:Radius-7.f;
                DrawLine(V.X(Cx+Inner*FMath::Cos(A0)),V.Y(Cy+Inner*FMath::Sin(A0)),
                    V.X(Cx+(Radius+2.f)*FMath::Cos(A0)),V.Y(Cy+(Radius+2.f)*FMath::Sin(A0)),
                    FLinearColor(.86f,.47f,.22f,I%16==0?.62f:.30f),I%16==0?2.f*V.Scale:1.f*V.Scale);
            }
        }
        for(int32 Ring=0;Ring<2;++Ring){
            const float Radius=101.f-Ring*22.f;
            const float Rotation=Clock*(Ring==0?.035f:-.052f);
            for(int32 I=0;I<72;++I){
                const float A0=2.f*PI*I/72.f+Rotation;
                const float A1=2.f*PI*(I+1)/72.f+Rotation;
                DrawLine(V.X(Cx+Radius*FMath::Cos(A0)),V.Y(Cy+Radius*FMath::Sin(A0)),
                    V.X(Cx+Radius*FMath::Cos(A1)),V.Y(Cy+Radius*FMath::Sin(A1)),
                    FLinearColor(.42f,.66f,.66f,Ring==0?.18f:.12f),1.f*V.Scale);
            }
        }
        Seal(Cx,Cy,53,3,FLinearColor(.78f,.43f,.20f,.52f));
        for(int32 I=0;I<5;++I){
            const float A=Clock*(.16f+.025f*I)+I*2.f*PI/5.f;
            const float Radius=116.f+6.f*FMath::Sin(Clock*.8f+I);
            const float X=Cx+Radius*FMath::Cos(A),Y=Cy+Radius*FMath::Sin(A);
            Plate(X-1.6f,Y-1.6f,3.2f,3.2f,FLinearColor(.92f,.56f,.26f,.35f+.35f*Breath));
        }
        Text(TEXT("PIERWSZA NOC"),578,70,.76f,Muted,256);
        Center(TEXT("DZWON  /  OTCHŁAŃ  /  ECHA"),{535,389,342,25},.78f,Muted);

        Seal(93,87,23,3,Gold);
        Text(TEXT("KATEDRA POD MORZEM"),134,79,.87f,Muted,264);
        Text(TEXT("EMBER ABYSS"),66,123,2.4f,Ivory,390,Large);
        Text(TEXT("PRÓBA PRZETRWANIA  /  JEDEN Z DZWONÓW JUŻ PĘKŁ"),69,174,.67f,Muted,352);
        Rule(69,193,307,FLinearColor(.72f,.42f,.21f,.82f));

        for(int32 I=0;I<3;++I){
            const auto Box=EmberFlow::MenuRect(Flow.Page,I);
            const bool Active=Flow.Selected==I;
            const FLinearColor Fill=Active
                ?FLinearColor(.20f,.067f,.028f,.88f+.05f*Breath)
                :FLinearColor(.018f,.012f,.018f,.72f);
            Plate(Box.X,Box.Y,Box.W,Box.H,Fill);
            Rule(Box.X,Box.Y,Box.W,Active?FLinearColor(.90f,.54f,.25f,.76f):FLinearColor(.24f,.17f,.14f,.38f));
            Rule(Box.X,Box.Y+Box.H-1.f,Box.W,Active?Gold:Slate);
            Plate(Box.X,Box.Y,Active?3.f:1.f,Box.H,Active?Gold:FLinearColor(.30f,.20f,.16f,.55f));
            if(Active){
                Seal(Box.X+24,Box.Y+22,8,4,Gold);
                Plate(Box.X+Box.W-5,Box.Y+8,2,Box.H-16,FLinearColor(.75f,.39f,.17f,.55f));
            }else{
                Plate(Box.X+20,Box.Y+20,4,4,FLinearColor(.42f,.35f,.30f,.65f));
            }
            Text(G->MenuLabel(EmberFlow::Item(Flow.Page,I),I),Box.X+46,Box.Y+11,1.06f,Active?Gold:Ivory,Box.W-76);
            Text(FString::Printf(TEXT("0%d"),I+1),Box.X+Box.W-28,Box.Y+13,.72f,Active?Gold:Muted,20);
        }
        Rule(69,438,307,Slate);
        Text(FString::Printf(TEXT("REKORD SESJI    %.1f s   /   %d POKONANYCH"),G->GetBest().Seconds,G->GetBest().Kills),69,454,.86f,Ice,336);
        Text(TEXT("STRZAŁKI   /   ENTER   /   MYSZ"),69,489,.73f,Muted,310);

        Plate(518,424,410,64,FLinearColor(.006f,.004f,.009f,.66f));
        Rule(538,444,370,FLinearColor(.58f,.32f,.16f,.58f));
        Text(TEXT("ARENA OTCHŁANI  /  PC"),538,430,.73f,Gold,370);
        Text(TEXT("PROMIEŃ 52 m   /   7 RODZAJÓW ZAGROŻEŃ"),538,451,.84f,Ivory,370);
        Text(TEXT("LUMEN   /   VIRTUAL SHADOW MAPS   /   TSR"),538,472,.69f,Muted,370);
        return;
    }
    DrawRect(FLinearColor(.012f,.01f,.018f,.62f),0,0,float(Canvas->SizeX),float(Canvas->SizeY));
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
            Plate(B.X,B.Y,B.W,B.H,Active?FLinearColor(.11f,.039f,.028f,.97f):Ink);
            Rule(B.X,B.Y,B.W,Active?Gold:Slate);
            Center(Names[I],{B.X,B.Y+12,B.W,34},1.18f,Active?Gold:Ivory);
            for(int32 J=0;J<3;++J){
                const float Y=B.Y+81+J*58;
                if(J<2)Plate(B.X+26,Y+12,1,34,J<Rank?Gold:Muted);
                const auto Tint=J<Rank?Gold:J==Rank&&Trial.Points()?Ice:Muted;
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
    if(Flow.Page==EmberFlow::Screen::Calling||Flow.Page==EmberFlow::Screen::Draft){
        const bool IsClass=Flow.Page==EmberFlow::Screen::Calling;
        const TCHAR* Lore[]={TEXT("Milczenie jest moją zbroją."),TEXT("Widziałam dno przed potopem."),TEXT("Grób nie pamięta mojego imienia."),TEXT("Kluska, zostaw tę kość!")};
        const TCHAR* Stats[]={TEXT("140 PŻ   /   młot i ciężkie uderzenie"),TEXT("84 PŻ   /   berło i mocniejsze pociski"),TEXT("108 PŻ   /   sierp i leczenie za zabójstwa"),TEXT("102 PŻ   /   kusza, Kluska i oznaczanie celu")};
        const TCHAR* Talent[]={TEXT("Wytrzymuje więcej i kontruje ataki."),TEXT("Wzmacnia każdy pocisk berła."),TEXT("Odzyskuje życie za każde zabójstwo."),TEXT("Kluska ściga i odsłania wybrany cel.")};
        Center(IsClass?TEXT("KTO USŁYSZAŁ DZWON?"):TEXT("WYBIERZ PAKT"),{70,44,820,58},1.95f,Ivory,Large);
        Center(IsClass?FString(TEXT("Unik w chwili ataku daje ripostę.")):
            FString::Printf(TEXT("POZIOM %d   /   Jeden dar do końca próby"),Trial.Level),{80,100,800,30},.94f,Gold);
        for(int32 I=0;I<EmberFlow::MenuCount(Flow.Page);++I){
            const auto B=EmberFlow::MenuRect(Flow.Page,I);
            const int32 Id=IsClass?I:int32(Trial.Choices[I]);
            const bool Selected=Flow.Selected==I;
            if(IsClass){
                const FLinearColor Accent=Selected?Gold:Muted;
                Plate(B.X,B.Y,B.W,B.H,Selected?FLinearColor(.115f,.04f,.035f,.97f):Ink);
                Rule(B.X,B.Y,B.W,Accent);
                Rule(B.X,B.Y+B.H-2,B.W,Accent);
                Seal(B.X+B.W/2,B.Y+66,35,3+Id,Accent);
                Center(Callings[I],{B.X,B.Y+118,B.W,36},1.13f,Selected?Gold:Ivory);
                Center(Stats[I],{B.X,B.Y+157,B.W,30},.92f,Ice);
                Center(Talent[I],{B.X,B.Y+189,B.W,28},.88f,Ivory);
                Center(Lore[I],{B.X,B.Y+222,B.W,28},.78f,Accent);
                continue;
            }

            const auto GiftKind=EmberRun::Gift(Id);
            const int32 Rarity=Trial.GiftRarity(GiftKind);
            const TCHAR* RarityNames[]={TEXT("ZWYKŁA"),TEXT("RZADKA"),TEXT("EPICKA"),TEXT("LEGENDARNA")};
            const FLinearColor RarityColors[]={
                FLinearColor(.57f,.62f,.66f),FLinearColor(.18f,.72f,.91f),
                FLinearColor(.67f,.33f,.98f),FLinearColor(1.f,.67f,.16f)
            };
            const FLinearColor Accent=RarityColors[Rarity];
            const float CX=B.X+B.W*.5f,CY=B.Y+71.f;
            const FLinearColor CardFill=Selected
                ?FLinearColor(.11f,.045f,.035f,.98f)
                :FLinearColor(.018f,.015f,.024f,.96f);
            Plate(B.X,B.Y,B.W,B.H,CardFill);
            Plate(B.X,B.Y,B.W,4.f,Accent);
            Plate(B.X,B.Y+4.f,3.f,B.H-8.f,Selected?Gold:Accent*.72f);
            Rule(B.X+4.f,B.Y+B.H-2.f,B.W-4.f,Accent*.88f);
            Text(RarityNames[Rarity],B.X+17.f,B.Y+12.f,.72f,Accent,B.W-34.f);
            Text(FString::Printf(TEXT("DAR  /  0%d"),I+1),B.X+B.W-82.f,B.Y+12.f,.68f,Muted,65.f);
            Seal(CX,CY,29.f,4+Id,Accent);
            auto IconLine=[&](float X1,float Y1,float X2,float Y2){
                DrawLine(V.X(X1),V.Y(Y1),V.X(X2),V.Y(Y2),Accent,2.7f*V.Scale);
            };
            // Six distinct hand-drawn glyphs; no extra texture assets or paid art.
            switch(GiftKind){
                case EmberRun::Gift::Blood:
                    IconLine(CX,CY-19,CX-13,CY+1);IconLine(CX-13,CY+1,CX,CY+19);
                    IconLine(CX,CY+19,CX+13,CY+1);IconLine(CX+13,CY+1,CX,CY-19);
                    IconLine(CX-7,CY+3,CX+7,CY+3);break;
                case EmberRun::Gift::Haste:
                    IconLine(CX+4,CY-20,CX-9,CY+1);IconLine(CX-9,CY+1,CX+2,CY+1);
                    IconLine(CX+2,CY+1,CX-4,CY+20);IconLine(CX-4,CY+20,CX+12,CY-4);
                    break;
                case EmberRun::Gift::Ward:
                    IconLine(CX,CY-20,CX+17,CY-10);IconLine(CX+17,CY-10,CX+14,CY+8);
                    IconLine(CX+14,CY+8,CX,CY+20);IconLine(CX,CY+20,CX-14,CY+8);
                    IconLine(CX-14,CY+8,CX-17,CY-10);IconLine(CX-17,CY-10,CX,CY-20);break;
                case EmberRun::Gift::Talon:
                    for(int32 K=-1;K<=1;++K){
                        const float X=CX+K*9.f;
                        IconLine(X-5,CY-16,X+5,CY-2);
                        IconLine(X+5,CY-2,X+K*6.f,CY+17);
                    }break;
                case EmberRun::Gift::Step:
                    IconLine(CX-17,CY-12,CX-4,CY);IconLine(CX-4,CY,CX-17,CY+12);
                    IconLine(CX+4,CY-12,CX+17,CY);IconLine(CX+17,CY,CX+4,CY+12);
                    break;
                case EmberRun::Gift::Sanity:
                    IconLine(CX-19,CY,CX-8,CY-11);IconLine(CX-8,CY-11,CX+8,CY-11);
                    IconLine(CX+8,CY-11,CX+19,CY);IconLine(CX+19,CY,CX+8,CY+11);
                    IconLine(CX+8,CY+11,CX-8,CY+11);IconLine(CX-8,CY+11,CX-19,CY);
                    Seal(CX,CY,7.f,4,Accent);
                    break;
                default:break;
            }
            Center(Gifts[Id],{B.X+8.f,B.Y+111.f,B.W-16.f,34.f},1.05f,Selected?Gold:Ivory);
            const int32 NextRank=Trial.Ranks[Id]+1;
            Center(FString::Printf(TEXT("RANGA  %d  →  %d"),Trial.Ranks[Id],NextRank),
                {B.X+8.f,B.Y+148.f,B.W-16.f,24.f},.83f,Ice);
            Center(Promises[Id],{B.X+14.f,B.Y+174.f,B.W-28.f,43.f},.82f,Ivory);
            const bool Synergy=Trial.GiftSynergy(GiftKind);
            const TCHAR* SynergyNames[]={
                TEXT("POWRACAJĄCY  /  KRWIOŻERCZA PRZEWAGA"),
                TEXT("JOANNA  /  SZYBSZY RYTM KUSZY"),
                TEXT("STRAŻNIK  /  WZMOCNIONA ZBROJA"),
                TEXT("WIDZĄCA  /  MOCNIEJSZE UDERZENIE"),
                TEXT("ŚCIEŻKA UNIKU  /  CZAS ODNOWIENIA"),
                TEXT("SPOKÓJ  /  KONTROLA OBŁĘDU")
            };
            Center(Synergy?SynergyNames[Id]:TEXT("BEZPOŚREDNIA PREMIA DO STATYSTYK"),
                {B.X+10.f,B.Y+216.f,B.W-20.f,22.f},.68f,Synergy?Accent:Muted);
            if(Selected){
                Plate(B.X+18.f,B.Y+B.H-31.f,B.W-36.f,1.5f,Gold);
                Center(TEXT("ENTER  /  WYBIERZ PAKT"),{B.X+6.f,B.Y+B.H-28.f,B.W-12.f,22.f},.72f,Gold);
            }else{
                Center(TEXT("WYBIERZ, ABY POZNAĆ PAKT"),{B.X+6.f,B.Y+B.H-28.f,B.W-12.f,22.f},.66f,Muted);
            }
        }
        Center(IsClass?TEXT("STRZAŁKI   /   ENTER  WYBIERZ   /   ESC  WRÓĆ"):TEXT("WALKA WSTRZYMANA   /   STRZAŁKI I ENTER"),
            {120,449,720,34},.88f,Ivory);
        return;
    }
    Plate(32,32,418,476,Ink);Rule(56,62,368,Gold);
    Center(TEXT("EMBER ABYSS"),{56.f,71.f,368.f,42.f},1.6f,Gold,Large);
    const TCHAR* Subtitle=Flow.Page==EmberFlow::Screen::Paused?TEXT("PRÓBA WSTRZYMANA"):
        Flow.Page==EmberFlow::Screen::Results?TEXT("OTCHŁAŃ CIĘ POCHŁONĘŁA"):TEXT("USTAWIENIA PC");
    Text(Subtitle,56,117,.85f,Ivory,368);
    float MouseX=0,MouseY=0;const int32 Hover=PC->GetMousePosition(MouseX,MouseY)?EmberFlow::Hit(Flow.Page,V,MouseX,MouseY):-1;
    for(int32 I=0;I<EmberFlow::MenuCount(Flow.Page);++I){
        const auto B=EmberFlow::MenuRect(Flow.Page,I);bool Selected=I==Flow.Selected,Hovered=I==Hover;
        Plate(B.X,B.Y,B.W,B.H,Selected?FLinearColor(.24f,.105f,.055f,.98f):Hovered?FLinearColor(.14f,.09f,.07f,.98f):Slate);
        Plate(B.X,B.Y,3.f,B.H,Selected?Gold:FLinearColor(.23f,.14f,.10f));
        Rule(B.X+3.f,B.Y+B.H-1.f,B.W-3.f,Selected?Gold:Hovered?Muted:FLinearColor(.23f,.14f,.10f));
        Center(G->MenuLabel(EmberFlow::Item(Flow.Page,I),I),B,1.05f,Selected?Gold:Ivory);
    }
    // A real stage and live session data, not a feature list over a render lab.
    Plate(488,322,438,154,Ink);Rule(510,349,394,Gold);
    Text(Flow.Page==EmberFlow::Screen::Results?TEXT("WYNIK PRÓBY"):TEXT("ARENA OTCHŁANI"),510,329,.9f,Gold,394);
    if(Flow.Page==EmberFlow::Screen::Settings){
        Text(TEXT("TSR 100% renderuje w pełnej rozdzielczości."),510,360,.9f,Ivory,394);
        Text(TEXT("Niższa skala zmniejsza obciążenie GPU."),510,393,.9f,Ice,394);
        Text(TEXT("Rozdzielczość zatwierdź ponownie w 15 s."),510,427,.8f,Muted,394);
    }else{
        Text(FString::Printf(TEXT("CZAS %.1f s   /   FALA %d"),G->Age,G->Wave),510,358,1.0f,Ivory,394);
        Text(FString::Printf(TEXT("POKONANI %d   /   ŻYCIE %.0f"),R->Kills,R->Health),510,391,.95f,Ice,394);
        if(Flow.Page==EmberFlow::Screen::Results&&R->LastThreat>=0&&R->LastThreat<EmberEnemyRules::VariantCount)
            Text(FString::Printf(TEXT("Ostatni cios   /   %s   −%.1f PŻ"),Threats[R->LastThreat],R->LastDamage),510,424,.92f,Red,394);
        else Text(FString::Printf(TEXT("REKORD SESJI %.1f s   /   %d POKONANYCH"),G->GetBest().Seconds,G->GetBest().Kills),510,424,.83f,Muted,394);
    }
    Text(TEXT("MYSZ / STRZAŁKI / ENTER / ESC"),56,477,.78f,Muted,368);
}
