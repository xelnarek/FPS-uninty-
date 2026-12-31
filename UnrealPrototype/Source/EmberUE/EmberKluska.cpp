#include "EmberArena.h"
#include "Components/SceneComponent.h"
#include "Components/StaticMeshComponent.h"
#include "Engine/StaticMesh.h"
#include "Materials/MaterialInstanceDynamic.h"

void AEmberRunner::BuildKluskaRig()
{
    auto* Surface=LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/Ember/Materials/M_EmberSurface.M_EmberSurface"));
    auto* Sphere=LoadObject<UStaticMesh>(nullptr,TEXT("/Engine/BasicShapes/Sphere.Sphere"));
    auto* Cylinder=LoadObject<UStaticMesh>(nullptr,TEXT("/Engine/BasicShapes/Cylinder.Cylinder"));
    auto* Cone=LoadObject<UStaticMesh>(nullptr,TEXT("/Engine/BasicShapes/Cone.Cone"));
    auto* Cube=LoadObject<UStaticMesh>(nullptr,TEXT("/Engine/BasicShapes/Cube.Cube"));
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
    auto* Coat=MakeInk(TEXT("KluskaCoat"),FLinearColor(.024f,.020f,.023f,1),.84f);
    auto* ShadowCoat=MakeInk(TEXT("KluskaShadowCoat"),FLinearColor(.008f,.007f,.010f,1),.90f);
    auto* Tan=MakeInk(TEXT("KluskaTan"),FLinearColor(.30f,.125f,.040f,1),.80f);
    auto* Honey=MakeInk(TEXT("KluskaHoney"),FLinearColor(.53f,.265f,.085f,1),.72f);
    auto* Cream=MakeInk(TEXT("KluskaCream"),FLinearColor(.72f,.52f,.29f,1),.68f);
    auto* Mouth=MakeInk(TEXT("KluskaMouth"),FLinearColor(.055f,.004f,.008f,1),.91f);
    auto* Collar=MakeInk(TEXT("KluskaCollar"),FLinearColor(.40f,.012f,.026f,1),.44f);
    auto* Brass=MakeInk(TEXT("KluskaBrass"),FLinearColor(.78f,.43f,.085f,1),.32f);
    auto* Eye=MakeInk(TEXT("KluskaEye"),FLinearColor(.012f,.008f,.006f,1),.19f);
    auto* Glint=MakeInk(TEXT("KluskaGlint"),FLinearColor(.96f,.86f,.69f,1),.22f);
    auto* Claw=MakeInk(TEXT("KluskaClaw"),FLinearColor(.14f,.105f,.09f,1),.56f);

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

    // Small black-and-tan mixed-breed silhouette: rounded rib cage, raised
    // shoulders, tapered muzzle, floppy ears, warm eyes and a fitted collar.
    KluskaBodyPart=AddPart(KluskaRoot,Sphere,TEXT("KluskaBody"),FVector(-5,0,42),FVector(.49f,.335f,.285f),FRotator::ZeroRotator,Coat,true);
    AddPart(KluskaRoot,Sphere,TEXT("KluskaRump"),FVector(-29,0,43),FVector(.295f,.305f,.255f),FRotator::ZeroRotator,ShadowCoat,true);
    AddPart(KluskaRoot,Sphere,TEXT("KluskaBackRidge"),FVector(-8,0,59),FVector(.30f,.235f,.095f),FRotator::ZeroRotator,Coat);
    AddPart(KluskaRoot,Sphere,TEXT("KluskaChest"),FVector(19,0,42),FVector(.275f,.285f,.275f),FRotator::ZeroRotator,Coat,true);
    AddPart(KluskaRoot,Sphere,TEXT("KluskaChestBib"),FVector(28,0,37),FVector(.18f,.205f,.23f),FRotator::ZeroRotator,Tan,true);
    AddPart(KluskaRoot,Sphere,TEXT("KluskaThroatCream"),FVector(33,0,47),FVector(.12f,.15f,.13f),FRotator::ZeroRotator,Cream);
    AddPart(KluskaRoot,Sphere,TEXT("KluskaShoulderLeft"),FVector(18,-18,42),FVector(.21f,.135f,.23f),FRotator::ZeroRotator,ShadowCoat);
    AddPart(KluskaRoot,Sphere,TEXT("KluskaShoulderRight"),FVector(18,18,42),FVector(.21f,.135f,.23f),FRotator::ZeroRotator,ShadowCoat);
    AddPart(KluskaRoot,Sphere,TEXT("KluskaTanPatchLeft"),FVector(-28,-26,45),FVector(.12f,.028f,.13f),FRotator(0,0,-12),Tan);
    AddPart(KluskaRoot,Sphere,TEXT("KluskaTanPatchRight"),FVector(-28,26,45),FVector(.12f,.028f,.13f),FRotator(0,0,12),Tan);

    KluskaHeadRoot=AddGroup(KluskaRoot,TEXT("KluskaHeadRoot"),FVector(35,0,66));
    KluskaHeadPart=AddPart(KluskaHeadRoot,Sphere,TEXT("KluskaHead"),FVector::ZeroVector,FVector(.232f,.245f,.225f),FRotator::ZeroRotator,Coat,true);
    AddPart(KluskaHeadRoot,Sphere,TEXT("KluskaMuzzleBridge"),FVector(14,0,-6),FVector(.16f,.19f,.12f),FRotator::ZeroRotator,Honey,true);
    AddPart(KluskaHeadRoot,Sphere,TEXT("KluskaMuzzleLeft"),FVector(20,-8,-12),FVector(.105f,.105f,.082f),FRotator::ZeroRotator,Tan);
    AddPart(KluskaHeadRoot,Sphere,TEXT("KluskaMuzzleRight"),FVector(20,8,-12),FVector(.105f,.105f,.082f),FRotator::ZeroRotator,Tan);
    AddPart(KluskaHeadRoot,Sphere,TEXT("KluskaMouthShadow"),FVector(22,0,-19),FVector(.105f,.145f,.036f),FRotator::ZeroRotator,Mouth);
    AddPart(KluskaHeadRoot,Sphere,TEXT("KluskaNose"),FVector(29,0,-8),FVector(.061f,.087f,.055f),FRotator::ZeroRotator,Eye);
    AddPart(KluskaHeadRoot,Sphere,TEXT("KluskaNoseGlint"),FVector(31,-3,-5),FVector(.014f,.019f,.012f),FRotator::ZeroRotator,Glint);
    AddPart(KluskaHeadRoot,Sphere,TEXT("KluskaNostrilL"),FVector(31,-5,-9),FVector(.012f,.012f,.009f),FRotator::ZeroRotator,Mouth);
    AddPart(KluskaHeadRoot,Sphere,TEXT("KluskaNostrilR"),FVector(31,5,-9),FVector(.012f,.012f,.009f),FRotator::ZeroRotator,Mouth);

    KluskaJawRoot=AddGroup(KluskaHeadRoot,TEXT("KluskaJawRoot"),FVector(13,0,-13));
    AddPart(KluskaJawRoot,Sphere,TEXT("KluskaLowerJaw"),FVector(5,0,-4),FVector(.115f,.155f,.052f),FRotator::ZeroRotator,Tan,true);
    for(int32 Side=0;Side<2;++Side){
        const float S=Side?1.f:-1.f;
        auto* Ear=AddPart(KluskaHeadRoot,Sphere,Side?TEXT("KluskaEarR"):TEXT("KluskaEarL"),
            FVector(-5,S*20,2),FVector(.12f,.083f,.195f),FRotator(0,0,S*15),ShadowCoat,true);
        KluskaEars.Add(Ear);
        AddPart(KluskaHeadRoot,Sphere,Side?TEXT("KluskaEarInnerR"):TEXT("KluskaEarInnerL"),
            FVector(-2,S*23,2),FVector(.07f,.025f,.13f),FRotator(0,0,S*12),Tan);
        auto* EyeWhite=AddPart(KluskaHeadRoot,Sphere,Side?TEXT("KluskaEyeR"):TEXT("KluskaEyeL"),
            FVector(8,S*18,8),FVector(.035f,.028f,.039f),FRotator::ZeroRotator,Cream);
        KluskaEyes.Add(EyeWhite);
        AddPart(KluskaHeadRoot,Sphere,Side?TEXT("KluskaPupilR"):TEXT("KluskaPupilL"),
            FVector(10,S*20,8),FVector(.021f,.018f,.026f),FRotator::ZeroRotator,Eye);
        AddPart(KluskaHeadRoot,Sphere,Side?TEXT("KluskaEyeGlintR"):TEXT("KluskaEyeGlintL"),
            FVector(11,S*21,17),FVector(.009f,.009f,.009f),FRotator::ZeroRotator,Glint);
        AddPart(KluskaHeadRoot,Sphere,Side?TEXT("KluskaBrowR"):TEXT("KluskaBrowL"),
            FVector(3,S*18,22),FVector(.069f,.038f,.025f),FRotator(0,0,-S*8),Honey);
        AddPart(KluskaHeadRoot,Sphere,Side?TEXT("KluskaCheekR"):TEXT("KluskaCheekL"),
            FVector(11,S*19,-15),FVector(.075f,.052f,.055f),FRotator::ZeroRotator,Tan);
        AddPart(KluskaHeadRoot,Cylinder,Side?TEXT("KluskaWhiskerR1"):TEXT("KluskaWhiskerL1"),
            FVector(20,S*17,-14),FVector(.008f,.008f,.075f),FRotator(0,0,S*72),Cream);
        AddPart(KluskaHeadRoot,Cylinder,Side?TEXT("KluskaWhiskerR2"):TEXT("KluskaWhiskerL2"),
            FVector(19,S*18,-19),FVector(.007f,.007f,.065f),FRotator(0,0,S*55),Cream);
        AddPart(KluskaJawRoot,Cone,Side?TEXT("KluskaFangR"):TEXT("KluskaFangL"),
            FVector(17,S*8,-1),FVector(.022f,.022f,.055f),FRotator(180,0,0),Cream);
    }

    // Four two-joint legs with rounded joints, paw pads and individual claws.
    const float HipX[4]={19,19,-25,-25};
    const float HipY[4]={-18,18,-18,18};
    for(int32 I=0;I<4;++I){
        auto* Hip=AddGroup(KluskaRoot,*FString::Printf(TEXT("KluskaLegRoot%d"),I),FVector(HipX[I],HipY[I],27));
        KluskaLegRoots.Add(Hip);
        AddPart(Hip,Cylinder,*FString::Printf(TEXT("KluskaUpperLeg%d"),I),FVector(0,0,-9),
            FVector(.079f,.079f,.19f),FRotator::ZeroRotator,Coat,true);
        AddPart(Hip,Sphere,*FString::Printf(TEXT("KluskaElbow%d"),I),FVector(0,0,-17),
            FVector(.076f,.075f,.075f),FRotator::ZeroRotator,ShadowCoat);
        auto* Knee=AddGroup(Hip,*FString::Printf(TEXT("KluskaKnee%d"),I),FVector(0,0,-18));
        KluskaKneeRoots.Add(Knee);
        AddPart(Knee,Cylinder,*FString::Printf(TEXT("KluskaLowerLeg%d"),I),FVector(0,0,-8),
            FVector(.062f,.062f,.17f),FRotator::ZeroRotator,Tan,true);
        AddPart(Knee,Sphere,*FString::Printf(TEXT("KluskaPaw%d"),I),FVector(6,0,-15),
            FVector(.105f,.079f,.06f),FRotator::ZeroRotator,Honey,true);
        for(int32 Toe=0;Toe<3;++Toe){
            const float Y=(Toe-1)*6.5f;
            AddPart(Knee,Sphere,*FString::Printf(TEXT("KluskaToe%d_%d"),I,Toe),FVector(11,Y,-16),
                FVector(.043f,.027f,.035f),FRotator::ZeroRotator,Tan);
            AddPart(Knee,Cone,*FString::Printf(TEXT("KluskaClaw%d_%d"),I,Toe),FVector(14,Y,-17),
                FVector(.018f,.018f,.035f),FRotator(0,90,0),Claw);
        }
    }

    KluskaTailRoot=AddGroup(KluskaRoot,TEXT("KluskaTailRoot"),FVector(-43,0,50));
    AddPart(KluskaTailRoot,Cone,TEXT("KluskaTailBase"),FVector(-5,0,3),
        FVector(.085f,.078f,.20f),FRotator(-62,0,0),ShadowCoat,true);
    KluskaTailTip=AddGroup(KluskaTailRoot,TEXT("KluskaTailTip"),FVector(-15,0,8));
    AddPart(KluskaTailTip,Cone,TEXT("KluskaTailEnd"),FVector(-3,0,2),
        FVector(.05f,.05f,.14f),FRotator(-32,0,0),Coat);

    // Fitted collar, brass buckle and a tag pivot that swings as she runs.
    AddPart(KluskaRoot,Cylinder,TEXT("KluskaCollar"),FVector(25,0,49),
        FVector(.145f,.225f,.047f),FRotator(0,90,0),Collar,true);
    if(Cube)AddPart(KluskaRoot,Cube,TEXT("KluskaBuckle"),FVector(37,-1,42),
        FVector(.045f,.055f,.055f),FRotator(0,0,0),Brass);
    KluskaTagRoot=AddGroup(KluskaRoot,TEXT("KluskaTagRoot"),FVector(34,-3,36));
    AddPart(KluskaTagRoot,Sphere,TEXT("KluskaTag"),FVector(0,0,-3),
        FVector(.055f,.045f,.071f),FRotator(0,0,35),Brass);
    AddPart(KluskaTagRoot,Sphere,TEXT("KluskaTagCore"),FVector(1,-1,-3),
        FVector(.023f,.026f,.031f),FRotator::ZeroRotator,Glint);
    AddPart(KluskaRoot,Sphere,TEXT("KluskaChestFurLeft"),FVector(29,-12,28),
        FVector(.09f,.055f,.10f),FRotator(0,0,-22),Honey);
    AddPart(KluskaRoot,Sphere,TEXT("KluskaChestFurRight"),FVector(29,12,28),
        FVector(.09f,.055f,.10f),FRotator(0,0,22),Honey);

    KluskaRoot->SetWorldScale3D(FVector(.88f));
    KluskaRoot->SetWorldLocationAndRotation(FVector(175,-110,1),FRotator::ZeroRotator);
    UE_LOG(LogTemp,Display,TEXT("EMBER KLUSKA RIG READY parts=%d legs=%d ears=%d eyes=%d"),
        KluskaParts.Num(),KluskaLegRoots.Num(),KluskaEars.Num(),KluskaEyes.Num());
}

