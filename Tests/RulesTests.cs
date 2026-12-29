using System;
using EmberArena;
static class RulesTests
{
    static void Check(bool success, string label) { if (!success) throw new Exception(label); }
    static void Main()
    {
        var p = new ArenaRules();
        Check(p.Level == 1 && p.SprayRate == 20 && p.BurstCount == 10 && !p.HomingReady && !p.SpendHoming(), "start");
        for (int i=0;i<9;i++) Check(!p.Collect(),"no early level");
        Check(p.Collect() && p.Level == 2 && p.BurstCount == 20,"10 gems");
        for (int i=0;i<59;i++) Check(!p.Collect(),"no early level 3");
        Check(p.Collect() && p.Level == 3 && p.Charges == 0 && !p.HomingReady && p.SprayRate == 40,"70 gems unlock");
        for(int i=0;i<149;i++) Check(!p.Collect(),"charge accrual");
        Check(p.HomingReady && p.SpendHoming() && p.Charges==148,"charge cost");
        Check(!p.Collect() && p.Charges==149,"unspent threshold");
        Check(p.Collect() && p.Level==4 && p.Charges==0 && p.SprayRate==100 && p.BurstCount==60,"150 unspent");
        Check(!p.SpendHoming() && !p.Collect() && p.Charges==1 && p.HomingReady && p.SpendHoming() && !p.HomingReady,"level 4 charge");
        Check(ArenaRules.ClampFrame(2f)==.05f && ArenaRules.ClampFrame(-1f)==0f,"clamped time");
        Check(ArenaRules.AtFloor(24,0) && !ArenaRules.AtFloor(24.1f,0),"edge");
        Check(!ArenaRules.Magnet(true,0,true) && !ArenaRules.Magnet(false,.1f,true) && ArenaRules.Magnet(false,0,true),"magnet");
        Check(ArenaRules.FallDeath(-6.51f) && !ArenaRules.FallDeath(-6.5f),"void");
        p.Reset(); Check(p.Gems==0 && p.Level==1 && p.Charges==0,"reset");
        var relic=new RelicRules();
        Check(!relic.Choose(PerkKind.Focus)&&!relic.AbsorbContact(),"no free upgrades or ward");
        relic.Offer();Check(relic.Choose(PerkKind.Strider)&&!relic.Choose(PerkKind.Strider)&&Math.Abs(relic.SpeedMultiplier-1.10f)<.001f,"one perk per milestone");
        relic.Activate(RelicKind.Haste);Check(Math.Abs(relic.SpeedMultiplier-1.35f)<.001f,"haste stacks with perk");
        relic.Tick(10.01f);Check(Math.Abs(relic.SpeedMultiplier-1.10f)<.001f,"haste expiry");
        relic.Offer();Check(relic.Choose(PerkKind.Resonance)&&relic.MagnetRadius==12,"resonance");
        relic.Activate(RelicKind.Gravity);Check(relic.MagnetRadius==17 && relic.MagnetAcceleration>1.5f,"gravity buff");
        relic.Tick(12.01f);Check(relic.MagnetRadius==12,"gravity expiry");
        relic.Activate(RelicKind.Veil);Check(relic.AbsorbContact()&&relic.Remaining(RelicKind.Veil)==0,"ward spent once");
        Check(relic.AbsorbContact(),"ward brief grace");relic.Tick(1.11f);Check(!relic.AbsorbContact(),"grace expiry");
        relic.Offer();Check(relic.Choose(PerkKind.Focus)&&Math.Abs(relic.AccuracyMultiplier-.88f)<.001f,"focus");
        relic.Reset();Check(relic.Picks==0&&relic.SpeedMultiplier==1&&relic.MagnetRadius==10&&!relic.ChoicePending&&!relic.AbsorbContact(),"relic reset");
        var bossQueue=new BossDebutQueue();Check(bossQueue.Request(false)&&!bossQueue.Pending,"on-time oracle");
        Check(!bossQueue.Request(true)&&bossQueue.Pending&&!bossQueue.Release(true),"busy boss queue");
        Check(bossQueue.Release(false)&&!bossQueue.Release(false),"deferred oracle exactly once");
        bossQueue.Request(true);bossQueue.Reset();Check(!bossQueue.Pending&&!bossQueue.Release(false),"restart clears boss queue");
        Check(ArenaControlRules.Layout(-3)==0&&ArenaControlRules.Layout(10)==3,"touch layout bounds");
        Check(Math.Abs(ArenaControlRules.TouchX(.91f,1)-.09f)<.001f&&ArenaControlRules.TouchX(.91f,0)==.91f,"handedness");
        Check(ArenaControlRules.ButtonScale(2)<1&&ArenaControlRules.ButtonScale(3)>1,"touch scales");
        Check(ArenaControlRules.Fov(140)==110&&ArenaControlRules.Fov(40)==70&&ArenaControlRules.Opacity(.1f)==.35f,"settings bounds");
        Check(ArenaControlRules.EdgeDanger(0,0)==0&&ArenaControlRules.EdgeDanger(22,0)==.5f&&ArenaControlRules.EdgeDanger(24,0)==1,"edge feedback");
        var score=new RunScore();score.Kill();score.Tick(1);score.Kill();Check(score.Combo==2&&score.Kills==2&&score.PeakCombo==2,"combo chain");
        score.Tick(3);Check(score.Combo==0&&score.Kills==2&&score.PeakCombo==2,"combo expiry");
        score.Kill();Check(score.Combo==1&&score.PeakCombo==2,"peak survives expiry");score.Reset();Check(score.Kills==0&&score.PeakCombo==0,"score reset");
        Check(FocusRules.Next(FocusMode.Daggers,1)==FocusMode.Daggers&&FocusRules.Next(FocusMode.Daggers,2)==FocusMode.Lance,"focus unlock");
        Check(FocusRules.Next(FocusMode.Lance,2)==FocusMode.Daggers&&FocusRules.Next(FocusMode.Lance,3)==FocusMode.Scythe,"focus cycle");
        Check(!FocusRules.Unlocked(FocusMode.Scythe,2)&&FocusRules.Unlocked(FocusMode.Scythe,3),"scythe unlock");
        Check(FocusRules.Count(FocusMode.Lance)==1&&FocusRules.Count(FocusMode.Scythe)==7&&FocusRules.Interval(FocusMode.Lance)<FocusRules.Interval(FocusMode.Scythe),"distinct attack rhythms");
        Check(FocusRules.ThreatSector(-5,0,5)==0&&FocusRules.ThreatSector(5,0,5)==1&&FocusRules.ThreatSector(0,-5,5)==2,"threat directions");
        Check(FocusRules.ThreatSector(0,5,5)==-1&&FocusRules.ThreatSector(9,0,9)==-1,"visible/distant suppression");
        Check(MobileDisplayRules.RenderWidth(360,2400,1080,true)==800,"20:9 Android fills its aspect");
        Check(MobileDisplayRules.RenderWidth(360,1080,2400,true)==162,"portrait fallback aspect");
        Check(MobileDisplayRules.RenderWidth(360,2400,1080,false)==640,"desktop classic 16:9");
        Check(MobileDisplayRules.RenderWidth(540,0,0,true)==960,"startup zero size");
        Check(MobileDisplayRules.WidthMatch(1080,2400)&&!MobileDisplayRules.WidthMatch(2400,1080),"menu safe scaling axis");
        Check(Math.Abs(MobileDisplayRules.TouchLookScale(1440)-.5f)<.001f&&Math.Abs(MobileDisplayRules.TouchLookScale(720)-1f)<.001f,"normalized touch look");
        Check(MobileDisplayRules.StreakLength(0,46)==0&&MobileDisplayRules.StreakLength(.08f,46)>1f&&MobileDisplayRules.StreakLength(3,46)<=1.4f,"bounded tracer at spawn and travel");
        Check(!AtmosphereRules.Enrage(.36f,false)&&AtmosphereRules.Enrage(.35f,false)&&!AtmosphereRules.Enrage(.20f,true)&&!AtmosphereRules.Enrage(0,false),"single boss phase");
        Check(AtmosphereRules.ThreatIntensity(.8f,.2f,false)==.8f&&AtmosphereRules.ThreatIntensity(.1f,.2f,true)==.45f,"ambient threat");
        Check(AtmosphereRules.NextPalette(0,0)==0&&AtmosphereRules.NextPalette(0,30)==1&&AtmosphereRules.NextPalette(1,60)==2&&AtmosphereRules.NextPalette(2,120)==3,"palette unlock cycle");
        Check(!AtmosphereRules.PaletteUnlocked(3,119)&&AtmosphereRules.PaletteUnlocked(3,120),"palette record threshold");
        Check(WaveBudget.Cap(0)==6&&WaveBudget.Cap(60)==13&&WaveBudget.Cap(200)==22,"wave budget phases");
        Check(!WaveBudget.NormalReleaseAllowed(3,3,6)&&WaveBudget.NormalReleaseAllowed(3,3,5)&&!WaveBudget.NormalReleaseAllowed(2,3,0),"wave pacing and cap");
        Check(WaveBudget.QueueLimit(0)==12&&WaveBudget.QueueLimit(200)==26&&WaveBudget.Interval(0)>WaveBudget.Interval(120),"bounded backlog and progression");
        Check(WaveBudget.BonusGem(4,1)&&!WaveBudget.BonusGem(5,1)&&!WaveBudget.BonusGem(4,3),"early reward pacing");
        Check(MotionRules.WishSpeed(false,1,11.4f)==2.8f&&MotionRules.WishSpeed(true,1,11.4f)==11.4f,"quakelike air wish");
        Check(MotionRules.CanJump(.1f,false,.03f)&&!MotionRules.CanJump(.1f,false,0)&&!MotionRules.CanJump(0,true,0),"buffer/coyote");
        Check(MotionRules.TapBurstRemaining(10)==9&&MotionRules.TapBurstRemaining(40)==39,"instant first attack counted in burst");
        Console.WriteLine("Arena, relic, boss queue, controls, score and focus rules PASS");
    }
}
