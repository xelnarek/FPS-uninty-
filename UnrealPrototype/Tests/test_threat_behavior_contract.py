"""Portable checks of actual actor wiring, not a substitute for native gameplay."""
import unittest
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
P=ROOT/'Source'/'EmberUE'
ARENA=(P/'EmberArena.cpp').read_text(encoding='utf-8')
HEADER=(P/'EmberArena.h').read_text(encoding='utf-8')
RULES=(P/'EmberThreatBehavior.h').read_text(encoding='utf-8')
TICK=ARENA.split('void AEmberWraith::Tick(float Dt)',1)[1].split('bool AEmberWraith::IsWeakPoint',1)[0]
SUPPORT=ARENA.split('AEmberWraith* AEmberWraith::CurrentSupport(',1)[1].split('void AEmberWraith::BeginDeath()',1)[0]

class ThreatWiring(unittest.TestCase):
    def test_gate_scope(self):
        self.assertIn('SpecFor(KindId,GateRole==EmberEclipse::Gate::None),GateRole',HEADER)
        self.assertIn('const bool bOrdinary=GateRole==EmberEclipse::Gate::None;',TICK)
        for use in ('ApproachFlank(KindId,Distance,S.Trigger,BaseFlank,bOrdinary)',
                    'LingeringZone(KindId,bOrdinary)', 'Recovery(KindId,bOrdinary,Distance,Attack.Left,S.Recovery,Dt)',
                    'ReverseAfterRecovery(KindId,bOrdinary)'):
            self.assertIn(use,TICK)
        self.assertIn('GateRole!=EmberEclipse::Gate::None',SUPPORT)
    def test_oracle_and_maw_real_behavior(self):
        self.assertIn('KindId==1?Attack.StrikeStep(Dt):0.f',TICK)
        self.assertIn('MoveSwept(LockedDirection*S.RushSpeed*RushDt)',TICK)
        self.assertIn('LingeringZone(KindId,bOrdinary)&&Attack.StrikeStep(Dt)>0.f',TICK)
        self.assertIn('ApplyImpact(Target,WarningCenter)',TICK)
        self.assertIn('Attack.ConsumeImpact()',ARENA.split('void AEmberWraith::ApplyImpact(',1)[1].split('AEmberWraith* AEmberWraith::CurrentSupport(',1)[0])
        self.assertIn('MoveSwept((-Dir*Slip.Retreat+Tangent*(Side*Slip.Orbit))*(S.Speed*Slip.Seconds))',TICK)
    def test_ally_support_real_bounded_heal(self):
        self.assertIn('SupportScanLeft=SupportScanInterval',SUPPORT)
        self.assertIn('Examined<SupportScanCap',SUPPORT)
        self.assertIn('Ally->Durability=FMath::Min(Ally->MaximumDurability,Ally->Durability+Heal)',SUPPORT)
        self.assertIn('CurrentSupport(SupportRadius,WarningCenter)',SUPPORT)
        self.assertIn('CurrentSupport(EmberThreatBehavior::SupportRadius,GetActorLocation())',TICK)
        self.assertIn('if(KindId==3&&bOrdinary)ReleaseSupport();',TICK)
        self.assertLess(TICK.index('if(Event==Transition::Released&&KindId!=1)'),TICK.index('ReleaseSupport()'))
        self.assertNotIn('SpawnActor',SUPPORT)
        self.assertNotIn('Reward(',SUPPORT)
        self.assertIn('MaximumDurability=Durability;',ARENA)
    def test_pause_edge_and_reset(self):
        self.assertLess(TICK.index('if(!G||!G->CanPlay())return;'),TICK.index('UpdateSupportTarget(Dt)'))
        self.assertIn('SupportTarget.Reset();SupportScanLeft=0.f;',ARENA)
        self.assertIn('To.X*=Limit/Radius;To.Y*=Limit/Radius',ARENA)
        self.assertIn('AddActorWorldOffset(To-P,true,&Hit)',ARENA)
        self.assertNotIn('SpawnActor',TICK)
        self.assertIn('SupportScanCap=48',RULES)
if __name__=='__main__':unittest.main(verbosity=2)
