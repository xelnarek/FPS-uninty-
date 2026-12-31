#include "EmberArena.h"
#include "EmberPressure.h"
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
#include "Components/StaticMeshComponent.h"
#include "Components/DirectionalLightComponent.h"
#include "Components/PointLightComponent.h"
#include "Components/ExponentialHeightFogComponent.h"
#include "Components/InputComponent.h"
#include "Engine/StaticMeshActor.h"
#include "Engine/DirectionalLight.h"
#include "Engine/PointLight.h"
#include "Engine/ExponentialHeightFog.h"
#include "Engine/Canvas.h"
#include "Engine/World.h"
#include "EngineUtils.h"
#include "GameFramework/CharacterMovementComponent.h"
#include "GameFramework/PlayerStart.h"
#include "GameFramework/PlayerController.h"
#include "DrawDebugHelpers.h"

namespace {
constexpr float SafeRadius=3490.f;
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
}

AEmberRunner::AEmberRunner()
{
    PrimaryActorTick.bCanEverTick=true;
    GetCapsuleComponent()->InitCapsuleSize(34.f,88.f);
    Eyes=CreateDefaultSubobject<UCameraComponent>(TEXT("Eyes"));
    Eyes->SetupAttachment(GetCapsuleComponent());
    Eyes->SetRelativeLocation(FVector(0,0,66));
    Eyes->bUsePawnControlRotation=true;
    bUseControllerRotationYaw=true;
    GetCharacterMovement()->bOrientRotationToMovement=false;
    GetCharacterMovement()->MaxWalkSpeed=780.f;
    GetCharacterMovement()->JumpZVelocity=620.f;
    GetCharacterMovement()->AirControl=.6f;
    Relic=CreateDefaultSubobject<UStaticMeshComponent>(TEXT("Relic"));
    Relic->SetupAttachment(Eyes);
    Relic->SetRelativeLocation(FVector(52,24,-22));
    Relic->SetRelativeScale3D(FVector(.12f));
    Relic->SetCollisionEnabled(ECollisionEnabled::NoCollision);
    PulseGlow=CreateDefaultSubobject<UPointLightComponent>(TEXT("PulseGlow"));
    PulseGlow->SetupAttachment(Eyes); PulseGlow->SetRelativeLocation(FVector(80,0,0));
    PulseGlow->SetCastShadows(false); PulseGlow->SetAttenuationRadius(480.f);
    PulseGlow->SetLightColor(FLinearColor(1.f,.24f,.06f)); PulseGlow->SetIntensity(0.f);
}
void AEmberRunner::BeginPlay(){
    Super::BeginPlay();
    if(auto* Imported=LoadEmberMesh(TEXT("SM_Orb"))) Relic->SetStaticMesh(Imported);
    else Relic->SetStaticMesh(EngineMesh(TEXT("Sphere")));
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
    if(!CanRun()){if(auto* G=GetWorld()->GetAuthGameMode<AEmberArenaMode>())G->MenuClick();return;}
    bPulseHeld=true;Pulse();
}
void AEmberRunner::StopPulse(){bPulseHeld=false;}
void AEmberRunner::StartJump(){if(CanRun())Jump();}
void AEmberRunner::Restart(){if(auto* G=GetWorld()->GetAuthGameMode<AEmberArenaMode>())G->HandleMenu(EmberFlow::Command::Retry);}
void AEmberRunner::MenuUp(){if(auto* G=GetWorld()->GetAuthGameMode<AEmberArenaMode>())G->MenuNavigate(-1);}
void AEmberRunner::MenuDown(){if(auto* G=GetWorld()->GetAuthGameMode<AEmberArenaMode>())G->MenuNavigate(1);}
void AEmberRunner::MenuConfirm(){if(auto* G=GetWorld()->GetAuthGameMode<AEmberArenaMode>())G->MenuConfirm();}
void AEmberRunner::MenuEscape(){if(auto* G=GetWorld()->GetAuthGameMode<AEmberArenaMode>())G->HandleMenu(EmberFlow::Command::Escape);}
void AEmberRunner::MoveForward(float V){if(CanRun())AddMovementInput(GetActorForwardVector(),V);}
void AEmberRunner::MoveRight(float V){if(CanRun())AddMovementInput(GetActorRightVector(),V);}
void AEmberRunner::Turn(float V){if(CanRun())AddControllerYawInput(V*MouseSensitivity);}
void AEmberRunner::Look(float V){if(CanRun())AddControllerPitchInput(V*MouseSensitivity);}
void AEmberRunner::ApplyControlSettings(float Sensitivity,float Fov){
    MouseSensitivity=Sensitivity;Eyes->SetFieldOfView(Fov);
}
void AEmberRunner::SetFlowActive(bool bActive){
    if(bFlowActive==bActive)return;
    auto* Movement=GetCharacterMovement();
    bFlowActive=bActive;bPulseHeld=false;StopJumping();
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
    Health=100.f;Kills=0;bFallen=false;bPulseHeld=false;StopJumping();
    NextPulse=GlowUntil=0.f;PulseGlow->SetIntensity(0.f);
    SetActorLocationAndRotation(FVector(0,0,110),FRotator::ZeroRotator,false,nullptr,ETeleportType::TeleportPhysics);
    if(auto* C=GetController())C->SetControlRotation(FRotator::ZeroRotator);
    auto* Movement=GetCharacterMovement();Movement->StopMovementImmediately();Movement->DisableMovement();
    SuspendedVelocity=FVector::ZeroVector;SuspendedMovement=uint8(MOVE_Falling);bFlowActive=false;
}
void AEmberRunner::Tick(float Dt)
{
    Super::Tick(Dt);
    if(!CanRun())return;
    const float Age=GetWorld()->GetAuthGameMode<AEmberArenaMode>()->Age;
    if(bPulseHeld)Pulse();
    if(GlowUntil>0.f && Age>=GlowUntil){PulseGlow->SetIntensity(0.f);GlowUntil=0.f;}
    FVector P=GetActorLocation();
    const float Radius=FVector2D(P.X,P.Y).Size();
    if(Radius>SafeRadius){
        const FVector Normal(P.X/Radius,P.Y/Radius,0);
        P.X*=SafeRadius/Radius; P.Y*=SafeRadius/Radius; SetActorLocation(P,false,nullptr,ETeleportType::TeleportPhysics);
        auto* Movement=GetCharacterMovement(); const double Out=FVector::DotProduct(Movement->Velocity,Normal);
        if(Out>0)Movement->Velocity-=Normal*Out;
    }
    if(P.Z< -100.f){SetActorLocation(FVector(0,0,110),false,nullptr,ETeleportType::TeleportPhysics);GetCharacterMovement()->StopMovementImmediately();}
    if(Relic){const float T=GetWorld()->GetTimeSeconds();Relic->SetRelativeRotation(FRotator(6.f*FMath::Sin(T*2.f),T*30.f,5.f*FMath::Sin(T*3.f)));}
}
void AEmberRunner::Hurt(float Amount)
{
    if(!CanRun()) return;
    Health=FMath::Clamp(Health-Amount,0.f,100.f);
    if(Health<=0){bFallen=true;if(auto* G=GetWorld()->GetAuthGameMode<AEmberArenaMode>())G->HandleMenu(EmberFlow::Command::Finish);}
}
void AEmberRunner::Pulse()
{
    if(!CanRun())return;
    const float Age=GetWorld()->GetAuthGameMode<AEmberArenaMode>()->Age;
    if(Age<NextPulse)return;
    NextPulse=Age+.22f;
    GlowUntil=Age+.075f; PulseGlow->SetIntensity(950.f);
    const FVector Origin=Eyes->GetComponentLocation();
    FVector End=Origin+Eyes->GetForwardVector()*3000.f;
    FHitResult Hit;
    FCollisionQueryParams Params(SCENE_QUERY_STAT(EmberPulse),false,this);
    if(GetWorld()->LineTraceSingleByChannel(Hit,Origin,End,ECC_Visibility,Params))
    {
        End=Hit.ImpactPoint;
        if(auto* Wraith=Cast<AEmberWraith>(Hit.GetActor()))Wraith->ReceivePulse(this);
    }
    DrawDebugLine(GetWorld(),Origin+Eyes->GetForwardVector()*35,End,FColor(245,114,42),false,.12f,0,3.f);
    DrawDebugSphere(GetWorld(),End,16.f,8,FColor::Orange,false,.10f);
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
}
void AEmberWraith::Configure(UStaticMesh* Imported,int32 Kind,bool bEffects)
{
    KindId=FMath::Clamp(Kind,0,EmberEnemyRules::VariantCount-1);
    if(Imported){Shape->SetStaticMesh(Imported);const FBoxSphereBounds Bounds=Imported->GetBounds();const float Size=FMath::Clamp(150.f/FMath::Max(1.f,2.f*Bounds.BoxExtent.Z),.4f,2.f);Shape->SetRelativeScale3D(FVector(Size));Shape->SetRelativeLocation(FVector(-Bounds.Origin.X*Size,-Bounds.Origin.Y*Size,-70.f-(Bounds.Origin.Z-Bounds.BoxExtent.Z)*Size));}
    else {Shape->SetStaticMesh(EngineMesh(TEXT("Sphere")));Shape->SetRelativeScale3D(FVector(.85f,.85f,1.3f));Shape->SetRelativeLocation(FVector::ZeroVector);}
    RestLocation=Shape->GetRelativeLocation();RestScale=Shape->GetRelativeScale3D();RestRotation=Shape->GetRelativeRotation();
    Durability=EmberEnemyRules::Get(KindId).Health;Attack.Reset();HitFlash=DeathLeft=0.f;bDying=false;
    // Rendering benchmark preserves its original three static meshes and allocates no combat effects.
    if(bEffects)BuildEffects();
}
void AEmberWraith::BuildEffects()
{
    if(Marks.Num())return;
    Shape->SetMobility(EComponentMobility::Movable);
    UStaticMesh* Marker=EngineMesh(TEXT("Cube"));if(!Marker)return;
    // Four reused mesh marks serve as warning, impact flash and fragments.
    // They never collide, cast shadows, allocate in Tick, or add lights.
    for(int32 I=0;I<4;++I){
        auto* C=NewObject<UStaticMeshComponent>(this,FName(*FString::Printf(TEXT("ThreatMark%d"),I)));
        AddInstanceComponent(C);C->SetupAttachment(Body);C->SetMobility(EComponentMobility::Movable);C->SetStaticMesh(Marker);
        C->SetCollisionEnabled(ECollisionEnabled::NoCollision);C->SetCastShadow(false);C->SetVisibility(false);
        C->RegisterComponent();Marks.Add(C);
        if(I==0&&C->GetMaterial(0))MarkInk=UMaterialInstanceDynamic::Create(C->GetMaterial(0),this);
        if(MarkInk)C->SetMaterial(0,MarkInk);
    }
}
void AEmberWraith::HideMarks(){if(LastMarkStyle<0)return;for(UStaticMeshComponent* C:Marks)if(C)C->SetVisibility(false);LastMarkStyle=-1;}
void AEmberWraith::MoveSwept(const FVector& Delta)
{
    FVector P=GetActorLocation(),To=P+Delta;To.Z=P.Z;
    // Bound a swept step before applying it, rather than teleporting through other bodies.
    const float Radius=FVector2D(To.X,To.Y).Size(),Limit=SafeRadius-70.f;
    if(Radius>Limit){To.X*=Limit/Radius;To.Y*=Limit/Radius;}
    FHitResult Hit;AddActorWorldOffset(To-P,true,&Hit);
}
void AEmberWraith::StartTell(AEmberRunner* Target)
{
    if(!Target||!Attack.Begin(EmberEnemyRules::Get(KindId)))return;
    const FVector P=GetActorLocation();FVector Delta=Target->GetActorLocation()-P;Delta.Z=0;
    LockedDirection=Delta.GetSafeNormal();if(LockedDirection.IsNearlyZero())LockedDirection=GetActorForwardVector();
    SetActorRotation(LockedDirection.Rotation());
    WarningCenter=P;
    if(KindId==0)WarningCenter=P+LockedDirection*86.f;
    if(KindId==2){WarningCenter=Target->GetActorLocation();WarningCenter.Z=P.Z;}
    const float Radius=FVector2D(WarningCenter.X,WarningCenter.Y).Size();
    if(Radius>SafeRadius){WarningCenter.X*=SafeRadius/Radius;WarningCenter.Y*=SafeRadius/Radius;}
}
void AEmberWraith::ApplyImpact(AEmberRunner* Target,const FVector& Center)
{
    if(!Target||Target->Health<=0)return;
    const auto S=EmberEnemyRules::Get(KindId);const FVector P=Target->GetActorLocation();
    if(EmberEnemyRules::Within((P-Center).SizeSquared2D(),P.Z-Center.Z,S.ImpactRadius,S.Vertical)&&Attack.ConsumeImpact())Target->Hurt(S.Damage);
}
void AEmberWraith::BeginDeath()
{
    if(bDying)return;bDying=true;DeathLeft=.42f;HitFlash=0.f;Body->SetCollisionEnabled(ECollisionEnabled::NoCollision);
}
void AEmberWraith::UpdateEffects(float Dt)
{
    using namespace EmberEnemyRules;
    HitFlash=FMath::Max(0.f,HitFlash-Dt);
    const float Hit=FMath::Clamp(HitFlash/.15f,0.f,1.f);
    const float Tell=Attack.State==Phase::Tell?1.f-FMath::Clamp(Attack.Left/Get(KindId).Windup,0.f,1.f):0.f;
    const float Death=bDying?1.f-FMath::Clamp(DeathLeft/.42f,0.f,1.f):0.f;
    if(Shape){
        Shape->SetRelativeLocation(RestLocation+FVector(-12.f*Hit,0.f,-30.f*Death));
        Shape->SetRelativeScale3D(RestScale*(bDying?FMath::Max(.02f,1.f-Death):1.f+.06f*Hit+.08f*Tell));
        Shape->SetRelativeRotation(RestRotation+FRotator(-9.f*Hit-18.f*Death,0,11.f*Hit));
    }
    if(!Marks.Num())return;
    const bool bTell=Attack.State==Phase::Tell&&!bDying,bStrike=Attack.State==Phase::Strike&&!bDying;
    const int32 Style=bDying?7:bStrike?6:bTell?KindId:Hit>0?5:-1;
    if(Style<0){HideMarks();return;}
    if(Style!=LastMarkStyle){
        const FLinearColor Tints[]={FLinearColor(.85f,.50f,.12f),FLinearColor(.95f,.16f,.08f),FLinearColor(.60f,.18f,.89f),FLinearColor(.14f,.72f,.91f),FLinearColor(.95f,.32f,.11f),FLinearColor(1.f,.72f,.36f),FLinearColor(1.f,.31f,.10f),FLinearColor(.55f,.13f,.08f)};
        if(MarkInk)MarkInk->SetVectorParameterValue(FName(TEXT("Color")),Tints[Style]);
        for(UStaticMeshComponent* C:Marks)if(C)C->SetVisibility(true);LastMarkStyle=Style;
    }
    const FVector P=GetActorLocation();
    for(int32 I=0;I<Marks.Num();++I){
        auto* C=Marks[I].Get();if(!C)continue;
        const float A=I*PI/2.f;
        const FVector Radial(FMath::Cos(A),FMath::Sin(A),0);
        FVector Loc=P,Scale(.11f);FRotator Rot(0,45.f+I*90.f,0);
        if(bDying){Loc=P+Radial*(36.f+Death*145.f)+FVector(0,0,15.f+60.f*FMath::Sin(PI*Death));Scale=FVector(.15f,.12f,.28f)*FMath::Max(.02f,1.f-Death);Rot.Pitch=Death*130.f;Rot.Roll=Death*85.f;}
        else if(bTell||bStrike){
            // Fixed destination marks, with a different committed route warning for the Maw.
            if(KindId==1){Loc=P+LockedDirection*(50.f+I*55.f);Rot=LockedDirection.Rotation();Scale=FVector(.25f,.055f,.30f+.24f*Tell);}
            else {Loc=WarningCenter+Radial*Get(KindId).ImpactRadius;Scale=FVector(.09f,.09f,.24f+.35f*Tell);}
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
    const auto S=Get(KindId);
    FVector D=Target->GetActorLocation()-GetActorLocation();const float Z=D.Z;D.Z=0;
    const float Distance=D.Size();
    if(Attack.State==Phase::Pursuit){
        const FVector Dir=D.GetSafeNormal();
        if(Distance> S.StopRange)MoveSwept(Dir*FMath::Min(Distance-S.StopRange,S.Speed*Dt));
        else if(KindId==2&&Distance<450.f)MoveSwept(-Dir*FMath::Min(450.f-Distance,S.Speed*Dt*.65f));
        if(!Dir.IsNearlyZero())SetActorRotation(Dir.Rotation());
        if(Within((Target->GetActorLocation()-GetActorLocation()).SizeSquared2D(),Z,S.Trigger,S.Vertical))StartTell(Target);
    }else{
        const Transition Event=Attack.Advance(Dt,S);
        if(Event==Transition::Released&&KindId!=1){ApplyImpact(Target,WarningCenter);if(S.SelfDestruct){BeginDeath();UpdateEffects(Dt);return;}}
        if(Attack.State==Phase::Strike&&KindId==1){MoveSwept(LockedDirection*S.RushSpeed*Dt);ApplyImpact(Target,GetActorLocation());}
    }
    UpdateEffects(Dt);
}
void AEmberWraith::ReceivePulse(AEmberRunner* Source)
{
    auto* G=GetWorld()->GetAuthGameMode<AEmberArenaMode>();if(!G||!G->CanPlay()||bDying)return;
    Durability-=1.f;HitFlash=.15f;
    if(Durability<=0.f){if(Source)++Source->Kills;BeginDeath();}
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
#endif
    GetWorld()->SpawnActor<APlayerStart>(FVector(0,0,110),FRotator::ZeroRotator);
}
void AEmberArenaMode::StartPlay()
{
    BuildArena();
    EnemyMeshes={LoadEmberMesh(TEXT("SM_Knight")),LoadEmberMesh(TEXT("SM_Maw")),LoadEmberMesh(TEXT("SM_Oracle")),LoadEmberMesh(TEXT("SM_BellPriest")),LoadEmberMesh(TEXT("SM_Shatterling"))};
    Super::StartPlay();
    if(!BenchmarkCount)LoadControls();
    bool bEnemyAssets=EnemyMeshes.Num()==5;for(const auto& M:EnemyMeshes)bEnemyAssets&=M!=nullptr;
    UE_LOG(LogTemp,Display,TEXT("EMBER ENEMY ASSETS %s"),bEnemyAssets?TEXT("READY"):TEXT("IMPORT REQUIRED"));
}
void AEmberArenaMode::BuildArena()
{
    UWorld* W=GetWorld();
    UStaticMesh* Cylinder=EngineMesh(TEXT("Cylinder"));
    UStaticMesh* Floor=LoadEmberMesh(TEXT("SM_AbyssFloor"));
    // The existing collision disc and 34.9m safety radius are immutable.
    Place(W,Cylinder,FVector(0,0,-26),FVector(72.f,72.f,.5f),true,!Floor);
    if(Floor)Place(W,Floor,FVector(0,0,1),FVector(1),false);
    auto* Foundation=LoadEmberMesh(TEXT("SM_AbyssFoundation"));
    auto* Inlay=LoadEmberMesh(TEXT("SM_AbyssRimInlay"));
    auto* Arches=LoadEmberMesh(TEXT("SM_AbyssArches"));
    Place(W,Foundation,FVector(0),FVector(1),false);
    Place(W,Inlay,FVector(0,0,1),FVector(1),false);
    Place(W,Arches,FVector(0),FVector(1),false);
    auto* Column=LoadEmberMesh(TEXT("SM_RivenColumn"));
    // Open gothic colonnade is wholly outside the guard: no invisible obstacles in gameplay.
    for(int32 I=0;I<12;++I)
    {
        const float Angle=I*2.f*PI/12.f;
        const FVector Radial(FMath::Cos(Angle),FMath::Sin(Angle),0);
        const FVector Location=Radial*4100.f;
        Place(W,Column?Column:Cylinder,Location,Column?FVector(1):FVector(1.7f,1.7f,12.f),false);
        if(I%2==0){
            auto* Light=W->SpawnActor<APointLight>(Radial*3370.f+FVector(0,0,280),FRotator::ZeroRotator);
            if(Light){auto* C=Cast<UPointLightComponent>(Light->GetLightComponent());if(C){
                C->SetMobility(EComponentMobility::Movable);
                C->SetLightColor(I%4==0?FLinearColor(1.f,.32f,.11f):FLinearColor(.23f,.58f,1.f));
                C->SetIntensityUnits(ELightUnits::Lumens);
                C->SetIntensity(7400.f);C->SetAttenuationRadius(1450.f);
                C->SetCastShadows(false);C->SetVolumetricScatteringIntensity(.42f);
            }}
        }
    }
    // One shadowed directional moon key, plus a restrained unshadowed backfill.
    auto* Sun=W->SpawnActor<ADirectionalLight>(FVector(0),FRotator(-42,-45,0));
    if(Sun){auto* C=Sun->GetLightComponent();C->SetMobility(EComponentMobility::Movable);
        C->SetIntensity(4.2f);C->SetLightColor(FLinearColor(.59f,.72f,1.f));
        C->SetVolumetricScatteringIntensity(.55f);C->SetCastShadows(true);
        if(auto* D=Cast<UDirectionalLightComponent>(C))D->SetForwardShadingPriority(1);}
    auto* Fill=W->SpawnActor<ADirectionalLight>(FVector(0),FRotator(-16,130,0));
    if(Fill){auto* C=Fill->GetLightComponent();C->SetMobility(EComponentMobility::Movable);
        C->SetIntensity(.75f);C->SetLightColor(FLinearColor(.30f,.39f,.64f));
        C->SetCastShadows(false);C->SetVolumetricScatteringIntensity(.08f);
        if(auto* D=Cast<UDirectionalLightComponent>(C))D->SetForwardShadingPriority(0);}
    auto* Fog=W->SpawnActor<AExponentialHeightFog>(FVector(0,0,30),FRotator::ZeroRotator);
    if(Fog){auto* C=Fog->GetComponent();
        C->SetFogDensity(.034f);C->SetFogHeightFalloff(.82f);
        C->SetFogInscatteringColor(FLinearColor(.010f,.014f,.024f));C->SetStartDistance(160.f);
        C->SetVolumetricFog(true);C->SetVolumetricFogDistance(7600.f);
        C->SetVolumetricFogStartDistance(160.f);C->SetVolumetricFogNearFadeInDistance(240.f);
        C->SetVolumetricFogAlbedo(FColor(125,154,184));C->SetVolumetricFogScatteringDistribution(.25f);
        C->SetVolumetricFogExtinctionScale(1.05f);
    }
    UE_LOG(LogTemp,Display,TEXT("EMBER ABYSS ART %s: open 36m floor, exterior arches, static Nanite assets, six shadowless practical lights"),
        Floor&&Foundation&&Inlay&&Arches&&Column?TEXT("READY"):TEXT("IMPORT REQUIRED"));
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
    if(FlowRunner.Get()!=Runner){FlowRunner=Runner;ApplyFlowInput(Runner);}
    if(bNativeSmoke&&TickNativeSmoke(Runner))return;
    if(!CanPlay()||Runner->Health<=0)return;
    Age+=Dt;Wave=EmberPressure::Wave(Age);
    if(Age<NextSpawn) return;
    ActiveWraiths=0;for(TActorIterator<AEmberWraith> It(GetWorld());It;++It)++ActiveWraiths;
    if(ActiveWraiths<EmberPressure::HordeCap(Age))SpawnWraith();
    NextSpawn=Age+EmberPressure::SpawnInterval(Age);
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
        if(SmokeWall==0)SmokeWall=Now;
        if(Now-SmokeWall<.6)return true;
        if(Flow.Page!=Screen::Main||Age!=0||ActiveWraiths!=0||Runner->Health!=100.f)return Fail(TEXT("menu freeze"));
        HandleMenu(Command::Start);
        if(!CanPlay()||Age!=0)return Fail(TEXT("start"));
        SmokeStage=1;SmokeWall=Now;return false;
    }
    if(Now-SmokeWall>18.0)return Fail(TEXT("stage timeout"));
    if(SmokeStage==1&&Age>=2.f){
        for(TActorIterator<AEmberWraith> It(GetWorld());It;++It){SmokeEnemy=*It;break;}
        if(!SmokeEnemy.IsValid()||ActiveWraiths<1)return Fail(TEXT("spawn"));
        SmokePosition=SmokeEnemy->GetActorLocation();SmokeAge=Age;HandleMenu(Command::Escape);
        if(Flow.Page!=Screen::Paused)return Fail(TEXT("pause"));
        SmokeStage=2;SmokeWall=Now;return true;
    }
    if(SmokeStage==2){
        if(Now-SmokeWall<.7)return true;
        if(Age!=SmokeAge||!SmokeEnemy.IsValid()||FVector::DistSquared(SmokeEnemy->GetActorLocation(),SmokePosition)>.01)return Fail(TEXT("paused simulation"));
        HandleMenu(Command::Resume);if(!CanPlay())return Fail(TEXT("resume"));
        SmokeStage=3;SmokeWall=Now;return false;
    }
    if(SmokeStage==3&&Age>=SmokeAge+.25f){
        Runner->Hurt(1000.f);
        if(Flow.Page!=Screen::Results||Runner->Health!=0.f||Best.Seconds<=0.f)return Fail(TEXT("results"));
        HandleMenu(Command::Retry);
        if(!CanPlay()||Age!=0.f||Runner->Health!=100.f||Runner->Kills!=0||ActiveWraiths!=0)return Fail(TEXT("retry reset"));
        SmokeStage=4;SmokeWall=Now;return false;
    }
    if(SmokeStage==4&&Age>=1.5f){
        if(ActiveWraiths<1||SmokeEnemy.IsValid())return Fail(TEXT("retry respawn/old enemy cleanup"));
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
            UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE COMBAT PASS: aimed LMB trace, durability, kill credit, death removal"));
            SmokeStage=99;UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE SMOKE PASS: menu freeze, start, actual spawn, pause, resume, damage/results, retry, respawn, boundary, combat, light priority"));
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
    // Record actual settings, not just command-line requests.
    int32 ViewX=0,ViewY=0;if(auto* PC=Cast<APlayerController>(Runner->GetController()))PC->GetViewportSize(ViewX,ViewY);
    auto CVar=[](const TCHAR* Name){auto* Var=IConsoleManager::Get().FindConsoleVariable(Name);return Var?Var->GetFloat():-1.f;};
    UE_LOG(LogTemp,Display,TEXT("EMBER BENCH PROFILE viewport=%dx%d screen=%.1f vsync=%.0f maxfps=%.1f"),ViewX,ViewY,CVar(TEXT("r.ScreenPercentage")),CVar(TEXT("r.VSync")),CVar(TEXT("t.MaxFPS")));
}
void AEmberArenaMode::SampleBenchmark()
{
    if(bBenchmarkLogged)return;
    const double Now=FPlatformTime::Seconds();
    const double Elapsed=Now-BenchmarkStart;
    const double FrameMs=(Now-BenchmarkPrevious)*1000.0;
    BenchmarkPrevious=Now;
    if(Elapsed>=5.0&&Elapsed<25.0&&BenchmarkSamples.Num()<20000)BenchmarkSamples.Add(FrameMs);
    if(Elapsed<25.0)return;
    bBenchmarkLogged=true;
    if(ActiveWraiths!=BenchmarkCount||BenchmarkSamples.Num()<30){UE_LOG(LogTemp,Error,TEXT("EMBER BENCH INVALID requested=%d actual=%d samples=%d"),BenchmarkCount,ActiveWraiths,BenchmarkSamples.Num());return;}
    BenchmarkSamples.Sort();
    double Total=0;for(double Value:BenchmarkSamples)Total+=Value;
    const int32 N=BenchmarkSamples.Num();
    UE_LOG(LogTemp,Display,TEXT("EMBER BENCH RESULT enemies=%d samples=%d mean_ms=%.3f p95_ms=%.3f p99_ms=%.3f fps=%.2f"),ActiveWraiths,N,Total/N,BenchmarkSamples[FMath::CeilToInt(N*.95)-1],BenchmarkSamples[FMath::CeilToInt(N*.99)-1],1000.0*N/Total);
}
void AEmberArenaMode::SpawnWraith()
{
    auto* PC=GetWorld()->GetFirstPlayerController();
    APawn* P=PC?PC->GetPawn().Get():nullptr;if(!P)return;
    for(int32 Try=0;Try<12;++Try)
    {
        float A=FMath::DegreesToRadians(float((SpawnNumber++*137)%360));
        FVector L(FMath::Cos(A)*2900.f,FMath::Sin(A)*2900.f,75.f);
        if(FVector::Dist2D(L,P->GetActorLocation())<1200.f)continue;
        FActorSpawnParameters Params;Params.SpawnCollisionHandlingOverride=ESpawnActorCollisionHandlingMethod::DontSpawnIfColliding;
        const int32 Type=EmberPressure::EnemyKind(SpawnNumber,Age);
        if(auto* E=GetWorld()->SpawnActor<AEmberWraith>(L,FRotator::ZeroRotator,Params)){E->Configure(EnemyMeshes.IsValidIndex(Type)?EnemyMeshes[Type].Get():nullptr,Type);++ActiveWraiths;return;}
    }
}
