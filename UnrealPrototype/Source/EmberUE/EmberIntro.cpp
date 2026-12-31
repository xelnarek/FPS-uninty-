#include "EmberArena.h"
#include "Camera/CameraComponent.h"
#include "Components/StaticMeshComponent.h"

void AEmberRunner::SetIntroCamera(float Progress)
{
    const bool InIntro=Progress<1.f;
    Relic->SetVisibility(!InIntro,true);
    if(Core)Core->SetVisibility(!InIntro&&int32(Armament)<3);
    Eyes->bUsePawnControlRotation=!InIntro;
    if(!InIntro){
        Eyes->SetRelativeLocationAndRotation(FVector(0,0,66),FRotator::ZeroRotator);
        return;
    }
    const float T=FMath::SmoothStep(0.f,1.f,Progress);
    // Descend inside the colonnade. The pawn and its collision stay at the start.
    const FVector Offset(-2950*(1-T),940*FMath::Sin(T*PI),66+1520*(1-T)*(1-T));
    Eyes->SetRelativeLocation(Offset);
    Eyes->SetRelativeRotation((FVector(2100,0,66)-Offset).Rotation());
}

void AEmberArenaMode::StartIntro()
{
    Flow.Page=EmberFlow::Screen::Intro;
    IntroTime=0;
    UE_LOG(LogTemp,Display,TEXT("EMBER INTRO START"));
}

void AEmberArenaMode::TickIntro(AEmberRunner* Runner,float Dt)
{
    const float Previous=IntroTime;
    IntroTime+=FMath::Min(Dt,.1f);
    if(Previous<.55f&&IntroTime>=.55f)Cue(TEXT("Bell"),nullptr,.78f);
    if(Previous<6.2f&&IntroTime>=6.2f)Cue(TEXT("Surge"),nullptr,.36f);
    if(IntroTime>=9.f)HandleMenu(EmberFlow::Command::Escape);
    else Runner->SetIntroCamera(IntroTime/9.f);
}
