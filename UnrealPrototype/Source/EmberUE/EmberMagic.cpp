#include "EmberArena.h"
#include "EmberCalling.h"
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

namespace {
// Bounds-based pose uses existing imported centimetre-scale assets. Its
// transforms never feed the logical projectile position or collision shape.
int32 HeadAxis(const UStaticMesh* Mesh,int32 Form)
{
    if(!Mesh||Form!=1)return 0;
    const FVector E=Mesh->GetBounds().BoxExtent;
    return EmberMagicVisual::LongestAxis({float(E.X),float(E.Y),float(E.Z)});
}
void PlaceMagicPart(UStaticMeshComponent* Part,const FVector& Center,const FVector& Facing,
                    int32 Axis,float Length,float Width,float Spin=0.f)
{
    if(!Part||!Part->GetStaticMesh())return;
    const auto Bounds=Part->GetStaticMesh()->GetBounds();
    const FVector E=Bounds.BoxExtent*2;
    const auto S=EmberMagicVisual::FitScale({float(E.X),float(E.Y),float(E.Z)},Axis,Length,Width);
    const FVector Scale(S[0],S[1],S[2]);
    const FVector Unit=Facing.IsNearlyZero()?FVector::ForwardVector:Facing.GetSafeNormal();
    const FVector Local=Axis==2?FVector::UpVector:Axis==1?FVector::RightVector:FVector::ForwardVector;
    const FQuat Rotation=FQuat(Unit,FMath::DegreesToRadians(Spin))*FQuat::FindBetweenNormals(Local,Unit);
    Part->SetWorldScale3D(Scale);
    Part->SetWorldLocationAndRotation(Center-Rotation.RotateVector(Bounds.Origin*Scale),Rotation.Rotator());
}
}

void AEmberRunner::SetupMagic()
{
    auto* Sphere=LoadObject<UStaticMesh>(nullptr,TEXT("/Engine/BasicShapes/Sphere.Sphere"));
    auto* Cone=LoadObject<UStaticMesh>(nullptr,TEXT("/Engine/BasicShapes/Cone.Cone"));
    auto* Material=LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/Ember/Materials/M_EmberRadiance.M_EmberRadiance"));
    BoltFallback=Sphere;TailArt=Cone?Cone:Sphere;
    // The verified authored bolt meshes are part of the existing cooked pack.
    // Fallback is deliberately logged, not reported as the upgraded path.
    const TCHAR* Paths[]={
        TEXT("/Game/Ember/Meshes/SM_OrbBolt.SM_OrbBolt"),
        TEXT("/Game/Ember/Meshes/SM_LanceBolt.SM_LanceBolt"),
        TEXT("/Game/Ember/Meshes/SM_StarBolt.SM_StarBolt")};
    const FLinearColor Tints[]={FLinearColor(1,.22f,.035f),FLinearColor(.07f,.64f,1),FLinearColor(.66f,.12f,1)};
    int32 RealHeads=0;
    for(int32 I=0;I<3;++I){
        auto* Art=LoadObject<UStaticMesh>(nullptr,Paths[I]);
        BoltArt.Add(Art);
        if(Art&&Art->GetMaterial(0))++RealHeads;
        const auto Style=EmberMagicVisual::Style(I);
        auto* Ink=Material?UMaterialInstanceDynamic::Create(Material,this):nullptr;
        auto* Tail=Material?UMaterialInstanceDynamic::Create(Material,this):nullptr;
        // Saturated restrained energy; no white lerp on large near-camera geometry.
        if(Ink)Ink->SetVectorParameterValue(TEXT("Color"),Tints[I]*Style.CorePower);
        if(Tail)Tail->SetVectorParameterValue(TEXT("Color"),Tints[I]*Style.CoronaPower);
        Flames.Add(Ink);TrailInks.Add(Tail);
    }
    const bool Ready=Sphere&&Cone&&Material&&RealHeads==3;
    UE_LOG(LogTemp,Display,TEXT("EMBER MAGIC %s"),Ready?TEXT("READY"):TEXT("IMPORT REQUIRED"));
    if(Ready)UE_LOG(LogTemp,Display,TEXT("EMBER MAGIC V3 READY heads=3 bolts=24 impacts=8 sparks=48 tapered=1"));
    static_assert(SparkCount==EmberMagicVisual::SparkSlots);
    const FTransform Hidden(FQuat::Identity,FVector::ZeroVector,FVector::ZeroVector);
    // Three 16-slot colour batches rather than enlarging the 48-spark pool.
    for(int32 I=0;I<EmberMagicVisual::SparkPools;++I){
        auto* Batch=NewObject<UInstancedStaticMeshComponent>(this);
        AddInstanceComponent(Batch);
        Batch->SetupAttachment(GetRootComponent());
        Batch->SetAbsolute(true,true,true);
        Batch->SetMobility(EComponentMobility::Movable);
        Batch->SetStaticMesh(TailArt);
        Batch->SetCastShadow(false);
        Batch->SetCollisionEnabled(ECollisionEnabled::NoCollision);
        Batch->SetCanEverAffectNavigation(false);
        if(Flames[I])Batch->SetMaterial(0,Flames[I]);
        Batch->RegisterComponent();
        for(int32 J=0;J<EmberMagicVisual::SparksPerPool;++J)Batch->AddInstance(Hidden);
        Sparks.Add(Batch);
    }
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
    Core=MakePart(true);Core->SetRelativeScale3D(FVector(.12f));
    for(int32 I=0;I<BoltCount;++I){
        BoltMeshes.Add(MakePart(false));
        auto* Tail=MakePart(false);Tail->SetStaticMesh(TailArt);TrailMeshes.Add(Tail);
    }
    static_assert(ImpactCount==EmberMagicVisual::ImpactSlots);
    for(int32 I=0;I<ImpactCount;++I)ImpactMeshes.Add(MakePart(false));
}

