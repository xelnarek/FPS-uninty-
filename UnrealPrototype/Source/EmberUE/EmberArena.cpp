#include "EmberArena.h"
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
UStaticMesh* Mesh(const TCHAR* Name)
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
}
void AEmberRunner::BeginPlay(){
    Super::BeginPlay();
    if(auto* Imported=Mesh(TEXT("SM_Orb"))) Relic->SetStaticMesh(Imported);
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
    Input->BindAction("Jump",IE_Pressed,this,&ACharacter::Jump);
    Input->BindAction("Jump",IE_Released,this,&ACharacter::StopJumping);
    Input->BindAction("Pulse",IE_Pressed,this,&AEmberRunner::Pulse);
}
void AEmberRunner::MoveForward(float V){if(!bFallen)AddMovementInput(GetActorForwardVector(),V);}
void AEmberRunner::MoveRight(float V){if(!bFallen)AddMovementInput(GetActorRightVector(),V);}
void AEmberRunner::Turn(float V){if(!bFallen)AddControllerYawInput(V);}
void AEmberRunner::Look(float V){if(!bFallen)AddControllerPitchInput(V);}
void AEmberRunner::Tick(float Dt)
{
    Super::Tick(Dt);
    FVector P=GetActorLocation();
    const float Radius=FVector2D(P.X,P.Y).Size();
    if(Radius>SafeRadius){P.X*=SafeRadius/Radius;P.Y*=SafeRadius/Radius;SetActorLocation(P,false,nullptr,ETeleportType::TeleportPhysics);}
    if(P.Z< -100.f){SetActorLocation(FVector(0,0,110),false,nullptr,ETeleportType::TeleportPhysics);GetCharacterMovement()->StopMovementImmediately();}
    if(Relic){const float T=GetWorld()->GetTimeSeconds();Relic->SetRelativeRotation(FRotator(6.f*FMath::Sin(T*2.f),T*30.f,5.f*FMath::Sin(T*3.f)));}
}
void AEmberRunner::Hurt(float Amount)
{
    if(bFallen) return;
    Health=FMath::Clamp(Health-Amount,0.f,100.f);
    if(Health<=0){bFallen=true;GetCharacterMovement()->DisableMovement();}
}
void AEmberRunner::Pulse()
{
    if(bFallen||GetWorld()->GetTimeSeconds()<NextPulse) return;
    NextPulse=GetWorld()->GetTimeSeconds()+.22f;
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
void AEmberWraith::Configure(UStaticMesh* Imported,int32 Kind)
{
    if(Imported){Shape->SetStaticMesh(Imported);const FBoxSphereBounds Bounds=Imported->GetBounds();const float Size=FMath::Clamp(150.f/FMath::Max(1.f,2.f*Bounds.BoxExtent.Z),.4f,2.f);Shape->SetRelativeScale3D(FVector(Size));Shape->SetRelativeLocation(FVector(-Bounds.Origin.X*Size,-Bounds.Origin.Y*Size,-70.f-(Bounds.Origin.Z-Bounds.BoxExtent.Z)*Size));}
    else {Shape->SetStaticMesh(EngineMesh(TEXT("Sphere")));Shape->SetRelativeScale3D(FVector(.85f, .85f,1.3f));}
    Durability=Kind==2?5.f:Kind==1?3.f:2.f;
    Speed=Kind==1?265.f:Kind==2?135.f:200.f;
}
void AEmberWraith::Tick(float Dt)
{
    Super::Tick(Dt);
    auto* PC=GetWorld()->GetFirstPlayerController();
    auto* Target=PC?Cast<AEmberRunner>(PC->GetPawn()):nullptr;
    if(!Target||Target->Health<=0)return;
    FVector D=Target->GetActorLocation()-GetActorLocation();D.Z=0;
    const float Distance=D.Size();
    if(Distance>84.f){FHitResult Hit;AddActorWorldOffset(D.GetSafeNormal()*FMath::Min(Distance-82.f,Speed*Dt),true,&Hit);SetActorRotation(D.Rotation());}
    if(Distance<110.f&&GetWorld()->GetTimeSeconds()>NextTouch){NextTouch=GetWorld()->GetTimeSeconds()+.7f;Target->Hurt(8.f);}
}
void AEmberWraith::ReceivePulse(AEmberRunner* Source)
{
    Durability-=1.f;
    if(Durability<=0.f){if(Source)++Source->Kills;Destroy();}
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
    GetWorld()->SpawnActor<APlayerStart>(FVector(0,0,110),FRotator::ZeroRotator);
}
void AEmberArenaMode::StartPlay()
{
    BuildArena();
    EnemyMeshes={Mesh(TEXT("SM_Knight")),Mesh(TEXT("SM_Maw")),Mesh(TEXT("SM_Oracle"))};
    Super::StartPlay();
}
void AEmberArenaMode::BuildArena()
{
    UWorld* W=GetWorld();
    UStaticMesh* Cylinder=EngineMesh(TEXT("Cylinder"));
    UStaticMesh* Floor=Mesh(TEXT("SM_AbyssFloor"));
    Place(W,Cylinder,FVector(0,0,-26),FVector(72.f,72.f,.5f),true,!Floor);
    if(Floor)Place(W,Floor,FVector(0,0,1),FVector(1),false);
    auto* Column=Mesh(TEXT("SM_RivenColumn"));
    for(int32 I=0;I<12;++I)
    {
        const float Angle=I*2.f*PI/12.f;
        FVector Location(FMath::Cos(Angle)*3150.f,FMath::Sin(Angle)*3150.f,0.f);
        Place(W,Column?Column:Cylinder,Location,Column?FVector(1):FVector(1.f,1.f,12.f),false);
        if(I%2==0){
            auto* Light=W->SpawnActor<APointLight>(Location+FVector(0,0,260),FRotator::ZeroRotator);
            if(Light){auto* C=Cast<UPointLightComponent>(Light->GetLightComponent());if(C){C->SetMobility(EComponentMobility::Movable);C->SetLightColor(I%4==0?FLinearColor(.38f,.06f,.025f):FLinearColor(.03f,.20f,.30f));C->SetIntensity(3600.f);C->SetAttenuationRadius(1300.f);}}
        }
    }
    auto* Sun=W->SpawnActor<ADirectionalLight>(FVector(0),FRotator(-35,-45,0));
    if(Sun){auto* C=Sun->GetLightComponent();C->SetMobility(EComponentMobility::Movable);C->SetIntensity(.7f);C->SetLightColor(FLinearColor(.27f,.35f,.48f));}
    auto* Fog=W->SpawnActor<AExponentialHeightFog>(FVector(0,0,50),FRotator::ZeroRotator);
    if(Fog){auto* C=Fog->GetComponent();C->SetFogDensity(.035f);C->SetFogHeightFalloff(.24f);C->SetFogInscatteringColor(FLinearColor(.018f,.024f,.04f));C->SetVolumetricFog(true);}
}
void AEmberArenaMode::Tick(float Dt)
{
    Super::Tick(Dt);
    auto* PC=GetWorld()->GetFirstPlayerController();
    auto* Runner=PC?Cast<AEmberRunner>(PC->GetPawn()):nullptr;
    if(!Runner||Runner->Health<=0) return;
    Age+=Dt;Wave=1+int32(Age/25);
    if(Age<NextSpawn) return;
    int32 Count=0;for(TActorIterator<AEmberWraith> It(GetWorld());It;++It)++Count;
    if(Count<FMath::Min(48,6+Wave*4))SpawnWraith();
    NextSpawn=Age+FMath::Max(.32f,1.3f-Wave*.08f);
}
void AEmberArenaMode::SpawnWraith()
{
    auto* PC=GetWorld()->GetFirstPlayerController();
    auto* P=PC?PC->GetPawn():nullptr;if(!P)return;
    for(int32 Try=0;Try<12;++Try)
    {
        float A=FMath::DegreesToRadians(float((SpawnNumber++*137)%360));
        FVector L(FMath::Cos(A)*2900.f,FMath::Sin(A)*2900.f,75.f);
        if(FVector::Dist2D(L,P->GetActorLocation())<1200.f)continue;
        FActorSpawnParameters Params;Params.SpawnCollisionHandlingOverride=ESpawnActorCollisionHandlingMethod::DontSpawnIfColliding;
        const int32 Type=SpawnNumber%3;
        if(auto* E=GetWorld()->SpawnActor<AEmberWraith>(L,FRotator::ZeroRotator,Params)){E->Configure(EnemyMeshes.IsValidIndex(Type)?EnemyMeshes[Type].Get():nullptr,Type);return;}
    }
}
void AEmberArenaHud::DrawHUD()
{
    Super::DrawHUD();if(!Canvas)return;
    auto* PC=GetOwningPlayerController();
    auto* R=PC?Cast<AEmberRunner>(PC->GetPawn()):nullptr;
    auto* G=GetWorld()->GetAuthGameMode<AEmberArenaMode>();
    DrawText(TEXT("EMBER ABYSS | UE PC RENDER LAB"),FLinearColor(.77f,.58f,.33f),22,20,nullptr,1.15f);
    if(R&&G)DrawText(FString::Printf(TEXT("HP %.0f   WAVE %d   ECHO %d   %.1fs"),R->Health,G->Wave,R->Kills,G->Age),FLinearColor::White,22,48);
    DrawLine(Canvas->SizeX*.5f-7,Canvas->SizeY*.5f,Canvas->SizeX*.5f+7,Canvas->SizeY*.5f,FLinearColor::White);
    DrawLine(Canvas->SizeX*.5f,Canvas->SizeY*.5f-7,Canvas->SizeX*.5f,Canvas->SizeY*.5f+7,FLinearColor::White);
    if(R&&R->Health<=0)DrawText(TEXT("PRÓBA ZAKOŃCZONA - uruchom ponownie poziom"),FLinearColor::Red,40,90);
}
