#pragma once
#include "EmberEclipseRules.h"
#include <array>
#include <cstddef>
#include <cstdint>
#include <optional>

namespace EmberRitualBook {
// Versioned 64-byte LE journal; checksum detects accidental damage, not tampering.
inline constexpr std::uint64_t Magic=0x314b4f4f42524245ull,Version=1,MaxRuns=1000000000ull,MaxBalance=1000000000000000ull;
using Bytes=std::array<std::uint8_t,64>;
struct Profile {
    std::uint64_t Revision=0,Run=0,LastBanked=0,Ash=0,XP=0;
    constexpr bool operator==(const Profile& b)const{return Revision==b.Revision&&Run==b.Run&&LastBanked==b.LastBanked&&Ash==b.Ash&&XP==b.XP;}
};
inline bool Valid(const Profile& p){return p.Run<=MaxRuns&&p.Revision>=p.Run&&p.Revision<=2*p.Run&&p.LastBanked<=p.Run&&p.Ash<=p.XP&&p.XP<=MaxBalance&&(p.Run>0||(p==Profile{}));}
inline std::optional<Profile> Reserve(Profile p){
    if(!Valid(p)||p.Run==MaxRuns)return std::nullopt;
    ++p.Run;++p.Revision;return p;
}
// Only live authoritative terminal callbacks pass terminal=true.
// Ash and lifetime PD earn the same amount, but are distinct accounts.
inline std::optional<Profile> Bank(Profile p,std::uint64_t id,std::int64_t kills,std::int64_t seals,int completed,std::int64_t bosses,bool terminal){
    if(!terminal||!Valid(p)||id==0||id!=p.Run||id<=p.LastBanked||seals>9||bosses>2)return std::nullopt;
    const auto award=EmberEclipse::AshAward(kills,seals,completed,bosses);
    if(!award||std::uint64_t(*award)>MaxBalance-p.XP)return std::nullopt;
    ++p.Revision;p.LastBanked=id;p.Ash+=std::uint64_t(*award);p.XP+=std::uint64_t(*award);return p;
}
constexpr std::uint64_t Threshold(int level){
    const auto n=std::uint64_t(level-1);return 120*n+45*n*(n-1)+3*n*(n-1)*(2*n-1);
}
inline int Level(std::uint64_t xp){
    int lo=1,hi=EmberEclipse::MaxLevel;
    while(lo<hi){const int mid=(lo+hi+1)/2;if(Threshold(mid)<=xp)lo=mid;else hi=mid-1;}return lo;
}
inline std::uint64_t NextPD(std::uint64_t xp){const int l=Level(xp);return l==EmberEclipse::MaxLevel?0:Threshold(l+1)-xp;}
inline void Put(Bytes& b,std::size_t offset,std::uint64_t v){for(int i=0;i<8;++i)b[offset+i]=std::uint8_t(v>>(8*i));}
inline std::uint64_t Get(const Bytes& b,std::size_t offset){std::uint64_t v=0;for(int i=0;i<8;++i)v|=std::uint64_t(b[offset+i])<<(8*i);return v;}
inline std::uint64_t Checksum(const Bytes& b){std::uint64_t h=14695981039346656037ull;for(std::size_t i=0;i<56;++i){h^=b[i];h*=1099511628211ull;}return h;}
inline Bytes Encode(const Profile& p){Bytes b{};Put(b,0,Magic);Put(b,8,Version);Put(b,16,p.Revision);Put(b,24,p.Run);Put(b,32,p.LastBanked);Put(b,40,p.Ash);Put(b,48,p.XP);Put(b,56,Checksum(b));return b;}
inline std::optional<Profile> Decode(const Bytes& b){
    if(Get(b,0)!=Magic||Get(b,8)!=Version||Get(b,56)!=Checksum(b))return std::nullopt;
    Profile p{Get(b,16),Get(b,24),Get(b,32),Get(b,40),Get(b,48)};return Valid(p)&&p.Revision>0?std::optional<Profile>(p):std::nullopt;
}
struct Record{bool Exists=false;std::optional<Profile> Data;};
struct Journal{Profile Value{};int Slot=-1;bool Writable=false;};
inline bool Adjacent(const Profile& old,const Profile& next){
    if(next.Revision!=old.Revision+1)return false;
    const auto reserve=Reserve(old);
    if(reserve&&*reserve==next)return true;
    return old.Run>old.LastBanked&&next.Run==old.Run&&next.LastBanked==old.Run&&next.XP>=old.XP&&next.Ash>=old.Ash&&next.XP-old.XP==next.Ash-old.Ash&&next.XP-old.XP<=std::uint64_t(EmberEclipse::MaxCount+12*9+15*25+60*2);
}
inline Journal Select(const Record& a,const Record& b){
    if(!a.Exists&&!b.Exists)return {{},-1,true};
    const bool av=a.Exists&&a.Data&&Valid(*a.Data)&&a.Data->Revision>0&&(a.Data->Revision%2==1);
    const bool bv=b.Exists&&b.Data&&Valid(*b.Data)&&b.Data->Revision>0&&(b.Data->Revision%2==0);
    if(av&&bv){const bool latestA=a.Data->Revision>b.Data->Revision;const auto& prev=latestA?*b.Data:*a.Data;const auto& next=latestA?*a.Data:*b.Data;return {next,latestA?0:1,Adjacent(prev,next)};}
    if(av)return {*a.Data,0,!b.Exists&&a.Data->Revision==1};
    if(bv)return {*b.Data,1,false};
    // Invalid/unknown/missing history never overwritten. Show recoverable valid balance read-only.
    return {};
}
}