void AEmberRunner::Burst(const FVector& Point,const FVector& Normal,int32 Count,float Speed,bool bDeath,EmberRun::Focus Kind)
{
    const FVector Axis=Normal.IsNearlyZero()?FVector::UpVector:Normal.GetSafeNormal();
    const int32 Pool=FMath::Clamp(int32(Kind),0,EmberMagicVisual::SparkPools-1);
    constexpr int32 Capacity=EmberMagicVisual::SparksPerPool;
    for(int32 I=0;I<FMath::Clamp(Count,0,Capacity);++I){
        auto& Particle=Particles[Pool*Capacity+SparkIndex[Pool]];
        SparkIndex[Pool]=(SparkIndex[Pool]+1)%Capacity;
        Particle.Start=Point;
        Particle.Age=0;Particle.bDeath=bDeath;
        Particle.Duration=VisualRandom.FRandRange(bDeath?.15f:.07f,bDeath?.29f:.18f);
        Particle.Velocity=VisualRandom.VRandCone(Axis,bDeath?2.45f:1.28f)*VisualRandom.FRandRange(.3f*Speed,Speed);
    }
}

void AEmberRunner::ShowImpact(const FVector& Point,const FVector& Normal,EmberRun::Focus Kind,bool Enemy,bool Death)
{
    if(ImpactMeshes.Num()!=ImpactCount)return;
    const int32 Slot=ImpactIndex;
    ImpactIndex=(ImpactIndex+1)%ImpactCount;
    const int32 ImpactForm=int32(Kind);
    const FVector Axis=Normal.IsNearlyZero()?FVector::ForwardVector:Normal.GetSafeNormal();
    auto& Effect=ImpactVisuals[Slot];
    Effect={0,EmberMagicVisual::ImpactLife(Death),EmberMagicVisual::ImpactRadius(ImpactForm,Enemy,Death),Point+Axis*3.f,Axis,ImpactForm};
    auto* Part=ImpactMeshes[Slot].Get();
    auto* Art=BoltArt[ImpactForm]?BoltArt[ImpactForm].Get():BoltFallback.Get();
    if(Part->GetStaticMesh()!=Art)Part->SetStaticMesh(Art);
    if(TrailInks[ImpactForm])Part->SetMaterial(0,TrailInks[ImpactForm]);
    // Real sculpted impact silhouettes rather than flattened opaque spheres.
    const auto D=EmberMagicVisual::ImpactShape(ImpactForm,Effect.Radius,0.f);
    PlaceMagicPart(Part,Effect.Origin,Axis,HeadAxis(Art,ImpactForm),D.Length,D.Width);
    Part->SetVisibility(true);
}

