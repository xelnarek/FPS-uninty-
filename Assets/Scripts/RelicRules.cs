using System;
namespace EmberArena
{
    public enum RelicKind { Veil, Haste, Gravity }
    public enum PactKind { None, Blood, Whisper, Shadow }
    public static class PactRules
    {
        public static string Name(PactKind kind)=>kind==PactKind.Blood?"PAKT KRWI":kind==PactKind.Whisper?"PAKT SZEPTU":kind==PactKind.Shadow?"PAKT CIENIA":"BRAK PAKTU";
        public static string ShortName(PactKind kind)=>kind==PactKind.Blood?"KREW":kind==PactKind.Whisper?"SZEPT":kind==PactKind.Shadow?"CIEŃ":"";
        public static string Terms(PactKind kind)=>kind==PactKind.Blood?"+30% mocy magii\n+25% otrzymywanych obrażeń":kind==PactKind.Whisper?"+30% tempa ataku\n−35% zasięgu magnesu":kind==PactKind.Shadow?"+25% szybkości\n−20% mocy magii":"";
    }
    public enum PerkKind { Strider, Resonance, Focus, Quickfire, Capacitor, Ward, Bloodchain, Echo, Counterpulse, Breakwater, Salt, Harvest, Chorus, Anchor, Prism, AbyssRhythm, QuietBell }
    // Each class can invest in one existing gift to strengthen its starting form.
    // This is run-local and does not add fields or change saved perk identifiers.
    public static class ClassMastery
    {
        public static PerkKind Gift(int hero)=>hero==1?PerkKind.Strider:hero==2?PerkKind.Prism:hero==3?PerkKind.Salt:hero==4?PerkKind.Bloodchain:hero==5?PerkKind.Chorus:hero==6?PerkKind.Harvest:(PerkKind)(-1);
        public static float DamageBonus(int hero,FocusMode form,int rank)=>hero>0&&hero<HeroRules.Count&&form==HeroRules.StartForm(hero)?.06f*Math.Max(0,Math.Min(3,rank)):0;
        public static float PermanentBonus(int hero,FocusMode form,int rank)=>hero>=0&&hero<HeroRules.Count&&form==HeroRules.StartForm(hero)?.04f*Math.Max(0,Math.Min(3,rank)):0;
    }
    public sealed class BossDebutQueue
    {
        public bool Pending {get;private set;}
        public bool Request(bool bossActive){if(!bossActive)return true;Pending=true;return false;}
        public bool Release(bool bossActive){if(!Pending||bossActive)return false;Pending=false;return true;}
        public void Reset(){Pending=false;}
    }
    // The evolution is a passive recipe, not another weapon unlock or permanent purchase.
    public static class EvolutionRules
    {
        public const int Forms=5;
        public static string Name(FocusMode form)=>form==FocusMode.Lance?"BLIŹNIACZA LANCA":form==FocusMode.Scythe?"SIERP KRWAWEJ FALI":form==FocusMode.EmberStar?"GWIAZDA SZEŚCIU OGNI":form==FocusMode.StormOrb?"OKO OTCHŁANI":form==FocusMode.Daggers?"SZTYLETY ŻARU":"";
        public static string ShortName(FocusMode form)=>form==FocusMode.Lance?"LANCA":form==FocusMode.Scythe?"SIERP":form==FocusMode.EmberStar?"GWIAZDA":form==FocusMode.StormOrb?"OKO":"SZTYLETY";
        public static int Count(FocusMode form,bool evolved)=>!evolved?FocusRules.Count(form):form==FocusMode.Lance?2:form==FocusMode.Scythe?9:form==FocusMode.EmberStar?6:1;
        public static float Strength(FocusMode form,bool evolved)=>!evolved?FocusRules.Strength(form):form==FocusMode.Daggers?1.2f:form==FocusMode.Lance?FocusRules.Strength(form)*.77f:form==FocusMode.Scythe?FocusRules.Strength(form)*.95f:form==FocusMode.EmberStar?FocusRules.Strength(form)*.93f:FocusRules.Strength(form);
        public static float FanAngle(FocusMode form,bool evolved)=>evolved&&form==FocusMode.Lance?4f:evolved&&form==FocusMode.Scythe?32f:24f;
        public static float OrbRadius(bool evolved)=>evolved?3.2f:2.4f;
        public static float OrbSplash(bool evolved)=>evolved?.52f:.46f;
    }
    public sealed class RelicRules
    {
        public const int Count=(int)PerkKind.QuietBell+1;
        readonly int[] ranks=new int[Count];
        readonly PerkKind[] eligible=new PerkKind[Count];
        int casts;
        public int Rerolls {get; private set;}
        public float Primed {get; private set;}
        public void StartRun(int sigil){
            Reset();Rerolls=sigil==1?2:1;
        }
        public static PerkKind AwakeningGift(int hero)=>hero==0?PerkKind.Focus:ClassMastery.Gift(hero);
        public bool Awakened(int hero)=>Rank(AwakeningGift(hero))>0;
        public static string Awakening(int hero){
            switch(hero){
                case 0:return "Latarnia gasi pociski w promieniu 10 m";
                case 1:return "Krok uzbraja 4 dodatkowe ostrza";
                case 2:return "Kule Korony śledzą cele";
                case 3:return "Pieczęć wypuszcza 5 zamiast 3 lanc";
                case 4:return "Żniwa odnawiają również unik";
                case 5:return "Chór przywraca tarczę";
                case 6:return "Transmutacja daje też 10 s pędu";
                default:return "";
            }
        }

