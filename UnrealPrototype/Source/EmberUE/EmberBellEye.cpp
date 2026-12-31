#include "EmberBellEye.h"
#include "EmberCalling.h"
#include "EmberArena.h"
#include "Components/StaticMeshComponent.h"
#include "Engine/StaticMesh.h"
#include "Engine/Engine.h"
#include "Engine/GameViewportClient.h"
#include "Engine/World.h"
#include "UnrealClient.h"
#include "CollisionQueryParams.h"
#include "Materials/MaterialInterface.h"
#include "Materials/MaterialInstanceDynamic.h"

bool AEmberArenaMode::BellRuntimeLive()const{
    if(!bRitual||!CanPlay()||!FlowRunner.IsValid()||FlowRunner->Health<=0)return false;
    // Native smoke drives real runtime methods as a deterministic test fixture;
    // ordinary play requires actual focused viewport before consuming/progressing.
    return bNativeSmoke||(GEngine&&GEngine->GameViewport&&GEngine->GameViewport->Viewport&&GEngine->GameViewport->Viewport->HasFocus());
}
float AEmberArenaMode::RitualMagicMultiplier()const{return BellEye.Multiplier(BellRuntimeLive());}
void AEmberArenaMode::ResetBellEye(){BellEye.Reset();BellEyeCenter=FVector::ZeroVector;BellFloorNotice=0.f;for(UStaticMeshComponent* Mark:BellEyeMarks)if(Mark)Mark->SetVisibility(false);}
bool AEmberArenaMode::PrepareBellEye(AEmberRunner* Runner){
    if(!Runner)return false;
    const FVector P=Runner->GetActorLocation(),F=Runner->GetActorForwardVector();
    const auto Zone=EmberBellEye::Zone({P.X,P.Y},{F.X,F.Y});if(!Zone)return false;
    FVector Center(Zone->X,Zone->Y,0);const FCollisionObjectQueryParams Objects(ECC_WorldStatic);FCollisionQueryParams Params(SCENE_QUERY_STAT(EmberBellEyeFloor),false,Runner);
    // Static ground at centre + perimeter, no guessed floor, actor or elevated
    // terrain support. All these points lie inside current safe disc.
    for(int32 I=-1;I<8;++I){
        const float A=I*PI/4.f;const FVector Sample=Center+(I<0?FVector::ZeroVector:FVector(FMath::Cos(A),FMath::Sin(A),0)*EmberBellEye::ZoneRadius);
        FHitResult Hit;if(!GetWorld()->LineTraceSingleByObjectType(Hit,Sample+FVector(0,0,220),Sample-FVector(0,0,110),Objects,Params)||Hit.bStartPenetrating||Hit.ImpactNormal.Z<.95f||FMath::Abs(Hit.ImpactPoint.Z)>5.f)return false;
        if(I<0)Center.Z=Hit.ImpactPoint.Z;
    }
    if(BellEyeMarks.IsEmpty()){
        auto* Mesh=LoadObject<UStaticMesh>(nullptr,TEXT("/Engine/BasicShapes/Sphere.Sphere"));auto* Material=LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/Ember/Materials/M_EmberRadiance.M_EmberRadiance"));if(!Mesh||!Material)return false;
        auto* Ink=UMaterialInstanceDynamic::Create(Material,this);if(!Ink)return false;Ink->SetVectorParameterValue(TEXT("Color"),FLinearColor(.32f,.92f,.65f)*2.1f);
        for(int32 I=0;I<12;++I){auto* Mark=NewObject<UStaticMeshComponent>(this);AddInstanceComponent(Mark);Mark->SetMobility(EComponentMobility::Movable);Mark->SetStaticMesh(Mesh);Mark->SetMaterial(0,Ink);Mark->SetCollisionEnabled(ECollisionEnabled::NoCollision);Mark->SetGenerateOverlapEvents(false);Mark->SetCanEverAffectNavigation(false);Mark->SetCastShadow(false);Mark->SetVisibility(false);Mark->SetHiddenInGame(false);Mark->RegisterComponent();BellEyeMarks.Add(Mark);}
    }
    if(BellEyeMarks.Num()!=12)return false;
    for(int32 I=0;I<BellEyeMarks.Num();++I){auto* Mark=BellEyeMarks[I].Get();if(!Mark||!Mark->IsRegistered())return false;const float A=I*2.f*PI/12.f;Mark->SetWorldLocation(Center+FVector(FMath::Cos(A),FMath::Sin(A),0)*EmberBellEye::ZoneRadius+FVector(0,0,24));Mark->SetWorldScale3D(FVector(.23f,.23f,.48f));}
    BellEyeCenter=Center;return true;
}
bool AEmberArenaMode::TryRitualBell(AEmberRunner* Runner){
    if(!Runner||Runner!=FlowRunner.Get()||!BellEye.CanRing(BellRuntimeLive()))return false;
    if(!PrepareBellEye(Runner)){BellFloorNotice=1.5f;return false;}
    BellFloorNotice=0.f;if(!BellEye.Ring(BellRuntimeLive(),true))return false;
    RitualMind.RestoreBell(true);
    for(UStaticMeshComponent* Mark:BellEyeMarks)if(Mark)Mark->SetVisibility(true);
    const FVector P=Runner->GetActorLocation();Cue(TEXT("Bell"),&P,.9f);return true;
}
void AEmberArenaMode::UpdateBellEye(AEmberRunner* Runner,float Dt){
    if(!Runner||!BellRuntimeLive())return;
    BellFloorNotice=FMath::Max(0.f,BellFloorNotice-EmberEnemyRules::SafeDt(Dt));
    const auto Before=BellEye.Current();const FVector P=Runner->GetActorLocation();const bool Inside=EmberBellEye::Inside({BellEyeCenter.X,BellEyeCenter.Y},{P.X,P.Y},P.Z-BellEyeCenter.Z);
    BellEye.Tick(Dt,true,Inside);
    if(Before!=BellEye.Current()){for(UStaticMeshComponent* Mark:BellEyeMarks)if(Mark)Mark->SetVisibility(false);if(BellEye.Current()==EmberBellEye::Phase::Apotheosis){Cue(TEXT("Surge"),&P,.8f);}}
}
FString AEmberArenaMode::BellEyeNotice()const{
    if(!bRitual)return FString();
    using EmberBellEye::Phase;
    if(BellEye.Current()==Phase::Apotheosis)return FString::Printf(TEXT("%d/5 | APOTEOZA +55%% / %.1fs | DZWON %d/2"),Ritual.Stage(),BellEye.Remaining(),BellEye.Charges());
    if(BellEye.Current()==Phase::Eye&&FlowRunner.IsValid()){
        const auto* Player=FlowRunner.Get();const FVector D=BellEyeCenter-Player->GetActorLocation();const float Turn=FMath::FindDeltaAngleDegrees(float(Player->GetControlRotation().Yaw),float(D.Rotation().Yaw));
        return FString::Printf(TEXT("%d/5 | WEJDŹ W OKO %ds | TRANS. %.0f%% | %dm %+.0f°"),Ritual.Stage(),int32(FMath::CeilToInt(BellEye.Remaining())),BellEye.Progress(),FMath::RoundToInt32(D.Size2D()/100.f),Turn);
    }
    if(BellFloorNotice>0)return TEXT("DZWON / BRAK BEZPIECZNEGO MIEJSCA / ŁADUNEK ZACHOWANY");
    return FString(); // idle charge/status is combined into the existing stage row
}
bool AEmberArenaMode::VerifyBellEyeRuntime(AEmberRunner* Runner){
    if(!bNativeSmoke||!Runner||!bRitual||BellEye.Charges()!=1)return false;
    const auto Prior=Runner->Form;const auto PriorSlot=Runner->Armament;
    const double PreSanity=RitualMind.Sanity();if(PreSanity>=99.999)return false;Runner->SwitchFocus(); // actual Q binding target
    if(!FMath::IsNearlyEqual(RitualMind.Sanity(),FMath::Min(100.,PreSanity+EmberRitualMind::BellRestore),.001))return false;
    if(Runner->Armament!=PriorSlot||Runner->Form!=Prior||BellEye.Current()!=EmberBellEye::Phase::Eye||BellEye.Charges()!=0||BellEyeMarks.Num()!=12)return false;
    for(UStaticMeshComponent* Mark:BellEyeMarks)if(!Mark||!Mark->IsVisible()||Mark->GetCollisionEnabled()!=ECollisionEnabled::NoCollision)return false;
    Runner->SwitchFocus();if(BellEye.Charges()!=0||BellEye.Current()!=EmberBellEye::Phase::Eye)return false;
    const FVector Saved=Runner->GetActorLocation();
    // Actual world zone and player location, test-only elapsed sampling.
    for(int32 I=0;I<5;++I)UpdateBellEye(Runner,.1f);if(BellEye.Progress()!=0)return false;
    Runner->SetActorLocation(BellEyeCenter+FVector(0,0,88),false);const double Remaining=BellEye.Remaining();
    HandleMenu(EmberFlow::Command::Escape);UpdateBellEye(Runner,.1f);if(BellEye.Remaining()!=Remaining)return false;HandleMenu(EmberFlow::Command::Resume);
    for(int32 I=0;I<40;++I)UpdateBellEye(Runner,.1f);
    if(BellEye.Current()!=EmberBellEye::Phase::Apotheosis||RitualMagicMultiplier()!=EmberBellEye::DamageBoost)return false;
    for(UStaticMeshComponent* Mark:BellEyeMarks)if(Mark&&Mark->IsVisible())return false;
    const float Expected=Runner->Trial.Power()*EmberArmory::Recipe(Runner->Trial.Role,Runner->Armament,EmberArmory::Attack::Primary,Runner->WeaponMastery.Level(Runner->Armament)).Spell.Damage*EmberBellEye::DamageBoost;
    if(!Runner->ShootForSmoke())return false;bool Found=false;
    for(const auto& Bolt:Runner->Bolts)if(Bolt.Range>0){if(!FMath::IsNearlyEqual(Bolt.Power,Expected,.001f))return false;Found=true;}
    if(!Found)return false;
    for(int32 I=0;I<80;++I)UpdateBellEye(Runner,.1f);
    if(RitualMagicMultiplier()!=1.f||BellEye.Current()!=EmberBellEye::Phase::Idle)return false;
    const auto BeforeSlot=Runner->Armament;Runner->CycleRitualFocus();if(Runner->Armament==BeforeSlot)return false;
    const int32 CycleCount=(EmberArmory::Availability(Runner->ArmoryMask,Runner->IsJoanna())&EmberArmory::ExtraMask)?5:3;
    for(int32 I=1;I<CycleCount;++I)Runner->CycleRitualFocus();if(Runner->Armament!=BeforeSlot||Runner->Form!=Prior)return false;
    Runner->SetActorLocation(Saved,false);ResetBellEye();
    if(BellEye.Charges()!=0||RitualMagicMultiplier()!=1.f)return false;
    UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE BELL EYE PASS: actual seal charge, Q, floor ring, pause, occupancy, real boosted cast power, expiry, X and reset"));return true;
}
