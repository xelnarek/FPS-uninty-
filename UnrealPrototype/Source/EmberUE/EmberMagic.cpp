#include "EmberArena.h"
#include "Camera/CameraComponent.h"
#include "Components/InstancedStaticMeshComponent.h"
#include "Components/PointLightComponent.h"
#include "Components/StaticMeshComponent.h"
#include "Engine/StaticMesh.h"
#include "Engine/World.h"
#include "Engine/EngineTypes.h"
#include "EngineUtils.h"
#include "GameFramework/CharacterMovementComponent.h"
#include "Materials/MaterialInstanceDynamic.h"

namespace
{
UStaticMesh* EmberPrimitive(const TCHAR* Name)
{
    const FString Path=FString::Printf(TEXT("/Engine/BasicShapes/%s.%s"),Name,Name);
    return LoadObject<UStaticMesh>(nullptr,*Path);
}
FTransform HiddenInstance()
{
    return FTransform(FQuat::Identity,FVector::ZeroVector,FVector::ZeroVector);
}
}

void AEmberRunner::SetupMagic()
{
    auto* Sphere=EmberPrimitive(TEXT("Sphere"));
    auto* Cone=EmberPrimitive(TEXT("Cone"));
    auto* Cylinder=EmberPrimitive(TEXT("Cylinder"));
    auto* Radiance=LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/Ember/Materials/M_EmberRadiance.M_EmberRadiance"));
    auto* Surface=LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/Ember/Materials/M_EmberSurface.M_EmberSurface"));
    if(!Sphere){
        UE_LOG(LogTemp,Error,TEXT("EMBER MAGIC FX DISABLED: engine sphere primitive missing"));
        return;
    }
    if(!Radiance)
        UE_LOG(LogTemp,Warning,TEXT("EMBER MAGIC FX: radiance material missing; using default surface fallback"));
    if(!Cone)Cone=Sphere;
    if(!Cylinder)Cylinder=Sphere;

    const TCHAR* ProjectileNames[]={TEXT("SM_OrbBolt"),TEXT("SM_LanceBolt"),TEXT("SM_StarBolt")};
    const FLinearColor Tints[]={FLinearColor(7.f,1.35f,.12f),FLinearColor(.18f,3.5f,8.f),FLinearColor(5.2f,.55f,8.f)};
    const TCHAR* SparkNames[]={TEXT("OrbImpactSparks"),TEXT("LanceImpactSparks"),TEXT("StarImpactSparks")};
    const TCHAR* FlashNames[]={TEXT("OrbImpactFlash"),TEXT("LanceImpactFlash"),TEXT("StarImpactFlash")};
    const TCHAR* FlashMeshes[]={TEXT("Sphere"),TEXT("Cylinder"),TEXT("Cone")};

    Flames.Reset();
    ProjectileVisuals.Reset();
    SparkSystems.Reset();
    ImpactFlashes.Reset();
    bool bProjectileAssets=true;
    ProjectileVisuals.Reserve(3);
    for(int32 Slot=0;Slot<3;++Slot){
        const FString Path=FString::Printf(TEXT("/Game/Ember/Meshes/%s.%s"),ProjectileNames[Slot],ProjectileNames[Slot]);
        auto* Projectile=LoadObject<UStaticMesh>(nullptr,*Path);
        bProjectileAssets&=Projectile!=nullptr;
        ProjectileVisuals.Add(Projectile?Projectile:Sphere);

        auto* Ink=Radiance?UMaterialInstanceDynamic::Create(Radiance,this,FName(*FString::Printf(TEXT("EmberWeaponGlow%d"),Slot))):nullptr;
        if(Ink)Ink->SetVectorParameterValue(TEXT("Color"),Tints[Slot]);
        Flames.Add(Ink);

        auto* Sparks=NewObject<UInstancedStaticMeshComponent>(this,FName(SparkNames[Slot]));
        AddInstanceComponent(Sparks);
        Sparks->SetupAttachment(GetRootComponent());
        Sparks->SetAbsolute(true,true,true);
        Sparks->SetMobility(EComponentMobility::Movable);
        Sparks->SetStaticMesh(Slot==1?Cylinder:Cone);
        Sparks->SetCollisionEnabled(ECollisionEnabled::NoCollision);
        Sparks->SetGenerateOverlapEvents(false);
        Sparks->SetCanEverAffectNavigation(false);
        Sparks->SetCastShadow(false);
        if(Ink)Sparks->SetMaterial(0,Ink);
        Sparks->RegisterComponent();
        for(int32 I=0;I<SparkCount;++I)Sparks->AddInstance(HiddenInstance(),true);
        SparkSystems.Add(Sparks);

        auto* Flash=NewObject<UStaticMeshComponent>(this,FName(FlashNames[Slot]));
        AddInstanceComponent(Flash);
        Flash->SetupAttachment(GetRootComponent());
        Flash->SetAbsolute(true,true,true);
        Flash->SetMobility(EComponentMobility::Movable);
        UStaticMesh* FlashMesh=EmberPrimitive(FlashMeshes[Slot]);
        Flash->SetStaticMesh(FlashMesh?FlashMesh:Sphere);
        Flash->SetCollisionEnabled(ECollisionEnabled::NoCollision);
        Flash->SetCanEverAffectNavigation(false);
        Flash->SetCastShadow(false);
        if(Ink)Flash->SetMaterial(0,Ink);
        Flash->SetVisibility(false);
        Flash->RegisterComponent();
        ImpactFlashes.Add(Flash);
    }

    auto MakePool=[this,Sphere](const TCHAR* Name,UMaterialInterface* Material,int32 Count)->UInstancedStaticMeshComponent*{
        auto* Pool=NewObject<UInstancedStaticMeshComponent>(this,FName(Name));
        AddInstanceComponent(Pool);
        Pool->SetupAttachment(GetRootComponent());
        Pool->SetAbsolute(true,true,true);
        Pool->SetMobility(EComponentMobility::Movable);
        Pool->SetStaticMesh(Sphere);
        Pool->SetCollisionEnabled(ECollisionEnabled::NoCollision);
        Pool->SetGenerateOverlapEvents(false);
        Pool->SetCanEverAffectNavigation(false);
        Pool->SetCastShadow(false);
        if(Material)Pool->SetMaterial(0,Material);
        Pool->RegisterComponent();
        for(int32 I=0;I<Count;++I)Pool->AddInstance(HiddenInstance(),true);
        return Pool;
    };

    UMaterialInterface* BloodSource=Surface?Surface:Radiance;
    auto* BloodSurface=BloodSource?UMaterialInstanceDynamic::Create(BloodSource,this,TEXT("EmberBloodSurface")):nullptr;
    if(BloodSurface){
        BloodSurface->SetVectorParameterValue(TEXT("Color"),FLinearColor(.19f,.004f,.012f,1.f));
        BloodSurface->SetScalarParameterValue(TEXT("Roughness"),.94f);
    }
    BloodInk=BloodSurface;
    BloodDrops=MakePool(TEXT("EmberBloodDrops"),BloodSurface,BloodParticleCount);
    BloodStains=MakePool(TEXT("EmberBloodStains"),BloodSurface,BloodStainCount);

    auto* CorePart=NewObject<UStaticMeshComponent>(this,TEXT("EmberRelicCore"));
    AddInstanceComponent(CorePart);
    CorePart->SetupAttachment(Relic.Get());
    CorePart->SetMobility(EComponentMobility::Movable);
    CorePart->SetCollisionEnabled(ECollisionEnabled::NoCollision);
    CorePart->SetCastShadow(false);
    CorePart->SetStaticMesh(Sphere);
    if(Flames[0])CorePart->SetMaterial(0,Flames[0].Get());
    CorePart->SetRelativeScale3D(FVector(.65f));
    CorePart->RegisterComponent();
    Core=CorePart;

    for(int32 I=0;I<BoltCount;++I){
        auto* Part=NewObject<UStaticMeshComponent>(this,*FString::Printf(TEXT("EmberBoltVisual%d"),I));
        AddInstanceComponent(Part);
        Part->SetupAttachment(GetRootComponent());
        Part->SetAbsolute(true,true,true);
        Part->SetMobility(EComponentMobility::Movable);
        Part->SetCollisionEnabled(ECollisionEnabled::NoCollision);
        Part->SetCanEverAffectNavigation(false);
        Part->SetCastShadow(false);
        Part->SetStaticMesh(Sphere);
        Part->SetVisibility(false);
        Part->RegisterComponent();
        BoltMeshes.Add(Part);
    }
    UE_LOG(LogTemp,Display,TEXT("EMBER MAGIC %s projectileAssets=%s sparkPools=%d blood=%s"),
        BloodDrops&&BloodStains&&SparkSystems.Num()==3&&ImpactFlashes.Num()==3?TEXT("READY"):TEXT("PARTIAL"),
        bProjectileAssets?TEXT("READY"):TEXT("FALLBACK"),
        SparkSystems.Num(),BloodDrops&&BloodStains?TEXT("READY"):TEXT("UNAVAILABLE"));
}

