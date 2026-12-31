#include "EmberArena.h"
#include "Components/CapsuleComponent.h"
#include "Components/BoxComponent.h"
#include "Components/SphereComponent.h"
#include "Components/StaticMeshComponent.h"
#include "Engine/StaticMesh.h"
#include "Materials/MaterialInstanceDynamic.h"
#include "Engine/World.h"
#include "CollisionShape.h"
#include "EngineUtils.h"

namespace {
using namespace EmberNightmare;
Vec XY(const FVector& V){return {float(V.X),float(V.Y)};}
FVector At(Vec P,float Z){return FVector(P.X,P.Y,Z);}
struct Envelope{const TCHAR* Name;FVector Half;float Radius,HalfHeight,Ground;FVector Weak;};
Envelope Fit(int K){
    switch(K){
    case Bone:return {TEXT("SM_BoneBreaker"),FVector(80,80,110),80,110,115,FVector(-80,0,25)};
    case Mother:return {TEXT("SM_WhisperMother"),FVector(60,68,105),68,105,135,FVector(55,0,20)};
    default:return {TEXT("SM_GraveReaper"),FVector(73,62,42),62,62,67,FVector(65,0,-8)};
    }
}
bool Fits(UStaticMesh* Mesh,int K){
    if(!Mesh||K<Bone||K>Reaper)return false;
    const auto F=Fit(K);const auto B=Mesh->GetBounds();const FVector E=B.BoxExtent;
    return Mesh->GetFName()==FName(F.Name)&&B.Origin.GetAbsMax()<=5&&
        E.X>=F.Half.X*.80&&E.X<=F.Half.X+1&&E.Y>=F.Half.Y*.80&&E.Y<=F.Half.Y+1&&E.Z>=F.Half.Z*.80&&E.Z<=F.Half.Z+1;
}
}

bool AEmberWraith::ConfigureNightmare(UStaticMesh* Mesh,int32 Kind)
{
    using namespace EmberNightmare;
    if(!Fits(Mesh,Kind))return false;
    const auto F=Fit(Kind);KindId=Kind;GroundZ=F.Ground;
    Body->SetCapsuleSize(F.Radius,F.HalfHeight);Body->SetCollisionResponseToChannel(ECC_Visibility,ECR_Ignore);
    Shape->SetStaticMesh(Mesh);Shape->SetRelativeScale3D(FVector::OneVector);
    Shape->SetRelativeLocation(FVector(0,0,Kind==Reaper?-20.f:0.f));
    const auto B=Mesh->GetBounds();Torso->SetRelativeLocation(B.Origin);Torso->SetBoxExtent(B.BoxExtent*FVector(.80,.80,.95));
    Torso->SetCollisionEnabled(ECollisionEnabled::QueryOnly);
    WeakPoint->SetRelativeLocation(F.Weak);WeakPoint->SetSphereRadius(Kind==Bone?19.f:Kind==Mother?17.f:14.f);
    WeakPoint->SetCollisionEnabled(Kind==Reaper?ECollisionEnabled::NoCollision:ECollisionEnabled::QueryOnly);
    RestLocation=Shape->GetRelativeLocation();RestScale=FVector::OneVector;RestRotation=FRotator::ZeroRotator;
    Durability=CombatSpec().Health;if(auto* G=GetWorld()->GetAuthGameMode<AEmberArenaMode>())Durability*=EmberPressure::Vitality(G->Age);
    Attack.Reset();WhisperChannel.Reset();Side=GetUniqueID()%2?1.f:-1.f;
    BuildEffects();return Marks.Num()==4&&MarkInk!=nullptr;
}