void AEmberRunner::ResetMagicVisuals()
{
    for(auto& P:Particles)P=FEmberSpark{};
    const FTransform Hidden(FQuat::Identity,FVector::ZeroVector,FVector::ZeroVector);
    for(int32 Pool=0;Pool<Sparks.Num();++Pool){
        auto* Batch=Sparks[Pool].Get();
        for(int32 I=0;I<EmberMagicVisual::SparksPerPool;++I)Batch->UpdateInstanceTransform(I,Hidden,true,false,true);
        Batch->MarkRenderStateDirty();
        SparkIndex[Pool]=0;
    }
    for(auto& Bolt:Bolts)Bolt=FEmberBolt{};
    for(auto& Part:BoltMeshes)Part->SetVisibility(false);
    for(auto& Part:TrailMeshes)Part->SetVisibility(false);
    for(auto& Part:ImpactMeshes)Part->SetVisibility(false);
    for(auto& Effect:ImpactVisuals)Effect={};
    ImpactIndex=0;
    VisualRandom.Initialize(94107);
}

void AEmberRunner::TickSparks(float Dt)
{
    constexpr int32 Capacity=EmberMagicVisual::SparksPerPool;
    for(int32 Pool=0;Pool<Sparks.Num();++Pool){
        bool Dirty=false;
        auto* Batch=Sparks[Pool].Get();
        for(int32 I=0;I<Capacity;++I){
            auto& P=Particles[Pool*Capacity+I];
            if(P.Age>=P.Duration)continue;
            P.Age=FMath::Min(P.Duration,P.Age+Dt);
            const float Size=EmberMagicVisual::SparkSize(P.Age/P.Duration,P.bDeath)/100.f;
            const FVector Position=P.Start+P.Velocity*P.Age-FVector(0,0,490*P.Age*P.Age);
            const FQuat Rotation=FQuat::FindBetweenNormals(FVector::UpVector,P.Velocity.GetSafeNormal());
            Batch->UpdateInstanceTransform(I,FTransform(Rotation,Position,FVector(Size,Size,Size*(P.bDeath?3.3f:4.7f))),true,false,true);
            Dirty=true;
        }
        if(Dirty)Batch->MarkRenderStateDirty();
    }
    for(int32 I=0;I<ImpactMeshes.Num();++I){
        auto& E=ImpactVisuals[I];
        if(E.Age>=E.Duration)continue;
        E.Age=FMath::Min(E.Duration,E.Age+Dt);
        auto* Part=ImpactMeshes[I].Get();
        if(E.Age>=E.Duration){Part->SetVisibility(false);continue;}
        const float T=E.Age/E.Duration;
        const auto D=EmberMagicVisual::ImpactShape(E.Form,E.Radius,T);
        PlaceMagicPart(Part,E.Origin,E.Axis,HeadAxis(Part->GetStaticMesh(),E.Form),D.Length,D.Width,T*(E.Form==1?32.f:125.f));
    }
}

void AEmberRunner::Equip(EmberRun::Focus Next)
{
    EquipArmament(EmberArmory::BaseSlot(Next));
}
void AEmberRunner::EquipArmament(EmberArmory::Slot Next)
{
    const int32 Slot=int32(Next);
    if(!EmberArmory::Available(Next,ArmoryMask,IsJoanna())||!Weapons.IsValidIndex(Slot)||!Weapons[Slot])return;
    Armament=Next;Form=EmberArmory::Style(Next);
    const int32 StyleIndex=int32(Form);
    const bool Bow=IsJoanna()&&Crossbow;
    Relic->SetStaticMesh(Bow?Crossbow.Get():Weapons[Slot].Get());
    ApplyViewModelPose();
    if(Core){Core->SetVisibility(Slot<3&&Relic->IsVisible());if(Flames[StyleIndex])Core->SetMaterial(0,Flames[StyleIndex]);}
    const FLinearColor Colors[]={FLinearColor(1,.24f,.06f),FLinearColor(.05f,.52f,1),FLinearColor(.74f,.1f,1)};
    PulseGlow->SetLightColor(Colors[StyleIndex]);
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
    EquipArmament(EmberArmory::Next(Armament,ArmoryMask,IsJoanna(),1));ViewMotion.Swap();
    GetWorld()->GetAuthGameMode<AEmberArenaMode>()->Cue(TEXT("Select"),nullptr,.48f);
}

void AEmberRunner::WheelNext(){CycleFocus();}
void AEmberRunner::WheelPrevious(){if(CanRun()){EquipArmament(EmberArmory::Next(Armament,ArmoryMask,IsJoanna(),-1));ViewMotion.Swap();GetWorld()->GetAuthGameMode<AEmberArenaMode>()->Cue(TEXT("Select"),nullptr,.48f);}}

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
    Health=Trial.HealedAfterKill(Health);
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