void AEmberRunner::Burst(const FVector& Point,const FVector& Normal,int32 Count,float Speed,EmberRun::Focus Kind)
{
    const int32 Slot=FMath::Clamp(int32(Kind),0,2);
    if(!SparkSystems.IsValidIndex(Slot)||!SparkSystems[Slot])return;
    const FVector Axis=Normal.IsNearlyZero()?FVector::UpVector:Normal.GetSafeNormal();
    const float ConeAngle=Slot==0?1.08f:Slot==1?.30f:1.38f;
    for(int32 I=0;I<Count;++I){
        auto& Particle=Particles[Slot][SparkIndex[Slot]];
        SparkIndex[Slot]=(SparkIndex[Slot]+1)%SparkCount;
        Particle.Start=Point+FMath::VRand()*FMath::FRandRange(0.f,2.4f);
        FVector Direction=FMath::VRandCone(Axis,ConeAngle);
        if(Slot==1)Direction=(Axis*.88f+Direction*.12f).GetSafeNormal();
        if(Slot==2)Direction=(Direction+FMath::VRand()*.13f).GetSafeNormal();
        Particle.Age=0.f;
        Particle.Duration=FMath::FRandRange(Slot==1?.10f:.15f,Slot==0?.34f:.42f);
        Particle.Size=FMath::FRandRange(.72f,1.28f);
        Particle.Velocity=Direction*FMath::FRandRange(Speed*.34f,Speed);
    }
}

void AEmberRunner::SpawnImpactFX(const FVector& Point,const FVector& Direction,EmberRun::Focus Kind)
{
    const int32 Slot=FMath::Clamp(int32(Kind),0,2);
    const FVector Axis=Direction.IsNearlyZero()?FVector::UpVector:Direction.GetSafeNormal();
    const FRotator Facing=FRotationMatrix::MakeFromZ(Axis).Rotator();
    if(ImpactFlashes.IsValidIndex(Slot)&&ImpactFlashes[Slot]){
        auto* Flash=ImpactFlashes[Slot].Get();
        Flash->SetWorldLocationAndRotation(Point+Axis*2.f,Facing);
        Flash->SetWorldScale3D(FVector(.025f));
        Flash->SetVisibility(true);
        const EmberRun::ImpactProfile Profile=EmberRun::CombatFeedback(Kind);
        ImpactFlashDuration[Slot]=Profile.FlashDuration;
        ImpactFlashLeft[Slot]=ImpactFlashDuration[Slot];
    }
    const EmberRun::ImpactProfile Profile=EmberRun::CombatFeedback(Kind);
    Burst(Point+Axis*1.5f,Axis,Profile.Sparks,Profile.Speed,Kind);
}