float AEmberWraith::FilterNightmareDamage(float Power,const FVector& IncomingFrom,bool bWeak)
{
    using namespace EmberNightmare;
    using namespace EmberEnemyRules;
    if(!std::isfinite(Power)||Power<=0)return 0;
    if(KindId==Bone){
        const float Scale=GuardDamage(XY(GetActorForwardVector()),XY(IncomingFrom),Attack.State,bWeak);
        if(Scale<1.f)InterruptFlash=.20f;
        return Power*Scale;
    }
    if(KindId==Mother&&WhisperChannel.Interrupt(Power,Attack.State)){
        Attack.State=Phase::Recovery;Attack.Left=CombatSpec().Recovery;Attack.Spent=true;InterruptFlash=.45f;
        const FVector P=GetActorLocation();if(auto* G=GetWorld()->GetAuthGameMode<AEmberArenaMode>())G->Cue(TEXT("Impact"),&P,.70f);
    }
    return Power;
}

void AEmberArenaMode::ApplyNightmareStress(AEmberRunner* Runner,float Loss)
{
    if(!Runner||!CanPlay()||Runner->Health<=0||!std::isfinite(Loss)||Loss<=0)return;
    if(bRitual)RitualMind.ApplyPressure(Loss,BellRuntimeLive());
    else Runner->Trial.AddDread(Loss);
}

void AEmberWraith::TickNightmare(AEmberArenaMode* G,AEmberRunner* Target,float Dt)
{
    using namespace EmberNightmare;using namespace EmberEnemyRules;
    if(!G||!G->CanPlay()||!Target||Target->Health<=0||!Nightmare())return;
    Dt=SafeDt(Dt);if(Dt<=0)return;
    const auto S=CombatSpec(); const FVector Player=Target->GetActorLocation();
    FVector P=GetActorLocation();const FVector D=Player-P;const FVector Dir=D.GetSafeNormal2D();
    const bool InAir=P.Z>GroundZ+2.f;
    if(KindId==Reaper&&Attack.State!=Phase::Strike&&InAir){
        // A blocked landing is settled by a real sweep, never teleported through a pawn.
        AddActorWorldOffset(FVector(0,0,-FMath::Min(float(P.Z-GroundZ),260.f*Dt)),true);
        P=GetActorLocation();
    }
    if(Attack.State==Phase::Pursuit){
        const float Current=GetActorRotation().Yaw;
        const float Yaw=Current+FMath::FindDeltaAngleDegrees(Current,Dir.Rotation().Yaw)*TurnAlpha(Dt,KindId==Bone?3.2f:KindId==Mother?5.f:9.f);
        SetActorRotation(FRotator(0,Yaw,0));
        const float Distance=float(D.Size2D());const FVector Tangent(-Dir.Y,Dir.X,0);
        if(KindId==Mother){
            if(Distance>850)MoveSwept(Dir*S.Speed*Dt);
            else if(Distance<650)MoveSwept(-Dir*S.Speed*Dt*.85f);
            else MoveSwept(Tangent*Side*S.Speed*Dt*.45f);
        }else if(Distance>S.StopRange){
            const FVector Approach=KindId==Reaper?(Dir+Tangent*Side*.46f).GetSafeNormal2D():Dir;
            MoveSwept(Approach*FMath::Min(Distance-S.StopRange,S.Speed*Dt));
        }
        const FVector Actual=GetActorLocation();const FVector ToPlayer=(Player-Actual).GetSafeNormal2D();
        if(!InAir&&Within((Player-Actual).SizeSquared2D(),Player.Z-Actual.Z,S.Trigger,S.Vertical)){
            auto Lane=CaptureLeap(XY(Actual),XY(ToPlayer));
            // Commit a landing near the current player rather than always overshooting at close range.
            if(KindId==Reaper){Lane.Travel=FMath::Min(Lane.Travel,float((Player-Actual).Size2D()));Lane.Valid=Lane.Valid&&Lane.Travel>=100.f;}
            if((KindId!=Reaper||Lane.Valid)&&G->ReserveAttack(KindId==Mother)&&Attack.Begin(S)){
                LockedDirection=ToPlayer.IsNearlyZero()?GetActorForwardVector():ToPlayer;SetActorRotation(LockedDirection.Rotation());
                WarningCenter=KindId==Mother?FVector(Player.X,Player.Y,Actual.Z):KindId==Reaper?At(Lane.Origin+Lane.Unit*Lane.Travel,GroundZ):Actual;
                WhisperChannel.Reset();LeapLane=Lane;LeapTravelled=0;InterruptFlash=0;
                G->Cue(KindId==Mother?TEXT("Oracle"):KindId==Bone?TEXT("Cinder"):TEXT("Maw"),&Actual,.8f);
            }
        }
    }else{
        const float Step=Attack.StrikeStep(Dt);
        if(KindId==Mother&&Step>0){
            const float Loss=WhisperChannel.Drain(Step,ChannelContains(XY(WarningCenter),XY(Player),Player.Z-WarningCenter.Z),G->CanPlay());
            G->ApplyNightmareStress(Target,Loss);
        }else if(KindId==Reaper&&Step>0){
            const float Travel=LeapTravel(LeapLane,LeapTravelled,Step);LeapTravelled+=Travel;
            const float Progress=FMath::Clamp(1.f-(Attack.Left-Step)/S.StrikeTime,0.f,1.f);
            const float Lift=LeapElevation(Progress);const float DeltaZ=GroundZ+Lift-float(GetActorLocation().Z);
            AddActorWorldOffset(FVector(0,0,DeltaZ),true);
            MoveSwept(LockedDirection*Travel);
            // One committed landing only. A blocked or shortened leap cannot damage an unwarned location.
            if(Progress>=.9999f){
                const FVector Land=GetActorLocation();
                if(FMath::Abs(Land.Z-GroundZ)<=8&&LandingContains(XY(WarningCenter),XY(Land),XY(Player),Player.Z-Land.Z)&&Attack.ConsumeImpact())
                    Target->Hurt(S.Damage,KindId,Land);
            }
        }
        const auto Event=Attack.Advance(Dt,S);
        if(KindId==Bone&&Event==Transition::Released&&BashContains(XY(WarningCenter),XY(LockedDirection),XY(Player),Player.Z-WarningCenter.Z)&&Attack.ConsumeImpact())Target->Hurt(S.Damage,KindId,GetActorLocation());
        if(Event==Transition::Recovered)Side=-Side;
    }
    PushLeft=FVector::ZeroVector; // fixed telegraphs are not relocated by hits
    UpdateNightmareEffects(Dt);
}

