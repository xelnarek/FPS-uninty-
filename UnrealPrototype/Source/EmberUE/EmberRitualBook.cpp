#include "EmberRitualBook.h"
#include "EmberArena.h"
#include "EngineUtils.h"
#include "HAL/FileManager.h"
#include "Misc/Paths.h"
#include "Misc/CommandLine.h"
#include "Misc/Parse.h"
#include "Misc/Guid.h"
#if PLATFORM_WINDOWS
#include "Windows/WindowsHWrapper.h"
#endif

#define LOCTEXT_NAMESPACE "EmberRitualBook"
namespace {
using namespace EmberRitualBook;
struct BookLock {
#if PLATFORM_WINDOWS
    HANDLE Handle=nullptr;
    bool Held=false;
    BookLock(){Handle=::CreateMutexW(nullptr,FALSE,L"Local\\EmberAbyss_RitualBook_v1");
        if(Handle){const DWORD Result=::WaitForSingleObject(Handle,250u);Held=Result==WAIT_OBJECT_0||Result==WAIT_ABANDONED;}}
    ~BookLock(){if(Handle){if(Held)::ReleaseMutex(Handle);::CloseHandle(Handle);}}
#else
    bool Held=false; // Never assume an unsupported platform has an interprocess lock.
#endif
    BookLock(const BookLock&)=delete;BookLock& operator=(const BookLock&)=delete;
#if !PLATFORM_WINDOWS
    BookLock()=default;
#endif
};
FString BookDirectory(){return FPaths::ConvertRelativePathToFull(FPaths::Combine(FPaths::ProjectSavedDir(),TEXT("EmberRitualBook")));}
FString Slot(const FString& Prefix,int Index){return FPaths::Combine(BookDirectory(),Prefix+FString::Printf(TEXT("_%d.bin"),Index));}
Record ReadSlot(const FString& Prefix,int Index){
#if PLATFORM_WINDOWS
    const FString Name=Slot(Prefix,Index);
    HANDLE File=::CreateFileW(*Name,GENERIC_READ,FILE_SHARE_READ,nullptr,OPEN_EXISTING,FILE_ATTRIBUTE_NORMAL,nullptr);
    if(File==INVALID_HANDLE_VALUE){const DWORD Error=::GetLastError();return {Error!=ERROR_FILE_NOT_FOUND&&Error!=ERROR_PATH_NOT_FOUND,{}};}
    Bytes Data{};LARGE_INTEGER Size{};DWORD Read=0;
    const bool Ok=::GetFileSizeEx(File,&Size)&&Size.QuadPart==int64(Data.size())&&::ReadFile(File,Data.data(),DWORD(Data.size()),&Read,nullptr)&&Read==Data.size();
    ::CloseHandle(File);return {true,Ok?Decode(Data):std::nullopt};
#else
    (void)Prefix;(void)Index;return {true,{}};
#endif
}
Journal ReadBook(const FString& Prefix){return Select(ReadSlot(Prefix,0),ReadSlot(Prefix,1));}
// Under the process lock, only write the inactive slot and verify readback;
// never replace the last valid committed record or an ambiguous journal.
bool CommitBook(const FString& Prefix,const Journal& Prior,const Profile& Next){
    if(!Prior.Writable||!Adjacent(Prior.Value,Next))return false;
    const int Index=Prior.Slot==0?1:0;
#if PLATFORM_WINDOWS
    if(!IFileManager::Get().MakeDirectory(*BookDirectory(),true)&&!IFileManager::Get().DirectoryExists(*BookDirectory()))return false;
    const FString Name=Slot(Prefix,Index);
    const auto Data=Encode(Next);
    // CREATE_NEW for missing slots; otherwise truncate only the proven older slot.
    HANDLE File=::CreateFileW(*Name,GENERIC_WRITE,0,nullptr,Prior.Value.Revision<2?CREATE_NEW:TRUNCATE_EXISTING,FILE_ATTRIBUTE_NORMAL,nullptr);
    if(File==INVALID_HANDLE_VALUE)return false;
    DWORD Written=0;const bool Ok=::WriteFile(File,Data.data(),DWORD(Data.size()),&Written,nullptr)&&Written==Data.size()&&::FlushFileBuffers(File);
    ::CloseHandle(File);if(!Ok)return false;
#else
    return false;
#endif
    const auto Verified=ReadBook(Prefix);
    return Verified.Writable&&Verified.Slot==Index&&Verified.Value==Next;
}
}
void AEmberArenaMode::InitializeRitualBook(){
    if(BenchmarkCount||bCombatProfile)return;
    if(bNativeSmoke){
        if(!FParse::Param(FCommandLine::Get(),TEXT("EmberBookSmoke")))return;
        BookPrefix=TEXT("EmberBook_QA_")+FGuid::NewGuid().ToString(EGuidFormats::Digits);
    }else BookPrefix=TEXT("EmberRitualBook_v1");
    BookLock Lock;
    if(!Lock.Held){BookWritable=false;return;}
    const auto Data=ReadBook(BookPrefix);BookProfile=Data.Value;BookWritable=Data.Writable;
}
void AEmberArenaMode::BeginBookRun(){
    DiscardBookRun();
    if(!bRitual||BookPrefix.IsEmpty())return;
    BookLock Lock;
    if(!Lock.Held){BookWritable=false;BookResult=EBookResult::Failed;return;}
    const auto Before=ReadBook(BookPrefix);BookProfile=Before.Value;BookWritable=Before.Writable;
    const auto Next=EmberRitualBook::Reserve(Before.Value);
    if(!Next||!CommitBook(BookPrefix,Before,*Next)){BookWritable=false;BookResult=EBookResult::Failed;return;}
    BookProfile=*Next;BookRunId=Next->Run;
}
void AEmberArenaMode::DiscardBookRun(){BookRunId=0;BookEarned=0;BookResult=EBookResult::None;}
void AEmberArenaMode::BankBookRun(){
    if(!bRitual||BookPrefix.IsEmpty()||!BookRunId||BookResult!=EBookResult::None)return;
    const auto Award=EmberEclipse::AshAward(Ritual.Killed(),Ritual.Sealed(),Ritual.Completed(),Ritual.Bosses());
    const bool Terminal=Ritual.State()==EmberEclipse::Phase::Cleared||Ritual.State()==EmberEclipse::Phase::Failed;
    if(!Terminal||!Award)return;
    BookEarned=*Award;
    BookLock Lock;
    if(!Lock.Held){BookWritable=false;BookResult=EBookResult::Failed;BookRunId=0;return;}
    const auto Before=ReadBook(BookPrefix);BookProfile=Before.Value;BookWritable=Before.Writable;
    const auto Next=EmberRitualBook::Bank(Before.Value,BookRunId,Ritual.Killed(),Ritual.Sealed(),Ritual.Completed(),Ritual.Bosses(),Terminal);
    if(Next&&CommitBook(BookPrefix,Before,*Next)){BookProfile=*Next;BookResult=EBookResult::Banked;}
    else{BookResult=EBookResult::Failed;BookWritable=false;}
    BookRunId=0;
}
FText AEmberArenaMode::BookBalanceText()const{
    return FText::Format(LOCTEXT("Balance","POPIÓŁ {0}   |   PD {1}"),FText::AsNumber(int64(BookProfile.Ash)),FText::AsNumber(int64(BookProfile.XP)));
}
FText AEmberArenaMode::BookProgressText()const{
    if(!BookWritable)return LOCTEXT("ReadOnly","ZAPIS NIEDOSTĘPNY / brak potwierdzenia");
    const int Level=EmberRitualBook::Level(BookProfile.XP);
    if(Level==EmberEclipse::MaxLevel)return LOCTEXT("Max","MAKSYMALNY POZIOM");
    return FText::Format(LOCTEXT("NextLevel","POZIOM {0}   |   DO NAST. {1} PD"),FText::AsNumber(Level),FText::AsNumber(int64(EmberRitualBook::NextPD(BookProfile.XP))));
}
FText AEmberArenaMode::BookResultText()const{
    if(BookResult==EBookResult::Banked)return FText::Format(LOCTEXT("Banked","ZAPISANO +{0} POPIOŁU I +{0} PD"),FText::AsNumber(int64(BookEarned)));
    if(BookResult==EBookResult::Failed)return LOCTEXT("Failed","NAGRODA NIEPOTWIERDZONA / zapis niedostępny");
    return LOCTEXT("Unbanked","BEZ NAGRODY / próba porzucona");
}
bool AEmberArenaMode::VerifyBookDeath(AEmberRunner* Runner){
    if(!bNativeSmoke||!BookPrefix.StartsWith(TEXT("EmberBook_QA_"))||!Runner||!CanPlay()||!BookRunId)return false;
    const auto RunId=BookRunId;const auto Before=BookProfile;
    SpawnWraith();AEmberWraith* Normal=nullptr;for(TActorIterator<AEmberWraith> It(GetWorld());It;++It){Normal=*It;break;}
    if(!Normal)return false;
    Normal->ReceivePulse(Runner,999.f,FVector::ZeroVector);Normal->ReceivePulse(Runner,999.f,FVector::ZeroVector);
    if(Ritual.Killed()!=1)return false;
    Runner->Hurt(9999.f);
    if(Flow.Page!=EmberFlow::Screen::Results||BookResult!=EBookResult::Banked||BookRunId||BookEarned!=1||BookProfile.XP!=Before.XP+1||BookProfile.Ash!=Before.Ash+1||BookProfile.LastBanked!=RunId)return false;
    const auto Snap=ReadBook(BookPrefix);if(!Snap.Writable||!(Snap.Value==BookProfile))return false;
    BankBookRun();if(!(BookProfile==Snap.Value))return false;
    HandleMenu(EmberFlow::Command::Retry);
    if(!CanPlay()||BookRunId<=RunId)return false;
    const auto Prior=BookProfile;
    HandleMenu(EmberFlow::Command::Escape);HandleMenu(EmberFlow::Command::MainMenu);
    if(BookRunId||BookProfile.XP!=Prior.XP||BookProfile.Ash!=Prior.Ash||Flow.Page!=EmberFlow::Screen::Main)return false;
    HandleMenu(EmberFlow::Command::StartRitual);MenuConfirm();
    return CanPlay()&&BookRunId>Prior.Run&&BookProfile.XP==Prior.XP;
}
bool AEmberArenaMode::VerifyBookClear(){
    if(!bNativeSmoke||!BookPrefix.StartsWith(TEXT("EmberBook_QA_")))return false;
    const auto Award=EmberEclipse::AshAward(Ritual.Killed(),Ritual.Sealed(),Ritual.Completed(),Ritual.Bosses());
    if(!Award||BookResult!=EBookResult::Banked||BookEarned!=uint64(*Award)||BookProfile.XP!=BookEarned+1||BookProfile.Ash!=BookEarned+1||BookRunId)return false;
    const auto Snap=ReadBook(BookPrefix);if(!Snap.Writable||!(Snap.Value==BookProfile))return false;
    BankBookRun();return BookProfile==Snap.Value;
}
bool AEmberArenaMode::FinishBookSmoke(){
    if(!bNativeSmoke||!BookPrefix.StartsWith(TEXT("EmberBook_QA_"))||BookRunId)return false;
    const auto Snap=ReadBook(BookPrefix);if(!Snap.Writable||!(Snap.Value==BookProfile))return false;
    #if PLATFORM_WINDOWS
    for(int I=0;I<2;++I){const FString Name=Slot(BookPrefix,I);if(!::DeleteFileW(*Name))return false;}
#else
    return false;
#endif
    BookPrefix.Empty();BookWritable=false;
    UE_LOG(LogTemp,Display,TEXT("EMBER NATIVE RITUAL BOOK PASS: isolated slots, real defeat, abort, completion once, reload and Endless"));return true;
}
#undef LOCTEXT_NAMESPACE