void AEmberRunner::TickKluskaRig(float Dt,float Age,float Speed,bool bAttacking,const FVector& LookDirection)
{
    if(!KluskaRoot)return;
    KluskaAttackLeft=FMath::Max(0.f,KluskaAttackLeft-Dt);
    const float Move=FMath::Clamp(Speed/1250.f,0.f,1.f);
    const float Gait=FMath::Max(Move,bAttacking?.72f:0.f);
    KluskaStride+=Dt*FMath::Lerp(2.6f,17.5f,Gait);
    const float Phase=KluskaStride;
    const float Breath=FMath::Sin(Age*2.35f);
    const float Bob=Gait*1.9f*FMath::Abs(FMath::Sin(Phase*2.f))+(1.f-Gait)*.7f*Breath;
    const float Attack=FMath::Clamp(KluskaAttackLeft/.38f,0.f,1.f);
    if(KluskaBodyPart){
        KluskaBodyPart->SetRelativeLocation(FVector(-5,0,42.f+Bob));
        KluskaBodyPart->SetRelativeRotation(FRotator(-2.f*Gait-4.f*Attack,0,2.4f*FMath::Sin(Phase)*Gait));
    }
    if(KluskaHeadRoot){
        const FVector Look=LookDirection.GetSafeNormal2D();
        const float Yaw=Look.IsNearlyZero()?0.f:FMath::Clamp(
            FMath::FindDeltaAngleDegrees(KluskaRoot->GetComponentRotation().Yaw,Look.Rotation().Yaw),-27.f,27.f);
        KluskaHeadRoot->SetRelativeLocation(FVector(35.f+12.f*Attack,0,66.f+Bob*.8f+5.f*Attack));
        KluskaHeadRoot->SetRelativeRotation(FRotator(-5.f*Gait-27.f*Attack+2.5f*Breath,Yaw,
            4.f*FMath::Sin(Phase)*Gait));
    }
    if(KluskaJawRoot)KluskaJawRoot->SetRelativeRotation(FRotator(29.f*Attack,0,0));
    const float Offsets[4]={0.f,PI,PI,0.f};
    for(int32 I=0;I<KluskaLegRoots.Num()&&I<4;++I){
        const float Swing=FMath::Sin(Phase+Offsets[I])*(Gait>.05f?36.f*Gait:2.4f);
        if(KluskaLegRoots[I])KluskaLegRoots[I]->SetRelativeRotation(FRotator(Swing+(I<2?27.f*Attack:0.f),0,0));
        if(KluskaKneeRoots.IsValidIndex(I)&&KluskaKneeRoots[I]){
            const float Bend=FMath::Max(0.f,-Swing)*.78f+13.f*Attack*(I<2?1.f:.55f);
            KluskaKneeRoots[I]->SetRelativeRotation(FRotator(Bend,0,0));
        }
    }
    for(int32 I=0;I<KluskaEars.Num();++I){
        const float Side=I?1.f:-1.f;
        if(KluskaEars[I])KluskaEars[I]->SetRelativeRotation(FRotator(
            9.f*FMath::Sin(Phase*2.f+I)*Gait+5.f*Breath,
            0,Side*(15.f+9.f*FMath::Sin(Age*5.2f+I)+7.f*Attack)));
    }
    if(KluskaTailRoot)KluskaTailRoot->SetRelativeRotation(FRotator(
        -18.f+8.f*FMath::Sin(Age*3.1f),0,34.f*FMath::Sin(Age*(Gait>.1f?10.5f:7.5f))));
    if(KluskaTailTip)KluskaTailTip->SetRelativeRotation(FRotator(
        12.f*FMath::Sin(Age*11.f),0,13.f*FMath::Sin(Age*9.f+1.f)));
    if(KluskaTagRoot)KluskaTagRoot->SetRelativeRotation(FRotator(
        7.f*FMath::Sin(Age*8.f)*Gait,0,8.f*FMath::Sin(Age*7.f+1.f)));

    if(KluskaBlinkLeft>0.f)KluskaBlinkLeft=FMath::Max(0.f,KluskaBlinkLeft-Dt);
    else{
        KluskaBlinkClock+=Dt;
        if(KluskaBlinkClock>=KluskaNextBlink){
            KluskaBlinkClock=0.f;
            KluskaBlinkNext=0.f;
        }
    }
    if(KluskaBlinkNext>0.f){
        KluskaBlinkLeft=.14f;
        KluskaBlinkNext=0.f;
        KluskaNextBlink=FMath::FRandRange(2.6f,5.1f);
    }
    const float Blink=KluskaBlinkLeft>0.f?
        FMath::Sin(PI*(1.f-KluskaBlinkLeft/.14f)):0.f;
    for(UStaticMeshComponent* EyePart:KluskaEyes){
        if(EyePart)EyePart->SetRelativeScale3D(FVector(.035f,.028f,.039f*(1.f-.92f*Blink)));
    }
}
