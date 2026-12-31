#include "EmberArena.h"
#include "EmberMagicVisual.h"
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
    UE_LOG(LogTemp,Display,TEXT("EMBER MAGIC %s"),Sphere&&Material?TEXT("READY"):TEXT("IMPORT REQUIRED"));
    const FLinearColor Tints[]={FLinearColor(1,.21f,.028f),FLinearColor(.07f,.48f,1),FLinearColor(.72f,.1f,1)};
    for(int32 I=0;I<3;++I){
        const auto Style=EmberMagicVisual::Style(I);
        auto* Ink=Material?UMaterialInstanceDynamic::Create(Material,this):nullptr;
        auto* Tail=Material?UMaterialInstanceDynamic::Create(Material,this):nullptr;
        if(Ink)Ink->SetVectorParameterValue(TEXT("Color"),FMath::Lerp(Tints[I],FLinearColor::White,.34f)*Style.CorePower);
        if(Tail)Tail->SetVectorParameterValue(TEXT("Color"),Tints[I]*Style.CoronaPower);
        Flames.Add(Ink);TrailInks.Add(Tail);
    }
    Sparks=NewObject<UInstancedStaticMeshComponent>(this);
    AddInstanceComponent(Sparks);
    Sparks->SetupAttachment(GetRootComponent());
    Sparks->SetAbsolute(true,true,true);
    Sparks->SetMobility(EComponentMobility::Movable);
    Sparks->SetStaticMesh(Sphere);
    Sparks->SetCastShadow(false);
    Sparks->SetCollisionEnabled(ECollisionEnabled::NoCollision);
    Sparks->SetCanEverAffectNavigation(false);
    if(Flames[0])Sparks->SetMaterial(0,Flames[0]);
    Sparks->RegisterComponent();
    const FTransform Hidden(FQuat::Identity,FVector::ZeroVector,FVector::ZeroVector);
    for(int32 I=0;I<SparkCount;++I)Sparks->AddInstance(Hidden);
    // Preallocate only. No SpawnActor, material or component creation in combat.
    const auto MakePart=[&](bool Local){
        auto* Part=NewObject<UStaticMeshComponent>(this);
        AddInstanceComponent(Part);
        Part->SetupAttachment(Local?Relic.Get():GetRootComponent());
        if(!Local)Part->SetAbsolute(true,true,true);
        else Part->FirstPersonPrimitiveType=EFirstPersonPrimitiveType::FirstPerson;
        Part->SetMobility(EComponentMobility::Movable);
        Part->SetCollisionEnabled(ECollisionEnabled::NoCollision);
        Part->SetCanEverAffectNavigation(false);
        Part->SetCastShadow(false);
        Part->SetStaticMesh(Sphere);
        if(Flames[0])Part->SetMaterial(0,Flames[0]);
        Part->SetVisibility(Local);
        Part->RegisterComponent();
        return Part;
    };
    Core=MakePart(true);Core->SetRelativeScale3D(FVector(.65f));
    for(int32 I=0;I<BoltCount;++I){BoltMeshes.Add(MakePart(false));TrailMeshes.Add(MakePart(false));}
    static_assert(ImpactCount==EmberMagicVisual::ImpactSlots);
    for(int32 I=0;I<ImpactCount;++I)ImpactMeshes.Add(MakePart(false));
}

void AEmberRunner::Burst(const FVector& Point,const FVector& Normal,int32 Count,float Speed,bool bDeath)
{
    const FVector Axis=Normal.IsNearlyZero()?FVector::UpVector:Normal.GetSafeNormal();
    for(int32 I=0;I<FMath::Clamp(Count,0,SparkCount);++I){
        auto& Particle=Particles[SparkIndex];
        SparkIndex=(SparkIndex+1)%SparkCount;
        Particle.Start=Point;
        Particle.Age=0;Particle.bDeath=bDeath;
        Particle.Duration=VisualRandom.FRandRange(bDeath?.18f:.10f,bDeath?.38f:.24f);
        Particle.Velocity=VisualRandom.VRandCone(Axis,bDeath?2.45f:1.28f)*VisualRandom.FRandRange(.3f*Speed,Speed);
    }
}

