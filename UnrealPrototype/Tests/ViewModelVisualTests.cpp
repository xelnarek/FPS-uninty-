#include "../Source/EmberUE/EmberViewMotion.h"
#include <cassert>
#include <cmath>
int main(){
 using namespace EmberViewMotion;
 for(float F:{60.f,65.f,95.f,120.f,125.f})for(float A:{1.1f,1.25f,1.7778f,2.4f,3.55f,4.f})for(float K:{0.f,1.f}){
  auto P=Fit(F,A,K,.65f,.61f);
  assert(P.Radius>0&&P.Distance>P.Radius);
  float H=tan(F*Pi/360.f),V=H/A;
  auto Left=(P.Right-P.Radius)/(P.Distance+P.Radius)/H;
  auto Right=(P.Right+P.Radius)/(P.Distance-P.Radius)/H;
  auto Top=(P.Down-P.Radius)/(P.Distance+P.Radius)/V;
  auto Bottom=(P.Down+P.Radius)/(P.Distance-P.Radius)/V;
  assert(Left>.1f&&Top>.1f&&Right<1.f&&Bottom<1.f);
 }
 Spring A,B;A.Impulse(80);B.Impulse(80);
 for(int I=0;I<60;++I)A.Step(0,1.f/60.f,14);
 for(int I=0;I<120;++I)B.Step(0,1.f/120.f,14);
 assert(std::abs(A.Pos-B.Pos)<.001f&&std::abs(A.Pos)<.01f);
 Motion Y;Y.Cast(1);Y.Update(0,0,0,0,0,false,false,.016f);assert(Y.Recoil.Pos>0);
 Y.Reset();assert(Y.Recoil.Pos==0&&Y.Phase==0);
 Y.Update(1,.8f,-1,1,1,false,true,.04f);Y.Update(1,.8f,0,1,1,true,false,.04f);assert(Y.Land.Pos>0);
}
