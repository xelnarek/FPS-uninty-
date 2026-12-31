#include "EmberArena.h"
#include "EmberMagicVisual.h"
#include "EmberCalling.h"
#include "EmberKnightVisual.h"
#include "EmberOrganicVisual.h"
#include "EmberObserverEye.h"
#include "EmberPressure.h"
#include "EmberLighting.h"
#include "EmberModularFloorRules.h"
#include "EmberGrimLook.h"
#include "Misc/CommandLine.h"
#include "Misc/Parse.h"
#include "HAL/PlatformTime.h"
#include "HAL/PlatformMisc.h"
#include "HAL/IConsoleManager.h"
#include "Engine/StaticMesh.h"
#include "Materials/MaterialInstanceDynamic.h"
#include "Kismet/GameplayStatics.h"
#include "Camera/CameraComponent.h"
#include "Components/CapsuleComponent.h"
#include "Components/SphereComponent.h"
#include "Components/BoxComponent.h"
#include "Components/StaticMeshComponent.h"
#include "Components/DirectionalLightComponent.h"
#include "Components/PointLightComponent.h"
#include "Components/SpotLightComponent.h"
#include "Components/ExponentialHeightFogComponent.h"
#include "Components/InputComponent.h"
#include "Engine/StaticMeshActor.h"
#include "Engine/DirectionalLight.h"
#include "Engine/PointLight.h"
#include "Engine/SpotLight.h"
#include "Engine/ExponentialHeightFog.h"
#include "Engine/Canvas.h"
#include "Engine/World.h"
#include "EngineUtils.h"
#include "GameFramework/CharacterMovementComponent.h"
#include "GameFramework/PlayerStart.h"
#include "GameFramework/PlayerController.h"
#include "HAL/PlatformMemory.h"

namespace {
constexpr float SafeRadius=3490.f;
bool GrimLookRequested(){return FParse::Param(FCommandLine::Get(),TEXT("EmberGrimLook"));}
FLinearColor LookColor(EmberGrimLook::RGB C){return FLinearColor(C.R,C.G,C.B);}
FVector4 LookVector(EmberGrimLook::RGBA C){return FVector4(C.R,C.G,C.B,C.W);}

UStaticMesh* LoadEmberMesh(const TCHAR* Name)
{
    const FString Path=FString::Printf(TEXT("/Game/Ember/Meshes/%s.%s"),Name,Name);
    return LoadObject<UStaticMesh>(nullptr,*Path);
}
UStaticMesh* EngineMesh(const TCHAR* Name)
{
    const FString Path=FString::Printf(TEXT("/Engine/BasicShapes/%s.%s"),Name,Name);
    return LoadObject<UStaticMesh>(nullptr,*Path);
}
AStaticMeshActor* Place(UWorld* W,UStaticMesh* Shape,FVector Location,FVector Scale,bool Collision,bool Visible=true)
{
    if(!Shape) return nullptr;
    AStaticMeshActor* A=W->SpawnActor<AStaticMeshActor>(Location,FRotator::ZeroRotator);
    if(!A) return nullptr;
    auto* C=A->GetStaticMeshComponent();
    C->SetMobility(EComponentMobility::Movable);
    C->SetStaticMesh(Shape);
    C->SetCollisionProfileName(Collision?TEXT("BlockAll"):TEXT("NoCollision"));
    C->SetVisibility(Visible);
    A->SetActorScale3D(Scale);
    if(!Visible) C->SetCastShadow(false);
    C->SetMobility(EComponentMobility::Static); // immutable environment, VSM cache and Nanite
    return A;
}
constexpr const TCHAR* ModularFloorPath=TEXT("/Game/Ember/LookDev/ModularFloor/SM_ModularAbyssFloor.SM_ModularAbyssFloor");
constexpr const TCHAR* ModularMaterialFolder=TEXT("/Game/Ember/LookDev/ModularFloor/Import/");
bool ValidModularFloor(UStaticMesh* Mesh)
{
    if(!Mesh||Mesh->GetPathName()!=ModularFloorPath||Mesh->GetNumLODs()<1||Mesh->GetStaticMaterials().Num()!=1)return false;
    auto* Mat=Mesh->GetMaterial(0);
    if(!Mat||!Mat->GetPathName().StartsWith(ModularMaterialFolder)||Mat->GetBlendMode()!=BLEND_Opaque||Mat->IsTwoSided())return false;
    const auto Bounds=Mesh->GetBounds();
    const auto Min=Bounds.Origin-Bounds.BoxExtent,Max=Bounds.Origin+Bounds.BoxExtent;
    return EmberModularFloor::LocalBounds(Min.X,Min.Y,Min.Z,Max.X,Max.Y,Max.Z);
}
bool ModularSurfaceReady(UStaticMeshComponent* Surface,UStaticMesh* Candidate)
{
    if(!Surface||!ValidModularFloor(Candidate)||Surface->GetStaticMesh()!=Candidate||
        Surface->GetMaterial(0)!=Candidate->GetMaterial(0)||!Surface->IsVisible()||
        Surface->GetCollisionEnabled()!=ECollisionEnabled::NoCollision)return false;
    if(!Surface->GetComponentLocation().Equals(FVector(0,0,1),.01)||
        !Surface->GetComponentTransform().GetScale3D().Equals(FVector(1),.001)||
        !Surface->GetComponentRotation().Equals(FRotator::ZeroRotator,.01))return false;
    const auto Min=Surface->Bounds.Origin-Surface->Bounds.BoxExtent;
    const auto Max=Surface->Bounds.Origin+Surface->Bounds.BoxExtent;
    return EmberModularFloor::WorldBounds(Min.X,Min.Y,Min.Z,Max.X,Max.Y,Max.Z);
}
bool TryModularFloor(UStaticMeshComponent* Surface,UStaticMesh* Dry,UStaticMesh* Candidate)
{
    // Validate the actual generated mesh and its slot material before modifying
    // the existing single visual component. Never touch the collision disc.
    if(!Surface||!Dry||Surface->GetStaticMesh()!=Dry||Surface->GetCollisionEnabled()!=ECollisionEnabled::NoCollision||!ValidModularFloor(Candidate))return false;
    Surface->SetMobility(EComponentMobility::Movable);
    const bool bAssigned=Surface->SetStaticMesh(Candidate);
    Surface->SetCollisionProfileName(TEXT("NoCollision"));
    Surface->SetMobility(EComponentMobility::Static);
    Surface->UpdateBounds();
    if(bAssigned&&ModularSurfaceReady(Surface,Candidate))return true;
    Surface->SetMobility(EComponentMobility::Movable);
    Surface->SetStaticMesh(Dry);
    Surface->SetCollisionProfileName(TEXT("NoCollision"));
    Surface->SetMobility(EComponentMobility::Static);
    Surface->UpdateBounds();
    return false;
}
#if !UE_BUILD_SHIPPING
bool ModularColliderReady(UWorld* W,AStaticMeshActor* Disc,UStaticMesh* Cylinder)
{
    if(!W||!Disc||!Cylinder||!Disc->GetActorLocation().Equals(FVector(0,0,-26),.01)||
        !Disc->GetActorScale3D().Equals(FVector(72.f,72.f,.5f),.001)||!FMath::IsNearlyEqual(SafeRadius,3490.f,.001f))return false;
    auto* C=Disc->GetStaticMeshComponent();
    if(!C||C->GetStaticMesh()!=Cylinder||C->GetCollisionProfileName()!=FName(TEXT("BlockAll"))||
        C->GetCollisionEnabled()==ECollisionEnabled::NoCollision||C->IsVisible())return false;
    // At centre and safe near-rim, the actual query must hit the independent
    // invisible blocking Cylinder, not the optional decorative mesh.
    for(const FVector At:{FVector(0),FVector(3400,0,0),FVector(0,-3400,0)}){
        FHitResult Hit;
        if(!W->LineTraceSingleByChannel(Hit,At+FVector(0,0,150),At-FVector(0,0,150),ECC_Visibility)||
            Hit.GetComponent()!=C||!FMath::IsNearlyEqual(Hit.ImpactPoint.Z,-1.,2.))return false;
    }
    return true;
}
#endif
}