void AEmberRunner::SpawnBloodBurst(const FVector& Point,const FVector& Direction,EmberRun::Focus Kind,bool bHeavy)
{
    if(!BloodDrops)return;
    const int32 Slot=FMath::Clamp(int32(Kind),0,2);
    const FVector Axis=Direction.IsNearlyZero()?FVector::UpVector:Direction.GetSafeNormal();
    const EmberRun::ImpactProfile Profile=EmberRun::CombatFeedback(Kind);
    const int32 Count=FMath::Clamp(FMath::RoundToInt(Profile.Blood*(bHeavy?1.4f:1.f)),1,36);
    int32 StainsRemaining=Profile.Stains;
    const float Spread=Slot==1?.58f:Slot==0?1.0f:1.22f;
    for(int32 I=0;I<Count;++I){
        const int32 Index=BloodIndex;
        BloodIndex=(BloodIndex+1)%BloodParticleCount;
        auto& Particle=BloodParticles[Index];
        Particle.Position=Point+FMath::VRand()*FMath::FRandRange(0.f,3.5f);
        FVector Velocity=FMath::VRandCone(Axis,Spread);
        Velocity=(Velocity+FVector::UpVector*FMath::FRandRange(.10f,.55f)).GetSafeNormal();
        Particle.Velocity=Velocity*FMath::FRandRange(bHeavy?240.f:155.f,bHeavy?510.f:390.f);
        Particle.Age=0.f;
        Particle.Duration=FMath::FRandRange(.34f,bHeavy?.98f:.78f);
        Particle.Size=FMath::FRandRange(.035f,bHeavy?.085f:.065f);
        Particle.bLeavesStain=StainsRemaining>0;
        if(Particle.bLeavesStain)--StainsRemaining;
        if(BloodDrops){
            const FTransform Spawn(FQuat::Identity,Particle.Position,FVector(Particle.Size));
            BloodDrops->UpdateInstanceTransform(Index,Spawn,true,false,true);
        }
    }
}

void AEmberRunner::TickBlood(float Dt)
{
    if(!BloodDrops||!BloodStains||!GetWorld())return;
    FCollisionQueryParams Params(SCENE_QUERY_STAT(EmberBlood),false,this);
    bool bDropsDirty=false,bStainsDirty=false;
    for(int32 I=0;I<BloodParticleCount;++I){
        auto& Particle=BloodParticles[I];
        if(Particle.Duration<=0.f)continue;
        const FVector Start=Particle.Position;
        const FVector End=Start+Particle.Velocity*Dt;
        FHitResult Hit;
        const bool bLanded=GetWorld()->SweepSingleByChannel(Hit,Start,End,FQuat::Identity,ECC_WorldStatic,
            FCollisionShape::MakeSphere(1.1f),Params);
        Particle.Age+=Dt;
        if(bLanded){
            Particle.Position=Hit.ImpactPoint;
            Particle.Duration=0.f;
            if(Hit.ImpactNormal.Z>.28f&&Particle.bLeavesStain){
                const int32 MarkIndex=BloodMarkIndex;
                BloodMarkIndex=(BloodMarkIndex+1)%BloodStainCount;
                auto& Mark=BloodMarks[MarkIndex];
                Mark.Position=Hit.ImpactPoint+Hit.ImpactNormal*.65f;
                Mark.Rotation=FQuat::FindBetweenNormals(FVector::UpVector,Hit.ImpactNormal.GetSafeNormal());
                Mark.Age=0.f;
                Mark.Duration=FMath::FRandRange(3.8f,5.8f);
                Mark.Size=FMath::Clamp(Particle.Size*FMath::FRandRange(1.25f,2.15f),.055f,.17f);
                const FVector Scale(Mark.Size,Mark.Size*.68f,.006f);
                BloodStains->UpdateInstanceTransform(MarkIndex,FTransform(Mark.Rotation,Mark.Position,Scale),true,false,true);
                bStainsDirty=true;
            }
        }else{
            Particle.Position=End;
            Particle.Velocity.Z-=940.f*Dt;
            if(Particle.Age>=Particle.Duration)Particle.Duration=0.f;
        }
        const float Life=Particle.Duration>0.f?1.f-FMath::Clamp(Particle.Age/Particle.Duration,0.f,1.f):0.f;
        const float Size=Particle.Size*FMath::Max(0.f,Life);
        BloodDrops->UpdateInstanceTransform(I,FTransform(FQuat::Identity,Particle.Position,FVector(Size)),true,false,true);
        bDropsDirty=true;
    }
    for(int32 I=0;I<BloodStainCount;++I){
        auto& Mark=BloodMarks[I];
        if(Mark.Duration<=0.f)continue;
        Mark.Age+=Dt;
        const float Life=1.f-FMath::Clamp(Mark.Age/Mark.Duration,0.f,1.f);
        if(Life<=0.f){
            Mark.Duration=0.f;
            BloodStains->UpdateInstanceTransform(I,HiddenInstance(),true,false,true);
        }else{
            const float Fade=Mark.Age>Mark.Duration-.52f?FMath::Clamp((Mark.Duration-Mark.Age)/.52f,0.f,1.f):1.f;
            const FVector Scale(Mark.Size*Fade,Mark.Size*.68f*Fade,.006f*Fade);
            BloodStains->UpdateInstanceTransform(I,FTransform(Mark.Rotation,Mark.Position,Scale),true,false,true);
        }
        bStainsDirty=true;
    }
    if(bDropsDirty)BloodDrops->MarkRenderStateDirty();
    if(bStainsDirty)BloodStains->MarkRenderStateDirty();
}