        // Earn one extra redraw per run. Use the same rule for progress and UI.
        bool modeReward;
        public static int Target(int mode)=>mode==RunOptions.Rush?1:mode==RunOptions.Daily?3:mode==RunOptions.Expedition?2:mode==RunOptions.Campaign?8:25;
        public static string Objective(int mode)=>mode==RunOptions.Rush?"Pokonaj bossa":mode==RunOptions.Daily?"3 idealne uniki":mode==RunOptions.Expedition?"Wejdź do aktu II":mode==RunOptions.Campaign?"Zbierz 8 klejnotów":"Pokonaj 25 wrogów";
        public bool EarnRedraw(int mode,int kills,int bosses,int dodges,int act,int gems){
            if(modeReward)return false;
            int progress=mode==RunOptions.Rush?bosses:mode==RunOptions.Daily?dodges:mode==RunOptions.Expedition?act:mode==RunOptions.Campaign?gems:kills;
            if(progress<Target(mode))return false;
            modeReward=true;Rerolls++;return true;
        }
        public bool RedrawEarned=>modeReward;
        public void Prime(){Primed=1.65f;}
        // One proc per whole volley, independent of pellet count and frame rate.
        public int ExtraKnives(){
            int bonus=Primed>0?4:0;Primed=0;
            if(Rank(PerkKind.Echo)>0&&++casts%3==0)bonus+=6+(HasSynergy(1)?3:0);
            return bonus;
        }
        public int ChainHealing(int combo)=>combo>0&&combo%3==0?6*Rank(PerkKind.Bloodchain)+3*Rank(PerkKind.Harvest)+(HasSynergy(0)?3:0):0;
        public bool CanReroll{
            get{
                if(!ChoicePending||Rerolls<=0)return false;
                for(int i=0;i<Count;i++)if(CanChoose((PerkKind)i)&&!IsOffered((PerkKind)i))return true;
                return false;
            }
        }
        public bool Reroll(ArenaRandom rng){
            if(rng==null||!CanReroll)return false;
            int n=0;
            for(int i=0;i<Count;i++)if(CanChoose((PerkKind)i)&&!IsOffered((PerkKind)i))eligible[n++]=(PerkKind)i;
            int changes=Math.Min(n,offeredCount);
            for(int i=0;i<changes;i++){
                int k=rng.Range(i,n);offered[i]=eligible[k];eligible[k]=eligible[i];
            }
            Rerolls--;return true;
        }
        readonly float[] remaining=new float[3];
        readonly PerkKind[] offered=new PerkKind[Count];
        float wardGrace;
        int lastWave=1,offeredCount,eligibleCount;
        public int OfferedCount=>offeredCount;
        public PerkKind OfferedAt(int index)=>index>=0&&index<offeredCount?offered[index]:(PerkKind)(-1);
        public bool IsOffered(PerkKind kind)
        {
            if(!ChoicePending)return false;
            for(int i=0;i<offeredCount;i++)if(offered[i]==kind)return true;
            return false;
        }
        // A hypothetical pick is used only by the offer UI; no state mutation.
        int WithPick(PerkKind kind,PerkKind pick)=>Rank(kind)+(kind==pick?1:0);
        static readonly PerkKind[] RecipeA={PerkKind.Focus,PerkKind.Focus,PerkKind.Strider,PerkKind.Echo,PerkKind.Resonance};
        static readonly PerkKind[] RecipeB={PerkKind.Quickfire,PerkKind.Salt,PerkKind.Bloodchain,PerkKind.Quickfire,PerkKind.Counterpulse};
        static readonly int[] NeededA={2,1,1,1,2};
        int Missing(FocusMode form,PerkKind pick){
            int i=(int)form;
            if((uint)i>=RecipeA.Length)return int.MaxValue;
            return Math.Max(0,NeededA[i]-WithPick(RecipeA[i],pick))+Math.Max(0,1-WithPick(RecipeB[i],pick));
        }
        bool Recipe(FocusMode form,PerkKind pick)=>Missing(form,pick)==0;
        public bool Ingredient(FocusMode form,PerkKind k)=>Missing(form,k)<Missing(form,(PerkKind)(-1));
        public bool Evolved(FocusMode form)=>Recipe(form,(PerkKind)(-1));
        public int EvolutionMask{get{int mask=0;for(int i=0;i<EvolutionRules.Forms;i++)if(Evolved((FocusMode)i))mask|=1<<i;return mask;}}
        public int EvolutionUnlocks(PerkKind pick){if(!CanChoose(pick)||!IsOffered(pick))return 0;int mask=0;for(int i=0;i<EvolutionRules.Forms;i++)if(!Evolved((FocusMode)i)&&Recipe((FocusMode)i,pick))mask|=1<<i;return mask;}
        // Each independent two-gift build works in either acquisition order.
        static readonly PerkKind[] SynergyA={PerkKind.Harvest,PerkKind.Chorus,PerkKind.Anchor,PerkKind.Prism,PerkKind.Quickfire,PerkKind.Strider,PerkKind.Capacitor,PerkKind.Salt,PerkKind.Harvest,PerkKind.AbyssRhythm};
        static readonly PerkKind[] SynergyB={PerkKind.Bloodchain,PerkKind.Echo,PerkKind.Resonance,PerkKind.Focus,PerkKind.Focus,PerkKind.Breakwater,PerkKind.Counterpulse,PerkKind.Anchor,PerkKind.Counterpulse,PerkKind.QuietBell};
        static readonly string[] SynergyNames={"KRWAWY POMRUK","CHÓR OTCHŁANI","GRAWITACYJNY WĘZEŁ","PRYZMAT ŻARU","SERCE OGNIA","PĘD PRZYPŁYWU","PRZECIĄŻENIE","MROŹNA KOTWICA","KRWAWA KONTRA","ZGRANIE ECHA"};
        public const int SynergyCount=10;public float ChillDuration=>HasSynergy(7)?1.65f:.85f;public int PerfectEvadeHeal=>HasSynergy(8)?6:0;
        // Rhythm changes the real recovery clock, not the HUD or charge supply.
        public int BellSanityCost=>Rank(PerkKind.QuietBell)>0?CombatBellRules.QuietSanityCost:CombatBellRules.SanityCost;
        public float TickAlternate(float remaining,float dt){
            if(float.IsNaN(dt)||float.IsInfinity(dt)||dt<=0)return remaining;
            return Math.Max(0,remaining-dt*(Rank(PerkKind.AbyssRhythm)>0?1.25f:1f));
        }
        // Apply only after Bell.TryCast spent its entire independent charge.
        // No projectile charge, damage bonus or extra bell credit is granted.
        public float AfterBell(float remaining,bool successful)=>successful&&HasSynergy(9)?0:remaining;
        bool RecipeSynergy(int i,PerkKind pick)=>i>=0&&i<SynergyCount&&WithPick(SynergyA[i],pick)>0&&WithPick(SynergyB[i],pick)>0;
        public bool HasSynergy(int i)=>RecipeSynergy(i,(PerkKind)(-1));
        public int SynergyMask{get{int mask=0;for(int i=0;i<SynergyCount;i++)if(HasSynergy(i))mask|=1<<i;return mask;}}
        public int SynergyUnlocks(PerkKind pick){if(!CanChoose(pick)||!IsOffered(pick))return 0;int mask=0;for(int i=0;i<SynergyCount;i++)if(!HasSynergy(i)&&RecipeSynergy(i,pick))mask|=1<<i;return mask;}
        public static string SynergyName(int i)=>i>=0&&i<SynergyCount?SynergyNames[i]:"";
        public PactKind Pact {get;private set;}
        public bool PactsAvailable=>ChoicePending&&Picks>=2&&Pact==PactKind.None;
        public bool ChoosePact(PactKind kind){if(!PactsAvailable||kind<PactKind.Blood||kind>PactKind.Shadow)return false;Pact=kind;Picks++;ChoicePending=false;return true;}
        public float MagicScale=>(Pact==PactKind.Blood?1.3f:Pact==PactKind.Shadow?.8f:1f)*(1+.08f*Rank(PerkKind.Prism)+(HasSynergy(3)?.12f:0))*(HasSynergy(6)?1.10f:1f);
        public float MagnetScale=>Pact==PactKind.Whisper?.65f:1f;
        public int IncomingDamage(int damage)=>damage<=0?0:Pact==PactKind.Blood?(int)Math.Min(int.MaxValue,Math.Ceiling(damage*1.25)):damage;
        public float FireRate=>(1+.15f*Rank(PerkKind.Quickfire)+.10f*Rank(PerkKind.Chorus))*(Pact==PactKind.Whisper?1.3f:1f)*(HasSynergy(4)?1.12f:1f);
        public bool WardReady=>Rank(PerkKind.Ward)>0;
        public bool Refunds=>Rank(PerkKind.Capacitor)>0;
        public bool CanChoose(PerkKind kind)
        {
            if((uint)kind>=ranks.Length)return false;
            if(kind>=PerkKind.Bloodchain)return Rank(kind)<(kind==PerkKind.Bloodchain?2:1);
            return Rank(kind)<(kind==PerkKind.Ward||kind==PerkKind.Capacitor?1:kind==PerkKind.Quickfire?2:3);
        }
        // Fast survival onboarding: the first earned gift moves forward from
        // wave two, never adds a new reward. Other modes keep their old cadence.
        public int HuntDeaths {get;private set;}
        public void RecordHuntDeath(){if(HuntDeaths<6)HuntDeaths++;}
        public bool FirstHuntOffer(int wave,ArenaRandom random,FocusMode form,int hero)
        {
            if(wave!=1||HuntDeaths<6||lastWave>=2||Picks!=0||ChoicePending||random==null)return false;
            Draft(random,form,hero);
            if(!ChoicePending)return false;
            lastWave=2;
            return true;
        }
        public bool WaveOffer(int wave)=>WaveOffer(wave,null);
        public bool WaveOffer(int wave,ArenaRandom random,FocusMode? form=null,int hero=0)
        {
            if(wave<=lastWave||ChoicePending)return false;
            lastWave=wave;
            if(wave%2!=0)return false;
            if(form.HasValue)Draft(random,form.Value,hero);else Offer(random);
            return ChoicePending;
        }
        public int Picks {get;private set;}
        public bool ChoicePending {get;private set;}
        public int Rank(PerkKind kind)=>(uint)kind<ranks.Length?ranks[(int)kind]:0;
        public float Remaining(RelicKind kind)=>(uint)kind<remaining.Length?remaining[(int)kind]:0f;
        public float SpeedMultiplier=>(1f+.10f*Rank(PerkKind.Strider)+(Remaining(RelicKind.Haste)>0?.25f:0))*(Pact==PactKind.Shadow?1.25f:1f)*(HasSynergy(5)?1.08f:1f);
        public float MagnetRadius=>(10f+2f*Rank(PerkKind.Resonance)+1.5f*Rank(PerkKind.Anchor)+(HasSynergy(2)?2.5f:0)+(Remaining(RelicKind.Gravity)>0?5f:0))*MagnetScale;
        public float MagnetAcceleration=>1f+.16f*Rank(PerkKind.Resonance)+(Remaining(RelicKind.Gravity)>0?.5f:0);
        public float AccuracyMultiplier=>Math.Max(.64f,1f-.12f*Rank(PerkKind.Focus));
        public void Offer()
        {
            offeredCount=0;
            for(int i=0;i<ranks.Length;i++)if(CanChoose((PerkKind)i))offered[offeredCount++%offered.Length]=(PerkKind)i;
            ChoicePending=offeredCount>0;
        }
        // Draft from a single seeded shuffle. No additional RNG calls on other streams.
        // Reserve a recipe ingredient, then a different synergy or class gift.
        void ShapeDraft(FocusMode form,int hero){
            if(!ChoicePending||offeredCount!=3)return;
            int n=eligibleCount;
            if(n<=3)return;
            for(int slot=0;slot<2;slot++){
                int best=slot,score=0;
                for(int i=slot;i<n;i++){
                    var k=eligible[i];
                    int weight=0;
                    if(slot==0&&!Evolved(form)){
                        if(Recipe(form,k))weight=3;
                        else if(Ingredient(form,k))weight=2;
                    }else{
                        for(int j=0;j<SynergyCount;j++)if(!HasSynergy(j)&&RecipeSynergy(j,k)){weight=2;break;}
                        if(k==AwakeningGift(hero)&&!Awakened(hero))weight=3;
                    }
                    if(weight>score){best=i;score=weight;}
                }
                var swap=eligible[slot];eligible[slot]=eligible[best];eligible[best]=swap;
            }
            for(int i=0;i<3;i++)offered[i]=eligible[i];
        }
        public void Draft(ArenaRandom random,FocusMode form,int hero){
            Offer(random);
            if(random!=null)ShapeDraft(form,hero);
        }
        public void Offer(ArenaRandom random)
        {
            if(random==null){Offer();return;}
            int count=0;
            for(int i=0;i<ranks.Length;i++)if(CanChoose((PerkKind)i))eligible[count++]=(PerkKind)i;
            for(int i=count-1;i>0;i--)
            {
                int j=random.Range(0,i+1);var swap=eligible[i];eligible[i]=eligible[j];eligible[j]=swap;
            }
            eligibleCount=count;offeredCount=Math.Min(3,count);
            for(int i=0;i<offeredCount;i++)offered[i]=eligible[i];
            ChoicePending=offeredCount>0;
        }
        public bool Choose(PerkKind kind)
        {
            if(!ChoicePending||!CanChoose(kind)||!IsOffered(kind))return false;
            ranks[(int)kind]++;Picks++;ChoicePending=false;return true;
        }
        public void Activate(RelicKind kind){
            if((uint)kind>=remaining.Length)return;
            remaining[(int)kind]=kind==RelicKind.Veil?14:kind==RelicKind.Haste?10:12;
        }
        public void GrantStartWard(){ranks[(int)PerkKind.Ward]=1;}
        public bool AbsorbContact()
        {
            if(wardGrace>0)return true;
            // Spend the timed relic before the permanent reserve.
            if(Remaining(RelicKind.Veil)>0)remaining[(int)RelicKind.Veil]=0;
            else if(WardReady)ranks[(int)PerkKind.Ward]=0;
            else return false;
            wardGrace=1.1f;return true;
        }
        public void Tick(float dt){
            if(float.IsNaN(dt)||float.IsInfinity(dt)||dt<0)dt=0;
            for(int i=0;i<remaining.Length;i++)remaining[i]=Math.Max(0,remaining[i]-dt);
            wardGrace=Math.Max(0,wardGrace-dt);Primed=Math.Max(0,Primed-dt);
        }
        public void Reset(){HuntDeaths=0;modeReward=false;Array.Clear(ranks,0,ranks.Length);Array.Clear(remaining,0,remaining.Length);Array.Clear(offered,0,offered.Length);Primed=wardGrace=0;casts=Rerolls=0;lastWave=1;offeredCount=Picks=0;ChoicePending=false;Pact=PactKind.None;}
    }
}
