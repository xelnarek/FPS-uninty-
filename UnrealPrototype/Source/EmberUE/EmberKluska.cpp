#include "EmberArena.h"
#include "Components/SceneComponent.h"
#include "Components/StaticMeshComponent.h"
#include "Engine/StaticMesh.h"
#include "Materials/MaterialInstanceDynamic.h"

void AEmberRunner::BuildKluskaRig()
{
    // Keep the imported source mesh as a safe fallback, but use an articulated
    // component rig at runtime. It is assembled from cooked engine primitives
    // and a small project-owned PBR tint material, so it needs no runtime asset
    // generation and no skeletal-mesh plug-in.
    auto* Surface=LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/Ember/Materials/M_EmberSurface.M_EmberSurface"));
    auto* Sphere=LoadObject<UStaticMesh>(nullptr,TEXT("/Engine/BasicShapes/Sphere.Sphere"));
    auto* Cylinder=LoadObject<UStaticMesh>(nullptr,TEXT("/Engine/BasicShapes/Cylinder.Cylinder"));
    auto* Cone=LoadObject<UStaticMesh>(nullptr,TEXT("/Engine/BasicShapes/Cone.Cone"));
    if(!Surface||!Sphere||!Cylinder||!Cone){
        UE_LOG(LogTemp,Warning,TEXT("EMBER KLUSKA RIG FALLBACK: surface material or primitive missing"));
        if(Kluska)Kluska->SetVisibility(true);
        return;
    }
    if(Kluska)Kluska->SetVisibility(false);

    KluskaRoot=NewObject<USceneComponent>(this,TEXT("KluskaRigRoot"));
    AddInstanceComponent(KluskaRoot);
    KluskaRoot->SetupAttachment(GetRootComponent());
    KluskaRoot->SetMobility(EComponentMobility::Movable);
    KluskaRoot->RegisterComponent();

    auto MakeInk=[this,Surface](const TCHAR* Name,const FLinearColor& Color,float Roughness){
        auto* Ink=UMaterialInstanceDynamic::Create(Surface,this,FName(Name));
        if(Ink){
            Ink->SetVectorParameterValue(TEXT("Color"),Color);
            Ink->SetScalarParameterValue(TEXT("Roughness"),Roughness);
        }
        return Ink;
    };
    auto* Coat=MakeInk(TEXT("KluskaCoat"),FLinearColor(.025f,.021f,.024f,1),.82f);
    auto* ShadowCoat=MakeInk(TEXT("KluskaShadowCoat"),FLinearColor(.009f,.008f,.012f,1),.88f);
    auto* Tan=MakeInk(TEXT("KluskaTan"),FLinearColor(.31f,.135f,.047f,1),.78f);
    auto* Honey=MakeInk(TEXT("KluskaHoney"),FLinearColor(.52f,.265f,.091f,1),.72f);
    auto* Cream=MakeInk(TEXT("KluskaCream"),FLinearColor(.68f,.47f,.24f,1),.68f);
    auto* Collar=MakeInk(TEXT("KluskaCollar"),FLinearColor(.34f,.018f,.026f,1),.42f);
    auto* Brass=MakeInk(TEXT("KluskaBrass"),FLinearColor(.72f,.39f,.075f,1),.34f);
    auto* Eye=MakeInk(TEXT("KluskaEye"),FLinearColor(.012f,.008f,.006f,1),.22f);
    auto* Glint=MakeInk(TEXT("KluskaGlint"),FLinearColor(.92f,.82f,.62f,1),.26f);

    auto AddPart=[this](USceneComponent* Parent,UStaticMesh* Mesh,const TCHAR* Name,
        const FVector& Position,const FVector& Scale,const FRotator& Rotation,
        UMaterialInterface* Material,bool CastShadow=false)->UStaticMeshComponent*{
        if(!Parent||!Mesh)return nullptr;
        auto* Part=NewObject<UStaticMeshComponent>(this,FName(Name));
        AddInstanceComponent(Part);
        Part->SetupAttachment(Parent);
        Part->SetMobility(EComponentMobility::Movable);
        Part->SetStaticMesh(Mesh);
        Part->SetCollisionEnabled(ECollisionEnabled::NoCollision);
        Part->SetGenerateOverlapEvents(false);
        Part->SetCanEverAffectNavigation(false);
        Part->SetCastShadow(CastShadow);
        Part->SetRelativeLocation(Position);
        Part->SetRelativeRotation(Rotation);
        Part->SetRelativeScale3D(Scale);
        if(Material)Part->SetMaterial(0,Material);
        Part->RegisterComponent();
        KluskaParts.Add(Part);
        return Part;
    };
    auto AddGroup=[this](USceneComponent* Parent,const TCHAR* Name,const FVector& Position)->USceneComponent*{
        if(!Parent)return nullptr;
        auto* Group=NewObject<USceneComponent>(this,FName(Name));
        AddInstanceComponent(Group);
        Group->SetupAttachment(Parent);
        Group->SetMobility(EComponentMobility::Movable);
        Group->SetRelativeLocation(Position);
        Group->RegisterComponent();
        return Group;
    };

    // Compact black-and-tan companion: clear silhouette, deep muzzle, floppy
    // ears, amber eyes, red collar and brass tag. X is forward, Z is up.
    KluskaBodyPart=AddPart(KluskaRoot,Sphere,TEXT("KluskaBody"),FVector(-4,0,40),FVector(.47f,.33f,.275f),FRotator::ZeroRotator,Coat,true);
    AddPart(KluskaRoot,Sphere,TEXT("KluskaRump"),FVector(-25,0,42),FVector(.29f,.30f,.255f),FRotator::ZeroRotator,ShadowCoat,true);
    AddPart(KluskaRoot,Sphere,TEXT("KluskaChest"),FVector(20,0,39),FVector(.28f,.285f,.275f),FRotator::ZeroRotator,Coat,true);
    AddPart(KluskaRoot,Sphere,TEXT("KluskaBib"),FVector(29,0,35),FVector(.19f,.205f,.225f),FRotator::ZeroRotator,Tan);
    AddPart(KluskaRoot,Sphere,TEXT("KluskaShoulderLeft"),FVector(19,-17,38),FVector(.22f,.13f,.24f),FRotator::ZeroRotator,ShadowCoat);
    AddPart(KluskaRoot,Sphere,TEXT("KluskaShoulderRight"),FVector(19,17,38),FVector(.22f,.13f,.24f),FRotator::ZeroRotator,ShadowCoat);

    KluskaHeadRoot=AddGroup(KluskaRoot,TEXT("KluskaHeadRoot"),FVector(34,0,65));
    KluskaHeadPart=AddPart(KluskaHeadRoot,Sphere,TEXT("KluskaHead"),FVector::ZeroVector,FVector(.225f,.245f,.225f),FRotator::ZeroRotator,Coat,true);
    AddPart(KluskaHeadRoot,Sphere,TEXT("KluskaMuzzle"),FVector(17,0,-9),FVector(.145f,.205f,.115f),FRotator::ZeroRotator,Honey);
    AddPart(KluskaHeadRoot,Sphere,TEXT("KluskaLowerMuzzle"),FVector(16,0,-18),FVector(.115f,.16f,.06f),FRotator::ZeroRotator,Tan);
    AddPart(KluskaHeadRoot,Sphere,TEXT("KluskaNose"),FVector(29,0,-7),FVector(.055f,.083f,.052f),FRotator::ZeroRotator,Eye);
    AddPart(KluskaHeadRoot,Sphere,TEXT("KluskaNoseGlint"),FVector(31,-3,-4),FVector(.012f,.018f,.012f),FRotator::ZeroRotator,Glint);
    for(int32 Side=0;Side<2;++Side){
        const float S=Side?1.f:-1.f;
        auto* Ear=AddPart(KluskaHeadRoot,Sphere,Side?TEXT("KluskaEarR"):TEXT("KluskaEarL"),
            FVector(-4,S*19,3),FVector(.105f,.075f,.18f),FRotator(0,0,S*13),ShadowCoat,true);
        KluskaEars.Add(Ear);
        AddPart(KluskaHeadRoot,Sphere,Side?TEXT("KluskaEyeR"):TEXT("KluskaEyeL"),
            FVector(8,S*18,7),FVector(.035f,.028f,.039f),FRotator::ZeroRotator,Cream);
        AddPart(KluskaHeadRoot,Sphere,Side?TEXT("KluskaPupilR"):TEXT("KluskaPupilL"),
            FVector(10,S*20,7),FVector(.021f,.018f,.025f),FRotator::ZeroRotator,Eye);
        AddPart(KluskaHeadRoot,Sphere,Side?TEXT("KluskaEyeGlintR"):TEXT("KluskaEyeGlintL"),
            FVector(11,S*21,17),FVector(.009f,.009f,.009f),FRotator::ZeroRotator,Glint);
        AddPart(KluskaHeadRoot,Sphere,Side?TEXT("KluskaBrowR"):TEXT("KluskaBrowL"),
            FVector(4,S*17,20),FVector(.065f,.035f,.027f),FRotator(0,0,-S*8),Honey);
        AddPart(KluskaHeadRoot,Sphere,Side?TEXT("KluskaCheekR"):TEXT("KluskaCheekL"),
            FVector(11,S*19,-15),FVector(.075f,.052f,.055f),FRotator::ZeroRotator,Tan);
    }

    // Four two-joint legs. Their hip and knee pivots animate independently,
    // creating a readable trot instead of sliding a rigid dog mesh.
    const float HipX[4]={19,19,-25,-25};
    const float HipY[4]={-18,18,-18,18};
    for(int32 I=0;I<4;++I){
        auto* Hip=AddGroup(KluskaRoot,*FString::Printf(TEXT("KluskaLegRoot%d"),I),FVector(HipX[I],HipY[I],26));
        KluskaLegRoots.Add(Hip);
        AddPart(Hip,Cylinder,*FString::Printf(TEXT("KluskaUpperLeg%d"),I),FVector(0,0,-9),
            FVector(.078f,.078f,.19f),FRotator::ZeroRotator,Coat,true);
        auto* Knee=AddGroup(Hip,*FString::Printf(TEXT("KluskaKnee%d"),I),FVector(0,0,-18));
        KluskaKneeRoots.Add(Knee);
        AddPart(Knee,Cylinder,*FString::Printf(TEXT("KluskaLowerLeg%d"),I),FVector(0,0,-8),
            FVector(.064f,.064f,.17f),FRotator::ZeroRotator,Tan,true);
        AddPart(Knee,Sphere,*FString::Printf(TEXT("KluskaPaw%d"),I),FVector(5,0,-15),
            FVector(.09f,.074f,.055f),FRotator::ZeroRotator,Honey,true);
    }

    // Layered tail gives the idle wag and the running counter-swing a visible
    // silhouette without duplicating the tail that existed in the static mesh.
    KluskaTailRoot=AddGroup(KluskaRoot,TEXT("KluskaTailRoot"),FVector(-41,0,49));
    AddPart(KluskaTailRoot,Cone,TEXT("KluskaTailBase"),FVector(-5,0,4),
        FVector(.075f,.075f,.20f),FRotator(-62,0,0),ShadowCoat);
    KluskaTailTip=AddGroup(KluskaTailRoot,TEXT("KluskaTailTip"),FVector(-15,0,8));
    AddPart(KluskaTailTip,Cone,TEXT("KluskaTailEnd"),FVector(-3,0,2),
        FVector(.045f,.045f,.13f),FRotator(-32,0,0),Coat);

    // A fitted red collar and a small brass tag make the companion readable
    // at gameplay distance, not just as a black silhouette.
    AddPart(KluskaRoot,Cylinder,TEXT("KluskaCollar"),FVector(25,0,48),
        FVector(.14f,.22f,.045f),FRotator(0,90,0),Collar);
    AddPart(KluskaRoot,Sphere,TEXT("KluskaTag"),FVector(35,-2,34),
        FVector(.052f,.044f,.065f),FRotator(0,0,35),Brass);
    AddPart(KluskaRoot,Sphere,TEXT("KluskaTagCore"),FVector(36,-2,34),
        FVector(.022f,.025f,.028f),FRotator::ZeroRotator,Glint);

    KluskaRoot->SetWorldScale3D(FVector(.88f));
    KluskaRoot->SetWorldLocationAndRotation(FVector(175,-110,1),FRotator::ZeroRotator);
    UE_LOG(LogTemp,Display,TEXT("EMBER KLUSKA RIG READY parts=%d legs=%d ears=%d"),
        KluskaParts.Num(),KluskaLegRoots.Num(),KluskaEars.Num());
}

