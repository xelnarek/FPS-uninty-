"""Portable integration contracts; native draw/appearance still needs UE smoke."""
import json,re,unittest
from pathlib import Path

ROOT=Path(__file__).resolve().parents[1]
P=ROOT/'Source'/'EmberUE'
MAGIC=(P/'EmberMagic.cpp').read_text(encoding='utf-8')
ARENA=(P/'EmberArena.cpp').read_text(encoding='utf-8')
HEADER=(P/'EmberArena.h').read_text(encoding='utf-8')
RULES=(P/'EmberMagicVisual.h').read_text(encoding='utf-8')
MANIFEST={x['name']:x for x in json.loads((ROOT/'Docs'/'verified-export-manifest.json').read_text(encoding='utf-8'))}

def body(name,next_name):
    return MAGIC.split('void AEmberRunner::'+name+'(',1)[1].split('void AEmberRunner::'+next_name+'(',1)[0]

class MagicV3Integration(unittest.TestCase):
    def test_actual_cooked_heads(self):
        for name in ('SM_OrbBolt','SM_LanceBolt','SM_StarBolt'):
            self.assertIn(name,MANIFEST)
            self.assertIn('/Game/Ember/Meshes/'+name+'.'+name,MAGIC)
            self.assertLessEqual(MANIFEST[name]['triangles'],3500)
        pulse=body('Pulse','TickBolts')
        self.assertIn('BoltArt[Kind]',pulse)
        self.assertIn('Part->SetStaticMesh(Art)',pulse)
        self.assertIn('Part->SetMaterial(0,Art->GetMaterial(0))',pulse)
        self.assertIn('EMBER MAGIC V3 CAST',pulse)
    def test_taper_and_impact_geometry(self):
        self.assertIn('/Engine/BasicShapes/Cone.Cone',MAGIC)
        self.assertIn('Tail->SetStaticMesh(TailArt)',MAGIC)
        self.assertIn('PlaceMagicPart(Trail,VisibleEnd-Bolt.Direction*(.5f*Length),-Bolt.Direction,2,Length,Style.TrailWidth)',MAGIC)
        impact=body('ShowImpact','ResetMagicVisuals')
        self.assertIn('Part->SetStaticMesh(Art)',impact)
        self.assertIn('ImpactShape(ImpactForm,Effect.Radius,0.f)',impact)
        self.assertNotIn('SetWorldScale3D(FVector(.09f',impact)
    def test_real_logical_range_and_trace(self):
        pulse=body('Pulse','TickBolts')
        self.assertIn('Bolt.Range=Recipe.Range;Bolt.Form=Form;Bolt.Armament=Armament;Bolt.AttackMode=AttackMode;Bolt.Recipe=Recipe;',pulse)
        self.assertIn('Bolt.Recipe.Spell.Speed*=Trial.BoltSpeed();',pulse)
        self.assertIn('Bolt.VisualInitialRange=Bolt.Range;',pulse)
        self.assertLess(pulse.index('EmberArmory::CanCast'),pulse.index('NextPulse=Mode->Age'))
        self.assertLess(pulse.index('EmberArmory::CanCast'),pulse.index('NextSpecial=Mode->Age'))
        tick=MAGIC.split('void AEmberRunner::TickBolts(',1)[1].split('bool AEmberArenaMode::VerifyArmoryRuntime',1)[0]
        self.assertIn('const auto& Recipe=Bolt.Recipe;',tick)
        self.assertIn('Spec.Speed*Dt',tick)
        self.assertIn('EmberArmory::HitScale(Recipe,Bolt.PierceCount)',tick)
        self.assertIn('EmberArmory::Splash(Recipe,Delta.Size(),*It==Enemy)',tick)
        self.assertIn('Delta.GetSafeNormal2D()*EmberArmory::SplashPush(Recipe,Splash)',tick)
        self.assertNotIn('Delta.GetSafeNormal2D()*Splash*48.f',tick)
        self.assertNotIn('Trial.BoltSpeed()',tick)
        self.assertNotIn('EmberArmory::Recipe(',tick)
        self.assertIn('const float Distance=Bolt.VisualInitialRange-Bolt.Range+Travel;',tick)
        self.assertIn('SweepSingleByChannel(Hit,Bolt.Position,End,FQuat::Identity,ECC_Visibility,',tick)
        self.assertIn('FCollisionShape::MakeSphere(Spec.Radius),Params)',tick)
        self.assertIn('Bolt.Position=End;Bolt.Range-=Travel;',tick)
        self.assertNotRegex(tick,r'Bolt\.Position\s*=\s*Visible')
        self.assertNotRegex(tick,r'SweepSingleByChannel\([^{};]+Visual')
    def test_no_white_blend_and_bounded_core(self):
        self.assertNotIn('FLinearColor::White',MAGIC)
        self.assertIn('Tints[I]*Style.CorePower',MAGIC)
        self.assertIn('Tints[I]*Style.CoronaPower',MAGIC)
        self.assertIn('EmberMagicVisual::CoreFraction(int32(Form),Bow,Recoil)',ARENA)
        self.assertIn('EmberMagicVisual::Style(int32(Form)).CastLight*Kickback',MAGIC)
    def test_only_preallocation(self):
        self.assertIn('BoltCount=24',HEADER);self.assertIn('ImpactCount=8',HEADER);self.assertIn('SparkCount=48',HEADER)
        self.assertIn('SparkPools=3',RULES);self.assertIn('SparksPerPool=16',RULES)
        self.assertIn('Batch->AddInstance(Hidden)',body('SetupMagic','Burst'))
        self.assertNotRegex(MAGIC.split('void AEmberRunner::Burst(',1)[1],r'(NewObject<|SpawnActor<|MaterialInstanceDynamic::Create\(|LoadObject<)')
        self.assertIn('RealHeads==3',MAGIC)
        self.assertIn('EMBER MAGIC V3 READY heads=3 bolts=24 impacts=8 sparks=48 tapered=1',MAGIC)
    def test_reset_and_pause(self):
        reset=body('ResetMagicVisuals','TickSparks')
        for s in ('P=FEmberSpark{}','Bolt=FEmberBolt{}','SparkIndex[Pool]=0','ImpactIndex=0','P:Particles','SetVisibility(false)'):
            self.assertIn(s,reset)
        tick=ARENA.split('void AEmberRunner::Tick(float Dt)',1)[1].split('void AEmberRunner::TickViewModel',1)[0]
        self.assertLess(tick.index('if(!CanRun())return;'),tick.index('TickSparks(Dt)'))
        self.assertLess(tick.index('if(!CanRun())return;'),tick.index('TickBolts(Dt)'))

if __name__=='__main__':unittest.main(verbosity=2)
