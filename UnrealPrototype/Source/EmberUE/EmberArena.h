#pragma once
#include "CoreMinimal.h"
#include "GameFramework/Character.h"
#include "GameFramework/GameModeBase.h"
#include "GameFramework/HUD.h"
#include "EmberFlow.h"
#include "EmberRun.h"
#include "EmberPressure.h"
#include "EmberEnemyRules.h"
#include "EmberArena.generated.h"

class AEmberWraith;
class UCameraComponent;
class UPointLightComponent;
class UStaticMeshComponent;
class USceneComponent;
class UStaticMesh;
class UInstancedStaticMeshComponent;
class UCapsuleComponent;
class UBoxComponent;
class USphereComponent;
struct FEmberSpark
{
    FVector Start=FVector::ZeroVector,Velocity=FVector::ZeroVector;
    float Age=0,Duration=0,Size=1.f;
};
struct FEmberBloodParticle
{
    FVector Position=FVector::ZeroVector,Velocity=FVector::ZeroVector;
    float Age=0,Duration=0,Size=0;
    bool bLeavesStain=false;
};
struct FEmberBloodStain
{
    FVector Position=FVector::ZeroVector;
    FQuat Rotation=FQuat::Identity;
    float Age=0,Duration=0,Size=0;
};
class UMaterialInstanceDynamic;
class USoundWave;
class USoundAttenuation;
class UAudioComponent;

struct FEmberBolt
{
    FVector Position=FVector::ZeroVector,Direction=FVector::ForwardVector;
    float Range=0, Flash=0, Power=0, TrailClock=0, Age=0;
    EmberRun::Focus Form=EmberRun::Focus::Orb;
    TWeakObjectPtr<AActor> Pierced;
};

