#include "EmberArena.h"
#include "Components/CapsuleComponent.h"
#include "Components/BoxComponent.h"
#include "Components/SphereComponent.h"
#include "Components/StaticMeshComponent.h"
#include "Components/InstancedStaticMeshComponent.h"
#include "Engine/StaticMesh.h"
#include "Materials/MaterialInstanceDynamic.h"
#include "Engine/World.h"
#include "EngineUtils.h"
#include "CollisionShape.h"

namespace {
using namespace EmberSegmentPath;
Vec XY(const FVector& V){return {float(V.X),float(V.Y)};}
FVector World(Vec P,float Z){return FVector(P.X,P.Y,Z);}
// Signed authoring envelope in centimetres, +X forward. Fail closed if assets
// were replaced by incompatible primitives or incorrectly scaled exports.
bool MeshFits(UStaticMesh* M,int32 Type){
    if(!M)return false;
    const auto B=M->GetBounds();const FVector E=B.BoxExtent,O=B.Origin;
    if(Type==Giant)return M->GetFName()==FName(TEXT("SM_NightmareColossus"))&&E.Z>=185&&E.Z<=201&&E.X<=100&&E.Y<=100&&FMath::Abs(O.Z-E.Z)<=3;
    const bool Head=Type==Centipede;
    return M->GetFName()==FName(Head?TEXT("SM_CentipedeHead"):TEXT("SM_CentipedeSegment"))&&
        E.X>=22&&E.X<=(Head?40.5:38.5)&&E.Y>=20&&E.Y<=(Head?40.5:35.5)&&E.Z>=15&&E.Z<=(Head?32.5:26.5)&&O.GetAbsMax()<=5;
}
}

bool AEmberWraith::ConfigureSpecial(UStaticMesh* Imported,UStaticMesh* Segment,int32 Kind)
{
    using namespace EmberSegmentPath;
    if((Kind!=Centipede&&Kind!=Giant)||!MeshFits(Imported,Kind)||(Kind==Centipede&&!MeshFits(Segment,-1)))return false;
    if(Kind==Centipede&&!SegmentTrack.Reset(XY(GetActorLocation()),XY(GetActorForwardVector())))return false;
    KindId=Kind;
    const bool Chain=Kind==Centipede;
    Body->SetCapsuleSize(Chain?42.f:100.f,Chain?42.f:200.f);
    Body->SetCollisionResponseToChannel(ECC_Visibility,ECR_Ignore);
    Shape->SetStaticMesh(Imported);Shape->SetRelativeScale3D(FVector::OneVector);
    Shape->SetRelativeLocation(FVector(0,0,Chain?0.f:-200.f));
    const auto B=Imported->GetBounds();
    Torso->SetRelativeLocation(B.Origin);Torso->SetBoxExtent(B.BoxExtent*FVector(.80,.80,.95));
    Torso->SetCollisionEnabled(ECollisionEnabled::QueryOnly);
    WeakPoint->SetRelativeLocation(FVector(B.BoxExtent.X,0,Chain?10.f:325.f));
    WeakPoint->SetSphereRadius(Chain?12.f:25.f);WeakPoint->SetCollisionEnabled(ECollisionEnabled::QueryOnly);
    RestLocation=Shape->GetRelativeLocation();RestScale=FVector::OneVector;RestRotation=FRotator::ZeroRotator;
    Durability=CombatSpec().Health;
    if(auto* Mode=GetWorld()->GetAuthGameMode<AEmberArenaMode>())Durability*=EmberPressure::Vitality(Mode->Age);
    Attack.Reset();Side=GetUniqueID()%2?1.f:-1.f;
    if(Chain){
        SegmentArt=NewObject<UInstancedStaticMeshComponent>(this,TEXT("CentipedeChain"));
        AddInstanceComponent(SegmentArt);SegmentArt->SetupAttachment(Body);SegmentArt->SetMobility(EComponentMobility::Movable);
        SegmentArt->SetStaticMesh(Segment);SegmentArt->SetCollisionEnabled(ECollisionEnabled::NoCollision);
        SegmentArt->SetCanEverAffectNavigation(false);SegmentArt->RegisterComponent();
        SegmentZones.Reserve(BodyInstances);
        for(int32 I=0;I<BodyInstances;++I){
            SegmentArt->AddInstance(FTransform::Identity,false);
            auto* Zone=NewObject<USphereComponent>(this,FName(*FString::Printf(TEXT("ChainZone%d"),I)));
            AddInstanceComponent(Zone);Zone->SetupAttachment(Body);Zone->SetSphereRadius(43.f);
            Zone->SetCollisionResponseToAllChannels(ECR_Ignore);Zone->SetCollisionResponseToChannel(ECC_Visibility,ECR_Block);
            Zone->SetGenerateOverlapEvents(false);Zone->SetCanEverAffectNavigation(false);Zone->SetCollisionEnabled(ECollisionEnabled::QueryOnly);
            Zone->RegisterComponent();SegmentZones.Add(Zone);
        }
        UpdateSegmentArt();
    }
    BuildEffects();
    return Marks.Num()==4&&MarkInk!=nullptr;
}

