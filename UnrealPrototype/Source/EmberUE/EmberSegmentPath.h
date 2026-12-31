#pragma once
#include "EmberEnemyRules.h"
#include <algorithm>
#include <array>
#include <cmath>

namespace EmberSegmentPath {
// Shared path and bounded fantasy attack geometry; world centimetres.
constexpr int Segments=9, BodyInstances=Segments-1, History=64;
constexpr int MaxCentipedes=2, MaxGiants=1;
constexpr float SampleSpacing=20.f, SegmentSpacing=82.f, CenterLimit=3390.f;
constexpr float ChainLength=BodyInstances*SegmentSpacing;
constexpr float SpawnHeadLimit=CenterLimit-ChainLength-30.f;
constexpr float MaxFrameTravel=90.f, SegmentHitRadius=49.f, SegmentVertical=95.f;
constexpr float MaxLaneTravel=290.f, LaneWarningSeconds=.95f, LaneStrikeSeconds=.60f;
constexpr float LaneHalfWidth=105.f, GiantFanRadius=380.f, GiantHalfAngle=50.f;
constexpr float GiantWarningSeconds=1.65f, GiantRecoverySeconds=2.40f;
constexpr int Centipede=7,Giant=8;
constexpr int SpecialKind(int Ordinary,int Ordinal,float Age,int Active,int Chains,int Giants,bool Assets){
    if(!Assets||Active>=48||Ordinal<=4)return Ordinary;
    if(Age>=180.f&&Ordinal%19==0&&Giants<MaxGiants)return Giant;
    if(Age>=100.f&&Ordinal%11==0&&Chains<MaxCentipedes)return Centipede;
    return Ordinary;
}
constexpr float Pi=3.14159265358979323846f;
static_assert((History-2)*SampleSpacing>ChainLength+SampleSpacing,"Enough history for every segment plus tangent");
struct Vec {float X=0,Y=0;};
inline Vec operator+(Vec A,Vec B){return {A.X+B.X,A.Y+B.Y};}
inline Vec operator-(Vec A,Vec B){return {A.X-B.X,A.Y-B.Y};}
inline Vec operator*(Vec A,float S){return {A.X*S,A.Y*S};}
inline float Dot(Vec A,Vec B){return A.X*B.X+A.Y*B.Y;}
inline float Length(Vec A){return std::hypot(A.X,A.Y);}
inline bool Finite(Vec A){return std::isfinite(A.X)&&std::isfinite(A.Y);}
inline Vec Direction(Vec A,Vec Fallback={1,0}){
    if(!Finite(A))return Fallback;
    const float S=Length(A);return S>1e-5f&&std::isfinite(S)?A*(1.f/S):Fallback;
}
inline Vec Lerp(Vec A,Vec B,float T){return A+(B-A)*std::clamp(T,0.f,1.f);}
inline bool InBounds(Vec A,float Limit=CenterLimit){return Finite(A)&&std::isfinite(Limit)&&Limit>0&&Length(A)<=Limit+.01f;}
inline bool SafeSpawn(Vec Head,Vec Facing,Vec Player,float MinimumSeparation=1200.f){
    if(!InBounds(Head,SpawnHeadLimit)||!Finite(Facing)||!Finite(Player)||!std::isfinite(MinimumSeparation)||MinimumSeparation<0)return false;
    const Vec F=Direction(Facing);
    for(int I=0;I<Segments;++I){
        const Vec P=Head-F*(SegmentSpacing*I);
        if(!InBounds(P)||Length(P-Player)<MinimumSeparation)return false;
    }
    return true;
}
inline float Wrap(float Degrees){
    if(!std::isfinite(Degrees))return 0;
    float A=std::fmod(Degrees+180.f,360.f);if(A<0)A+=360.f;return A-180.f;
}
// Constrained heading turns create a slithering track, not teleporting
// each piece to the player. A head advance is still swept in native UE.
inline float SteerYaw(float Current,float Desired,float Age,float Dt){
    if(!std::isfinite(Current)||!std::isfinite(Desired)||!std::isfinite(Age))return 0;
    const float Limit=74.f*EmberEnemyRules::SafeDt(Dt);
    const float Sway=18.f*std::sin(Age*2.70f);
    return Wrap(Current+std::clamp(Wrap(Desired+Sway-Current),-Limit,Limit));
}
struct Track {
    std::array<Vec,History> Samples{};
    Vec Head{},InitialForward{1,0};
    float Carry=0;
    int Cursor=0;
    bool Ready=false;

