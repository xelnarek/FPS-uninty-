#pragma once
#include "CoreMinimal.h"
#include "Math/RandomStream.h"
#include "GameFramework/Character.h"
#include "GameFramework/GameModeBase.h"
#include "GameFramework/HUD.h"
#include "EmberFlow.h"
#include "EmberVideoModes.h"
#include "EmberAdaptiveScale.h"
#include "EmberRun.h"
#include "EmberPressure.h"
#include "EmberEnemyRules.h"
#include "EmberThreatBehavior.h"
#include "EmberViewMotion.h"
#include "EmberWeather.h"
#include "EmberRitualBridge.h"
#include "EmberBellEye.h"
#include "EmberRitualMind.h"
#include "EmberRitualBook.h"
#include "EmberArmory.h"
#include "EmberSegmentPath.h"
#include "EmberNightmareRules.h"
#include "EmberArena.generated.h"

class AEmberWraith;
class AEmberArenaMode;
class UCameraComponent;
class UPointLightComponent;
class UStaticMeshComponent;
class UStaticMesh;
class UInstancedStaticMeshComponent;
class UExponentialHeightFogComponent;
class USceneComponent;
class UCapsuleComponent;
class UBoxComponent;
class USphereComponent;
struct FEmberSpark
{
    FVector Start=FVector::ZeroVector,Velocity=FVector::ZeroVector;
    float Age=0,Duration=0;
    bool bDeath=false;
};
class UMaterialInstanceDynamic;
class USoundWave;
class USoundAttenuation;
class UAudioComponent;

struct FEmberBolt
{
    FVector Position=FVector::ZeroVector,Direction=FVector::ForwardVector;
    FVector VisualOffset=FVector::ZeroVector; // cosmetic only; never used by hit queries
    float VisualInitialRange=0.f;
    float Range=0, Flash=0, Power=0;
    EmberRun::Focus Form=EmberRun::Focus::Orb;
    EmberArmory::Slot Armament=EmberArmory::Slot::Orb;
    EmberArmory::Attack AttackMode=EmberArmory::Attack::Primary;
    EmberArmory::ShotSpec Recipe;
    TWeakObjectPtr<AActor> Pierced[2];
    int32 PierceCount=0;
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
    EmberArmory::Slot Armament=EmberArmory::Slot::Orb;
    EmberArmory::Mastery WeaponMastery;
    float SpecialReadyAt()const{return NextSpecial;}
    void SetIntroCamera(float Progress);
    void Reward(int32 Kind);
    float HitMarker=0.f, CriticalMarker=0.f, DamageFlash=0.f;
    bool ShootForSmoke();
    bool HasBolt() const;
private:
    friend class AEmberArenaMode; // Development native smoke exercises real input methods.
    UPROPERTY() TObjectPtr<UCameraComponent> Eyes;
    UPROPERTY() TObjectPtr<UStaticMeshComponent> Relic;
    UPROPERTY() TObjectPtr<UPointLightComponent> PulseGlow;
    UPROPERTY() TArray<TObjectPtr<UStaticMeshComponent>> BoltMeshes;
    UPROPERTY() TArray<TObjectPtr<UStaticMesh>> BoltArt;
    UPROPERTY() TObjectPtr<UStaticMesh> TailArt;
    UPROPERTY() TObjectPtr<UStaticMesh> BoltFallback;
    UPROPERTY() TArray<TObjectPtr<UStaticMeshComponent>> TrailMeshes;
    UPROPERTY() TArray<TObjectPtr<UStaticMeshComponent>> ImpactMeshes;
    UPROPERTY() TArray<TObjectPtr<UMaterialInstanceDynamic>> TrailInks;
    UPROPERTY() TObjectPtr<UStaticMeshComponent> Core;
    UPROPERTY() TArray<TObjectPtr<UMaterialInstanceDynamic>> Flames;
    UPROPERTY() TArray<TObjectPtr<UStaticMesh>> Weapons;
    UPROPERTY() TObjectPtr<UStaticMeshComponent> Witch;
    UPROPERTY() TObjectPtr<UStaticMeshComponent> Kluska;
    UPROPERTY() TObjectPtr<UStaticMesh> Crossbow;
    void ShowHouse(EmberFlow::Screen Page);
    void SendHound();
    void TickHound(float Dt,float Age);
    void OpenTree();
    void SwitchFocus();
    void CycleRitualFocus();
    void CycleFocus();
    void Equip(EmberRun::Focus Next);
    void EquipArmament(EmberArmory::Slot Next);
    unsigned ArmoryMask=0;
    void WheelNext(); void WheelPrevious();
    void StartAlternate(); void StopAlternate(); void SpecialAttack();
    static constexpr int32 BoltCount=24;
    FEmberBolt Bolts[BoltCount];
    FVector StepDirection=FVector::ZeroVector;
    void RiftStep();
    void TickBolts(float Dt);
    void SetupMagic();
    UPROPERTY() TArray<TObjectPtr<UInstancedStaticMeshComponent>> Sparks;
    struct FImpactVisual { float Age=0,Duration=0,Radius=0; FVector Origin=FVector::ZeroVector,Axis=FVector::ForwardVector; int32 Form=0; };
    static constexpr int32 ImpactCount=8;
    FImpactVisual ImpactVisuals[ImpactCount];
    int32 ImpactIndex=0;
    FRandomStream VisualRandom{94107};
    void ShowImpact(const FVector& Point,const FVector& Normal,EmberRun::Focus Kind,bool Enemy,bool Death);
    void ResetMagicVisuals();
    static constexpr int32 SparkCount=48;
    FEmberSpark Particles[SparkCount];
    int32 SparkIndex[3]={};
    EmberViewMotion::Motion ViewMotion;
    FRotator ViewLastLook=FRotator::ZeroRotator;
    bool bViewLookReady=false;
    void ApplyViewModelPose();
    void TickViewModel(float Dt);
    float Kickback=0,BaseFov=95.f;
    void Burst(const FVector& Point,const FVector& Normal,int32 Count,float Speed,bool bDeath=false,EmberRun::Focus Kind=EmberRun::Focus::Orb);
    void TickSparks(float Dt);
    float NextPulse=0.f, NextSpecial=0.f, GlowUntil=0.f;
    bool bFallen=false; bool bPulseHeld=false; bool bAltHeld=false; bool bFlowActive=true;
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
    void CastArmory(EmberArmory::Attack Mode);
};

