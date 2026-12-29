using System;
using EmberArena;
static class RulesTests
{
    static void Check(bool success, string label) { if (!success) throw new Exception(label); }
    static void Main()
    {
        var p = new ArenaRules();
        Check(p.Level == 1 && p.SprayRate == 20 && p.BurstCount == 10 && !p.SpendHoming(), "start");
        for (int i=0;i<9;i++) Check(!p.Collect(),"no early level");
        Check(p.Collect() && p.Level == 2 && p.BurstCount == 20,"10 gems");
        for (int i=0;i<59;i++) Check(!p.Collect(),"no early level 3");
        Check(p.Collect() && p.Level == 3 && p.Charges == 0 && p.SprayRate == 40,"70 gems unlock");
        for(int i=0;i<149;i++) Check(!p.Collect(),"charge accrual");
        Check(p.SpendHoming() && p.Charges==148,"charge cost");
        Check(!p.Collect() && p.Charges==149,"unspent threshold");
        Check(p.Collect() && p.Level==4 && p.Charges==0 && p.SprayRate==100 && p.BurstCount==60,"150 unspent");
        Check(!p.SpendHoming() && !p.Collect() && p.Charges==1 && p.SpendHoming(),"level 4 charge");
        Check(ArenaRules.ClampFrame(2f)==.05f && ArenaRules.ClampFrame(-1f)==0f,"clamped time");
        Check(ArenaRules.AtFloor(24,0) && !ArenaRules.AtFloor(24.1f,0),"edge");
        Check(!ArenaRules.Magnet(true,0,true) && !ArenaRules.Magnet(false,.1f,true) && ArenaRules.Magnet(false,0,true),"magnet");
        Check(ArenaRules.FallDeath(-6.51f) && !ArenaRules.FallDeath(-6.5f),"void");
        p.Reset(); Check(p.Gems==0 && p.Level==1 && p.Charges==0,"reset");
        Console.WriteLine("Arena rules PASS");
    }
}