void AEmberRunner::ShowImpact(const FVector& Point,const FVector& Normal,EmberRun::Focus Kind,bool Enemy,bool Death)
{
    if(ImpactMeshes.Num()!=ImpactCount)return;
    const int32 Slot=ImpactIndex;
    ImpactIndex=(ImpactIndex+1)%ImpactCount;
    auto& Effect=ImpactVisuals[Slot];
    Effect={0,EmberMagicVisual::ImpactLife(Death),EmberMagicVisual::ImpactRadius(int32(Kind),Enemy,Death)};
    auto* Part=ImpactMeshes[Slot].Get();
    const FVector Axis=Normal.IsNearlyZero()?FVector::ForwardVector:Normal.GetSafeNormal();
    Part->SetWorldLocationAndRotation(Point+Axis*3.f,Axis.Rotation());
    if(TrailInks[int32(Kind)])Part->SetMaterial(0,TrailInks[int32(Kind)]);
    Part->SetWorldScale3D(FVector(.09f,.10f,.10f));
    Part->SetVisibility(true);
}

void AEmberRunner::ResetMagicVisuals()
{
    for(auto& P:Particles)P=FEmberSpark{};
    if(Sparks){
        const FTransform Hidden(FQuat::Identity,FVector::ZeroVector,FVector::ZeroVector);
        for(int32 I=0;I<SparkCount;++I)Sparks->UpdateInstanceTransform(I,Hidden,true,false,true);
        Sparks->MarkRenderStateDirty();
    }
    for(auto& Bolt:Bolts)Bolt=FEmberBolt{};
    for(auto& Part:BoltMeshes)Part->SetVisibility(false);
    for(auto& Part:TrailMeshes)Part->SetVisibility(false);
    for(auto& Part:ImpactMeshes)Part->SetVisibility(false);
    for(auto& Effect:ImpactVisuals)Effect={};
    SparkIndex=ImpactIndex=0;
    VisualRandom.Initialize(94107);
}

void AEmberRunner::TickSparks(float Dt)
{
    if(!Sparks)return;
    bool Dirty=false;
    for(int32 I=0;I<SparkCount;++I){
        auto& P=Particles[I];
        if(P.Age>=P.Duration)continue;
        P.Age=FMath::Min(P.Duration,P.Age+Dt);
        const float Size=EmberMagicVisual::SparkSize(P.Age/P.Duration,P.bDeath)/100.f;
        const FVector Position=P.Start+P.Velocity*P.Age-FVector(0,0,490*P.Age*P.Age);
        const FQuat Rotation=FQuat::FindBetweenNormals(FVector::UpVector,P.Velocity.GetSafeNormal());
        Sparks->UpdateInstanceTransform(I,FTransform(Rotation,Position,FVector(Size,Size,Size*(P.bDeath?3.3f:4.7f))),true,false,true);
        Dirty=true;
    }
    if(Dirty)Sparks->MarkRenderStateDirty();
    for(int32 I=0;I<ImpactMeshes.Num();++I){
        auto& E=ImpactVisuals[I];
        if(E.Age>=E.Duration)continue;
        E.Age=FMath::Min(E.Duration,E.Age+Dt);
        auto* Part=ImpactMeshes[I].Get();
        if(E.Age>=E.Duration){Part->SetVisibility(false);continue;}
        const float T=E.Age/E.Duration;
        const float Radius=(E.Radius/50.f)*FMath::Sin(PI*FMath::Sqrt(T));
        Part->SetWorldScale3D(FVector(.10f*EmberMagicVisual::Envelope(T),Radius,Radius));
    }
}