void AEmberRunner::ResetBloodFX()
{
    BloodIndex=0;
    BloodMarkIndex=0;
    for(int32 I=0;I<BloodParticleCount;++I){
        BloodParticles[I]=FEmberBloodParticle{};
        if(BloodDrops)BloodDrops->UpdateInstanceTransform(I,HiddenInstance(),true,false,true);
    }
    for(int32 I=0;I<BloodStainCount;++I){
        BloodMarks[I]=FEmberBloodStain{};
        if(BloodStains)BloodStains->UpdateInstanceTransform(I,HiddenInstance(),true,false,true);
    }
    if(BloodDrops)BloodDrops->MarkRenderStateDirty();
    if(BloodStains)BloodStains->MarkRenderStateDirty();
}

void AEmberRunner::TickSparks(float Dt)
{
    for(int32 Slot=0;Slot<3;++Slot){
        if(!SparkSystems.IsValidIndex(Slot)||!SparkSystems[Slot])continue;
        auto* System=SparkSystems[Slot].Get();
        bool bDirty=false;
        for(int32 I=0;I<SparkCount;++I){
            auto& Particle=Particles[Slot][I];
            if(Particle.Duration<=0.f)continue;
            Particle.Age+=Dt;
            if(Particle.Age>=Particle.Duration){
                Particle.Duration=0.f;
                System->UpdateInstanceTransform(I,HiddenInstance(),true,false,true);
                bDirty=true;
                continue;
            }
            const float Life=1.f-FMath::Clamp(Particle.Age/Particle.Duration,0.f,1.f);
            const FVector Position=Particle.Start+Particle.Velocity*Particle.Age-FVector(0,0,470.f*Particle.Age*Particle.Age);
            const FQuat Rotation=FQuat::FindBetweenNormals(FVector::UpVector,Particle.Velocity.GetSafeNormal());
            const float Size=.035f*Particle.Size*Life;
            const FVector Scale(Slot==1?Size*.55f:Size,Slot==1?Size*.55f:Size,Size*(Slot==2?5.8f:3.6f));
            System->UpdateInstanceTransform(I,FTransform(Rotation,Position,Scale),true,false,true);
            bDirty=true;
        }
        if(bDirty)System->MarkRenderStateDirty();
    }
    for(int32 Slot=0;Slot<3;++Slot){
        if(!ImpactFlashes.IsValidIndex(Slot)||!ImpactFlashes[Slot])continue;
        auto* Flash=ImpactFlashes[Slot].Get();
        if(ImpactFlashLeft[Slot]<=0.f)continue;
        ImpactFlashLeft[Slot]=FMath::Max(0.f,ImpactFlashLeft[Slot]-Dt);
        if(ImpactFlashLeft[Slot]<=0.f){Flash->SetVisibility(false);continue;}
        const float Life=FMath::Clamp(ImpactFlashLeft[Slot]/FMath::Max(.001f,ImpactFlashDuration[Slot]),0.f,1.f);
        const float Expand=1.f+(1.f-Life)*2.2f;
        const float Fade=.18f+.82f*Life;
        const EmberRun::ImpactProfile Profile=EmberRun::CombatFeedback(EmberRun::Focus(Slot));
        FVector Scale;
        if(Slot==0)Scale=FVector(.32f,.32f,.32f)*Profile.FlashScale*Expand*Fade;
        else if(Slot==1)Scale=FVector(.15f,.15f,.54f)*Profile.FlashScale*Expand*Fade;
        else Scale=FVector(.22f,.22f,.72f)*Profile.FlashScale*Expand*Fade;
        Flash->SetWorldScale3D(Scale);
    }
}

