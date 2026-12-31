#include "../Source/EmberUE/EmberMagicVisual.h"
#include <cassert>
#include <cmath>
int main(){
 using namespace EmberMagicVisual;
 for(int F=0;F<3;++F){
  const auto P=Style(F); assert(P.HeadLength>0&&P.HeadWidth>0&&P.TrailLength>P.HeadLength&&P.TrailWidth<P.HeadWidth);
  assert(P.CoronaPower<=3.f&&P.CorePower<=6.f);
  assert(TrailLength(P,0)==0&&TrailLength(P,10000)==P.TrailLength);
  assert(TrailLength(P,-1)==0);
 }
 assert(Style(0).HeadWidth>Style(1).HeadWidth);
 assert(Style(1).TrailLength>Style(2).TrailLength);
 assert(Style(2).HeadLength<Style(1).HeadLength);
 assert(ImpactRadius(0,true,false)>ImpactRadius(0,false,false));
 assert(ImpactRadius(0,true,true)>ImpactRadius(0,true,false));
 assert(ImpactLife(true)>ImpactLife(false));
 assert(Envelope(1.f)==0&&Envelope(-1.f)==1.f&&Envelope(.5f)<1.f);
 assert(SparkSize(0.f,true)>SparkSize(0.f,false)&&SparkSize(1.f,true)==0.f);
}
