#include "EmberArena.h"
#include "Camera/CameraComponent.h"
#include "Components/PointLightComponent.h"
#include "Components/StaticMeshComponent.h"
#include "Engine/StaticMesh.h"
#include "Engine/World.h"
#include "GameFramework/CharacterMovementComponent.h"
#include "Materials/MaterialInstanceDynamic.h"

void AEmberRunner::SetupMagic()
{
    auto* Sphere=LoadObject<UStaticMesh>(nullptr,TEXT("/Engine/BasicShapes/Sphere.Sphere"));
    auto* Material=LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/Ember/Materials/M_EmberRadiance.M_EmberRadiance"));
    UE_LOG(LogTemp,Display,TEXT("EMBER MAGIC %s"),Sphere&&Material?TEXT("READY"):TEXT("IMPORT REQUIRED"));
    if(Material)Flame=UMaterialInstanceDynamic::Create(Material,this);
    // One core inside the gyroscope and a fixed pool of world-space projectile visuals.
    for(int32 I=0;I<=BoltCount;++I){
        auto* Part=NewObject<UStaticMeshComponent>(this);
        AddInstanceComponent(Part);
        Part->SetupAttachment(I==0?Relic.Get():GetRootComponent());
        if(I)Part->SetAbsolute(true,true,true);
        Part->SetMobility(EComponentMobility::Movable);
        Part->SetCollisionEnabled(ECollisionEnabled::NoCollision);
        Part->SetCastShadow(false);
        Part->SetStaticMesh(Sphere);
        if(Flame)Part->SetMaterial(0,Flame);
        Part->SetVisibility(I==0);
        Part->RegisterComponent();
        if(I==0){Core=Part;Core->SetRelativeScale3D(FVector(.65f));}
        else BoltMeshes.Add(Part);
    }
}

void AEmberRunner::RiftStep()
{
    if(!CanRun()||!Trial.StartStep())return;
    StepDirection=GetPendingMovementInputVector().GetSafeNormal2D();
    if(StepDirection.IsNearlyZero())StepDirection=GetLastMovementInputVector().GetSafeNormal2D();
    if(StepDirection.IsNearlyZero())StepDirection=GetActorForwardVector();
    auto* Move=GetCharacterMovement();
    Move->Velocity.X=Move->Velocity.Y=0;
    ConsumeMovementInputVector();
    GetWorld()->GetAuthGameMode<AEmberArenaMode>()->Cue(TEXT("Dash"));
}

void AEmberRunner::Reward(int32 Kind)
{
    if(!CanRun())return;
    ++Kills;
    Health=FMath::Min(Trial.MaxHP(),Health+Trial.Leech());
    if(Trial.Kill(Kind==2||Kind==3?2:1,FMath::RandRange(0,119))){
        auto* Mode=GetWorld()->GetAuthGameMode<AEmberArenaMode>();
        Mode->Cue(TEXT("Surge"));
        Mode->HandleMenu(EmberFlow::Command::LevelUp);
    }
}

bool AEmberRunner::HasBolt()const
{
    for(const auto& Bolt:Bolts)if(Bolt.Range>0||Bolt.Flash>0)return true;
    return false;
}

bool AEmberRunner::ShootForSmoke(){Pulse();return HasBolt();}

void AEmberRunner::Pulse()
{
    if(!CanRun())return;
    auto* Mode=GetWorld()->GetAuthGameMode<AEmberArenaMode>();
    if(Mode->Age<NextPulse)return;
    for(int32 I=0;I<BoltMeshes.Num();++I){
        auto& Bolt=Bolts[I];
        if(Bolt.Range>0||Bolt.Flash>0)continue;
        NextPulse=Mode->Age+Trial.Interval();
        GlowUntil=Mode->Age+.09f;
        PulseGlow->SetIntensity(750.f);
        Mode->Cue(TEXT("Cast"),nullptr,.48f);
        Bolt.Position=Eyes->GetComponentLocation();
        Bolt.Direction=Eyes->GetForwardVector();
        Bolt.Power=Trial.Power();Bolt.Range=3700.f;
        // Collision starts at the eye. Offset only the initial visible flare.
        auto* Part=BoltMeshes[I].Get();
        Part->SetWorldLocationAndRotation(Relic->GetComponentLocation(),Bolt.Direction.Rotation());
        Part->SetWorldScale3D(FVector(.22f,.065f,.065f));
        Part->SetVisibility(true);
        return;
    }
}

void AEmberRunner::TickBolts(float Dt)
{
    for(int32 I=0;I<BoltMeshes.Num()&&CanRun();++I){
        auto& Bolt=Bolts[I];
        auto* Part=BoltMeshes[I].Get();
        if(Bolt.Flash>0){
            Bolt.Flash=FMath::Max(0.f,Bolt.Flash-Dt);
            Part->SetWorldScale3D(FVector(.38f*(Bolt.Flash/.13f)));
            if(Bolt.Flash<=0)Part->SetVisibility(false);
            continue;
        }
        if(Bolt.Range<=0)continue;
        const float Travel=FMath::Min(Bolt.Range,6400.f*Dt);
        const FVector End=Bolt.Position+Bolt.Direction*Travel;
        FHitResult Hit;
        FCollisionQueryParams Params(SCENE_QUERY_STAT(EmberBolt),false,this);
        if(GetWorld()->SweepSingleByChannel(Hit,Bolt.Position,End,FQuat::Identity,ECC_Visibility,
            FCollisionShape::MakeSphere(5.f),Params)){
            Bolt.Range=0;Bolt.Flash=.13f;
            Part->SetWorldLocation(Hit.Location);
            Part->SetWorldScale3D(FVector(.24f));
            const FVector Point=Hit.Location;
            GetWorld()->GetAuthGameMode<AEmberArenaMode>()->Cue(TEXT("Impact"),&Point,.53f);
            if(auto* Enemy=Cast<AEmberWraith>(Hit.GetActor())){
                HitMarker=.14f;
                Enemy->ReceivePulse(this,Bolt.Power);
            }
        }else{
            Bolt.Position=End;Bolt.Range-=Travel;
            Part->SetWorldLocation(End);
            Part->SetWorldScale3D(FVector(.65f,.077f,.077f));
            if(Bolt.Range<=0)Part->SetVisibility(false);
        }
    }
}