void AEmberRunner::BuildRoleWeapons()
{
    auto* Cube=EmberPrimitive(TEXT("Cube"));
    auto* Cylinder=EmberPrimitive(TEXT("Cylinder"));
    auto* Sphere=EmberPrimitive(TEXT("Sphere"));
    auto* Cone=EmberPrimitive(TEXT("Cone"));
    auto* Surface=LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/Ember/Materials/M_EmberSurface.M_EmberSurface"));
    auto* Radiance=LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/Ember/Materials/M_EmberRadiance.M_EmberRadiance"));
    if(!Cube||!Cylinder||!Sphere||!Cone)return;

    WeaponViewRoot=NewObject<USceneComponent>(this,TEXT("WeaponViewRoot"));
    AddInstanceComponent(WeaponViewRoot);
    WeaponViewRoot->SetupAttachment(Eyes);
    WeaponViewRoot->SetRelativeLocation(FVector(58,27,-27));
    WeaponViewRoot->SetRelativeRotation(FRotator(-7,0,4));
    WeaponViewRoot->RegisterComponent();

    auto Add=[this,Surface,Radiance](TArray<TObjectPtr<UStaticMeshComponent>>& Parts,
        UStaticMesh* Mesh,const TCHAR* Name,const FVector& Location,const FVector& Scale,
        const FRotator& Rotation,const FLinearColor& Tint,bool bGlow=false){
        if(!Mesh)return;
        auto* Part=NewObject<UStaticMeshComponent>(this,FName(Name));
        AddInstanceComponent(Part);
        Part->SetupAttachment(WeaponViewRoot);
        Part->SetMobility(EComponentMobility::Movable);
        Part->SetStaticMesh(Mesh);
        Part->SetCollisionEnabled(ECollisionEnabled::NoCollision);
        Part->SetGenerateOverlapEvents(false);
        Part->SetCanEverAffectNavigation(false);
        Part->SetCastShadow(false);
        Part->SetRelativeLocation(Location);
        Part->SetRelativeRotation(Rotation);
        Part->SetRelativeScale3D(Scale);
        UMaterialInterface* Source=bGlow?(Radiance?Radiance:Surface):(Surface?Surface:Radiance);
        if(Source){
            auto* Ink=UMaterialInstanceDynamic::Create(Source,this);
            if(Ink){
                Ink->SetVectorParameterValue(TEXT("Color"),Tint);
                Ink->SetScalarParameterValue(TEXT("Roughness"),bGlow?.28f:.48f);
                Part->SetMaterial(0,Ink);
            }
        }
        Part->RegisterComponent();
        Part->SetVisibility(false);
        Parts.Add(Part);
    };

    // WARDEN — a wide, counterweighted bell maul. The head has real volume,
    // a central furnace stone and asymmetric forged spikes; not a thin wand.
    const FLinearColor Iron(.055f,.042f,.035f),Bronze(.72f,.31f,.09f),Ember(5.5f,.72f,.10f);
    Add(WardenWeaponParts,Cylinder,TEXT("WardenMaulHandle"),FVector(0,0,-5),FVector(.105f,.105f,.53f),FRotator::ZeroRotator,Iron);
    Add(WardenWeaponParts,Sphere,TEXT("WardenMaulPommel"),FVector(-1,0,-34),FVector(.16f,.16f,.14f),FRotator::ZeroRotator,Bronze);
    Add(WardenWeaponParts,Cube,TEXT("WardenMaulHead"),FVector(7,0,23),FVector(.36f,.68f,.27f),FRotator(0,0,-4),Iron);
    Add(WardenWeaponParts,Cube,TEXT("WardenMaulFaceFront"),FVector(23,0,23),FVector(.10f,.58f,.22f),FRotator::ZeroRotator,Bronze);
    Add(WardenWeaponParts,Cube,TEXT("WardenMaulFaceRear"),FVector(-9,0,23),FVector(.10f,.58f,.22f),FRotator::ZeroRotator,Bronze);
    Add(WardenWeaponParts,Cube,TEXT("WardenMaulShoulder"),FVector(4,0,3),FVector(.25f,.31f,.18f),FRotator::ZeroRotator,Bronze);
    Add(WardenWeaponParts,Cylinder,TEXT("WardenMaulGripBandA"),FVector(0,0,-22),FVector(.13f,.13f,.045f),FRotator::ZeroRotator,Bronze);
    Add(WardenWeaponParts,Cylinder,TEXT("WardenMaulGripBandB"),FVector(0,0,8),FVector(.15f,.15f,.045f),FRotator::ZeroRotator,Bronze);
    Add(WardenWeaponParts,Sphere,TEXT("WardenMaulHeart"),FVector(25,0,23),FVector(.17f,.17f,.17f),FRotator::ZeroRotator,Ember,true);
    for(int32 Side=-1;Side<=1;Side+=2){
        Add(WardenWeaponParts,Cone,Side<0?TEXT("WardenSpikeL"):TEXT("WardenSpikeR"),
            FVector(5,Side*34,23),FVector(.14f,.14f,.24f),FRotator(0,0,Side*90),Bronze);
        Add(WardenWeaponParts,Sphere,Side<0?TEXT("WardenRivetL"):TEXT("WardenRivetR"),
            FVector(24,Side*22,23),FVector(.055f,.055f,.055f),FRotator::ZeroRotator,Ember,true);
    }

    // SEER — a long ceremonial scepter with a caged, floating prism heart.
    const FLinearColor Silver(.11f,.19f,.23f),Aqua(.10f,2.8f,4.8f),Ice(.45f,.86f,1.f);
    Add(SeerWeaponParts,Cylinder,TEXT("SeerScepterShaft"),FVector(0,0,0),FVector(.072f,.072f,.64f),FRotator::ZeroRotator,Silver);
    Add(SeerWeaponParts,Cylinder,TEXT("SeerScepterLowerFerrule"),FVector(0,0,-28),FVector(.13f,.13f,.065f),FRotator::ZeroRotator,Ice);
    Add(SeerWeaponParts,Cylinder,TEXT("SeerScepterUpperFerrule"),FVector(0,0,22),FVector(.17f,.17f,.065f),FRotator::ZeroRotator,Ice);
    Add(SeerWeaponParts,Cylinder,TEXT("SeerScepterCageRing"),FVector(3,0,36),FVector(.31f,.31f,.065f),FRotator::ZeroRotator,Silver);
    Add(SeerWeaponParts,Sphere,TEXT("SeerScepterCore"),FVector(5,0,40),FVector(.235f,.235f,.235f),FRotator::ZeroRotator,Aqua,true);
    Add(SeerWeaponParts,Cone,TEXT("SeerScepterCrown"),FVector(5,0,61),FVector(.15f,.15f,.25f),FRotator::ZeroRotator,Ice,true);
    Add(SeerWeaponParts,Cone,TEXT("SeerScepterLowerPrism"),FVector(5,0,17),FVector(.105f,.105f,.21f),FRotator(180,0,0),Aqua,true);
    for(int32 I=0;I<4;++I){
        const float A=I*PI*.5f;
        const FVector Orbit(5,26.f*FMath::Cos(A),40.f+26.f*FMath::Sin(A));
        Add(SeerWeaponParts,Sphere,*FString::Printf(TEXT("SeerOrbitShard%d"),I),Orbit,
            FVector(.065f,.065f,.12f),FRotator(0,0,A*180.f/PI),Ice,true);
        Add(SeerWeaponParts,Cone,*FString::Printf(TEXT("SeerCageRib%d"),I),
            FVector(3,15.f*FMath::Cos(A),36.f+15.f*FMath::Sin(A)),
            FVector(.035f,.035f,.19f),FRotator(0,0,A*180.f/PI),Silver);
    }

    // REVENANT — a dark haft carrying a hooked, segmented reaper blade.
    // The overlapping blade plates give it a curved silhouette even on the
    // basic-shape fallback path; the imported Blender mesh can replace it later.
    const FLinearColor Bone(.19f,.15f,.18f),Blood(3.6f,.12f,1.65f),Edge(.70f,.68f,.76f);
    Add(RevenantWeaponParts,Cylinder,TEXT("RevenantScytheHaft"),FVector(0,0,-2),FVector(.075f,.075f,.66f),FRotator::ZeroRotator,Bone);
    Add(RevenantWeaponParts,Cylinder,TEXT("RevenantScytheGrip"),FVector(0,0,-25),FVector(.105f,.105f,.16f),FRotator::ZeroRotator,Edge);
    Add(RevenantWeaponParts,Cylinder,TEXT("RevenantScytheGuard"),FVector(2,0,21),FVector(.18f,.18f,.045f),FRotator::ZeroRotator,Edge);
    Add(RevenantWeaponParts,Sphere,TEXT("RevenantScytheBloodstone"),FVector(6,0,31),FVector(.14f,.14f,.14f),FRotator::ZeroRotator,Blood,true);
    Add(RevenantWeaponParts,Cube,TEXT("RevenantBladeBase"),FVector(6,-14,40),FVector(.11f,.18f,.30f),FRotator(0,0,38),Bone);
    Add(RevenantWeaponParts,Cube,TEXT("RevenantBladeMid"),FVector(7,2,52),FVector(.105f,.18f,.29f),FRotator(0,0,12),Bone);
    Add(RevenantWeaponParts,Cube,TEXT("RevenantBladeHook"),FVector(8,16,54),FVector(.10f,.16f,.25f),FRotator(0,0,-20),Edge);
    Add(RevenantWeaponParts,Cone,TEXT("RevenantBladeTip"),FVector(8,27,51),FVector(.11f,.11f,.20f),FRotator(0,0,-55),Edge);
    Add(RevenantWeaponParts,Cube,TEXT("RevenantBladeInnerEdge"),FVector(17,0,46),FVector(.04f,.04f,.31f),FRotator(0,0,8),Blood,true);
    UE_LOG(LogTemp,Display,TEXT("EMBER CLASS WEAPONS READY warden=%d seer=%d revenant=%d"),
        WardenWeaponParts.Num(),SeerWeaponParts.Num(),RevenantWeaponParts.Num());
}