AEmberRunner::AEmberRunner()
{
    PrimaryActorTick.bCanEverTick=true;
    GetCapsuleComponent()->InitCapsuleSize(34.f,88.f);
    Eyes=CreateDefaultSubobject<UCameraComponent>(TEXT("Eyes"));
    Eyes->SetupAttachment(GetCapsuleComponent());
    Eyes->SetRelativeLocation(FVector(0,0,66));
    Eyes->bUsePawnControlRotation=true;
    // Native UE first-person geometry compression: camera/aim FOV are untouched.
    Eyes->bEnableFirstPersonScale=true;Eyes->FirstPersonScale=.40f;
    bUseControllerRotationYaw=true;
    GetCharacterMovement()->bOrientRotationToMovement=false;
    GetCharacterMovement()->MaxWalkSpeed=780.f;
    GetCharacterMovement()->JumpZVelocity=620.f;
    GetCharacterMovement()->AirControl=.6f;
    Relic=CreateDefaultSubobject<UStaticMeshComponent>(TEXT("Relic"));
    Relic->SetupAttachment(Eyes);
    Relic->SetRelativeLocation(FVector(84,46,-28));
    Relic->SetRelativeScale3D(FVector(.12f));
    Relic->SetCastShadow(false);
    Relic->FirstPersonPrimitiveType=EFirstPersonPrimitiveType::FirstPerson;
    Relic->SetCollisionEnabled(ECollisionEnabled::NoCollision);
    PulseGlow=CreateDefaultSubobject<UPointLightComponent>(TEXT("PulseGlow"));
    PulseGlow->SetupAttachment(Eyes); PulseGlow->SetRelativeLocation(FVector(80,0,0));
    PulseGlow->SetCastShadows(false); PulseGlow->SetAttenuationRadius(480.f);
    PulseGlow->SetLightColor(FLinearColor(1.f,.24f,.06f)); PulseGlow->SetIntensity(0.f);
}
void AEmberRunner::BeginPlay(){
    Super::BeginPlay();
    Weapons={LoadEmberMesh(TEXT("SM_Orb")),LoadEmberMesh(TEXT("SM_Lance")),LoadEmberMesh(TEXT("SM_Star"))};
    Weapons.Add(LoadEmberMesh(TEXT("SM_EmberCenser")));Weapons.Add(LoadEmberMesh(TEXT("SM_VoidGrimoire")));
    for(int32 I=0;I<Weapons.Num();++I)if(Weapons[I])ArmoryMask|=1u<<I;
    UE_LOG(LogTemp,Display,TEXT("EMBER ARMORY ART mask=%u"),ArmoryMask);
    UE_LOG(LogTemp,Display,TEXT("EMBER RELIC %s"),Weapons[0]&&Weapons[1]&&Weapons[2]?TEXT("READY"):TEXT("IMPORT REQUIRED"));
    SetupMagic();
    Crossbow=LoadEmberMesh(TEXT("SM_DarkCrossbow"));
    auto MakeModel=[this](UStaticMesh* ModelMesh){
        auto* Part=NewObject<UStaticMeshComponent>(this);
        AddInstanceComponent(Part);
        Part->SetupAttachment(GetRootComponent());
        Part->SetAbsolute(true,true,true);
        Part->SetMobility(EComponentMobility::Movable);
        Part->SetCollisionEnabled(ECollisionEnabled::NoCollision);
        Part->SetCanEverAffectNavigation(false);
        Part->SetVisibility(false);
        Part->SetStaticMesh(ModelMesh);
        Part->RegisterComponent();
        return Part;
    };
    Witch=MakeModel(LoadEmberMesh(TEXT("SM_Joanna")));
    Kluska=MakeModel(LoadEmberMesh(TEXT("SM_Kluska")));
    Kluska->SetWorldScale3D(FVector(.81f));
    UE_LOG(LogTemp,Display,TEXT("EMBER DARK HOUSE %s"),Witch->GetStaticMesh()&&Kluska->GetStaticMesh()&&Crossbow?TEXT("READY"):TEXT("IMPORT REQUIRED"));
    Equip(EmberCalling::StartingFocus(Trial.Role));
    // Filmic ACES output: restrained highlight rolloff, readable midtones and
    // less cyan contamination. Keep eye adaptation disabled (project setting).
    auto& Grade=Eyes->PostProcessSettings;
    Grade.bOverride_AutoExposureBias=true;
    Grade.AutoExposureBias=EmberLighting::ExposureBias;
    Grade.bOverride_BloomIntensity=true;
    Grade.BloomIntensity=EmberLighting::Bloom;
    Grade.bOverride_BloomThreshold=true;
    Grade.BloomThreshold=EmberLighting::BloomThreshold;
    Grade.bOverride_ColorSaturation=true;
    Grade.ColorSaturation=FVector4(1.f,.94f,.87f,.88f);
    Grade.bOverride_ColorGammaShadows=true;
    Grade.ColorGammaShadows=FVector4(1.02f,1.04f,1.06f,1.04f);
    Grade.bOverride_ColorGainShadows=true;
    Grade.ColorGainShadows=FVector4(.91f,.95f,1.f,1.f);
    Grade.bOverride_FilmSlope=true;Grade.FilmSlope=.86f;
    Grade.bOverride_FilmToe=true;Grade.FilmToe=.52f;
    Grade.bOverride_FilmShoulder=true;Grade.FilmShoulder=.30f;
    Grade.bOverride_FilmBlackClip=true;Grade.FilmBlackClip=0.f;
    Grade.bOverride_FilmWhiteClip=true;Grade.FilmWhiteClip=.035f;
    if(GrimLookRequested()){
        using namespace EmberGrimLook;
        Grade.AutoExposureBias=Exposure;Grade.BloomIntensity=Bloom;Grade.BloomThreshold=BloomThreshold;
        Grade.ColorSaturation=LookVector(Saturation);
        Grade.bOverride_ColorSaturationShadows=true;Grade.ColorSaturationShadows=LookVector(ShadowSaturation);
        Grade.ColorGammaShadows=LookVector(ShadowGamma);Grade.ColorGainShadows=LookVector(ShadowGain);
        Grade.bOverride_ColorGainMidtones=true;Grade.ColorGainMidtones=LookVector(MidtoneGain);
        Grade.bOverride_ColorSaturationMidtones=true;Grade.ColorSaturationMidtones=LookVector(MidtoneSaturation);
        Grade.bOverride_ColorGainHighlights=true;Grade.ColorGainHighlights=LookVector(HighlightGain);
        Grade.bOverride_ColorSaturationHighlights=true;Grade.ColorSaturationHighlights=LookVector(HighlightSaturation);
        Grade.FilmSlope=FilmSlope;Grade.FilmToe=FilmToe;Grade.FilmShoulder=FilmShoulder;Grade.FilmWhiteClip=FilmWhiteClip;
        UE_LOG(LogTemp,Display,TEXT("EMBER GRIM LOOKDEV ACTIVE: exposure %.2f, bloom %.2f, threshold %.2f; split-tone color only"),Exposure,Bloom,BloomThreshold);
    }
    Eyes->PostProcessSettings.bOverride_VignetteIntensity=true;
    Eyes->PostProcessSettings.VignetteIntensity=.24f;
}
void AEmberRunner::SetupPlayerInputComponent(UInputComponent* Input)
{
    Super::SetupPlayerInputComponent(Input);
    check(Input);
    Input->BindAxis("MoveForward",this,&AEmberRunner::MoveForward);
    Input->BindAxis("MoveRight",this,&AEmberRunner::MoveRight);
    Input->BindAxis("Turn",this,&AEmberRunner::Turn);
    Input->BindAxis("LookUp",this,&AEmberRunner::Look);
    Input->BindAction("Jump",IE_Pressed,this,&AEmberRunner::StartJump);
    Input->BindAction("Jump",IE_Released,this,&ACharacter::StopJumping);
    Input->BindAction("Pulse",IE_Pressed,this,&AEmberRunner::StartPulse);
    Input->BindAction("Pulse",IE_Released,this,&AEmberRunner::StopPulse);
    Input->BindAction("AlternateAttack",IE_Pressed,this,&AEmberRunner::StartAlternate);
    Input->BindAction("AlternateAttack",IE_Released,this,&AEmberRunner::StopAlternate);
    Input->BindAction("SpecialAttack",IE_Pressed,this,&AEmberRunner::SpecialAttack);
    Input->BindAction("WheelNext",IE_Pressed,this,&AEmberRunner::WheelNext);
    Input->BindAction("WheelPrevious",IE_Pressed,this,&AEmberRunner::WheelPrevious);
    Input->BindAction("TalentTree",IE_Pressed,this,&AEmberRunner::OpenTree);
    Input->BindAction("Hound",IE_Pressed,this,&AEmberRunner::SendHound);
    Input->BindAction("SwitchFocus",IE_Pressed,this,&AEmberRunner::SwitchFocus);
    Input->BindAction("RitualFocus",IE_Pressed,this,&AEmberRunner::CycleRitualFocus);
    Input->BindAction("RiftStep",IE_Pressed,this,&AEmberRunner::RiftStep);
    Input->BindAction("Restart",IE_Pressed,this,&AEmberRunner::Restart);
    Input->BindAction("MenuUp",IE_Pressed,this,&AEmberRunner::MenuUp);
    Input->BindAction("MenuDown",IE_Pressed,this,&AEmberRunner::MenuDown);
    Input->BindAction("MenuConfirm",IE_Pressed,this,&AEmberRunner::MenuConfirm);
    Input->BindAction("MenuEscape",IE_Pressed,this,&AEmberRunner::MenuEscape);
}
bool AEmberRunner::CanRun()const
{
    const auto* G=GetWorld()?GetWorld()->GetAuthGameMode<AEmberArenaMode>():nullptr;
    return G&&G->CanPlay()&&bFlowActive&&!bFallen;
}
void AEmberRunner::StartPulse(){
    if(!CanRun()){if(auto* G=GetWorld()->GetAuthGameMode<AEmberArenaMode>())if(!G->IsNativeSmoke())G->MenuClick();return;}
    bPulseHeld=true;if(!bAltHeld)Pulse();
}
void AEmberRunner::StopPulse(){bPulseHeld=false;}
void AEmberRunner::StartAlternate(){if(CanRun()){bAltHeld=true;CastArmory(EmberArmory::Attack::Alternate);}}
void AEmberRunner::StopAlternate(){bAltHeld=false;}
void AEmberRunner::SpecialAttack(){if(CanRun())CastArmory(EmberArmory::Attack::Special);}
void AEmberRunner::StartJump(){if(CanRun())Jump();}
void AEmberRunner::Restart(){if(auto* G=GetWorld()->GetAuthGameMode<AEmberArenaMode>())G->HandleMenu(EmberFlow::Command::Retry);}
void AEmberRunner::OpenTree(){
    if(auto* G=GetWorld()->GetAuthGameMode<AEmberArenaMode>())G->HandleMenu(EmberFlow::Command::Tree);
}
void AEmberRunner::MenuUp(){if(auto* G=GetWorld()->GetAuthGameMode<AEmberArenaMode>())G->MenuNavigate(-1);}
void AEmberRunner::MenuDown(){if(auto* G=GetWorld()->GetAuthGameMode<AEmberArenaMode>())G->MenuNavigate(1);}
void AEmberRunner::MenuConfirm(){if(auto* G=GetWorld()->GetAuthGameMode<AEmberArenaMode>())if(!G->IsNativeSmoke())G->MenuConfirm();}
void AEmberRunner::MenuEscape(){if(auto* G=GetWorld()->GetAuthGameMode<AEmberArenaMode>())if(!G->IsNativeSmoke())G->HandleMenu(EmberFlow::Command::Escape);}
void AEmberRunner::MoveForward(float V){if(CanRun()&&Trial.DashLeft<=0)AddMovementInput(GetActorForwardVector(),V);}
void AEmberRunner::MoveRight(float V){if(CanRun()&&Trial.DashLeft<=0)AddMovementInput(GetActorRightVector(),V);}
void AEmberRunner::Turn(float V){if(CanRun())AddControllerYawInput(V*MouseSensitivity);}
void AEmberRunner::Look(float V){if(CanRun())AddControllerPitchInput(V*MouseSensitivity);}
void AEmberRunner::ApplyControlSettings(float Sensitivity,float Fov){
    MouseSensitivity=Sensitivity;BaseFov=Fov;Eyes->SetFieldOfView(Fov);
}
void AEmberRunner::SetFlowActive(bool bActive){
    if(bFlowActive==bActive)return;
    auto* Movement=GetCharacterMovement();
    bFlowActive=bActive;bPulseHeld=bAltHeld=false;StopJumping();
    bViewLookReady=false; // no stale mouse delta after resuming
    PulseGlow->SetIntensity(0.f);GlowUntil=0.f;
    if(bActive&&!bFallen){
        Movement->SetMovementMode(SuspendedMovement==MOVE_Walking?MOVE_Walking:MOVE_Falling);
        Movement->Velocity=SuspendedVelocity;
    }else{
        SuspendedVelocity=Movement->Velocity;SuspendedMovement=uint8(Movement->MovementMode);
        Movement->StopMovementImmediately();Movement->DisableMovement();
    }
}
void AEmberRunner::ResetRunState(){
    const auto ChosenRole=Trial.Role;Trial=EmberRun::Trial{};Trial.Role=ChosenRole;WeaponMastery={};
    Equip(EmberCalling::StartingFocus(Trial.Role));
    Hunt={};Marked.Reset();Pursued.Reset();Exposed.Reset();
    Kluska->SetWorldLocationAndRotation(FVector(175,-110,1),FRotator::ZeroRotator);
    LastThreat=-1;LastDamage=DamageBearing=0.f;
    Health=Trial.MaxHP();HitMarker=CriticalMarker=DamageFlash=Kickback=0;
    ResetMagicVisuals();
    ViewMotion.Reset();bViewLookReady=false;ApplyViewModelPose();
    Eyes->PostProcessSettings.VignetteIntensity=.24f;
    Kills=0;bFallen=false;bPulseHeld=bAltHeld=false;StopJumping();
    NextPulse=NextSpecial=GlowUntil=0.f;PulseGlow->SetIntensity(0.f);
    SetActorLocationAndRotation(FVector(0,0,110),FRotator::ZeroRotator,false,nullptr,ETeleportType::TeleportPhysics);
    if(auto* C=GetController())C->SetControlRotation(FRotator::ZeroRotator);
    auto* Movement=GetCharacterMovement();Movement->StopMovementImmediately();Movement->DisableMovement();
    SuspendedVelocity=FVector::ZeroVector;SuspendedMovement=uint8(MOVE_Falling);bFlowActive=false;
}
void AEmberRunner::Tick(float Dt)
{
    Super::Tick(Dt);
    if(!CanRun())return;
    const auto* Mode=GetWorld()->GetAuthGameMode<AEmberArenaMode>();
    const float Age=Mode->Age;
    const float Step=Trial.Tick(Dt);
    if(Step>0)AddActorWorldOffset(StepDirection*Step,true);
    HitMarker=FMath::Max(0.f,HitMarker-Dt);
    CriticalMarker=FMath::Max(0.f,CriticalMarker-Dt);
    TickSparks(Dt);
    Kickback*=FMath::Exp(-16.f*Dt);
    // Weapon motion never changes the player camera or reticle.
    DamageFlash=FMath::Max(0.f,DamageFlash-Dt);
    Eyes->PostProcessSettings.VignetteIntensity=.24f+Mode->ObserverStress(this)*.0028f;
    if(bAltHeld)CastArmory(EmberArmory::Attack::Alternate);else if(bPulseHeld)Pulse();
    if(GlowUntil>0.f){
        if(Age>=GlowUntil){PulseGlow->SetIntensity(0.f);GlowUntil=0.f;}
        else PulseGlow->SetIntensity(EmberMagicVisual::Style(int32(Form)).CastLight*Kickback*
            EmberMagicVisual::Envelope(1.f-(GlowUntil-Age)/.09f));
    }
    FVector P=GetActorLocation();
    const float Radius=FVector2D(P.X,P.Y).Size();
    if(Radius>SafeRadius){
        const FVector Normal(P.X/Radius,P.Y/Radius,0);
        P.X*=SafeRadius/Radius; P.Y*=SafeRadius/Radius; SetActorLocation(P,false,nullptr,ETeleportType::TeleportPhysics);
        auto* Movement=GetCharacterMovement(); const double Out=FVector::DotProduct(Movement->Velocity,Normal);
        if(Out>0)Movement->Velocity-=Normal*Out;
    }
    if(P.Z< -100.f){SetActorLocation(FVector(0,0,110),false,nullptr,ETeleportType::TeleportPhysics);GetCharacterMovement()->StopMovementImmediately();}
    TickViewModel(Dt);
    if(IsJoanna())TickHound(Dt,Age);
    TickBolts(Dt);
}
void AEmberRunner::TickViewModel(float Dt)
{
    const auto* Move=GetCharacterMovement();
    const FVector Velocity=GetVelocity();
    const FRotator LookNow=GetController()?GetController()->GetControlRotation():Eyes->GetComponentRotation();
    const float SafeDt=FMath::Max(.001f,Dt);
    const float DX=bViewLookReady?FMath::FindDeltaAngleDegrees(ViewLastLook.Yaw,LookNow.Yaw)/(SafeDt*240.f):0.f;
    const float DY=bViewLookReady?FMath::FindDeltaAngleDegrees(ViewLastLook.Pitch,LookNow.Pitch)/(SafeDt*240.f):0.f;
    ViewLastLook=LookNow;bViewLookReady=true;
    ViewMotion.Update(float(Velocity.Size2D()/780.),float(FVector::DotProduct(Velocity,GetActorRightVector())/780.),
        float(Velocity.Z/620.),DX,DY,Move->IsMovingOnGround(),Trial.DashLeft>0,Dt);
    ApplyViewModelPose();
}
void AEmberRunner::ApplyViewModelPose()
{
    if(!Relic||!Relic->GetStaticMesh())return;
    const auto Bounds=Relic->GetStaticMesh()->GetBounds();
    int32 W=0,H=0;
    if(auto* PC=Cast<APlayerController>(GetController()))PC->GetViewportSize(W,H);
    const float Aspect=W>0&&H>0?float(W)/float(H):Eyes->AspectRatio;
    const bool Bow=IsJoanna()&&Crossbow;
    const float Recoil=FMath::Clamp(ViewMotion.Recoil.Pos,0.f,1.f);
    const float Step=FMath::Clamp(ViewMotion.Speed.Pos,0.f,1.f);
    const float Bob=FMath::Sin(ViewMotion.Phase)*Step;
    const float Land=FMath::Clamp(ViewMotion.Land.Pos,0.f,.7f);
    const float Dip=FMath::Clamp(ViewMotion.Switch.Pos,0.f,.7f);
    const auto Fit=EmberViewMotion::Fit(BaseFov,Aspect,Recoil,
        .59f+.026f*ViewMotion.Side.Pos+.012f*Bob,
        .55f+.026f*ViewMotion.Lift.Pos+.018f*FMath::Abs(Bob)+.035f*Land+.035f*Dip);
    const float Pitch=Bow?9.f:Form==EmberRun::Focus::Star?48.f:14.f;
    const float Yaw=Bow?-13.f:Form==EmberRun::Focus::Orb?0.f:-12.f;
    const float Roll=Bow?2.f:Form==EmberRun::Focus::Orb?18.f:Form==EmberRun::Focus::Star?12.f:0.f;
    const FRotator Rotation(Pitch+9.f*Recoil+4.f*ViewMotion.Pitch.Pos-6.f*Land-8.f*Dip,
        Yaw+6.f*ViewMotion.Yaw.Pos+2.f*Bob,Roll+6.f*ViewMotion.Roll.Pos+2.5f*Bob);
    const float Scale=Fit.Radius/FMath::Max(1.f,float(Bounds.SphereRadius));
    Relic->SetRelativeScale3D(FVector(Scale));
    // Imported pivot can be off-centre. Fit actual mesh bounds, not a guessed scale.
    Relic->SetRelativeLocationAndRotation(FVector(Fit.Distance,Fit.Right,-Fit.Down)-Rotation.RotateVector(Bounds.Origin*Scale),Rotation);
    if(Core){
        const float CoreLocalScale=FMath::Clamp(float(Bounds.SphereRadius)*EmberMagicVisual::CoreFraction(int32(Form),Bow,Recoil)/50.f,.015f,.42f);
        Core->SetRelativeLocation(Bounds.Origin);
        Core->SetRelativeScale3D(FVector(CoreLocalScale));
    }
}
void AEmberRunner::Hurt(float Amount,int32 SourceKind,const FVector& From)
{
    if(!CanRun()||Amount<=0)return;
    auto* G=GetWorld()->GetAuthGameMode<AEmberArenaMode>();
    // Nonnegative IDs are actual enemy-source attacks; -1 is environmental/test damage.
    const float Incoming=G&&SourceKind>=0?G->RitualPactIncomingMultiplier():1.f;
    const bool Perfect=Trial.DashLeft>0&&!Trial.Evaded;
    const float Actual=Trial.DamageTaken(Amount*Incoming);
    if(Perfect&&Trial.Has(EmberRun::Path::Shade,3))Health=FMath::Min(Trial.MaxHP(),Health+8.f);
    if(Actual<=0)return;
    Health=FMath::Max(0.f,Health-Actual);
    LastThreat=SourceKind;LastDamage=Actual;
    DamageBearing=(From-GetActorLocation()).Rotation().Yaw;
    DamageFlash=.42f;
    G->Cue(Health<=0?TEXT("Fallen"):TEXT("Hurt"));
    if(Health<=0){bFallen=true;G->HandleMenu(EmberFlow::Command::Finish);}
}
AEmberWraith::AEmberWraith()
{
    PrimaryActorTick.bCanEverTick=true;
    Body=CreateDefaultSubobject<UCapsuleComponent>(TEXT("Body"));
    Body->InitCapsuleSize(42.f,70.f);
    Body->SetCollisionProfileName(TEXT("BlockAllDynamic"));
    Body->SetCollisionResponseToChannel(ECC_Visibility,ECR_Block);
    RootComponent=Body;
    Shape=CreateDefaultSubobject<UStaticMeshComponent>(TEXT("Shape"));
    Shape->SetupAttachment(Body);
    Shape->SetCollisionEnabled(ECollisionEnabled::NoCollision);
    Torso=CreateDefaultSubobject<UBoxComponent>(TEXT("Torso"));
    WeakPoint=CreateDefaultSubobject<USphereComponent>(TEXT("WeakPoint"));
    auto ConfigureZone=[this](UPrimitiveComponent* Zone){
        Zone->SetupAttachment(Shape);
        Zone->SetCollisionEnabled(ECollisionEnabled::NoCollision);
        Zone->SetCollisionResponseToAllChannels(ECR_Ignore);
        Zone->SetCollisionResponseToChannel(ECC_Visibility,ECR_Block);
        Zone->SetGenerateOverlapEvents(false);
        Zone->SetCanEverAffectNavigation(false);
    };
    ConfigureZone(Torso);ConfigureZone(WeakPoint);
    Eye=CreateDefaultSubobject<UStaticMeshComponent>(TEXT("EmberEye"));
    Eye->SetupAttachment(WeakPoint);
    Eye->SetCollisionEnabled(ECollisionEnabled::NoCollision);
    Eye->SetCastShadow(false);
}
void AEmberWraith::Configure(UStaticMesh* Imported,int32 Kind,bool bEffects)
{
    KindId=FMath::Clamp(Kind,0,EmberEnemyRules::VariantCount-1);
    if(Imported){
        Shape->SetStaticMesh(Imported);
        const auto B=Imported->GetBounds();
        const float Height[]={158,99,168,173,104,235,195};
        static_assert(sizeof(Height)/sizeof(Height[0])==EmberEnemyRules::VariantCount,"Missing enemy height");
        const float TargetHeight=bEffects?Height[KindId]:150.f;
        const float HalfHeight=bEffects?TargetHeight*.5f:70.f;
        const float Size=FMath::Clamp(TargetHeight/FMath::Max(1.f,float(B.BoxExtent.Z*2)),.4f,2.f);
        if(bEffects){
            // Preserve a common foot plane while aligning shot and movement collision.
            FVector P=GetActorLocation();
            P.Z+=HalfHeight-70.f;
            SetActorLocation(P);
            Body->SetCapsuleHalfHeight(HalfHeight);
            // Gameplay uses a capsule. Aim queries follow the animated mesh in local space.
            Body->SetCollisionResponseToChannel(ECC_Visibility,ECR_Ignore);
            Torso->SetRelativeLocation(B.Origin);
            Torso->SetBoxExtent(B.BoxExtent*FVector(.78,.78,.96));
            Torso->SetCollisionEnabled(ECollisionEnabled::QueryOnly);
            const float Elevation[]={.42f,.08f,.14f,.38f,0.f,.22f,.30f};
            static_assert(sizeof(Elevation)/sizeof(Elevation[0])==EmberEnemyRules::VariantCount,"Missing enemy weak point");
            const float Radius=FMath::Min(18.f,TargetHeight*.135f)/Size;
            WeakPoint->SetRelativeLocation(B.Origin+FVector(B.BoxExtent.X,0,B.BoxExtent.Z*Elevation[KindId]));
            WeakPoint->SetSphereRadius(Radius);
            WeakPoint->SetCollisionEnabled(ECollisionEnabled::QueryOnly);
            Eye->SetStaticMesh(EngineMesh(TEXT("Sphere")));
            // The visual slit is intentionally much smaller than the unchanged
            // collision sphere. It is an indication, never the hitbox itself.
            const auto OrganicMarker=EmberOrganicVisual::Weakpoint(KindId);
            const FVector EyeScale=KindId==0?FVector(EmberKnightVisual::Depth,EmberKnightVisual::Width,EmberKnightVisual::Height):
                EmberOrganicVisual::AuthoredFace(KindId)?FVector(OrganicMarker.Depth,OrganicMarker.Width,OrganicMarker.Height):FVector(.65,1,.69);
            Eye->SetRelativeScale3D(EyeScale*(Radius/50.f));
        }
        Shape->SetRelativeScale3D(FVector(Size));
        Shape->SetRelativeLocation(FVector(-B.Origin.X*Size,-B.Origin.Y*Size,
            -HalfHeight-(B.Origin.Z-B.BoxExtent.Z)*Size));
    }else{
        Shape->SetStaticMesh(EngineMesh(TEXT("Sphere")));
        Shape->SetRelativeScale3D(FVector(.85f,.85f,1.3f));
        Shape->SetRelativeLocation(FVector::ZeroVector);
    }
    RestLocation=Shape->GetRelativeLocation();RestScale=Shape->GetRelativeScale3D();RestRotation=Shape->GetRelativeRotation();
    Durability=EmberEnemyRules::Get(KindId).Health;Attack.Reset();HitFlash=DeathLeft=0.f;bDying=false;bRitualDefeatReported=false;MotionBlend=0.f;
    SupportTarget.Reset();SupportScanLeft=0.f;
    // Rendering benchmark preserves its original three static meshes and allocates no combat effects.
    if(bEffects){
        if(auto* Mode=GetWorld()->GetAuthGameMode<AEmberArenaMode>())
            Durability*=EmberPressure::Vitality(Mode->Age);
        Side=GetUniqueID()%2?1.f:-1.f;
        Stride=float(GetUniqueID()%100)*.0628f;
        BuildEffects();
    }
    MaximumDurability=Durability;
}
void AEmberWraith::BuildEffects()
{
    if(Marks.Num())return;
    Shape->SetMobility(EComponentMobility::Movable);
    UStaticMesh* Marker=EngineMesh(TEXT("Sphere"));if(!Marker)return;
    if(auto* Ink=LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/Ember/Materials/M_EmberRadiance.M_EmberRadiance"))){
        MarkInk=UMaterialInstanceDynamic::Create(Ink,this);
        if(KindId==0){
            // Separate muted slit: tell/strike marks still use their original
            // shared bright warning tint, without blooming the Knight's eye.
            if(auto* KnightInk=UMaterialInstanceDynamic::Create(Ink,this)){
                KnightInk->SetVectorParameterValue(FName(TEXT("Color")),FLinearColor(EmberKnightVisual::Red,EmberKnightVisual::Green,EmberKnightVisual::Blue));
                Eye->SetMaterial(0,KnightInk);Eye->SetVisibility(true);
            }else Eye->SetVisibility(false);
        }else if(EmberOrganicVisual::AuthoredFace(KindId)){
            if(auto* FaceInk=UMaterialInstanceDynamic::Create(Ink,this)){
                const auto Face=EmberOrganicVisual::Weakpoint(KindId);
                FaceInk->SetVectorParameterValue(FName(TEXT("Color")),FLinearColor(Face.Red,Face.Green,Face.Blue));
                Eye->SetMaterial(0,FaceInk);Eye->SetVisibility(true);
            }else Eye->SetVisibility(false);
        }else if(MarkInk)Eye->SetMaterial(0,MarkInk);
    }else if(KindId==0||EmberOrganicVisual::AuthoredFace(KindId))Eye->SetVisibility(false);
    // Four reused mesh marks serve as warning, impact flash and fragments.
    // They never collide, cast shadows, allocate in Tick, or add lights.
    for(int32 I=0;I<4;++I){
        auto* C=NewObject<UStaticMeshComponent>(this,FName(*FString::Printf(TEXT("ThreatMark%d"),I)));
        AddInstanceComponent(C);C->SetupAttachment(Body);C->SetMobility(EComponentMobility::Movable);C->SetStaticMesh(Marker);
        C->SetCollisionEnabled(ECollisionEnabled::NoCollision);C->SetCastShadow(false);C->SetVisibility(false);
        C->RegisterComponent();Marks.Add(C);
        if(!MarkInk&&C->GetMaterial(0))MarkInk=UMaterialInstanceDynamic::Create(C->GetMaterial(0),this);
        if(MarkInk)C->SetMaterial(0,MarkInk);
    }
}
void AEmberWraith::HideMarks(){if(LastMarkStyle<0)return;for(UStaticMeshComponent* C:Marks)if(C)C->SetVisibility(false);LastMarkStyle=-1;}
void AEmberWraith::MoveSwept(const FVector& Delta)
{
    FVector P=GetActorLocation(),To=P+Delta;To.Z=P.Z;
    // Bound a swept step before applying it, rather than teleporting through other bodies.
    const float Radius=FVector2D(To.X,To.Y).Size(),Limit=Special()?EmberSegmentPath::CenterLimit:SafeRadius-70.f;
    if(Radius>Limit){To.X*=Limit/Radius;To.Y*=Limit/Radius;}
    FHitResult Hit;AddActorWorldOffset(To-P,true,&Hit);
    if(Hit.bBlockingHit&&Detour<=0&&Attack.State==EmberEnemyRules::Phase::Pursuit){
        Side=FVector::CrossProduct(GetActorForwardVector(),Hit.Normal).Z>=0?1.f:-1.f;
        Detour=.42f;
    }
}
void AEmberWraith::StartTell(AEmberRunner* Target)
{
    if(!Target||!Attack.Begin(CombatSpec()))return;
    const FVector P=GetActorLocation();FVector Delta=Target->GetActorLocation()-P;Delta.Z=0;
    LockedDirection=Delta.GetSafeNormal();if(LockedDirection.IsNearlyZero())LockedDirection=GetActorForwardVector();
    SetActorRotation(LockedDirection.Rotation());
    const TCHAR* Calls[]={TEXT("Knight"),TEXT("Maw"),TEXT("Oracle"),TEXT("Bell"),TEXT("Shard"),TEXT("Cinder"),TEXT("Wisp")};
    static_assert(sizeof(Calls)/sizeof(Calls[0])==EmberEnemyRules::VariantCount,"Missing enemy cue");
    GetWorld()->GetAuthGameMode<AEmberArenaMode>()->Cue(FName(Calls[KindId]),&P,KindId==3?.88f:.58f);
    WarningCenter=P;
    if(KindId==0)WarningCenter=P+LockedDirection*86.f;
    if(KindId==2||KindId==6){WarningCenter=Target->GetActorLocation();WarningCenter.Z=P.Z;}
    const float Radius=FVector2D(WarningCenter.X,WarningCenter.Y).Size();
    if(Radius>SafeRadius){WarningCenter.X*=SafeRadius/Radius;WarningCenter.Y*=SafeRadius/Radius;}
}
void AEmberWraith::ApplyImpact(AEmberRunner* Target,const FVector& Center)
{
    if(!Target||Target->Health<=0)return;
    const auto S=CombatSpec();const FVector P=Target->GetActorLocation();
    if(EmberEnemyRules::Within((P-Center).SizeSquared2D(),P.Z-Center.Z,S.ImpactRadius,S.Vertical)&&Attack.ConsumeImpact())Target->Hurt(S.Damage,KindId,GetActorLocation());
}
AEmberWraith* AEmberWraith::CurrentSupport(float Radius,const FVector& Center)const
{
    using namespace EmberThreatBehavior;
    if(KindId!=Id(Kind::BellPriest)||GateRole!=EmberEclipse::Gate::None)return nullptr;
    auto* Ally=SupportTarget.Get();
    if(!Ally||Ally==this||SupportHeal(Ally->KindId,Ally->GateRole==EmberEclipse::Gate::None,
        Ally->Alive(),Ally->Durability,Ally->MaximumDurability)<=0.f)return nullptr;
    const FVector Offset=Ally->GetActorLocation()-Center;
    return SupportInRange(float(Offset.SizeSquared2D()),float(Offset.Z),Radius)?Ally:nullptr;
}
void AEmberWraith::UpdateSupportTarget(float Dt)
{
    using namespace EmberThreatBehavior;
    if(KindId!=Id(Kind::BellPriest)||GateRole!=EmberEclipse::Gate::None)return;
    SupportScanLeft=FMath::Max(0.f,SupportScanLeft-Dt);
    if(SupportScanLeft>0.f)return;
    SupportScanLeft=SupportScanInterval;SupportTarget.Reset();
    const FVector P=GetActorLocation();
    float Best=-1.f;int32 Examined=0;
    for(TActorIterator<AEmberWraith> It(GetWorld());It&&Examined<SupportScanCap;++It,++Examined){
        auto* Ally=*It;
        if(!Ally||Ally==this||!CanBeSupported(Ally->KindId,Ally->GateRole==EmberEclipse::Gate::None,Ally->Alive()))continue;
        const FVector Delta=Ally->GetActorLocation()-P;
        const float Sq=float(Delta.SizeSquared2D());
        if(!SupportInRange(Sq,float(Delta.Z),SupportSearchRadius))continue;
        const float Score=SupportPriority(Sq,Ally->Durability,Ally->MaximumDurability);
        if(Score>Best&&SupportNeed(Ally->Durability,Ally->MaximumDurability)>0.f){Best=Score;SupportTarget=Ally;}
    }
}
void AEmberWraith::ReleaseSupport()
{
    using namespace EmberThreatBehavior;
    auto* G=GetWorld()->GetAuthGameMode<AEmberArenaMode>();
    if(!G||!G->CanPlay()||Attack.State!=EmberEnemyRules::Phase::Strike)return;
    auto* Ally=CurrentSupport(SupportRadius,WarningCenter);
    if(!Ally)return;
    const float Heal=SupportHeal(Ally->KindId,true,Ally->Alive(),Ally->Durability,Ally->MaximumDurability);
    if(Heal<=0.f)return;
    Ally->Durability=FMath::Min(Ally->MaximumDurability,Ally->Durability+Heal);
    if(G->IsNativeSmoke())UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE PRIEST SUPPORT kind=%d heal=%.2f"),Ally->KindId,Heal);
}
void AEmberWraith::BeginDeath()
{
    if(bDying)return;
    const FVector P=GetActorLocation();
    GetWorld()->GetAuthGameMode<AEmberArenaMode>()->Cue(TEXT("Shatter"),&P,.8f);
    WeakPoint->SetCollisionEnabled(ECollisionEnabled::NoCollision);
    Torso->SetCollisionEnabled(ECollisionEnabled::NoCollision);
    for(auto& Zone:SegmentZones)if(Zone)Zone->SetCollisionEnabled(ECollisionEnabled::NoCollision);
    bDying=true;DeathLeft=.42f;HitFlash=0.f;Body->SetCollisionEnabled(ECollisionEnabled::NoCollision);
}
void AEmberWraith::UpdateEffects(float Dt)
{
    if(Nightmare()){UpdateNightmareEffects(Dt);return;}
    if(Special()){UpdateSpecialEffects(Dt);return;}
    using namespace EmberEnemyRules;
    HitFlash=FMath::Max(0.f,HitFlash-Dt);
    const float Hit=FMath::Clamp(HitFlash/.15f,0.f,1.f);
    const float Tell=Attack.State==Phase::Tell?1.f-FMath::Clamp(Attack.Left/CombatSpec().Windup,0.f,1.f):0.f;
    const float Death=bDying?1.f-FMath::Clamp(DeathLeft/.42f,0.f,1.f):0.f;
    if(Shape){
        Stride+=Dt*(KindId==2?3.2f:Get(KindId).Speed*.048f)*FMath::Lerp(.15f,1.f,MotionBlend);
        const float Sway=Attack.State==Phase::Pursuit&&!bDying?FMath::Sin(Stride)*MotionBlend:0;
        const float Lift=(KindId==2?11.f:4.f)*FMath::Abs(Sway);
        const float Hover=KindId==6?14.f+5.f*FMath::Sin(Stride*1.35f):0.f;
        const float Lunge=Attack.State==Phase::Strike&&!bDying?16.f:0;
        Shape->SetRelativeLocation(RestLocation+FVector(Lunge-12.f*Hit-7.f*Tell,0.f,Lift+Hover-30.f*Death));
        Shape->SetRelativeScale3D(RestScale*(bDying?FMath::Max(.02f,1.f-Death):1.f+.06f*Hit+.08f*Tell));
        Shape->SetRelativeRotation(RestRotation+FRotator(8.f*Tell-9.f*Hit-18.f*Death-Lunge*.6f,0,11.f*Hit+4*Sway));
        if(bDying){
            const float E=EmberViewMotion::Smooth(Death);
            Shape->SetRelativeLocation(RestLocation+FVector(-8.f*E,0,-34.f*E));
            Shape->SetRelativeRotation(RestRotation+FRotator(-32.f*E,0,Side*49.f*E));
            Shape->SetRelativeScale3D(RestScale*FVector(1.f-.86f*E,1.f-.78f*E,1.f-.96f*E));
        }
    }
    if(!Marks.Num())return;
    const bool bTell=Attack.State==Phase::Tell&&!bDying,bStrike=Attack.State==Phase::Strike&&!bDying;
    const bool bCrest=!bDying&&!bTell&&!bStrike&&Hit<=0&&Attack.State==Phase::Pursuit;
    // Knight's authored visor and narrow weakpoint slit replace only the
    // decorative idling spheres, never the actual telegraph or hit/death FX.
    if(bCrest&&(!EmberKnightVisual::ShowIdleCrest(KindId)||!EmberOrganicVisual::ShowIdleCrest(KindId))){HideMarks();return;}
    const int32 Style=VisualStyle(KindId,bDying,bStrike,bTell,Hit>0,bCrest);
    if(Style<0){HideMarks();return;}
    if(Style!=LastMarkStyle){
        const FLinearColor Tints[]={FLinearColor(.85f,.50f,.12f),FLinearColor(.95f,.16f,.08f),FLinearColor(.60f,.18f,.89f),FLinearColor(.14f,.72f,.91f),FLinearColor(.95f,.32f,.11f),
            FLinearColor(.95f,.34f,.06f),FLinearColor(.42f,.76f,.91f),
            FLinearColor(1.f,.72f,.36f),FLinearColor(1.f,.31f,.10f),FLinearColor(.55f,.13f,.08f)};
        static_assert(sizeof(Tints)/sizeof(Tints[0])==FxCrest,"Missing enemy/effect tint");
        if(MarkInk){const auto Tint=GateRole==EmberEclipse::Gate::None?Tints[VisualTintIndex(Style)]:GateRole==EmberEclipse::Gate::Boss?FLinearColor(.94f,.18f,.08f):FLinearColor(.91f,.48f,.12f);MarkInk->SetVectorParameterValue(FName(TEXT("Color")),Tint*(bCrest?1.35f:bStrike?5.4f:3.2f));}
        for(UStaticMeshComponent* C:Marks)if(C)C->SetVisibility(true);LastMarkStyle=Style;
    }
    const FVector P=GetActorLocation();
    for(int32 I=0;I<Marks.Num();++I){
        auto* C=Marks[I].Get();if(!C)continue;
        const float A=I*PI/2.f;
        const FVector Radial(FMath::Cos(A),FMath::Sin(A),0);
        FVector Loc=P,Scale(.11f);FRotator Rot(0,45.f+I*90.f,0);
        // Reuse the four tell components as facial runes between attacks.
        if(bCrest){
            const float RuneSide=I%2?1.f:-1.f;
            const float Front[]={48,54,60,54,51,58,50};
            static_assert(sizeof(Front)/sizeof(Front[0])==EmberEnemyRules::VariantCount,"Missing enemy rune placement");
            FVector Offset(Front[KindId],RuneSide*16,Body->GetScaledCapsuleHalfHeight()*.26f);
            FVector Dimensions(.07f,.19f,.047f);
            FRotator Twist(0,0,RuneSide*16);
            if(KindId==2||KindId==4){
                const float Orbit=A+Stride*(KindId==2?.4f:-.25f);
                const float Radius=KindId==2?94.f:72.f;
                Offset=FVector(8,Radius*FMath::Cos(Orbit),Radius*.67f*FMath::Sin(Orbit));
                Dimensions=FVector(.055f,.065f,.24f);
                Twist=FRotator(0,0,Orbit*180.f/PI);
            }else if(I>=2){
                Offset=FVector(8,RuneSide*39,Body->GetScaledCapsuleHalfHeight()*.89f);
                Dimensions=FVector(.08f,.095f,KindId==3?.48f:.28f);
                Twist=FRotator(-22,0,RuneSide*23);
                if(KindId==1){Offset=FVector(50,RuneSide*19,-10);Dimensions.Z=.25f;}
            }
            Offset.Z+=4.f*FMath::Sin(Stride);
            C->SetRelativeLocationAndRotation(Offset,Twist);
            C->SetRelativeScale3D(Dimensions);
            continue;
        }
        if(bDying){
            const float E=EmberViewMotion::Smooth(Death);
            Loc=P+Radial*(32.f+E*128.f)+FVector(0,0,18.f+70.f*FMath::Sin(PI*Death));
            Scale=FVector(.085f,.085f,.25f)*FMath::Max(.01f,1.f-E);
            Rot.Pitch=Death*160.f;Rot.Roll=Death*95.f;
        }
        else if(bTell||bStrike){
            const float Pulse=bStrike?1.f:EmberViewMotion::Smooth(Tell);
            // Fixed destination marks, with a different committed route warning for the Maw.
            if(KindId==1){Loc=P+LockedDirection*(50.f+I*55.f);Rot=LockedDirection.Rotation();Scale=FVector(.25f,.055f,.15f+.28f*Pulse);}
            else {Loc=WarningCenter+Radial*CombatSpec().ImpactRadius;Scale=FVector(.09f,.09f,.16f+.33f*Pulse);}
            Loc.Z=16.f+Scale.Z*50.f;
        }else{Loc=P+Radial*(48.f+18.f*(1.f-Hit))+FVector(0,0,32.f);Scale=FVector(.16f,.09f,.23f)*Hit;}
        C->SetWorldLocation(Loc);C->SetWorldRotation(Rot);C->SetWorldScale3D(Scale);
    }
}
void AEmberWraith::Tick(float Dt)
{
    Super::Tick(Dt);
    // The menu patch supplies CanPlay(): no combat or death animation outside Running.
    auto* G=GetWorld()->GetAuthGameMode<AEmberArenaMode>();if(!G||!G->CanPlay())return;
    using namespace EmberEnemyRules;
    Dt=SafeDt(Dt);if(Dt<=0)return;
    if(bDying){DeathLeft=FMath::Max(0.f,DeathLeft-Dt);UpdateEffects(Dt);if(DeathLeft<=0){G->WraithDefeated();Destroy();}return;}
    auto* PC=GetWorld()->GetFirstPlayerController();
    auto* Target=PC?Cast<AEmberRunner>(PC->GetPawn()):nullptr;
    if(!Target||Target->Health<=0)return;
    if(Nightmare()){TickNightmare(G,Target,Dt);return;}
    if(Special()){TickSpecial(G,Target,Dt);return;}
    const auto S=CombatSpec();
    const bool bOrdinary=GateRole==EmberEclipse::Gate::None;
    if(!PushLeft.IsNearlyZero()){
        const FVector Delta=PushLeft*(1.f-FMath::Exp(-20.f*Dt));
        if(Attack.State==Phase::Pursuit||Attack.State==Phase::Recovery)MoveSwept(Delta);
        PushLeft-=Delta;
    }
    const FVector FrameStart=GetActorLocation(); // after knockback: measure locomotion, not forced displacement
    FVector D=Target->GetActorLocation()-GetActorLocation();const float Z=D.Z;D.Z=0;
    const float Distance=D.Size();
    if(Attack.State==Phase::Pursuit){
        const FVector Dir=D.GetSafeNormal();
        const float Speed=S.Speed*EmberPressure::Pursuit(G->Age);
        const bool Ranged=KindId==2||KindId==3||KindId==6;
        const FVector Tangent(-Dir.Y,Dir.X,0);
        // Preserve the established ritual gate pursuit. Ordinary threats use
        // earlier role-specific lead/flank, never predict a committed attack.
        const float Lead=bOrdinary?EmberPressure::LeadSeconds(KindId,G->Age):
            EmberPressure::Ramp(G->Age,12,65)*(KindId==1?.46f:.23f);
        const float BaseFlank=bOrdinary?EmberPressure::FlankFactor(KindId,G->Age,Distance,S.Trigger):
            EmberPressure::Ramp(Distance,S.Trigger,530.f)*EmberPressure::Ramp(G->Age,9,24)*
            (KindId==4?.7f:KindId==0?.36f:.2f);
        const float Flank=EmberThreatBehavior::ApproachFlank(KindId,Distance,S.Trigger,BaseFlank,bOrdinary);
        const FVector Predict=Target->GetVelocity().GetClampedToMaxSize2D(780.f)*Lead;
        FVector Approach=(D+Predict+Tangent*(Side*Distance*Flank)).GetSafeNormal2D();
        if(Detour>0){
            Detour=FMath::Max(0.f,Detour-Dt);
            Approach=(Dir*.27f+Tangent*Side).GetSafeNormal2D();
        }
        UpdateSupportTarget(Dt);
        auto* Ally=CurrentSupport(EmberThreatBehavior::SupportSearchRadius,GetActorLocation());
        const bool SeekAlly=Ally&&Distance>S.Trigger+100.f;
        if(SeekAlly){
            const FVector Offset=Ally->GetActorLocation()-GetActorLocation();
            const float AllyDistance=float(Offset.Size2D());
            const float Desired=EmberThreatBehavior::SupportRadius*.76f;
            if(AllyDistance>Desired)MoveSwept(Offset.GetSafeNormal2D()*FMath::Min(AllyDistance-Desired,Speed*Dt));
        }else if(Distance>S.StopRange)MoveSwept(Approach*FMath::Min(Distance-S.StopRange,Speed*Dt));
        else if(const float Retreat=EmberThreatBehavior::RetreatBand(KindId,
            bOrdinary?EmberPressure::RangedRetreat(KindId):(KindId==2?450.f:0.f),bOrdinary);Distance<Retreat)
            MoveSwept(-Dir*FMath::Min(Retreat-Distance,Speed*Dt*.65f));
        else if(Ranged)MoveSwept(Tangent*(Side*Speed*Dt*EmberThreatBehavior::OrbitScale(KindId,bOrdinary)));
        if(!Dir.IsNearlyZero()){
            const float CurrentYaw=GetActorRotation().Yaw;
            const float DeltaYaw=FMath::FindDeltaAngleDegrees(CurrentYaw,Dir.Rotation().Yaw);
            const float Alpha=EmberEnemyRules::TurnAlpha(Dt,EmberEnemyRules::TurnRate(KindId));
            SetActorRotation(FRotator(0.f,CurrentYaw+DeltaYaw*Alpha,0.f));
        }
        const bool AllyReady=CurrentSupport(EmberThreatBehavior::SupportRadius,GetActorLocation())!=nullptr;
        if((AllyReady||Within((Target->GetActorLocation()-GetActorLocation()).SizeSquared2D(),Z,S.Trigger,S.Vertical))
            &&G->ReserveAttack(Ranged))StartTell(Target);
    }else{
        // A rush moves only during its committed strike, including the final
        // fractional tick. No movement is borrowed from the windup.
        const float RushDt=KindId==1?Attack.StrikeStep(Dt):0.f;
        if(RushDt>0){MoveSwept(LockedDirection*S.RushSpeed*RushDt);ApplyImpact(Target,GetActorLocation());}
        // Ordinary Oracle holds the already-warned, fixed area during strike.
        // ConsumeImpact still enforces a single hit; ritual gates keep their original release.
        if(EmberThreatBehavior::LingeringZone(KindId,bOrdinary)&&Attack.StrikeStep(Dt)>0.f)
            ApplyImpact(Target,WarningCenter);
        if(Attack.State==Phase::Recovery){
            const auto Slip=EmberThreatBehavior::Recovery(KindId,bOrdinary,Distance,Attack.Left,S.Recovery,Dt);
            if(Slip.Seconds>0.f){
                const FVector Dir=D.GetSafeNormal();
                const FVector Tangent(-Dir.Y,Dir.X,0);
                MoveSwept((-Dir*Slip.Retreat+Tangent*(Side*Slip.Orbit))*(S.Speed*Slip.Seconds));
            }
        }
        const Transition Event=Attack.Advance(Dt,S);
        if(Event==Transition::Released&&KindId!=1){
            ApplyImpact(Target,WarningCenter);
            if(KindId==3&&bOrdinary)ReleaseSupport();
            if(S.SelfDestruct){BeginDeath();UpdateEffects(Dt);return;}
        }
        if(Event==Transition::Recovered&&EmberThreatBehavior::ReverseAfterRecovery(KindId,bOrdinary))Side=-Side;
    }
    const FVector MotionDelta=GetActorLocation()-FrameStart;
    const float DistanceMoved=FVector2D(MotionDelta.X,MotionDelta.Y).Size();
    const float DesiredMotion=FMath::Clamp(DistanceMoved/FMath::Max(1.f,S.Speed*Dt),0.f,1.f);
    MotionBlend=FMath::Lerp(MotionBlend,DesiredMotion,MotionAlpha(Dt));
    UpdateEffects(Dt);
}
bool AEmberWraith::IsWeakPoint(const FHitResult& Hit)const
{
    return Hit.GetComponent()==WeakPoint.Get();
}
void AEmberWraith::ReceivePulse(AEmberRunner* Source,float Power,const FVector& Force,bool bWeak)
{
    auto* G=GetWorld()->GetAuthGameMode<AEmberArenaMode>();if(!G||!G->CanPlay()||bDying)return;
    if(Nightmare()){
        const FVector Incoming=Force.IsNearlyZero()?(Source?Source->GetActorLocation()-GetActorLocation():FVector::ZeroVector):-Force;
        Power=FilterNightmareDamage(Power,Incoming,bWeak);
    }
    PushLeft=(PushLeft+Force).GetClampedToMaxSize(95.f);
    Durability-=Power;
    if(Source)Durability=Source->Trial.Execute(Durability);
    HitFlash=.15f;
    if(Durability<=0.f){BeginDeath();if(Source){
        const auto Pact=G->RecordRitualDefeat(this);
        Source->Reward(KindId);
        // After the ordinary reward so BloodWard's below-half threshold is
        // evaluated before this extra +3. Only a consumed Ritual kill returns it.
        if(EmberEclipse::Kind(Pact)==EmberEclipse::PactKind::Blood)
            Source->Health=EmberRitualBridge::HealAfterDefeat(Source->Health,Source->Trial.MaxHP(),Pact);
    }}
}
AEmberArenaMode::AEmberArenaMode()
{
    DefaultPawnClass=AEmberRunner::StaticClass();
    HUDClass=AEmberArenaHud::StaticClass();
    PrimaryActorTick.bCanEverTick=true;
}
void AEmberArenaMode::InitGame(const FString& MapName,const FString& Options,FString& ErrorMessage)
{
    Super::InitGame(MapName,Options,ErrorMessage);
    int32 Requested=0; FParse::Value(FCommandLine::Get(),TEXT("EmberBenchmark="),Requested);
    BenchmarkCount=EmberPressure::BenchmarkCount(Requested);Flow.Initialize(BenchmarkCount>0);
#if !UE_BUILD_SHIPPING
    bNativeSmoke=!BenchmarkCount&&FParse::Param(FCommandLine::Get(),TEXT("EmberSmoke"));
    bCombatProfile=!BenchmarkCount&&!bNativeSmoke&&FParse::Param(FCommandLine::Get(),TEXT("EmberProfile"));
    if(bCombatProfile)CombatFrames.Reserve(12000);
#endif
    GetWorld()->SpawnActor<APlayerStart>(FVector(0,0,110),FRotator::ZeroRotator);
}
void AEmberArenaMode::StartPlay()
{
    BuildArena();
    BuildHorizon();
    EnemyMeshes={LoadEmberMesh(TEXT("SM_Knight")),LoadEmberMesh(TEXT("SM_Maw")),LoadEmberMesh(TEXT("SM_Oracle")),LoadEmberMesh(TEXT("SM_BellPriest")),LoadEmberMesh(TEXT("SM_Shatterling")),LoadEmberMesh(TEXT("SM_CinderGolem")),LoadEmberMesh(TEXT("SM_AshWisp"))};
    if(!BenchmarkCount){
        CentipedeHead=LoadEmberMesh(TEXT("SM_CentipedeHead"));
        CentipedeSegment=LoadEmberMesh(TEXT("SM_CentipedeSegment"));
        ColossusMesh=LoadEmberMesh(TEXT("SM_NightmareColossus"));
        BoneMesh=LoadEmberMesh(TEXT("SM_BoneBreaker"));
        MotherMesh=LoadEmberMesh(TEXT("SM_WhisperMother"));
        ReaperMesh=LoadEmberMesh(TEXT("SM_GraveReaper"));
    }
    Super::StartPlay();
    if(!BenchmarkCount){LoadControls();SetupAudio();InitializeRitualBook();StartIntro();}
    bool bEnemyAssets=EnemyMeshes.Num()==EmberEnemyRules::VariantCount;for(const auto& M:EnemyMeshes)bEnemyAssets&=M!=nullptr;
    UE_LOG(LogTemp,Display,TEXT("EMBER ENEMY ASSETS %s count=%d"),bEnemyAssets?TEXT("READY"):TEXT("IMPORT REQUIRED"),EnemyMeshes.Num());
}
void AEmberArenaMode::BuildArena()
{
    UWorld* W=GetWorld();
    UStaticMesh* Cylinder=EngineMesh(TEXT("Cylinder"));
    UStaticMesh* Floor=LoadEmberMesh(TEXT("SM_AbyssFloor"));
    // The existing collision disc and 34.9m safety radius are immutable.
    auto* CollisionDisc=Place(W,Cylinder,FVector(0,0,-26),FVector(72.f,72.f,.5f),true,!Floor);
    (void)CollisionDisc; // used by the Development native floor fixture
    const bool bWet=FParse::Param(FCommandLine::Get(),TEXT("EmberWetFloor"));
    const bool bModular=FParse::Param(FCommandLine::Get(),TEXT("EmberModularFloor"));
    const auto Look=EmberModularFloor::Choose(bWet,bModular);
    bool bFloorReady=false;
    if(Floor){
        auto* FloorActor=Place(W,Floor,FVector(0,0,1),FVector(1),false);
        auto* Surface=FloorActor?FloorActor->GetStaticMeshComponent():nullptr;
        const auto DryRetained=[&](){return Surface&&Surface->GetStaticMesh()==Floor&&Floor->GetMaterial(0)&&
            Surface->GetMaterial(0)==Floor->GetMaterial(0)&&Surface->GetCollisionEnabled()==ECollisionEnabled::NoCollision&&Surface->IsVisible();};
        if(Look==EmberModularFloor::Request::Conflict){
            UE_LOG(LogTemp,Warning,TEXT("EMBER FLOOR LOOKDEV CONFLICT: wet and modular are mutually exclusive; dry visual %s"),DryRetained()?TEXT("retained"):TEXT("not verified"));
        }
        bool bModularActive=false;
        UStaticMesh* Modular=nullptr;
#if !UE_BUILD_SHIPPING
        const bool bFloorSmoke=bNativeSmoke&&FParse::Param(FCommandLine::Get(),TEXT("EmberModularFloorSmoke"));
        bool bRejectFallback=true;
        if(bFloorSmoke){
            const auto* Before=Surface?Surface->GetMaterial(0):nullptr;
            bRejectFallback=Surface&&Before&&
                !TryModularFloor(Surface,Floor,nullptr)&&
                !TryModularFloor(Surface,Floor,Floor)&&
                Surface->GetStaticMesh()==Floor&&Surface->GetMaterial(0)==Before;
        }
#endif
        if(Look==EmberModularFloor::Request::Modular){
            Modular=LoadObject<UStaticMesh>(nullptr,ModularFloorPath);
            bModularActive=TryModularFloor(Surface,Floor,Modular);
            if(bModularActive){ UE_LOG(LogTemp,Display,TEXT("EMBER MODULAR FLOOR LOOKDEV ACTIVE: verified visual only, physical collider unchanged")); }
            else if(DryRetained()){ UE_LOG(LogTemp,Warning,TEXT("EMBER MODULAR FLOOR LOOKDEV INACTIVE: missing/incompatible asset or bounds; verified dry floor retained")); }
            else{ UE_LOG(LogTemp,Error,TEXT("EMBER MODULAR FLOOR LOOKDEV INACTIVE: visual assignment failed and dry fallback is NOT verified")); }
        }
        if(FloorActor&&Look==EmberModularFloor::Request::Wet){
            auto* Wet=LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/Ember/LookDev/WetFloor/M_AbyssWetStone.M_AbyssWetStone"));
            if(Wet){
                Surface->SetMaterial(0,Wet);
                UE_LOG(LogTemp,Display,TEXT("EMBER WET FLOOR LOOKDEV ACTIVE"));
            }else{
                UE_LOG(LogTemp,Warning,TEXT("EMBER WET FLOOR LOOKDEV IMPORT REQUIRED; verified dry floor retained"));
            }
        }
        // Native object diagnostics, not proof it reached the render buffer.
        if(Surface){
            auto* Material=Surface->GetMaterial(0);
            const FString MaterialPath=Material?Material->GetPathName():TEXT("<missing>");
            const FString MeshPath=Surface->GetStaticMesh()?Surface->GetStaticMesh()->GetPathName():TEXT("<missing>");
            const FVector Extent=Surface->Bounds.BoxExtent;
            const FVector Origin=Surface->Bounds.Origin;
            bFloorReady=bModularActive?ModularSurfaceReady(Surface,Modular):
                Surface->IsVisible()&&Surface->GetStaticMesh()==Floor&&
                MaterialPath.StartsWith(TEXT("/Game/Ember/"))&&
                FMath::IsNearlyEqual(Extent.X,3600.,5.)&&FMath::IsNearlyEqual(Extent.Y,3600.,5.)&&Extent.Z<10.;
            UE_LOG(LogTemp,Display,TEXT("EMBER FLOOR DIAGNOSTIC mesh=%s material=%s visible=%d origin=(%.2f,%.2f,%.2f) extent=(%.2f,%.2f,%.2f) metadata=%s"),
                *MeshPath,*MaterialPath,Surface->IsVisible()?1:0,Origin.X,Origin.Y,Origin.Z,
                Extent.X,Extent.Y,Extent.Z,bFloorReady?TEXT("READY"):TEXT("CHECK"));
        }
#if !UE_BUILD_SHIPPING
        if(bFloorSmoke){
            const bool bExpected=Look==EmberModularFloor::Request::Modular?
                bModularActive&&ModularSurfaceReady(Surface,Modular):
                Look!=EmberModularFloor::Request::Wet&&Surface&&Surface->GetStaticMesh()==Floor&&Surface->GetMaterial(0)==Floor->GetMaterial(0);
            if(!bRejectFallback||!bExpected||!bFloorReady||!ModularColliderReady(W,CollisionDisc,Cylinder)){
                UE_LOG(LogTemp,Error,TEXT("EMBER NATIVE SMOKE FAIL: modular floor asset/transform/true collider/fallback contract"));
                FPlatformMisc::RequestExit(false);
            }else{
                UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE MODULAR FLOOR PASS: %s actual mesh/material, signed bounds, collider traces, missing/invalid fallback"),
                    bModularActive?TEXT("modular"):TEXT("dry"));
            }
        }
#endif
    }
    else{
        if(bModular)UE_LOG(LogTemp,Warning,TEXT("EMBER MODULAR FLOOR LOOKDEV INACTIVE: original dry floor missing; optional assignment not attempted"));
#if !UE_BUILD_SHIPPING
        if(bNativeSmoke&&FParse::Param(FCommandLine::Get(),TEXT("EmberModularFloorSmoke"))){
            UE_LOG(LogTemp,Error,TEXT("EMBER NATIVE SMOKE FAIL: modular floor baseline missing"));
            FPlatformMisc::RequestExit(false);
        }
#endif
    }
    // One opt-in photometric fill covers the dark centre, not the horizon.
    // No collision, particle/volumetric beam, new shadow map, or gameplay light registration.
    const bool bFloorFillRequested=FParse::Param(FCommandLine::Get(),TEXT("EmberFloorFill"));
    bool bFloorFillActive=false;
    if(EmberLighting::FloorFillEligible(bFloorReady,bFloorFillRequested)){
        const FVector Origin(0.f,0.f,EmberLighting::FloorFillHeight);
        if(auto* Centre=W->SpawnActor<ASpotLight>(Origin,(-Origin).Rotation())){
            if(auto* C=Cast<USpotLightComponent>(Centre->GetLightComponent())){
                C->SetMobility(EComponentMobility::Movable);
                C->SetLightColor(FLinearColor(.74f,.79f,.84f));
                C->SetIntensityUnits(ELightUnits::Lumens);
                C->SetIntensity(EmberLighting::FloorFillLumens);
                C->SetAttenuationRadius(EmberLighting::FloorFillRange);
                C->SetInnerConeAngle(EmberLighting::FloorFillInnerAngle);
                C->SetOuterConeAngle(EmberLighting::FloorFillOuterAngle);
                C->SetCastShadows(false);C->SetVolumetricScatteringIntensity(0.f);
                bFloorFillActive=true;
                UE_LOG(LogTemp,Display,TEXT("EMBER FLOOR FILL LOOKDEV ACTIVE: one shadowless, nonvolumetric spotlight, %.0f lm, %.0f cm geometric footprint"),
                    EmberLighting::FloorFillLumens,EmberLighting::FloorFillGroundRadius);
            }
        }
    }
    if(bFloorFillRequested&&!bFloorFillActive){
        UE_LOG(LogTemp,Warning,TEXT("EMBER FLOOR FILL LOOKDEV INACTIVE: verify floor actor, source material and spotlight initialization"));
    }
    auto* Foundation=LoadEmberMesh(TEXT("SM_AbyssFoundation"));
    auto* Inlay=LoadEmberMesh(TEXT("SM_AbyssRimInlay"));
    auto* Arches=LoadEmberMesh(TEXT("SM_AbyssArches"));
    Place(W,Foundation,FVector(0),FVector(1),false);
    Place(W,Inlay,FVector(0,0,1),FVector(1),false);
    Place(W,Arches,FVector(0),FVector(1),false);
    auto* Column=LoadEmberMesh(TEXT("SM_RivenColumn"));
    // A black sun beyond the arches. Keep sky geometry out of collision and VSM.
    auto* Eclipse=LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/Ember/Materials/M_Eclipse.M_Eclipse"));
    if(Eclipse){
        if(auto* Disc=Place(W,EngineMesh(TEXT("Sphere")),FVector(10500,2800,4030),FVector(26),false)){
            auto* Surface=Disc->GetStaticMeshComponent();
            Surface->SetCastShadow(false);
            Surface->SetMaterial(0,Eclipse);
            if(GrimLookRequested())if(auto* Tint=UMaterialInstanceDynamic::Create(Eclipse,Disc)){
                Tint->SetVectorParameterValue(TEXT("Color"),LookColor(EmberGrimLook::Eclipse));
                Surface->SetMaterial(0,Tint);
            }
        }
    }
    // Distinct exterior sightline; the original black-sun geometry is unchanged.
    // Exclude the eye from fixed benchmark counts, never hide it from actual play.
    if(!BenchmarkCount){
        const FVector ObserverLocation(3650.f,-6300.f,3000.f);
        W->SpawnActor<AEmberObserverEye>(ObserverLocation,(FVector(0,0,180.f)-ObserverLocation).Rotation());
    }
    // Open gothic colonnade is wholly outside the guard: no invisible obstacles in gameplay.
    for(int32 I=0;I<12;++I)
    {
        const float Angle=I*2.f*PI/12.f;
        const FVector Radial(FMath::Cos(Angle),FMath::Sin(Angle),0);
        const FVector Location=Radial*4100.f;
        Place(W,Column?Column:Cylinder,Location,Column?FVector(1):FVector(1.7f,1.7f,12.f),false);
        if(I%2==0){
            auto* Light=W->SpawnActor<APointLight>(Radial*EmberLighting::PracticalRingRadius+FVector(0,0,EmberLighting::PracticalHeight),FRotator::ZeroRotator);
            if(Light){auto* C=Cast<UPointLightComponent>(Light->GetLightComponent());if(C){
                C->SetMobility(EComponentMobility::Movable);
                const bool bWarm=I%4==0;
                C->SetLightColor(GrimLookRequested()?LookColor(bWarm?EmberGrimLook::Warm:EmberGrimLook::Cold):
                    (bWarm?FLinearColor(1.f,.43f,.19f):FLinearColor(.66f,.74f,.85f)));
                C->SetIntensityUnits(ELightUnits::Lumens);
                C->SetIntensity(bWarm?EmberLighting::WarmLumens:EmberLighting::ColdLumens);
                C->SetAttenuationRadius(EmberLighting::PracticalRadius);
                const FVector Actual=C->GetComponentLocation();
                RitualPracticals[I/2]={{Actual.X,Actual.Y,Actual.Z},EmberLighting::PracticalRadius,bWarm?EmberLighting::WarmLumens:EmberLighting::ColdLumens,true};
                C->SetSourceRadius(58.f);C->SetSoftSourceRadius(115.f);
                C->SetCastShadows(false);C->SetVolumetricScatteringIntensity(bWarm?.32f:.12f);
            }}
        }
    }
    // Two diagonal shafts from the exterior arches, not an array of extra
    // shadow maps. They illuminate short, bounded cones and the local fog,
    // creating alternating dark/open space without saturating the whole arena.
    for(int32 I=0;I<EmberLighting::ShaftCount;++I){
        const float A=(I*180.f+45.f)*PI/180.f;
        const FVector Axis(FMath::Cos(A),FMath::Sin(A),0);
        const FVector Origin=Axis*3980.f+FVector(0,0,1250);
        const FVector Target=Axis*2300.f+FVector(0,0,65);
        if(auto* Shaft=W->SpawnActor<ASpotLight>(Origin,(Target-Origin).Rotation())){
            auto* C=Cast<USpotLightComponent>(Shaft->GetLightComponent());
            if(C){
                C->SetMobility(EComponentMobility::Movable);
                C->SetLightColor(GrimLookRequested()?LookColor(EmberGrimLook::Shaft):FLinearColor(.77f,.81f,.86f));
                C->SetIntensityUnits(ELightUnits::Lumens);
                C->SetIntensity(EmberLighting::ShaftLumens);
                C->SetAttenuationRadius(EmberLighting::ShaftRadius);
                C->SetInnerConeAngle(9.f);C->SetOuterConeAngle(17.f);
                C->SetCastShadows(false);
                C->SetVolumetricScatteringIntensity(.65f);
            }
        }
    }
    // One shadowed directional moon key, plus a restrained unshadowed backfill.
    auto* Sun=W->SpawnActor<ADirectionalLight>(FVector(0),FRotator(-42,-45,0));
    if(Sun){auto* C=Sun->GetLightComponent();C->SetMobility(EComponentMobility::Movable);
        C->SetIntensity(EmberLighting::KeyLux);C->SetLightColor(GrimLookRequested()?LookColor(EmberGrimLook::Key):FLinearColor(.78f,.84f,.94f));
        C->SetVolumetricScatteringIntensity(.34f);C->SetCastShadows(true);
        if(auto* D=Cast<UDirectionalLightComponent>(C))D->SetForwardShadingPriority(1);}
    auto* Fill=W->SpawnActor<ADirectionalLight>(FVector(0),FRotator(-16,130,0));
    if(Fill){auto* C=Fill->GetLightComponent();C->SetMobility(EComponentMobility::Movable);
        C->SetIntensity(EmberLighting::FillLux);C->SetLightColor(GrimLookRequested()?LookColor(EmberGrimLook::Fill):FLinearColor(.60f,.64f,.70f));
        C->SetCastShadows(false);C->SetVolumetricScatteringIntensity(.08f);
        if(auto* D=Cast<UDirectionalLightComponent>(C))D->SetForwardShadingPriority(0);}
    auto* Fog=W->SpawnActor<AExponentialHeightFog>(FVector(0,0,30),FRotator::ZeroRotator);
    if(Fog){auto* C=Fog->GetComponent();
        C->SetFogDensity(EmberLighting::FogDensity);C->SetFogHeightFalloff(EmberLighting::FogFalloff);
        C->SetSecondFogDensity(EmberLighting::FloorFogDensity);C->SetSecondFogHeightFalloff(EmberLighting::FloorFogFalloff);
        C->SetSecondFogHeightOffset(-40.f);C->SetFogMaxOpacity(.87f);
        C->SetFogInscatteringColor(GrimLookRequested()?LookColor(EmberGrimLook::Fog):FLinearColor(.012f,.014f,.017f));C->SetStartDistance(EmberLighting::FogStart);
        C->SetDirectionalInscatteringColor(GrimLookRequested()?LookColor(EmberGrimLook::DirectionalFog):FLinearColor(.045f,.036f,.029f));
        C->SetDirectionalInscatteringExponent(12.f);
        C->SetVolumetricFog(true);C->SetVolumetricFogDistance(EmberLighting::FogDistance);
        C->SetVolumetricFogStartDistance(EmberLighting::FogStart);C->SetVolumetricFogNearFadeInDistance(300.f);
        C->SetVolumetricFogAlbedo(GrimLookRequested()?FColor(EmberGrimLook::FogAlbedoR,EmberGrimLook::FogAlbedoG,EmberGrimLook::FogAlbedoB):FColor(140,145,151));C->SetVolumetricFogScatteringDistribution(.42f);
        C->SetVolumetricFogExtinctionScale(.88f);
    }
    UE_LOG(LogTemp,Display,TEXT("EMBER ABYSS ART %s: open 36m floor, exterior arches, static Nanite assets, six practical lights, two bounded shafts, layered fog"),
        Floor&&Foundation&&Inlay&&Arches&&Column&&Eclipse?TEXT("READY"):TEXT("IMPORT REQUIRED"));
}
void AEmberArenaMode::Tick(float Dt)
{
    Super::Tick(Dt);
    auto* PC=GetWorld()->GetFirstPlayerController();
    auto* Runner=PC?Cast<AEmberRunner>(PC->GetPawn()):nullptr;
    if(!Runner) return;
    if(BenchmarkCount){
        if(!bBenchmarkBuilt)BuildBenchmark(Runner);
        if(bBenchmarkBuilt)SampleBenchmark();
        return;
    }
    if(CanPlay()||Flow.Page==EmberFlow::Screen::Intro||Flow.Page==EmberFlow::Screen::Main)
        UpdateHorizon(Dt);
    if(Flow.Page==EmberFlow::Screen::Intro)TickIntro(Runner,Dt);
    if(FlowRunner.Get()!=Runner){FlowRunner=Runner;ApplyFlowInput(Runner);}
    if(ConfirmUntil>0&&FPlatformTime::Seconds()>=ConfirmUntil)CancelResolution();
    TrackCursor(PC);
    MixAudio(Runner);
    UpdateAdaptiveRenderScale();
    if(bNativeSmoke&&TickNativeSmoke(Runner))return;
    if(bCombatProfile)SampleCombat();
    if(!CanPlay()||Runner->Health<=0)return;
    Age+=Dt;Wave=EmberPressure::Wave(Age);
    if(bRitual){UpdateRitual(Runner,Dt);if(!CanPlay()||Ritual.NeedsGate())return;}
    if(Age<NextSpawn) return;
    ActiveWraiths=0;for(TActorIterator<AEmberWraith> It(GetWorld());It;++It)++ActiveWraiths;
    if(ActiveWraiths<EmberPressure::HordeCap(Age))SpawnWraith();
    NextSpawn=Age+EmberPressure::Release(Age,ActiveWraiths);
}
bool AEmberArenaMode::TickNativeSmoke(AEmberRunner* Runner)
{
    using namespace EmberFlow;
    const double Now=FPlatformTime::Seconds();
    auto Fail=[this](const TCHAR* Why){
        SmokeStage=99;UE_LOG(LogTemp,Error,TEXT("EMBER NATIVE SMOKE FAIL: %s"),Why);
        FPlatformMisc::RequestExit(false);return true;
    };
    if(SmokeStage==99)return true;
    // This drives the actual runtime methods in a Development game, never
    // synthesizes a screenshot, and does not change ordinary runs.
    if(SmokeStage==0){
        if(SmokeWall==0){
            SmokeWall=Now;
            if(Flow.Page!=Screen::Intro)return Fail(TEXT("intro initial page"));
        }
        if(Flow.Page==Screen::Intro){
            if(Now-SmokeWall>60.0)return Fail(TEXT("intro natural transition timeout"));
            return true;
        }
        if(Flow.Page!=Screen::Main||IntroTime<9.f)return Fail(TEXT("intro natural transition"));
        StartIntro();
        SmokeStage=-1;SmokeWall=Now;return true;
    }
    if(SmokeStage==-1){
        if(Now-SmokeWall<.3)return true;
        if(Flow.Page!=Screen::Intro||IntroTime<=0.f||IntroTime>=9.f)return Fail(TEXT("intro skip precondition"));
        HandleMenu(Command::Escape);
        UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE INTRO PASS: natural completion and early skip"));
        if(Flow.Page!=Screen::Main||Age!=0||ActiveWraiths!=0||Runner->Health!=100.f)return Fail(TEXT("menu freeze"));
        if(FParse::Param(FCommandLine::Get(),TEXT("EmberVideoSmoke"))){
            HandleMenu(Command::Settings);
            if(!PrepareVideoSmoke())return Fail(TEXT("video preview setup (use windowed test)"));
            SmokeStage=-2;SmokeWall=Now;return true;
        }
        SmokeStage=-6;
    }
    if(SmokeStage==-2){
        if(Now-SmokeWall<.8)return true;
        if(!VerifyVideoSmoke(true)||Flow.Page!=Screen::VideoConfirm)return Fail(TEXT("video preview viewport/scale"));
        HandleMenu(Command::Escape);SmokeStage=-3;SmokeWall=Now;return true;
    }
    if(SmokeStage==-3){
        if(Now-SmokeWall<.8)return true;
        if(!VerifyVideoSmoke(false)||Flow.Page!=Screen::Settings||ConfirmUntil!=0)return Fail(TEXT("video revert viewport/scale"));
        if(!PrepareVideoSmoke())return Fail(TEXT("video timeout setup"));
        SmokeStage=-7;SmokeWall=Now;return true;
    }
    if(SmokeStage==-7){
        if(Now-SmokeWall<15.7)return true;
        if(!VerifyVideoSmoke(false)||Flow.Page!=Screen::Settings||ConfirmUntil!=0)return Fail(TEXT("video 15-second timeout revert"));
        if(!PrepareVideoSmoke())return Fail(TEXT("video confirm setup"));
        SmokeStage=-4;SmokeWall=Now;return true;
    }
    if(SmokeStage==-4){
        if(Now-SmokeWall<.8)return true;
        if(!VerifyVideoSmoke(true))return Fail(TEXT("video confirm viewport"));
        HandleMenu(Command::ConfirmVideo);
        if(Flow.Page!=Screen::Settings||ConfirmUntil!=0)return Fail(TEXT("video confirm state"));
        RestoreVideoSmokeDraft();SmokeStage=-5;SmokeWall=Now;return true;
    }
    if(SmokeStage==-5){
        if(Now-SmokeWall<.8)return true;
        if(!VerifyVideoSmoke(false))return Fail(TEXT("video restoration"));
        HandleMenu(Command::ConfirmVideo);HandleMenu(Command::Back);
        if(Flow.Page!=Screen::Main||ConfirmUntil!=0)return Fail(TEXT("video restored main"));
        UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE VIDEO PASS: actual windowed viewport, retained TSR, ESC and 15-second timeout revert, confirm, restored prior mode"));
        SmokeStage=-6;
    }
    if(SmokeStage==-6){
        if(!VerifyAdaptiveScaleRuntime())return Fail(TEXT("adaptive render scale restore"));
        if((FParse::Param(FCommandLine::Get(),TEXT("EmberRitualSmoke"))||FParse::Param(FCommandLine::Get(),TEXT("EmberBellEyeSmoke"))||FParse::Param(FCommandLine::Get(),TEXT("EmberMindSmoke"))||FParse::Param(FCommandLine::Get(),TEXT("EmberObjectiveEchoSmoke")))&&!VerifyRitualRuntime(Runner))return Fail(TEXT("ritual runtime fixture"));
        if(FParse::Param(FCommandLine::Get(),TEXT("EmberArmorySmoke"))&&!VerifyArmoryRuntime(Runner))return Fail(TEXT("armory runtime fixture"));
        // Exercise actual selected class reset, mesh equip, pool cast and focus
        // cycle before normal Warden flow. Native smoke uses no production saves.
        for(int32 I=0;I<4;++I){
            HandleMenu(Command::Start);
            if(Flow.Page!=Screen::Calling)return Fail(TEXT("calling fixture selection"));
            Flow.Selected=I;MenuConfirm();
            const auto CallingId=EmberRun::Calling(I);
            const auto Signature=EmberCalling::StartingFocus(CallingId);
            const auto Spec=EmberCalling::Weapon(CallingId,Signature);
            const int32 Slot=int32(Signature);
            if(!CanPlay()||Runner->Trial.Role!=CallingId||Runner->Form!=Signature||Runner->Health!=Runner->Trial.MaxHP()||
                !Runner->Weapons.IsValidIndex(Slot)||!Runner->Weapons[Slot]||!Runner->Relic||
                Runner->Relic->GetStaticMesh()!=(Runner->IsJoanna()?Runner->Crossbow.Get():Runner->Weapons[Slot].Get())||
                !Runner->ShootForSmoke())return Fail(TEXT("calling fixture equip/cast"));
            int32 CastCount=0;
            for(const auto& Bolt:Runner->Bolts)if(Bolt.Range>0){
                ++CastCount;
                if(Bolt.Form!=Signature||!FMath::IsNearlyEqual(Bolt.Range,EmberCalling::Range(CallingId,Signature),.01f)||
                    !FMath::IsNearlyEqual(Bolt.Power,Runner->Trial.Power()*Spec.Damage,.001f))return Fail(TEXT("calling fixture actual bolt"));
            }
            if(CastCount!=Spec.Count||!FMath::IsNearlyEqual(Runner->NextPulse,EmberCalling::CastInterval(Runner->Trial,Signature),.001f))return Fail(TEXT("calling fixture count/cadence"));
            const auto BeforeSlot=Runner->Armament;
            Runner->SwitchFocus();
            if(Runner->Armament!=EmberArmory::Next(BeforeSlot,Runner->ArmoryMask,Runner->IsJoanna(),1))return Fail(TEXT("calling fixture cycle"));
            const int32 CycleCount=(EmberArmory::Availability(Runner->ArmoryMask,Runner->IsJoanna())&EmberArmory::ExtraMask)?5:3;
            for(int32 J=1;J<CycleCount;++J)Runner->SwitchFocus();
            if(Runner->Armament!=BeforeSlot||Runner->Form!=Signature)return Fail(TEXT("calling fixture cycle return"));
            Runner->SwitchFocus();HandleMenu(Command::Escape);HandleMenu(Command::Retry);
            if(!CanPlay()||Runner->Trial.Role!=CallingId||Runner->Form!=Signature||Runner->HasBolt()||
                Runner->Relic->GetStaticMesh()!=(Runner->IsJoanna()?Runner->Crossbow.Get():Runner->Weapons[Slot].Get()))return Fail(TEXT("calling fixture retry reset"));
            HandleMenu(Command::Escape);HandleMenu(Command::MainMenu);
            if(Flow.Page!=Screen::Main)return Fail(TEXT("calling fixture reset menu"));
        }
        UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE CALLING LOADOUT PASS: all four signature meshes, real casts/count/range/power/cadence, cycle and retry"));
        HandleMenu(Command::Start);
        if(Flow.Page!=Screen::Calling)return Fail(TEXT("class selection"));
        MenuConfirm();
        if(!CanPlay()||Age!=0||Runner->Health!=125.f)return Fail(TEXT("start"));
        SmokeStage=1;SmokeWall=Now;return false;
    }
    if(Now-SmokeWall>18.0)return Fail(TEXT("stage timeout"));
    if(SmokeStage==1&&Age>=2.f){
        for(TActorIterator<AEmberWraith> It(GetWorld());It;++It){SmokeEnemy=*It;break;}
        if(!SmokeEnemy.IsValid()||ActiveWraiths<1)return Fail(TEXT("spawn"));
        if(auto* Knight=SmokeEnemy.Get();Knight&&Knight->KindId==0){
            // Actual spawned actor: independent visual and query-only hit zone.
            const float Radius=Knight->WeakPoint?Knight->WeakPoint->GetUnscaledSphereRadius():0.f;
            const FVector Expected=FVector(EmberKnightVisual::Depth,EmberKnightVisual::Width,EmberKnightVisual::Height)*(Radius/50.f);
            if(Radius<=0||!Knight->Eye||!Knight->Eye->IsVisible()||!Knight->Eye->GetRelativeScale3D().Equals(Expected,.001)||
               Knight->Eye->GetCollisionEnabled()!=ECollisionEnabled::NoCollision||Knight->WeakPoint->GetCollisionEnabled()!=ECollisionEnabled::QueryOnly||
               !Cast<UMaterialInstanceDynamic>(Knight->Eye->GetMaterial(0))||Knight->Eye->GetMaterial(0)==Knight->MarkInk.Get())return Fail(TEXT("Knight visual/hitbox independence"));
            if(Knight->Attack.State==EmberEnemyRules::Phase::Pursuit)for(const auto& Mark:Knight->Marks)if(Mark&&Mark->IsVisible())return Fail(TEXT("Knight idle crest visible"));
            UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE KNIGHT VISUAL PASS: narrow independent weakpoint, idle spheres hidden, query unchanged"));
        }
        if(!Runner->GetController())return Fail(TEXT("missing controller"));
        Runner->GetController()->SetControlRotation((SmokeEnemy->GetActorLocation()-Runner->Eyes->GetComponentLocation()).Rotation());
        if(!Runner->ShootForSmoke())return Fail(TEXT("projectile pool"));
        SmokePosition=SmokeEnemy->GetActorLocation();SmokeAge=Age;HandleMenu(Command::Escape);
        if(Flow.Page!=Screen::Paused)return Fail(TEXT("pause"));
        SmokeStage=2;SmokeWall=Now;return true;
    }
    if(SmokeStage==2){
        if(Now-SmokeWall<.7)return true;
        if(!Runner->HasBolt()||Age!=SmokeAge||!SmokeEnemy.IsValid()||FVector::DistSquared(SmokeEnemy->GetActorLocation(),SmokePosition)>.01)return Fail(TEXT("paused simulation"));
        HandleMenu(Command::Resume);if(!CanPlay())return Fail(TEXT("resume"));
        SmokeStage=3;SmokeWall=Now;return false;
    }
    if(SmokeStage==3&&Age>=SmokeAge+.25f){
        // Reacquire the moving target exactly as a player would; actual projectile collisions decide hits.
        // The first shot was suspended by pause. Keep casting until the real kill.
        if(!Runner->Kills){
            if(Age>SmokeAge+4.f)return Fail(TEXT("projectile collision/kill"));
            if(!SmokeEnemy.IsValid())return Fail(TEXT("target lost before kill"));
            Runner->GetController()->SetControlRotation((SmokeEnemy->GetActorLocation()-Runner->Eyes->GetComponentLocation()).Rotation());
            Runner->ShootForSmoke();
            return false;
        }
        if(Runner->Trial.XP!=1)return Fail(TEXT("kill reward"));
        if(!CheckSmokeAudio())return Fail(TEXT("audio device/ambient/cast/spatial hit playback"));
        UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE AUDIO PASS: real audio device, ambient loop, cast and spatial hit"));
        for(int32 I=0;I<3;++I)Runner->Reward(0);
        if(Flow.Page!=Screen::Draft||Runner->Trial.Level!=2||CanPlay())return Fail(TEXT("level up"));
        MenuConfirm();
        if(!CanPlay()||Runner->Trial.Choosing)return Fail(TEXT("gift"));
        HandleMenu(Command::Tree);
        if(Flow.Page!=Screen::Talents||Runner->Trial.Points()!=1)return Fail(TEXT("skill point"));
        MenuConfirm();
        if(Runner->Trial.Points()!=0||Runner->Trial.Talents[0]!=1)return Fail(TEXT("talent"));
        HandleMenu(Command::Tree);
        Runner->Hurt(1000.f);
        if(Flow.Page!=Screen::Results||Runner->Health!=0.f||Best.Seconds<=0.f)return Fail(TEXT("results"));
        HandleMenu(Command::Retry);
        if(!CanPlay()||Age!=0.f||Runner->Health!=125.f||Runner->HasBolt()||Runner->Trial.Level!=1||Runner->Trial.Talents[0]!=0||Runner->Kills!=0||ActiveWraiths!=0)return Fail(TEXT("retry reset"));
        SmokeStage=4;SmokeWall=Now;return false;
    }
    if(SmokeStage==4&&Age>=1.5f){
        if(!VerifyWeatherRuntime())return Fail(TEXT("weather pool, fog and reset"));
        if(ActiveWraiths<1||SmokeEnemy.IsValid())return Fail(TEXT("retry respawn/old enemy cleanup"));
        // Actual actor integration smoke for late archetypes, without changing ordinary wave progression.
        for(int32 Kind=5;Kind<EmberEnemyRules::VariantCount;++Kind){
            if(!EnemyMeshes.IsValidIndex(Kind)||!EnemyMeshes[Kind])return Fail(TEXT("new enemy asset"));
            FActorSpawnParameters Params;Params.SpawnCollisionHandlingOverride=ESpawnActorCollisionHandlingMethod::DontSpawnIfColliding;
            auto* Probe=GetWorld()->SpawnActor<AEmberWraith>(FVector(Kind==5?-1450.f:1450.f,900.f,75.f),FRotator::ZeroRotator,Params);
            if(!Probe)return Fail(TEXT("new enemy spawn"));
            Probe->Configure(EnemyMeshes[Kind].Get(),Kind);
            if(Probe->KindId!=Kind||!Probe->Alive()||Probe->Shape->GetStaticMesh()!=EnemyMeshes[Kind].Get()||
               Probe->Durability!=EmberEnemyRules::Get(Kind).Health||
               Probe->Torso->GetCollisionEnabled()!=ECollisionEnabled::QueryOnly||
               Probe->WeakPoint->GetCollisionEnabled()!=ECollisionEnabled::QueryOnly){
                Probe->Destroy();return Fail(TEXT("new enemy configuration"));
            }
            Probe->StartTell(Runner);Probe->UpdateEffects(.05f);
            if(Probe->Attack.State!=EmberEnemyRules::Phase::Tell||Probe->LastMarkStyle!=Kind){
                Probe->Destroy();return Fail(TEXT("new enemy telegraph style"));
            }
            Probe->ReceivePulse(nullptr,100.f,FVector::ZeroVector);Probe->UpdateEffects(.05f);
            if(Probe->Alive()||Probe->LastMarkStyle!=EmberEnemyRules::FxDeath){
                Probe->Destroy();return Fail(TEXT("new enemy death style"));
            }
            Probe->Destroy();
        }
        UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE NEW ENEMIES PASS: IDs 5/6 spawned, mesh/hit zones, tell and death"));
        // The nightmare assets must use tiny independent slits, never the
        // full weakpoint sphere or mutable hazard flash material.
        for(int32 Kind=1;Kind<=2;++Kind){
            if(!EnemyMeshes.IsValidIndex(Kind)||!EnemyMeshes[Kind])return Fail(TEXT("nightmare mesh missing"));
            FActorSpawnParameters Params;Params.SpawnCollisionHandlingOverride=ESpawnActorCollisionHandlingMethod::DontSpawnIfColliding;
            auto* Probe=GetWorld()->SpawnActor<AEmberWraith>(FVector(Kind==1?-1500.f:1500.f,-1000.f,75.f),FRotator::ZeroRotator,Params);
            if(!Probe)return Fail(TEXT("nightmare fixture spawn"));
            Probe->Configure(EnemyMeshes[Kind].Get(),Kind);
            Probe->UpdateEffects(.05f);
            const auto Face=EmberOrganicVisual::Weakpoint(Kind);
            const float Radius=Probe->WeakPoint?Probe->WeakPoint->GetUnscaledSphereRadius():0.f;
            const FVector Expected=FVector(Face.Depth,Face.Width,Face.Height)*(Radius/50.f);
            if(Radius<=0||Probe->Shape->GetStaticMesh()!=EnemyMeshes[Kind].Get()||
               !Probe->Eye||!Probe->Eye->IsVisible()||!Probe->Eye->GetRelativeScale3D().Equals(Expected,.001)||
               Probe->Eye->GetCollisionEnabled()!=ECollisionEnabled::NoCollision||
               Probe->WeakPoint->GetCollisionEnabled()!=ECollisionEnabled::QueryOnly||
               !Cast<UMaterialInstanceDynamic>(Probe->Eye->GetMaterial(0))||Probe->Eye->GetMaterial(0)==Probe->MarkInk.Get()){
                Probe->Destroy();return Fail(TEXT("nightmare visual/hitbox independence"));
            }
            for(const auto& Mark:Probe->Marks)if(Mark&&Mark->IsVisible()){Probe->Destroy();return Fail(TEXT("nightmare idle crest visible"));}
            Probe->StartTell(Runner);Probe->UpdateEffects(.05f);
            if(Probe->Attack.State!=EmberEnemyRules::Phase::Tell||Probe->LastMarkStyle!=Kind){
                Probe->Destroy();return Fail(TEXT("nightmare original telegraph"));
            }
            Probe->Destroy();
        }
        UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE NIGHTMARE VISUAL PASS: Maw/Oracle mesh, independent seams, idle spheres hidden, original tell and hit zone"));
        if(!VerifyLargeThreatRuntime(Runner))return Fail(TEXT("large threat actors, segment queries and distinct impact"));
        if(!VerifyNightmareRuntime(Runner))return Fail(TEXT("nightmare guard, channel and leap"));
        // Actual runtime components: verify the two authored directional lights
        // select unique priorities instead of competing for the forward pass.
        int32 LightCount=0;TSet<int32> Priorities;
        for(TActorIterator<ADirectionalLight> It(GetWorld());It;++It){
            if(auto* D=Cast<UDirectionalLightComponent>(It->GetLightComponent())){
                ++LightCount;Priorities.Add(D->ForwardShadingPriority);
            }
        }
        if(LightCount!=2||Priorities.Num()!=2||!Priorities.Contains(1)||!Priorities.Contains(0))return Fail(TEXT("directional light priority"));
        UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE LIGHT PRIORITY PASS: key=1 fill=0"));
        // The freshly respawned runtime actor must actually pursue under the
        // new motion policy; the earlier pause stage already checked no movement.
        for(TActorIterator<AEmberWraith> It(GetWorld());It;++It){if(It->Alive()){SmokeEnemy=*It;break;}}
        if(!SmokeEnemy.IsValid())return Fail(TEXT("motion target"));
        SmokePosition=SmokeEnemy->GetActorLocation();SmokeAge=Age;
        SmokeStage=40;SmokeWall=Now;return false;
    }
    if(SmokeStage==40&&Age>=SmokeAge+.30f){
        if(!CanPlay()||!SmokeEnemy.IsValid()||!SmokeEnemy->Alive())return Fail(TEXT("motion target lost"));
        const float Travel=float((SmokeEnemy->GetActorLocation()-SmokePosition).Size2D());
        if(!FMath::IsFinite(Travel)||Travel<5.f||Travel>300.f)return Fail(TEXT("actual bounded enemy movement"));
        UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE ENEMY MOTION PASS: actual pursuit displacement %.1f cm after retry; paused motion checked earlier"),Travel);
        // Place the real pawn just beyond the playable rim with outward momentum.
        // Leave the normal Character Tick responsible for clamping and braking.
        Runner->SetActorLocation(FVector(SafeRadius+120.f,0,110.f),false,nullptr,ETeleportType::TeleportPhysics);
        Runner->GetCharacterMovement()->Velocity=FVector(400.f,0,0);
        SmokeStage=5;SmokeWall=Now;return false;
    }
    if(SmokeStage==5&&Now-SmokeWall>=.15){
        const FVector P=Runner->GetActorLocation();
        const FVector Out=FVector(P.X,P.Y,0).GetSafeNormal();
        if(P.Size2D()>SafeRadius+1.f||FVector::DotProduct(Runner->GetCharacterMovement()->Velocity,Out)>1.f)return Fail(TEXT("rim clamp / outward velocity"));
        Runner->SetActorLocation(FVector(0,0,-250.f),false,nullptr,ETeleportType::TeleportPhysics);
        Runner->GetCharacterMovement()->Velocity=FVector(100.f,50.f,-400.f);
        SmokeStage=6;SmokeWall=Now;return false;
    }
    if(SmokeStage==6&&Now-SmokeWall>=.15){
        const FVector P=Runner->GetActorLocation();
        if(P.Z<=0.f||P.Size2D()>5.f)return Fail(TEXT("fall recovery"));
        UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE BOUNDARY PASS: rim clamp, outward brake, fall recovery"));
        // Target a real spawned Wraith; use the actual LMB handler, camera aim,
        // ECC_Visibility trace and enemy durability/death path, not injected damage.
        for(TActorIterator<AEmberWraith> It(GetWorld());It;++It){SmokeEnemy=*It;break;}
        if(!SmokeEnemy.IsValid()||!Runner->GetController())return Fail(TEXT("combat target"));
        const FVector Target=SmokeEnemy->GetActorLocation();
        const FVector Inward=-FVector(Target.X,Target.Y,0).GetSafeNormal();
        FVector Position=Target+Inward*750.f;Position.Z=110.f;
        Runner->SetActorLocation(Position,false,nullptr,ETeleportType::TeleportPhysics);
        Runner->GetCharacterMovement()->StopMovementImmediately();
        Runner->GetController()->SetControlRotation((Target-Runner->Eyes->GetComponentLocation()).Rotation());
        Runner->StartPulse();
        SmokeStage=7;SmokeWall=Now;return false;
    }
    if(SmokeStage==7){
        if(!Runner->GetController()||!CanPlay())return Fail(TEXT("combat state"));
        if(SmokeEnemy.IsValid()){
            const FVector Target=SmokeEnemy->GetActorLocation();
            Runner->GetController()->SetControlRotation((Target-Runner->Eyes->GetComponentLocation()).Rotation());
        }else{
            Runner->StopPulse();
            if(Runner->Kills<1)return Fail(TEXT("pulse kill not credited"));
            UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE COMBAT PASS: aimed LMB sweep, durability, kill credit, death removal"));
            SmokeStage=99;UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE SMOKE PASS: intro, class, draft, start, actual spawn, pause, resume, damage/results, retry, respawn, boundary, combat, light priority"));
            FPlatformMisc::RequestExit(false);return true;
        }
    }
    return false;
}
void AEmberArenaMode::BuildBenchmark(AEmberRunner* Runner)
{
    Runner->SetActorLocation(FVector(-1200,0,110));
    Runner->GetCharacterMovement()->DisableMovement();
    if(auto* PC=Cast<APlayerController>(Runner->GetController())){
        PC->SetControlRotation(FRotator(-3,0,0));
        PC->SetIgnoreLookInput(true);PC->SetIgnoreMoveInput(true);
        Runner->DisableInput(PC);
    }
    for(int32 I=0;I<BenchmarkCount;++I){
        const int32 Row=I/8, Col=I%8, Kind=I%3;
        const FVector L(350.f+Row*350.f,(Col-3.5f)*140.f,75.f);
        FActorSpawnParameters Params;Params.SpawnCollisionHandlingOverride=ESpawnActorCollisionHandlingMethod::DontSpawnIfColliding;
        auto* E=GetWorld()->SpawnActor<AEmberWraith>(L,FRotator(0,180,0),Params);
        if(E){E->Configure(EnemyMeshes[Kind].Get(),Kind,false);E->SetActorTickEnabled(false);++ActiveWraiths;}
    }
    bBenchmarkBuilt=true;
    BenchmarkSamples.Reserve(20000);
    BenchmarkStart=BenchmarkPrevious=FPlatformTime::Seconds();
    UE_LOG(LogTemp,Display,TEXT("EMBER BENCH START requested=%d actual=%d"),BenchmarkCount,ActiveWraiths);
}
void AEmberArenaMode::LogRenderProfile()
{
    // Read after warmup so startup ExecCmds and the viewport are settled.
    int32 ViewX=0,ViewY=0;if(auto* PC=GetWorld()->GetFirstPlayerController())PC->GetViewportSize(ViewX,ViewY);
    auto CVar=[](const TCHAR* Name){auto* Var=IConsoleManager::Get().FindConsoleVariable(Name);return Var?Var->GetFloat():-1.f;};
    UE_LOG(LogTemp,Display,TEXT("EMBER RENDER gi=%.0f reflections=%.0f vsm=%.0f aa=%.0f nanite=%.0f"),
        CVar(TEXT("r.DynamicGlobalIlluminationMethod")),CVar(TEXT("r.ReflectionMethod")),
        CVar(TEXT("r.Shadow.Virtual.Enable")),CVar(TEXT("r.AntiAliasingMethod")),CVar(TEXT("r.Nanite")));
    UE_LOG(LogTemp,Display,TEXT("EMBER BENCH PROFILE viewport=%dx%d screen=%.1f vsync=%.0f maxfps=%.1f"),ViewX,ViewY,CVar(TEXT("r.ScreenPercentage")),CVar(TEXT("r.VSync")),CVar(TEXT("t.MaxFPS")));
}
void AEmberArenaMode::SampleCombat()
{
    if(!CanPlay()){CombatPrevious=0;return;}
    const double Now=FPlatformTime::Seconds();
    if(CombatPrevious>0){
        const double Span=Now-CombatPrevious;
        CombatSeconds+=Span;
        CombatFrames.Add(float(Span*1000.));
    }
    CombatPrevious=Now;
    if(CombatSeconds<10.&&CombatFrames.Num()<12000)return;
    const int32 Count=CombatFrames.Num();
    CombatFrames.Sort();
    const double MiB=FPlatformMemory::GetStats().UsedPhysical/1048576.;
    UE_LOG(LogTemp,Display,TEXT("EMBER COMBAT PROFILE age=%.1f wave=%d enemies=%d samples=%d fps=%.2f p95_ms=%.2f p99_ms=%.2f ram_mib=%.1f"),
        Age,Wave,ActiveWraiths,Count,Count/CombatSeconds,CombatFrames[FMath::CeilToInt(Count*.95)-1],
        CombatFrames[FMath::CeilToInt(Count*.99)-1],MiB);
    CombatSeconds=0;CombatFrames.Reset();
}

