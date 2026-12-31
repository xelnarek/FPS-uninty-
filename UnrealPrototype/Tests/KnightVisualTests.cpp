#include "../Source/EmberUE/EmberKnightVisual.h"
#include "../Source/EmberUE/EmberOrganicVisual.h"
#include "../Source/EmberUE/EmberEnemyRules.h"
#include <cassert>
#include <cstdio>
int main(){
 using namespace EmberKnightVisual;
 using namespace EmberEnemyRules;
 static_assert(!ShowIdleCrest(int(Kind::Knight)));
 static_assert(ShowIdleCrest(int(Kind::Maw)) && ShowIdleCrest(int(Kind::Oracle)) && ShowIdleCrest(int(Kind::BellPriest)) && ShowIdleCrest(int(Kind::Shatterling)) && ShowIdleCrest(int(Kind::CinderGolem)) && ShowIdleCrest(int(Kind::AshWisp)));
 // At the existing maximum radius of 18 cm, marker is 15.84 x 5.04 cm,
 // while the actual 36 cm diameter collision sphere remains unchanged.
 assert(Width*36.f<16.f && Height*36.f<5.1f && Depth*36.f<5.5f);
 assert(Red<1.f && Green<.2f && Blue<.05f);
 assert(VisualStyle(0,false,false,true,false,false)==0);
 assert(VisualStyle(0,false,true,false,false,false)==FxStrike);
 assert(VisualStyle(0,false,false,false,true,false)==FxHit);
 assert(VisualStyle(0,true,false,false,false,false)==FxDeath);
 for(int KindId=0;KindId<VariantCount;++KindId){
   const bool organic=EmberOrganicVisual::AuthoredFace(KindId);
   assert(organic==(KindId==int(Kind::Maw)||KindId==int(Kind::Oracle)));
   if(!organic)continue;
   const auto face=EmberOrganicVisual::Weakpoint(KindId);
   assert(!EmberOrganicVisual::ShowIdleCrest(KindId));
   assert(face.Depth*36.f<5.f&&face.Width*36.f<11.f&&face.Height*36.f<11.f);
   assert(face.Red<.4f&&face.Green<.1f&&face.Blue<.03f);
   assert(VisualStyle(KindId,false,false,true,false,false)==KindId);
   assert(VisualStyle(KindId,false,true,false,false,false)==FxStrike);
   assert(VisualStyle(KindId,false,false,false,true,false)==FxHit);
   assert(VisualStyle(KindId,true,false,false,false,false)==FxDeath);
 }
 std::puts("EMBER KNIGHT VISUAL RULES PASS: small independent Knight/Maw/Oracle slits, no idle crest, original tell/strike/hit/death styles");
}
