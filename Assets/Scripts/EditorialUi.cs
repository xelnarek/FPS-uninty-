using System;

namespace EmberArena
{
    // Pure, independently tested layout and class-sheet data. All coordinates
    // are logical CanvasScaler units. RectTransform views consume the same cells.
    public static class EditorialUi
    {
        public struct Cell
        {
            public float X,Y,W,H;
            public Cell(float x,float y,float w,float h){X=x;Y=y;W=w;H=h;}
            public bool Inside(float width,float height)=>Math.Abs(X)+W*.5f<=width*.5f&&Math.Abs(Y)+H*.5f<=height*.5f;
            public bool Overlap(Cell b)=>Math.Abs(X-b.X)<(W+b.W)*.5f&&Math.Abs(Y-b.Y)<(H+b.H)*.5f;
        }
        public const int Title=0,Kicker=1,Record=2,Reason=3,Account=4,Progress=5,Start=6,ModeHeading=7,Mode=8,DifficultyHeading=9,Difficulty=10,Shop=11,Heroes=12,Guide=13,Prologue=14,Options=15,Footer=16,Crest=17,Progression=18,MainCount=19;
        // Live deck and its verifier use one explicit action contract. Both
        // meta-progression shortcuts disappear during paused gameplay.
        public static bool MainActionVisible(int id,bool atRest){
            switch(id){
                case Start:case Mode:case Difficulty:case Shop:case Guide:case Prologue:case Options:return true;
                case Heroes:case Progression:return atRest;
                default:return false;
            }
        }
        public static int MainActionCount(bool atRest){int count=0;for(int id=0;id<MainCount;id++)if(MainActionVisible(id,atRest))count++;return count;}
        public static bool Portrait(float w,float h)=>w<h*1.13f;
        public static float Width(bool portrait)=>portrait?520:770;
        public static float Height(bool portrait)=>portrait?780:496;
        public static float Scale(float w,float h,float designW,float designH)=>Math.Max(.01f,Math.Min(1,Math.Min((w-16)/designW,(h-16)/designH)));
        static Cell R(float x,float y,float w,float h)=>new Cell(x,y,w,h);
        public static Cell MainCell(int id,bool tall,bool atRest)
        {
            if(tall)switch(id){
                case Kicker:return R(0,342,440,20);case Title:return R(0,305,470,52);case Crest:return R(0,246,52,52);
                case Record:return R(0,200,470,24);case Reason:return R(0,151,470,58);case Account:return R(0,108,470,24);case Progress:return R(0,88,470,4);
                case Start:return R(0,44,470,58);case ModeHeading:return R(-118,-2,220,16);case DifficultyHeading:return R(118,-2,220,16);
                case Mode:return R(-118,-33,224,42);case Difficulty:return R(118,-33,224,42);
                case Shop:return R(0,-89,470,42);case Heroes:return R(0,-138,470,42);
                case Guide:return R(0,-187,470,42);case Prologue:return R(0,-236,470,42);case Options:return R(0,-285,470,42);case Progression:return R(0,-334,470,42);case Footer:return R(0,-372,470,24);
            }
            switch(id){
                case Kicker:return R(-242,209,235,20);case Title:return R(-242,172,244,48);case Crest:return R(82,179,84,84);
                case Shop:return R(-242,111,240,44);case Heroes:return R(-242,59,240,44);case Guide:return R(-242,7,240,44);case Prologue:return R(-242,-45,240,44);case Options:return R(-242,-97,240,44);
                case Progression:return R(-242,-149,240,44);case Footer:return R(-242,-215,238,35);
                case Record:return R(112,117,440,24);case Reason:return R(112,68,440,66);case Account:return R(112,20,440,26);case Progress:return R(112,1,440,4);
                case Start:return R(112,-45,440,58);
                case ModeHeading:return R(-1,-100,210,16);case DifficultyHeading:return R(225,-100,210,16);
                case Mode:return R(-1,-132,210,44);case Difficulty:return R(225,-132,210,44);
                default:return R(0,0,1,1);
            }
        }
        // One read-only overview, independent of purchase handlers and saves.
        public const int ProgressionTitle=0,ProgressionXp=1,ProgressionFunds=2,ProgressionTalents=3,ProgressionActive=4,ProgressionNext=5,
            ProgressionClasses=6,ProgressionTraining=7,ProgressionForge=8,ProgressionBack=9,ProgressionCount=10;
        public static float ProgressionWidth(bool tall)=>tall?520:800;
        public static float ProgressionHeight(bool tall)=>tall?780:500;
        public static Cell ProgressionCell(int id,bool tall){
            if(tall)switch(id){
                case ProgressionTitle:return R(0,350,460,42);
                case ProgressionXp:return R(-156,275,146,84);
                case ProgressionFunds:return R(0,275,146,84);
                case ProgressionTalents:return R(156,275,146,84);
                case ProgressionActive:return R(0,150,460,142);
                case ProgressionNext:return R(0,-12,460,158);
                case ProgressionClasses:return R(0,-128,460,48);
                case ProgressionTraining:return R(0,-190,460,48);
                case ProgressionForge:return R(0,-252,460,48);
                case ProgressionBack:return R(0,-330,460,48);
            }
            switch(id){
                case ProgressionTitle:return R(0,211,730,42);
                case ProgressionXp:return R(-245,140,225,84);
                case ProgressionFunds:return R(0,140,225,84);
                case ProgressionTalents:return R(245,140,225,84);
                case ProgressionActive:return R(-188,12,360,144);
                case ProgressionNext:return R(188,12,360,144);
                case ProgressionClasses:return R(-250,-111,230,48);
                case ProgressionTraining:return R(0,-111,230,48);
                case ProgressionForge:return R(250,-111,230,48);
                case ProgressionBack:return R(0,-194,470,48);
            }
            return R(0,0,1,1);
        }
        // Prefer a locked class whose achievement is already earned. Within
        // each group choose lowest real price, with deterministic class ID tie.
        public static int ProgressionNextHero(EmberProfile p){
            int best=-1;bool achievable=false;
            for(int i=0;i<HeroRules.Count;i++){
                if(p.HeroUnlocked(i))continue;
                int a=HeroRules.RequiredAchievement(i);bool earned=a<0||p.HasAchievement(a);
                if(best<0||(earned&&!achievable)||(earned==achievable&&HeroRules.Cost(i)<HeroRules.Cost(best))){
                    best=i;achievable=earned;
                }
            }
            return best;
        }
        public static string ProgressionAccount(EmberProfile p)=>"POZIOM "+p.Level+"\n"+(p.Required<=0?"XP: MAKSIMUM":p.Current+"/"+p.Required+" XP\nDo awansu: "+Math.Max(0,p.Required-p.Current)+" XP");
        public static string ProgressionHeroRequirement(EmberProfile p,int hero){
            if(hero<0)return "Odblokowano wszystkie klasy. Dalszy rozwój: mistrzostwo i ścieżka klasy.";
            int a=HeroRules.RequiredAchievement(hero),cost=HeroRules.Cost(hero),missing=Math.Max(0,cost-p.credits);
            bool earned=a<0||p.HasAchievement(a);
            string price=cost+" PD"+(missing>0?" / brakuje "+missing+" PD":earned?" / możesz kupić":" / PD przygotowane");
            if(a>=0&&!p.HasAchievement(a))return price+"\nWymaga: "+ArenaCodex.Achievement(a)+" • "+ArenaCodex.Objective(a);
            return price+"\nWymaganie osiągnięcia spełnione";
        }
        static string Signed(int value)=>value.ToString("+0;-0;0");
        static int PointsDelta(float before,float after)=>(int)Math.Round((after-before)*100,MidpointRounding.AwayFromZero);
        public static string ProgressionCompare(int current,int next){
            if(next<0)return "";
            return "PŻ "+Signed(HeroRules.Hp(next)-HeroRules.Hp(current))+" • RUCH "+Signed(PointsDelta(HeroRules.Speed(current),HeroRules.Speed(next)))+" p.p. • SŁABY PUNKT "+Signed(PointsDelta(HeroRules.Critical(current),HeroRules.Critical(next)))+" p.p. • OBSZAR "+Signed(PointsDelta(HeroRules.Splash(current),HeroRules.Splash(next)))+" p.p.";
        }
        public static string Form(int hero)
        {
            switch(HeroRules.StartForm(hero)){case FocusMode.Lance:return "Lanca";case FocusMode.Scythe:return "Sierp";case FocusMode.EmberStar:return "Gwiazda Popiołu";case FocusMode.StormOrb:return "Oko Burzy";default:return "Sztylety";}
        }
        static string Pct(float x)=>((int)Math.Round((x-1)*100,MidpointRounding.AwayFromZero)).ToString("+0;-0;0")+"%";
        public static string Stat(int hero,int index)
            =>index==0?(HeroRules.Hp(hero)>0?"+":"")+HeroRules.Hp(hero)+" PŻ":index==1?Pct(HeroRules.Speed(hero)):index==2?Pct(HeroRules.Critical(hero)):Pct(HeroRules.Splash(hero));
        public static string Passive(int hero)
        {
            var a=new System.Collections.Generic.List<string>();
            if(HeroRules.Ward(hero))a.Add("Tarcza na start");
            if(HeroRules.RenewDash(hero,4))a.Add("Unik wraca co 4 pokonania");
            if(HeroRules.RenewWard(hero,25))a.Add("Tarcza wraca co 25 pokonań");
            if(HeroRules.SoulPulse(hero,5))a.Add("Fala dusz co 5 pokonań");
            if(HeroRules.KillHeal(hero)>0)a.Add("+"+HeroRules.KillHeal(hero)+" PŻ / pokonanie");
            if(HeroRules.GemCount(hero)>1)a.Add("×"+HeroRules.GemCount(hero)+" klejnoty");
            return a.Count==0?"—":string.Join("  •  ",a);
        }
        // Actual rules are the source of every numeric value on the arsenal card.
        public static string WeaponName(FocusMode mode)=>mode==FocusMode.Lance?"Lanca Pustki":mode==FocusMode.Scythe?"Sierp Żniwiarza":mode==FocusMode.EmberStar?"Gwiazda Popiołu":mode==FocusMode.StormOrb?"Oko Burzy":"Sztylety";
        public static int UnlockTier(FocusMode mode){
            for(int tier=1;tier<=4;tier++)if(FocusRules.Unlocked(mode,tier))return tier;
            return 0;
        }
        static string Number(float f)=>f.ToString("0.##",System.Globalization.CultureInfo.GetCultureInfo("pl-PL"));
        public static string WeaponStats(FocusMode mode){
            if(mode==FocusMode.Daggers)return "Szybkie ostrza przy przytrzymaniu; salwa przy krótkim naciśnięciu. MOC: naprowadzane ostrza od poziomu 3.";
            return "SALWA  "+FocusRules.Count(mode)+"  •  MOC POCISKU  ×"+Number(FocusRules.Strength(mode))+
                "\nODSTĘP  "+Number(FocusRules.Interval(mode))+" s  •  MOC  "+FocusAlternate.Count(mode)+" poc."+
                (FocusAlternate.Guided(mode)?" (tropiące)":"")+".";
        }
        public static string WeaponEvolution(FocusMode mode){
            switch(mode){
                case FocusMode.Daggers:return "Skupienie II + Szybkostrzał: ×"+Number(EvolutionRules.Strength(mode,true))+" mocy.";
                case FocusMode.Lance:return "Skupienie + Sól Głębin: "+EvolutionRules.Count(mode,true)+" lance.";
                case FocusMode.Scythe:return "Wędrowiec + Danina: "+EvolutionRules.Count(mode,true)+" ostrzy.";
                case FocusMode.EmberStar:return "Pogłos + Szybkostrzał: "+EvolutionRules.Count(mode,true)+" promieni.";
                default:return "Odwet + Rezonans II: wybuch "+Number(EvolutionRules.OrbRadius(true))+" m.";
            }
        }
        public static string WeaponUse(FocusMode mode)=>mode==FocusMode.Lance?"Precyzyjnie w silny cel.":mode==FocusMode.Scythe?"Szeroki wachlarz na grupę.":mode==FocusMode.EmberStar?"Wielokierunkowy ogień w tłum.":mode==FocusMode.StormOrb?"Wybuch obszarowy na skupiska.":"Ruch, szybki ogień i salwy z bliska.";
        public static string HeroTactic(int hero)=>hero==0?"Pierwsza próba: wypróbuj salwę i zachowaj ULT na spadek psychiki.":hero==1?"Krąż po arenie; wykorzystuj częste uniki.":hero==2?"Zbijaj grupy i aktywuj ULT, gdy wrogowie są blisko.":hero==3?"Celuj w słabe punkty, korzystaj z osłony.":hero==4?"Buduj serię; zachowaj ULT na utratę życia.":hero==5?"Utrzymuj serię, korzystaj z osłony i fali dusz.":"Zbieraj klejnoty i rozwijaj broń szybciej.";
        public static int SettingCount(int page)=>page==0?7:page==1?7:page==2?4:page==4?5:0;
        public static Cell SettingRow(int row,bool tall)=>tall?R(0,133-row*52,466,44):R(109,120-row*45,510,40);
        public static Cell SettingTab(int page,bool tall)=>tall?R(-120+(page%2)*240,312-(page/2)*45,226,39):R(-287,118-page*53,174,44);
        public static Cell HeroRow(int hero,bool tall)=>tall?R(-121+hero%2*242,329-hero/2*48,230,42):R(-274,126-hero*47,200,42);
        public const int TouchCount=9;
        static readonly float[] Tx={.92f,.92f,.79f,.79f,.79f,.95f,.92f,.65f,.65f},Ty={.11f,.30f,.12f,.30f,.48f,.925f,.47f,.12f,.30f};
        static readonly float[] Tw={94,76,70,78,72,64,76,72,74},Th={82,74,68,70,70,56,74,70,64};
        public static float TouchX(int i,int layout)=>i==5?Tx[i]:ArenaControlRules.TouchX(Tx[i],layout);
        public static float TouchY(int i)=>Ty[i];
        public static float TouchWidth(int i)=>Tw[i];
        public static float TouchHeight(int i)=>Th[i];
        public static float TouchScale(float w,float h,int layout)
            =>w<=16||h<=16?ArenaControlRules.ButtonScale(layout):Math.Max(w>=520&&h>=430?.70f:0,ArenaControlRules.ButtonScale(layout)*Math.Min(1,Math.Min(w/860f,h/490f)));
        public static Cell TouchCell(int i,int layout,float w,float h){
            float scale=TouchScale(w,h,layout);
            return new Cell((TouchX(i,layout)-.5f)*w,(TouchY(i)-.5f)*h,Tw[i]*scale,Th[i]*scale);
        }
        public static int MasteryBonus(int hero,int rank)=>(int)Math.Round(100*ClassMastery.PermanentBonus(hero,HeroRules.StartForm(hero),rank));
        public static int RunGiftBonus(int hero)=>(int)Math.Round(100*ClassMastery.DamageBonus(hero,HeroRules.StartForm(hero),1));
        public static string[] StatLabels={"ŻYWOTNOŚĆ","PRĘDKOŚĆ","SŁABY PUNKT","OBSZAROWE"};
    }
    // A convex clipped-corner metal relief: flat centre, raised bevel and separate bands.
    public static class MobileActionStyle
    {
        public const float ChargeBottom=.075f,ChargeTop=.15f,LabelBottom=.18f,LabelTop=.65f,IconBottom=.69f,IconTop=.91f;
        public static float Edge(float x,float y){float a=Math.Abs(x),b=Math.Abs(y);return Math.Min(Math.Min(1-a,1-b),(1.72f-a-b)*.70710678f);}
        public static float FaceHeight(float x,float y){return Math.Max(0,Math.Min(1,Edge(x,y)/.16f));}
    }
    // Effective HP removed; never show incoming damage, healing or blocked hits.
    public static class DamageNumberRules
    {
        public static float Amount(float before,float after){
            if(float.IsNaN(before)||float.IsNaN(after)||float.IsInfinity(before)||float.IsInfinity(after))return 0;
            return Math.Max(0,Math.Max(0,before)-Math.Max(0,after));
        }
        public static string Display(float amount){
            if(!(amount>0)||float.IsInfinity(amount))return "";
            if(amount<1)return Math.Max(.1,Math.Round(amount,1,MidpointRounding.AwayFromZero)).ToString("0.0",System.Globalization.CultureInfo.InvariantCulture);
            return Math.Round(amount,MidpointRounding.AwayFromZero).ToString("0",System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}