void AEmberWraith::UpdateNightmareEffects(float Dt)
{
    using namespace EmberEnemyRules;using namespace EmberNightmare;
    InterruptFlash=FMath::Max(0.f,InterruptFlash-Dt);HitFlash=FMath::Max(0.f,HitFlash-Dt);
    const bool Tell=Attack.State==Phase::Tell&&!bDying,Strike=Attack.State==Phase::Strike&&!bDying;
    const bool Recovery=Attack.State==Phase::Recovery&&!bDying;
    const float Warn=Tell?1.f-FMath::Clamp(Attack.Left/CombatSpec().Windup,0.f,1.f):0.f;
    const float Death=bDying?1.f-FMath::Clamp(DeathLeft/.42f,0.f,1.f):0.f;
    if(KindId==Reaper&&!bDying){const auto State=Recovery?ECollisionEnabled::QueryOnly:ECollisionEnabled::NoCollision;
        if(WeakPoint->GetCollisionEnabled()!=State)WeakPoint->SetCollisionEnabled(State);}
    if(bDying){Shape->SetRelativeScale3D(FVector(FMath::Max(.02f,1.f-Death)));}
    else if(KindId==Mother){Stride+=Dt*3.f;Shape->SetRelativeLocation(RestLocation+FVector(0,0,5.f*FMath::Sin(Stride)));}
    else if(KindId==Bone)Shape->SetRelativeRotation(FRotator(Tell?-Warn*7.f:Strike?10.f:0.f,0,0));
    else Shape->SetRelativeRotation(FRotator(Strike?-9.f:Recovery?12.f:0.f,0,0));
    // Reused real mesh marks, no extra lights or per-frame allocations.
    const bool Interrupted=KindId==Mother&&InterruptFlash>0;
    const bool Guarded=KindId==Bone&&InterruptFlash>0&&!Tell&&!Strike;
    const bool Exposed=KindId==Reaper&&Recovery;
    if(!Tell&&!Strike&&!bDying&&!Interrupted&&!Exposed&&!Guarded){HideMarks();return;}
    LastMarkStyle=bDying?FxDeath:Tell?KindId:Strike?FxStrike:FxHit;
    if(MarkInk)MarkInk->SetVectorParameterValue(FName(TEXT("Color")),Interrupted?FLinearColor(.12f,.62f,.72f):Guarded?FLinearColor(.32f,.52f,.62f):Exposed?FLinearColor(.75f,.48f,.12f):KindId==Mother?FLinearColor(.48f,.18f,.76f):FLinearColor(.9f,.24f,.06f));
    const FVector P=GetActorLocation();
    for(int I=0;I<Marks.Num();++I){
        auto* C=Marks[I].Get();if(!C)continue;C->SetVisibility(true);
        FVector Loc=P,Scale(.11f);FRotator Rot=LockedDirection.Rotation();
        const float A=I*PI/2.f;const FVector R(FMath::Cos(A),FMath::Sin(A),0);
        if(bDying){Loc=P+R*(45.f+110.f*Death)+FVector(0,0,24.f);Scale=FVector(.18f,.09f,.27f)*(1.f-Death);}
        else if(Guarded){Loc=P+GetActorForwardVector()*86.f+GetActorRightVector()*(I%2?34.f:-34.f)+FVector(0,0,I<2?24.f:62.f);Scale=FVector(.06f,.13f,.19f);}
        else if(Interrupted||Exposed){Loc=WeakPoint->GetComponentLocation()+R*22.f;Scale=FVector(.06f,.06f,.15f);}
        else if(KindId==Mother){Loc=WarningCenter+R*ChannelRadius;Loc.Z=16.f;Scale=FVector(.17f,.17f,.12f+Warn*.22f);}
        else if(KindId==Bone){
            const float Angle=(I%2?1.f:-1.f)*(I<2?60.f:24.f);const FVector U=LockedDirection.RotateAngleAxis(Angle,FVector::UpVector);
            Loc=WarningCenter+U*(I<2?135.f:245.f);Loc.Z=16;Rot=U.Rotation();Scale=I<2?FVector(2.7f,.06f,.05f):FVector(.25f,.53f,.09f);
        }else{
            // Two narrow route rails, then two prominent landing edges. Only
            // landing damages; the route itself remains a traversal warning.
            const FVector Sideways(-LockedDirection.Y,LockedDirection.X,0);
            const float Sign=I%2?1.f:-1.f;
            if(I<2){Loc=At(LeapLane.Origin,16.f)+LockedDirection*(LeapLane.Travel*.5f)+Sideways*(Sign*54.f);
                Scale=FVector(LeapLane.Travel*.01f,.045f,.055f);}
            else {Loc=WarningCenter+Sideways*(Sign*LeapRadius);Loc.Z=16;Scale=FVector(.36f,.18f,.18f+Warn*.18f);}
        }
        C->SetWorldLocationAndRotation(Loc,Rot);C->SetWorldScale3D(Scale);
    }
}