UCLASS()
class EMBERUE_API AEmberRunner : public ACharacter
{
    GENERATED_BODY()
public:
    AEmberRunner();
    virtual void BeginPlay() override;
    virtual void SetupPlayerInputComponent(UInputComponent* Input) override;
    virtual void Tick(float DeltaSeconds) override;
    void Hurt(float Amount,int32 SourceKind=-1,const FVector& From=FVector::ZeroVector);
    int32 LastThreat=-1;
    float LastDamage=0,DamageBearing=0;
    void SetFlowActive(bool bActive);
    void ResetRunState();
    void ApplyControlSettings(float Sensitivity,float Fov);
    float Health=100.f;
    int32 Kills=0;
    EmberRun::Trial Trial;
    EmberRun::Hunt Hunt;
    TWeakObjectPtr<AEmberWraith> Marked, Pursued, Exposed;
    bool IsJoanna()const{return Trial.Role==EmberRun::Calling::Joanna;}
    EmberRun::Focus Form=EmberRun::Focus::Orb;
    void SetIntroCamera(float Progress);
    void Reward(int32 Kind);
    float HitMarker=0.f, CriticalMarker=0.f, DamageFlash=0.f;
    bool ShootForSmoke();
    bool HasBolt() const;
private:
    friend class AEmberArenaMode; // Development native smoke exercises real input methods.
    UPROPERTY() TObjectPtr<UCameraComponent> Eyes;
    UPROPERTY() TObjectPtr<UStaticMeshComponent> Relic;
    UPROPERTY() TObjectPtr<USceneComponent> WeaponViewRoot;
    UPROPERTY() TArray<TObjectPtr<UStaticMeshComponent>> WardenWeaponParts;
    UPROPERTY() TArray<TObjectPtr<UStaticMeshComponent>> SeerWeaponParts;
    UPROPERTY() TArray<TObjectPtr<UStaticMeshComponent>> RevenantWeaponParts;
    UPROPERTY() TObjectPtr<UPointLightComponent> PulseGlow;
    UPROPERTY() TArray<TObjectPtr<UStaticMeshComponent>> BoltMeshes;
    UPROPERTY() TObjectPtr<UStaticMeshComponent> Core;
    UPROPERTY() TArray<TObjectPtr<UMaterialInstanceDynamic>> Flames;
    UPROPERTY() TArray<TObjectPtr<UStaticMesh>> Weapons;
    UPROPERTY() TArray<TObjectPtr<UStaticMesh>> ProjectileVisuals;
    UPROPERTY() TObjectPtr<UStaticMeshComponent> Witch;
    UPROPERTY() TObjectPtr<UStaticMeshComponent> Kluska;
    UPROPERTY() TObjectPtr<USceneComponent> KluskaRoot;
    UPROPERTY() TObjectPtr<USceneComponent> KluskaHeadRoot;
    UPROPERTY() TObjectPtr<USceneComponent> KluskaJawRoot;
    UPROPERTY() TObjectPtr<USceneComponent> KluskaTagRoot;
    UPROPERTY() TArray<TObjectPtr<UStaticMeshComponent>> KluskaEyes;
    UPROPERTY() TObjectPtr<USceneComponent> KluskaTailRoot;
    UPROPERTY() TObjectPtr<USceneComponent> KluskaTailTip;
    UPROPERTY() TObjectPtr<UStaticMeshComponent> KluskaBodyPart;
    UPROPERTY() TObjectPtr<UStaticMeshComponent> KluskaHeadPart;
    UPROPERTY() TArray<TObjectPtr<UStaticMeshComponent>> KluskaParts;
    UPROPERTY() TArray<TObjectPtr<USceneComponent>> KluskaLegRoots;
    UPROPERTY() TArray<TObjectPtr<USceneComponent>> KluskaKneeRoots;
    UPROPERTY() TArray<TObjectPtr<UStaticMeshComponent>> KluskaEars;
    UPROPERTY() TObjectPtr<UStaticMesh> Crossbow;
    void ShowHouse(EmberFlow::Screen Page);
    void SendHound();
    void TickHound(float Dt,float Age);
    void BuildKluskaRig();
    void BuildRoleWeapons();
    void SetRoleWeaponVisibility(bool bInRun);
    void TickKluskaRig(float Dt,float Age,float Speed,bool bAttacking,const FVector& LookDirection);
    float KluskaStride=0.f,KluskaAttackLeft=0.f;
    float KluskaBlinkClock=0.f,KluskaBlinkLeft=0.f,KluskaNextBlink=3.4f;
    friend class AEmberWraith;
    void OpenTree();
    void SwitchFocus();
    void Equip(EmberRun::Focus Next);
    static constexpr int32 BoltCount=24;
    FEmberBolt Bolts[BoltCount];
    FVector StepDirection=FVector::ZeroVector;
    void RiftStep();
    void TickBolts(float Dt);
    void SetupMagic();
    UPROPERTY() TArray<TObjectPtr<UInstancedStaticMeshComponent>> SparkSystems;
    UPROPERTY() TArray<TObjectPtr<UStaticMeshComponent>> ImpactFlashes;
    UPROPERTY() TObjectPtr<UInstancedStaticMeshComponent> BloodDrops;
    UPROPERTY() TObjectPtr<UInstancedStaticMeshComponent> BloodStains;
    UPROPERTY() TObjectPtr<UMaterialInstanceDynamic> BloodInk;
    static constexpr int32 SparkCount=48;
    FEmberSpark Particles[3][SparkCount];
    int32 SparkIndex[3]={0,0,0};
    static constexpr int32 BloodParticleCount=72;
    static constexpr int32 BloodStainCount=32;
    FEmberBloodParticle BloodParticles[BloodParticleCount];
    FEmberBloodStain BloodMarks[BloodStainCount];
    int32 BloodIndex=0,BloodMarkIndex=0;
    float ImpactFlashLeft[3]={0,0,0},ImpactFlashDuration[3]={0,0,0};
    float Kickback=0,BaseFov=95.f;
    float CameraRecoilPitch=0.f,CameraRecoilYaw=0.f;
    void Burst(const FVector& Point,const FVector& Normal,int32 Count,float Speed,EmberRun::Focus Kind);
    void SpawnImpactFX(const FVector& Point,const FVector& Direction,EmberRun::Focus Kind);
    void SpawnBloodBurst(const FVector& Point,const FVector& Direction,EmberRun::Focus Kind,bool bHeavy=false);
    void TickBlood(float Dt);
    void ResetBloodFX();
    void TickSparks(float Dt);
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
    void Configure(UStaticMesh* Mesh,int32 Kind,bool bEffects=true,bool bElite=false);
    void ReceivePulse(AEmberRunner* Source,float Power,const FVector& Force,EmberRun::Focus Form=EmberRun::Focus::Orb,const FVector& HitPoint=FVector::ZeroVector);
    bool Alive()const{return !bDying;}
    bool IsWeakPoint(const FHitResult& Hit)const;
private:
    UPROPERTY() TObjectPtr<UCapsuleComponent> Body;
    UPROPERTY() TObjectPtr<UBoxComponent> Torso;
    UPROPERTY() TObjectPtr<USphereComponent> WeakPoint;
    UPROPERTY() TObjectPtr<UStaticMeshComponent> Eye;
    FVector PushLeft=FVector::ZeroVector;
    UPROPERTY() TObjectPtr<UStaticMeshComponent> Shape;
    UPROPERTY() TArray<TObjectPtr<UStaticMeshComponent>> Marks;
    UPROPERTY() TObjectPtr<UMaterialInstanceDynamic> MarkInk;
    EmberEnemyRules::AttackClock Attack;
    int32 KindId=0, LastMarkStyle=-1;
    float Stride=0.f,Side=1.f,Detour=0.f,MotionBlend=0.f;
    float Durability=3.f, HitFlash=0.f, DeathLeft=0.f;
    bool bDying=false,bElite=false;
    EmberEnemyRules::Spec CombatSpec()const;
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
    float IntroTime=0.f;
    float Age=0.f;
    int32 Wave=1;
    int32 ActiveWraiths=0, BenchmarkCount=0;
    bool bBenchmarkBuilt=false;
    const EmberFlow::State& GetFlow()const{return Flow;}
    const EmberFlow::SessionBest& GetBest()const{return Best;}
    bool ReserveAttack(bool Ranged){return Director.Reserve(Age,Ranged);}
    bool CanPlay()const{return Flow.CanSimulate();}
    bool IsNativeSmoke()const{return bNativeSmoke;}
    void MenuNavigate(int32 Direction);
    void MenuConfirm();
    void MenuClick();
    void WraithDefeated(){if(CanPlay()&&ActiveWraiths>0)--ActiveWraiths;}
    void HandleMenu(EmberFlow::Command Command);
    FString MenuLabel(EmberFlow::Command Command,int32 Index)const;
    void Cue(FName Name, const FVector* Position=nullptr, float Gain=1.f);
    float Volume=.7f;
private:
    EmberFlow::State Flow; EmberFlow::SessionBest Best;
    TWeakObjectPtr<AEmberRunner> FlowRunner;
    UPROPERTY() TMap<FName,TObjectPtr<USoundWave>> Sounds;
    UPROPERTY() TObjectPtr<USoundAttenuation> Attenuation;
    UPROPERTY() TObjectPtr<UAudioComponent> Wind;
    UPROPERTY() TObjectPtr<UAudioComponent> Heart;
    void SetupAudio();
    void StartIntro();
    void TickIntro(AEmberRunner* Runner,float Dt);
    void MixAudio(AEmberRunner* Runner);
    float Sensitivity=1.f, CameraFov=95.f;
    double ConfirmUntil=0;
    void SwitchResolution();
    void CancelResolution();
    FVector2D LastCursor=FVector2D(-1,-1);
    void TrackCursor(APlayerController* PC);
    void ApplyFlowInput(AEmberRunner* Runner);
    void ResetArenaRun(AEmberRunner* Runner);
    void LoadControls(); void SaveControls()const;
    EmberPressure::Director Director;
    float Tempo=1.f;
    float NextSpawn=1.f;
    int32 SpawnNumber=0;
    UPROPERTY() TArray<TObjectPtr<UStaticMesh>> EnemyMeshes;
    void BuildArena();
    UPROPERTY() TObjectPtr<UInstancedStaticMeshComponent> Ash;
    UPROPERTY() TObjectPtr<UMaterialInstanceDynamic> AshInk;
    float HorizonClock=0,NextAshUpdate=0;
    void BuildHorizon();
    void UpdateHorizon(float Dt);
    void SpawnWraith();
    void BuildBenchmark(AEmberRunner* Runner);
    void SampleBenchmark();
    void LogRenderProfile();
    void SampleCombat();
    bool bCombatProfile=false;
    double CombatPrevious=0,CombatSeconds=0;
    TArray<float> CombatFrames;
    uint64 BaselineMemory=0, LastMemory=0, HighMemory=0;
    double MemoryTime=0;
    double BenchmarkStart=0, BenchmarkPrevious=0;
    TArray<double> BenchmarkSamples;
    bool bBenchmarkLogged=false;
    bool bNativeSmoke=false;int32 SmokeStage=0;double SmokeWall=0;float SmokeAge=0;
    TWeakObjectPtr<AEmberWraith> SmokeEnemy;FVector SmokePosition=FVector::ZeroVector;
    bool bSmokeCastAudio=false,bSmokeHitAudio=false;
    bool CheckSmokeAudio()const;
    bool TickNativeSmoke(AEmberRunner* Runner);
};

UCLASS()
class EMBERUE_API AEmberArenaHud : public AHUD
{
    GENERATED_BODY()
public:
    virtual void DrawHUD() override;
};
