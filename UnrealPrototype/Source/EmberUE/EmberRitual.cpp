#include "EmberArena.h"
#include "Components/StaticMeshComponent.h"
#include "Engine/StaticMesh.h"
#include "Engine/World.h"
#include "GameFramework/PlayerController.h"
#include "Materials/MaterialInterface.h"
#include "Materials/MaterialInstanceDynamic.h"
#include "EngineUtils.h"
#include "HAL/PlatformTime.h"
#include "Misc/CommandLine.h"
#include "Misc/Parse.h"
using EmberEclipse::Gate;
using EmberEclipse::Phase;
using EmberEclipse::Event;

void AEmberWraith::DesignateRitualGate(Gate RitualRole){
    if(RitualRole==Gate::None||GateRole!=Gate::None||!Alive())return;
    const float Before=CombatSpec().Health;GateRole=RitualRole;Durability*=CombatSpec().Health/Before;
    // Same physical collider and animated shot zones. Higher durability and
    // explicitly longer/larger telegraph, not a cosmetic boss or instant death.
    if(MarkInk)MarkInk->SetVectorParameterValue(TEXT("Color"),FLinearColor(1.f,.12f,.06f)*4.f);
}
void AEmberArenaMode::ResetRitual(){
    ResetBellEye();
    if(RitualSeal){RitualSeal->DestroyComponent();RitualSeal=nullptr;}
    RitualEnemy.Reset();SealHold=0;SealStage=0;SealIndex=-1;RitualSerial=0;
    RitualSeed=bRitual?uint32(FPlatformTime::Cycles()):0;Ritual=EmberEclipse::Ritual(RitualSeed);ResetRitualMind();
}
void AEmberArenaMode::RecordRitualDefeat(AEmberWraith* Enemy){
    if(!bRitual||!CanPlay()||!Enemy)return;
    const Gate RitualRole=Enemy->RitualGate();
    if(RitualRole!=Gate::None){if(RitualEnemy.Get()!=Enemy||!Enemy->ConsumeRitualDefeat())return;
        Ritual.Report(Ritual.Stage(),++RitualSerial,RitualRole==Gate::Boss?Event::Boss:Event::Miniboss);}
    else if(Enemy->ConsumeRitualDefeat())Ritual.Report(Ritual.Stage(),++RitualSerial,Event::Kill);
}
bool AEmberArenaMode::SpawnRitualGate(){
    if(!Ritual.NeedsGate()||RitualEnemy.IsValid())return false;
    auto* PC=GetWorld()->GetFirstPlayerController();APawn* Pawn=PC?PC->GetPawn():nullptr;if(!Pawn)return false;
    int32 AliveCount=0;for(TActorIterator<AEmberWraith> It(GetWorld());It;++It)++AliveCount;
    if(AliveCount>=EmberPressure::HordeCap(Age))return false;
    const Gate RitualRole=EmberEclipse::Goal(Ritual.Stage()).GateKind;const int32 Kind=EmberRitualBridge::Archetype(RitualRole);
    if(!EnemyMeshes.IsValidIndex(Kind)||!EnemyMeshes[Kind])return false;
    for(int32 Try=0;Try<12;++Try){
        const float A=FMath::DegreesToRadians(float((SpawnNumber++*137)%360));const FVector L(FMath::Cos(A)*2900.f,FMath::Sin(A)*2900.f,75.f);
        if(FVector::Dist2D(L,Pawn->GetActorLocation())<1200.f)continue;
        FActorSpawnParameters Params;Params.SpawnCollisionHandlingOverride=ESpawnActorCollisionHandlingMethod::DontSpawnIfColliding;
        if(auto* Enemy=GetWorld()->SpawnActor<AEmberWraith>(L,FRotator::ZeroRotator,Params)){
            Enemy->Configure(EnemyMeshes[Kind].Get(),Kind);Enemy->DesignateRitualGate(RitualRole);
            if(!Ritual.GateSpawned(Ritual.Stage(),RitualRole)){Enemy->Destroy();return false;}
            RitualEnemy=Enemy;++ActiveWraiths;Cue(TEXT("Surge"),&L,.8f);return true;
        }
    }
    return false;
}
void AEmberArenaMode::UpdateRitual(AEmberRunner* Runner,float Dt){
    if(!bRitual||!Runner||!CanPlay())return;
    UpdateRitualMind(Runner,Dt);
    UpdateBellEye(Runner,Dt);
    Ritual.Tick(Dt,true);
    if(Ritual.State()==Phase::Active){
        const auto Goal=EmberEclipse::Goal(Ritual.Stage());
        if(Ritual.StageSeals()<Goal.Seals){
            const int32 Index=Ritual.StageSeals();
            if(!RitualSeal){
                auto* Mesh=LoadObject<UStaticMesh>(nullptr,TEXT("/Engine/BasicShapes/Cylinder.Cylinder"));
                if(Mesh){RitualSeal=NewObject<UStaticMeshComponent>(this);AddInstanceComponent(RitualSeal);RitualSeal->SetStaticMesh(Mesh);RitualSeal->SetMobility(EComponentMobility::Movable);RitualSeal->SetCanEverAffectNavigation(false);RitualSeal->SetCollisionEnabled(ECollisionEnabled::NoCollision);RitualSeal->SetGenerateOverlapEvents(false);RitualSeal->SetHiddenInGame(false);RitualSeal->SetCastShadow(false);RitualSeal->RegisterComponent();
                    if(auto* Mat=LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/Ember/Materials/M_EmberRadiance.M_EmberRadiance"))){auto* Ink=UMaterialInstanceDynamic::Create(Mat,RitualSeal);Ink->SetVectorParameterValue(TEXT("Color"),FLinearColor(.35f,.83f,.72f)*2.f);RitualSeal->SetMaterial(0,Ink);}
                    RitualSeal->SetWorldScale3D(FVector(2.6f,2.6f,.06f));}
            }
            if(RitualSeal){
                if(SealStage!=Ritual.Stage()||SealIndex!=Index){const float A=FMath::DegreesToRadians(float((EmberEclipse::Mix(RitualSeed+Ritual.Stage()*91u)%360+Index*97)%360));SealPosition=FVector(FMath::Cos(A)*1200.f,FMath::Sin(A)*1200.f,8.f);SealStage=Ritual.Stage();SealIndex=Index;SealHold=0;RitualSeal->SetWorldLocation(SealPosition);}
                RitualSeal->SetVisibility(true);
                const FVector Player=Runner->GetActorLocation();
                if(FVector::Dist2D(Player,SealPosition)<145.f&&FMath::Abs(Player.Z-SealPosition.Z)<165.f)SealHold+=EmberEnemyRules::SafeDt(Dt);else SealHold=0;
                if(SealHold>=1.2f){if(Ritual.Report(Ritual.Stage(),++RitualSerial,Event::Seal)){BellEye.CreditSeal(SealStage,SealIndex);Cue(TEXT("Surge"),&SealPosition,.6f);}SealHold=0;RitualSeal->SetVisibility(false);}
            }
        }else if(RitualSeal)RitualSeal->SetVisibility(false);
    }
    if(Ritual.NeedsGate())SpawnRitualGate();
    if(Ritual.State()==Phase::Urn){if(RitualSeal)RitualSeal->SetVisibility(false);Flow.Page=EmberFlow::Screen::RitualUrn;Flow.Selected=0;ApplyFlowInput(Runner);}
}
bool AEmberArenaMode::ChooseRitual(AEmberRunner* Runner,int32 Index){
    if(!bRitual||!Runner||Runner->Health<=0||Ritual.State()!=Phase::Urn||Index<0||Index>=3)return false;
    const auto Risk=Ritual.Offer()[Index];auto Trial=Runner->Trial;float Health=Runner->Health;
    if(!EmberRitualBridge::ApplyPact(Trial,Health,Risk)||!Ritual.ChooseUrn(Index))return false;
    Runner->Trial=Trial;Runner->Health=Health;
    if(Ritual.State()==Phase::Cleared)BankBookRun();
    Flow.Page=Ritual.State()==Phase::Cleared?EmberFlow::Screen::RitualCleared:EmberFlow::Screen::Running;Flow.Selected=0;ApplyFlowInput(Runner);Cue(TEXT("Surge"),nullptr,.7f);return true;
}
FString AEmberArenaMode::RitualNotice()const{
    if(!bRitual)return FString();
    if(Ritual.State()==Phase::Endless)return TEXT("RYTUAŁ UKOŃCZONY / ENDLESS");
    if(Ritual.State()==Phase::Cleared||Ritual.State()==Phase::Failed)return FString::Printf(TEXT("ETAPY UKOŃCZONE %d/5"),Ritual.Completed());
    if(Ritual.State()==Phase::Urn)return FString::Printf(TEXT("ETAP %d/5 UKOŃCZONY / WYBIERZ PAKT"),Ritual.Stage());
    if(Ritual.State()==Phase::AwaitGate){const TCHAR* Label=Ritual.Stage()==3?TEXT("STRAŻNIK DZWONU"):TEXT("WŁADCA ZAĆMIENIA");return RitualEnemy.IsValid()?FString::Printf(TEXT("%s / PŻ %.1f"),Label,RitualEnemy->RemainingDurability()):FString::Printf(TEXT("%s / OCZEKUJE NA WEJŚCIE"),Label);}
    const auto G=EmberEclipse::Goal(Ritual.Stage());
    FString Guide;
    if(RitualSeal&&SealStage==Ritual.Stage()&&Ritual.StageSeals()<G.Seals&&FlowRunner.IsValid()){
        const auto* Player=FlowRunner.Get();const FVector D=SealPosition-Player->GetActorLocation();
        const float Facing=Player->GetControlRotation().Yaw;const float Turn=FMath::FindDeltaAngleDegrees(Facing,D.Rotation().Yaw);
        Guide=SealHold>0?FString::Printf(TEXT(" / TRZYMAJ %.1fs"),FMath::Max(0.f,1.2f-SealHold)):
            FString::Printf(TEXT(" / %dm %+.0f°"),FMath::RoundToInt32(D.Size2D()/100.f),Turn);
    }
    return FString::Printf(TEXT("%d/5 | %ds | POK. %d/%d | PIECZ. %d/%d%s"),Ritual.Stage(),int32(FMath::Max(0,FMath::CeilToInt(G.Seconds-Ritual.Elapsed()))),Ritual.StageKills(),G.Kills,Ritual.StageSeals(),G.Seals,*Guide);
}

bool AEmberArenaMode::VerifyRitualRuntime(AEmberRunner* Runner){
    if(!bNativeSmoke||!Runner||Flow.Page!=EmberFlow::Screen::Main)return false;
    using namespace EmberFlow;
    HandleMenu(Command::StartRitual);if(Flow.Page!=Screen::Calling||!bRitual)return false;MenuConfirm();
    if(!CanPlay()||Ritual.Stage()!=1)return false;
    const bool BookSmoke=FParse::Param(FCommandLine::Get(),TEXT("EmberBookSmoke"));
    if(BookSmoke&&!VerifyBookDeath(Runner))return false;
    if(FParse::Param(FCommandLine::Get(),TEXT("EmberMindSmoke"))&&!VerifyRitualMindRuntime(Runner))return false;
    SpawnWraith();AEmberWraith* Normal=nullptr;for(TActorIterator<AEmberWraith> It(GetWorld());It;++It){Normal=*It;break;}
    if(!Normal)return false;
    Normal->ReceivePulse(Runner,999.f,FVector::ZeroVector);Normal->ReceivePulse(Runner,999.f,FVector::ZeroVector);RecordRitualDefeat(Normal);
    if(Ritual.StageKills()!=1||Runner->Kills!=1)return false;
    // Test-only preparation of elapsed goals; actual kills and actor gate
    // callbacks below verify integration without waiting 16 minutes in smoke.
    auto AdvanceGoals=[&](){const auto Spec=EmberEclipse::Goal(Ritual.Stage());
        while(Ritual.StageKills()<Spec.Kills)if(!Ritual.Report(Ritual.Stage(),++RitualSerial,Event::Kill))return false;
        while(Ritual.StageSeals()<Spec.Seals)if(!Ritual.Report(Ritual.Stage(),++RitualSerial,Event::Seal))return false;
        for(int32 I=0;I<Spec.Seconds*10;++I)Ritual.Tick(.1,true);return true;};
    auto Choose=[&](){UpdateRitual(Runner,.01f);if(Flow.Page!=Screen::RitualUrn)return false;const auto Gift=EmberRitualBridge::Effect(Ritual.Offer()[0]).Gift;const int32 Prior=Runner->Trial.Rank(Gift);MenuConfirm();return Runner->Trial.Rank(Gift)==Prior+1&&!ChooseRitual(Runner,0)&&Runner->Trial.Rank(Gift)==Prior+1;};
    if(!AdvanceGoals()||!Choose()||Ritual.Stage()!=2||!CanPlay())return false;
    if(FParse::Param(FCommandLine::Get(),TEXT("EmberBellEyeSmoke"))){const auto Prior=Runner->Form;Runner->SwitchFocus();if(BellEye.Charges()!=0||BellEye.Current()!=EmberBellEye::Phase::Idle||Runner->Form!=Prior)return false;}
    UpdateRitual(Runner,.01f);if(!RitualSeal||RitualSeal->GetCollisionEnabled()!=ECollisionEnabled::NoCollision)return false;
    const FVector SavePosition=Runner->GetActorLocation();Runner->SetActorLocation(SealPosition+FVector(0,0,85),false);
    for(int I=0;I<13;++I)UpdateRitual(Runner,.1f);
    Runner->SetActorLocation(SavePosition,false);
    if(Ritual.StageSeals()!=1)return false;
    if((FParse::Param(FCommandLine::Get(),TEXT("EmberBellEyeSmoke"))||FParse::Param(FCommandLine::Get(),TEXT("EmberMindSmoke")))&&!VerifyBellEyeRuntime(Runner))return false;
    if(!AdvanceGoals()||!Choose()||Ritual.Stage()!=3)return false;
    auto GateCase=[&](Gate RitualRole){
        if(!AdvanceGoals()||!Ritual.NeedsGate()||!SpawnRitualGate())return false;
        auto* Enemy=RitualEnemy.Get();if(!Enemy||Enemy->RitualGate()!=RitualRole||Enemy->RemainingDurability()<10.f)return false;
        const auto Prior=Ritual.Bosses();Enemy->ReceivePulse(Runner,999.f,FVector::ZeroVector);Enemy->ReceivePulse(Runner,999.f,FVector::ZeroVector);RecordRitualDefeat(Enemy);
        if(Ritual.Bosses()!=Prior+1||Ritual.State()!=Phase::Urn)return false;
        if(Flow.Page==Screen::Draft)MenuConfirm();return Choose();
    };
    if(!GateCase(Gate::Miniboss)||Ritual.Stage()!=4||!AdvanceGoals()||!Choose()||Ritual.Stage()!=5)return false;
    // In production the dead miniboss is destroyed by its ordinary death tick.
    // The compressed fixture has not ticked actors; remove the prior corpse.
    if(RitualEnemy.IsValid())RitualEnemy->Destroy();
    RitualEnemy.Reset();
    if(!GateCase(Gate::Boss)||Ritual.State()!=Phase::Cleared||Flow.Page!=Screen::RitualCleared)return false;
    if(BookSmoke&&!VerifyBookClear())return false;
    HandleMenu(Command::EnterEndless);if(!CanPlay()||Ritual.State()!=Phase::Endless)return false;
    HandleMenu(Command::Finish);HandleMenu(Command::MainMenu);
    if(Flow.Page!=Screen::Main||bRitual||RitualSeal||RitualEnemy.IsValid()||Ritual.Completed()!=0||Runner->Kills!=0||BellEye.Charges()!=0||BellEye.Current()!=EmberBellEye::Phase::Idle||RitualMagicMultiplier()!=1.f||RitualMind.Sanity()!=100||RitualMind.Trials()!=0)return false;
    if(BookSmoke&&!FinishBookSmoke())return false;
    UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE RITUAL PASS: fixture goals, real actor kill/duplicate rejection, seal capture, two real gate defeats, pacts, Endless and reset"));return true;
}