    bool Reset(Vec Origin,Vec Facing){
        if(!InBounds(Origin,SpawnHeadLimit)||!Finite(Facing))return false;
        const Vec F=Direction(Facing);
        // Visible initial tail is physically safe before the actor is admitted.
        for(int I=0;I<Segments;++I)if(!InBounds(Origin-F*(SegmentSpacing*I)))return false;
        Head=Origin;InitialForward=F;Carry=0;Cursor=0;Ready=true;
        for(int I=0;I<History;++I)Samples[(History-I)%History]=Origin-F*(SampleSpacing*I);
        return true;
    }
    // Sample by actual swept distance, not time/frame count. Stopping cannot
    // collapse or teleport the displayed chain. Reject unplanned large steps.
    bool Append(Vec ActualHead){
        if(!Ready||!InBounds(ActualHead))return false;
        const Vec Delta=ActualHead-Head;float Remaining=Length(Delta);
        if(!std::isfinite(Remaining)||Remaining>MaxFrameTravel)return false;
        if(Remaining<=1e-6f){Head=ActualHead;return true;}
        const Vec F=Direction(Delta);Vec CursorPoint=Head;
        int Written=0;
        while(Remaining>=SampleSpacing-Carry){
            const float Take=SampleSpacing-Carry;
            CursorPoint=CursorPoint+F*Take;Remaining-=Take;
            Cursor=(Cursor+1)%History;Samples[Cursor]=CursorPoint;Carry=0;
            ++Written;
            // Mathematical upper bound of a validated movement step.
            if(Written>int(MaxFrameTravel/SampleSpacing)+2)return false;
        }
        Carry=std::clamp(Carry+Remaining,0.f,SampleSpacing-.0001f);
        Head=ActualHead;return true;
    }
    Vec Behind(float Distance)const{
        if(!Ready||!std::isfinite(Distance))return Head;
        const float D=std::clamp(Distance,0.f,ChainLength+SampleSpacing);
        if(D<=Carry&&Carry>1e-5f)return Lerp(Head,Samples[Cursor],D/Carry);
        const float N=std::max(0.f,D-Carry)/SampleSpacing;
        const int I=int(N);
        return Lerp(Samples[(Cursor-I+History)%History],Samples[(Cursor-I-1+History)%History],N-float(I));
    }
    Vec Position(int Index)const{return Behind(SegmentSpacing*std::clamp(Index,0,Segments-1));}
    Vec Tangent(int Index)const{
        const float D=SegmentSpacing*std::clamp(Index,0,Segments-1);
        return Direction(Behind(D-10.f)-Behind(D+10.f),InitialForward);
    }
};
using SegmentPositions=std::array<Vec,Segments>;
inline SegmentPositions Positions(const Track& Path){
    SegmentPositions Out{};for(int I=0;I<Segments;++I)Out[I]=Path.Position(I);return Out;
}
// One locked lane warning, clipped to real world bounds. The native actor
// must use this same captured direction and remaining travel during Strike.
struct Lane {Vec Origin{},Unit{1,0};float Travel=0;bool Valid=false;};
inline Lane CaptureLane(Vec Head,Vec Facing){
    if(!InBounds(Head)||!Finite(Facing))return {};
    const Vec U=Direction(Facing);const float Along=Dot(Head,U);
    const float Disc=Along*Along+CenterLimit*CenterLimit-Dot(Head,Head);
    if(Disc<0)return {};
    const float Available=std::max(0.f,-Along+std::sqrt(Disc));
    const float Travel=std::min(MaxLaneTravel,Available);
    return {Head,U,Travel,Travel>=60.f};
}
inline Vec LaneMark(const Lane& L,int Index){
    if(!L.Valid)return L.Origin;
    return L.Origin+L.Unit*(L.Travel*(float(std::clamp(Index,0,3)+1)/4.f));
}
inline bool LaneContains(const Lane& L,Vec Player){
    if(!L.Valid||!Finite(Player))return false;
    const Vec D=Player-L.Origin;const float Along=Dot(D,L.Unit);
    // Lane rails define both ends; unwarned old tail is never a damage zone.
    return Along>=0.f&&Along<=L.Travel+LaneHalfWidth&&
        std::abs(Dot(D,{-L.Unit.Y,L.Unit.X}))<=LaneHalfWidth;
}
inline float LaneStep(const Lane& L,float Travelled,float Dt){
    if(!L.Valid||!std::isfinite(Travelled)||Travelled<0.f)return 0;
    return std::min(std::max(0.f,L.Travel-Travelled),MaxLaneTravel/LaneStrikeSeconds*EmberEnemyRules::SafeDt(Dt));
}
inline bool SweptCircle(Vec From,Vec To,Vec Player,float Radius){
    if(!Finite(From)||!Finite(To)||!Finite(Player)||!std::isfinite(Radius)||Radius<=0)return false;
    const Vec Delta=To-From;const float Sq=Dot(Delta,Delta);
    const float T=Sq>1e-6f?std::clamp(Dot(Player-From,Delta)/Sq,0.f,1.f):0.f;
    return Length(Player-(From+Delta*T))<=Radius;
}
// True means at least one segment crossed the player's body; consuming the
// shared AttackClock impact is deliberately the actor's responsibility once.
inline bool AnySegmentContact(const SegmentPositions& Before,const SegmentPositions& After,Vec Player,float DeltaZ,
                              float Radius=SegmentHitRadius){
    if(!std::isfinite(DeltaZ)||std::abs(DeltaZ)>SegmentVertical)return false;
    for(int I=0;I<Segments;++I)if(SweptCircle(Before[I],After[I],Player,Radius))return true;
    return false;
}
inline bool GiantFanContains(Vec Origin,Vec Facing,Vec Player,float DeltaZ){
    if(!Finite(Origin)||!Finite(Facing)||!Finite(Player)||!std::isfinite(DeltaZ)||std::abs(DeltaZ)>170.f)return false;
    const Vec Offset=Player-Origin;const float D=Length(Offset);
    if(!std::isfinite(D)||D>GiantFanRadius)return false;
    if(D<1e-4f)return true;
    return Dot(Direction(Facing),Direction(Offset))>=std::cos(GiantHalfAngle*Pi/180.f);
}
}
