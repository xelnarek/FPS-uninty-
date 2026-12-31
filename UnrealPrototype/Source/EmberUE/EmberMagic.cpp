#include "EmberArena.h"
#include "Camera/CameraComponent.h"
#include "Components/PointLightComponent.h"
#include "Components/InstancedStaticMeshComponent.h"
#include "Components/StaticMeshComponent.h"
#include "Engine/StaticMesh.h"
#include "Engine/World.h"
#include "EngineUtils.h"
#include "GameFramework/CharacterMovementComponent.h"
#include "Materials/MaterialInstanceDynamic.h"

void AEmberRunner::SetupMagic()
{
    auto* Sphere=LoadObject<UStaticMesh>(nullptr,TEXT("/Engine/BasicShapes/Sphere.Sphere"));
    auto* Material=LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/Ember/Materials/M_EmberRadiance.M_EmberRadiance"));
    const TCHAR* ProjectileNames[]={TEXT("SM_OrbBolt"),TEXT("SM_LanceBolt"),TEXT("SM_StarBolt")};
    bool bProjectileAssets=true;
    ProjectileVisuals.Reset();
    ProjectileVisuals.Reserve(UE_ARRAY_COUNT(ProjectileNames));
    for(const TCHAR* Name:ProjectileNames){
        const FString Path=FString::Printf(TEXT("/Game/Ember/Meshes/%s.%s"),Name,Name);
        auto* Projectile=LoadObject<UStaticMesh>(nullptr,*Path);
        bProjectileAssets&=Projectile!=nullptr;
        ProjectileVisuals.Add(Projectile?Projectile:Sphere);
    }
    UE_LOG(LogTemp,Display,TEXT("EMBER MAGIC %s"),Sphere&&Material&&bProjectileAssets?TEXT("READY"):TEXT("IMPORT REQUIRED"));
    const FLinearColor Tints[]={FLinearColor(7,1.3f,.12f),FLinearColor(.24f,4,9),FLinearColor(6,.65f,8)};
    for(const auto& Tint:Tints){
        auto* Ink=Material?UMaterialInstanceDynamic::Create(Material,this):nullptr;
        if(Ink)Ink->SetVectorParameterValue(TEXT("Color"),Tint);
        Flames.Add(Ink);
    }
    Sparks=NewObject<UInstancedStaticMeshComponent>(this);
    AddInstanceComponent(Sparks);
    Sparks->SetupAttachment(GetRootComponent());
    Sparks->SetAbsolute(true,true,true);
    Sparks->SetMobility(EComponentMobility::Movable);
    Sparks->SetStaticMesh(LoadObject<UStaticMesh>(nullptr,TEXT("/Engine/BasicShapes/Cone.Cone")));
    Sparks->SetCastShadow(false);
    Sparks->SetCollisionEnabled(ECollisionEnabled::NoCollision);
    Sparks->SetCanEverAffectNavigation(false);
    if(Material)Sparks->SetMaterial(0,Material);
    Sparks->RegisterComponent();
    const FTransform Hidden(FQuat::Identity,FVector::ZeroVector,FVector::ZeroVector);
    for(int32 I=0;I<SparkCount;++I)Sparks->AddInstance(Hidden);
    // One core inside the gyroscope and a fixed pool of world-space projectile visuals.
    for(int32 I=0;I<=BoltCount;++I){
        auto* Part=NewObject<UStaticMeshComponent>(this);
        AddInstanceComponent(Part);
        Part->SetupAttachment(I==0?Relic.Get():GetRootComponent());
        if(I)Part->SetAbsolute(true,true,true);
        Part->SetMobility(EComponentMobility::Movable);
        Part->SetCollisionEnabled(ECollisionEnabled::NoCollision);
        Part->SetCastShadow(false);
        Part->SetStaticMesh(Sphere);
        if(I==0&&Flames[0])Part->SetMaterial(0,Flames[0]); // emissive core only; projectiles retain imported PBR
        Part->SetVisibility(I==0);
        Part->RegisterComponent();
        if(I==0){Core=Part;Core->SetRelativeScale3D(FVector(.65f));}
        else BoltMeshes.Add(Part);
    }
}

void AEmberRunner::Burst(const FVector& Point,const FVector& Normal,int32 Count,float Speed)
{
    for(int32 I=0;I<Count;++I){
        auto& Particle=Particles[SparkIndex];
        SparkIndex=(SparkIndex+1)%SparkCount;
        Particle.Start=Point;
        Particle.Age=0;
        Particle.Duration=FMath::FRandRange(.08f,.24f);
        Particle.Velocity=FMath::VRandCone(Normal,1.3f)*FMath::FRandRange(.3f*Speed,Speed);
    }
}

void AEmberRunner::TickSparks(float Dt)
{
    if(!Sparks)return;
    bool Dirty=false;
    for(int32 I=0;I<SparkCount;++I){
        auto& P=Particles[I];
        if(P.Age>=P.Duration)continue;
        P.Age+=Dt;
        const float Size=.022f*FMath::Max(0.f,1.f-P.Age/P.Duration);
        const FVector Position=P.Start+P.Velocity*P.Age-FVector(0,0,490*P.Age*P.Age);
        const FQuat Rotation=FQuat::FindBetweenNormals(FVector::UpVector,P.Velocity.GetSafeNormal());
        Sparks->UpdateInstanceTransform(I,FTransform(Rotation,Position,FVector(Size,Size,Size*5)),false,false,true);
        Dirty=true;
    }
    if(Dirty)Sparks->MarkRenderStateDirty();
}

