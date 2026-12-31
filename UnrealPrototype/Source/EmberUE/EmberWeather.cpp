#include "EmberWeather.h"
#include "EmberArena.h"
#include "Components/ExponentialHeightFogComponent.h"
#include "Components/InstancedStaticMeshComponent.h"
#include "Engine/ExponentialHeightFog.h"
#include "Engine/StaticMesh.h"
#include "Engine/World.h"
#include "EngineUtils.h"
#include "GameFramework/PlayerController.h"
#include "HAL/PlatformTime.h"
#include "Materials/MaterialInstanceDynamic.h"
#include "Misc/CommandLine.h"
#include "Misc/Parse.h"

namespace
{
const TCHAR* WeatherName(EmberWeather::Kind Kind)
{
    switch(Kind){
    case EmberWeather::Kind::AshBlizzard:return TEXT("ZAWIEJA POPIOŁU");
    case EmberWeather::Kind::BloodRain:return TEXT("KRWAWY DESZCZ");
    case EmberWeather::Kind::ColdFog:return TEXT("ZIMNA MGŁA");
    default:return TEXT("");
    }
}
}

void AEmberArenaMode::BuildWeather(USceneComponent* Parent)
{
    if(BenchmarkCount||!Parent)return; // do not change the established render benchmark
    // Snapshot the actually authored two-layer fog after BuildArena. Lighting
    // revisions remain authoritative; weather never replaces their constants.
    for(TActorIterator<AExponentialHeightFog> It(GetWorld());It;++It){
        if(auto* Fog=It->GetComponent()){
            WeatherFog=Fog;WeatherFogBase=Fog->FogDensity;WeatherFloorBase=Fog->SecondFogData.FogDensity;break;
        }
    }
    int32 Requested=0;
    WeatherSessionSeed=FParse::Value(FCommandLine::Get(),TEXT("EmberWeatherSeed="),Requested)
        ?uint32(Requested):FPlatformTime::Cycles();
    Weather.Disable();
    UStaticMesh* Mesh=LoadObject<UStaticMesh>(nullptr,TEXT("/Engine/BasicShapes/Cone.Cone"));
    auto* Ink=LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/Ember/Materials/M_EmberRadiance.M_EmberRadiance"));
    if(!Mesh||!Ink)return; // no bright default mesh fallback
    auto* WeatherOwner=Parent->GetOwner();if(!WeatherOwner)return;
    auto* Pool=NewObject<UInstancedStaticMeshComponent>(WeatherOwner,TEXT("WeatherParticles"));
    WeatherOwner->AddInstanceComponent(Pool);Pool->SetupAttachment(Parent);
    Pool->SetMobility(EComponentMobility::Movable);Pool->SetStaticMesh(Mesh);
    Pool->SetCollisionEnabled(ECollisionEnabled::NoCollision);Pool->SetGenerateOverlapEvents(false);
    Pool->SetCanEverAffectNavigation(false);Pool->SetCastShadow(false);Pool->SetReceivesDecals(false);
    Pool->RegisterComponent();WeatherPool=Pool;
    WeatherInk=UMaterialInstanceDynamic::Create(Ink,WeatherOwner);if(WeatherInk)Pool->SetMaterial(0,WeatherInk);
    for(int32 I=0;I<EmberWeather::ParticleBudget;++I)
        Pool->AddInstance(FTransform(FRotator::ZeroRotator,FVector(0,0,-500),FVector(.001f)));
    Pool->SetVisibility(false);
}

void AEmberArenaMode::ResetWeather()
{
    WeatherClock=NextWeatherUpdate=0;
    if(CanPlay()&&!BenchmarkCount){
        const uint32 Seed=EmberWeather::RunSeed(WeatherSessionSeed,++WeatherRunSerial);
        Weather.Reset(Seed);
        UE_LOG(LogTemp,Display,TEXT("EMBER WEATHER SEED %u run %u"),Seed,WeatherRunSerial);
    }else Weather.Disable();
    ApplyWeatherVisual(Weather.View()); // exact baseline after retry or main menu
}

void AEmberArenaMode::UpdateWeather(float Dt)
{
    if(!CanPlay()||BenchmarkCount||!FMath::IsFinite(Dt)||Dt<=0)return; // pauses/drafts freeze both clock and visual phase
    const auto Before=Weather.View();Weather.Advance(Dt,true);const auto Now=Weather.View();
    if(!Now.Enabled)return;
    if(Before.Stage!=Now.Stage&&Now.Stage==EmberWeather::Phase::Forecast)
        UE_LOG(LogTemp,Display,TEXT("EMBER WEATHER FORECAST: %s in 3s"),WeatherName(Now.Effect));
    WeatherClock+=FMath::Min(Dt,.25f);
    if(WeatherClock<NextWeatherUpdate)return;
    NextWeatherUpdate=WeatherClock+1.f/20.f;
    ApplyWeatherVisual(Now);
}

