#pragma once
#include "CoreMinimal.h"
#include "GameFramework/Actor.h"
#include "EmberObserverRules.h"
#include "EmberObserverEye.generated.h"
class USceneComponent;
class UStaticMeshComponent;

UCLASS()
class EMBERUE_API AEmberObserverEye : public AActor
{
    GENERATED_BODY()
public:
    AEmberObserverEye();
    virtual void BeginPlay() override;
    virtual void Tick(float Dt) override;
private:
    UPROPERTY() TObjectPtr<USceneComponent> Anchor;
    UPROPERTY() TObjectPtr<USceneComponent> Gaze;
    UPROPERTY() TObjectPtr<UStaticMeshComponent> Sclera;
    UPROPERTY() TObjectPtr<UStaticMeshComponent> Iris;
    UPROPERTY() TObjectPtr<UStaticMeshComponent> Pupil;
    EmberObserver::Pose Motion;
    bool bReady=false,bTrackingLogged=false;
    int32 PupilDepthAxis=0;
};
