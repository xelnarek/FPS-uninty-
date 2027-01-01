using System;
using EmberArena;
static class RulesTests
{
    static void Check(bool success, string label) { if (!success) throw new Exception(label); }
    static bool heroDefault(EmberProfile p)=>HeroRules.Speed(p.selectedHero)==1&&HeroRules.Hp(p.selectedHero)==0&&HeroRules.StartForm(p.selectedHero)==FocusMode.Daggers;
    static void CheckForge(){
        var p=new EmberProfile{shopVersion=2,credits=149};
        p.Repair();
        var export=new EchoArchive{format=1,profile=p};
        Check(export.Valid()&&!p.SelectCore(1)&&!p.SelectCore(-1),"legacy empty cores and level lock");
        p.experience=EmberProfile.Threshold(2);
        Check(p.SelectCore(1)&&p.activeCore==1&&p.credits==149&&!p.SelectCore(2),"first core free");
        p.experience=EmberProfile.Threshold(6);
        Check(p.SelectCore(2)&&p.credits==89&&!p.SelectCore(3)&&p.activeCore==2,"failed purchase preserves loadout");
        Check(p.SelectCore(1)&&p.SelectCore(2)&&p.SelectCore(2)&&p.credits==89&&p.activeCore==0,"switch free, unequip");
        p.credits++;
        Check(p.SelectCore(3)&&p.credits==0&&p.Level==6&&export.Valid(),"purchase does not spend XP");
        p.activeCore=9;Check(!export.Valid(),"reject invalid equipment");p.Repair();Check(p.activeCore==0,"repair equipment");
        p.unlockedCores=8;Check(!export.Valid(),"reject invalid core mask");
        for(int mode=0;mode<5;mode++){
            var r=new RelicRules();r.StartRun(0);
            Check(!r.EarnRedraw(mode,24,0,2,1,7),"no free mode prize");
            Check(r.EarnRedraw(mode,mode==0?25:0,mode==1?1:0,mode==2?3:0,mode==3?2:1,mode==4?8:0)&&r.Rerolls==2,"mode-specific reward");
            Check(!r.EarnRedraw(mode,99,9,9,3,99)&&r.Rerolls==2,"no duplicate reward");
            r.StartRun(0);Check(!r.RedrawEarned&&r.Rerolls==1,"reward reset");
        }
        for(int h=0;h<7;h++)for(int f=0;f<5;f++)for(int seed=1;seed<=32;seed++){
            var r=new RelicRules();r.StartRun(0);var rng=new ArenaRandom(seed);var form=(FocusMode)f;
            for(int turn=0;turn<3&&!r.Evolved(form);turn++){
                r.Draft(rng,form,h);
                var a=r.OfferedAt(0);var b=r.OfferedAt(1);var c=r.OfferedAt(2);
                Check(r.Ingredient(form,a)&&a!=b&&b!=c&&a!=c,"distinct viable draft");
                Check(r.Awakened(h)||a==RelicRules.AwakeningGift(h)||b==RelicRules.AwakeningGift(h),"class route");
                Check(r.Choose(a),"weapon route");
            }
            Check(r.Evolved(form),"reachable evolution");
            r.Offer();if(!r.Awakened(h))Check(r.Choose(RelicRules.AwakeningGift(h)),"claim class gift");
            Check(r.Awakened(h),"awaken class");r.Reset();Check(!r.Awakened(h),"reset awakening");
        }
        Console.WriteLine("Forge: purchases, 5 modes and 1120 weapon/class drafts passed.");
    }
    static void CheckSkullSafety(){
        var tokens=new SkullAttackTokenManager();
        Check(tokens.ActiveCount==0&&tokens.TryAcquire(101)&&tokens.TryAcquire(202)&&
            !tokens.TryAcquire(303)&&tokens.TryAcquire(101)&&tokens.ActiveCount==2,"skull attacks capped at two with idempotent acquire");
        Check(!tokens.Release(404)&&tokens.Release(101)&&tokens.ActiveCount==1&&
            tokens.TryAcquire(303)&&!tokens.TryAcquire(404)&&tokens.Holds(202),"skull attack tokens release and reuse");
        tokens.Reset();Check(tokens.ActiveCount==0&&!tokens.Release(202)&&tokens.TryAcquire(int.MinValue),"skull attack token reset and full integer ID range");
        Check(Math.Abs(SkullSafetyRules.CameraPush(1f)-.45f)<.001f&&SkullSafetyRules.CameraPush(1.45f)==0&&
            SkullSafetyRules.CameraPush(2f)==0&&SkullSafetyRules.CameraPush(float.NaN)==0&&
            SkullSafetyRules.CameraPush(float.PositiveInfinity)==0,"skull camera keep-out distance and invalid values");
        Console.WriteLine("Skull safety: two attack tokens, release/reset and camera clearance PASS.");
    }
    static void Main()
    {
        CheckSkullSafety();
        CheckForge();
        Check(MobileAssistRules.AutoShot(true,false,false,1,7,9)&&!MobileAssistRules.AutoShot(false,false,false,1,7,9)&&
            !MobileAssistRules.AutoShot(true,false,true,1,7,9)&&!MobileAssistRules.AutoShot(true,true,false,1,7,9)&&
            !MobileAssistRules.AutoShot(true,false,false,.97f,8,9)&&!MobileAssistRules.AutoShot(true,false,false,1,10,9),"auto fire priority and visibility");
        Check(PolishCountRules.Format(0,"cel","cele","celów")=="0 celów"&&
            PolishCountRules.Format(1,"cel","cele","celów")=="1 cel"&&
            PolishCountRules.Format(2,"cel","cele","celów")=="2 cele"&&
            PolishCountRules.Format(4,"cel","cele","celów")=="4 cele"&&
            PolishCountRules.Format(5,"cel","cele","celów")=="5 celów"&&
            PolishCountRules.Format(12,"cel","cele","celów")=="12 celów"&&
            PolishCountRules.Format(14,"cel","cele","celów")=="14 celów"&&
            PolishCountRules.Format(22,"cel","cele","celów")=="22 cele"&&
            PolishCountRules.Format(25,"cel","cele","celów")=="25 celów"&&
            PolishCountRules.Format(int.MinValue,"cel","cele","celów")=="-2147483648 celów",
            "Polish HUD count agreement, teens and integer bounds");
        var mapEdge=TacticalMapRules.Project(24,0);
        var mapDiagonal=TacticalMapRules.Project(24,24);
        Check(mapEdge.X==1&&mapEdge.Y==0&&Math.Abs(mapDiagonal.X*mapDiagonal.X+mapDiagonal.Y*mapDiagonal.Y-1)<.0001f,
            "tactical map normalized projection");
        var mapSafe=TacticalMapRules.Project(24,24,0);
        Check(mapSafe.X==0&&mapSafe.Y==0&&
            !TacticalMapRules.Visible(1,9,true,false,0)&&
            !TacticalMapRules.Visible(1,-1,true,false)&&
            TacticalMapRules.Visible(81,9,true,false)&&
            !TacticalMapRules.Visible(81.01f,9,true,false)&&
            !TacticalMapRules.Visible(1,float.NaN,true,false)&&
            !TacticalMapRules.Visible(1,9,false,false)&&
            !TacticalMapRules.Visible(1,9,true,true),
            "tactical map rejects invalid radius, fog, frustum and occlusion");
        var noObstacles=new CaptionBox[0];
        Check(TacticalMapRules.TryPlacePreferred(960,540,noObstacles,out var mapBox)&&
            TacticalMapRules.Clear(mapBox,960,540,noObstacles),
            "tactical map finds a safe HUD slot");
        var fullyBlocked=new[]{new CaptionBox(0,0,960,540)};
        Check(!TacticalMapRules.TryPlacePreferred(960,540,fullyBlocked,out _),
            "tactical map hides rather than covering a fully reserved screen");
        var style=new RunRewards();style.Begin();
        Check(style.CounterBonus(0,1)==0&&style.CounterBonus(1,1)==4&&style.CounterBonus(1,1)==0&&style.CounterBonus(2,0)==0,"one earned counter per dodge");
        Check(style.DiscoveryBonus(3,1)==22&&style.DiscoveryBonus(3,1)==0&&style.DiscoveryBonus(7,3)==16,"new recipes only");
        var styleBank=new EmberProfile();
        Check(style.Bank(styleBank,0,0)&&styleBank.experience==42&&styleBank.credits==42&&style.DiscoveryBonus(15,7)==0&&style.CounterBonus(3,1)==0,"bank once");
        style.Begin();Check(style.Earned==0&&style.DiscoveryBonus(1,0)==6,"new run resets bonuses");
        Check(EmberOptics.Bloom(0,false,1,1,1)==0,"low quality optics");
        foreach(bool mobile in new[]{true,false}){
            float idle=EmberOptics.Bloom(2,mobile,0,0,0);
            Check(EmberOptics.Bloom(2,mobile,0,0,1)>idle&&EmberOptics.Bloom(2,mobile,0,1,0)>idle,"shot and impact both drive bloom");
            Check(EmberOptics.Bloom(2,mobile,1,1.4f,1.5f)<=(mobile?.32f:.64f),"bloom cap");
            Check(EmberOptics.Threshold(1,true,mobile)<EmberOptics.Threshold(0,true,mobile)&&EmberOptics.Threshold(1,false,mobile)==.86f,"adaptive HDR prefilter and SDR fallback");
        }
        CampaignRulesTests.Run();
        WeatherRulesTests.Run();
        Check(FocusAlternate.Count(FocusMode.Daggers)==3&&FocusAlternate.Count(FocusMode.Lance)==2&&FocusAlternate.Count(FocusMode.Scythe)==5&&FocusAlternate.Count(FocusMode.EmberStar)==3&&FocusAlternate.Count(FocusMode.StormOrb)==1,"all five weapons have distinct PPM attack patterns");
        Check(FocusAlternate.Guided(FocusMode.Daggers)&&!FocusAlternate.Guided(FocusMode.Lance)&&FocusAlternate.Guided(FocusMode.EmberStar)&&FocusAlternate.Guided(FocusMode.StormOrb)&&FocusAlternate.Cooldown(FocusMode.StormOrb)>FocusAlternate.Cooldown(FocusMode.Lance),"alternative attack guidance and cadence");
        Check(WeaponDropRules.Cadence(0)==8&&WeaponDropRules.Cadence(4)==12&&!WeaponDropRules.Due(7,10,0)&&WeaponDropRules.Due(10,10,0)&&WeaponDropRules.Due(2,10,2),"rare weapon drop cadence and boss pity");
        Check(WeaponDropRules.Choose(0,DropWeaponKind.None)==DropWeaponKind.RiftRepeater&&WeaponDropRules.Choose(0,DropWeaponKind.RiftRepeater)!=DropWeaponKind.RiftRepeater&&WeaponDropRules.Valid(DropWeaponKind.SoulRipper),"three-item weapon pool avoids consecutive duplicate");
        foreach(var priorDrop in new[]{DropWeaponKind.RiftRepeater,DropWeaponKind.GravityMaul,DropWeaponKind.SoulRipper}){
            int[] counts=new int[4];for(int roll=0;roll<10000;roll++)counts[(int)WeaponDropRules.Choose(roll,priorDrop)]++;
            Check(counts[(int)priorDrop]==0&&counts[0]==0&&Array.FindAll(counts,x=>x==5000).Length==2,"unbiased alternate weapon cache choices");
        }
        Check(WeaponDropRules.FireInterval(DropWeaponKind.RiftRepeater)<WeaponDropRules.FireInterval(DropWeaponKind.GravityMaul)&&WeaponDropRules.ProjectileSpeedMultiplier(DropWeaponKind.RiftRepeater)>1&&WeaponDropRules.ProjectileSpeedMultiplier(DropWeaponKind.GravityMaul)<1&&WeaponDropRules.ChainJumps==2,"drop weapons have distinct rate, velocity and chain roles");
        Check(EnemyTacticsRules.WraithFeint(.96f,10f,4f,3f)&&!EnemyTacticsRules.WraithFeint(.8f,10f,4f,3f)&&!EnemyTacticsRules.WraithFeint(.96f,19f,4f,3f)&&!EnemyTacticsRules.WraithFeint(.96f,10f,2f,3f)&&!EnemyTacticsRules.WraithFeint(float.NaN,10f,4f,3f),"wraith only changes flank when aimed at within range and cooldown");
        var frostBuild=new RelicRules();Check(Math.Abs(frostBuild.ChillDuration-.85f)<.001f&&frostBuild.PerfectEvadeHeal==0,"baseline unchanged");
        frostBuild.Offer();Check(frostBuild.Choose(PerkKind.Salt),"salt first");frostBuild.Offer();Check((frostBuild.SynergyUnlocks(PerkKind.Anchor)&128)!=0&&frostBuild.Choose(PerkKind.Anchor)&&frostBuild.HasSynergy(7)&&Math.Abs(frostBuild.ChillDuration-1.65f)<.001f,"Mrozna Kotwica real slow duration");
        frostBuild.Reset();frostBuild.Offer();Check(frostBuild.Choose(PerkKind.Harvest),"harvest first");frostBuild.Offer();Check((frostBuild.SynergyUnlocks(PerkKind.Counterpulse)&256)!=0&&frostBuild.Choose(PerkKind.Counterpulse)&&frostBuild.HasSynergy(8)&&frostBuild.PerfectEvadeHeal==6,"Krwawa Kontra heals on fresh dodge");
        frostBuild.Reset();Check(frostBuild.SynergyMask==0&&frostBuild.PerfectEvadeHeal==0&&Math.Abs(frostBuild.ChillDuration-.85f)<.001f,"reset no synergy effects");
        var newSynergy=new RelicRules();newSynergy.Offer();Check(newSynergy.Choose(PerkKind.Quickfire),"new synergy first gift");newSynergy.Offer();Check((newSynergy.SynergyUnlocks(PerkKind.Focus)&16)!=0&&newSynergy.Choose(PerkKind.Focus)&&newSynergy.HasSynergy(4)&&Math.Abs(newSynergy.FireRate-1.288f)<.001f,"fire synergy preview and actual fire rate");
        newSynergy.Reset();newSynergy.Offer();Check(newSynergy.Choose(PerkKind.Breakwater),"mobility synergy first gift");newSynergy.Offer();Check(newSynergy.Choose(PerkKind.Strider)&&newSynergy.HasSynergy(5)&&Math.Abs(newSynergy.SpeedMultiplier-1.188f)<.001f,"mobility synergy affects movement");
        newSynergy.Reset();newSynergy.Offer();Check(newSynergy.Choose(PerkKind.Counterpulse),"power synergy first gift");newSynergy.Offer();Check(newSynergy.Choose(PerkKind.Capacitor)&&newSynergy.HasSynergy(6)&&Math.Abs(newSynergy.MagicScale-1.10f)<.001f,"power synergy affects magic");
        for(int hero=1;hero<HeroRules.Count;hero++){
            var gift=ClassMastery.Gift(hero);Check((int)gift>=0&&ClassMastery.DamageBonus(hero,HeroRules.StartForm(hero),2)>.119f&&ClassMastery.DamageBonus(hero,(FocusMode)(((int)HeroRules.StartForm(hero)+1)%5),2)==0,"class-specific gift strengthens its own starting form");
        }
        Check(ClassMastery.DamageBonus(0,FocusMode.Daggers,3)==0&&ClassMastery.DamageBonus(1,FocusMode.Daggers,99)<=.18f,"class mastery bounded and classic unchanged");
        Check(RelicRules.Count==17&&RelicRules.SynergyCount==10,"two additional bell gifts and one recipe");
        var odysseyRelics=new RelicRules();odysseyRelics.StartRun(0);
        odysseyRelics.Offer();Check(odysseyRelics.Choose((PerkKind)11),"new blood gift offered");
        odysseyRelics.Offer();Check(odysseyRelics.Choose(PerkKind.Bloodchain),"blood synergy pair");
        Check(odysseyRelics.ChainHealing(3)==12&&odysseyRelics.ChainHealing(4)==0,"blood synergy heals only each third combo");
                Check(odysseyRelics.HasSynergy(0)&&odysseyRelics.SynergyMask==1,"blood bit");
        odysseyRelics.Reset();Check(odysseyRelics.ChainHealing(3)==0&&odysseyRelics.SynergyMask==0,"run isolated synergy");
        odysseyRelics.Offer();Check(odysseyRelics.Choose(PerkKind.Echo),"echo first");
        odysseyRelics.Offer();Check(odysseyRelics.SynergyUnlocks(PerkKind.Chorus)==2&&odysseyRelics.Choose(PerkKind.Chorus),"chorus preview and reverse order");
        Check(odysseyRelics.ExtraKnives()==0&&odysseyRelics.ExtraKnives()==0&&odysseyRelics.ExtraKnives()==9&&Math.Abs(odysseyRelics.FireRate-1.10f)<.001f,"chorus every third volley");
        odysseyRelics.Offer();Check(odysseyRelics.Choose(PerkKind.Anchor)&&odysseyRelics.MagnetRadius==11.5f,"anchor base");
        odysseyRelics.Offer();Check(odysseyRelics.Choose(PerkKind.Resonance)&&odysseyRelics.MagnetRadius==16f,"anchor resonance");
        odysseyRelics.Offer();Check(odysseyRelics.Choose(PerkKind.Prism)&&Math.Abs(odysseyRelics.MagicScale-1.08f)<.001f,"prism base");
        odysseyRelics.Offer();Check(odysseyRelics.Choose(PerkKind.Focus)&&Math.Abs(odysseyRelics.MagicScale-1.20f)<.001f,"prism focus");
        Check(odysseyRelics.SynergyMask==14&&!odysseyRelics.CanChoose(PerkKind.Prism),"three distinct pairs and cap");
        var echoBell=new RelicRules();Check((int)PerkKind.Prism==14&&(int)PerkKind.AbyssRhythm==15&&(int)PerkKind.QuietBell==16,"gift IDs append only");
        Check(echoBell.BellSanityCost==8&&echoBell.TickAlternate(2,1)==1&&echoBell.AfterBell(2,true)==2,"old cooldown and bell cost unchanged");
        echoBell.Offer();Check(echoBell.Choose(PerkKind.AbyssRhythm)&&!echoBell.CanChoose(PerkKind.AbyssRhythm)&&Math.Abs(echoBell.TickAlternate(2,1)-.75f)<.001f&&echoBell.BellSanityCost==8&&echoBell.AfterBell(2,true)==2,"rhythm single rank and 20 percent shorter ALT");
        echoBell.Offer();Check((echoBell.SynergyUnlocks(PerkKind.QuietBell)&512)!=0&&echoBell.Choose(PerkKind.QuietBell)&&!echoBell.CanChoose(PerkKind.QuietBell)&&echoBell.BellSanityCost==5&&echoBell.HasSynergy(9),"quiet bell single rank and recipe preview");
        Check(echoBell.AfterBell(2,false)==2&&echoBell.AfterBell(2,true)==0&&echoBell.AfterBell(0,true)==0,"successful ring only clears existing cooldown");
        Check(echoBell.TickAlternate(.1f,1)==0&&echoBell.TickAlternate(1,-1)==1&&echoBell.TickAlternate(1,float.NaN)==1,"cooldown bounded and bad dt inert");
        var mutedMind=new SanityClock();mutedMind.SpendResonance(echoBell.BellSanityCost);Check(mutedMind.Value==95,"quiet cost actual sanity");
        var echoProof=new RunRewards();echoProof.Begin();int freshPair=echoProof.DiscoveryBonus(echoBell.SynergyMask,0);Check(freshPair>0&&echoProof.DiscoveryBonus(echoBell.SynergyMask,0)==0,"new synergy discovery pays only once");
        echoBell.Reset();Check(echoBell.BellSanityCost==8&&echoBell.AfterBell(2,true)==2&&echoBell.TickAlternate(2,1)==1,"new run clears build");
        echoBell.Offer();Check(echoBell.Choose(PerkKind.QuietBell)&&echoBell.BellSanityCost==5&&echoBell.AfterBell(2,true)==2,"quiet alone does not reset ALT");
        echoBell.Offer();Check((echoBell.SynergyUnlocks(PerkKind.AbyssRhythm)&512)!=0&&echoBell.Choose(PerkKind.AbyssRhythm)&&echoBell.AfterBell(2,true)==0,"pair works in reverse order");
        var seals=new RunCheckpoints();
        Check(!seals.Advance(14.99f,10,0,0)&&!seals.Advance(15,3,0,0)&&seals.Advance(15,4,0,0),"first seal time and kill objective");
        Check(seals.Completed==1&&seals.Reward==18&&seals.Healing==8&&!seals.Advance(15,4,0,0),"checkpoint payout once");
        Check(seals.Advance(45,12,0,0)&&seals.Advance(90,24,1,0)&&seals.Advance(120,36,2,0)&&seals.Advance(180,55,3,0)&&seals.Advance(240,80,3,0)&&!seals.Advance(999,999,999,0),"six finite survival seals");
        seals.Reset();Check(seals.Completed==0&&!seals.Advance(float.NaN,999,999,0)&&!seals.Advance(999,999,0,1)&&seals.Advance(1,0,1,1),"rush seal only after boss");
        var contracts=new RunContracts();contracts.Reset(77,0,6,0);var contractKinds=new System.Collections.Generic.HashSet<int>();int ck=0,cg=6,ce=0,totalContract=0;
        for(int i=0;i<3;i++){int kind=contracts.Kind;Check(contractKinds.Add(kind)&&contracts.Progress(ck,cg,ce)==0&&contracts.Advance(ck,cg,ce)==0,"fresh unique contract");int target=contracts.Target;if(kind==0)ck+=target;else if(kind==1)cg+=target;else ce+=target;int reward=contracts.Advance(ck,cg,ce);Check(reward==18+12*i,"contract pays once at objective");totalContract+=reward;}
        Check(contracts.Finished&&contractKinds.Count==3&&totalContract==90&&contracts.Advance(999,999,999)==0,"three bounded contract rewards and no duplicate payout");
        var lore=new LoreClock(14);var loreTwin=new LoreClock(14);int loreMask=0;
        Check(lore.Next(21,true,0)==-1&&lore.Next(30,false,0)==-1,"lore respects opening and priority");
        for(int i=0;i<LoreClock.Count;i++){int found=lore.Next(40+i*60,true,loreMask);Check(found>=0&&found<LoreClock.Count&&(loreMask&(1<<found))==0,"undiscovered before repeats");Check(lore.Next(40+i*60,true,loreMask)==-1,"one whisper per interval");loreMask|=1<<found;}
        Check(loreMask==LoreClock.All&&loreTwin.Next(40,true,0)>=0,"twelve lore entries");
        lore.Reset(14);loreTwin.Reset(14);Check(lore.Next(40,true,0)==loreTwin.Next(40,true,0),"lore seed independent and repeatable");
        var loreProfile=new EmberProfile();Check(!loreProfile.KnowsLore(0)&&loreProfile.RememberLore(0)&&loreProfile.KnowsLore(0)&&!loreProfile.RememberLore(0)&&!loreProfile.RememberLore(12),"durable discovery once");
        var oldLore=new EmberProfile{abyssLore=63};oldLore.RepairCodex();Check(oldLore.abyssLore==63&&!oldLore.KnowsLore(11)&&oldLore.RememberLore(11)&&oldLore.KnowsLore(11),"old save lore preserved and extended");
        Check(VisualDepthRules.FocusEmission(1,false)<.7f&&VisualDepthRules.FocusEmission(4,true)<=1.05f&&VisualDepthRules.FocusEmission(4,true)>VisualDepthRules.FocusEmission(1,false),"restrained but progressive weapon emission");
        Check(VisualDepthRules.FocusEmission(-99,false)==VisualDepthRules.FocusEmission(1,false)&&VisualDepthRules.FocusEmission(99,true)==VisualDepthRules.FocusEmission(4,true),"bounded weapon emission");
        Check(LoreClock.CanInterrupt(true,0)&&LoreClock.CanInterrupt(true,6)&&!LoreClock.CanInterrupt(true,7)&&!LoreClock.CanInterrupt(false,0),"boss and warning voice may interrupt only incidental lore");
        DesktopRenderRules.Size(1920,1080,4,8192,out int ux,out int uy);
        Check(ux==3840&&uy==2160,"desktop 200 percent Full HD equals 4K render");
        DesktopRenderRules.Size(2560,1440,3,8192,out ux,out uy);Check(ux==3840&&uy==2160,"1440p supersample reaches 4K");
        DesktopRenderRules.Size(3440,1440,4,8192,out ux,out uy);Check((long)ux*uy<=HdrQualityRules.DesktopNativePixels&&Math.Abs((double)ux/uy-3440d/1440)<.01,"ultrawide ratio and GPU pixel guard");
        DesktopRenderRules.Size(7680,4320,4,4096,out ux,out uy);Check(ux<=4096&&uy<=4096&&(long)ux*uy<=HdrQualityRules.DesktopNativePixels,"driver guard");
        Check(DesktopRenderRules.NextResolution(4)==0&&DesktopRenderRules.NextResolution(1)==2&&DesktopRenderRules.QualityChoice(3,true)==2&&DesktopRenderRules.QualityChoice(3,false)==3,"PC-only ultra, valid resolution cycle");
        Check(DesktopRenderRules.ShadowDistance(true)==52&&DesktopRenderRules.ShadowMap(true)==4096&&DesktopRenderRules.LightBudget(true)==8,"explicit Ultra budget");
        Check(DesktopRenderRules.NextCap(120)==144&&DesktopRenderRules.NextCap(144)==165&&DesktopRenderRules.NextCap(165)==240&&DesktopRenderRules.NextCap(240)==0,"desktop refresh caps and unlimited");
        Check(HdrQualityRules.UseHdr(true,2,true)&&HdrQualityRules.UseHdr(true,1,true)&&!HdrQualityRules.UseHdr(true,0,true)&&!HdrQualityRules.UseHdr(true,2,false)&&!HdrQualityRules.UseHdr(false,2,true),"HDR preference and SDR fallback");
        HdrQualityRules.NativeSize(3840,2160,false,8192,out int nw,out int nh);
        Check(nw==3840&&nh==2160,"desktop native 4K no 1080p ceiling");
        HdrQualityRules.NativeSize(3200,1440,true,8192,out nw,out nh);
        Check((long)nw*nh<=HdrQualityRules.MobileNativePixels&&nh>1080&&Math.Abs((float)nw/nh-3200f/1440)<.01f,"mobile native optional pixel budget");
        HdrQualityRules.NativeSize(7680,4320,false,4096,out nw,out nh);
        Check(nw<=4096&&nh<=4096&&(long)nw*nh<=HdrQualityRules.DesktopNativePixels,"native size limited by GPU capability and buffer budget");
        Check(HdrQualityRules.CapTarget(0,false,144)==-1&&HdrQualityRules.CapTarget(0,true,120)==120&&HdrQualityRules.CapTarget(120,true,90)==90&&HdrQualityRules.CapTarget(60,true,120)==60,"uncapped desktop and refresh-aware mobile");
        Check(HdrQualityRules.NextCap(30)==60&&HdrQualityRules.NextCap(60)==90&&HdrQualityRules.NextCap(90)==120&&HdrQualityRules.NextCap(120)==0&&HdrQualityRules.NextCap(0)==30,"FPS limits all reachable");
        Check(HdrQualityRules.Shoulder(.1f)==.1f&&HdrQualityRules.Shoulder(2)>HdrQualityRules.Shoulder(1)&&HdrQualityRules.Shoulder(8)<1,"HDR highlights compress while dim silhouettes retain contrast");
        ClarityRules.Fit(2560,1440,ClarityRules.DesktopAutoHeight(false),ClarityRules.DesktopAutoPixels,8192,out int cw,out int ch);
        Check(cw==2560&&ch==1440,"desktop high AUTO now renders QHD");
        ClarityRules.DesktopAutoSize(960,540,false,8192,out cw,out ch);Check(cw==1280&&ch==720,"desktop high AUTO preserves 720p minimum");
        ClarityRules.DesktopAutoSize(2560,1440,false,8192,out cw,out ch);Check(cw==2560&&ch==1440,"desktop high AUTO preserves QHD");
        ClarityRules.Fit(3840,2160,ClarityRules.DesktopAutoHeight(true),HdrQualityRules.DesktopNativePixels,8192,out cw,out ch);
        Check(cw==3840&&ch==2160,"ultra AUTO uses bounded native 4K");
        ClarityRules.Fit(3200,1440,1440,ClarityRules.PremiumMobilePixels,4096,out cw,out ch);
        Check(ch>1080&&(long)cw*ch<=3200000&&Math.Abs((float)cw/ch-3200f/1440)<.01f,"capable mobile auto raises peak without exceeding budget");
        Check(ClarityRules.PremiumMobile(true,4096,2)&&!ClarityRules.PremiumMobile(true,2048,2)&&!ClarityRules.PremiumMobile(false,8192,2),"premium mobile memory guard");
        var clarityGovernor=new MobileRenderGovernor();Check(clarityGovernor.Height(2,1440,true)==1440&&clarityGovernor.Height(2,1440)==1080,"premium adaptive target");
        for(int i=0;i<90;i++)clarityGovernor.Sample(1f/30,2,60);
        Check(clarityGovernor.Height(2,1440,true)<1440,"premium target still governed");
        Check(ClarityRules.DesiredSamples(ClarityRules.Msaa,2,false,1920,1080,6144,true)==8&&ClarityRules.DesiredSamples(ClarityRules.Msaa,2,false,1920,1080,4096,true)==4,"explicit MSAA 8x requires VRAM guard");
        Check(ClarityRules.DesiredSamples(ClarityRules.Fxaa,2,false,1920,1080,8192,true)==1&&ClarityRules.DesiredSamples(ClarityRules.Off,2,false,1920,1080,8192,true)==1,"post AA and off do not allocate MSAA");
        Check(ClarityRules.DesiredSamples(ClarityRules.Msaa,2,true,1280,720,4096,true)==2&&ClarityRules.DesiredSamples(ClarityRules.Msaa,2,true,2308,1038,4096,true)==1,"mobile MSAA bounded");
        Check(ClarityRules.PostMode(ClarityRules.Auto,2,false,3840,2160,1,true)==ClarityRules.Fxaa&&ClarityRules.PostMode(ClarityRules.Auto,2,false,1920,1080,4,true)==ClarityRules.Off,"4K fallback, no stacked AA");
        Check(ClarityRules.PostMode(ClarityRules.Smaa,2,false,1920,1080,1,true)==ClarityRules.Smaa&&ClarityRules.PostMode(ClarityRules.Smaa,2,true,3200,1440,1,true)==ClarityRules.Fxaa,"SMAA balanced by framebuffer budget");
        Check(ClarityRules.PostMode(ClarityRules.Auto,0,true,1280,720,1,true)==ClarityRules.Off&&ClarityRules.Next(ClarityRules.Msaa,true)==ClarityRules.Auto&&ClarityRules.Next(ClarityRules.Msaa)==ClarityRules.Taa&&ClarityRules.Next(ClarityRules.Taa)==ClarityRules.Auto,"low-power and complete AA selection");
        Check(ClarityRules.TemporalEligible(2,false,2560,1440,6144,true)&&!ClarityRules.TemporalEligible(2,false,3840,2160,6144,true)&&!ClarityRules.TemporalEligible(2,true,1920,1080,8192,true)&&!ClarityRules.TemporalEligible(2,false,1920,1080,2048,true)&&!ClarityRules.TemporalEligible(1,false,1920,1080,8192,true)&&!ClarityRules.TemporalEligible(2,false,1920,1080,8192,false),"TAA hardware, mobile, render and quality guard");
        Check(ClarityRules.DesiredSamples(ClarityRules.Taa,2,false,1920,1080,6144,true)==1&&ClarityRules.PostMode(ClarityRules.Taa,2,false,1920,1080,1,true,true)==ClarityRules.Taa&&ClarityRules.PostMode(ClarityRules.Taa,2,false,3840,2160,1,true,false)==ClarityRules.Fxaa&&ClarityRules.PostMode(ClarityRules.Taa,2,true,1920,1080,1,true,false)==ClarityRules.Smaa,"TAA no stacked samples and clear fallback");
        Check(ClarityRules.FullHdrPrecision(true,2,false,3840,2160,8192)&&ClarityRules.FullHdrPrecision(true,2,true,1920,1080,4096)&&!ClarityRules.FullHdrPrecision(true,2,true,3200,1440,4096)&&!ClarityRules.FullHdrPrecision(false,2,false,1920,1080,8192),"FP16 intermediate precision only within platform budget");
        Check(HdrQualityRules.Samples(2,false,3840,2160)==1&&HdrQualityRules.Samples(2,false,1920,1080)==4&&HdrQualityRules.Samples(2,true,1920,1080)==1,"native pixel budget avoids multiplying framebuffer memory");
        Check(OpenArenaRules.Mode(-1)==0&&OpenArenaRules.Mode(2)==2&&OpenArenaRules.Mode(3)==3&&OpenArenaRules.Mode(99)==3&&OpenArenaRules.Next(0)==1&&OpenArenaRules.Next(1)==2&&OpenArenaRules.Next(2)==3&&OpenArenaRules.Next(3)==0&&OpenArenaRules.OpenDuringRun(2,false,false)&&!OpenArenaRules.OpenDuringRun(2,true,false)&&OpenArenaRules.OpenDuringRun(1,false,false)&&!OpenArenaRules.OpenDuringRun(1,true,false)&&!OpenArenaRules.OpenDuringRun(1,false,true)&&!OpenArenaRules.OpenDuringRun(0,false,false),"open arena style never replaces the cathedral menu or prologue");
        // The physical arena is unchanged: only squared exponential opacity,
        // and lighting/grade budgets change with the open arena presets.
        foreach(float pressure in new[]{0f,.5f,1f}){
            float clear=OpenAtmosphereRules.Transmission(0,8,pressure);
            float fog=OpenAtmosphereRules.Transmission(1,8,pressure);
            float abyss=OpenAtmosphereRules.Transmission(2,8,pressure);
            Check(clear>fog&&fog>abyss&&abyss>.24f,"medium-range threats remain legible across open fog presets");
            Check(OpenAtmosphereRules.Transmission(2,3,pressure)>.80f,"immediate threat and playable rim remain readable");
            Check(OpenAtmosphereRules.Transmission(1,24,pressure)<.06f&&OpenAtmosphereRules.Transmission(2,24,pressure)<.015f&&OpenAtmosphereRules.Transmission(1,24,pressure)>.01f,"far floor falls into haze without a hard black horizon");
            Check(OpenAtmosphereRules.Transmission(0,24,pressure)>.30f,"accessible preset retains long-range visibility");
            for(int mode=0;mode<3;mode++)for(int d=0;d<32;d++)
                Check(OpenAtmosphereRules.Transmission(mode,d,pressure)>=OpenAtmosphereRules.Transmission(mode,d+1,pressure),"no fog visibility jumps with depth");
        }
        Check(OpenAtmosphereRules.Density(2,1)>OpenAtmosphereRules.Density(2,0)&&OpenAtmosphereRules.Density(1,float.NaN)==OpenAtmosphereRules.Density(1,0),"fog pressure is bounded and deterministic");
        Check(OpenAtmosphereRules.Key(0)>OpenAtmosphereRules.Key(1)&&OpenAtmosphereRules.Key(1)>OpenAtmosphereRules.Key(2)&&OpenAtmosphereRules.Rim(2)>OpenAtmosphereRules.Key(2)&&OpenAtmosphereRules.Rim(2)>.25f,"dark floor but persistent silhouette rim");
        Check(OpenAtmosphereRules.Ambient(2)<OpenAtmosphereRules.Ambient(1)&&OpenAtmosphereRules.Ambient(1)<OpenAtmosphereRules.Ambient(0)&&OpenAtmosphereRules.ShadowGrade(2)<OpenAtmosphereRules.ShadowGrade(1)&&OpenAtmosphereRules.ShadowGrade(0)==1f,"accessible brightness plus progressive shadow grade");
        Check(OpenAtmosphereRules.BasaltSmoothness(0,false)==.08f&&OpenAtmosphereRules.BasaltSmoothness(1,true)==.08f&&OpenAtmosphereRules.BasaltSmoothness(2,true)<OpenAtmosphereRules.BasaltSmoothness(2,false),"basalt highlights are restricted to high quality and mobile budget");
        for(int q=0;q<5;q++){
            Check(ImpactLightRules.FlyingBudget(q,true,false)==0&&ImpactLightRules.FlyingBudget(q,false,true)==0,"no mobile or reduced motion projectile lights");
            Check(ImpactLightRules.FlyingBudget(q,false,false)==Math.Min(q,3),"desktop light budget by preset");
        }
        Check(ImpactLightRules.ShotKick(FocusMode.StormOrb)>ImpactLightRules.ShotKick(FocusMode.Lance)&&
            ImpactLightRules.ShotKick(FocusMode.Lance)>ImpactLightRules.ShotKick(FocusMode.Scythe)&&
            ImpactLightRules.ShotKick(FocusMode.Scythe)>ImpactLightRules.ShotKick(FocusMode.EmberStar),"feedback follows impact weight");
        Check(!ImpactLightRules.Enabled(1,false,2)&&!ImpactLightRules.Enabled(2,true,2)&&!ImpactLightRules.Enabled(2,false,float.NaN)&&!ImpactLightRules.Enabled(2,false,.35f)&&ImpactLightRules.Enabled(2,false,1f),"impact light respects quality, comfort and hit size");
        Check(ImpactLightRules.Range(.8f)==2.5f&&ImpactLightRules.Range(100)==6f&&ImpactLightRules.Range(float.NaN)==0&&ImpactLightRules.Intensity(true)<ImpactLightRules.Intensity(false),"impact light range and mobile power stay bounded");
        Check(OpenArenaRules.MarkInside(23.55f,.08f)&&OpenArenaRules.MarkInside(15f,.025f)&&!OpenArenaRules.MarkInside(24f,.1f)&&!OpenArenaRules.MarkInside(float.NaN,.1f),"flat scale cues stay inside arena floor");
        for(int i=0;i<32;i++){float angle=i*(float)(Math.PI/16);float x=(float)Math.Cos(angle)*25,z=(float)Math.Sin(angle)*25;Check(MobileAssistRules.Clamp(ref x,ref z)&&Math.Abs(Math.Sqrt(x*x+z*z)-MobileAssistRules.SafeRadius)<.002,"360-degree protective boundary remains uniform");}
        Check(BodyCollisionRules.SweepSphere(-4,0,0,8,0,0,1,out float crossing)&&Math.Abs(crossing-.375f)<.001f,"opposing fast projectiles meet before tunnelling");
        Check(!BodyCollisionRules.SweepSphere(-4,2,0,8,0,0,1,out _)&&!BodyCollisionRules.SweepSphere(.5f,0,0,1,0,0,1,out _),"misses and exiting overlap stay unblocked");
        Check(BodyCollisionRules.SweepPlayer(0,0,0,4,0,0,2,.85f,0,.45f,out float bodyContact,out float nx,out float ny,out float nz)&&bodyContact>.25f&&bodyContact<.35f&&nx<-.99f,"hero stops at sphere side, not at centre");
        Check(!BodyCollisionRules.SweepPlayer(0,3,0,4,0,0,2,.85f,0,.45f,out _,out _,out _,out _),"jump above enemy remains possible");
        Check(BodyCollisionRules.SweepPlayer(0,2,0,0,-3,0,0,.85f,0,.45f,out float landing,out _,out float normalY,out _)&&landing>=0&&landing<1&&normalY>0,"landing sweep also respects body");
        Check(BodyCollisionRules.Push(0,0,0,0,0,0,.8f,1,out float px,out float pz)&&Math.Abs(px-.8f)<.001f&&pz==0,"deterministic separation of coincident enemies");
        Check(!BodyCollisionRules.Push(0,0,0,0,2,0,.8f,1,out _,out _),"flying enemies above each other do not collide");
        Check(BodyCollisionRules.Push(.5f,0,0,0,0,0,.8f,1,out px,out pz)&&Math.Abs(px-.3f)<.001f,"penetrating bodies separate by actual radius");
        Check(BodyCollisionRules.ProjectileHit(.2f,0,0,1,0,0,.4f,out float startBolt)&&startBolt==0,"opposing shots spawned overlapping intercept at t=0");
        Check(BodyCollisionRules.ProjectileHit(-2,0,0,4,0,0,.35f,out float collisionTime)&&collisionTime<.5f,"hostile projectile intercepted at earliest contact");
        Check(BodyCollisionRules.PlayerOverlap(0,0,0,0,.1f,0,.30f)&&BodyCollisionRules.PlayerOverlap(0,0,0,0,1.9f,0,.30f)&&!BodyCollisionRules.PlayerOverlap(0,0,0,0,2.4f,0,.30f),"projectile covers feet and crown of capsule, not above it");
        foreach(var size in new[]{(960f,540f),(1240f,540f),(900f,540f),(880f,580f),(850f,540f),(850f,500f)})
        foreach(int layout in new[]{0,1,2,3}){
            float w=size.Item1,h=size.Item2,scale=ArenaControlRules.ButtonScale(layout);
            var blocked=new System.Collections.Generic.List<CaptionBox>();
            void Add(float x,float y,float a,float b)=>blocked.Add(new CaptionBox(x-a*.5f,y-b*.5f,a,b));
            foreach(var button in new[]{(.91f,.24f,108f,96f),(.78f,.15f,110f,66f),(.65f,.14f,92f,64f),(.58f,.34f,96f,49f),(.838f,.478f,100f,58f),(.94f,.91f,76f,50f),(.59f,.53f,102f,58f)})
                Add(w*ArenaControlRules.TouchX(button.Item1,layout),h*button.Item2,button.Item3*scale,button.Item4*scale);
            var art=CaptionLayout.TouchArtwork(w,h,layout);
            Check(art.Length==3,"three explicit touch artwork reserves");
            foreach(var b in art)blocked.Add(b);
            Add(w*.5f,h*.5f,116,112);
            if(w==960&&h==540&&layout==0){
                // Previous 1280x720 QA capture: x=26..466, y=590..697 (top-origin).
                var observed=new CaptionBox(26*.75f,(720-697)*.75f,(466-26)*.75f,(697-590)*.75f);
                Check(observed.Overlaps(art[0],4)&&observed.Overlaps(art[1],4),"actual old image intersects RUCH and ring");
            }
            blocked.Add(new CaptionBox(0,h-299,225,299));blocked.Add(new CaptionBox(w-250,h-250,250,250));
            Add(w*.5f,14,248,19);Add(w*.5f,h-48,282,96);Add(w*.5f,h-120,330,52);Add(w*.5f,h-165,340,30);Add(w*.5f,h-207,300,45);
            Check(CaptionLayout.TryPlace(w,h,blocked,out var card,out var warning),"caption and warning fit "+w+"x"+h+" layout "+layout);
            Check(card.W>=160&&card.H>=64&&warning.W>=160&&warning.H>=27,"caption readable size");
            Check(card.Inside(w,h)&&warning.Inside(w,h)&&!card.Overlaps(warning,4),"caption and edge warning separated");
            foreach(var b in blocked)Check(!card.Overlaps(b,4)&&!warning.Overlaps(b,4),"caption avoids actual reserved controls");
        }
        Check(LivingArchitectureRules.Pillars==12&&LivingArchitectureRules.VertexBudget<=4096,"living architecture bounded mesh");
        Check(LivingArchitectureRules.InnerRadius-LivingArchitectureRules.MaxReach>ArenaRules.Radius,"architecture outside arena");
        Check(LivingArchitectureRules.Phase(15,false,2)>0&&LivingArchitectureRules.Phase(15,true,2)==0&&LivingArchitectureRules.Phase(15,false,0)==0,"static low-quality or reduced motion");
        Check(LivingArchitectureRules.Phase(float.NaN,false,2)==0&&LivingArchitectureRules.Phase(-1,false,2)==0,"invalid architecture time");
        Check(LivingArchitectureRules.Intensity(100,false,false,2)<LivingArchitectureRules.Intensity(10,true,false,2)&&LivingArchitectureRules.Intensity(0,true,false,2)<=1,"bounded eldritch pulse");
        Check(LivingArchitectureRules.Intensity(0,true,true,2)==LivingArchitectureRules.Intensity(100,false,true,2),"motion safe intensity");
        var metrics=new RunDiagnostics();
        Check(metrics.FirstEvolution<0&&metrics.FirstReady<0&&metrics.FirstCast<0&&metrics.Frames==0,"diagnostics fresh");
        metrics.Observe(0,true,false,0);metrics.Observe(10,true,true,25);metrics.Cast(12);metrics.Cast(20);
        Check(metrics.FirstEvolution==0&&metrics.FirstReady==10&&metrics.FirstCast==12,"first timings preserved including zero");
        metrics.Observe(59.9f,false,false,88);Check(metrics.PointsAt(0)<0,"no premature checkpoint");
        metrics.Observe(60,false,false,90);metrics.Observe(120,false,false,170);
        Check(metrics.PointsAt(0)==90&&metrics.PointsAt(1)==170&&metrics.PointsAt(2)<0,"real checkpoint samples");
        metrics.Observe(121,false,false,999);metrics.Observe(181,false,false,999);Check(metrics.PointsAt(1)==170&&metrics.PointsAt(2)<0,"no overwrite or invented skipped checkpoint");
        metrics.Frame(float.NaN);metrics.Frame(float.MaxValue);metrics.Frame(-1);metrics.Frame(0);Check(metrics.Frames==0,"invalid frames ignored");
        for(int i=0;i<100;i++)metrics.Frame(i<90?.016f:.05f);
        Check(Math.Abs(metrics.P95Ms-50)<.01f&&Math.Abs(metrics.P50Ms-16)<.01f&&Math.Abs(metrics.LatePercent(30)-10)<.01f,"frame percentiles and late percentage");
        for(int i=0;i<RunDiagnostics.Capacity;i++)metrics.Frame(.012f);
        Check(metrics.Frames==RunDiagnostics.Capacity&&Math.Abs(metrics.P95Ms-12)<.01f,"bounded recent samples");
        metrics.Reset();Check(metrics.FirstEvolution<0&&metrics.FirstReady<0&&metrics.FirstCast<0&&metrics.Frames==0&&metrics.PointsAt(0)<0,"diagnostics restart");
        Check(WatcherRules.Count==2&&WatcherRules.Radius-WatcherRules.MaxReach>ArenaRules.Radius,"watchers beyond safe arena");
        Check(WatcherRules.Angle(0)!=WatcherRules.Angle(1)&&WatcherRules.Angle(-1)==WatcherRules.Angle(0)&&WatcherRules.Angle(9)==WatcherRules.Angle(1),"watchers valid anchors");
        Check(WatcherRules.Arousal(0,100,false)>.2f&&WatcherRules.Arousal(90,100,false)>WatcherRules.Arousal(0,100,false),"watcher wakes gradually");
        Check(WatcherRules.Arousal(90,20,true)>WatcherRules.Arousal(90,100,false)&&WatcherRules.Arousal(1000,0,true)<=1f,"eldritch attention capped");
        Check(WatcherRules.Arousal(float.NaN,float.NaN,false)==WatcherRules.Arousal(0,100,false),"invalid visual signal");
        Check(WatcherRules.Motion(90,true)==0f&&WatcherRules.Motion(90,false)==90f,"reduced motion is static");
        foreach(bool touchLayout in new[]{false,true}){
            float healthBottom=SanityHudLayout.HealthY(touchLayout)+19;
            float sanityTop=SanityHudLayout.SanityY(touchLayout)-SanityHudLayout.SanityHeight*.5f;
            float sanityBottom=SanityHudLayout.SanityY(touchLayout)+SanityHudLayout.SanityHeight*.5f;
            float scoreTop=SanityHudLayout.ScoreY(touchLayout)-SanityHudLayout.ScoreHeight*.5f;
            Check(sanityTop>=healthBottom+2&&scoreTop>=sanityBottom+2,"HUD vertical spacing windows/touch");
            if(touchLayout)Check(SanityHudLayout.ScoreY(true)+42+11 < 249,"touch XP ends before dodge");
        }
        var sanity=new SanityClock();
        Check(sanity.Value==100f&&sanity.Stage==0&&sanity.MagnetScale==1f,"sanity fresh");
        sanity.Advance(float.NaN,1f,true);sanity.Advance(-1,1f,true);
        Check(sanity.Value==100f,"invalid sanity delta");
        for(int i=0;i<200;i++)sanity.Advance(.05f,1f,true);
        Check(sanity.Value<65f&&sanity.Value>35f&&sanity.Stage==1,"sustained danger causes unease");
        sanity.Hit(100);sanity.Hit(100);sanity.Hit(100);
        Check(sanity.Stage==2&&sanity.MagnetScale==.85f,"fracture and transparent penalty");
        sanity.Advance(.05f,1f,true);
        Check(sanity.TakePulse()&&!sanity.TakePulse()&&sanity.PhantomRemaining>2f,"one initial hallucination");
        for(int i=0;i<50;i++)sanity.Advance(.05f,1f,true);
        Check(sanity.PhantomRemaining==0&&!sanity.TakePulse(),"no persistent or spammed phantom");
        for(int i=0;i<90;i++)sanity.Advance(.05f,1f,true);
        Check(sanity.TakePulse(),"bounded recurring pulse");
        sanity.Kill(true);sanity.Gem();
        for(int i=0;i<450;i++)sanity.Advance(.05f,0f,false);
        Check(sanity.Value==100&&sanity.Stage==0&&sanity.PhantomRemaining==0&&!sanity.TakePulse(),"recovery clears hallucinations");
        sanity.Hit(50);float once=sanity.Value;sanity.Hit(0);sanity.Hit(-1);
        Check(sanity.Value==once,"no fictitious damage");
        sanity.Reset();Check(sanity.Value==100&&sanity.MagnetScale==1&&sanity.PhantomRemaining==0,"reset all sanity state");
        var opening=new StartupIntroGate();
        Check(opening.Begin()&&!opening.Begin()&&opening.Active,"startup once per process");
        Check(!opening.Tick(7.9f,false)&&opening.Tick(.2f,false)&&!opening.Active&&!opening.Finish()&&!opening.Begin(),"loading timeout, no replay");
        var played=new StartupIntroGate();Check(played.Begin(),"new launch");
        Check(!played.Tick(1,true)&&!played.Tick(10,true)&&played.Tick(9,true)&&!played.Active,"playback watchdog");
        var skip=new StartupIntroGate();Check(skip.Begin()&&skip.Finish()&&!skip.Finish()&&!skip.Active,"skip exactly once");
        Check(StartupFramePack.FrameAt(0)==0&&StartupFramePack.FrameAt(.1f)==2&&StartupFramePack.FrameAt(10)==239&&StartupFramePack.FrameAt(float.NaN)==0,"intro 24fps timeline bounds");
        var packBytes=new byte[]{69,77,66,49,2,0,0,0,3,0,0,0,2,0,0,0,10,20,30,40,50};
        Check(StartupFramePack.TryRead(packBytes,2,out var frames)&&frames.Frame(0).Length==3&&frames.Frame(1)[1]==50&&frames.Frame(2)==null,"frame pack byte boundaries");
        Check(!StartupFramePack.TryRead(packBytes,60,out _)&&!StartupFramePack.TryRead(new byte[]{69,77,66,49},2,out _),"reject invalid packs");
        packBytes[8]=255;Check(!StartupFramePack.TryRead(packBytes,2,out _),"reject truncated frames");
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
        Check(ArenaRules.ClampFrame(float.NaN)==0f&&ArenaRules.ClampFrame(float.PositiveInfinity)==.05f&&ArenaRules.ClampFrame(float.NegativeInfinity)==0f,"invalid frame time");
        Check(ArenaRules.AtFloor(24,0) && !ArenaRules.AtFloor(24.1f,0),"edge");
        Check(!ArenaRules.Magnet(true,0,true) && !ArenaRules.Magnet(false,.1f,true) && ArenaRules.Magnet(false,0,true),"magnet");
        Check(ArenaRules.FallDeath(-6.51f) && !ArenaRules.FallDeath(-6.5f),"void");
        p.Reset(); Check(p.Gems==0 && p.Level==1 && p.Charges==0,"reset");
        var relic=new RelicRules();
        Check(!relic.Choose(PerkKind.Focus)&&!relic.AbsorbContact(),"no free upgrades or ward");
        Check(relic.Rank((PerkKind)(-1))==0&&relic.Rank((PerkKind)99)==0&&relic.Remaining((RelicKind)99)==0,"invalid relic selectors");
        relic.Activate((RelicKind)99);relic.Activate(RelicKind.Haste);relic.Tick(float.NaN);
        Check(Math.Abs(relic.Remaining(RelicKind.Haste)-10)<.001f,"invalid relic timer delta");
        relic.Reset();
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
        Check(ArenaControlRules.Fov(float.NaN)==86&&ArenaControlRules.Fov(float.PositiveInfinity)==86,"invalid FOV fallback");
        Check(ArenaControlRules.Opacity(float.NegativeInfinity)==.78f&&ArenaControlRules.Sensitivity(float.NaN)==1,"invalid control fallback");
        Check(ArenaControlRules.Sensitivity(.1f)==.7f&&ArenaControlRules.Sensitivity(2f)==1.35f,"sensitivity bounds");
        Check(ArenaControlRules.Volume(float.NaN,1f)==1f&&ArenaControlRules.Volume(float.PositiveInfinity,.55f)==.55f,"invalid audio volume fallback");
        Check(ArenaControlRules.Volume(-.2f,.4f)==0f&&ArenaControlRules.Volume(1.4f,.4f)==1f,"audio volume bounds");
        Check(ArenaControlRules.EdgeDanger(0,0)==0&&ArenaControlRules.EdgeDanger(22,0)==.5f&&ArenaControlRules.EdgeDanger(24,0)==1,"edge feedback");
        var score=new RunScore();score.Kill();score.Tick(1);score.Kill();Check(score.Combo==2&&score.Kills==2&&score.PeakCombo==2,"combo chain");
        score.Tick(3);Check(score.Combo==0&&score.Kills==2&&score.PeakCombo==2,"combo expiry");
        score.Kill();Check(score.Combo==1&&score.PeakCombo==2,"peak survives expiry");score.Reset();Check(score.Kills==0&&score.PeakCombo==0,"score reset");
        Check(HeroRules.PreviousForm(FocusMode.Daggers,1,0)==FocusMode.Daggers,"reverse cycle one unlocked");
        Check(HeroRules.PreviousForm(FocusMode.Daggers,3,0)==FocusMode.EmberStar&&HeroRules.PreviousForm(FocusMode.EmberStar,3,0)==FocusMode.Scythe,"reverse cycle skips locked forms");
        Check(HeroRules.PreviousForm(FocusMode.Daggers,1,2)==HeroRules.StartForm(2),"reverse cycle includes hero starting spell");
        Check(ProjectileAdmission.Available(0,8)==0&&ProjectileAdmission.Available(3,8)==3&&ProjectileAdmission.Available(20,8)==8,"bounded projectile pool admission");
        Check(!ProjectileAdmission.Whole(2,3)&&ProjectileAdmission.Whole(3,3)&&!ProjectileAdmission.Whole(3,0),"whole magic volley atomic");
        Check(ProjectileAdmission.BlockedDebt(8)==1&&ProjectileAdmission.BlockedDebt(.6f)==.6f,"no blocked ammo backlog");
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
        Check(HordePressureRules.PlannedCap(0,false,2,RunOptions.Survival)==6&&HordePressureRules.PlannedCap(14.99f,true,2,RunOptions.Survival)==6,"opening grace preserved on every difficulty");
        Check(HordePressureRules.PlannedCap(15,false,0,RunOptions.Survival)==12&&HordePressureRules.PlannedCap(45,false,0,RunOptions.Survival)==18&&HordePressureRules.PlannedCap(90,false,0,RunOptions.Survival)==26&&HordePressureRules.PlannedCap(150,false,0,RunOptions.Survival)==34&&HordePressureRules.PlannedCap(240,false,0,RunOptions.Survival)==42&&HordePressureRules.PlannedCap(420,false,0,RunOptions.Survival)==48,"desktop progressive caps");
        Check(HordePressureRules.PlannedCap(15,true,0,RunOptions.Survival)==10&&HordePressureRules.PlannedCap(45,true,0,RunOptions.Survival)==14&&HordePressureRules.PlannedCap(90,true,0,RunOptions.Survival)==20&&HordePressureRules.PlannedCap(150,true,0,RunOptions.Survival)==24&&HordePressureRules.PlannedCap(240,true,0,RunOptions.Survival)==28&&HordePressureRules.PlannedCap(420,true,0,RunOptions.Survival)==32,"mobile progressive caps");
        for(int difficulty=0;difficulty<3;difficulty++){
            int oldPC=0,oldMobile=0;
            for(int seconds=0;seconds<=900;seconds++){
                int pc=HordePressureRules.PlannedCap(seconds,false,difficulty,0),mobile=HordePressureRules.PlannedCap(seconds,true,difficulty,0);
                Check(pc>=oldPC&&mobile>=oldMobile&&pc>=mobile&&pc<=48&&mobile<=32,"monotonic bounded survival cap");
                int limited=HordePressureRules.EffectiveCap(seconds,true,difficulty,0,12);
                Check(limited>=6&&limited<=mobile&&HordePressureRules.EffectiveCap(seconds,false,difficulty,0,12)==pc,"only mobile can reduce performance budget");
                int normal=HordePressureRules.NormalCap(seconds,pc,0,false);
                Check(normal==pc-(seconds>=45?1:0)&&HordePressureRules.NormalCap(seconds,pc,0,true)==pc,"reserve boss slot without a second boss");
                Check(HordePressureRules.PressureFloor(seconds,normal)<=normal&&HordePressureRules.QueueLimit(pc,0)<=40&&HordePressureRules.ReleaseInterval(seconds,0)>=.48f,"bounded queue, floor and paced release");
                oldPC=pc;oldMobile=mobile;
            }
        }
        foreach(int mode in new[]{RunOptions.Daily,RunOptions.Rush,RunOptions.Expedition,RunOptions.Campaign}){
            Check(HordePressureRules.PlannedCap(600,false,2,mode)==WaveBudget.Cap(600)&&HordePressureRules.EffectiveCap(600,true,2,mode,12)==WaveBudget.Cap(600)&&HordePressureRules.NormalCap(600,22,mode,false)==22,"other modes preserve their authored budgets");
            Check(HordePressureRules.QueueLimit(22,mode)==26&&HordePressureRules.ReleaseInterval(600,mode)==WaveBudget.Interval(600),"legacy queue and cadence unchanged");
        }
        Check(HordePressureRules.Request(11,6,0,0,0)==0&&HordePressureRules.Request(12,6,0,0,0)==1,"one reinforcement only after grace");
        Check(HordePressureRules.Request(60,17,0,0,0)==2&&HordePressureRules.Request(150,33,0,0,0)==3,"pressure replenishes progressively");
        Check(HordePressureRules.Request(150,33,22,0,1)==0&&HordePressureRules.Request(150,33,0,1,0)==0&&HordePressureRules.Request(150,33,33,0,0)==0,"never replenish above floor, queue or cap");
        Check(HordePressureRules.ReinforcementDelay(12)>HordePressureRules.ReinforcementDelay(180)&&HordePressureRules.LateWaveCount(1,26,0)==9&&HordePressureRules.LateWaveCount(50,48,0)==24&&HordePressureRules.LateWaveCount(50,22,RunOptions.Daily)==17,"late horde pacing, fixed daily");
        Check(HordePressureRules.LateWaveDelay(1,0)>HordePressureRules.LateWaveDelay(50,0)&&HordePressureRules.LateWaveDelay(50,0)>=6.5f,"bounded late wave timing");
        var frameBudget=new HordeFrameBudget();
        frameBudget.Sample(.18f,60);for(int i=0;i<240;i++)frameBudget.Sample(1f/60,60);
        Check(frameBudget.PenaltySlots==0,"single spike never shrinks the horde");
        for(int i=0;i<164;i++)frameBudget.Sample(.025f,60);Check(frameBudget.PenaltySlots==4,"sustained slow frames degrade one tier");
        for(int i=0;i<350;i++)frameBudget.Sample(.030f,60);Check(frameBudget.PenaltySlots==12,"degradation bounded at three tiers");
        frameBudget.Sample(float.NaN,60);frameBudget.Sample(1f,60);Check(frameBudget.PenaltySlots==12,"invalid or background gap cannot change cap");
        for(int i=0;i<360;i++)frameBudget.Sample(1f/60,60);Check(frameBudget.PenaltySlots==12,"slow recovery hysteresis");
        for(int i=0;i<300;i++)frameBudget.Sample(1f/60,60);Check(frameBudget.PenaltySlots==8,"healthy frames restore one tier");
        frameBudget.Reset();Check(frameBudget.PenaltySlots==0,"new run resets adaptive budget");
        Check(MotionRules.WishSpeed(false,1,11.4f)==2.8f&&MotionRules.WishSpeed(true,1,11.4f)==11.4f,"quakelike air wish");
        Check(MotionRules.CanJump(.1f,false,.03f)&&!MotionRules.CanJump(.1f,false,0)&&!MotionRules.CanJump(0,true,0),"buffer/coyote");
        Check(MotionRules.TapBurstRemaining(10)==9&&MotionRules.TapBurstRemaining(40)==39,"instant first attack counted in burst");
        var profile=new EmberProfile();
        var run=new RunRewards();run.Begin();
        Check(profile.Level==1&&profile.Points==0&&!profile.Spend(0),"no unearned talents");
        run.Kill(false,1);run.Kill(true,3);run.Gem();
        Check(run.Preview(20)==68&&profile.experience==0,"live XP belongs to this run");
        Check(run.Bank(profile,20,3)&&!run.Bank(profile,20,3)&&profile.experience==68&&profile.deaths==1&&profile.bosses==1&&profile.totalKills==2,"death deposits once");
        Check(profile.Level==2&&profile.Points==1&&run.LevelsGained==1&&profile.Spend(0)&&!profile.Spend(1)&&profile.Power>1,"spend one permanent point");
        run.Begin();Check(run.Preview(0)==0&&profile.Power>1&&profile.bestCombo==3,"restart keeps the profile alone");
        Check(run.Bank(profile,10,0)&&profile.Level==3&&profile.experience==72,"exact next level on another run");
        var options=new System.Text.Json.JsonSerializerOptions{IncludeFields=true};
        var restored=System.Text.Json.JsonSerializer.Deserialize<EmberProfile>(System.Text.Json.JsonSerializer.Serialize(profile,options),options);
        restored.Repair();Check(restored.ranks[0]==1&&restored.Points==1&&restored.deaths==2,"round trip");
        restored.ranks=new[]{1,1,1,1,1};restored.Repair();Check(restored.Points==2&&restored.Power==1,"over-allocation repaired");
        restored.ranks=null;restored.Repair();Check(!restored.Spend(-1)&&!restored.Spend(5),"invalid talent indices");
        restored.experience=EmberProfile.Threshold(26);
        for(int i=0;i<5;i++){for(int k=0;k<5;k++)Check(restored.Spend(i),"all ranks");Check(!restored.Spend(i),"rank cap");}
        Check(restored.Level==26&&restored.Points==0&&restored.Required==0&&restored.ExtraGem(4)&&!restored.ExtraGem(3),"cap and bounty");
        restored.Respec();Check(restored.Points==25&&restored.Magnet==0&&!restored.ExtraGem(4),"respec preserves progression");
        var streak=new RunScore();
        for(int i=1;i<=5;i++){
            streak.Kill();Check(streak.Overdrive==(i==5),"overdrive threshold");
        }
        Check(streak.DamageScale==1.25f,"overdrive active");
        streak.Tick(2.81f);Check(streak.DamageScale==1&&streak.PeakCombo==5,"overdrive expiry");
        Check(RiftRules.Intersects(2,0,0,-1.25f-1,0,0,.35f)&&
              !RiftRules.Intersects(2,0,0,-1.25f+1,0,0,.35f),"relative approach vs retreat");
        var dodge=new RiftStep();Check(dodge.Begin()&&!dodge.Begin(),"step cost");
        float travelled=0;
        for(int i=0;i<10;i++){travelled+=dodge.Tick(.02f);if(i==2)Check(dodge.Evade()&&dodge.Riposte>0,"contact while phasing");}
        Check(!dodge.Evade()&&Math.Abs(travelled-RiftStep.Distance)<.001f&&dodge.Recharge<1.3f,"dodge end and reward");
        dodge.Reset();Check(dodge.Riposte==0&&dodge.Begin(),"dodge restart");
        Check(RiftRules.Intersects(-2,0,0,4,0,0,.4f)&&!RiftRules.Intersects(-2,1,0,4,0,0,.4f)&&!RiftRules.Intersects(1,0,0,0,0,0,.4f),"fast sweep and stationary miss");
        relic.Reset();Check(!relic.WaveOffer(1)&&relic.WaveOffer(2)&&relic.Choose(PerkKind.Ward)&&!relic.WaveOffer(2),"even-wave offer once");
        var huntGift=new RelicRules();var huntRng=new ArenaRandom(161);var simulatedScore=new RunScore();
        for(int i=0;i<17;i++)simulatedScore.Kill();
        Check(huntGift.HuntDeaths==0&&!huntGift.FirstHuntOffer(1,huntRng,FocusMode.Daggers,0),"score-only credits never trigger first hunt");
        for(int i=0;i<5;i++)huntGift.RecordHuntDeath();
        Check(huntGift.HuntDeaths==5&&!huntGift.FirstHuntOffer(1,huntRng,FocusMode.Daggers,0),"five real deaths insufficient");
        huntGift.RecordHuntDeath();Check(huntGift.FirstHuntOffer(1,huntRng,FocusMode.Daggers,0)&&huntGift.OfferedCount==3,"six accepted deaths advance first wave gift");
        huntGift.RecordHuntDeath();Check(huntGift.HuntDeaths==6&&!huntGift.FirstHuntOffer(1,huntRng,FocusMode.Daggers,0)&&huntGift.Choose(huntGift.OfferedAt(0))&&!huntGift.WaveOffer(2,huntRng,FocusMode.Daggers,0),"early choice never awards wave two twice");
        Check(!huntGift.WaveOffer(3,huntRng,FocusMode.Daggers,0)&&huntGift.WaveOffer(4,huntRng,FocusMode.Daggers,0),"later gifts preserve even wave cadence");
        huntGift.Reset();Check(huntGift.HuntDeaths==0,"hunt reset");huntGift.Draft(huntRng,FocusMode.Daggers,0);for(int i=0;i<6;i++)huntGift.RecordHuntDeath();Check(!huntGift.FirstHuntOffer(1,huntRng,FocusMode.Daggers,0)&&huntGift.Choose(huntGift.OfferedAt(0))&&!huntGift.FirstHuntOffer(1,huntRng,FocusMode.Daggers,0)&&huntGift.WaveOffer(2,huntRng,FocusMode.Daggers,0),"gem-first draft unchanged");
        huntGift.Reset();for(int i=0;i<6;i++)huntGift.RecordHuntDeath();Check(!huntGift.FirstHuntOffer(2,huntRng,FocusMode.Daggers,0)&&huntGift.WaveOffer(2,huntRng,FocusMode.Daggers,0),"30 second fallback unchanged");
        relic.Activate(RelicKind.Veil);
        Check(relic.AbsorbContact()&&relic.WardReady,"timed veil comes first");
        relic.Tick(1.2f);Check(relic.AbsorbContact()&&!relic.WardReady,"reserve absorbs next contact");
        relic.Offer();Check(relic.Choose(PerkKind.Capacitor)&&!relic.CanChoose(PerkKind.Capacitor),"capacitor cap");
        var guided=new ArenaRules();Check(!guided.RefundHoming(true,true),"no early charges");
        for(int i=0;i<71;i++)guided.Collect();
        Check(guided.SpendHoming()&&!guided.RefundHoming(false,true)&&guided.RefundHoming(true,relic.Refunds)&&guided.Charges==1,"refund only homing kill");
        for(int i=0;i<148;i++)guided.Collect();
        Check(!guided.RefundHoming(true,true)&&guided.Collect()&&guided.Level==4,"refund cannot steal level threshold");
        for(int i=0;i<2;i++){relic.Offer();Check(relic.Choose(PerkKind.Quickfire),"quickfire");}
        Check(Math.Abs(relic.FireRate-1.3f)<.001f&&!relic.CanChoose(PerkKind.Quickfire),"fire rate cap");
        relic.Reset();Check(!relic.Refunds&&relic.FireRate==1&&!relic.WardReady&&relic.WaveOffer(2),"new run gear wipe");
        Check(!FocusRules.Unlocked(FocusMode.EmberStar,2)&&FocusRules.Unlocked(FocusMode.EmberStar,3),"ember star unlock");
        Check(!FocusRules.Unlocked(FocusMode.StormOrb,3)&&FocusRules.Unlocked(FocusMode.StormOrb,4),"storm orb unlock");
        Check(FocusRules.Next(FocusMode.Scythe,3)==FocusMode.EmberStar&&FocusRules.Next(FocusMode.EmberStar,3)==FocusMode.Daggers&&FocusRules.Next(FocusMode.EmberStar,4)==FocusMode.StormOrb&&FocusRules.Next(FocusMode.StormOrb,4)==FocusMode.Daggers,"five form cycle");
        Check(FocusRules.Count(FocusMode.EmberStar)==4&&FocusRules.Count(FocusMode.StormOrb)==1&&FocusRules.Interval(FocusMode.StormOrb)>FocusRules.Interval(FocusMode.EmberStar),"distinct spell forms");
        var deckA=new EncounterDeck(9123);var deckB=new EncounterDeck(9123);var deckC=new EncounterDeck(9119);
        bool different=false;var seen=new System.Collections.Generic.HashSet<EnemyKind>();
        for(int i=0;i<256;i++){
            var a=deckA.Pick(90);var b=deckB.Pick(90);var c=deckC.Pick(90);
            Check(a==b,"same seed same encounters");different|=a!=c;seen.Add(a);
            float angleA=deckA.Jitter(30),angleB=deckB.Jitter(30);
            Check(angleA==angleB&&Math.Abs(angleA)<=30,"bounded deterministic angle");deckC.Jitter(30);
        }
        var balanceDeck=new EncounterDeck(99);var balance=new int[ArenaCodex.EnemyCount];for(int i=0;i<9000;i++)balance[(int)balanceDeck.Pick(150)]++;
        foreach(var k in new[]{EnemyKind.SkullI,EnemyKind.SkullII,EnemyKind.Squid,EnemyKind.Wraith,EnemyKind.Spider,EnemyKind.Maw,EnemyKind.Centipede,EnemyKind.RiftMoth,EnemyKind.BellPriest,EnemyKind.RuinHarbinger})Check(balance[(int)k]>480&&balance[(int)k]<760,"similar late common enemy frequency");
        Check(balance[(int)EnemyKind.TideWarden]>200&&balance[(int)EnemyKind.TideWarden]<500&&balance[(int)EnemyKind.EchoStalker]>350,"special encounters remain bounded and present");
        Check(different&&seen.Contains(EnemyKind.Wraith)&&seen.Contains(EnemyKind.Maw)&&seen.Contains(EnemyKind.Squid)&&seen.Contains(EnemyKind.Centipede)&&seen.Contains(EnemyKind.RiftMoth)&&seen.Contains(EnemyKind.BellPriest),"different seeds and diverse late waves");
        for(int i=0;i<100;i++){var early=deckA.Pick(8);Check(early==EnemyKind.SkullI||early==EnemyKind.Squid,"early pressure gate");}
        var themeA=new EncounterDeck(71);var themeB=new EncounterDeck(71);
        WaveTheme? previous=null;
        for(int round=0;round<6;round++){
            var bag=new System.Collections.Generic.HashSet<WaveTheme>();
            for(int i=0;i<EncounterDeck.ThemeCount;i++){var a=themeA.NextWaveTheme();var b=themeB.NextWaveTheme();Check(a==b&&previous!=a,"deterministic distinct consecutive themes");previous=a;bag.Add(a);}
            Check(bag.Count==EncounterDeck.ThemeCount,"balanced six-theme bag");
        }
        Check(themeA.PickForWave(150,WaveTheme.Hunt,0)==EnemyKind.RiftMoth&&themeA.PickForWave(150,WaveTheme.Ritual,0)==EnemyKind.BellPriest&&themeA.PickForWave(150,WaveTheme.Siege,3)==EnemyKind.Wraith,"distinct late wave identities");
        for(int i=0;i<400;i++){var k=themeA.Pick(58);Check(k!=EnemyKind.RiftMoth&&k!=EnemyKind.BellPriest,"new enemy first debut gate");Check(themeA.Pick(75)!=EnemyKind.BellPriest,"priest debut gate");}
        var relicBag=new EncounterDeck(17);for(int cycle=0;cycle<6;cycle++){var bag=new System.Collections.Generic.HashSet<int>();for(int i=0;i<3;i++)bag.Add(relicBag.NextRelic());Check(bag.Count==3,"balanced random relic bag");}
        var vitality=new RunVitality();
        Check(vitality.Hp==100&&vitality.TakeHit(34)&&vitality.Hp==66,"first hit is survivable");
        Check(!vitality.TakeHit(55)&&vitality.Hp==66,"contact immunity prevents repeated frame damage");
        vitality.Tick(float.NaN);vitality.Tick(float.PositiveInfinity);Check(vitality.Grace>0&&vitality.Flash==1,"invalid vitality delta safe");
        vitality.Tick(1.06f);Check(vitality.TakeHit(55)&&vitality.Hp==11,"heavy hit after grace");
        vitality.Heal(40);Check(vitality.Hp==51,"boss recovery");
        vitality.Heal(100);Check(vitality.Hp==100,"healing capped");
        vitality.Tick(1.06f);Check(vitality.TakeHit(100)&&vitality.Hp==0&&!vitality.TakeHit(1),"lethal damage");
        vitality.Heal(100);Check(vitality.Hp==0,"dead player cannot heal");
        vitality.Reset();Check(vitality.Hp==100&&vitality.Grace==0&&vitality.Flash==0,"fresh run full health");
        foreach(int cap in new[]{100,135,150,180}){
            vitality.Reset(cap);
            Check(!vitality.LowHealth&&!vitality.Wounded&&vitality.DangerFraction==0,"full health has no warning");
            int low=cap*35/100,medium=cap*65/100;
            vitality.TakeHit(cap-medium-1);
            Check(!vitality.Wounded,"above 65 percent");
            vitality.Tick(1.1f);vitality.TakeHit(1);
            Check(vitality.Wounded&&!vitality.LowHealth,"wounded at 65 percent");
            vitality.Tick(1.1f);vitality.TakeHit(medium-low-1);
            Check(!vitality.LowHealth&&vitality.DangerFraction==0,"above low health threshold");
            vitality.Tick(1.1f);vitality.TakeHit(1);
            Check(vitality.LowHealth&&vitality.RallyFraction==1,"new wound at low health threshold");
            vitality.Tick(RunVitality.RallyWindow/2);
            Check(vitality.RallyFraction==.5f,"half of counterattack time remains");
            vitality.Heal(1);
            Check(vitality.RallyFraction==0&&!vitality.LowHealth,"healed wound clears timer and warning");
            vitality.TakeHit(low+1);
            Check(vitality.DangerFraction==1&&vitality.RallyFraction==0,"lethal hit leaves no recovery window");
        }
        var rally=new RunVitality();
        Check(rally.RallyFromHit(999)==0&&rally.RecoverableHp==0,"rally requires a recent wound");
        rally.TakeHit(34);Check(rally.RecoverableHp==20&&rally.RallyRemaining==2.5f&&rally.Hp==66,"rally bounded recent injury, no free heal");
        Check(rally.RallyFromHit(float.NaN)==0&&rally.RallyFromHit(float.PositiveInfinity)==0&&rally.RallyFromHit(-1)==0,"rally rejects invalid damage");
        Check(rally.RallyFromHit(.10f)==0&&rally.RallyFromHit(.10f)==1&&rally.Hp==67&&rally.RecoverableHp==19,"fractional hits do not round up");
        Check(rally.RallyFromHit(99)==0,"rally cooldown blocks simultaneous heal");
        rally.Tick(.17f);Check(rally.RallyFromHit(99)==4&&rally.Hp==71,"bounded recovery per hit");
        rally.Heal(10);Check(rally.Hp==81&&rally.RecoverableHp==5,"external heal consumes recoverable wound");
        rally.Tick(2.4f);Check(rally.RallyRemaining==0&&rally.RecoverableHp==0&&rally.RallyFromHit(99)==0,"expired wound cannot be recovered");
        rally.TakeHit(8);Check(rally.RecoverableHp==8,"new wound cannot reopen old missing vitality");
        rally.Tick(1.1f);rally.TakeHit(7);Check(rally.RecoverableHp==7,"new hit does not extend prior wound");
        rally.Tick(1.1f);rally.TakeHit(1000);Check(rally.Hp==0&&rally.RecoverableHp==0&&rally.RallyFromHit(999)==0,"no rally from lethal injury");
        rally.Reset(135);rally.TakeHit(6);rally.Tick(float.NaN);Check(rally.RecoverableHp==6&&rally.RallyRemaining==2.5f,"invalid delta cannot change window");
        rally.Heal(1000);Check(rally.Hp==135&&rally.RecoverableHp==0,"external full heal clears rally");
        rally.Tick(1.1f);Check(rally.TakeHit(12)&&rally.RecoverableHp==12,"active wound before end");rally.End();Check(rally.RecoverableHp==0&&rally.RallyRemaining==0&&rally.Hp==0,"end clears rally");
        var combatBell=new CombatBellRules();
        Check(combatBell.Charge==0&&!combatBell.Ready&&!combatBell.TryCast(1,0),"bell cannot ring empty");
        for(int i=0;i<9;i++)combatBell.Kill(false);
        Check(combatBell.Charge==90&&!combatBell.Ready,"bell charges from enemy defeats");
        combatBell.Kill(true);Check(combatBell.Charge==100&&combatBell.Ready,"boss charge capped");
        Check(!combatBell.TryCast(0,1)&&combatBell.Ready,"empty pulse does not spend charge");
        Check(!combatBell.TryCast(1,float.NaN)&&combatBell.Ready,"invalid clock rejects cast");
        Check(combatBell.TryCast(3,10)&&combatBell.Charge==0&&combatBell.Affected==3&&combatBell.FeedbackActive(10.5f),"bell atomic spend and cue");
        Check(!combatBell.TryCast(2,10.1f)&&!combatBell.FeedbackActive(12),"no double spend, cue expires");
        Check(CombatBellRules.Within(49)&&!CombatBellRules.Within(49.1f)&&!CombatBellRules.Within(float.NaN)&&!CombatBellRules.Within(-1),"real radius bounded");
        Check(CombatBellRules.Stagger(false,false)==.6f&&CombatBellRules.Stagger(true,false)==0&&CombatBellRules.Stagger(false,true)==0,"armored foes are not stunlocked");
        Check(CombatBellRules.Mark(true,false)==4&&CombatBellRules.Mark(false,true)==4&&CombatBellRules.Mark(false,false)==0,"boss and elite mark only");
        Check(CombatBellRules.Amplify(.5f,4)==.625f&&CombatBellRules.Amplify(.5f,0)==.5f&&CombatBellRules.Amplify(0,4)==0,"mark amplifies accepted damage only");
        var illusion=new SanityClock();for(int i=0;i<8;i++)illusion.Hit(100);
        illusion.Advance(.05f,1f,true);Check(illusion.TakePulse()&&illusion.PhantomAvailable(0)&&illusion.PhantomAvailable(1),"pulse enables two bounded illusions");
        float preDispel=illusion.Value;
        Check(illusion.TryDispelPhantom(0)&&!illusion.TryDispelPhantom(0)&&!illusion.TryDispelPhantom(-1)&&!illusion.TryDispelPhantom(2)&&illusion.PhantomAvailable(1)&&Math.Abs(illusion.Value-preDispel-SanityIllusionRules.Recovery)<.001f,"one recovery per illusion");
        var focus=new SanityIllusionFocus();for(int i=0;i<12;i++)Check(!focus.Advance(0,.05f),"focus requires duration");
        Check(!focus.Advance(-1,.05f)&&!focus.Advance(0,.05f),"losing sight resets focus");
        for(int i=0;i<13;i++)Check(!focus.Advance(0,.05f),"hold duration still bounded");
        Check(focus.Advance(0,.05f),"focused look succeeds");
        Check(SanityIllusionRules.CanFocus(.999f,8)&&!SanityIllusionRules.CanFocus(.999f,14)&&!SanityIllusionRules.CanFocus(.95f,8)&&!SanityIllusionRules.CanFocus(float.NaN,8),"gaze cone and range");
        Check(SanityIllusionRules.HitsSphere(0,0,0,0,0,10,0,0,4,.7f)&&!SanityIllusionRules.HitsSphere(0,0,0,0,0,3,0,0,4,.7f)&&!SanityIllusionRules.HitsSphere(0,0,0,0,0,10,2,0,4,.7f),"actual segment not infinite ray or near miss");
        Check(illusion.TryDispelPhantom(1)&&!illusion.TryDispelPhantom(1),"second phantom spends once");illusion.Reset();Check(!illusion.TryDispelPhantom(0),"reset clears phantom eligibility");
        var bellSanity=new SanityClock();bellSanity.SpendResonance();Check(bellSanity.Value==92,"ring has real sanity cost");
        for(int i=0;i<5;i++)combatBell.Kill(false);combatBell.Reset();Check(combatBell.Charge==0&&combatBell.Affected==0&&!combatBell.FeedbackActive(0),"bell reset");
        var expedition=new ExpeditionFlow();
        Check(RunOptions.ModeCount==5&&RunOptions.ClampMode(3)==RunOptions.Expedition&&RunOptions.ClampMode(4)==RunOptions.Campaign&&RunOptions.Clamp(3)==2,"campaign fifth mode preserves expedition and difficulty identities");
        expedition.Reset(false);Check(!expedition.Enabled&&!expedition.Advance(100,999,999),"old modes unaffected");
        expedition.Reset(true);Check(expedition.Act==1&&expedition.Phase==ExpeditionPhase.Hunt&&expedition.Scene==0&&expedition.Boss==EnemyKind.VeilBoss,"first real act");
        Check(!expedition.Advance(14,8,0)&&!expedition.Advance(15,7,0),"invalid decreasing totals cannot bypass gates");
        Check(expedition.Advance(15,8,0)&&expedition.Phase==ExpeditionPhase.Boss,"time and kill gate both required");
        Check(!expedition.Advance(17,9,0)&&!expedition.TryChoose(ExpeditionRoute.Safe,out _,out _),"no portal before defeating boss");
        Check(expedition.Advance(20,10,1)&&expedition.Phase==ExpeditionPhase.Portal,"boss victory opens physical route");
        Check(!expedition.TryChoose(ExpeditionRoute.Extract,out _,out _),"no false final extraction");
        Check(expedition.TryChoose(ExpeditionRoute.Peril,out int safeHeal,out int perilXp)&&safeHeal==0&&perilXp==40&&expedition.Act==2&&expedition.Scene==2&&expedition.Risky&&expedition.Incoming(34)==39,"peril route trades safety for XP");
        Check(!expedition.TryChoose(ExpeditionRoute.Peril,out _,out _)&&!expedition.Advance(30,24,1),"route cannot be collected twice or skip act time");
        Check(expedition.Advance(45,24,1)&&expedition.Boss==EnemyKind.TideLord&&expedition.Advance(46,25,2),"second act boss gate");
        Check(expedition.TryChoose(ExpeditionRoute.Safe,out int heal,out int xp)&&heal==20&&xp==10&&expedition.Act==3&&expedition.Scene==1&&!expedition.Risky&&expedition.Incoming(34)==34,"sanctuary route heals and clears peril");
        Check(!expedition.Advance(float.PositiveInfinity,100,2)&&expedition.Advance(81,45,2)&&expedition.Boss==EnemyKind.OracleBoss&&expedition.Advance(82,46,3),"third act and finite clock");
        Check(!expedition.TryChoose(ExpeditionRoute.Peril,out _,out _)&&expedition.TryChoose(ExpeditionRoute.Extract,out heal,out xp)&&xp==60&&expedition.Phase==ExpeditionPhase.Complete,"single final extraction and reward");
        var expeditionProfile=new EmberProfile();var expeditionRewards=new RunRewards();expeditionRewards.Begin();expeditionRewards.Checkpoint(60);Check(expeditionRewards.Bank(expeditionProfile,82,1,false)&&expeditionProfile.deaths==0&&expeditionProfile.credits>0&&!expeditionRewards.Bank(expeditionProfile,82,1,false),"successful extraction banks once without death");
        expeditionProfile.AddRecord(new ArenaRunRecord{seconds=82,score=100,mode=RunOptions.Expedition,difficulty=0,hero=0,stage=4});Check(expeditionProfile.Records(RunOptions.Expedition,0).Length==1&&expeditionProfile.Records(0,0).Length==0,"expedition ranking separated");
        Check(LibraryGeometryRules.ValidVertex(4.53f,11.02f,-1.085f)&&!LibraryGeometryRules.ValidVertex(5.1f,9,0)&&!LibraryGeometryRules.ValidVertex(float.NaN,1,1)&&LibraryGeometryRules.SafeWorld(30.02f,0)&&!LibraryGeometryRules.SafeWorld(24,0),"library module bounds and safe perimeter");
        Check(DesktopRenderRules.RichSurface(true,false,true)&&!DesktopRenderRules.RichSurface(true,true,true)&&!DesktopRenderRules.RichSurface(false,false,true)&&!DesktopRenderRules.RichSurface(true,false,false),"SSAO and relief only on supported desktop Ultra");
        var archiveCycle=new LibraryClock();archiveCycle.Reset(123,10);
        Check(archiveCycle.Phase==ArenaEventPhase.Idle&&archiveCycle.Advance(27)==ArenaEventTransition.None,"library waits after entering map");
        Check(archiveCycle.Advance(28)==ArenaEventTransition.Warning&&archiveCycle.Sector>=0&&archiveCycle.Sector<8&&!archiveCycle.Hold(true,.1f),"telegraph before archive seal activates");
        int oldArchiveSector=archiveCycle.Sector;Check(archiveCycle.Advance(31)==ArenaEventTransition.Started&&archiveCycle.Contains(archiveCycle.X,archiveCycle.Z)&&!archiveCycle.Contains(0,0),"physical safe rune area");
        for(int i=0;i<8;i++)Check(!archiveCycle.Hold(true,.05f),"archive requires continuous hold");
        Check(!archiveCycle.Hold(false,.05f)&&archiveCycle.Dwell==0,"leave circle resets dwell");
        bool archiveReward=false;for(int i=0;i<30;i++)archiveReward|=archiveCycle.Hold(true,.05f);
        Check(archiveReward&&archiveCycle.Rewarded&&!archiveCycle.Hold(true,1),"one reward per active seal");
        Check(archiveCycle.Advance(40)==ArenaEventTransition.Ended&&!archiveCycle.Hold(true,.1f),"archive expires");
        Check(archiveCycle.Advance(100)==ArenaEventTransition.Warning&&archiveCycle.Sector!=oldArchiveSector,"new rune sector never repeats immediately");
        var rngA=new ArenaRandom(123456);
        var rngB=new ArenaRandom(123456);
        bool same=true;for(int i=0;i<64;i++){same&=rngA.Range(0,100000)==rngB.Range(0,100000);}
        Check(same,"seeded RNG reproducibility");
        var rng=new ArenaRandom(987);bool rangeOk=true;
        for(int i=0;i<256;i++){int n=rng.Range(-3,4);float f=rng.Range(-2f,3f);rangeOk&=n>=-3&&n<4&&f>=-2f&&f<3f&&rng.Value>=0&&rng.Value<1;}
        Check(rangeOk&&rng.Range(5,5)==5&&rng.Range(2f,1f)==2f,"RNG bounds");
        var draftA=new RelicRules();var draftB=new RelicRules();
        draftA.Offer(new ArenaRandom(441));draftB.Offer(new ArenaRandom(441));
        Check(draftA.ChoicePending&&draftA.OfferedCount==3&&draftB.OfferedCount==3,"three perk draft");
        bool sameDraft=true;for(int i=0;i<3;i++)sameDraft&=draftA.OfferedAt(i)==draftB.OfferedAt(i);
        Check(sameDraft&&draftA.OfferedAt(0)!=draftA.OfferedAt(1)&&draftA.OfferedAt(1)!=draftA.OfferedAt(2),"unique seeded perk draft");
        bool rejected=false;for(int i=0;i<6;i++)if(!draftA.IsOffered((PerkKind)i)&&draftA.CanChoose((PerkKind)i))rejected|=!draftA.Choose((PerkKind)i);
        Check(rejected&&draftA.Choose(draftA.OfferedAt(0)),"only offered perk can be selected");
        draftA.Offer(new ArenaRandom(2));Check(draftA.ChoicePending&&draftA.OfferedCount==3,"perk draft refresh");
        var eventsA=new ArenaEventClock(991);var eventsB=new ArenaEventClock(991);
        Check(eventsA.Advance(31)==ArenaEventTransition.None&&eventsA.Kind==ArenaEventKind.None,"opening protected from events");
        Check(eventsA.Advance(32)==ArenaEventTransition.Warning&&eventsB.Advance(32)==ArenaEventTransition.Warning&&eventsA.Kind==eventsB.Kind,"seeded arena warning");
        Check(eventsA.FireRate==1&&eventsA.Gravity==1&&eventsA.MagnetBonus==0,"warning does not activate bonuses");
        Check(eventsA.Advance(34.99f)==ArenaEventTransition.None&&eventsA.Phase==ArenaEventPhase.Warning,"full warning time");
        Check(eventsA.Advance(35)==ArenaEventTransition.Started&&eventsA.Phase==ArenaEventPhase.Active,"event begins");
        var seenEvents=new System.Collections.Generic.HashSet<ArenaEventKind>();
        float at=35;
        for(int i=0;i<ArenaEventClock.KindCount;i++){
            seenEvents.Add(eventsA.Kind);if(eventsA.Kind==ArenaEventKind.GraveWeight)Check(eventsA.Gravity==1.35f&&eventsA.MagnetBonus==5f&&eventsA.FireRate==1&&eventsA.MagicScale==1,"grave weight trades aerial mobility for pickup reach");if(eventsA.Kind==ArenaEventKind.SilentFlame)Check(eventsA.FireRate==.75f&&eventsA.MagicScale==1.40f&&eventsA.Gravity==1&&eventsA.MagnetBonus==0,"silent flame trades attack tempo for power");if(eventsA.Kind==ArenaEventKind.Debt)Check(eventsA.MagicScale==1.25f&&eventsA.IncomingDamage(20)==23,"debt trade-off");if(eventsA.Kind==ArenaEventKind.Quiet)Check(eventsA.EnemySpeed==.8f&&eventsA.BonusDrops(3,false)==3,"quiet window");
            Check((eventsA.FireRate>1?1:0)+(eventsA.Gravity<1?1:0)+(eventsA.MagnetBonus>0?1:0)+(eventsA.EnemySpeed>1?1:0)+(eventsA.Kind==ArenaEventKind.GemRain?1:0)+(eventsA.Kind==ArenaEventKind.Overcharge?1:0)+(eventsA.EnemySpeed<1?1:0)+(eventsA.MagicScale>1?1:0)==1,"one tactical bonus at a time");
            Check(eventsA.Advance(at+11)==ArenaEventTransition.None&&eventsA.Remaining>0,"duration stable");
            Check(eventsA.Advance(at+12)==ArenaEventTransition.Ended&&eventsA.FireRate==1&&eventsA.Gravity==1&&eventsA.MagnetBonus==0&&eventsA.EnemySpeed==1&&eventsA.MagicScale==1&&eventsA.IncomingDamage(20)==20,"event expires");
            if(i<ArenaEventClock.KindCount-1){at+=52;Check(eventsA.Advance(at)==ArenaEventTransition.Warning,"no missed warning after time jump");at+=3;Check(eventsA.Advance(at)==ArenaEventTransition.Started,"next event starts");}
        }
        Check(seenEvents.Count==ArenaEventClock.KindCount,"shuffle bag exposes all events");
        ArenaEventKind previousEvent=ArenaEventKind.None;
        var rotations=new ArenaEventClock(1234);var rotationsTwin=new ArenaEventClock(1234);
        for(int bag=0;bag<3;bag++){
            var cycle=new System.Collections.Generic.HashSet<ArenaEventKind>();
            for(int j=0;j<ArenaEventClock.KindCount;j++){
                float warn=32+55*(bag*ArenaEventClock.KindCount+j);
                Check(rotations.Advance(warn)==ArenaEventTransition.Warning&&rotationsTwin.Advance(warn)==ArenaEventTransition.Warning&&rotations.Kind==rotationsTwin.Kind&&rotations.Kind!=previousEvent&&cycle.Add(rotations.Kind),"seeded event bag no duplicates or boundary repeats");
                previousEvent=rotations.Kind;
                Check(rotations.FireRate==1&&rotations.Gravity==1&&rotations.MagnetBonus==0&&rotations.MagicScale==1,"both new effects are neutral during warning");
                Check(rotations.Advance(warn+3)==ArenaEventTransition.Started&&rotationsTwin.Advance(warn+3)==ArenaEventTransition.Started,"full warning before active");
                Check(rotations.Advance(warn+15)==ArenaEventTransition.Ended&&rotationsTwin.Advance(warn+15)==ArenaEventTransition.Ended&&rotations.FireRate==1&&rotations.Gravity==1&&rotations.MagnetBonus==0&&rotations.MagicScale==1,"every event bounded and restores defaults");
            }
        }
        eventsA.Reset(991);Check(eventsA.Kind==ArenaEventKind.None&&eventsA.Advance(float.NaN)==ArenaEventTransition.None&&eventsA.Advance(32)==ArenaEventTransition.Warning&&eventsA.Kind==eventsB.Kind,"restart and invalid time safe");
        float gx=30,gz=40;Check(MobileAssistRules.Clamp(ref gx,ref gz)&&Math.Abs(Math.Sqrt(gx*gx+gz*gz)-MobileAssistRules.SafeRadius)<.001f,"guard clamps circle");
        gx=2;gz=3;Check(!MobileAssistRules.Clamp(ref gx,ref gz)&&gx==2&&gz==3,"guard keeps interior");
        Check(MobileAssistRules.Stick(.08f)==0&&MobileAssistRules.Stick(.5f)<.4f&&MobileAssistRules.Stick(2)==1,"touch radial curve");
        Check(MobileAssistRules.Cone(2,true)<MobileAssistRules.Cone(2,false)&&MobileAssistRules.Cone(1,false)>MobileAssistRules.Cone(3,false),"target retention");
        Check(MobileAssistRules.LeadTime(4,FocusMode.Lance,false)<MobileAssistRules.LeadTime(4,FocusMode.StormOrb,false)&&MobileAssistRules.LeadTime(30,FocusMode.StormOrb,false)==.24f,"bounded motion prediction");
        Check(MobileAssistRules.AimScore(12,.97f,false)>MobileAssistRules.AimScore(7,.78f,false)&&float.IsNegativeInfinity(MobileAssistRules.AimScore(5,.2f,false))&&float.IsNegativeInfinity(MobileAssistRules.AimScore(35,1,false)),"assist prefers visible cone");
        var shop=new EmberProfile();shop.experience=90;shop.Repair();Check(shop.credits==90&&shop.shopVersion==2,"old profile migration once");shop.Repair();Check(shop.credits==90,"no repeated migration");
        int firstCost=shop.ShopCost(0);Check(shop.Buy(0)&&shop.StartingHp==115&&shop.credits==90-firstCost,"shop persistent HP purchase");
        shop.credits=108;Check(shop.Buy(1)&&shop.StartingGems==2&&shop.Buy(2)&&shop.StartingWard&&!shop.Buy(2),"gems and single starting ward");
        shop.credits=0;Check(!shop.Buy(0),"no unearned purchase");shop.credits=150;shop.Buy(0);shop.Buy(0);Check(shop.StartingHp==145&&!shop.Buy(0),"shop rank cap");
        var hpShop=new RunVitality();hpShop.Reset(shop.StartingHp);Check(hpShop.Hp==145&&hpShop.Capacity==145,"run capacity");hpShop.TakeHit(34);hpShop.Heal(100);Check(hpShop.Hp==145,"heart cap");
        var earn=new RunRewards();earn.Begin();earn.Kill(false,1);earn.Kill(true,2);earn.Milestone();var newcomer=new EmberProfile();Check(earn.Bank(newcomer,20,2)&&newcomer.credits>0&&!earn.Bank(newcomer,20,2),"shop banking exactly once");
        var goals=new ArenaStages();Check(!goals.Advance(29,0)&&goals.Stage==1&&goals.Advance(30,0)&&goals.Stage==2&&!goals.Advance(69,0),"first stage");Check(goals.Advance(70,1)&&goals.Stage==3&&goals.Advance(105,2)&&goals.Stage==4&&goals.Advance(150,2)&&goals.Stage==5&&!goals.Advance(200,2),"boss stages one-time");goals.Reset();Check(goals.Stage==1,"fresh stage run");
        Check(RenderBenchmarkRules.StressCount(22)==22&&RenderBenchmarkRules.StressCount(32)==32&&RenderBenchmarkRules.StressCount(48)==48&&RenderBenchmarkRules.StressCount(500)==22&&RenderBenchmarkRules.StressCount(-1)==22,"Only bounded reproducible renderer stress loads");
        var bench=new double[]{16,8,10,20,40};Check(RenderBenchmarkRules.Summarize(bench,5,out var mean,out var p95,out var p99)&&Math.Abs(mean-18.8)<.001&&p95==40&&p99==40,"benchmark mean and tail percentile");
        Check(!RenderBenchmarkRules.Summarize(new[]{8d,double.NaN},2,out _,out _,out _)&&!RenderBenchmarkRules.Summarize(new[]{0d},1,out _,out _,out _)&&RenderBenchmarkRules.Percentile(new[]{1d,2d,3d,4d},4,.5)==2,"benchmark rejects invalid samples and uses nearest rank");
        var thermal=new MobileThermalPolicy();Check(thermal.Sample(-1,120)==120&&thermal.Sample(2,120)==120&&thermal.Sample(3,120)==60&&thermal.Sample(4,120)==30,"thermal fallback only severe and critical");for(int i=0;i<3;i++)Check(thermal.Sample(1,90)==30,"thermal cooldown hysteresis");Check(thermal.Sample(0,90)==90&&thermal.Sample(0,30)==30,"thermal recovers original cap");
        var fastGovernor=new MobileRenderGovernor();for(int i=0;i<90;i++)fastGovernor.Sample(1f/60,2,120);Check(fastGovernor.Step==1,"120Hz target downscales when only 60fps");for(int i=0;i<270;i++)fastGovernor.Sample(1f/120,2,120);Check(fastGovernor.Step==0,"120Hz target recovers after three fast windows");
        var governor=new MobileRenderGovernor();Check(governor.Height(2,1080)==1080&&governor.Height(1,1080)==810&&governor.Height(2,540)==540,"higher mobile resolution without oversampling");
        for(int i=0;i<120;i++)governor.Sample(.03f,2);Check(governor.Step>0&&governor.Height(2,1080)<1080,"slow frame downscale");governor.Reset();Check(governor.Step==0,"quality reset");
        int wide=VisualDepthRules.BudgetHeight(governor.Height(2,1440),3200,1440);
        Check(wide<=1080&&wide<1080&&(long)MobileDisplayRules.RenderWidth(wide,3200,1440,true)*wide<=VisualDepthRules.MobilePixels,"wide mobile pixel budget");
        Check(VisualDepthRules.BudgetHeight(1080,1920,1080)==1080&&VisualDepthRules.BudgetHeight(1080,1280,720)==720,"full HD when supported, never supersample");
        Check(VisualDepthRules.Key(0)>VisualDepthRules.Key(1)&&VisualDepthRules.Key(1)>VisualDepthRules.Key(2)&&VisualDepthRules.Key(1)>.40f&&VisualDepthRules.Rim(1)>VisualDepthRules.Key(1),"darkness stays distinct, silhouettes recover light");
        Check(VisualDepthRules.ShadowDistance(0,false)==0&&VisualDepthRules.ShadowDistance(1,false)==22&&VisualDepthRules.ShadowDistance(2,false)==38,"desktop renderer shadow budget");
        Check(VisualDepthRules.ShadowDistance(0,true)==0&&VisualDepthRules.ShadowDistance(1,true)==0&&VisualDepthRules.ShadowDistance(2,true)==18,"mobile renderer shadow budget");
        Check(VisualDepthRules.UrpLightBudget(0,true)==1&&VisualDepthRules.UrpLightBudget(1,true)==2&&VisualDepthRules.UrpLightBudget(2,true)==4&&VisualDepthRules.UrpLightBudget(2,false)==4,"URP light budget never exceeds four");
        Check(VisualDepthRules.DepthBits(0,true,true)==16&&VisualDepthRules.DepthBits(1,true,true)==24&&VisualDepthRules.DepthBits(1,false,true)==16&&VisualDepthRules.DepthBits(2,false,false)==24,"URP medium depth precision, preserve built-in and mobile low");
        Check(SurfaceClarityRules.DetailStrength(2,false,true,2560,1440,2560,1440)>.1f&&SurfaceClarityRules.DetailStrength(2,false,true,1280,720,1920,1080)>.2f,"desktop midtone clarity increases when upscaled");
        Check(SurfaceClarityRules.DetailStrength(2,true,true,1920,1080,1920,1080)==0&&SurfaceClarityRules.DetailStrength(2,false,true,3840,2160,3840,2160)==0&&SurfaceClarityRules.DetailStrength(1,false,true,1920,1080,1920,1080)==0&&SurfaceClarityRules.DetailStrength(2,false,false,1920,1080,1920,1080)==0,"no extra detail samples on mobile, low/medium, 4K or built-in");
        float sharpened=SurfaceClarityRules.DetailLuma(.31f,.36f,.25f,.2f,.32f,.26f);
        Check(sharpened>.31f&&sharpened<=.33201f,"enhance restrained midtone texture");
        Check(Math.Abs(SurfaceClarityRules.DetailLuma(.01f,.02f,.02f,.01f,.03f,.26f)-.01f)<.00001f&&Math.Abs(SurfaceClarityRules.DetailLuma(.4f,.9f,.2f,.2f,.4f,.26f)-.4f)<.00001f,"preserve near-black fog and bright emitter color");
        Check(Math.Abs(SurfaceClarityRules.DetailLuma(.3f,.3f,.1f,.05f,.5f,.26f)-.3f)<.00001f&&Math.Abs(SurfaceClarityRules.DetailLuma(.2f,.2f,.2f,.2f,.2f,.26f)-.2f)<.00001f,"strong silhouette edges and flat pixels unchanged");
        Check(SurfaceClarityRules.ContactProfile(0,0)==1&&SurfaceClarityRules.ContactProfile(1,1)==0&&SurfaceClarityRules.ContactProfile(.3f,1)>SurfaceClarityRules.ContactProfile(.3f,0),"low close core and softer airborne penumbra");
        Check(SurfaceClarityRules.HeightPenumbra(-3)==0&&SurfaceClarityRules.HeightPenumbra(12)==1&&SurfaceClarityRules.HeightPenumbra(3)==.5f,"bounded altitude from actual floor");
        Check(SurfaceClarityRules.FogTransmission(.1f,0,true)==1&&SurfaceClarityRules.FogTransmission(.1f,20,true)<.02f&&SurfaceClarityRules.FogTransmission(.1f,20,false)>.13f,"contact shadow fades with the same fog law");
        float contact=VisualDepthRules.ShadowRadius(.7f,.8f);
        Check(contact>.7f&&contact<=2.2f&&VisualDepthRules.ShadowRadius(4,8)<=2.2f,"bounded shared contact shadow");
        Check(VisualDepthRules.ShadowOpacity(1,.8f)>VisualDepthRules.ShadowOpacity(1,4)&&VisualDepthRules.ShadowOpacity(2,.8f)<VisualDepthRules.ShadowOpacity(1,.8f),"soft shadows respect altitude and real high shadows");
        Check(VisualDepthRules.ShadowInside(0,0,contact,.8f)&&!VisualDepthRules.ShadowInside(23.9f,0,contact,.8f)&&!VisualDepthRules.ShadowInside(float.NaN,0,contact,.8f)&&!VisualDepthRules.ShadowInside(0,0,contact,9),"no shadow outside platform or invalid position");
        Check(VisualDepthRules.SmoothRadius(.1f,.2f,.5f,.9f,0)==.2f&&VisualDepthRules.SmoothRadius(.1f,.2f,.5f,.9f,1)==.5f&&VisualDepthRules.SmoothRadius(2f,.2f,.5f,3f,.5f)>=.2f&&VisualDepthRules.SmoothRadius(2f,.2f,.5f,3f,.5f)<=.5f,"profile smoothing preserves endpoints and bounded shape");
        Check(AbyssLightRules.FogSight(0,1,0)==30&&AbyssLightRules.FogSight(1,0,0)==17&&
            AbyssLightRules.FogSight(2,1,0)==11&&AbyssLightRules.FogSight(2,1,1)==16,"mist follows pressure and weapon light");
        Check(AbyssLightRules.Preset(-1)==0&&AbyssLightRules.Preset(9)==2,"night preset range");
        Check(AbyssLightRules.Density(0,0)<AbyssLightRules.Density(1,0)&&AbyssLightRules.Density(1,0)<AbyssLightRules.Density(2,0),"three distinct darkness modes");
        Check(AbyssLightRules.Density(1,1)>AbyssLightRules.Density(1,0)&&AbyssLightRules.Density(2,1)<=.095f,"bounded pressure darkness");
        Check(AbyssLightRules.Lantern(1,0,false)<AbyssLightRules.Lantern(1,1,false)&&AbyssLightRules.Lantern(1,1,true)==AbyssLightRules.Lantern(1,0,true),"attack glow and motion accessibility");
        Check(AbyssLightRules.ThreatRange(0)==8&&AbyssLightRules.ThreatRange(2)==12&&FocusRules.ThreatSector(-5,-8,10,AbyssLightRules.ThreatRange(2))==2&&FocusRules.ThreatSector(-5,-8,10)==-1,"night alerts extend beyond classic range");
        Check(AbyssLightRules.Lantern(0,1,false)==0&&AbyssLightRules.Ambient(2)<AbyssLightRules.Ambient(1),"original mode and depth contrast");
        Check(RunRanking.Score(30,2,10,3,1,2)==1545,"reference score formula");
        Check(RunRanking.Rank(449)=="D"&&RunRanking.Rank(450)=="C"&&RunRanking.Rank(1100)=="B"&&RunRanking.Rank(2200)=="A"&&RunRanking.Rank(3800)=="S"&&RunRanking.Rank(6200)=="S+","rank ladder");
        Check(RunRanking.Medal(29)==0&&RunRanking.Medal(30)==1&&RunRanking.Medal(60)==2&&RunRanking.Medal(120)==3&&RunRanking.Medal(180)==4,"medal ladder");
        var rankingProfile=new EmberProfile();rankingProfile.Repair();for(int i=1;i<=7;i++)rankingProfile.AddRecord(new ArenaRunRecord{seconds=i*10,stage=1,wave=2,kills=i,score=i*100});
        Check(rankingProfile.topRuns.Length==5&&rankingProfile.topRuns[0].score==700&&rankingProfile.topRuns[4].score==300,"top five sorted and bounded");rankingProfile.AddRecord(new ArenaRunRecord{seconds=float.NaN,score=9999});Check(rankingProfile.topRuns[0].score==700,"invalid records ignored");
        Check(TacticalRules.Guard(.9f,false,false)<.3f&&TacticalRules.Guard(-.9f,false,false)==1&&TacticalRules.Guard(.9f,true,false)==1&&TacticalRules.Guard(.9f,false,true)==1,"guard body front, flank, weakspot and open guard");
        Check(TacticalRules.Ward(3.9f,false,false)==.65f&&TacticalRules.Ward(4.1f,false,false)==1&&TacticalRules.Ward(1,true,false)==1&&TacticalRules.Ward(1,false,true)==1,"ward bounded and no boss/weak protection");
        Check(TacticalRules.Blast(1.5f)>0&&TacticalRules.Blast(3.3f)==0,"kamikaze readable blast radius");
        var tactical=new EncounterDeck(720);bool bomber=false,knight=false;for(int i=0;i<500;i++){var k=tactical.Pick(110);bomber|=k==EnemyKind.Shatterling;knight|=k==EnemyKind.AbyssKnight;Check(tactical.Pick(30)!=EnemyKind.Shatterling&&tactical.Pick(50)!=EnemyKind.AbyssKnight,"tactical debut gate");}Check(bomber&&knight,"tactical deck diversity");
        var cycleEvents=new ArenaEventClock(27);int eventGrants=0,eventPulses=0;for(int e=0;e<ArenaEventClock.KindCount;e++){float start=35+e*55;Check(cycleEvents.Advance(start-3)==ArenaEventTransition.Warning&&cycleEvents.Advance(start)==ArenaEventTransition.Started,"extended event starts");if(cycleEvents.Kind==ArenaEventKind.GemRain){for(int j=0;j<12;j++){cycleEvents.Advance(start+j);if(cycleEvents.TryGemPulse())eventPulses++;}Check(!cycleEvents.TryGemPulse(),"gem pulse never duplicated at same time");}if(cycleEvents.Kind==ArenaEventKind.Overcharge){if(cycleEvents.TakeOvercharge())eventGrants++;Check(!cycleEvents.TakeOvercharge(),"overcharge grant once");}if(cycleEvents.Kind==ArenaEventKind.EmberHunt)Check(cycleEvents.EnemySpeed==1.08f&&cycleEvents.BonusDrops(3,false)==3&&!cycleEvents.HuntKill(false)&&!cycleEvents.HuntKill(true)&&!cycleEvents.HuntKill(false)&&cycleEvents.HuntKill(false)&&!cycleEvents.HuntKill(false),"hunt pays every third nonboss kill only");if(cycleEvents.Kind==ArenaEventKind.BlackTide){Check(cycleEvents.EnemySpeed==1.12f&&!cycleEvents.TideGem(false),"tide rewards risky pickup only");int heals=0;for(int j=0;j<20;j++)if(cycleEvents.TideGem(true))heals++;Check(heals==3&&!cycleEvents.TideGem(true),"three bounded tide heals per event");}if(cycleEvents.Kind==ArenaEventKind.Frenzy)Check(cycleEvents.EnemySpeed==1.15f&&cycleEvents.BonusDrops(3,false)==6&&cycleEvents.BonusDrops(0,false)==1&&cycleEvents.BonusDrops(4,true)==4,"frenzy speed and nonboss gems");Check(cycleEvents.Advance(start+12)==ArenaEventTransition.Ended&&cycleEvents.EnemySpeed==1&&cycleEvents.BonusDrops(3,false)==3,"extended event clears");}Check(eventGrants==1&&eventPulses==8,"all twelve events with bounded rain and grant");
        var chargeRules=new ArenaRules();Check(chargeRules.GrantEventCharges(4)==0,"charge locked before tier 3");for(int i=0;i<70;i++)chargeRules.Collect();Check(chargeRules.GrantEventCharges(4)==4&&chargeRules.Charges==4,"event grants actual homing charges");for(int i=0;i<145;i++)chargeRules.Collect();Check(chargeRules.Level==3&&chargeRules.GrantEventCharges(4)==0&&chargeRules.Charges==149,"event grant cannot skip tier milestone");
        Check(BossEncounterRules.Health(EnemyKind.VeilBoss)>=36&&BossEncounterRules.Health(EnemyKind.OracleBoss)>BossEncounterRules.Health(EnemyKind.VeilBoss)&&BossEncounterRules.Health(EnemyKind.TideLord)>BossEncounterRules.Health(EnemyKind.OracleBoss),"boss health ladder");
        Check(BossEncounterRules.Health(EnemyKind.TideWarden)>BossEncounterRules.Health(EnemyKind.Undertow)*4&&BossEncounterRules.Scale(EnemyKind.TideWarden)>BossEncounterRules.Scale(EnemyKind.Undertow)*1.5f&&BossEncounterRules.Scale(EnemyKind.TideLord)>BossEncounterRules.Scale(EnemyKind.TideWarden),"miniboss differentiated by durability and scale");
        Check(BossEncounterRules.VeilPhase(.2f,false)==1&&BossEncounterRules.VeilPhase(1.0f,false)==2&&BossEncounterRules.VeilPhase(3.0f,false)==0&&BossEncounterRules.VeilPhase(3.0f,true)==1&&BossEncounterRules.VeilPhase(3.6f,true)==2&&BossEncounterRules.VeilPhase(4.5f,true)==0,"Veil gains a second clearly warned lunge in rage only");
        Check(BossEncounterRules.OracleBolt(2.1f,2.25f,false)&&!BossEncounterRules.OracleBolt(5.3f,5.45f,false)&&!BossEncounterRules.OracleBolt(5.1f,5.25f,true)&&BossEncounterRules.OracleBolt(5.3f,5.45f,true)&&!BossEncounterRules.OracleBolt(5.45f,5.5f,true)&&!BossEncounterRules.OracleBolt(6.4f,.1f,true),"Oracle rage gains a spaced second bolt crossing without repeated casts");
        Check(BossEncounterRules.SealRadius(3)>BossEncounterRules.SealRadius(2)&&BossEncounterRules.SealRadius(2)>BossEncounterRules.SealRadius(1)&&BossEncounterRules.SealSpacing(3)>BossEncounterRules.SealRadius(3)*1.7f&&BossEncounterRules.SealSpacing(2)>BossEncounterRules.SealRadius(2)*1.7f,"tide rank danger grows with escapable seal spacing");
        var wardens=new EncounterDeck(83721);bool wardenSeen=false;for(int i=0;i<800;i++){Check(wardens.Pick(90)!=EnemyKind.TideWarden,"no recurring miniboss before late gate");wardenSeen|=wardens.Pick(145)==EnemyKind.TideWarden;}Check(wardenSeen,"late encounter deck revisits the miniboss");
        Check(EliteRules.Eligible(EnemyKind.Maw)&&EliteRules.Eligible(EnemyKind.AbyssKnight)&&EliteRules.Valid(EnemyKind.Maw,EliteAffix.Carapace)==EliteAffix.Carapace&&EliteRules.Valid(EnemyKind.AbyssKnight,EliteAffix.Frenzy)==EliteAffix.Frenzy&&EliteRules.Valid(EnemyKind.TideWarden,EliteAffix.Blood)==EliteAffix.None,"specialized elites diversify bounded mutations without promoting minibosses");
        Check(BossEncounterRules.SealDamage(1)<BossEncounterRules.SealDamage(2)&&BossEncounterRules.SealDamage(2)<BossEncounterRules.SealDamage(3)&&BossEncounterRules.SealDamage(3)<55,"rank-specific seal damage remains below a heavy body hit");
        Check(BossEncounterRules.OracleWarning(1.7f,false)&&!BossEncounterRules.OracleWarning(2.2f,false)&&BossEncounterRules.OracleWarning(4.9f,true)&&!BossEncounterRules.OracleWarning(4.7f,true)&&!BossEncounterRules.OracleWarning(4.9f,false),"each oracle attack receives an advance warning");
        Check((BossEncounterRules.OracleSecondBolt-BossEncounterRules.OracleFirstBolt)/RunOptions.EnemyTempo(2)>2.6f&&(BossEncounterRules.OracleCycle-BossEncounterRules.OracleSecondBolt+BossEncounterRules.OracleFirstBolt)/RunOptions.EnemyTempo(2)>2.6f,"oracle bolt cooldown remains reachable at nightmare tempo");
        Check(themeA.PickForWave(150,WaveTheme.Ritual,3)==EnemyKind.EchoStalker&&themeA.PickForWave(150,WaveTheme.Swarm,3)==EnemyKind.Shatterling,"late ritual and swarm introduce tactical pairings");
        Check(themeA.PickForWave(150,WaveTheme.Bastion,0)==EnemyKind.AbyssKnight&&themeA.PickForWave(150,WaveTheme.Bastion,3)==EnemyKind.AbyssStitcher,"late bastion combines armour and support");
        Check(themeA.PickForWave(150,WaveTheme.Fracture,0)==EnemyKind.RiftFission&&themeA.PickForWave(150,WaveTheme.Fracture,3)==EnemyKind.Undertow,"late fracture combines splitting and pressure");
        var earlyTheme=new EncounterDeck(917);
        for(int i=0;i<64;i++){var k=earlyTheme.PickForWave(10,WaveTheme.Bastion,i);Check(k==EnemyKind.SkullI||k==EnemyKind.Squid,"new themes preserve early enemy gate");}
        Check(RunOptions.RushBoss(3)==EnemyKind.TideLord&&TideRules.Rings(EnemyKind.TideLord)==3&&TideRules.Rings(EnemyKind.TideWarden)==2,"tide progression");
        Check(!TideRules.InSeal(1.7f,0,1.7f)&&TideRules.InSeal(-1,1,1.7f)&&TideRules.Warning(3,true)<TideRules.Warning(3,false),"safe boundary and telegraph");
        for(int i=0;i<ArenaCodex.EnemyCount;i++)Check(ArenaCodex.Name((EnemyKind)i).Length>0&&ArenaCodex.Tactic((EnemyKind)i).Length>0,"complete codex");
        Check(ArenaCodex.EnemyCount==22&&ArenaCodex.Name(EnemyKind.Shatterling).Length>0&&ArenaCodex.Tactic(EnemyKind.AbyssKnight).Length>0,"all enemy catalog entries");
        var oldCodex=new EmberProfile{totalKills=24,enemyKills=new[]{2,-1},achievementMask=-1,equippedTitle=99};oldCodex.Repair();Check(oldCodex.enemyKills.Length==22&&oldCodex.enemyKills[0]==2&&oldCodex.enemyKills[1]==0&&oldCodex.achievementMask==0&&oldCodex.equippedTitle==-1,"codex migration preserves valid counts and repairs invalid data");
        var legacyProfile=new EmberProfile{enemyKills=new int[18]};legacyProfile.enemyKills[17]=7;legacyProfile.Repair();
        Check(legacyProfile.enemyKills.Length==22&&legacyProfile.enemyKills[17]==7&&legacyProfile.enemyKills[18]==0,"18-enemy saves preserve counts when adding the stalker");
        var oldArchive=new EchoArchive{format=1,profile=new EmberProfile{enemyKills=new int[18]}};oldArchive.profile.RepairShop();oldArchive.profile.RepairHeroes();
        Check(oldArchive.Valid(),"old 18-enemy export remains importable");
        for(int i=0;i<18;i++){oldArchive.profile.enemyKills=new int[i];Check(!oldArchive.Valid(),"truncated portable enemy counts rejected: "+i);}
        oldArchive.profile.enemyKills=new int[ArenaCodex.EnemyCount];Check(oldArchive.Valid(),"current complete enemy count accepted");
        oldArchive.profile.enemyKills=new int[19];oldArchive.profile.enemyKills[18]=7;Check(oldArchive.Valid(),"old 19-enemy export remains importable");oldArchive.profile.RepairCodex();Check(oldArchive.profile.enemyKills.Length==22&&oldArchive.profile.enemyKills[18]==7&&oldArchive.profile.enemyKills[19]==0,"19 to 20 enemy migration preserves records");
        oldArchive.profile.enemyKills=new int[20];oldArchive.profile.enemyKills[19]=37;Check(oldArchive.Valid(),"20-enemy export remains compatible");oldArchive.profile.RepairCodex();Check(oldArchive.profile.enemyKills.Length==22&&oldArchive.profile.enemyKills[19]==37&&oldArchive.profile.enemyKills[20]==0&&oldArchive.profile.enemyKills[21]==0,"20 to 22 migration preserves old ordinals");
        Check((int)EnemyKind.RuinHarbinger==19&&(int)EnemyKind.AbyssStitcher==20&&(int)EnemyKind.RiftFission==21,"new enemy IDs append only");
        Check(CovenantEnemyRules.HealEligible(EnemyKind.SkullI)&&CovenantEnemyRules.HealEligible(EnemyKind.RiftFission)&&!CovenantEnemyRules.HealEligible(EnemyKind.AbyssStitcher)&&!CovenantEnemyRules.HealEligible(EnemyKind.TideWarden)&&!CovenantEnemyRules.HealEligible(EnemyKind.VeilBoss)&&!CovenantEnemyRules.HealEligible(EnemyKind.OracleBoss)&&!CovenantEnemyRules.HealEligible(EnemyKind.TideLord)&&!CovenantEnemyRules.HealEligible(EnemyKind.Centipede),"healing excludes support, special segmented and bosses");
        Check(Math.Abs(CovenantEnemyRules.Heal(6,10)-1.5f)<.001f&&Math.Abs(CovenantEnemyRules.Heal(3,5)-.9f)<.001f&&CovenantEnemyRules.Heal(10,10)==0&&CovenantEnemyRules.Heal(-1,5)==0&&CovenantEnemyRules.Heal(float.NaN,5)==0,"healing cap and finite positive state");
        for(int i=20;i<22;i++)Check(BestiaryRules.Weak((EnemyKind)i)!="Brak danych"&&BestiaryRules.Attack((EnemyKind)i)!="Brak danych"&&BestiaryRules.HasWeakPoint((EnemyKind)i),"new bestiary fully described and marked");
        Check(CovenantEnemyRules.SplitCount(false)==2&&CovenantEnemyRules.SplitCount(true)==0,"weak-point lethal hit prevents split");
        Check(balance[(int)EnemyKind.AbyssStitcher]>200&&balance[(int)EnemyKind.AbyssStitcher]<650&&balance[(int)EnemyKind.RiftFission]>200&&balance[(int)EnemyKind.RiftFission]<650,"new specialists appear at bounded rates");
        oldArchive.profile.enemyKills=new int[21];Check(!oldArchive.Valid(),"future unknown enemy counts cannot be silently discarded");
        var codexRun=new RunRewards();codexRun.Begin();codexRun.Kill(false,1,EnemyKind.SkullI);codexRun.Kill(true,2,EnemyKind.VeilBoss);Check(oldCodex.KillsOf(EnemyKind.SkullI)==0,"unbanked species progress stays run local");Check(codexRun.Bank(oldCodex,60,15)&&oldCodex.KillsOf(EnemyKind.SkullI)==1&&oldCodex.KillsOf(EnemyKind.VeilBoss)==1,"typed kills bank exactly once");
        int beforeCredits=oldCodex.credits, unlocked=oldCodex.UnlockAchievements(60,3,3,3);Check(unlocked>=5&&oldCodex.credits>beforeCredits&&oldCodex.HasAchievement(0)&&oldCodex.HasAchievement(2)&&oldCodex.HasAchievement(3),"achievement thresholds and rewards");int savedCredits=oldCodex.credits;Check(oldCodex.UnlockAchievements(60,3,3,3)==0&&oldCodex.credits==savedCredits&&!codexRun.Bank(oldCodex,60,15)&&oldCodex.KillsOf(EnemyKind.SkullI)==1,"no duplicate achievement awards or kills");Check(oldCodex.EquipTitle(0)&&!oldCodex.EquipTitle(11)&&oldCodex.equippedTitle==0,"only earned title can equip");
        var codexDodge=new RiftStep();codexDodge.Begin();codexDodge.Evade();codexDodge.Evade();Check(codexDodge.PerfectEvades==1,"one perfect dodge count per dash");codexDodge.Reset();Check(codexDodge.PerfectEvades==0,"perfect dodge resets between runs");
        var modeType=typeof(ArenaRules).Assembly.GetType("EmberArena.RunOptions");
        Check(modeType!=null,"run options exists for separate modes and difficulty");
        if(modeType!=null){
            var scale=modeType.GetMethod("ContactDamage");
            Check((int)scale.Invoke(null,new object[]{34,0})==34&&(int)scale.Invoke(null,new object[]{34,1})>34&&(int)scale.Invoke(null,new object[]{34,2})>(int)scale.Invoke(null,new object[]{34,1}),"difficulty increases incoming damage without changing normal mode");
            var daily=modeType.GetMethod("DailySeed");
            Check((int)daily.Invoke(null,new object[]{20261230})==(int)daily.Invoke(null,new object[]{20261230})&&(int)daily.Invoke(null,new object[]{20261230})!=(int)daily.Invoke(null,new object[]{20261231}),"daily seed stable and changes by date");
            var boss=modeType.GetMethod("RushBoss");
            Check((EnemyKind)boss.Invoke(null,new object[]{0})==EnemyKind.VeilBoss&&(EnemyKind)boss.Invoke(null,new object[]{1})==EnemyKind.OracleBoss&&(EnemyKind)boss.Invoke(null,new object[]{2})==EnemyKind.VeilBoss,"rush alternates bosses");
        }
        var variantProfile=new EmberProfile();variantProfile.Repair();
        variantProfile.AddRecord(new ArenaRunRecord{seconds=30,score=100,mode=0,difficulty=0});
        for(int mode=0;mode<3;mode++)for(int difficulty=0;difficulty<3;difficulty++){if(mode==0&&difficulty==0)continue;for(int j=0;j<7;j++)variantProfile.AddRecord(new ArenaRunRecord{seconds=30+j,score=200+j,mode=mode,difficulty=difficulty,day=20261230});Check(variantProfile.Records(mode,difficulty,20261230).Length==5,"bounded variant ranking");}
        Check(variantProfile.topRuns.Length==1&&variantProfile.topRuns[0].score==100&&variantProfile.variantRuns.Length==40,"classic preserved, eight independent top fives");
        variantProfile.AddRecord(new ArenaRunRecord{seconds=35,score=150,mode=2,difficulty=1,day=20261231});
        Check(variantProfile.Records(2,1,20261230).Length==0&&variantProfile.Records(2,1,20261231).Length==1,"daily records don't cross dates");
        var rushStages=new ArenaStages();Check(!rushStages.Advance(100,0,1)&&rushStages.Advance(5,1,1)&&rushStages.Stage==2&&rushStages.Advance(10,2,1)&&rushStages.Advance(15,3,1)&&rushStages.Advance(20,4,1)&&rushStages.Stage==5&&!rushStages.Advance(100,5,1),"boss rush stages require boss defeats, not timer");
        var mood=typeof(AbyssLightRules).GetMethod("Mood");
        Check(mood!=null,"cosmic mood rule");
        Check((int)mood.Invoke(null,new object[]{0,true,true,false})==0&&(int)mood.Invoke(null,new object[]{1,true,false,false})==2&&(int)mood.Invoke(null,new object[]{2,false,true,false})==3&&(int)mood.Invoke(null,new object[]{2,true,true,true})==1,"darkness mood priority and accessibility");
        var heroes = new EmberProfile(); heroes.Repair();
        Check(heroes.selectedHero==0&&heroDefault(heroes), "legacy save retains wanderer defaults");
        Check(HeroRules.Count==7&&HeroRules.StartForm(2)==FocusMode.StormOrb&&HeroRules.StartForm(3)==FocusMode.Lance&&HeroRules.StartForm(4)==FocusMode.Scythe,"six V3 class mappings plus legacy");
        Check(HeroRules.Speed(1)>1&&HeroRules.Hp(4)>25&&HeroRules.Critical(3)>1&&HeroRules.Splash(2)>1,"distinct hero bonuses");
        Check(!heroes.BuyHero(2)&&!heroes.EquipHero(2),"locked class stays locked");
        heroes.credits=500;heroes.achievementMask=1;Check(heroes.BuyHero(2)&&heroes.EquipHero(2)&&heroes.credits==365&&!heroes.BuyHero(2),"earned unlock, spend once, equip");
        var legacyMastery=new EmberProfile{heroMastery=null,credits=500,shopVersion=2};legacyMastery.RepairHeroes();Check(legacyMastery.HeroMasteryRank(0)==0&&!legacyMastery.BuyHeroMastery(2),"legacy class progress migrates and locked class cannot upgrade");
        Check(legacyMastery.BuyHeroMastery(0)&&legacyMastery.credits==410&&legacyMastery.HeroMasteryRank(0)==1&&ClassMastery.PermanentBonus(0,FocusMode.Daggers,1)==.04f,"post-run class purchase spends and boosts starting weapon");
        Check(legacyMastery.BuyHeroMastery(0)&&!legacyMastery.BuyHeroMastery(0)&&legacyMastery.HeroMasteryRank(0)==2,"class purchase observes escalating cost");
        legacyMastery.heroMastery=new[]{2};legacyMastery.RepairHeroes();Check(legacyMastery.heroMastery.Length==HeroRules.Count&&legacyMastery.HeroMasteryRank(0)==2&&legacyMastery.HeroMasteryRank(1)==0,"short old mastery arrays preserve values");
        // Class experience is independent from global XP and paid weapon mastery.
        var pathProfile=new EmberProfile{shopVersion=2,heroAffinity=null,credits=100};pathProfile.Repair();
        Check(pathProfile.HeroAffinityXP(0)==0&&pathProfile.HeroAffinityRank(0)==0&&pathProfile.heroAffinity.Length==HeroRules.Count,"legacy class path defaults to zero");
        Check(ClassAffinity.Earned(11.9f,10,0)==0&&ClassAffinity.Earned(float.NaN,10,0)==0&&ClassAffinity.Earned(float.PositiveInfinity,10,1)==0&&ClassAffinity.Earned(1000,0,0)==0,"no idle, premature or invalid class XP");
        Check(ClassAffinity.Earned(30,10,1)==30&&ClassAffinity.Earned(float.MaxValue,int.MaxValue,int.MaxValue)==ClassAffinity.PerRunCap,"kill and boss XP bounded, finite time safe");
        var pathRun=new RunRewards();pathRun.Begin();for(int i=0;i<30;i++)pathRun.Kill(false,1);
        Check(pathRun.Bank(pathProfile,15,0,true,0)&&pathRun.ClassXpEarned==61&&pathRun.ClassCreditsEarned==18&&pathProfile.HeroAffinityXP(0)==61&&pathProfile.HeroAffinityXP(1)==0,"first class milestone and one-time bonus");
        int pathCredits=pathProfile.credits,pathXp=pathProfile.experience;
        Check(!pathRun.Bank(pathProfile,15,0,true,0)&&pathProfile.credits==pathCredits&&pathProfile.experience==pathXp&&pathProfile.HeroAffinityXP(0)==61,"class path cannot double-bank");
        Check(pathProfile.BuyHeroMastery(0)&&pathProfile.HeroAffinityXP(0)==61&&pathProfile.experience==pathXp,"spending PD preserves progression");
        pathRun.Begin();pathRun.Kill(true,1);Check(pathRun.Bank(pathProfile,15,0,true,2)&&pathRun.ClassXpEarned==0&&pathProfile.HeroAffinityXP(2)==0,"locked hero cannot earn affinity");
        int totalPathBonus=18;for(int e=0;e<10;e++){pathRun.Begin();for(int i=0;i<100;i++)pathRun.Kill(false,1);Check(pathRun.Bank(pathProfile,90,0,false,0),"class path bank");totalPathBonus+=pathRun.ClassCreditsEarned;}
        Check(pathProfile.HeroAffinityRank(0)==3&&pathProfile.HeroAffinityXP(0)==ClassAffinity.MaxXP&&totalPathBonus==114,"class affinity cap and all three rewards exactly once");
        var pathPower=new ClassPower();for(int rank=0;rank<=3;rank++){pathPower.Reset(0,rank);pathPower.Gem();Check(pathPower.Charge==2,"gem charge unchanged");for(int k=0;k<6;k++)pathPower.Kill(false);Check(pathPower.Charge==38+(rank==0?0:rank==1?2:rank==2?3:6),"rank-specific ULT cadence");pathPower.Reset(0,rank);pathPower.Kill(true);Check(pathPower.Charge==30+rank,"bounded boss charge");}
        pathPower.Reset(0);pathPower.Kill(false);Check(pathPower.Charge==6,"rank resets per run");
        pathProfile.heroAffinity=new[]{61,-5,900};pathProfile.RepairHeroes();Check(pathProfile.heroAffinity.Length==HeroRules.Count&&pathProfile.HeroAffinityXP(0)==61&&pathProfile.HeroAffinityXP(1)==0&&pathProfile.HeroAffinityXP(2)==0,"repair corrupt lengths/ranges and locked hero progress");
        Check(HeroRules.FormAllowed(FocusMode.StormOrb,1,2)&&!HeroRules.FormAllowed(FocusMode.StormOrb,1,0),"class starter bypass only own form gate");
        var oldHeroRecord=new ArenaRunRecord{seconds=30,score=100};heroes.AddRecord(oldHeroRecord);
        heroes.AddRecord(new ArenaRunRecord{seconds=40,score=900,hero=2});
        Check(heroes.Records(0,0).Length==1&&heroes.Records(0,0)[0].score==100&&heroes.Records(0,0,0,2)[0].score==900,"class ranking isolation");
        Check(HeroRules.SoulPulse(5,5)&&!HeroRules.SoulPulse(5,4)&&HeroRules.GemCount(6)==2&&HeroRules.GemCount(0)==1,"necromancer and alchemist unique mechanics");
        float rx=38,ry=-8,rz=8;
        Check(MobileAssistRules.Recover(ref rx,ref ry,ref rz)&&ry==.15f&&rx*rx+rz*rz<MobileAssistRules.SafeRadius*MobileAssistRules.SafeRadius,"recover after falling outside arena");
        rx=0;ry=5;rz=35;Check(MobileAssistRules.Recover(ref rx,ref ry,ref rz)&&ry==5&&rz<=MobileAssistRules.SafeRadius,"airborne recovery preserves jump height");
        rx=float.NaN;ry=float.NaN;rz=float.PositiveInfinity;Check(MobileAssistRules.Recover(ref rx,ref ry,ref rz)&&rx==0&&rz==0&&ry==.15f,"nonfinite recovery");
        var badHero=new EmberProfile{heroMask=-1,selectedHero=6};badHero.Repair();Check(badHero.selectedHero==0&&!badHero.HeroUnlocked(6),"bad class save repairs free defaults");
        var heroVitality=new RunVitality();heroVitality.Reset(145+HeroRules.Hp(4));Check(heroVitality.Capacity==180,"Reaper heart bonus stacks within explicit bound");
        var wallet=new EmberProfile{shopVersion=1,experience=615,credits=20,shopRanks=new[]{2,1,1}};
        wallet.Repair();int levelBefore=wallet.Level;
        Check(wallet.credits==60&&wallet.StartingHp==130&&wallet.StartingWard,"convert unspent seals only");
        Check(!wallet.SelectSigil(2)&&wallet.SelectSigil(1)&&wallet.credits==0&&wallet.activeSigil==1,"affordability and exact spend");
        wallet.Repair();
        Check(wallet.credits==0&&wallet.Level==levelBefore&&wallet.experience==615,"no minting after spending");
        Check(wallet.SelectSigil(1)&&wallet.activeSigil==0&&wallet.SelectSigil(1)&&!wallet.SelectSigil(-1),"free re-equip");
        var pouch=new RunRewards();pouch.Begin();pouch.Gem(true);pouch.Gem();
        Check(pouch.Bank(wallet,10,1)&&pouch.Earned==11&&wallet.credits==11&&wallet.experience==626,"XP for risky pickups and survival");
        Check(!pouch.Bank(wallet,10,1)&&wallet.credits==11,"once per death");
        var saturated=new EmberProfile{shopVersion=1,credits=int.MaxValue};saturated.Repair();
        Check(saturated.credits==int.MaxValue,"migration cannot overflow");
        var rerolls=new RelicRules();var src=new ArenaRandom(162);
        rerolls.StartRun(1);rerolls.Offer(src);
        var originalDraft=new[]{rerolls.OfferedAt(0),rerolls.OfferedAt(1),rerolls.OfferedAt(2)};
        Check(rerolls.Reroll(src)&&rerolls.Rerolls==1&&Array.TrueForAll(originalDraft,k=>!rerolls.IsOffered(k)),"new cards on redraw");
        Check(rerolls.Reroll(src)&&!rerolls.Reroll(src)&&rerolls.Choose(rerolls.OfferedAt(0)),"two rerolls, one selection");
        rerolls.StartRun(2);rerolls.Offer();Check(rerolls.Choose(PerkKind.Echo),"echo unlock");
        rerolls.Prime();Check(rerolls.ExtraKnives()==4&&rerolls.ExtraKnives()==0&&rerolls.ExtraKnives()==6,"echo and primed fan");
        rerolls.Prime();for(int i=0;i<40;i++)rerolls.Tick(.05f);
        Check(rerolls.ExtraKnives()==0,"no stale prime");
        rerolls.Offer();Check(rerolls.Choose(PerkKind.Bloodchain)&&rerolls.ChainHealing(3)==6&&rerolls.ChainHealing(4)==0,"kill rhythm");
        rerolls.StartRun(0);Check(rerolls.Rerolls==1&&rerolls.Primed==0&&rerolls.Picks==0&&rerolls.ChainHealing(3)==0,"restart clears offers");
        // A passive combo does not replace the power/hero form unlock, nor persist across runs.
        var evo=new RelicRules();evo.StartRun(0);
        Check(evo.EvolutionMask==0&&EvolutionRules.Count(FocusMode.EmberStar,false)==4&&EvolutionRules.OrbRadius(false)==2.4f,"base forms unchanged");
        evo.Offer();Check(evo.Choose(PerkKind.Focus)&&evo.EvolutionMask==0,"single perk cannot ascend");
        evo.Offer();Check(evo.Choose(PerkKind.Quickfire)&&!evo.Evolved(FocusMode.Daggers),"daggers need second focus rank");
        evo.Offer();Check((evo.EvolutionUnlocks(PerkKind.Focus)&1)!=0&&evo.Choose(PerkKind.Focus)&&evo.Evolved(FocusMode.Daggers),"dagger rank threshold and preview");
        Check(EvolutionRules.Strength(FocusMode.Daggers,true)==1.2f&&!evo.Evolved(FocusMode.Lance),"dagger bonus isolated");
        evo.Offer();Check(evo.Choose(PerkKind.Salt)&&evo.Evolved(FocusMode.Lance)&&EvolutionRules.Count(FocusMode.Lance,true)==2&&EvolutionRules.Strength(FocusMode.Lance,true)<FocusRules.Strength(FocusMode.Lance),"twin lance bounded damage each");
        evo.Offer();Check(evo.Choose(PerkKind.Bloodchain)&&!evo.Evolved(FocusMode.Scythe),"bloodchain alone");
        evo.Offer();Check(evo.Choose(PerkKind.Strider)&&evo.Evolved(FocusMode.Scythe)&&EvolutionRules.Count(FocusMode.Scythe,true)==9&&EvolutionRules.FanAngle(FocusMode.Scythe,true)==32,"expanded reaper fan");
        evo.Offer();Check(evo.Choose(PerkKind.Echo)&&evo.Evolved(FocusMode.EmberStar)&&EvolutionRules.Count(FocusMode.EmberStar,true)==6,"six-ray star");
        Check(!HeroRules.FormAllowed(FocusMode.EmberStar,1,0),"evolution never bypasses level gate");
        evo.Offer();Check(evo.Choose(PerkKind.Counterpulse)&&!evo.Evolved(FocusMode.StormOrb),"orb counterpulse alone");
        evo.Offer();Check(evo.Choose(PerkKind.Resonance)&&!evo.Evolved(FocusMode.StormOrb),"orb resonance threshold");
        evo.Offer();Check(evo.Choose(PerkKind.Resonance)&&evo.EvolutionMask==31&&EvolutionRules.OrbRadius(true)==3.2f&&EvolutionRules.OrbSplash(true)>.46f,"five real evolutions and wider orb");
        Check(!evo.Evolved((FocusMode)99)&&evo.EvolutionUnlocks((PerkKind)(-1))==0,"invalid selectors safe");
        evo.StartRun(0);Check(evo.EvolutionMask==0&&!evo.Evolved(FocusMode.Daggers),"reset clears evolutions");
        var pact=new RelicRules();pact.StartRun(0);
        Check(!pact.PactsAvailable&&!pact.ChoosePact(PactKind.Blood)&&pact.Pact==PactKind.None&&pact.MagicScale==1,"no free pact before offer");
        pact.Offer();Check(!pact.PactsAvailable&&pact.Choose(PerkKind.Focus),"first regular gift");
        pact.Offer();Check(!pact.ChoosePact(PactKind.Blood)&&pact.Choose(PerkKind.Resonance),"second regular gift");
        pact.Offer(new ArenaRandom(81));Check(pact.PactsAvailable&&pact.OfferedCount==3&&!pact.ChoosePact((PactKind)99)&&!pact.ChoosePact(PactKind.None),"pacts offered separately and validated");
        Check(pact.ChoosePact(PactKind.Blood)&&pact.Picks==3&&pact.MagicScale==1.3f&&pact.IncomingDamage(34)==43&&!pact.ChoicePending&&!pact.Choose(pact.OfferedAt(0)),"blood reward, cost and consumes offer");
        Check(pact.IncomingDamage(0)==0&&pact.IncomingDamage(int.MaxValue)==int.MaxValue,"incoming bounds");
        pact.Offer();Check(!pact.PactsAvailable&&!pact.ChoosePact(PactKind.Shadow)&&pact.Choose(PerkKind.Echo),"one pact per attempt, gifts continue");
        foreach(var kind in new[]{PactKind.Whisper,PactKind.Shadow}){
            pact.StartRun(0);Check(pact.Pact==PactKind.None&&pact.MagicScale==1&&pact.IncomingDamage(34)==34,"reset pact");
            pact.Offer();Check(pact.Choose(PerkKind.Focus),"first pact progression");
            pact.Offer();Check(pact.Choose(PerkKind.Resonance),"second pact progression");
            pact.Offer();Check(pact.ChoosePact(kind),"choose remaining distinct pact");
            if(kind==PactKind.Whisper)Check(Math.Abs(pact.FireRate-1.3f)<.001f&&Math.Abs(pact.MagnetRadius-7.8f)<.001f&&pact.MagnetScale==.65f&&pact.MagicScale==1,"whisper benefit and magnet penalty");
            else Check(Math.Abs(pact.SpeedMultiplier-1.25f)<.001f&&pact.MagicScale==.8f&&pact.IncomingDamage(34)==34,"shadow speed and spell penalty");
        }
        pact.StartRun(0);Check(pact.MagnetRadius==10&&pact.SpeedMultiplier==1&&pact.FireRate==1&&pact.Picks==0,"all costs reset");
        var ultimate=new ClassPower();
        ultimate.Reset(0);ultimate.Kill(true);ultimate.Gem();Check(ultimate.Available&&!ultimate.Ready&&ultimate.Charge==32&&!ultimate.Spend(),"wanderer charges a defensive sanity skill");
        ultimate.Reset(-5);ultimate.Kill(true);Check(ultimate.Hero==0&&ultimate.Charge==0,"invalid class power");
        var names=new System.Collections.Generic.HashSet<string>();
        for(int hero=0;hero<HeroRules.Count;hero++){
            ultimate.Reset(hero);Check(names.Add(ClassPower.Name(hero))&&ClassPower.Name(hero).Length>0&&ultimate.Hero==hero&&!ultimate.Ready&&!ultimate.Spend(),"distinct class power and empty meter");
            ultimate.Gem();Check(ultimate.Charge==2,"one charge per physical gem");
            for(int i=0;i<11;i++)ultimate.Kill(false);
            ultimate.Kill(true);Check(ultimate.Charge==98&&!ultimate.Spend(),"not ready at 98");
            ultimate.Gem();ultimate.Kill(true);Check(ultimate.Ready&&ultimate.Charge==100,"cap and full charge");
            Check(ultimate.Spend()&&!ultimate.Ready&&!ultimate.Spend()&&ultimate.Charge==0,"one activation consumes all charge");
            ultimate.Kill(true);ultimate.Reset(hero);Check(ultimate.Charge==0,"nothing carried between runs");
        }
        Check(names.Count==7&&ClassPower.Name(99)=="","seven distinct powers and safe invalid display");
        var labels=new System.Collections.Generic.HashSet<string>();for(int hero=0;hero<HeroRules.Count;hero++){ultimate.Reset(hero);ultimate.RecordFeedback(10,12);Check(ultimate.FeedbackActive(10)&&!ultimate.FeedbackActive(12.3f)&&labels.Add(ultimate.CueText())&&ClassPower.VisualMarks(hero)>0&&ClassPower.VisualMarks(hero)<=8&&ClassPower.VisualRadius(hero)<=3.2f,"distinct bounded class cue");ultimate.Reset(hero);Check(!ultimate.FeedbackActive(0),"no stale cue after restart");}
        var wandererMind=new SanityClock();for(int i=0;i<4;i++)wandererMind.Hit(100);float beforeMind=wandererMind.Value;wandererMind.Shelter();wandererMind.Shelter();Check(wandererMind.Value==Math.Min(100,beforeMind+36),"wanderer restores real sanity");
        var eliteA=new EliteDeck(1234);var eliteB=new EliteDeck(1234);
        Check(EliteRules.Cap(44.99f)==0&&EliteRules.Cap(45)==1&&EliteRules.Cap(119.99f)==1&&EliteRules.Cap(120)==2,"paced elite cap");
        Check(eliteA.Pick(EnemyKind.SkullI,44,0,2)==EliteAffix.None&&eliteA.Pick(EnemyKind.SkullI,60,1,2)==EliteAffix.None,"no early or excess elite");
        foreach(EnemyKind kind in Enum.GetValues(typeof(EnemyKind)))if(!EliteRules.Eligible(kind))Check(eliteA.Pick(kind,200,0,2)==EliteAffix.None,"boss, summons and unsuitable types never mutate");
        int misses=0,mutations=0,eliteSeen=0;var priorElite=EliteAffix.None;
        for(int i=0;i<120;i++){
            var a=eliteA.Pick(EnemyKind.SkullI,60,0,0);var b=eliteB.Pick(EnemyKind.SkullI,60,0,0);
            Check(a==b,"elite RNG isolated from denied attempts");
            if(a==EliteAffix.None){misses++;Check(misses<=5,"pity after five misses");}
            else {Check(a!=priorElite,"mutation cannot directly repeat");priorElite=a;eliteSeen|=1<<(int)a;mutations++;misses=0;}
        }
        Check(eliteSeen==14&&mutations>0&&mutations<120,"all mutations but not every enemy");
        Check(EliteRules.Health(EliteAffix.Carapace)==1.65f&&EliteRules.Tempo(EliteAffix.Carapace)<1&&EliteRules.Health(EliteAffix.Frenzy)==1.2f&&EliteRules.Tempo(EliteAffix.Frenzy)==1.18f,"distinct health and tempo");
        Check(EliteRules.ContactDamage(34,EliteAffix.Blood)==43&&EliteRules.ContactDamage(int.MaxValue,EliteAffix.Blood)==int.MaxValue&&EliteRules.ContactDamage(0,EliteAffix.Blood)==0,"blood damage bounded");
        Check(EliteRules.ExtraDrops(EliteAffix.None)==0&&EliteRules.ExtraDrops(EliteAffix.Blood)==2&&EliteRules.Warning(EliteAffix.Frenzy)>EliteRules.Warning(EliteAffix.None),"elite reward and readable warning");
        Check(EliteRules.Valid(EnemyKind.VeilBoss,EliteAffix.Blood)==EliteAffix.None&&EliteRules.Valid(EnemyKind.SkullI,(EliteAffix)99)==EliteAffix.None,"invalid mutation safely downgraded");
        var toll=new BellRitual();toll.Reset();
        Check(!toll.Advance(11.9f)&&toll.Advance(12)&&!toll.Touch(2,12),"wait until first toll and prevent skipping the eye");
        Check(BellRitual.Crossed(-5,1,10,0)&&BellRitual.Crossed(0,0,0,0)&&!BellRitual.Crossed(-5,2,10,0)&&!BellRitual.Crossed(2,0,1,0),"swept floor contact and near misses");
        Check(toll.Touch(0,13)&&!toll.Touch(0,13)&&toll.Advance(13)&&toll.Remaining==10,"repeat or pause preserves fork");
        Check(!toll.Touch(1,23)&&toll.Advance(23)&&toll.State==TollState.Faded&&!toll.Advance(25)&&toll.Count==0,"missed fork has no reward");
        Check(!toll.Advance(63)&&toll.Advance(64)&&toll.Touch(0,65)&&toll.Touch(1,66)&&!toll.Touch(2,66)&&!toll.Volley(67)&&toll.Count==1,"shelter excludes attack");
        Check(!toll.Advance(70)&&toll.Advance(116)&&toll.Touch(0,116)&&toll.Touch(2,117)&&!toll.Volley(117)&&toll.Shots==12,"swarm windup");
        for(int i=0;i<6;i++)Check(toll.Volley(118+i)&&!toll.Volley(118+i),"paired shots have a cooldown");
        Check(toll.Shots==0&&!toll.Volley(124)&&toll.Lore==30&&toll.Count==2,"finite swarm and lore");
        var archive=new EmberProfile();archive.Remember(6);Check(!archive.KnowsVerse(4),"single path remains incomplete");
        archive.Remember(10);Check(archive.KnowsVerse(4)&&archive.KnowsVerse(0)&&!archive.KnowsVerse(-1),"permanent chronicle across runs");
        toll.Reset();Check(!toll.Active&&toll.Shots==0&&toll.Count==0&&toll.Lore==0,"restart clears reward");
        for(int i=0;i<3;i++){float mark=12+52*i;toll.Advance(mark);toll.Touch(0,mark);toll.Touch(2,mark+1);toll.Advance(mark+9);}
        Check(toll.Shots==0&&(toll.Lore&16)!=0,"unspent charges expire and three identical paths open epilogue");
        string transferJson="{\"story\":\"Krąg głębi\",\"xp\":18342}";
        string transferCode=EchoTransfer.Pack(transferJson);
        Check(EchoTransfer.TryUnpack(" "+transferCode+"\n",out string portable)&&portable==transferJson,"profile Unicode round trip");
        Check(!EchoTransfer.TryUnpack(transferCode.Substring(0,transferCode.Length-4),out _)&&
            !EchoTransfer.TryUnpack(transferCode.Replace("EMBER1.","EMBER2."),out _)&&
            !EchoTransfer.TryUnpack(transferCode.Substring(0,32)+"###",out _),"damaged, wrong-version and non-base64 profiles refused");
        Check(EchoTransfer.Pack(new string('x',EchoTransfer.Limit+1))==null&&!EchoTransfer.TryUnpack(new string('z',3*EchoTransfer.Limit),out _),"bounded profile memory");
        var snapshot=new EchoArchive{format=1,profile=new EmberProfile{experience=3200,selectedHero=1,credits=110}};
        snapshot.profile.Repair();
        Check(snapshot.Valid(),"valid portable profile");
        snapshot.profile.heroMastery=null;Check(snapshot.Valid(),"legacy export without mastery still accepted");snapshot.profile.RepairHeroes();snapshot.profile.heroMastery[1]=4;Check(!snapshot.Valid(),"invalid portable mastery rejected");snapshot.profile.heroMastery[1]=0;

        snapshot.profile.heroAffinity=null;Check(snapshot.Valid(),"legacy transfer without class affinity remains valid");snapshot.profile.RepairHeroes();snapshot.profile.heroAffinity[1]=ClassAffinity.MaxXP+1;Check(!snapshot.Valid(),"corrupt class XP rejected");snapshot.profile.heroAffinity[1]=1;Check(snapshot.Valid(),"bounded class XP transfer accepted");
        snapshot.best=float.PositiveInfinity;Check(!snapshot.Valid(),"bad record rejected");
        snapshot.best=80;snapshot.profile.ranks[0]=-1;Check(!snapshot.Valid(),"corrupt skill rejected");
        snapshot.profile.ranks[0]=0;snapshot.profile.topRuns=new[]{new ArenaRunRecord{seconds=5,hero=HeroRules.Count}};
        Check(!snapshot.Valid(),"invalid hero on ranked record");
        Check(ArenaDressingRules.BannerCount==12&&ArenaDressingRules.ChainCount==8&&ArenaDressingRules.DebrisCount==36,"cathedral dressing counts are fixed");
        for(int i=0;i<ArenaDressingRules.DebrisCount;i++){
            float radius=ArenaDressingRules.DebrisRadius(i),height=ArenaDressingRules.DebrisHeight(i);
            Check(ArenaDressingRules.FloorDetailSafe(radius,height)&&radius>=ArenaDressingRules.DebrisMinRadius&&radius<=ArenaDressingRules.DebrisMaxRadius,"floor fragments stay low and inside the arena");
            Check(ArenaDressingRules.DebrisAngle(i)>=0,"floor detail angles are deterministic");
        }
        Check(!ArenaDressingRules.FloorDetailSafe(24f,.08f)&&!ArenaDressingRules.FloorDetailSafe(21f,.31f)&&!ArenaDressingRules.FloorDetailSafe(float.NaN,.08f),"floor detail rejects unsafe or invalid placement");
        const string manifest="<manifest xmlns:android='http://schemas.android.com/apk/res/android' package='com.xelnarek.emberabyss'><uses-permission android:name='android.permission.INTERNET'/><uses-permission android:name='android.permission.VIBRATE'/><application><activity android:name='com.unity3d.player.UnityPlayerActivity' android:exported='true'/></application></manifest>";
        var cleaned=EmberArena.Editor.OfflineAndroidManifest.Enforce(manifest,false);
        var policy=EmberArena.Editor.OfflineAndroidManifest.Enforce(manifest,true);
        var mx=System.Xml.Linq.XDocument.Parse(policy);System.Xml.Linq.XNamespace an="http://schemas.android.com/apk/res/android",tools="http://schemas.android.com/tools";
        Check(!cleaned.Contains("android.permission.INTERNET")&&cleaned.Contains("android.permission.VIBRATE"),"offline manifest removes only internet permission");
        Check(System.Linq.Enumerable.Count(mx.Root.Elements("uses-permission"),x=>(string)x.Attribute(an+"name")=="android.permission.INTERNET"&&(string)x.Attribute(tools+"node")=="remove")==1&&mx.Root.Element("application").Element("activity")!=null,"launcher explicitly excludes lower-priority internet while preserving entry point");
        Check(EmberArena.Editor.OfflineAndroidManifest.Enforce(policy,true)==policy,"offline launcher enforcement is idempotent");
        Check(ImpactDebrisRules.HoldSeconds(true,false)>.04f&&ImpactDebrisRules.HoldSeconds(false,true)==0f,"impact hold is visual and disabled in reduced motion");
        Check(ImpactDebrisRules.Count(true,false,192)==19&&ImpactDebrisRules.Count(true,true,192)==12&&ImpactDebrisRules.Count(false,true,43)==3&&ImpactDebrisRules.Count(true,false,40)==0,"debris caps and spark reserve");
        Check(ImpactDebrisRules.Rebound(-10f)>0&&ImpactDebrisRules.Rebound(-10f)<=2.4f&&ImpactDebrisRules.Rebound(-.3f)==0f,"debris rebounds and settles");
        Check(ImpactDebrisRules.MaterialFamily(EnemyKind.SkullI)==0&&ImpactDebrisRules.MaterialFamily(EnemyKind.AbyssKnight)==1&&ImpactDebrisRules.MaterialFamily(EnemyKind.Wraith)==2,"debris families");
        Console.WriteLine("Echo transfer integrity, bounds and record validation PASS");
        Console.WriteLine("Bell timings, choices, charges and chronicle PASS");
        Console.WriteLine("Arena, events, relic, RNG, boss queue, controls, shop, stages, vitality, encounters, focus, evolutions, pacts, ultimates, elites, sanity, watchers, run diagnostics, living architecture and cathedral dressing PASS");
    }
}