void AEmberRunner::Equip(EmberRun::Focus Next)
{
    const int32 Slot=int32(Next);
    if(!Weapons.IsValidIndex(Slot)||!Weapons[Slot])return;
    Form=Next;
    const bool Bow=IsJoanna()&&Crossbow;
    Relic->SetStaticMesh(Bow?Crossbow.Get():Weapons[Slot].Get());
    const bool ForgedBow=Bow&&Crossbow->GetName()==TEXT("SM_DarkCrossbowForge");
    Relic->SetRelativeScale3D(FVector(Bow?(ForgedBow?.22f:.52f):Slot==1?.17f:.12f));
    Core->SetRelativeLocation(Bow?FVector(28,0,8):FVector::ZeroVector);
    Core->SetRelativeScale3D(FVector(Bow?.1f:.63f));
    if(Flames[Slot])Core->SetMaterial(0,Flames[Slot]);
    const FLinearColor Colors[]={FLinearColor(1,.24f,.06f),FLinearColor(.05f,.52f,1),FLinearColor(.74f,.1f,1)};
    PulseGlow->SetLightColor(Colors[Slot]);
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
    GlowUntil=Mode->Age+.09f;
    Kickback=EmberRun::Recoil(Form);
    PulseGlow->SetIntensity(800.f*Kickback);
    Burst(Relic->GetComponentLocation(),Eyes->GetForwardVector(),Form==EmberRun::Focus::Star?9:5,285.f);
    const TCHAR* Casts[]={TEXT("Cast"),TEXT("Pierce"),TEXT("Scatter")};
    Mode->Cue(FName(Casts[int32(Form)]),nullptr,.48f);
    // The local view's control rotation is current even before the camera
    // manager updates its component (e.g. first frame after unpausing).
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
        Part->SetWorldScale3D(FVector(.22f,.065f,.065f));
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
        if(Bolt.TrailClock>=.10f){
            Bolt.TrailClock=FMath::Fmod(Bolt.TrailClock,.10f);
            Burst(Bolt.Position+Bolt.Direction*(Travel*.60f),-Bolt.Direction,1,
                Orb?95.f:Lance?155.f:125.f);
        }
        FCollisionQueryParams Params(SCENE_QUERY_STAT(EmberBolt),false,this);
        if(Bolt.Pierced.IsValid())Params.AddIgnoredActor(Bolt.Pierced.Get());
        // A lance sweeps the rest of the same frame after its first target.
        for(int32 Sweep=0;Sweep<2;++Sweep){
            FHitResult Hit;
            if(!GetWorld()->SweepSingleByChannel(Hit,Bolt.Position,End,FQuat::Identity,ECC_Visibility,
                FCollisionShape::MakeSphere(Spec.Radius),Params)){
                Bolt.Position=End;Bolt.Range-=Travel;
                Part->SetWorldLocation(End);
                Part->SetWorldScale3D(Lance?FVector(1.75f,.048f,.048f):
                    Orb?FVector(.48f,.13f,.13f):FVector(.35f,.042f,.08f));
                if(Bolt.Range<=0)Part->SetVisibility(false);
                break;
            }
            const FVector Point=Hit.Location;
            Burst(Point,Hit.ImpactNormal.GetSafeNormal(),Lance?12:Orb?8:4,Lance?740.f:490.f);
            const TCHAR* Hits[]={TEXT("Impact"),TEXT("LanceHit"),TEXT("StarHit")};
            GetWorld()->GetAuthGameMode<AEmberArenaMode>()->Cue(FName(Hits[int32(Bolt.Form)]),&Point,Orb||Lance?.53f:.22f);
            auto* Enemy=Cast<AEmberWraith>(Hit.GetActor());
            if(GetWorld()->GetAuthGameMode<AEmberArenaMode>()->IsNativeSmoke())UE_LOG(LogTemp,Display,TEXT("EMBER SMOKE IMPACT actor=%s component=%s point=%s"),*GetNameSafe(Hit.GetActor()),*GetNameSafe(Hit.GetComponent()),*Point.ToCompactString());
            if(Enemy){
                HitMarker=.14f;
                const bool Weak=Enemy->IsWeakPoint(Hit);
                if(Weak){
                    CriticalMarker=.22f;
                    GetWorld()->GetAuthGameMode<AEmberArenaMode>()->Cue(TEXT("Select"),nullptr,.65f);
                }
                float Damage=EmberRun::Strike(Bolt.Power,Weak);
                if(IsJoanna()){
                    Damage*=Hunt.Bolt(Exposed.Get()==Enemy);
                    Marked=Enemy;
                }
                Enemy->ReceivePulse(this,Damage,
                    Bolt.Direction.GetSafeNormal2D()*EmberRun::Push(Bolt.Form));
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
                    if(Splash>0)It->ReceivePulse(this,Bolt.Power*Splash,Delta.GetSafeNormal2D()*Splash*48.f);
                }
            }
            break;
        }
    }
}