AEmberWraith* AEmberArenaMode::SpawnNightmare(int32 Kind,const FVector& Pos,const FRotator& Facing)
{
    using namespace EmberNightmare;
    if(!CanPlay()||BenchmarkCount||!NightmareAssets()||ActiveWraiths>=48||Kind<Bone||Kind>Reaper)return nullptr;
    UStaticMesh* Mesh=Kind==Bone?BoneMesh.Get():Kind==Mother?MotherMesh.Get():ReaperMesh.Get();if(!Fits(Mesh,Kind))return nullptr;
    int Count=0;for(TActorIterator<AEmberWraith> It(GetWorld());It;++It)Count+=It->KindId==Kind;
    if(Count>=Cap(Kind))return nullptr;
    const auto F=Fit(Kind);FVector P=Pos;P.Z=F.Ground;
    if(!EmberSegmentPath::InBounds(XY(P)))return nullptr;
    const FCollisionQueryParams Params(SCENE_QUERY_STAT(EmberNightmareSpawn),false);
    if(GetWorld()->OverlapBlockingTestByChannel(P,FQuat::Identity,ECC_Pawn,FCollisionShape::MakeCapsule(F.Radius,F.HalfHeight),Params))return nullptr;
    FActorSpawnParameters Spawn;Spawn.SpawnCollisionHandlingOverride=ESpawnActorCollisionHandlingMethod::AlwaysSpawn;
    auto* E=GetWorld()->SpawnActor<AEmberWraith>(P,Facing,Spawn);
    if(!E)return nullptr;if(!E->ConfigureNightmare(Mesh,Kind)){E->Destroy();return nullptr;}return E;
}