void AEmberRunner::Pulse(){CastArmory(EmberArmory::Attack::Primary);}
void AEmberRunner::CastArmory(EmberArmory::Attack AttackMode)
{
    if(!CanRun()||BoltMeshes.Num()!=BoltCount||TrailMeshes.Num()!=BoltCount)return;
    auto* Mode=GetWorld()->GetAuthGameMode<AEmberArenaMode>();
    const int32 Rank=WeaponMastery.Level(Armament);
    const auto Recipe=EmberArmory::Recipe(Trial.Role,Armament,AttackMode,Rank);
    const auto Spec=Recipe.Spell;
    int32 Available=0;
    for(const auto& B:Bolts)if(B.Range<=0&&B.Flash<=0)++Available;
    if(!EmberArmory::CanCast(Mode->Age,NextPulse,NextSpecial,true,AttackMode,Available,Recipe))return;
    NextPulse=Mode->Age+EmberArmory::Interval(Trial,Armament,AttackMode,Rank);
    if(AttackMode==EmberArmory::Attack::Special)NextSpecial=Mode->Age+Recipe.SpecialCooldown;
    GlowUntil=Mode->Age+.09f;
    Kickback=EmberRun::Recoil(Form);
    ViewMotion.Cast(Kickback);
    PulseGlow->SetIntensity(EmberMagicVisual::Style(int32(Form)).CastLight*Kickback);
    Burst(Relic->Bounds.Origin,Eyes->GetForwardVector(),Form==EmberRun::Focus::Star?9:5,285.f,false,Form);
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
        Bolt.Direction=Aim.RotateAngleAxis(EmberArmory::Spread(Recipe,Shot++),Up);
        Bolt.Power=Trial.Power()*Spec.Damage*Mode->RitualCastMultiplier();Bolt.Range=Recipe.Range;Bolt.Form=Form;Bolt.Armament=Armament;Bolt.AttackMode=AttackMode;Bolt.Recipe=Recipe;
        Bolt.Recipe.Spell.Speed*=Trial.BoltSpeed(); // Freeze the talent multiplier alongside the cast recipe.
        Bolt.VisualInitialRange=Bolt.Range;
        auto* Part=BoltMeshes[I].Get();
        const int32 Kind=int32(Form);
        auto* Art=BoltArt[Kind]?BoltArt[Kind].Get():BoltFallback.Get();
        if(Part->GetStaticMesh()!=Art)Part->SetStaticMesh(Art);
        // Keep authored physically shaded head material. Energy is concentrated in
        // the tinted tapered trail and tiny cast core, not a featureless white orb.
        if(BoltArt[Kind]&&Art->GetMaterial(0))Part->SetMaterial(0,Art->GetMaterial(0));
        else if(Flames[Kind])Part->SetMaterial(0,Flames[Kind]);
        const auto Style=EmberMagicVisual::Style(Kind);
        Bolt.VisualOffset=(Relic->Bounds.Origin-Bolt.Position).GetClampedToMaxSize(EmberMagicVisual::MaxVisualOffset);
        PlaceMagicPart(Part,Bolt.Position+Bolt.VisualOffset,Bolt.Direction,HeadAxis(Art,Kind),Style.HeadLength,Style.HeadWidth);
        auto* Trail=TrailMeshes[I].Get();
        if(TrailInks[int32(Form)])Trail->SetMaterial(0,TrailInks[int32(Form)]);
        Trail->SetVisibility(false);
        Part->SetVisibility(true);
        if(Mode->IsNativeSmoke()&&BoltArt[Kind]&&Part->GetStaticMesh()==BoltArt[Kind].Get())
            UE_LOG(LogTemp,Display,TEXT("EMBER MAGIC V3 CAST form=%d mesh=%s head=%.1fx%.1f"),Kind,*GetNameSafe(Part->GetStaticMesh()),Style.HeadLength,Style.HeadWidth);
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
        const auto& Recipe=Bolt.Recipe;
        const auto Spec=Recipe.Spell;
        const float Travel=FMath::Min(Bolt.Range,Spec.Speed*Dt);
        const FVector End=Bolt.Position+Bolt.Direction*Travel;
        FCollisionQueryParams Params(SCENE_QUERY_STAT(EmberBolt),false,this);
        for(int32 J=0;J<Bolt.PierceCount&&J<2;++J)if(Bolt.Pierced[J].IsValid())Params.AddIgnoredActor(Bolt.Pierced[J].Get());
        // A lance sweeps the rest of the same frame after its first target.
        for(int32 Sweep=0;Sweep<=Recipe.ExtraPierces&&Sweep<3;++Sweep){
            FHitResult Hit;
            if(!GetWorld()->SweepSingleByChannel(Hit,Bolt.Position,End,FQuat::Identity,ECC_Visibility,
                FCollisionShape::MakeSphere(Spec.Radius),Params)){
                const float Distance=Bolt.VisualInitialRange-Bolt.Range+Travel;
                const float Length=EmberMagicVisual::TrailLength(Style,Distance);
                Bolt.Position=End;Bolt.Range-=Travel;
                const FVector VisibleEnd=End+Bolt.VisualOffset*EmberMagicVisual::LaunchOffsetWeight(Distance);
                const int32 Kind=int32(Bolt.Form);
                PlaceMagicPart(Part,VisibleEnd,Bolt.Direction,HeadAxis(Part->GetStaticMesh(),Kind),
                    Style.HeadLength,Style.HeadWidth,EmberMagicVisual::SpinDegrees(Style,Distance));
                // Cone tapers rearward from the actual head; never draw beyond the
                // distance the logical bolt has reached, or through collision.
                PlaceMagicPart(Trail,VisibleEnd-Bolt.Direction*(.5f*Length),-Bolt.Direction,2,Length,Style.TrailWidth);
                Trail->SetVisibility(Bolt.Range>0&&Length>1.f);
                if(Bolt.Range<=0)Part->SetVisibility(false);
                break;
            }
            const FVector Point=Hit.Location;
            Burst(Point,Hit.ImpactNormal.GetSafeNormal(),Lance?12:Orb?8:4,Lance?740.f:490.f,false,Bolt.Form);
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
                float Damage=EmberRun::Strike(Bolt.Power*EmberArmory::HitScale(Recipe,Bolt.PierceCount),Weak);
                if(IsJoanna()){
                    Damage*=Hunt.Bolt(Exposed.Get()==Enemy);
                    Marked=Enemy;
                }
                const bool WasAlive=Enemy->Alive();
                Enemy->ReceivePulse(this,Damage,
                    Bolt.Direction.GetSafeNormal2D()*Recipe.Push,Weak);
                if(WasAlive&&IsValid(Enemy)&&!Enemy->Alive()){
                    ShowImpact(Point,Hit.ImpactNormal,Bolt.Form,true,true);
                    Burst(Point,FVector::UpVector,16,610.f,true,Bolt.Form);
                }
                if(EmberArmory::CanPierce(Recipe,Bolt.PierceCount)&&CanRun()){
                    Bolt.Pierced[Bolt.PierceCount++]=Enemy;
                    Params.AddIgnoredActor(Enemy);
                    Bolt.Position=Point;
                    continue;
                }
            }
            Bolt.Range=0;Bolt.Flash=.16f;
            Part->SetVisibility(false);Trail->SetVisibility(false);
            if(Recipe.SplashRadius>0){
                for(TActorIterator<AEmberWraith> It(GetWorld());It&&CanRun();++It){
                    const FVector Delta=It->GetActorLocation()-Point;
                    const float Splash=EmberArmory::Splash(Recipe,Delta.Size(),*It==Enemy);
                    if(Splash>0){
                        const bool WasAlive=It->Alive();
                        It->ReceivePulse(this,Bolt.Power*Splash,Delta.GetSafeNormal2D()*EmberArmory::SplashPush(Recipe,Splash));
                        if(WasAlive&&!It->Alive()){
                            ShowImpact(It->GetActorLocation(),FVector::UpVector,Bolt.Form,true,true);
                            Burst(It->GetActorLocation(),FVector::UpVector,12,510.f,true,Bolt.Form);
                        }
                    }
                }
            }
            break;
        }
    }
}