void AEmberRunner::SetRoleWeaponVisibility(bool bInRun)
{
    const bool bJoanna=IsJoanna()&&Crossbow!=nullptr;
    const bool bHasWarden=WardenWeaponParts.Num()>0;
    const bool bHasSeer=SeerWeaponParts.Num()>0;
    const bool bHasRevenant=RevenantWeaponParts.Num()>0;
    const bool bCustom=(!bJoanna)&&(
        (Trial.Role==EmberRun::Calling::Warden&&bHasWarden)||
        (Trial.Role==EmberRun::Calling::Seer&&bHasSeer)||
        (Trial.Role==EmberRun::Calling::Revenant&&bHasRevenant));
    if(WeaponViewRoot)WeaponViewRoot->SetVisibility(bInRun&&bCustom,false);
    Relic->SetVisibility(bInRun&&!bCustom,true);
    for(UStaticMeshComponent* Part:WardenWeaponParts)if(Part)Part->SetVisibility(bInRun&&bCustom&&Trial.Role==EmberRun::Calling::Warden,false);
    for(UStaticMeshComponent* Part:SeerWeaponParts)if(Part)Part->SetVisibility(bInRun&&bCustom&&Trial.Role==EmberRun::Calling::Seer,false);
    for(UStaticMeshComponent* Part:RevenantWeaponParts)if(Part)Part->SetVisibility(bInRun&&bCustom&&Trial.Role==EmberRun::Calling::Revenant,false);
}

void AEmberRunner::Equip(EmberRun::Focus Next)
{
    const int32 Slot=int32(Next);
    if(!Weapons.IsValidIndex(Slot)||!Weapons[Slot])return;
    Form=Next;
    const bool Bow=IsJoanna()&&Crossbow!=nullptr;
    Relic->SetStaticMesh(Bow?Crossbow.Get():Weapons[Slot].Get());
    const bool ForgedBow=Bow&&Crossbow->GetName()==TEXT("SM_DarkCrossbowForge");
    Relic->SetRelativeScale3D(FVector(Bow?(ForgedBow?.22f:.52f):Slot==1?.17f:.12f));
    if(Core){
        Core->SetRelativeLocation(Bow?FVector(28,0,8):FVector::ZeroVector);
        Core->SetRelativeScale3D(FVector(Bow?.1f:.63f));
        if(Flames.IsValidIndex(Slot)&&Flames[Slot])Core->SetMaterial(0,Flames[Slot].Get());
    }
    const FLinearColor Colors[]={FLinearColor(1.f,.24f,.06f),FLinearColor(.05f,.52f,1.f),FLinearColor(.74f,.1f,1.f)};
    if(PulseGlow)PulseGlow->SetLightColor(Colors[Slot]);
    SetRoleWeaponVisibility(true);
}