void AEmberWraith::UpdateSegmentArt(float Death)
{
    using namespace EmberSegmentPath;
    if(!SegmentArt||!SegmentTrack.Ready)return;
    const float Z=GetActorLocation().Z;
    for(int32 I=0;I<BodyInstances;++I){
        const Vec P=SegmentTrack.Position(I+1),U=SegmentTrack.Tangent(I+1);
        const FRotator Rotation(0,FMath::RadiansToDegrees(FMath::Atan2(U.Y,U.X)),0);
        const FVector Loc=World(P,Z-7.f-25.f*Death);
        SegmentArt->UpdateInstanceTransform(I,FTransform(Rotation,Loc,FVector(FMath::Max(.02f,1.f-Death))),true,I==BodyInstances-1,true);
        if(SegmentZones.IsValidIndex(I)&&SegmentZones[I])SegmentZones[I]->SetWorldLocation(Loc);
    }
}

void AEmberWraith::UpdateSpecialEffects(float Dt)
{
    using namespace EmberEnemyRules;
    using namespace EmberSegmentPath;
    HitFlash=FMath::Max(0.f,HitFlash-Dt);
    const bool Tell=Attack.State==Phase::Tell&&!bDying,Strike=Attack.State==Phase::Strike&&!bDying;
    const float Progress=Tell?1.f-FMath::Clamp(Attack.Left/CombatSpec().Windup,0.f,1.f):0.f;
    const float Death=bDying?1.f-FMath::Clamp(DeathLeft/.42f,0.f,1.f):0.f;
    if(bDying){Shape->SetRelativeScale3D(FVector(FMath::Max(.02f,1.f-Death)));UpdateSegmentArt(Death);}
    // Keep head/giant hit zones aligned. Only moderate tilt, no fake scaled collider.
    else if(KindId==Giant)Shape->SetRelativeRotation(FRotator(Tell?-Progress*9.f:Strike?12.f:0.f,0,0));
    if(!Tell&&!Strike&&!bDying){HideMarks();return;}
    LastMarkStyle=bDying?FxDeath:Tell?KindId:FxStrike;
    if(MarkInk)MarkInk->SetVectorParameterValue(FName(TEXT("Color")),bDying?FLinearColor(.6f,.14f,.07f):KindId==Centipede?FLinearColor(.9f,.30f,.065f):FLinearColor(.88f,.075f,.032f));
    const FVector P=GetActorLocation();
    const FVector Sideways(-LockedDirection.Y,LockedDirection.X,0);
    for(int I=0;I<Marks.Num();++I){
        auto* C=Marks[I].Get();if(!C)continue;
        C->SetVisibility(true);
        FVector Loc,Scale;FRotator Rot=LockedDirection.Rotation();
        if(bDying){const float A=I*PI/2;Loc=P+FVector(FMath::Cos(A),FMath::Sin(A),.35f)*(65.f+140.f*Death);Scale=FVector(.20f,.13f,.37f)*(1.f-Death);}
        else if(KindId==Centipede){
            // Two lane rails with a clear roughly 2m width; same locked origin and travel as impact.
            const float Sign=I%2?1.f:-1.f;
            const float WarnedLength=SegmentLane.Travel+LaneHalfWidth;
            Loc=World(SegmentLane.Origin,16.f)+LockedDirection*(WarnedLength*(I<2?.25f:.75f))+Sideways*(Sign*LaneHalfWidth);
            Scale=FVector(WarnedLength*.005f,.06f,.045f+Progress*.035f);
        }else{
            // Two warning rays and two outer arc edges for the locked forward fan.
            const float A=(I%2?1.f:-1.f)*(I<2?GiantHalfAngle:GiantHalfAngle*.38f);
            const FVector U=LockedDirection.RotateAngleAxis(A,FVector::UpVector);
            Loc=WarningCenter+U*(I<2?GiantFanRadius*.50f:GiantFanRadius*.93f);
            Loc.Z=16.f;Rot=U.Rotation();Scale=I<2?FVector(GiantFanRadius*.01f,.08f,.055f):FVector(.34f,.65f,.06f+Progress*.04f);
        }
        C->SetWorldLocationAndRotation(Loc,Rot);C->SetWorldScale3D(Scale);
    }
}

