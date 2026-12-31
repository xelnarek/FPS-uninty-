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
    ResetBellEye();PactHunt.Reset();
    if(RitualSeal){RitualSeal->DestroyComponent();RitualSeal=nullptr;}
    RitualEnemy.Reset();SealHold=0;SealStage=0;SealIndex=-1;RitualSerial=0;
    RitualSeed=bRitual?uint32(FPlatformTime::Cycles()):0;Ritual=EmberEclipse::Ritual(RitualSeed);ResetRitualMind();
}
float AEmberArenaMode::RitualPactIncomingMultiplier()const{
    return bRitual&&CanPlay()?EmberRitualBridge::Rules(Ritual.ActiveRisk()).Incoming:1.f;
}
EmberEclipse::Risk AEmberArenaMode::RecordRitualDefeat(AEmberWraith* Enemy){
    using R=EmberEclipse::Risk;
    if(!bRitual||!CanPlay()||!Enemy)return R::Count;
    const auto Pact=Ritual.ActiveRisk();const int32 Stage=Ritual.Stage();
    const Gate RitualRole=Enemy->RitualGate();
    if(RitualRole!=Gate::None&&RitualEnemy.Get()!=Enemy)return R::Count;
    if(!Enemy->ConsumeRitualDefeat())return R::Count;
    const auto Serial=++RitualSerial;
    const auto EventKind=RitualRole==Gate::None?Event::Kill:RitualRole==Gate::Boss?Event::Boss:Event::Miniboss;
    if(!Ritual.Report(Stage,Serial,EventKind))return R::Count;
    // Only the accepted, actual actor defeat can progress the Hunt. A serial
    // is consumed even if far away or full, so no replay or invisible bank.
    if(auto* Player=FlowRunner.Get()){
        const FVector P=Enemy->GetActorLocation();const double Distance=FVector::Dist(P,Player->GetActorLocation());
        if(PactHunt.Defeat(Stage,Pact,Serial,Distance,BellEye.Charges())&&BellEye.CreditHunt())Cue(TEXT("Surge"),&P,.45f);
    }
    return Pact;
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
bool AEmberArenaMode::AcceptRitualSeal(AEmberRunner* Runner,int32 Stage,int32 Index,uint64 Serial){
    if(!bRitual||!Runner||!CanPlay()||Runner->Health<=0||Ritual.State()!=Phase::Active||
        Stage!=Ritual.Stage()||Index!=Ritual.StageSeals()||Index>=EmberEclipse::Goal(Stage).Seals)return false;
    const bool SealCharge=EmberRitualBridge::Rules(Ritual.ActiveRisk()).SealCharge;
    if(!Ritual.Report(Stage,Serial,Event::Seal))return false;
    if(SealCharge)BellEye.CreditSeal(Stage,Index);
    // Hunt changes only optional Bell charging, never mandatory seal or Echo.
    // Ritual seed-derived choice stream does not perturb enemy/combat RNG.
    const auto Roll=EmberEclipse::Mix(RitualSeed^uint32(Ritual.Sealed()*0x9e3779b9u));
    const bool Credited=Runner->Trial.CreditSealEcho(int32(Ritual.Sealed()),Roll);
    Cue(TEXT("Surge"),&SealPosition,.6f);
    if(Credited&&Runner->Trial.Choosing)HandleMenu(EmberFlow::Command::LevelUp);
    return true;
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
                if(SealHold>=1.2f){
                    AcceptRitualSeal(Runner,SealStage,SealIndex,++RitualSerial);
                    SealHold=0;RitualSeal->SetVisibility(false);
                    // A seal can complete both a draft and a stage. Resolve the
                    // gift first; the unchanged Urn phase opens on the next live tick.
                    if(!CanPlay())return;
                }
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
    // New stage or final urn: never stack the previous stage's Hunt counter.
    PactHunt.Reset(Ritual.State()==Phase::Active?Ritual.Stage():0);
    if(Ritual.State()==Phase::Cleared)BankBookRun();
    Flow.Page=Ritual.State()==Phase::Cleared?EmberFlow::Screen::RitualCleared:EmberFlow::Screen::Running;Flow.Selected=0;ApplyFlowInput(Runner);Cue(TEXT("Surge"),nullptr,.7f);return true;
}
FString AEmberArenaMode::PactNotice()const{
    if(!bRitual)return FString();
    using K=EmberEclipse::PactKind;
    switch(EmberEclipse::Kind(Ritual.ActiveRisk())){
        case K::Blood:return TEXT("PAKT KRWI  |  +3 PŻ/ZAB.  ·  RANY +20%");
        case K::Cinder:return TEXT("CZARNY ŻAR  |  MOC +20% POZA APO  ·  ODN. POCZ. W ŚW. −40%");
        case K::Hunt:return BellEye.Charges()==EmberBellEye::MaxCharges?FString(TEXT("DZWON ŁOWCY  |  PEŁNY  ·  PIECZ. BEZ ŁAD.  ·  RANY +10%")):FString::Printf(TEXT("DZWON ŁOWCY  |  ZAB. DO 6M %d/4  ·  RANY +10%%"),PactHunt.Progress());
        default:return FString();
    }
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
    using K=EmberEclipse::PactKind;
    auto Choose=[&](K Kind){
        UpdateRitual(Runner,.01f);if(Flow.Page!=Screen::RitualUrn)return false;
        int32 Index=-1;const auto Offer=Ritual.Offer();
        for(int32 I=0;I<3;++I)if(EmberEclipse::Kind(Offer[I])==Kind)Index=I;
        if(Index<0)return false;Flow.Selected=Index;const auto Gift=EmberRitualBridge::Effect(Offer[Index]).Gift;
        const int32 Prior=Runner->Trial.Rank(Gift);const auto MasteryBefore=Runner->WeaponMastery.Ranks;
        const auto ArmamentBefore=Runner->Armament;MenuConfirm();
        const auto Active=Ritual.State()==Phase::Cleared?K::None:Kind;
        // Urn gifts raise the displayed Trial rank, not the accepted-Draft-only relic mastery.
        return Runner->Trial.Rank(Gift)==Prior+1&&!ChooseRitual(Runner,Index)&&Runner->Trial.Rank(Gift)==Prior+1&&
            Runner->WeaponMastery.Ranks==MasteryBefore&&Runner->Armament==ArmamentBefore&&EmberEclipse::Kind(Ritual.ActiveRisk())==Active;
    };
    if(!AdvanceGoals()||!Choose(K::Blood)||Ritual.Stage()!=2||!CanPlay()||RitualPactIncomingMultiplier()!=1.20f)return false;
    // Blood's cost passes through actual enemy-source Hurt, while the reward
    // passes through a real actor defeat and is capped after ordinary leech.
    const float SavedDread=Runner->Trial.Dread;Runner->Trial.Dread=0.f;Runner->Health=Runner->Trial.MaxHP()*.5f;
    const float BeforeHit=Runner->Health;Runner->Hurt(10.f,0,Runner->GetActorLocation());
    if(!FMath::IsNearlyEqual(BeforeHit-Runner->Health,12.f,.001f))return false;
    Runner->Trial.Dread=SavedDread;SpawnWraith();AEmberWraith* BloodFoe=nullptr;
    for(TActorIterator<AEmberWraith> It(GetWorld());It;++It)if(It->Alive()&&It->RitualGate()==Gate::None){BloodFoe=*It;break;}
    if(!BloodFoe)return false;
    const float Want=EmberRitualBridge::HealAfterDefeat(Runner->Trial.HealedAfterKill(Runner->Health),Runner->Trial.MaxHP(),Ritual.ActiveRisk());
    BloodFoe->ReceivePulse(Runner,999.f,FVector::ZeroVector);BloodFoe->ReceivePulse(Runner,999.f,FVector::ZeroVector);
    if(Ritual.StageKills()!=1||!FMath::IsNearlyEqual(Runner->Health,Want,.001f))return false;
    if(Flow.Page==Screen::Draft)MenuConfirm();BloodFoe->Destroy();WraithDefeated();

    if(FParse::Param(FCommandLine::Get(),TEXT("EmberBellEyeSmoke"))){const auto Prior=Runner->Armament;Runner->SwitchFocus();if(BellEye.Charges()!=0||BellEye.Current()!=EmberBellEye::Phase::Idle||Runner->Armament!=Prior)return false;}
    UpdateRitual(Runner,.01f);if(!RitualSeal||RitualSeal->GetCollisionEnabled()!=ECollisionEnabled::NoCollision)return false;
    const bool EchoSmoke=FParse::Param(FCommandLine::Get(),TEXT("EmberObjectiveEchoSmoke"));
    if(EchoSmoke)Runner->Trial.XP=Runner->Trial.Goal()-1; // controlled threshold fixture, not runtime award
    const auto BeforeEcho=Runner->Trial;const float BeforeHP=Runner->Health;const int32 BeforeKills=Runner->Kills;
    const auto BeforeSeals=Ritual.Sealed();
    const FVector SavePosition=Runner->GetActorLocation();Runner->SetActorLocation(SealPosition+FVector(0,0,85),false);
    for(int I=0;I<13;++I)UpdateRitual(Runner,.1f);
    Runner->SetActorLocation(SavePosition,false);
    if(Ritual.StageSeals()!=1||Ritual.Sealed()!=BeforeSeals+1||Runner->Trial.LastSealEcho!=int32(Ritual.Sealed()))return false;
    const int32 EarnedXP=BeforeEcho.XP+1-(Runner->Trial.Choosing?BeforeEcho.Goal():0);
    if(Runner->Trial.XP!=EarnedXP||Runner->Trial.Combo!=BeforeEcho.Combo||Runner->Trial.Peak!=BeforeEcho.Peak||
        Runner->Trial.ChainLeft!=BeforeEcho.ChainLeft||Runner->Trial.Dread!=BeforeEcho.Dread||Runner->Health!=BeforeHP||Runner->Kills!=BeforeKills)return false;
    const int32 PriorXP=Runner->Trial.XP;
    if(AcceptRitualSeal(Runner,2,0,RitualSerial)||Runner->Trial.XP!=PriorXP||Ritual.Sealed()!=BeforeSeals+1)return false;
    if(EchoSmoke){
        if(Flow.Page!=Screen::Draft||Runner->Trial.Level!=BeforeEcho.Level+1||Runner->Trial.Choices[0]==Runner->Trial.Choices[1]||
            Runner->Trial.Choices[0]==Runner->Trial.Choices[2]||Runner->Trial.Choices[1]==Runner->Trial.Choices[2])return false;
        MenuConfirm();if(!CanPlay()||Runner->Trial.Choosing)return false;
        // Duplicate must also fail once the real gift modal has resumed play.
        if(AcceptRitualSeal(Runner,2,0,RitualSerial)||Runner->Trial.XP!=PriorXP)return false;
        UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE OBJECTIVE ECHO PASS: real seal occupancy, one Echo, unchanged combat counters, draft and duplicate rejection"));
    }
    if((FParse::Param(FCommandLine::Get(),TEXT("EmberBellEyeSmoke"))||FParse::Param(FCommandLine::Get(),TEXT("EmberMindSmoke")))&&!VerifyBellEyeRuntime(Runner))return false;
    if(!AdvanceGoals()||!Choose(K::Hunt)||Ritual.Stage()!=3||RitualPactIncomingMultiplier()!=1.10f)return false;
    // Four ordinary ACTOR defeats at an actual <=6m distance, no fake
    // Report calls. Duplicate ReceivePulse cannot increment the Hunt.
    ResetBellEye();const FVector HuntStart=Runner->GetActorLocation();
    for(int32 I=0;I<EmberRitualBridge::HuntCharge::KillsPerCharge;++I){
        Runner->SetActorLocation(HuntStart,false);SpawnWraith();AEmberWraith* Quarry=nullptr;
        for(TActorIterator<AEmberWraith> It(GetWorld());It;++It)if(It->Alive()&&It->RitualGate()==Gate::None){Quarry=*It;break;}
        if(!Quarry)return false;
        const FVector Q=Quarry->GetActorLocation();const FVector Offset=Q.GetSafeNormal2D()*300.f;
        Runner->SetActorLocation(Q-Offset,false);
        const int32 KillsBefore=Ritual.StageKills();Quarry->ReceivePulse(Runner,999.f,FVector::ZeroVector);Quarry->ReceivePulse(Runner,999.f,FVector::ZeroVector);
        if(Ritual.StageKills()!=KillsBefore+1||BellEye.Charges()!=(I==3?1:0)||PactHunt.Progress()!=(I==3?0:I+1))return false;
        if(Flow.Page==Screen::Draft)MenuConfirm();Quarry->Destroy();WraithDefeated();
    }
    Runner->SetActorLocation(HuntStart,false);ResetBellEye();
    auto GateCase=[&](Gate RitualRole,K Next){
        if(!AdvanceGoals()||!Ritual.NeedsGate()||!SpawnRitualGate())return false;
        auto* Enemy=RitualEnemy.Get();if(!Enemy||Enemy->RitualGate()!=RitualRole||Enemy->RemainingDurability()<10.f)return false;
        const auto Prior=Ritual.Bosses();Enemy->ReceivePulse(Runner,999.f,FVector::ZeroVector);Enemy->ReceivePulse(Runner,999.f,FVector::ZeroVector);RecordRitualDefeat(Enemy);
        if(Ritual.Bosses()!=Prior+1||Ritual.State()!=Phase::Urn)return false;
        if(Flow.Page==Screen::Draft)MenuConfirm();return Choose(Next);
    };
    if(!GateCase(Gate::Miniboss,K::Hunt)||Ritual.Stage()!=4||PactHunt.Progress()!=0)return false;
    // Hunt changes charge source, not mandatory seal capture. Use the actual
    // marker/hold path with a fresh stage and verify charge stays unchanged.
    UpdateRitual(Runner,.01f);if(!RitualSeal)return false;
    const int32 ChargeBefore=BellEye.Charges();const FVector BeforeSeal=Runner->GetActorLocation();
    const auto BeforeHuntEcho=Runner->Trial;const auto HuntSeals=Ritual.Sealed();
    Runner->SetActorLocation(SealPosition+FVector(0,0,85),false);
    for(int I=0;I<13;++I)UpdateRitual(Runner,.1f);
    Runner->SetActorLocation(BeforeSeal,false);
    if(Ritual.StageSeals()!=1||BellEye.Charges()!=ChargeBefore||Ritual.Sealed()!=HuntSeals+1||
       Runner->Trial.LastSealEcho!=int32(Ritual.Sealed())||Runner->Trial.XP!=BeforeHuntEcho.XP+1-(Runner->Trial.Choosing?BeforeHuntEcho.Goal():0))return false;
    if(Flow.Page==Screen::Draft)MenuConfirm();
    if(!CanPlay()||Runner->Trial.Choosing)return false;
    if(!AdvanceGoals()||!Choose(K::Cinder)||Ritual.Stage()!=5)return false;
    // Real active Cinder cast snapshot for every available Armory slot and
    // all three attack modes. Same Recipe, cadence, rank and pierce logic,
    // exactly one stage-power multiplier; do not credit any mastery here.
    ResetBellEye();using namespace EmberArmory;
    const auto BeforeSlot=Runner->Armament;const auto BeforeRanks=Runner->WeaponMastery.Ranks;
    const float BaseCast=RitualMind.Cast(BellRuntimeLive(),RitualMagicMultiplier());
    if(BaseCast>=EmberBellEye::DamageBoost||!FMath::IsNearlyEqual(RitualCastMultiplier(),BaseCast*1.20f,.001f))return false;
    int32 PactCasts=0;
    for(int32 I=0;I<SlotCount;++I){
        const auto S=Slot(I);if(!Available(S,Runner->ArmoryMask,Runner->IsJoanna()))continue;
        Runner->EquipArmament(S);if(Runner->Armament!=S)return false;
        for(int32 M=0;M<3;++M){
            const auto AttackId=Attack(M);const int32 Rank=Runner->WeaponMastery.Level(S);
            const auto Spec=Recipe(Runner->Trial.Role,S,AttackId,Rank);
            const float Power=Runner->Trial.Power()*Spec.Spell.Damage*BaseCast*1.20f;
            Runner->ResetMagicVisuals();Runner->NextPulse=Runner->NextSpecial=Age;
            if(M==0){Runner->StartPulse();Runner->StopPulse();}
            else if(M==1){Runner->StartAlternate();Runner->StopAlternate();}
            else Runner->SpecialAttack();
            int32 Count=0;
            for(const auto& Bolt:Runner->Bolts)if(Bolt.Range>0){
                ++Count;
                if(Bolt.Armament!=S||Bolt.AttackMode!=AttackId||Bolt.Form!=Style(S)||
                   !FMath::IsNearlyEqual(Bolt.Power,Power,.001f)||!FMath::IsNearlyEqual(Bolt.Range,Spec.Range,.01f)||
                   Bolt.Recipe.ExtraPierces!=Spec.ExtraPierces||Bolt.Recipe.SplashRadius!=Spec.SplashRadius||
                   !FMath::IsNearlyEqual(Bolt.Recipe.Spell.Speed,Spec.Spell.Speed*Runner->Trial.BoltSpeed(),.01f))return false;
            }
            if(Count!=Spec.Spell.Count||!FMath::IsNearlyEqual(Runner->NextPulse,Age+Interval(Runner->Trial,S,AttackId,Rank),.001f)||
               (M==2&&!FMath::IsNearlyEqual(Runner->NextSpecial,Age+Spec.SpecialCooldown,.001f)))return false;
            ++PactCasts;
        }
    }
    const int32 ExpectedCasts=(Availability(Runner->ArmoryMask,Runner->IsJoanna())&ExtraMask)?15:9;
    if(PactCasts!=ExpectedCasts||Runner->WeaponMastery.Ranks!=BeforeRanks)return false;
    Runner->ResetMagicVisuals();Runner->EquipArmament(BeforeSlot);Runner->NextPulse=Runner->NextSpecial=Age;
    UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE PACT ARMORY PASS: %d real Cinder casts, exact rank/damage/recipe/interval snapshots, urn mastery unchanged"),PactCasts);

    // In production the dead miniboss is destroyed by its ordinary death tick.
    // The compressed fixture has not ticked actors; remove the prior corpse.
    if(RitualEnemy.IsValid())RitualEnemy->Destroy();
    RitualEnemy.Reset();
    if(!GateCase(Gate::Boss,K::Hunt)||Ritual.State()!=Phase::Cleared||Flow.Page!=Screen::RitualCleared||Ritual.ActiveRisk()!=EmberEclipse::Risk::Count)return false;
    if(BookSmoke&&!VerifyBookClear())return false;
    HandleMenu(Command::EnterEndless);if(!CanPlay()||Ritual.State()!=Phase::Endless)return false;
    HandleMenu(Command::Finish);HandleMenu(Command::MainMenu);
    if(Flow.Page!=Screen::Main||bRitual||RitualSeal||RitualEnemy.IsValid()||Ritual.Completed()!=0||Runner->Kills!=0||BellEye.Charges()!=0||BellEye.Current()!=EmberBellEye::Phase::Idle||RitualMagicMultiplier()!=1.f||RitualMind.Sanity()!=100||RitualMind.Trials()!=0)return false;
    if(BookSmoke&&!FinishBookSmoke())return false;
    UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE RITUAL PASS: fixture goals, real actor kill/duplicate rejection, seal capture, two real gate defeats, three pact families, real Blood hurt/heal and four close Hunt kills, Endless and reset"));return true;
}