bool AEmberArenaMode::VerifyNightmareRuntime(AEmberRunner* Runner)
{
    using namespace EmberNightmare;using namespace EmberEnemyRules;
    if(!Runner||!NightmareAssets()||bRitual)return false;
    const FVector Original=Runner->GetActorLocation();const float HP=Runner->Health,Flash=Runner->DamageFlash,Damage=Runner->LastDamage,Bearing=Runner->DamageBearing;
    const int32 Kills=Runner->Kills,Threat=Runner->LastThreat,SavedActive=ActiveWraiths;const auto Trial=Runner->Trial;const auto SavedDirector=Director;
    bool Good=true;
    ActiveWraiths=48;Good=SpawnNightmare(Bone,FVector(0,-2000,75),FRotator::ZeroRotator)==nullptr;ActiveWraiths=SavedActive;
    auto* SavedMother=MotherMesh.Get();MotherMesh=nullptr;Good=Good&&SpawnNightmare(Mother,FVector(0,-2000,75),FRotator::ZeroRotator)==nullptr;MotherMesh=SavedMother;
    for(int K:{Bone,Mother,Reaper}){
        if(!Good)break;
        Runner->Trial=Trial;Runner->Trial.Dread=0;Runner->Health=HP;Director={};
        const FVector P(K==Bone?-1400.f:K==Mother?0.f:1400.f,-1500.f,75.f);
        const FVector Player=P+FVector(K==Bone?200.f:K==Mother?750.f:390.f,0,35.f);
        Runner->SetActorLocation(Player,false,nullptr,ETeleportType::TeleportPhysics);
        auto* E=SpawnNightmare(K,P,FRotator::ZeroRotator);if(!E){Good=false;break;}++ActiveWraiths;
        Good=E->Alive()&&E->Shape->GetStaticMesh()!=nullptr&&E->KindId==K;
        auto ProbeWeak=[&](){
            // Trace the authored local marker along the real posed mesh axis.
            const FVector W=E->WeakPoint->GetComponentLocation();
            const FVector Axis=E->Shape->GetForwardVector()*(K==Bone?-1.f:1.f);
            FHitResult Hit,Miss;
            const bool Center=GetWorld()->LineTraceSingleByChannel(Hit,W+Axis*80.f,W-Axis*5.f,ECC_Visibility)&&Hit.GetActor()==E&&E->IsWeakPoint(Hit);
            const FVector Off=W+E->Shape->GetRightVector()*(E->WeakPoint->GetScaledSphereRadius()+4.f);
            GetWorld()->LineTraceSingleByChannel(Miss,Off+Axis*80.f,Off-Axis*5.f,ECC_Visibility);
            return Center&&!E->IsWeakPoint(Miss);
        };
        if(K==Bone){
            const float Before=E->Durability;E->ReceivePulse(nullptr,2.f,FVector(-40,0,0));const float Guard=Before-E->Durability;
            const float Mid=E->Durability;E->ReceivePulse(nullptr,2.f,FVector(40,0,0));Good=Good&&FMath::IsNearlyEqual(Guard,.7f,.001f)&&FMath::IsNearlyEqual(Mid-E->Durability,2.f,.001f);
            Good=Good&&ProbeWeak();
        }else if(K==Mother)Good=Good&&ProbeWeak();
        else Good=Good&&E->WeakPoint->GetCollisionEnabled()==ECollisionEnabled::NoCollision;
        E->TickNightmare(this,Runner,.025f);Good=Good&&E->Attack.State==Phase::Tell&&E->LastMarkStyle==K;
        const float BeforeHP=Runner->Health,BeforeDread=Runner->Trial.Dread;
        // The leap target can step just inside the landing ring without body blocking its descent.
        if(K==Reaper)Runner->SetActorLocation(E->WarningCenter+FVector(0,110,43),false,nullptr,ETeleportType::TeleportPhysics);
        float MaximumZ=float(E->GetActorLocation().Z);
        for(int I=0;Good&&I<200&&E->Attack.State!=Phase::Recovery;++I){E->TickNightmare(this,Runner,.05f);MaximumZ=FMath::Max(MaximumZ,float(E->GetActorLocation().Z));}
        Good=Good&&E->Attack.State==Phase::Recovery;
        if(K==Mother){
            Good=Good&&Runner->Health==BeforeHP&&Runner->Trial.Dread>BeforeDread&&Runner->Trial.Dread-BeforeDread<=ChannelMax+.01f;
            E->Attack.Reset();E->Attack.Begin(E->CombatSpec());E->WhisperChannel.Reset();E->WarningCenter=Runner->GetActorLocation();
            // Escape the actual fixed zone while channel releases; verify no drain.
            const FVector ChannelPos=E->WarningCenter;const float AwayDread=Runner->Trial.Dread;
            Runner->SetActorLocation(ChannelPos+FVector(0,ChannelRadius+85,0),false,nullptr,ETeleportType::TeleportPhysics);
            for(int I=0;I<30;++I)E->TickNightmare(this,Runner,.05f);
            Good=Good&&E->Attack.State==Phase::Strike&&Runner->Trial.Dread==AwayDread;
            Runner->SetActorLocation(ChannelPos,false,nullptr,ETeleportType::TeleportPhysics);
            const float Stable=Runner->Trial.Dread;E->ReceivePulse(nullptr,3.f,FVector::ZeroVector);Good=Good&&E->WhisperChannel.Broken&&E->Attack.State==Phase::Recovery;
            for(int I=0;I<10;++I)E->TickNightmare(this,Runner,.05f);Good=Good&&Runner->Trial.Dread==Stable&&Runner->Health==BeforeHP;
        }else{
            Good=Good&&E->Attack.Spent&&Runner->Health<BeforeHP&&Runner->LastThreat==K;
            const float Stable=Runner->Health;for(int I=0;I<10;++I)E->TickNightmare(this,Runner,.05f);Good=Good&&Runner->Health==Stable;
            if(K==Reaper)Good=Good&&E->WeakPoint->GetCollisionEnabled()==ECollisionEnabled::QueryOnly&&ProbeWeak()&&MaximumZ>E->GroundZ+45.f&&FMath::Abs(E->GetActorLocation().Z-E->GroundZ)<8.f;
        }
        const int Prior=Runner->Kills;Runner->Trial=Trial;
        E->ReceivePulse(Runner,999.f,FVector::ZeroVector,true);E->ReceivePulse(Runner,999.f,FVector::ZeroVector,true);
        Good=Good&&!E->Alive()&&Runner->Kills==Prior+1&&E->WeakPoint->GetCollisionEnabled()==ECollisionEnabled::NoCollision;
        E->Destroy();--ActiveWraiths;
    }
    Runner->SetActorLocation(Original,false,nullptr,ETeleportType::TeleportPhysics);Runner->Health=HP;Runner->Trial=Trial;Runner->Kills=Kills;Runner->DamageFlash=Flash;Runner->LastDamage=Damage;Runner->DamageBearing=Bearing;Runner->LastThreat=Threat;ActiveWraiths=SavedActive;Director=SavedDirector;
    if(Good)UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE NIGHTMARE PASS: guard and rear weak trace, real Dread channel and interruption, swept leap landing and recovery joint, one shared kill"));return Good;
}
