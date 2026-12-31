#include "EmberArena.h"
#include "Engine/World.h"
#include "Components/AudioComponent.h"
#include "Kismet/GameplayStatics.h"
#include "Sound/SoundAttenuation.h"
#include "Sound/SoundWave.h"

void AEmberArenaMode::SetupAudio()
{
    const TCHAR* Names[]={TEXT("Wind"),TEXT("Heart"),TEXT("Cast"),TEXT("Dash"),TEXT("Impact"),
        TEXT("Pierce"),TEXT("LanceHit"),TEXT("Scatter"),TEXT("StarHit"),
        TEXT("Shatter"),TEXT("Hurt"),TEXT("Fallen"),TEXT("Select"),TEXT("Surge"),
        TEXT("Knight"),TEXT("Maw"),TEXT("Oracle"),TEXT("Bell"),TEXT("Shard"),TEXT("Cinder"),TEXT("Wisp")};
    for(const TCHAR* Name:Names){
        const FString Path=FString::Printf(TEXT("/Game/Ember/Audio/S_%s.S_%s"),Name,Name);
        if(auto* SoundAsset=LoadObject<USoundWave>(nullptr,*Path))Sounds.Add(FName(Name),SoundAsset);
    }
    UE_LOG(LogTemp,Display,TEXT("EMBER AUDIO %s count=%d"),Sounds.Num()==21?TEXT("READY"):TEXT("IMPORT REQUIRED"),Sounds.Num());
    Attenuation=NewObject<USoundAttenuation>(this);
    auto& Settings=Attenuation->Attenuation;
    Settings.bAttenuate=true;
    Settings.bSpatialize=true;
    Settings.AttenuationShape=EAttenuationShape::Sphere;
    Settings.AttenuationShapeExtents=FVector(280.f,0,0);
    Settings.FalloffDistance=3100.f;
    auto Loop=[this](FName Name)->UAudioComponent*{
        auto* Sound=Sounds.FindRef(Name).Get();
        if(!Sound)return nullptr;
        auto* Audio=UGameplayStatics::CreateSound2D(this,Sound,.001f,1.f,0.f,nullptr,false,false);
        if(Audio)Audio->Play();
        return Audio;
    };
    Wind=Loop(TEXT("Wind"));Heart=Loop(TEXT("Heart"));
}

void AEmberArenaMode::Cue(FName Name,const FVector* Position,float Gain)
{
    auto* SoundAsset=Sounds.FindRef(Name).Get();
    if(!SoundAsset||Volume<=0||BenchmarkCount)return;
    const float Pitch=Position?FMath::FRandRange(.96f,1.04f):1.f;
    // Native smoke exercises actual AudioComponent playback with the same
    // sound, location, pitch, attenuation and gain as the gameplay route.
    if(bNativeSmoke){
        UAudioComponent* Component=Position?
            UGameplayStatics::SpawnSoundAtLocation(this,SoundAsset,*Position,FRotator::ZeroRotator,Gain*Volume,Pitch,0.f,Attenuation):
            UGameplayStatics::SpawnSound2D(this,SoundAsset,Gain*Volume,Pitch);
        if(Component&&Component->IsPlaying()){
            if(!Position&&(Name==TEXT("Cast")||Name==TEXT("Pierce")||Name==TEXT("Scatter")))bSmokeCastAudio=true;
            if(Position&&(Name==TEXT("Impact")||Name==TEXT("LanceHit")||Name==TEXT("StarHit")))bSmokeHitAudio=true;
        }
        return;
    }
    if(Position)UGameplayStatics::PlaySoundAtLocation(this,SoundAsset,*Position,FRotator::ZeroRotator,Gain*Volume,Pitch,0.f,Attenuation);
    else UGameplayStatics::PlaySound2D(this,SoundAsset,Gain*Volume,Pitch);
}

void AEmberArenaMode::MixAudio(AEmberRunner* Runner)
{
    const float Danger=CanPlay()?FMath::Max(Runner->Trial.Dread*.01f,
        FMath::Clamp(1.f-Runner->Health/(Runner->Trial.MaxHP()*.45f),0.f,1.f)):0.f;
    if(Heart){
        Heart->SetVolumeMultiplier(Volume*.57f*Danger);
        Heart->SetPitchMultiplier(.85f+.65f*Danger);
    }
    if(Wind)Wind->SetVolumeMultiplier(Volume*(CanPlay()?.23f+Danger*.12f:.12f));
}

bool AEmberArenaMode::CheckSmokeAudio()const
{
    return GetWorld()->GetAudioDeviceRaw()!=nullptr&&Volume>0.f&&Wind&&Wind->IsPlaying()&&bSmokeCastAudio&&bSmokeHitAudio;
}