void AEmberArenaMode::SampleBenchmark()
{
    if(bBenchmarkLogged)return;
    const double Now=FPlatformTime::Seconds();
    const double Elapsed=Now-BenchmarkStart;
    const double FrameMs=(Now-BenchmarkPrevious)*1000.0;
    BenchmarkPrevious=Now;
    if(Elapsed>=5.0&&Elapsed>=MemoryTime){
        if(MemoryTime==0)LogRenderProfile();
        LastMemory=FPlatformMemory::GetStats().UsedPhysical;
        if(!BaselineMemory)BaselineMemory=LastMemory;
        HighMemory=FMath::Max(HighMemory,LastMemory);
        MemoryTime=Elapsed+.5;
    }
    if(Elapsed>=5.0&&Elapsed<25.0&&BenchmarkSamples.Num()<20000)BenchmarkSamples.Add(FrameMs);
    if(Elapsed<25.0)return;
    bBenchmarkLogged=true;
    FPlatformMisc::RequestExit(false);
    if(ActiveWraiths!=BenchmarkCount||BenchmarkSamples.Num()<30){UE_LOG(LogTemp,Error,TEXT("EMBER BENCH INVALID requested=%d actual=%d samples=%d"),BenchmarkCount,ActiveWraiths,BenchmarkSamples.Num());return;}
    UE_LOG(LogTemp,Display,TEXT("EMBER MEMORY start_mib=%.2f peak_mib=%.2f end_mib=%.2f"),
        BaselineMemory/1048576.,HighMemory/1048576.,LastMemory/1048576.);
    BenchmarkSamples.Sort();
    double Total=0;for(double Value:BenchmarkSamples)Total+=Value;
    const int32 N=BenchmarkSamples.Num();
    UE_LOG(LogTemp,Display,TEXT("EMBER BENCH RESULT enemies=%d samples=%d mean_ms=%.3f p95_ms=%.3f p99_ms=%.3f fps=%.2f"),ActiveWraiths,N,Total/N,BenchmarkSamples[FMath::CeilToInt(N*.95)-1],BenchmarkSamples[FMath::CeilToInt(N*.99)-1],1000.0*N/Total);
}
void AEmberArenaMode::SpawnWraith()
{
    auto* PC=GetWorld()->GetFirstPlayerController();
    APawn* P=PC?PC->GetPawn().Get():nullptr;if(!P)return;
    // A failed collision/edge sample cannot skip the opening enemy mix.
    // The successful ordinary ordinal also preserves the existing gate serial.
    const int32 Sequence=SpawnNumber+1;
    const int32 Type=EmberPressure::EnemyKind(Sequence,Age);
    const FVector Origin=P->GetActorLocation();
    const float Facing=PC->GetControlRotation().Yaw;
    if(LargeThreatAssets()&&Age>=100.f&&ActiveWraiths<48){
        int32 Chains=0,Giants=0;
        for(TActorIterator<AEmberWraith> It(GetWorld());It;++It){Chains+=It->KindId==EmberSegmentPath::Centipede;Giants+=It->KindId==EmberSegmentPath::Giant;}
        const int32 Special=EmberSegmentPath::SpecialKind(Type,Sequence,Age,ActiveWraiths,Chains,Giants,true);
        if(Special!=Type){
            // Fixed ring safely inside the full chain envelope; all body pieces checked.
            for(int32 Try=0;Try<EmberPressure::SpawnAttempts;++Try){
                const float Angle=FMath::DegreesToRadians(float((Sequence%360)*137+Try*137));
                const FVector Head(FMath::Cos(Angle)*2500.f,FMath::Sin(Angle)*2500.f,75.f);
                const FVector Dir=(Origin-Head).GetSafeNormal2D();
                if(!EmberSegmentPath::SafeSpawn({float(Head.X),float(Head.Y)},{float(Dir.X),float(Dir.Y)},{float(Origin.X),float(Origin.Y)}))continue;
                if(SpawnSpecial(Special,Head,Dir.Rotation())){++SpawnNumber;++ActiveWraiths;return;}
            }
        }
    }
    if(NightmareAssets()&&Age>=55.f&&ActiveWraiths<48){
        int32 Bones=0,Mothers=0,Reapers=0;
        for(TActorIterator<AEmberWraith> It(GetWorld());It;++It){Bones+=It->KindId==EmberNightmare::Bone;Mothers+=It->KindId==EmberNightmare::Mother;Reapers+=It->KindId==EmberNightmare::Reaper;}
        const int Kind=EmberNightmare::Select(Type,Sequence,Age,ActiveWraiths,Bones,Mothers,Reapers,true);
        if(Kind!=Type)for(int32 Try=0;Try<EmberPressure::SpawnAttempts;++Try){
            const auto Anchor=EmberPressure::SpawnCandidate(Age,Sequence,Type,Try,float(Origin.X),float(Origin.Y),Facing);
            if(!Anchor.Valid)continue;
            const FVector L(Anchor.X,Anchor.Y,75.f);
            if(SpawnNightmare(Kind,L,(Origin-L).GetSafeNormal2D().Rotation())){++SpawnNumber;++ActiveWraiths;return;}
        }
    }
    for(int32 Try=0;Try<EmberPressure::SpawnAttempts;++Try)
    {
        const auto Anchor=EmberPressure::SpawnCandidate(Age,Sequence,Type,Try,float(Origin.X),float(Origin.Y),Facing);
        if(!Anchor.Valid)continue;
        const FVector L(Anchor.X,Anchor.Y,75.f);
        FActorSpawnParameters Params;Params.SpawnCollisionHandlingOverride=ESpawnActorCollisionHandlingMethod::DontSpawnIfColliding;
        if(auto* E=GetWorld()->SpawnActor<AEmberWraith>(L,FRotator::ZeroRotator,Params)){
            UStaticMesh* Mesh=EnemyMeshes.IsValidIndex(Type)?EnemyMeshes[Type].Get():nullptr;
            E->Configure(Mesh,Type);
            ++SpawnNumber;++ActiveWraiths;
            if(Age<60.f&&Sequence<=20){
                UE_LOG(LogTemp,Display,TEXT("EMBER EARLY ENCOUNTER SPAWN ordinal=%d kind=%d age=%.2f separation=%.0f mesh=%s"),
                    Sequence,Type,Age,float(FVector::Dist2D(L,Origin)),Mesh?*Mesh->GetName():TEXT("<fallback>"));
            }
            return;
        }
    }
}

