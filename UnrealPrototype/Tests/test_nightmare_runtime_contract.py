from pathlib import Path
import unittest
S=Path(__file__).resolve().parents[1]/'Source/EmberUE'
class NightmareIntegration(unittest.TestCase):
 def test_model_and_budget(self):
  n=(S/'EmberNightmare.cpp').read_text();a=(S/'EmberArena.cpp').read_text()
  self.assertIn('if(!Fits(Mesh,Kind))return false',n)
  for name in ['SM_BoneBreaker','SM_WhisperMother','SM_GraveReaper']:self.assertIn(name,n);self.assertIn(name,a)
  self.assertIn('!NightmareAssets()||ActiveWraiths>=48',n)
  self.assertIn('G->ReserveAttack(KindId==Mother)&&Attack.Begin(S)',n)
  self.assertIn('++SpawnNumber;++ActiveWraiths',a)
 def test_actual_counterplay(self):
  n=(S/'EmberNightmare.cpp').read_text();a=(S/'EmberArena.cpp').read_text();m=(S/'EmberMagic.cpp').read_text()
  self.assertIn('Power=FilterNightmareDamage(Power,Incoming,bWeak)',a)
  self.assertIn('Recipe.Push,Weak)',m)
  self.assertIn('WhisperChannel.Interrupt(Power,Attack.State)',n)
  self.assertIn('G->ApplyNightmareStress(Target,Loss)',n)
  self.assertIn('RitualMind.ApplyPressure(Loss,BellRuntimeLive())',n)
  self.assertIn('Runner->Trial.AddDread(Loss)',n)
  self.assertIn('AddActorWorldOffset(FVector(0,0,DeltaZ),true)',n)
  self.assertIn('MoveSwept(LockedDirection*Travel)',n)
  self.assertIn('LandingContains(XY(WarningCenter)',n)
  self.assertEqual(n.count('Attack.ConsumeImpact()'),2)
 def test_native_actual_fixture_and_preservation(self):
  n=(S/'EmberNightmare.cpp').read_text();a=(S/'EmberArena.cpp').read_text()
  self.assertIn('if(Nightmare()){TickNightmare(G,Target,Dt);return;}',a)
  self.assertIn('if(!VerifyNightmareRuntime(Runner))return Fail',a)
  self.assertIn('GetWorld()->LineTraceSingleByChannel',n)
  self.assertIn('return Center&&!E->IsWeakPoint(Miss)',n)
  self.assertEqual(n.count('&&ProbeWeak()'),3)
  self.assertIn('Runner->Trial.Dread==AwayDread',n)
  self.assertIn('MaximumZ>E->GroundZ+45.f',n)
  self.assertIn('Runner->Kills==Prior+1',n)
if __name__=='__main__':unittest.main()