void AEmberRunner::TickKluskaRig(float Dt,float Age,float Speed,bool bAttacking,const FVector& LookDirection)
{
    if(!KluskaRoot)return;
    KluskaAttackLeft=FMath::Max(0.f,KluskaAttackLeft-Dt);
    const float Move=FMath::Clamp(Speed/1250.f,0.f,1.f);
    const float Gait=FMath::Max(Move,bAttacking?.72f:0.f);
    KluskaStride+=Dt*FMath::Lerp(2.2f,16.5f,Gait);
    const float Phase=KluskaStride;
    const float Breath=FMath::Sin(Age*2.35f);
    const float Bob=Gait*1.7f*FMath::Abs(FMath::Sin(Phase*2.f))+(1.f-Gait)*.65f*Breath;
    const float Attack=FMath::Clamp(KluskaAttackLeft/.26f,0.f,1.f);
    if(KluskaBodyPart)KluskaBodyPart->SetRelativeLocation(FVector(-4,0,40.f+Bob));
    if(KluskaHeadRoot){
        const FVector Look=LookDirection.GetSafeNormal2D();
        const float Yaw=Look.IsNearlyZero()?0.f:FMath::Clamp(FMath::FindDeltaAngleDegrees(KluskaRoot->GetComponentRotation().Yaw,Look.Rotation().Yaw),-24.f,24.f);
        KluskaHeadRoot->SetRelativeLocation(FVector(34.f+10.f*Attack,0,65.f+Bob*.8f+5.f*Attack));
        KluskaHeadRoot->SetRelativeRotation(FRotator(-5.f*Gait-24.f*Attack+2.f*Breath,Yaw,3.f*FMath::Sin(Phase)*Gait));
    }
    const float Offsets[4]={0.f,PI,PI,0.f};
    for(int32 I=0;I<KluskaLegRoots.Num()&&I<4;++I){
        const float Swing=FMath::Sin(Phase+Offsets[I])*(Gait>.05f?34.f*Gait:2.2f);
        if(KluskaLegRoots[I])KluskaLegRoots[I]->SetRelativeRotation(FRotator(Swing+(I<2?24.f*Attack:0.f),0,0));
        if(KluskaKneeRoots.IsValidIndex(I)&&KluskaKneeRoots[I]){
            const float Bend=FMath::Max(0.f,-Swing)*.72f+10.f*Attack*(I<2?1.f:0.f);
            KluskaKneeRoots[I]->SetRelativeRotation(FRotator(Bend,0,0));
        }
    }
    for(int32 I=0;I<KluskaEars.Num();++I){
        const float Side=I?1.f:-1.f;
        if(KluskaEars[I])KluskaEars[I]->SetRelativeRotation(FRotator(
            7.f*FMath::Sin(Phase*2.f+I)*Gait+5.f*Breath,
            0,Side*(13.f+8.f*FMath::Sin(Age*5.f+I))));
    }
    if(KluskaTailRoot)KluskaTailRoot->SetRelativeRotation(FRotator(
        -18.f+8.f*FMath::Sin(Age*3.1f),0,30.f*FMath::Sin(Age*(Gait>.1f?10.f:7.5f))));
    if(KluskaTailTip)KluskaTailTip->SetRelativeRotation(FRotator(
        12.f*FMath::Sin(Age*11.f),0,12.f*FMath::Sin(Age*9.f+1.f)));
}