UCLASS()
class EMBERUE_API AEmberWraith : public AActor
{
    GENERATED_BODY()
public:
    AEmberWraith();
    virtual void Tick(float DeltaSeconds) override;
    void Configure(UStaticMesh* Mesh,int32 Kind,bool bEffects=true);
    bool ConfigureSpecial(UStaticMesh* Head,UStaticMesh* Segment,int32 Kind);
    bool ConfigureNightmare(UStaticMesh* Mesh,int32 Kind);
    void ReceivePulse(AEmberRunner* Source,float Power,const FVector& Force,bool bWeak=false);
    bool Alive()const{return !bDying;}
    bool ConsumeRitualDefeat(){if(!bDying||bRitualDefeatReported)return false;bRitualDefeatReported=true;return true;}
    void DesignateRitualGate(EmberEclipse::Gate Gate);
    EmberEclipse::Gate RitualGate()const{return GateRole;}
    float RemainingDurability()const{return Durability;}
    bool IsWeakPoint(const FHitResult& Hit)const;
private:
    friend class AEmberArenaMode; // Development smoke inspects real configured actors only.
    UPROPERTY() TObjectPtr<UCapsuleComponent> Body;
    UPROPERTY() TObjectPtr<UBoxComponent> Torso;
    UPROPERTY() TObjectPtr<USphereComponent> WeakPoint;
    UPROPERTY() TObjectPtr<UStaticMeshComponent> Eye;
    FVector PushLeft=FVector::ZeroVector;
    UPROPERTY() TObjectPtr<UStaticMeshComponent> Shape;
    UPROPERTY() TArray<TObjectPtr<UStaticMeshComponent>> Marks;
    UPROPERTY() TObjectPtr<UMaterialInstanceDynamic> MarkInk;
    EmberEnemyRules::AttackClock Attack;
    EmberEclipse::Gate GateRole=EmberEclipse::Gate::None;
    EmberEnemyRules::Spec CombatSpec()const{return EmberRitualBridge::GateSpec(EmberThreatBehavior::SpecFor(KindId,GateRole==EmberEclipse::Gate::None),GateRole);}
    int32 KindId=0, LastMarkStyle=-1;
    float Stride=0.f,Side=1.f,Detour=0.f,MotionBlend=0.f;
    float Durability=3.f, HitFlash=0.f, DeathLeft=0.f;
    float MaximumDurability=3.f, SupportScanLeft=0.f;
    TWeakObjectPtr<AEmberWraith> SupportTarget;
    bool bDying=false,bRitualDefeatReported=false;
    FVector RestLocation=FVector::ZeroVector, RestScale=FVector::OneVector;
    FVector LockedDirection=FVector::ForwardVector, WarningCenter=FVector::ZeroVector;
    FRotator RestRotation=FRotator::ZeroRotator;
    UPROPERTY() TObjectPtr<UInstancedStaticMeshComponent> SegmentArt;
    UPROPERTY() TArray<TObjectPtr<USphereComponent>> SegmentZones;
    EmberSegmentPath::Track SegmentTrack;
    EmberSegmentPath::Lane SegmentLane;
    float LaneTravelled=0.f;
    bool Nightmare()const{return KindId>=EmberNightmare::Bone&&KindId<=EmberNightmare::Reaper;}
    bool Special()const{return KindId==EmberSegmentPath::Centipede||KindId==EmberSegmentPath::Giant||Nightmare();}
    EmberNightmare::Channel WhisperChannel;
    EmberSegmentPath::Lane LeapLane;
    float LeapTravelled=0.f,GroundZ=0.f,InterruptFlash=0.f;
    void TickNightmare(AEmberArenaMode* G,AEmberRunner* Target,float Dt);
    void UpdateNightmareEffects(float Dt);
    float FilterNightmareDamage(float Power,const FVector& IncomingFrom,bool bWeak);
    void UpdateSegmentArt(float Death=0.f);
    void UpdateSpecialEffects(float Dt);
    void TickSpecial(AEmberArenaMode* G,AEmberRunner* Target,float Dt);
    void BuildEffects();
    void HideMarks();
    void UpdateEffects(float Dt);
    void BeginDeath();
    void MoveSwept(const FVector& Delta);
    void StartTell(AEmberRunner* Target);
    void ApplyImpact(AEmberRunner* Target,const FVector& Center);
    void UpdateSupportTarget(float Dt);
    AEmberWraith* CurrentSupport(float Radius,const FVector& Center)const;
    void ReleaseSupport();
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
    FString WeatherNotice()const;
    FString RitualNotice()const;
    FString PactNotice()const;
    EmberEclipse::Risk PactOffer(int32 Index)const{return Index>=0&&Index<3?Ritual.Offer()[Index]:EmberEclipse::Risk::Count;}
    bool IsFinalUrn()const{return Ritual.State()==EmberEclipse::Phase::Urn&&Ritual.Stage()==EmberEclipse::StageCount;}
    int32 PactNextStage()const{return Ritual.Stage()+1;}
    float RitualPactIncomingMultiplier()const;
    FString BellEyeNotice()const;
    int32 BellChargeCount()const{return bRitual?BellEye.Charges():0;}
    bool TryRitualBell(AEmberRunner* Runner);
    float RitualMagicMultiplier()const;
    float RitualCastMultiplier()const;
    float ObserverStress(const AEmberRunner* Runner)const;
    void ApplyNightmareStress(AEmberRunner* Runner,float Loss);
    bool ObserverMotionAllowed()const{return !bRitual||BellRuntimeLive();}
    FString MindHudText()const;
    FString MindNotice()const;
    FString MindTag()const;
    FText BookBalanceText()const;
    FText BookProgressText()const;
    FText BookResultText()const;
    bool IsRitual()const{return bRitual;}
    EmberEclipse::Risk RecordRitualDefeat(AEmberWraith* Enemy);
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
    EmberVideo::Selection VideoDraft{},VideoPrevious{};
    bool bVideoDraft=false;
    float VideoPriorScale=100.f;
    bool bSuperSampleRequested=false,bOwnScreenPercentage=false;
    bool bAutoRenderScaleRequested=false,bAutoScaleBlocked=false;
    EmberAdaptive::Controller AutoRenderScale;
    double AutoScalePrevious=0,AutoScaleWarmUntil=0;
    bool AutoScaleSupported()const;
    bool NativeDynamicScale()const;
    bool ScreenPercentageWritable()const;
    bool ManualSupersampleSupported()const;
    bool WriteScreenPercentage(float Value);
    bool ApplyAdaptiveScale(int32 Percent);
    void UpdateAdaptiveRenderScale();
    bool VerifyAdaptiveScaleRuntime();
    bool VerifyArmoryRuntime(AEmberRunner* Runner);
    void ApplyUserRenderScale();
    void CycleRenderScale();
    float ActualRenderScale()const;
    void SyncVideoDraft();
    void SwitchResolution();
    void SwitchWindowMode();
    void ApplyVideoDraft();
    void ConfirmResolution();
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
    UPROPERTY() TObjectPtr<UStaticMesh> CentipedeHead;
    UPROPERTY() TObjectPtr<UStaticMesh> CentipedeSegment;
    UPROPERTY() TObjectPtr<UStaticMesh> ColossusMesh;
    bool LargeThreatAssets()const{return CentipedeHead&&CentipedeSegment&&ColossusMesh;}
    AEmberWraith* SpawnSpecial(int32 Kind,const FVector& Position,const FRotator& Facing);
    bool VerifyLargeThreatRuntime(AEmberRunner* Runner);
    UPROPERTY() TObjectPtr<UStaticMesh> BoneMesh;
    UPROPERTY() TObjectPtr<UStaticMesh> MotherMesh;
    UPROPERTY() TObjectPtr<UStaticMesh> ReaperMesh;
    bool NightmareAssets()const{return BoneMesh&&MotherMesh&&ReaperMesh;}
    AEmberWraith* SpawnNightmare(int32 Kind,const FVector& Pos,const FRotator& Facing);
    bool VerifyNightmareRuntime(AEmberRunner* Runner);
    void BuildArena();
    UPROPERTY() TObjectPtr<UInstancedStaticMeshComponent> Ash;
    UPROPERTY() TObjectPtr<UMaterialInstanceDynamic> AshInk;
    float HorizonClock=0,NextAshUpdate=0;
    void BuildHorizon();
    void UpdateHorizon(float Dt);
    // Weather is a presentation-only pooled layer, independent from combat RNG.
    EmberWeather::State Weather;
    uint32 WeatherSessionSeed=0,WeatherRunSerial=0;
    float WeatherClock=0,NextWeatherUpdate=0,WeatherFogBase=0,WeatherFloorBase=0;
    UPROPERTY() TObjectPtr<UExponentialHeightFogComponent> WeatherFog;
    UPROPERTY() TObjectPtr<UInstancedStaticMeshComponent> WeatherPool;
    UPROPERTY() TObjectPtr<UMaterialInstanceDynamic> WeatherInk;
    void BuildWeather(USceneComponent* Parent);
    void ResetWeather();
    void UpdateWeather(float Dt);
    void ApplyWeatherVisual(EmberWeather::Snapshot State);
    bool VerifyWeatherRuntime();
    void SpawnWraith();
    EmberRitualBook::Profile BookProfile;
    FString BookPrefix;
    bool BookWritable=false;
    uint64 BookRunId=0,BookEarned=0;
    enum class EBookResult{None,Banked,Failed};
    EBookResult BookResult=EBookResult::None;
    void InitializeRitualBook();
    void BeginBookRun();
    void DiscardBookRun();
    void BankBookRun();
    bool VerifyBookDeath(AEmberRunner* Runner);
    bool VerifyBookClear();
    bool FinishBookSmoke();
    bool bRitual=false;
    EmberEclipse::Ritual Ritual;
    EmberRitualBridge::HuntCharge PactHunt;
    uint64 RitualSerial=0;uint32 RitualSeed=0;
    TWeakObjectPtr<AEmberWraith> RitualEnemy;
    UPROPERTY() TObjectPtr<UStaticMeshComponent> RitualSeal;
    FVector SealPosition=FVector::ZeroVector;float SealHold=0;int32 SealStage=0,SealIndex=-1;
    EmberBellEye::State BellEye;
    EmberRitualMind::State RitualMind;
    EmberRitualMind::Emitters RitualPracticals{};
    void UpdateRitualMind(AEmberRunner* Runner,float Dt);
    void ResetRitualMind(){RitualMind.Reset(RitualSeed);}
    bool VerifyRitualMindRuntime(AEmberRunner* Runner);
    UPROPERTY() TArray<TObjectPtr<UStaticMeshComponent>> BellEyeMarks;
    FVector BellEyeCenter=FVector::ZeroVector;float BellFloorNotice=0.f;
    bool BellRuntimeLive()const;
    bool PrepareBellEye(AEmberRunner* Runner);
    void UpdateBellEye(AEmberRunner* Runner,float Dt);
    void ResetBellEye();
    bool VerifyBellEyeRuntime(AEmberRunner* Runner);
    void ResetRitual();
    void UpdateRitual(AEmberRunner* Runner,float Dt);
    bool AcceptRitualSeal(AEmberRunner* Runner,int32 Stage,int32 Index,uint64 Serial);
    bool SpawnRitualGate();
    bool ChooseRitual(AEmberRunner* Runner,int32 Index);
    bool VerifyRitualRuntime(AEmberRunner* Runner);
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
    EmberVideo::Selection VideoSmokeOriginal{},VideoSmokeTarget{};
    float VideoSmokeScale=100.f;
    bool PrepareVideoSmoke();
    bool VerifyVideoSmoke(bool bTarget)const;
    void RestoreVideoSmokeDraft();
};

UCLASS()
class EMBERUE_API AEmberArenaHud : public AHUD
{
    GENERATED_BODY()
public:
    virtual void DrawHUD() override;
};
