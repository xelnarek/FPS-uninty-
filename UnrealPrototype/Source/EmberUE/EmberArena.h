#pragma once
#include "CoreMinimal.h"
#include "GameFramework/Character.h"
#include "GameFramework/GameModeBase.h"
#include "GameFramework/HUD.h"
#include "EmberFlow.h"
#include "EmberEnemyRules.h"
#include "EmberArena.generated.h"

class UCameraComponent;
class UPointLightComponent;
class UStaticMeshComponent;
class UStaticMesh;
class UCapsuleComponent;
class UMaterialInstanceDynamic;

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
    void SetFlowActive(bool bActive);
    void ResetRunState();
    void ApplyControlSettings(float Sensitivity,float Fov);
    float Health=100.f;
    int32 Kills=0;
private:
    friend class AEmberArenaMode; // Development native smoke exercises real input methods.
    UPROPERTY() TObjectPtr<UCameraComponent> Eyes;
    UPROPERTY() TObjectPtr<UStaticMeshComponent> Relic;
    UPROPERTY() TObjectPtr<UPointLightComponent> PulseGlow;
    float NextPulse=0.f, GlowUntil=0.f;
    bool bFallen=false; bool bPulseHeld=false; bool bFlowActive=true;
    float MouseSensitivity=1.f;
    FVector SuspendedVelocity=FVector::ZeroVector; uint8 SuspendedMovement=0;
    bool CanRun() const;
    void StartJump();
    void MenuUp(); void MenuDown(); void MenuConfirm(); void MenuEscape();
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
    void Configure(UStaticMesh* Mesh,int32 Kind,bool bEffects=true);
    void ReceivePulse(AEmberRunner* Source);
private:
    UPROPERTY() TObjectPtr<UCapsuleComponent> Body;
    UPROPERTY() TObjectPtr<UStaticMeshComponent> Shape;
    UPROPERTY() TArray<TObjectPtr<UStaticMeshComponent>> Marks;
    UPROPERTY() TObjectPtr<UMaterialInstanceDynamic> MarkInk;
    EmberEnemyRules::AttackClock Attack;
    int32 KindId=0, LastMarkStyle=-1;
    float Durability=3.f, HitFlash=0.f, DeathLeft=0.f;
    bool bDying=false;
    FVector RestLocation=FVector::ZeroVector, RestScale=FVector::OneVector;
    FVector LockedDirection=FVector::ForwardVector, WarningCenter=FVector::ZeroVector;
    FRotator RestRotation=FRotator::ZeroRotator;
    void BuildEffects();
    void HideMarks();
    void UpdateEffects(float Dt);
    void BeginDeath();
    void MoveSwept(const FVector& Delta);
    void StartTell(AEmberRunner* Target);
    void ApplyImpact(AEmberRunner* Target,const FVector& Center);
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
    const EmberFlow::State& GetFlow()const{return Flow;}
    const EmberFlow::SessionBest& GetBest()const{return Best;}
    bool CanPlay()const{return Flow.CanSimulate();}
    void MenuNavigate(int32 Direction);
    void MenuConfirm();
    void MenuClick();
    void WraithDefeated(){if(CanPlay()&&ActiveWraiths>0)--ActiveWraiths;}
    void HandleMenu(EmberFlow::Command Command);
    FString MenuLabel(EmberFlow::Command Command)const;
private:
    EmberFlow::State Flow; EmberFlow::SessionBest Best;
    TWeakObjectPtr<AEmberRunner> FlowRunner;
    float Sensitivity=1.f, CameraFov=95.f;
    void ApplyFlowInput(AEmberRunner* Runner);
    void ResetArenaRun(AEmberRunner* Runner);
    void LoadControls(); void SaveControls()const;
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
    bool bNativeSmoke=false;int32 SmokeStage=0;double SmokeWall=0;float SmokeAge=0;
    TWeakObjectPtr<AEmberWraith> SmokeEnemy;FVector SmokePosition=FVector::ZeroVector;
    bool TickNativeSmoke(AEmberRunner* Runner);
};

UCLASS()
class EMBERUE_API AEmberArenaHud : public AHUD
{
    GENERATED_BODY()
public:
    virtual void DrawHUD() override;
};