void AEmberWraith::TickSpecial(AEmberArenaMode* G,AEmberRunner* Target,float Dt)
{
    using namespace EmberEnemyRules;
    using namespace EmberSegmentPath;
    if(!G||!G->CanPlay()||!Target||Target->Health<=0||!Special())return;
    const auto S=CombatSpec(); const bool Chain=KindId==Centipede;
    const FVector Player=Target->GetActorLocation();const FVector P=GetActorLocation();
    const FVector D=Player-P;const auto Before=Positions(SegmentTrack);
    if(Attack.State==Phase::Pursuit){
        const FVector Dir=D.GetSafeNormal2D();
        const float Current=GetActorRotation().Yaw;
        const float Yaw=Chain?SteerYaw(Current,Dir.Rotation().Yaw,G->Age,Dt):Current+FMath::FindDeltaAngleDegrees(Current,Dir.Rotation().Yaw)*TurnAlpha(Dt,3.8f);
        SetActorRotation(FRotator(0,Yaw,0));
        if(D.Size2D()>S.StopRange){
            // Special pursuit has a hard speed bound, and head-only world sweep.
            MoveSwept((Chain?GetActorForwardVector():Dir)*FMath::Min(float(D.Size2D()-S.StopRange),S.Speed*Dt));
        }
        const FVector Actual=GetActorLocation();const FVector ToPlayer=(Player-Actual).GetSafeNormal2D();
        if(Within((Player-Actual).SizeSquared2D(),Player.Z-Actual.Z,S.Trigger,S.Vertical)){
            const auto Lane=CaptureLane(XY(Actual),XY(ToPlayer));
            if((!Chain||Lane.Valid)&&G->ReserveAttack(false)&&Attack.Begin(S)){
                LockedDirection=ToPlayer.IsNearlyZero()?GetActorForwardVector():ToPlayer;
                SetActorRotation(LockedDirection.Rotation());WarningCenter=Actual;SegmentLane=Lane;LaneTravelled=0;
                G->Cue(Chain?TEXT("Maw"):TEXT("Cinder"),&Actual,.95f);
            }
        }
    }else{
        const float Step=Attack.StrikeStep(Dt);
        if(Chain&&Step>0){
            const float Length=LaneStep(SegmentLane,LaneTravelled,Step);
            MoveSwept(LockedDirection*Length);LaneTravelled+=Length; // blocked travel is spent, never made up
        }
        if(Chain&&SegmentTrack.Append(XY(GetActorLocation()))){
            const auto After=Positions(SegmentTrack);
            // Body and head share one impact; the rail warning is a maximum envelope, not extra AoE.
            if(Step>0&&LaneContains(SegmentLane,XY(Player))&&AnySegmentContact(Before,After,XY(Player),Player.Z-GetActorLocation().Z,LaneHalfWidth*.76f)&&Attack.ConsumeImpact())Target->Hurt(S.Damage,KindId,GetActorLocation());
        }
        const auto Event=Attack.Advance(Dt,S);
        if(!Chain&&Event==Transition::Released&&GiantFanContains(XY(WarningCenter),XY(LockedDirection),XY(Player),Player.Z-WarningCenter.Z)&&Attack.ConsumeImpact())Target->Hurt(S.Damage,KindId,GetActorLocation());
    }
    if(Chain){SegmentTrack.Append(XY(GetActorLocation()));UpdateSegmentArt();}
    // Massive enemies are deliberately resistant to knockback; no stale impulse accumulates.
    PushLeft=FVector::ZeroVector;
    UpdateSpecialEffects(Dt);
}