bool AEmberArenaMode::VerifyArmoryRuntime(AEmberRunner* Runner)
{
    using namespace EmberFlow;
    using namespace EmberArmory;
    if(!bNativeSmoke||!Runner||Flow.Page!=Screen::Main||Availability(Runner->ArmoryMask,false)!=31)return false;
    HandleMenu(Command::Start);if(Flow.Page!=Screen::Calling)return false;
    Flow.Selected=int32(EmberRun::Calling::Warden);MenuConfirm();
    if(!CanPlay()||Runner->Trial.Role!=EmberRun::Calling::Warden)return false;
    const auto CheckBolts=[&](Slot S,Attack AttackId){
        const auto Expected=Recipe(Runner->Trial.Role,S,AttackId,Runner->WeaponMastery.Level(S));
        int32 Count=0;
        for(const auto& Bolt:Runner->Bolts)if(Bolt.Range>0){
            ++Count;
            if(Bolt.Armament!=S||Bolt.AttackMode!=AttackId||Bolt.Form!=Style(S)||
                !FMath::IsNearlyEqual(Bolt.Range,Expected.Range,.01f)||
                !FMath::IsNearlyEqual(Bolt.Power,Runner->Trial.Power()*Expected.Spell.Damage,.001f)||
                Bolt.Recipe.ExtraPierces!=Expected.ExtraPierces||Bolt.Recipe.SplashRadius!=Expected.SplashRadius||
                !FMath::IsNearlyEqual(Bolt.Recipe.Spell.Speed,Expected.Spell.Speed*Runner->Trial.BoltSpeed(),.01f))return false;
        }
        return Count==Expected.Spell.Count;
    };
    for(int32 I=0;I<SlotCount;++I){
        const auto WeaponId=Slot(I);
        Runner->EquipArmament(WeaponId);
        if(Runner->Armament!=WeaponId||!Runner->Weapons[I]||Runner->Relic->GetStaticMesh()!=Runner->Weapons[I].Get()||
            !Runner->Core||Runner->Core->IsVisible()!=(I<3))return false;
        for(int32 M=0;M<3;++M){
            const auto AttackId=Attack(M);Runner->ResetMagicVisuals();Runner->NextPulse=Runner->NextSpecial=Age;
            if(M==0){Runner->StartPulse();Runner->StopPulse();}
            else if(M==1){Runner->StartAlternate();Runner->StopAlternate();}
            else Runner->SpecialAttack();
            if(!CheckBolts(WeaponId,AttackId))return false;
            const auto Expected=Recipe(Runner->Trial.Role,WeaponId,AttackId,0);
            if(!FMath::IsNearlyEqual(Runner->NextPulse,Age+Interval(Runner->Trial,WeaponId,AttackId,0),.001f))return false;
            if(M==2&&!FMath::IsNearlyEqual(Runner->NextSpecial,Age+Expected.SpecialCooldown,.001f))return false;
        }
        const float Cooldown=Runner->NextSpecial;
        Runner->WheelNext();
        if(Runner->Armament!=Next(WeaponId,31,false,1)||!CheckBolts(WeaponId,Attack::Special))return false;
        Runner->ResetMagicVisuals();Runner->NextPulse=Age;Runner->SpecialAttack();
        if(Runner->HasBolt()||Runner->NextSpecial!=Cooldown)return false;
        Runner->WheelPrevious();if(Runner->Armament!=WeaponId)return false;
    }
    Runner->EquipArmament(Slot::Censer);
    for(int32 Rank=1;Rank<=2;++Rank){
        if(!Runner->Trial.Kill(Runner->Trial.Goal(),0))return false;
        HandleMenu(Command::LevelUp);if(Flow.Page!=Screen::Draft)return false;
        int32 Pick=-1;
        for(int32 I=0;I<3;++I)if(Runner->Trial.Choices[I]==EmberRun::Gift::Haste)Pick=I;
        if(Pick<0)return false;Flow.Selected=Pick;MenuConfirm();
        if(!CanPlay()||Runner->WeaponMastery.Level(Slot::Censer)!=Rank||Runner->WeaponMastery.Level(Slot::Orb)!=0)return false;
        MenuConfirm();if(Runner->WeaponMastery.Level(Slot::Censer)!=Rank)return false;
    }
    Runner->ResetMagicVisuals();Runner->NextPulse=Runner->NextSpecial=Age;
    Runner->StartAlternate();Runner->StopAlternate();if(!CheckBolts(Slot::Censer,Attack::Alternate))return false;
    Runner->ResetMagicVisuals();Runner->NextPulse=Age;Runner->SpecialAttack();
    if(!CheckBolts(Slot::Censer,Attack::Special))return false;
    HandleMenu(Command::Escape);HandleMenu(Command::Retry);
    if(!CanPlay()||Runner->Armament!=BaseSlot(EmberCalling::StartingFocus(Runner->Trial.Role))||
        Runner->WeaponMastery.Level(Slot::Censer)!=0||Runner->HasBolt()||Runner->NextSpecial!=0)return false;
    HandleMenu(Command::Escape);HandleMenu(Command::MainMenu);
    if(Flow.Page!=Screen::Main)return false;
    UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE ARMORY PASS: five actual meshes, 15 casts, cooldown switch guard, two accepted draft relics, upgraded casts and reset"));
    return true;
}
