import test from "node:test";
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";

const read = (path) => readFileSync(new URL(path, import.meta.url), "utf8");
const magic = read("../Source/EmberUE/EmberMagic.cpp");
const arena = read("../Source/EmberUE/EmberArena.cpp");
const header = read("../Source/EmberUE/EmberArena.h");
const kluska = read("../Source/EmberUE/EmberKluska.cpp");

test("weapon FX use three distinct pooled weapon profiles", () => {
  for (const weapon of ["SM_OrbBolt", "SM_LanceBolt", "SM_StarBolt"]) {
    assert.ok(magic.includes(weapon), "missing projectile asset " + weapon);
  }
  assert.match(magic, /const FLinearColor Tints\[\]\s*=\s*\{/);
  assert.match(magic, /const TCHAR\* SparkNames\[\]\s*=\s*\{/);
  assert.match(magic, /SparkSystems\.Add\(Sparks\)/);
  assert.match(magic, /ImpactFlashes\.Add\(Flash\)/);
  assert.match(magic, /for\(int32 Slot=0;Slot<3;\+\+Slot\)/);
  assert.match(header, /FEmberSpark Particles\[3\]\[SparkCount\]/);
  assert.match(header, /int32 SparkIndex\[3\]/);
  assert.match(header, /TArray<TObjectPtr<UInstancedStaticMeshComponent>> SparkSystems/);
});

test("impact and blood pools are fully implemented and ticked", () => {
  for (const fn of [
    "void AEmberRunner::Burst(",
    "void AEmberRunner::SpawnImpactFX(",
    "void AEmberRunner::SpawnBloodBurst(",
    "void AEmberRunner::TickBlood(",
    "void AEmberRunner::TickSparks("
  ]) assert.ok(magic.includes(fn), "missing implementation " + fn);

  assert.match(header, /FEmberBloodParticle BloodParticles\[BloodParticleCount\]/);
  assert.match(header, /FEmberBloodStain BloodMarks\[BloodStainCount\]/);
  assert.match(header, /bool bLeavesStain=false/);
  assert.match(magic, /BloodDrops=MakePool/);
  assert.match(magic, /BloodStains=MakePool/);
  assert.match(magic, /SweepSingleByChannel[\s\S]{0,180}ECC_WorldStatic/);
  assert.match(magic, /BloodStains->UpdateInstanceTransform/);
  assert.match(magic, /Particle\.bLeavesStain=StainsRemaining>0/);
  assert.match(magic, /Hit\.ImpactNormal\.Z>\.28f&&Particle\.bLeavesStain/);
  assert.match(arena, /TickBlood\(Dt\);/);
});

test("projectile contact triggers weapon-specific impact and damage feedback", () => {
  assert.match(magic, /SpawnImpactFX\(Point,Hit\.ImpactNormal\.GetSafeNormal\(\),Bolt\.Form\)/);
  assert.match(magic, /Burst\(Bolt\.Position[\s\S]{0,180}Bolt\.Form\);/);
  assert.match(magic, /Enemy->ReceivePulse\(this,Damage,[\s\S]{0,180}Bolt\.Form,Point\)/);
  assert.match(magic, /EmberRun::CombatFeedback\(Bolt\.Form\)\.Knockback/);
  assert.match(magic, /SpawnImpactFX\(const FVector& Point,const FVector& Direction,EmberRun::Focus Kind\)/);
  assert.match(magic, /FMath::FRandRange\(bHeavy\?240\.f:155\.f/);
  assert.match(magic, /EmberRun::CombatFeedback\(Kind\)/);
  assert.match(magic, /Profile\.Sparks/);
  assert.match(magic, /Profile\.FlashDuration/);
  assert.match(magic, /Profile\.FlashScale/);
  assert.match(magic, /Profile\.Blood/);
  assert.match(magic, /Profile\.Stains/);
});

test("enemy reactions include controlled knockback, hit flash and blood spray", () => {
  assert.match(header, /void ReceivePulse\(AEmberRunner\* Source,float Power,const FVector& Force,EmberRun::Focus Form=/);
  assert.match(arena, /void AEmberWraith::ReceivePulse\(AEmberRunner\* Source,float Power,const FVector& Force,EmberRun::Focus Form,const FVector& HitPoint\)/);
  assert.match(arena, /PushLeft=\(PushLeft\+Force\)\.GetClampedToMaxSize\(Feedback\.Knockback\*1\.35f\)/);
  assert.match(arena, /EmberRun::CombatFeedback\(Form\)/);
  assert.match(arena, /HitFlash=\.23f/);
  assert.match(arena, /Source->SpawnBloodBurst\(Point,Spray,Form,bFatal\)/);
  assert.match(arena, /FVector Spray=Force\.GetSafeNormal\(\)/);
  assert.match(arena, /-22\.f\*Hit/);
});

test("restarting a run clears active blood particles and persistent stains", () => {
  assert.ok(header.includes("void ResetBloodFX();"));
  assert.ok(magic.includes("void AEmberRunner::ResetBloodFX()"));
  assert.ok(magic.includes("BloodIndex=0;"));
  assert.ok(magic.includes("BloodMarkIndex=0;"));
  assert.ok(magic.includes("BloodParticles[I]=FEmberBloodParticle{};"));
  assert.ok(magic.includes("BloodMarks[I]=FEmberBloodStain{};"));
  assert.ok(magic.includes("BloodDrops->UpdateInstanceTransform(I,HiddenInstance(),true,false,true);"));
  assert.ok(magic.includes("BloodStains->UpdateInstanceTransform(I,HiddenInstance(),true,false,true);"));
  assert.ok(arena.includes("TickSparks(1.f);\n    ResetBloodFX();"));
  assert.ok(magic.includes("if(BloodDrops)BloodDrops->MarkRenderStateDirty();"));
  assert.ok(magic.includes("if(BloodStains)BloodStains->MarkRenderStateDirty();"));
});

test("weapon firing applies bounded camera recoil with a smooth return", () => {
  assert.ok(header.includes("float CameraRecoilPitch=0.f,CameraRecoilYaw=0.f;"));
  assert.ok(magic.includes("const float PitchKick=FMath::Clamp(Kickback*.28f,.16f,.48f);"));
  assert.ok(magic.includes("CameraRecoilPitch=FMath::Min(2.2f,CameraRecoilPitch+PitchKick);"));
  assert.ok(magic.includes("Controller->SetControlRotation(Controller->GetControlRotation()+FRotator(PitchKick,YawKick,0.f));"));
  assert.ok(magic.includes("Controller&&!Mode->IsNativeSmoke()"));
  assert.ok(arena.includes("const float Recovery=1.f-FMath::Exp(-8.f*Dt);"));
  assert.ok(arena.includes("Controller->SetControlRotation(Controller->GetControlRotation()-FRotator(PitchStep,YawStep,0.f));"));
  assert.ok(arena.includes("CameraRecoilPitch=CameraRecoilYaw=0.f;"));
});

test("Kluska rig is created, shown, followed and animated during the game", () => {
  assert.match(arena, /BuildKluskaRig\(\);/);
  assert.match(arena, /EMBER NATIVE FX PASS/);
  assert.match(arena, /Runner->BloodIndex<=0/);
  assert.match(arena, /Runner->KluskaParts\.Num\(\)<48/);
  assert.match(arena, /Runner->KluskaLegRoots\.Num\(\)!=4/);
  assert.match(arena, /for\(UStaticMeshComponent\* Part:KluskaParts\)if\(Part\)Part->SetVisibility\(bHoundVisible,true\)/);
  assert.match(arena, /KluskaRoot\?KluskaRoot->GetComponentLocation\(\)/);
  assert.match(arena, /TickKluskaRig\(Dt,Age,Dt>0\.f\?Step\/Dt:0\.f,Enemy!=nullptr,FaceDirection\)/);
  assert.match(kluska, /KluskaJawRoot/);
  assert.match(kluska, /KluskaLegRoots\.Add\(Hip\)/);
  assert.match(kluska, /KluskaKneeRoots\.Add\(Knee\)/);
  assert.match(kluska, /KluskaEars\.Add\(Ear\)/);
  assert.match(kluska, /KluskaTailRoot/);
  assert.match(kluska, /KluskaTagRoot/);
  assert.match(kluska, /KluskaBlinkClock>=KluskaNextBlink/);
  assert.doesNotMatch(kluska, /KluskaBlinkNext/);
});

console.log("EMBER COMBAT FX PASS: weapon pools, impact flashes, blood spray/stains, enemy reactions and Kluska rig wiring");