void AEmberRunner::SwitchFocus()
{
    if(!CanRun())return;
    Equip(EmberRun::Focus((int32(Form)+1)%3));
    GetWorld()->GetAuthGameMode<AEmberArenaMode>()->Cue(TEXT("Select"),nullptr,.48f);
}

void AEmberRunner::RiftStep()
{
    if(!CanRun()||!Trial.StartStep())return;
    StepDirection=GetPendingMovementInputVector().GetSafeNormal2D();
    if(StepDirection.IsNearlyZero())StepDirection=GetLastMovementInputVector().GetSafeNormal2D();
    if(StepDirection.IsNearlyZero())StepDirection=GetActorForwardVector();
    auto* Move=GetCharacterMovement();
    Move->Velocity.X=Move->Velocity.Y=0;
    ConsumeMovementInputVector();
    GetWorld()->GetAuthGameMode<AEmberArenaMode>()->Cue(TEXT("Dash"));
}

void AEmberRunner::Reward(int32 Kind)
{
    if(!CanRun())return;
    ++Kills;
    Health=FMath::Min(Trial.MaxHP(),Health+Trial.Leech());
    if(Trial.Kill(Kind==2||Kind==3?2:1,FMath::RandRange(0,119))){
        auto* Mode=GetWorld()->GetAuthGameMode<AEmberArenaMode>();
        Mode->Cue(TEXT("Surge"));
        Mode->HandleMenu(EmberFlow::Command::LevelUp);
    }
}

bool AEmberRunner::HasBolt()const
{
    for(const auto& Bolt:Bolts)if(Bolt.Range>0||Bolt.Flash>0)return true;
    return false;
}

bool AEmberRunner::ShootForSmoke(){Pulse();return HasBolt();}

void AEmberRunner::Pulse()
{
    if(!CanRun())return;
    auto* Mode=GetWorld()->GetAuthGameMode<AEmberArenaMode>();
    if(Mode->Age<NextPulse)return;
    const auto Spec=EmberRun::Weapon(Form);
    int32 Available=0;
    for(const auto& B:Bolts)if(B.Range<=0&&B.Flash<=0)++Available;
    if(Available<Spec.Count)return;
    NextPulse=Mode->Age+Trial.Interval()*Spec.Delay;
    GlowUntil=Mode->Age+.11f;
    Kickback=EmberRun::Recoil(Form);
    if(auto* Controller=GetController();Controller&&!Mode->IsNativeSmoke()){
        const float PitchKick=FMath::Clamp(Kickback*.28f,.16f,.48f);
        const float YawKick=FMath::FRandRange(-.10f,.10f)*Kickback;
        CameraRecoilPitch=FMath::Min(2.2f,CameraRecoilPitch+PitchKick);
        CameraRecoilYaw=FMath::Clamp(CameraRecoilYaw+YawKick,-.65f,.65f);
        Controller->SetControlRotation(Controller->GetControlRotation()+FRotator(PitchKick,YawKick,0.f));
    }
    PulseGlow->SetIntensity(900.f*Kickback);
    const EmberRun::ImpactProfile Feedback=EmberRun::CombatFeedback(Form);
    Burst(Relic->GetComponentLocation(),Eyes->GetForwardVector(),FMath::Max(4,Feedback.Sparks/2),Feedback.Speed*.34f,Form);
    const TCHAR* Casts[]={TEXT("Cast"),TEXT("Pierce"),TEXT("Scatter")};
    Mode->Cue(FName(Casts[int32(Form)]),nullptr,.48f);
    const FRotator AimRotation=GetController()?GetController()->GetControlRotation():Eyes->GetComponentRotation();
    const FVector Aim=AimRotation.Vector();
    const FVector Up=FRotationMatrix(AimRotation).GetUnitAxis(EAxis::Z);
    if(Mode->IsNativeSmoke())UE_LOG(LogTemp,Display,TEXT("EMBER SMOKE CAST origin=%s aim=%s camera=%s"),*Eyes->GetComponentLocation().ToCompactString(),*Aim.ToCompactString(),*Eyes->GetForwardVector().ToCompactString());
    int32 Shot=0;
    for(int32 I=0;I<BoltMeshes.Num()&&Shot<Spec.Count;++I){
        auto& Bolt=Bolts[I];
        if(Bolt.Range>0||Bolt.Flash>0)continue;
        Bolt=FEmberBolt{};
        Bolt.Position=Eyes->GetComponentLocation();
        Bolt.Direction=Aim.RotateAngleAxis(EmberRun::Spread(Shot++,Spec.Count),Up);
        Bolt.Power=Trial.Power()*Spec.Damage;Bolt.Range=3700.f;Bolt.Form=Form;
        auto* Part=BoltMeshes[I].Get();
        const int32 ProjectileIndex=int32(Form);
        if(ProjectileVisuals.IsValidIndex(ProjectileIndex)&&ProjectileVisuals[ProjectileIndex])
            Part->SetStaticMesh(ProjectileVisuals[ProjectileIndex].Get());
        Part->SetWorldLocationAndRotation(Relic->GetComponentLocation(),Bolt.Direction.Rotation());
        Part->SetWorldScale3D(Form==EmberRun::Focus::Lance?FVector(.94f,.16f,.16f):
            Form==EmberRun::Focus::Orb?FVector(.62f,.24f,.24f):FVector(.62f,.20f,.20f));
        Part->SetVisibility(true);
    }
}