void AEmberRunner::ShowHouse(EmberFlow::Screen Page)
{
    using EmberFlow::Screen;
    const bool Display=Page==Screen::Main;
    Witch->SetVisibility(Display);
    const bool InRun=Page==Screen::Running||Page==Screen::Draft||Page==Screen::Talents||Page==Screen::Paused;
    Kluska->SetVisibility(Display||(IsJoanna()&&InRun));
    Relic->SetVisibility(InRun,true);
    if(Core)Core->SetVisibility(InRun&&int32(Armament)<3);
    if(Display){
        Witch->SetWorldLocationAndRotation(FVector(365,178,1),FRotator(0,205,0));
        Kluska->SetWorldLocationAndRotation(FVector(333,245,1),FRotator(0,209,0));
    }
}

void AEmberRunner::SendHound()
{
    if(!CanRun()||!IsJoanna()||Pursued.IsValid())return;
    if(!Hunt.Send(Marked.IsValid()&&Marked->Alive()))return;
    Pursued=Marked;
    GetWorld()->GetAuthGameMode<AEmberArenaMode>()->Cue(TEXT("Dash"),nullptr,.65f);
}

void AEmberRunner::TickHound(float Dt,float Age)
{
    Hunt.Tick(Dt);
    if(!Pursued.IsValid()||!Pursued->Alive())Pursued.Reset();
    auto* Enemy=Pursued.Get();
    FVector Goal=Enemy?Enemy->GetActorLocation():GetActorLocation()+175*GetActorForwardVector()-110*GetActorRightVector();
    Goal.Z=0;
    Goal=Goal.GetClampedToMaxSize(SafeRadius);
    FVector P=Kluska->GetComponentLocation();
    P.Z=0;
    const FVector Direction=(Goal-P).GetSafeNormal2D();
    const float Distance=float((Goal-P).Size2D());
    const float Step=FMath::Min((Enemy?1550.f:990.f)*Dt,FMath::Max(0.f,Distance-(Enemy?70.f:0.f)));
    P+=Direction*Step;
    const float Stride=FMath::Sin(Age*(Enemy?23.f:17.f));
    P.Z=1+(Step>0?FMath::Abs(Stride)*(Enemy?11.f:4.f):0.f);
    FRotator Facing=Step>0?Direction.Rotation():GetActorRotation();
    if(Step>0)Facing.Pitch=Stride*6;
    Kluska->SetWorldLocationAndRotation(P,Facing);
    if(Enemy&&Distance-Step<=105){
        Pursued.Reset();
        Exposed=Enemy;Hunt.OpenLeft=3;
        const FVector Point=Enemy->GetActorLocation();
        Burst(Point,FVector::UpVector,10,380);
        GetWorld()->GetAuthGameMode<AEmberArenaMode>()->Cue(TEXT("Impact"),&Point,.75f);
        Enemy->ReceivePulse(this,1.5f,Direction*52);
    }
}
