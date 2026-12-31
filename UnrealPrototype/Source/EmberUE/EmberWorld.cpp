#include "EmberArena.h"
#include "EmberLighting.h"
#include "EmberGrimLook.h"
#include "Misc/CommandLine.h"
#include "Misc/Parse.h"
#include "EmberDecorLayout.h"
#include "Components/InstancedStaticMeshComponent.h"
#include "Engine/StaticMesh.h"
#include "Engine/World.h"
#include "Materials/MaterialInstanceDynamic.h"

void AEmberArenaMode::BuildHorizon()
{
    // GameMode itself is hidden. Give the backdrop a visible identity transform.
    AActor* Horizon=GetWorld()->SpawnActor<AActor>();
    if(!Horizon)return;
    auto* Root=NewObject<USceneComponent>(Horizon);
    Root->SetMobility(EComponentMobility::Static);
    Horizon->SetRootComponent(Root);
    Root->RegisterComponent();
    auto Batch=[Horizon,Root](const TCHAR* Path,bool Moving){
        auto* Parts=NewObject<UInstancedStaticMeshComponent>(Horizon);
        Horizon->AddInstanceComponent(Parts);
        Parts->SetupAttachment(Root);
        Parts->SetMobility(Moving?EComponentMobility::Movable:EComponentMobility::Static);
        Parts->SetStaticMesh(LoadObject<UStaticMesh>(nullptr,Path));
        Parts->SetCollisionEnabled(ECollisionEnabled::NoCollision);
        Parts->SetCanEverAffectNavigation(false);
        Parts->SetCastShadow(false);
        Parts->RegisterComponent();
        return Parts;
    };
    auto* Towers=Batch(TEXT("/Game/Ember/Meshes/SM_RivenColumn.SM_RivenColumn"),false);
    auto* Belfries=Batch(TEXT("/Game/Ember/Meshes/SM_BellPriest.SM_BellPriest"),false);
    FRandomStream Stream(159);
    for(int32 I=0;I<54;++I){
        const float A=(I+Stream.FRandRange(-.18f,.18f))*2*PI/54;
        const FVector Axis(FMath::Cos(A),FMath::Sin(A),0);
        const float Width=Stream.FRandRange(1.2f,2.1f);
        const float Rise=Stream.FRandRange(.65f,2.45f);
        const FVector Base=Axis*Stream.FRandRange(5600.f,8900.f)-FVector(0,0,490);
        Towers->AddInstance(FTransform(FRotator(Stream.FRandRange(-9,9),I*33.f,0),Base,FVector(Width,Width,Rise)));
        if(I%9==4){
            Belfries->AddInstance(FTransform(FRotator(0,A*180.f/PI+180.f,0),Axis*4750.f+FVector(0,0,620),FVector(5)));
        }
    }
    // Distinct Gothic props anchored to actual arches; no collision, navigation,
    // dynamic lights or moving cloth. Two bounded static instancing groups.
    auto* Censers=Batch(TEXT("/Game/Ember/Meshes/SM_HangingCenser.SM_HangingCenser"),false);
    auto* Banners=Batch(TEXT("/Game/Ember/Meshes/SM_CrimsonBanner.SM_CrimsonBanner"),false);
    if(Censers->GetStaticMesh()&&Banners->GetStaticMesh()){
        // Only nine static silhouettes are shadow casters, benefiting from VSM caching.
        Censers->SetCastShadow(true);Banners->SetCastShadow(true);
        for(const auto& Mount:EmberDecor::Mounts){
            const auto Pose=EmberDecor::Anchor(Mount);
            auto* Parts=Mount.Censer?Censers:Banners;
            Parts->AddInstance(FTransform(FRotator(0,Pose.Yaw,0),FVector(Pose.X,Pose.Y,Pose.Z),FVector(Mount.Scale)));
        }
        UE_LOG(LogTemp,Display,TEXT("EMBER GOTHIC DECOR READY censers=%d banners=%d"),Censers->GetInstanceCount(),Banners->GetInstanceCount());
    }else{
        UE_LOG(LogTemp,Warning,TEXT("EMBER GOTHIC DECOR IMPORT REQUIRED (no placeholder)"));
    }
    Ash=Batch(TEXT("/Engine/BasicShapes/Cone.Cone"),true);
    if(auto* Base=LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/Ember/Materials/M_EmberRadiance.M_EmberRadiance"))){
        AshInk=UMaterialInstanceDynamic::Create(Base,this);
        Ash->SetMaterial(0,AshInk);
    }
    for(int32 I=0;I<128;++I)Ash->AddInstance(FTransform::Identity);
    BuildWeather(Root);
    UpdateHorizon(0);
}

void AEmberArenaMode::UpdateHorizon(float Dt)
{
    UpdateWeather(Dt);
    if(!Ash)return;
    HorizonClock+=Dt;
    if(HorizonClock<NextAshUpdate)return;
    NextAshUpdate=HorizonClock+1.f/30.f;
    const float Surge=CanPlay()&&Wave>1?FMath::Max(0.f,1.f-FMath::Fmod(Age,25.f)/3.f):0.f;
    // Process-local opt-in, no new per-frame command-line parse or particle budget.
    static const bool bGrimLook=FParse::Param(FCommandLine::Get(),TEXT("EmberGrimLook"));
    if(AshInk){
        const auto Color=EmberGrimLook::Ash(Surge);
        AshInk->SetVectorParameterValue(TEXT("Color"),bGrimLook?FLinearColor(Color.R,Color.G,Color.B):
            FLinearColor(EmberLighting::AshRed+EmberLighting::AshRedSurge*Surge,.86f+1.4f*Surge,.12f));
    }
    const int32 Count=Ash->GetInstanceCount();
    for(int32 I=0;I<Count;++I){
        const float Phase=FMath::Frac(I*.618034f+HorizonClock*(.082f+.012f*(I%6)));
        const float A=I*2.39996f+HorizonClock*.036f+.045f*FMath::Sin(Phase*9.f+I);
        const float R=3570+float((I*103)%810)+90*FMath::Sin(I+HorizonClock*.7f);
        const FVector P(R*FMath::Cos(A),R*FMath::Sin(A),15+Phase*(800+Surge*360));
        const float Size=(.019f+.009f*(I%4))*FMath::Sin(PI*Phase);
        const FTransform Pose(FRotator(16*FMath::Sin(A),A*180/PI,20),P,FVector(Size,Size,Size*3));
        Ash->UpdateInstanceTransform(I,Pose,false,I==Count-1,true);
    }
}