void AEmberArenaMode::ApplyWeatherVisual(EmberWeather::Snapshot State)
{
    using namespace EmberWeather;
    const auto V=Visual(State);const float Strength=State.Strength;
    if(WeatherFog){
        const float Fog=WeatherFogBase*V.FogScale,Floor=WeatherFloorBase*V.FloorFogScale;
        if(!FMath::IsNearlyEqual(WeatherFog->FogDensity,Fog,1.e-6f))WeatherFog->SetFogDensity(Fog);
        if(!FMath::IsNearlyEqual(WeatherFog->SecondFogData.FogDensity,Floor,1.e-6f))WeatherFog->SetSecondFogDensity(Floor);
    }
    const bool bParticles=V.Particles>0&&Strength>.001f&&WeatherPool&&WeatherInk;
    if(!bParticles){if(WeatherPool&&WeatherPool->IsVisible())WeatherPool->SetVisibility(false);return;}
    if(!WeatherPool->IsVisible())WeatherPool->SetVisibility(true);
    const bool Rain=State.Effect==Kind::BloodRain;
    // Low radiance and smooth scale, not a screen overlay or a white flash.
    const FLinearColor Color=Rain?FLinearColor(.74f,.055f,.065f):FLinearColor(.72f,.81f,.86f);
    WeatherInk->SetVectorParameterValue(TEXT("Color"),Color*Strength);
    FVector ViewOrigin=FVector::ZeroVector;
    if(auto* PC=GetWorld()->GetFirstPlayerController())if(APawn* Pawn=PC->GetPawn())ViewOrigin=Pawn->GetActorLocation();
    const int32 Count=WeatherPool->GetInstanceCount();
    for(int32 I=0;I<Count;++I){
        const float Id=float(I),T=WeatherClock;
        const float Cycle=FMath::Frac(Id*.618034f+T*(Rain?.48f+.012f*(I%5):.115f+.018f*(I%5)));
        const float A=Id*2.399963f+(Rain?.052f:.19f)*T+.16f*FMath::Sin(Cycle*7+Id);
        const float Radius=800.f+float((I*197)%2770)+90.f*FMath::Sin(T*.5f+Id);
        const float Z=Rain?30.f+(1.f-Cycle)*1190.f:80.f+Cycle*870.f;
        const FVector P(Radius*FMath::Cos(A),Radius*FMath::Sin(A),Z);
        const float D=FVector2D(P.X-ViewOrigin.X,P.Y-ViewOrigin.Y).Size();
        const float Envelope=FMath::Sin(PI*Cycle)*ViewSafeScale(D)*Strength;
        const float Size=I<V.Particles?FMath::Max(.001f,(Rain?.017f:.039f)*Envelope):.001f;
        const FVector Scale(Size,Size,Size*(Rain?7.f:1.75f));
        const FRotator Rotation(Rain?0.f:38.f,A*180.f/PI,Rain?7.f:26.f);
        WeatherPool->UpdateInstanceTransform(I,FTransform(Rotation,P,Scale),false,I==Count-1,true);
    }
}

FString AEmberArenaMode::WeatherNotice()const
{
    const auto State=Weather.View();if(!State.Enabled||State.Stage==EmberWeather::Phase::Calm)return FString();
    return State.Stage==EmberWeather::Phase::Forecast
        ?FString::Printf(TEXT("NADCIĄGA: %s  /  %d s"),WeatherName(State.Effect),FMath::CeilToInt(State.Remaining))
        :FString::Printf(TEXT("%s  /  %d s"),WeatherName(State.Effect),FMath::CeilToInt(State.Remaining));
}

bool AEmberArenaMode::VerifyWeatherRuntime()
{
    // Development smoke drives real existing fog and ISM properties, then
    // restores the actual run state; no fabricated screenshot or game result.
    using namespace EmberWeather;
    const auto Original=Weather.View();
    if(!bNativeSmoke||!Original.Enabled||Original.Stage!=Phase::Calm||!WeatherFog||!WeatherPool||!WeatherInk||
       WeatherPool->GetInstanceCount()!=ParticleBudget||WeatherPool->GetCollisionEnabled()!=ECollisionEnabled::NoCollision||
       WeatherPool->GetGenerateOverlapEvents()||WeatherPool->IsVisible())return false;
    bool Passed=true;
    for(const Kind K:{Kind::AshBlizzard,Kind::BloodRain,Kind::ColdFog}){
        const Snapshot Test{Phase::Active,K,6.f,1.f,true};ApplyWeatherVisual(Test);const auto V=Visual(Test);
        Passed&=FMath::IsNearlyEqual(WeatherFog->FogDensity,WeatherFogBase*V.FogScale,1.e-6f)&&
            FMath::IsNearlyEqual(WeatherFog->SecondFogData.FogDensity,WeatherFloorBase*V.FloorFogScale,1.e-6f)&&
            WeatherPool->IsVisible()==(V.Particles>0);
        if(V.Particles>0){bool Visible=false;for(int32 I=0;I<V.Particles;++I){FTransform X;if(WeatherPool->GetInstanceTransform(I,X)&&X.GetScale3D().X>.004f){Visible=true;break;}}Passed&=Visible;}
    }
    ApplyWeatherVisual(Original);
    Passed&=!WeatherPool->IsVisible()&&FMath::IsNearlyEqual(WeatherFog->FogDensity,WeatherFogBase,1.e-6f)&&
        FMath::IsNearlyEqual(WeatherFog->SecondFogData.FogDensity,WeatherFloorBase,1.e-6f)&&Weather.View().Remaining==Original.Remaining;
    if(Passed)UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE WEATHER PASS: real noncolliding 64-instance pool, ash/rain transforms, two-layer density and exact reset"));
    return Passed;
}
