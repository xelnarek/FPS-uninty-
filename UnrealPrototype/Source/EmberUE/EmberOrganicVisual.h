#pragma once
// Presentation only; no changes to collision/weakpoint queries, movement or attacks.
namespace EmberOrganicVisual {
struct Marker { float Depth,Width,Height,Red,Green,Blue; };
constexpr bool AuthoredFace(int kind){return kind==1||kind==2;}
constexpr Marker Weakpoint(int kind){
    // Slender claw/eye seams, never a full sphere covering the anatomy.
    return kind==1?Marker{.12f,.29f,.10f,.32f,.043f,.014f}:
                   Marker{.13f,.13f,.30f,.29f,.075f,.018f};
}
constexpr bool ShowIdleCrest(int kind){return !AuthoredFace(kind);}
static_assert(Weakpoint(1).Depth<.15f && Weakpoint(2).Depth<.15f);
}
