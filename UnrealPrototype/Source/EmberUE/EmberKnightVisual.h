#pragma once
// Presentation only. Never used as aim/collision size, HP or attack timing.
namespace EmberKnightVisual {
constexpr float Depth=.15f,Width=.44f,Height=.14f;
constexpr float Red=.47f,Green=.115f,Blue=.025f;
constexpr bool ShowIdleCrest(int kind){return kind!=0;}
static_assert(Depth>0 && Width>Depth && Width<.5f && Height>0 && Height<.2f);
static_assert(Red>Green && Green>Blue && Red<1.f);
}