void AEmberRunner::TickBolts(float Dt)
{
    using EmberRun::Focus;
    for(int32 I=0;I<BoltMeshes.Num()&&CanRun();++I){
        auto& Bolt=Bolts[I];
        auto* Part=BoltMeshes[I].Get();
        const bool Orb=Bolt.Form==Focus::Orb,Lance=Bolt.Form==Focus::Lance;
        Bolt.Age+=Dt;
        if(Bolt.Flash>0){
            Bolt.Flash=FMath::Max(0.f,Bolt.Flash-Dt);
            const float Life=Bolt.Flash/.16f;
            const float Spread=FMath::Sin(PI*Life);
            Part->SetWorldScale3D(Orb?FVector(.045f,1.45f*Spread,1.45f*Spread):
                Lance?FVector(1.7f*Life,.16f*Spread,.16f*Spread):FVector(.09f,.09f,.72f*Life));
            if(Bolt.Flash<=0)Part->SetVisibility(false);
            continue;
        }
        if(Bolt.Range<=0)continue;
        const auto Spec=EmberRun::Weapon(Bolt.Form);
        const float Travel=FMath::Min(Bolt.Range,Spec.Speed*Trial.BoltSpeed()*Dt);
        const FVector End=Bolt.Position+Bolt.Direction*Travel;
        Bolt.TrailClock+=Dt;
        const float TrailInterval=Orb?.062f:Lance?.038f:.050f;
        if(Bolt.TrailClock>=TrailInterval){
            Bolt.TrailClock=FMath::Fmod(Bolt.TrailClock,TrailInterval);
            const EmberRun::ImpactProfile Feedback=EmberRun::CombatFeedback(Bolt.Form);
            const float TrailSpeed=Feedback.Speed*(Orb?.22f:Lance?.29f:.30f);
            Burst(Bolt.Position+Bolt.Direction*(Travel*.60f),-Bolt.Direction,Lance?2:1,TrailSpeed,Bolt.Form);
        }
        FCollisionQueryParams Params(SCENE_QUERY_STAT(EmberBolt),false,this);
        if(Bolt.Pierced.IsValid())Params.AddIgnoredActor(Bolt.Pierced.Get());
        for(int32 Sweep=0;Sweep<2;++Sweep){
            FHitResult Hit;
            if(!GetWorld()->SweepSingleByChannel(Hit,Bolt.Position,End,FQuat::Identity,ECC_Visibility,
                FCollisionShape::MakeSphere(Spec.Radius),Params)){
                Bolt.Position=End;Bolt.Range-=Travel;
                Part->SetWorldLocationAndRotation(End,Bolt.Direction.Rotation());
                const float Pulse=1.f+.10f*FMath::Sin(Bolt.Age*(Orb?13.f:Lance?20.f:17.f));
                if(Orb)Part->SetWorldScale3D(FVector(.62f,.24f,.24f)*Pulse);
                else if(Lance)Part->SetWorldScale3D(FVector(.94f,.16f,.16f)*Pulse);
                else Part->SetWorldScale3D(FVector(.62f,.20f,.20f)*Pulse);
                if(Bolt.Range<=0)Part->SetVisibility(false);
                break;
            }
            const FVector Point=Hit.Location;
            SpawnImpactFX(Point,Hit.ImpactNormal.GetSafeNormal(),Bolt.Form);
            const TCHAR* Hits[]={TEXT("Impact"),TEXT("LanceHit"),TEXT("StarHit")};
            GetWorld()->GetAuthGameMode<AEmberArenaMode>()->Cue(FName(Hits[int32(Bolt.Form)]),&Point,Orb||Lance?.58f:.28f);
            auto* Enemy=Cast<AEmberWraith>(Hit.GetActor());
            if(GetWorld()->GetAuthGameMode<AEmberArenaMode>()->IsNativeSmoke())UE_LOG(LogTemp,Display,TEXT("EMBER SMOKE IMPACT actor=%s component=%s point=%s"),*GetNameSafe(Hit.GetActor()),*GetNameSafe(Hit.GetComponent()),*Point.ToCompactString());
            if(Enemy){
                HitMarker=.18f;
                const bool Weak=Enemy->IsWeakPoint(Hit);
                if(Weak){
                    CriticalMarker=.26f;
                    GetWorld()->GetAuthGameMode<AEmberArenaMode>()->Cue(TEXT("Select"),nullptr,.65f);
                }
                float Damage=EmberRun::Strike(Bolt.Power,Weak);
                if(IsJoanna()){
                    Damage*=Hunt.Bolt(Exposed.Get()==Enemy);
                    Marked=Enemy;
                }
                Enemy->ReceivePulse(this,Damage,
                    Bolt.Direction.GetSafeNormal2D()*EmberRun::CombatFeedback(Bolt.Form).Knockback,Bolt.Form,Point);
                if(EmberRun::CanPierce(Bolt.Form,!Bolt.Pierced.IsExplicitlyNull())&&CanRun()){
                    Bolt.Pierced=Enemy;
                    Params.AddIgnoredActor(Enemy);
                    Bolt.Position=Point;
                    continue;
                }
            }
            Bolt.Range=0;Bolt.Flash=.16f;
            Part->SetWorldLocation(Point);
            Part->SetWorldScale3D(FVector(.24f));
            if(Orb){
                for(TActorIterator<AEmberWraith> It(GetWorld());It&&CanRun();++It){
                    const FVector Delta=It->GetActorLocation()-Point;
                    const float Splash=EmberRun::Splash(Delta.Size(),*It==Enemy);
                    if(Splash>0)It->ReceivePulse(this,Bolt.Power*Splash,
                        Delta.GetSafeNormal2D()*Splash*EmberRun::CombatFeedback(Bolt.Form).Knockback,
                        Bolt.Form,It->GetActorLocation()+FVector(0,0,32.f));
                }
            }
            break;
        }
    }
}