AEmberWraith* AEmberArenaMode::SpawnSpecial(int32 Kind,const FVector& Position,const FRotator& Facing)
{
    using namespace EmberSegmentPath;
    if(!CanPlay()||BenchmarkCount||!LargeThreatAssets()||ActiveWraiths>=48||(Kind!=Centipede&&Kind!=Giant))return nullptr;
    const bool Chain=Kind==Centipede;
    if(!MeshFits(Chain?CentipedeHead.Get():ColossusMesh.Get(),Kind)||(Chain&&!MeshFits(CentipedeSegment.Get(),-1)))return nullptr;
    int Count=0;for(TActorIterator<AEmberWraith> It(GetWorld());It;++It)Count+=It->KindId==Kind;
    if(Count>=(Chain?MaxCentipedes:MaxGiants))return nullptr;
    FVector At=Position;At.Z=Chain?47.f:205.f;
    const FCollisionQueryParams Params(SCENE_QUERY_STAT(EmberLargeThreatSpawn),false);
    const auto Capsule=FCollisionShape::MakeCapsule(Chain?42.f:100.f,Chain?42.f:200.f);
    if(GetWorld()->OverlapBlockingTestByChannel(At,FQuat::Identity,ECC_Pawn,Capsule,Params))return nullptr;
    if(Chain){
        Track TrialPath;if(!TrialPath.Reset(XY(At),XY(Facing.Vector())))return nullptr;
        for(int I=1;I<Segments;++I)if(GetWorld()->OverlapBlockingTestByChannel(World(TrialPath.Position(I),At.Z),FQuat::Identity,ECC_Pawn,FCollisionShape::MakeSphere(39.f),Params))return nullptr;
    }
    FActorSpawnParameters Spawn;Spawn.SpawnCollisionHandlingOverride=ESpawnActorCollisionHandlingMethod::AlwaysSpawn;
    // Configure after prechecking the real larger capsule; no primitive fallback is admitted.
    auto* E=GetWorld()->SpawnActor<AEmberWraith>(At,Facing,Spawn);
    if(!E)return nullptr;
    if(!E->ConfigureSpecial(Chain?CentipedeHead.Get():ColossusMesh.Get(),CentipedeSegment.Get(),Kind)){E->Destroy();return nullptr;}
    return E;
}