void AEmberRunner::Equip(EmberRun::Focus Next)
{
    const int32 Slot=int32(Next);
    if(!Weapons.IsValidIndex(Slot)||!Weapons[Slot])return;
    Form=Next;
    const bool Bow=IsJoanna()&&Crossbow;
    Relic->SetStaticMesh(Bow?Crossbow.Get():Weapons[Slot].Get());
    ApplyViewModelPose();
    if(Flames[Slot])Core->SetMaterial(0,Flames[Slot]);
    const FLinearColor Colors[]={FLinearColor(1,.24f,.06f),FLinearColor(.05f,.52f,1),FLinearColor(.74f,.1f,1)};
    PulseGlow->SetLightColor(Colors[Slot]);
}

void AEmberRunner::SwitchFocus()
{
    if(!CanRun())return;
    auto* Mode=GetWorld()->GetAuthGameMode<AEmberArenaMode>();
    if(Mode&&Mode->IsRitual()){Mode->TryRitualBell(this);return;}
    CycleFocus();
}
void AEmberRunner::CycleRitualFocus(){if(CanRun()){auto* Mode=GetWorld()->GetAuthGameMode<AEmberArenaMode>();if(Mode&&Mode->IsRitual())CycleFocus();}}
void AEmberRunner::CycleFocus()
{
    if(!CanRun())return;
    Equip(EmberRun::Focus((int32(Form)+1)%3));ViewMotion.Swap();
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
    ViewMotion.Cast(Kickback);
    PulseGlow->SetIntensity(800.f*Kickback);
    Burst(Relic->Bounds.Origin,Eyes->GetForwardVector(),Form==EmberRun::Focus::Star?9:5,285.f);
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
        Bolt.Power=Trial.Power()*Spec.Damage*Mode->RitualMagicMultiplier();Bolt.Range=3700.f;Bolt.Form=Form;
        auto* Part=BoltMeshes[I].Get();
        if(Flames[int32(Form)])Part->SetMaterial(0,Flames[int32(Form)]);
        Part->SetWorldLocationAndRotation(Relic->Bounds.Origin,Bolt.Direction.Rotation());
        const auto Style=EmberMagicVisual::Style(int32(Form));
        Part->SetWorldScale3D(FVector(Style.HeadLength/100.f,Style.HeadWidth/100.f,Style.HeadWidth/100.f));
        auto* Trail=TrailMeshes[I].Get();
        if(TrailInks[int32(Form)])Trail->SetMaterial(0,TrailInks[int32(Form)]);
        Trail->SetVisibility(false);
        Part->SetVisibility(true);
    }
}

