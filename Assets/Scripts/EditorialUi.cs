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
        public const int Title=0,Kicker=1,Record=2,Reason=3,Account=4,Progress=5,Start=6,ModeHeading=7,Mode=8,DifficultyHeading=9,Difficulty=10,Shop=11,Heroes=12,Guide=13,Prologue=14,Options=15,Footer=16,Crest=17;
        public static bool Portrait(float w,float h)=>w<h*1.13f;
        public static float Width(bool portrait)=>portrait?520:770;
        public static float Height(bool portrait)=>portrait?740:496;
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
                case Guide:return R(0,-187,470,42);case Prologue:return R(0,-236,470,42);case Options:return R(0,-285,470,42);case Footer:return R(0,-340,470,24);
            }
            switch(id){
                case Kicker:return R(-242,209,235,20);case Title:return R(-242,172,244,48);case Crest:return R(82,179,84,84);
                case Shop:return R(-242,111,240,44);case Heroes:return R(-242,59,240,44);case Guide:return R(-242,7,240,44);case Prologue:return R(-242,-45,240,44);case Options:return R(-242,-97,240,44);
                case Footer:return R(-242,-184,238,70);
                case Record:return R(112,117,440,24);case Reason:return R(112,68,440,66);case Account:return R(112,20,440,26);case Progress:return R(112,1,440,4);
                case Start:return R(112,-45,440,58);
                case ModeHeading:return R(-1,-100,210,16);case DifficultyHeading:return R(225,-100,210,16);
                case Mode:return R(-1,-132,210,44);case Difficulty:return R(225,-132,210,44);
                default:return R(0,0,1,1);
            }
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
        public static int SettingCount(int page)=>page==0?6:page==1?7:page==2?4:page==4?4:0;
        public static Cell SettingRow(int row,bool tall)=>tall?R(0,133-row*52,466,44):R(109,120-row*45,510,40);
        public static Cell SettingTab(int page,bool tall)=>tall?R(-120+(page%2)*240,312-(page/2)*45,226,39):R(-287,118-page*53,174,44);
        public static Cell HeroRow(int hero,bool tall)=>tall?R(-121+hero%2*242,329-hero/2*48,230,42):R(-274,126-hero*47,200,42);
        static readonly float[] Tx={.92f,.92f,.79f,.79f,.79f,.95f,.92f,.65f},Ty={.11f,.30f,.12f,.30f,.48f,.94f,.47f,.12f};
        static readonly float[] Tw={94,74,68,78,70,58,74,70},Th={88,74,68,70,70,48,74,70};
        public static float TouchX(int i,int layout)=>i==5?Tx[i]:ArenaControlRules.TouchX(Tx[i],layout);
        public static float TouchY(int i)=>Ty[i];
        public static float TouchWidth(int i)=>Tw[i];
        public static float TouchHeight(int i)=>Th[i];
        public static float TouchScale(float w,float h,int layout)
            =>ArenaControlRules.ButtonScale(layout)*(w<=16||h<=16?1:Math.Min(1,Math.Min(w/860f,h/490f)));
        public static Cell TouchCell(int i,int layout,float w,float h){
            float scale=TouchScale(w,h,layout);
            return new Cell((TouchX(i,layout)-.5f)*w,(TouchY(i)-.5f)*h,Tw[i]*scale,Th[i]*scale);
        }
        public static string[] StatLabels={"ŻYWOTNOŚĆ","PRĘDKOŚĆ","SŁABY PUNKT","OBSZAROWE"};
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