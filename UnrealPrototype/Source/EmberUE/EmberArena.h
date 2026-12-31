#pragma once
#include "CoreMinimal.h"
#include "GameFramework/Character.h"
#include "GameFramework/GameModeBase.h"
#include "GameFramework/HUD.h"
#include "EmberArena.generated.h"

class UCameraComponent;
class UPointLightComponent;
class UStaticMeshComponent;
class UStaticMesh;
class UCapsuleComponent;

UCLASS()
class EMBERUE_API AEmberRunner : public ACharacter
{
    GENERATED_BODY()
public:
    AEmberRunner();
    virtual void BeginPlay() override;
    virtual void SetupPlayerInputComponent(UInputComponent* Input) override;
    virtual void Tick(float DeltaSeconds) override;
    void Hurt(float Amount);
    float Health=100.f;
    int32 Kills=0;
private:
    UPROPERTY() TObjectPtr<UCameraComponent> Eyes;
    UPROPERTY() TObjectPtr<UStaticMeshComponent> Relic;
    UPROPERTY() TObjectPtr<UPointLightComponent> PulseGlow;
    float NextPulse=0.f, GlowUntil=0.f;
    bool bFallen=false; bool bPulseHeld=false;
    void StartPulse(); void StopPulse(); void Restart();
    void MoveForward(float Value);
    void MoveRight(float Value);
    void Turn(float Value);
    void Look(float Value);
    void Pulse();
};

UCLASS()
class EMBERUE_API AEmberWraith : public AActor
{
    GENERATED_BODY()
public:
    AEmberWraith();
    virtual void Tick(float DeltaSeconds) override;
    void Configure(UStaticMesh* Mesh,int32 Kind);
    void ReceivePulse(AEmberRunner* Source);
private:
    UPROPERTY() TObjectPtr<UCapsuleComponent> Body;
    UPROPERTY() TObjectPtr<UStaticMeshComponent> Shape;
    float Durability=2.f, Speed=180.f, NextTouch=0.f;
};

UCLASS()
class EMBERUE_API AEmberArenaMode : public AGameModeBase
{
    GENERATED_BODY()
public:
    AEmberArenaMode();
    virtual void InitGame(const FString& MapName,const FString& Options,FString& ErrorMessage) override;
    virtual void StartPlay() override;
    virtual void Tick(float DeltaSeconds) override;
    float Age=0.f;
    int32 Wave=1;
    int32 ActiveWraiths=0, BenchmarkCount=0;
    bool bBenchmarkBuilt=false;
private:
    float NextSpawn=1.f;
    int32 SpawnNumber=0;
    UPROPERTY() TArray<TObjectPtr<UStaticMesh>> EnemyMeshes;
    void BuildArena();
    void SpawnWraith();
    void BuildBenchmark(AEmberRunner* Runner);
    void SampleBenchmark();
    double BenchmarkStart=0, BenchmarkPrevious=0;
    TArray<double> BenchmarkSamples;
    bool bBenchmarkLogged=false;
};

UCLASS()
class EMBERUE_API AEmberArenaHud : public AHUD
{
    GENERATED_BODY()
public:
    virtual void DrawHUD() override;
};
