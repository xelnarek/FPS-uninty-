#include "../Source/EmberUE/EmberMagicVisual.h"
#include <cassert>
#include <cmath>
#include <limits>
#include <iostream>

int main(){
 using namespace EmberMagicVisual;
 int Checks=0; const auto Check=[&](bool Ok){assert(Ok);++Checks;};
 for(int F=0;F<3;++F){
  const auto P=Style(F);
  Check(P.HeadLength>0&&P.HeadWidth>0&&P.TrailLength>P.HeadLength&&P.TrailWidth<P.HeadWidth);
  Check(P.CorePower<=1.5f&&P.CoronaPower<=1.7f&&P.CastLight<=310.f);
  Check(TrailLength(P,0)==0&&TrailLength(P,10000)==P.TrailLength);
  Check(TrailLength(P,-1)==0);
  Check(TrailLength(P,std::numeric_limits<float>::quiet_NaN())==0);
  for(float InitialRange:{1900.f,3700.f}){
   float Previous=1;
   for(int Dist=0;Dist<=int(InitialRange);++Dist){
    const float Distance=InitialRange-(InitialRange-float(Dist));
    const auto Offset=LaunchOffsetWeight(Distance);
    Check(Offset>=0&&Offset<=Previous&&Offset<=1);
    Previous=Offset;
    Check(TrailLength(P,Distance)<=Distance&&TrailLength(P,Distance)<=P.TrailLength);
    Check(SpinDegrees(P,Distance)>=0&&SpinDegrees(P,Distance)<360.f);
   }
   Check(Previous==0);
  }
  for(int I=0;I<=100;++I){
    const float T=I*.01f;
    const auto Hit=ImpactShape(F,ImpactRadius(F,true,false),T);
    const auto Death=ImpactShape(F,ImpactRadius(F,true,true),T);
    Check(Hit.Length>=0&&Hit.Width>=Hit.Length&&Hit.Width<=40.f);
    Check(Death.Length>=0&&Death.Width>=Hit.Width&&Death.Width<=50.f);
    Check(CoreFraction(F,false,T)<.1f&&CoreFraction(F,true,T)<.05f);
    if(I==100)Check(Hit.Width==0&&Death.Width==0);
  }
  const auto A=ImpactShape(F,ImpactRadius(F,true,false),0.f);
  const auto B=ImpactShape(F,ImpactRadius(F,true,false),.35f);
  Check(B.Width>A.Width); // A finite volumetric burst, not a static opaque disc.
  for(const auto Size:{std::array<float,3>{120,230,55},std::array<float,3>{80,55,210},std::array<float,3>{1,1,1}}){
   const int Axis=LongestAxis(Size);
   const auto S=FitScale(Size,Axis,P.HeadLength,P.HeadWidth);
   Check(std::abs(S[Axis]*Size[Axis]-P.HeadLength)<.001f);
   for(int K=0;K<3;++K)if(K!=Axis)Check(S[K]*Size[K]<=P.HeadWidth+.001f);
  }
  const auto Bad=FitScale({0.f,-2.f,std::numeric_limits<float>::infinity()},7,-1.f,std::numeric_limits<float>::quiet_NaN());
  Check(Bad[0]==0&&Bad[1]==0&&Bad[2]==0);
 }
 Check(Style(0).HeadWidth>Style(1).HeadWidth);
 Check(Style(1).HeadLength>Style(0).HeadLength&&Style(1).TrailLength>Style(2).TrailLength);
 Check(Style(2).HeadLength<Style(1).HeadLength);
 Check(ImpactRadius(0,true,false)>ImpactRadius(0,false,false));
 Check(ImpactRadius(0,true,true)>ImpactRadius(0,true,false));
 Check(ImpactLife(true)>ImpactLife(false));
 Check(Envelope(1.f)==0&&Envelope(-1.f)==1.f&&Envelope(.5f)<1.f);
 Check(SparkSize(0.f,true)>SparkSize(0.f,false)&&SparkSize(1.f,true)==0.f);
 Check(ImpactSlots==8&&SparkPools==3&&SparksPerPool==16&&SparkSlots==48);
 Check(MaxVisualOffset==70.f&&LaunchOffsetWeight(0)==1&&LaunchOffsetWeight(105)==0);
 std::cout<<"EMBER MAGIC V3 RULES PASS: "<<Checks<<" checks (actual range-independent launch, taper/shape bounds, tinted energy budgets, finite input, fixed pools)\n";
}
