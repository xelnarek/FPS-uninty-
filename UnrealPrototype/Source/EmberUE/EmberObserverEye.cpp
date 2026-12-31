#include "EmberObserverEye.h"
#include "EmberArena.h"
#include "Components/SceneComponent.h"
#include "Components/StaticMeshComponent.h"
#include "Engine/StaticMesh.h"
#include "Engine/World.h"
#include "GameFramework/PlayerController.h"

namespace {
UStaticMesh* ObserverMesh(const TCHAR* Name){
    return LoadObject<UStaticMesh>(nullptr,*FString::Printf(TEXT("/Game/Ember/ObserverEye/Meshes/%s.%s"),Name,Name));
}
void MakeVisual(UStaticMeshComponent* Part,USceneComponent* Parent){
    Part->SetupAttachment(Parent);
    Part->SetMobility(EComponentMobility::Movable);
    Part->SetCollisionEnabled(ECollisionEnabled::NoCollision);
    Part->SetCollisionResponseToAllChannels(ECR_Ignore);
    Part->SetGenerateOverlapEvents(false);
    Part->SetCanEverAffectNavigation(false);
    Part->SetCastShadow(false);
}
}
AEmberObserverEye::AEmberObserverEye()
{
    PrimaryActorTick.bCanEverTick=true;
    PrimaryActorTick.TickInterval=.0333f;
    Anchor=CreateDefaultSubobject<USceneComponent>(TEXT("ObserverAnchor"));
    RootComponent=Anchor;
    Gaze=CreateDefaultSubobject<USceneComponent>(TEXT("ObserverGaze"));Gaze->SetupAttachment(Anchor);
    Sclera=CreateDefaultSubobject<UStaticMeshComponent>(TEXT("ObserverSclera"));MakeVisual(Sclera,Anchor);
    Iris=CreateDefaultSubobject<UStaticMeshComponent>(TEXT("ObserverIris"));MakeVisual(Iris,Gaze);
    Pupil=CreateDefaultSubobject<UStaticMeshComponent>(TEXT("ObserverPupil"));MakeVisual(Pupil,Gaze);
    SetActorEnableCollision(false);
}
void AEmberObserverEye::BeginPlay()
{
    Super::BeginPlay();
    Sclera->SetStaticMesh(ObserverMesh(TEXT("SM_ObserverSclera")));
    Iris->SetStaticMesh(ObserverMesh(TEXT("SM_ObserverIris")));
    Pupil->SetStaticMesh(ObserverMesh(TEXT("SM_ObserverPupil")));
    bReady=Sclera->GetStaticMesh()&&Iris->GetStaticMesh()&&Pupil->GetStaticMesh();
    if(bReady){
        // Derive the glTF import axis from actual imported bounds, rather than
        // assuming the engine's axis conversion. Both gaze meshes share a pivot.
        const auto IB=Iris->GetStaticMesh()->GetBounds(),PB=Pupil->GetStaticMesh()->GetBounds();
        const FVector Front=IB.Origin.GetSafeNormal(),PupilFront=PB.Origin.GetSafeNormal();
        bReady=IB.Origin.Size()>45.f&&PB.Origin.Size()>65.f&&FVector::DotProduct(Front,PupilFront)>.98f&&
            Sclera->GetStaticMesh()->GetBounds().SphereRadius>80.f;
        if(bReady){
            const FQuat Alignment=FQuat::FindBetweenNormals(Front,FVector::ForwardVector);
            Iris->SetRelativeRotation(Alignment);Pupil->SetRelativeRotation(Alignment);
            const FVector Axis=Front.GetAbs();
            PupilDepthAxis=Axis.X>=Axis.Y&&Axis.X>=Axis.Z?0:Axis.Y>=Axis.Z?1:2;
            SetActorScale3D(FVector(7.5f));
        }
    }
    if(!bReady){
        UE_LOG(LogTemp,Error,TEXT("EMBER OBSERVER IMPORT REQUIRED: missing or misoriented physically shaded eye meshes"));
        SetActorHiddenInGame(true);SetActorTickEnabled(false);return;
    }
    UE_LOG(LogTemp,Display,TEXT("EMBER OBSERVER READY: three imported noncolliding PBR eye meshes, shadowless, distinct from eclipse"));
}
void AEmberObserverEye::Tick(float Dt)
{
    Super::Tick(Dt);
    auto* Mode=GetWorld()?GetWorld()->GetAuthGameMode<AEmberArenaMode>():nullptr;
    if(!bReady||!Mode||!Mode->CanPlay()||!Mode->ObserverMotionAllowed())return;
    auto* PC=GetWorld()->GetFirstPlayerController();
    auto* Runner=PC?Cast<AEmberRunner>(PC->GetPawn()):nullptr;
    if(!Runner)return;
    const FVector Local=GetActorTransform().InverseTransformVectorNoScale(Runner->GetActorLocation()-GetActorLocation());
    if(Local.IsNearlyZero())return;
    const FRotator Desired=Local.Rotation();
    Motion.Advance(float(Desired.Yaw),float(Desired.Pitch),Mode->ObserverStress(Runner),Dt,true);
    Gaze->SetRelativeRotation(FRotator(Motion.Pitch,Motion.Yaw,0.f));
    FVector PupilSize(Motion.Pupil);
    if(PupilDepthAxis==0)PupilSize.X=1.f;else if(PupilDepthAxis==1)PupilSize.Y=1.f;else PupilSize.Z=1.f;
    Pupil->SetRelativeScale3D(PupilSize);
    if(!bTrackingLogged){
        UE_LOG(LogTemp,Display,TEXT("EMBER OBSERVER GAZE ACTIVE: actual pawn direction and Dread/Sanity visual proxy"));
        bTrackingLogged=true;
    }
}
