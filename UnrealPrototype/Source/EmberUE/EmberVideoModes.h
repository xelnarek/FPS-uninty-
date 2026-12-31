#pragma once

namespace EmberVideo
{
struct Size { int X=0,Y=0; constexpr bool operator==(const Size& Other)const{return X==Other.X&&Y==Other.Y;} };
enum class Mode { Windowed, Borderless, Exclusive };
constexpr bool Valid(Size S){return S.X>=640&&S.Y>=480&&S.X<=16384&&S.Y<=8640;}
constexpr bool Fits(Size S,Size Limit){return Valid(S)&&(!Valid(Limit)||(S.X<=Limit.X&&S.Y<=Limit.Y));}
constexpr long long Area(Size S){return 1LL*S.X*S.Y;}
constexpr bool Before(Size A,Size B){return Area(A)==Area(B)?A.X<B.X:Area(A)<Area(B);}
struct Catalog{
    Size Items[96]{};int Count=0;
    constexpr bool Contains(Size S)const{for(int I=0;I<Count;++I)if(Items[I]==S)return true;return false;}
    constexpr void Add(Size S,Size Limit={}){
        if(!Fits(S,Limit)||Contains(S)||Count>=96)return;
        int I=Count++;while(I>0&&Before(S,Items[I-1])){Items[I]=Items[I-1];--I;}Items[I]=S;
    }
    constexpr Size Next(Size Current,Size Preferred)const{
        if(!Count)return {};
        for(int I=0;I<Count;++I)if(Items[I]==Current)return Items[(I+1)%Count];
        return Contains(Preferred)?Preferred:Items[Count-1];
    }
};
constexpr Size NativeLimit(Size Native,Size Maximum,Size Current,const Catalog& Supported){
    if(Valid(Native))return Native;
    if(Valid(Maximum))return Maximum;
    if(Supported.Count)return Supported.Items[Supported.Count-1];
    return Valid(Current)?Current:Size{1280,720};
}
constexpr Mode NextMode(Mode Current,bool HasExclusive){
    return Current==Mode::Windowed?Mode::Borderless:Current==Mode::Borderless&&HasExclusive?Mode::Exclusive:Mode::Windowed;
}
struct Selection{Mode WindowMode=Mode::Borderless;Size Resolution{};constexpr bool operator==(const Selection& R)const{return WindowMode==R.WindowMode&&Resolution==R.Resolution;}};
constexpr Selection ForMode(Mode M,Size Current,Size Native,const Catalog& WindowSizes,const Catalog& ExclusiveSizes){
    if(M==Mode::Borderless)return {M,Native};
    const Catalog& C=M==Mode::Exclusive?ExclusiveSizes:WindowSizes;
    if(!C.Count)return {Mode::Borderless,Native};
    return {M,C.Contains(Current)?Current:C.Contains(Native)?Native:C.Items[C.Count-1]};
}
constexpr Selection CycleResolution(Selection S,Size Native,const Catalog& WindowSizes,const Catalog& ExclusiveSizes){
    if(S.WindowMode==Mode::Borderless)return {S.WindowMode,Native};
    const Catalog& C=S.WindowMode==Mode::Exclusive?ExclusiveSizes:WindowSizes;
    return C.Count?Selection{S.WindowMode,C.Next(S.Resolution,Native)}:Selection{Mode::Borderless,Native};
}
}