bool AEmberArenaMode::VerifyLargeThreatRuntime(AEmberRunner* Runner)
{
    using namespace EmberSegmentPath;
    using namespace EmberEnemyRules;
    if(!Runner||!LargeThreatAssets())return false;
    const FVector SavedPosition=Runner->GetActorLocation();const float SavedHealth=Runner->Health;
    const auto SavedTrial=Runner->Trial;const float SavedLast=Runner->LastDamage,SavedBearing=Runner->DamageBearing,SavedFlash=Runner->DamageFlash;
    const int32 SavedThreat=Runner->LastThreat,SavedActive=ActiveWraiths,SavedKills=Runner->Kills;
    const auto SavedDirector=Director;
    bool Good=true;
    ActiveWraiths=48;
    Good=SpawnSpecial(Centipede,FVector(0,2000,75),FRotator::ZeroRotator)==nullptr;
    ActiveWraiths=SavedActive;
    auto* SavedSegment=CentipedeSegment.Get();CentipedeSegment=nullptr;
    Good=Good&&SpawnSpecial(Centipede,FVector(0,2000,75),FRotator::ZeroRotator)==nullptr;
    CentipedeSegment=SavedSegment;
    for(int Kind:{Centipede,Giant}){
        if(!Good)break;
        const bool Chain=Kind==Centipede;
        const FVector Origin(Chain?-1100.f:1200.f,1600.f,75.f);
        Runner->SetActorLocation(Origin+FVector(Chain?220.f:300.f,0,35.f),false,nullptr,ETeleportType::TeleportPhysics);
        Runner->Health=SavedHealth;Runner->Trial=SavedTrial;Director={};
        auto* E=SpawnSpecial(Kind,Origin,FRotator::ZeroRotator);
        if(!E){Good=false;break;}
        ++ActiveWraiths;
        if(Chain){
            Good=E->SegmentArt&&E->SegmentArt->GetInstanceCount()==BodyInstances&&E->SegmentZones.Num()==BodyInstances;
            for(int I=0;Good&&I<BodyInstances;++I){
                const auto* Zone=E->SegmentZones[I].Get();if(!Zone){Good=false;break;}
                FHitResult Hit;const FVector Z=Zone->GetComponentLocation();
                Good=GetWorld()->LineTraceSingleByChannel(Hit,Z+FVector(0,0,95),Z-FVector(0,0,4),ECC_Visibility)&&Hit.GetActor()==E&&Hit.GetComponent()==Zone&&!E->IsWeakPoint(Hit);
            }
        }
        E->TickSpecial(this,Runner,.025f);
        Good=Good&&E->Attack.State==Phase::Tell&&E->LastMarkStyle==Kind&&E->Marks.Num()==4;
        const float InitialHP=Runner->Health;
        for(int I=0;Good&&I<100&&E->Attack.State!=Phase::Recovery;++I)E->TickSpecial(this,Runner,.05f);
        Good=Good&&E->Attack.State==Phase::Recovery&&E->Attack.Spent&&Runner->Health<InitialHP&&Runner->LastThreat==Kind;
        const float HurtHP=Runner->Health;
        for(int I=0;I<10;++I)E->TickSpecial(this,Runner,.05f);
        Good=Good&&Runner->Health==HurtHP;
        // Force a second explicit locked windup with the player outside the warned direction.
        // The actual clock/actor impact method must never damage an untelegraphed flank.
        E->Attack.Reset();E->Attack.Begin(E->CombatSpec());E->LockedDirection=FVector::ForwardVector;
        E->WarningCenter=E->GetActorLocation();E->SegmentLane=CaptureLane(XY(E->WarningCenter),{1,0});E->LaneTravelled=0;
        Runner->SetActorLocation(E->GetActorLocation()+FVector(0,250,35),false,nullptr,ETeleportType::TeleportPhysics);
        for(int I=0;I<100&&E->Attack.State!=Phase::Recovery;++I)E->TickSpecial(this,Runner,.05f);
        Good=Good&&E->Attack.State==Phase::Recovery&&!E->Attack.Spent&&Runner->Health==HurtHP;
        const int PriorKills=Runner->Kills;
        Runner->Trial=SavedTrial; // pristine level-one smoke fixture, no draft threshold
        E->ReceivePulse(Runner,1000.f,FVector::ZeroVector);
        E->ReceivePulse(Runner,1000.f,FVector::ZeroVector);
        Good=Good&&!E->Alive()&&Runner->Kills==PriorKills+1;
        for(auto& Z:E->SegmentZones)Good=Good&&Z->GetCollisionEnabled()==ECollisionEnabled::NoCollision;
        E->Destroy();--ActiveWraiths;
        if(!Good)break;
    }
    Runner->SetActorLocation(SavedPosition,false,nullptr,ETeleportType::TeleportPhysics);Runner->Health=SavedHealth;Runner->Trial=SavedTrial;
    Runner->Kills=SavedKills;Runner->LastDamage=SavedLast;Runner->DamageBearing=SavedBearing;Runner->LastThreat=SavedThreat;Runner->DamageFlash=SavedFlash;
    ActiveWraiths=SavedActive;Director=SavedDirector;
    if(Good)UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE LARGE THREATS PASS: two authored actors, eight segment traces same owner, telegraph, one damage cycle, safe flank, one shared kill, death disables all queries"));
    return Good;
}
