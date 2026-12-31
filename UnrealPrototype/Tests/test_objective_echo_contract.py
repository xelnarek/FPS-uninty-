"""Objective integration and native gate contracts; no native success implied."""
from pathlib import Path
import unittest
ROOT=Path(__file__).resolve().parents[1]
SRC=ROOT/'Source'/'EmberUE'
R=(SRC/'EmberRitual.cpp').read_text(); A=(SRC/'EmberArena.cpp').read_text(); U=(SRC/'EmberArenaUI.cpp').read_text(); Q=(ROOT/'Tools'/'NativeQA.ps1').read_text()
class ObjectiveWiring(unittest.TestCase):
 def test_accepted_only_seal_reward(self):
  H=R.split('bool AEmberArenaMode::AcceptRitualSeal(',1)[1].split('void AEmberArenaMode::UpdateRitual(',1)[0]
  self.assertLess(H.index('Rules(Ritual.ActiveRisk()).SealCharge'),H.index('if(!Ritual.Report(Stage,Serial,Event::Seal))return false;'))
  self.assertLess(H.index('if(!Ritual.Report(Stage,Serial,Event::Seal))return false;'),H.index('if(SealCharge)BellEye.CreditSeal(Stage,Index);'))
  self.assertLess(H.index('if(SealCharge)BellEye.CreditSeal(Stage,Index);'),H.index('CreditSealEcho(int32(Ritual.Sealed()),Roll)'))
  for banned in ('Reward(', 'RecordRitualDefeat(', 'BankBookRun(', 'HealedAfterKill(', 'Trial.Kill('):self.assertNotIn(banned,H)
 def test_draft_precedes_urn(self):
  T=R.split('void AEmberArenaMode::UpdateRitual(',1)[1].split('bool AEmberArenaMode::ChooseRitual(',1)[0]
  self.assertLess(T.index('AcceptRitualSeal(Runner,SealStage,SealIndex,++RitualSerial)'),T.index('if(!CanPlay())return;'))
  self.assertLess(T.index('if(!CanPlay())return;'),T.index('Screen::RitualUrn'))
  self.assertIn('if(Accepted&&bRitual&&Runner->Trial.OpenPendingDraft(',U)
  self.assertIn('Runner->WeaponMastery.Credit(Runner->Armament,Gift,Accepted)',U)
 def test_required_native_fixtures(self):
  self.assertEqual(Q.count("'-EmberObjectiveEchoSmoke','-EmberRitualSmoke'"),2)
  self.assertGreaterEqual(Q.count("'EMBER NATIVE OBJECTIVE ECHO PASS'"),5)
  self.assertIn('TEXT("EmberObjectiveEchoSmoke")))&&!VerifyRitualRuntime(Runner)',A)
  self.assertIn('Runner->Trial.LastSealEcho!=int32(Ritual.Sealed())',R)
  self.assertIn('BellEye.Charges()!=ChargeBefore||Ritual.Sealed()!=HuntSeals+1',R)
  self.assertIn('AcceptRitualSeal(Runner,2,0,RitualSerial)',R)
  for marker in ('EMBER NATIVE PACT ARMORY PASS','EMBER NATIVE LARGE THREATS PASS','EMBER NATIVE NIGHTMARE VISUAL PASS','EMBER NATIVE BELL EYE PASS','EMBER NATIVE RITUAL MIND PASS','EMBER NATIVE RITUAL BOOK PASS'):self.assertIn(marker,Q)
if __name__=='__main__':unittest.main(verbosity=2)