void AEmberRunner::TickBolts(float Dt)
{
    using EmberRun::Focus;
    for(int32 I=0;I<BoltMeshes.Num()&&CanRun();++I){
        auto& Bolt=Bolts[I];
        auto* Part=BoltMeshes[I].Get();
        auto* Trail=TrailMeshes[I].Get();
        const bool Orb=Bolt.Form==Focus::Orb,Lance=Bolt.Form==Focus::Lance;
        const auto Style=EmberMagicVisual::Style(int32(Bolt.Form));
        if(Bolt.Flash>0){
            Bolt.Flash=FMath::Max(0.f,Bolt.Flash-Dt);
            // Keep the existing cooldown/slot lifetime; impact geometry has its own pool.
            Part->SetVisibility(false);Trail->SetVisibility(false);
            continue;
        }
        if(Bolt.Range<=0)continue;
        const auto Spec=EmberRun::Weapon(Bolt.Form);
        const float Travel=FMath::Min(Bolt.Range,Spec.Speed*Trial.BoltSpeed()*Dt);
        const FVector End=Bolt.Position+Bolt.Direction*Travel;
        FCollisionQueryParams Params(SCENE_QUERY_STAT(EmberBolt),false,this);
        if(Bolt.Pierced.IsValid())Params.AddIgnoredActor(Bolt.Pierced.Get());
        // A lance sweeps the rest of the same frame after its first target.
        for(int32 Sweep=0;Sweep<2;++Sweep){
            FHitResult Hit;
            if(!GetWorld()->SweepSingleByChannel(Hit,Bolt.Position,End,FQuat::Identity,ECC_Visibility,
                FCollisionShape::MakeSphere(Spec.Radius),Params)){
                const float Length=EmberMagicVisual::TrailLength(Style,3700.f-Bolt.Range+Travel);
                Bolt.Position=End;Bolt.Range-=Travel;
                Part->SetWorldLocation(End);
                // The smaller warm/cool corona tapers into the bright rounded head.
                Trail->SetWorldLocationAndRotation(End-Bolt.Direction*(.5f*Length),Bolt.Direction.Rotation());
                Trail->SetWorldScale3D(FVector(Length/100.f,Style.TrailWidth/100.f,Style.TrailWidth/100.f));
                Trail->SetVisibility(Bolt.Range>0&&Length>1.f);
                if(Bolt.Range<=0)Part->SetVisibility(false);
                break;
            }
            const FVector Point=Hit.Location;
            Burst(Point,Hit.ImpactNormal.GetSafeNormal(),Lance?12:Orb?8:4,Lance?740.f:490.f);
            const TCHAR* Hits[]={TEXT("Impact"),TEXT("LanceHit"),TEXT("StarHit")};
            GetWorld()->GetAuthGameMode<AEmberArenaMode>()->Cue(FName(Hits[int32(Bolt.Form)]),&Point,Orb||Lance?.53f:.22f);
            auto* Enemy=Cast<AEmberWraith>(Hit.GetActor());
            if(GetWorld()->GetAuthGameMode<AEmberArenaMode>()->IsNativeSmoke())UE_LOG(LogTemp,Display,TEXT("EMBER SMOKE IMPACT actor=%s component=%s point=%s"),*GetNameSafe(Hit.GetActor()),*GetNameSafe(Hit.GetComponent()),*Point.ToCompactString());
            ShowImpact(Point,Hit.ImpactNormal,Bolt.Form,Enemy!=nullptr,false);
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
                const bool WasAlive=Enemy->Alive();
                Enemy->ReceivePulse(this,Damage,
                    Bolt.Direction.GetSafeNormal2D()*EmberRun::Push(Bolt.Form));
                if(WasAlive&&IsValid(Enemy)&&!Enemy->Alive()){
                    ShowImpact(Point,Hit.ImpactNormal,Bolt.Form,true,true);
                    Burst(Point,FVector::UpVector,16,610.f,true);
                }
                if(EmberRun::CanPierce(Bolt.Form,!Bolt.Pierced.IsExplicitlyNull())&&CanRun()){
                    Bolt.Pierced=Enemy;
                    Params.AddIgnoredActor(Enemy);
                    Bolt.Position=Point;
                    continue;
                }
            }
            Bolt.Range=0;Bolt.Flash=.16f;
            Part->SetVisibility(false);Trail->SetVisibility(false);
            if(Orb){
                for(TActorIterator<AEmberWraith> It(GetWorld());It&&CanRun();++It){
                    const FVector Delta=It->GetActorLocation()-Point;
                    const float Splash=EmberRun::Splash(Delta.Size(),*It==Enemy);
                    if(Splash>0){
                        const bool WasAlive=It->Alive();
                        It->ReceivePulse(this,Bolt.Power*Splash,Delta.GetSafeNormal2D()*Splash*48.f);
                        if(WasAlive&&!It->Alive()){
                            ShowImpact(It->GetActorLocation(),FVector::UpVector,Bolt.Form,true,true);
                            Burst(It->GetActorLocation(),FVector::UpVector,12,510.f,true);
                        }
                    }
                }
            }
            break;
        }
    }
}
