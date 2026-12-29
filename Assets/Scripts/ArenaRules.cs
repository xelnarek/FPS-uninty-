using System;

namespace EmberArena
{
    // Pure domain rules: independent of the Editor and input device.
    public sealed class ArenaRules
    {
        public const float Radius = 24f, VoidY = -6.5f;
        public int Level { get; private set; } = 1;
        public int Gems { get; private set; }
        public int Charges { get; private set; }
        public int SprayRate => Level < 3 ? 20 : Level == 3 ? 40 : 100;
        public int BurstCount => Level == 1 ? 10 : Level == 2 ? 20 : Level == 3 ? 40 : 60;
        public bool HomingEnabled => Level >= 3;public bool HomingReady => HomingEnabled && Charges>0;
        public bool Collect()
        {
            int before = Level; Gems++;
            if (Level == 1 && Gems >= 10) Level = 2;
            if (Level == 2 && Gems >= 70) { Level = 3; Charges = 0; }
            else if (Level >= 3)
            {
                Charges++;
                if (Level == 3 && Charges >= 150) { Level = 4; Charges = 0; }
            }
            return before != Level;
        }
        public bool SpendHoming()
        {
            if (!HomingReady) return false;
            Charges--; return true;
        }
        public void Reset() { Level = 1; Gems = 0; Charges = 0; }
        public static float ClampFrame(float dt) => Math.Max(0f, Math.Min(dt, .05f));
        public static bool AtFloor(float x, float z) => x*x + z*z <= Radius*Radius;
        public static bool Magnet(bool firing, float quiet, bool alive) => alive && !firing && quiet <= 0f;
        public static bool FallDeath(float y) => y < VoidY;
    }
    // Platform-neutral presentation/control rules adapted from the companion Android design.
    public static class ArenaControlRules
    {
        public const int LayoutCount=4;
        public static int Layout(int value)=>Math.Max(0,Math.Min(LayoutCount-1,value));
        public static float Fov(float value)=>Math.Max(70f,Math.Min(110f,value));
        public static float Opacity(float value)=>Math.Max(.35f,Math.Min(1f,value));
        public static float ButtonScale(int layout)=>Layout(layout)==2?.8f:Layout(layout)==3?1.12f:1f;
        public static float TouchX(float x,int layout)=>Layout(layout)==1?1-x:x;
        public static float EdgeDanger(float x,float z)=>Math.Max(0f,Math.Min(1f,((float)Math.Sqrt(x*x+z*z)-20f)/4f));
    }
    public sealed class RunScore
    {
        public int Kills{get;private set;}
        public int Combo{get;private set;}
        public int PeakCombo{get;private set;}
        public float Remaining{get;private set;}
        public void Kill(){Kills++;Combo++;PeakCombo=Math.Max(PeakCombo,Combo);Remaining=2.8f;}
        public void Tick(float dt){Remaining=Math.Max(0f,Remaining-Math.Max(0f,dt));if(Remaining==0)Combo=0;}
        public void Reset(){Kills=Combo=PeakCombo=0;Remaining=0;}
    }
    public enum FocusMode{Daggers,Lance,Scythe}
    public static class FocusRules
    {
        public static bool Unlocked(FocusMode mode,int level)=>mode==FocusMode.Daggers||mode==FocusMode.Lance&&level>=2||mode==FocusMode.Scythe&&level>=3;
        public static FocusMode Next(FocusMode mode,int level){for(int i=1;i<=3;i++){var candidate=(FocusMode)(((int)mode+i)%3);if(Unlocked(candidate,level))return candidate;}return FocusMode.Daggers;}
        public static float Interval(FocusMode mode)=>mode==FocusMode.Lance?.48f:mode==FocusMode.Scythe?.62f:.11f;
        public static int Count(FocusMode mode)=>mode==FocusMode.Scythe?7:1;
        public static float Strength(FocusMode mode)=>mode==FocusMode.Lance?4.8f:mode==FocusMode.Scythe?1.35f:1f;
        // Nearby hostile directions, excluding forward-visible and distant actors.
        public static int ThreatSector(float side,float forward,float distance)
        {
            if(distance<=0||distance>8f||forward>=distance*.62f)return -1;
            if(forward<-distance*.55f)return 2;
            return side<0?0:1;
        }
    }
    public static class MobileDisplayRules
    {
        public static int RenderWidth(int height,int screenWidth,int screenHeight,bool adapt)
        {
            float ratio=adapt&&screenWidth>0&&screenHeight>0?Math.Max(.45f,Math.Min(2.7f,(float)screenWidth/screenHeight)):16f/9f;
            return Math.Max(2,(int)Math.Round(height*ratio/2f)*2);
        }
        public static bool WidthMatch(int width,int height)=>height>0&&(float)width/height<16f/9f;
        public static float TouchLookScale(int safeHeight)=>720f/Math.Max(360,safeHeight);
        public static float StreakLength(float age,float speed)=>Math.Max(0,Math.Min(1.4f,age*speed*.8f));
    }
    public static class AtmosphereRules
    {
        public static bool Enrage(float hp,bool already)=>!already&&hp>0&&hp<=.35f;
        public static float ThreatIntensity(float edge,float proximity,bool boss)=>Math.Max(0,Math.Min(1,Math.Max(edge,Math.Max(proximity,boss?.45f:0))));
        public static bool PaletteUnlocked(int palette,float bestSeconds)=>palette==0||palette==1&&bestSeconds>=30||palette==2&&bestSeconds>=60||palette==3&&bestSeconds>=120;
        public static int NextPalette(int current,float bestSeconds){for(int i=1;i<=4;i++){int p=(current+i)%4;if(PaletteUnlocked(p,bestSeconds))return p;}return 0;}
    }
    public static class WaveBudget
    {
        public static int Cap(float time)=>time<15?6:time<45?9:time<90?13:time<150?18:22;
        public static float Interval(float time)=>time<30?.85f:time<90?.68f:.50f;
        public static int QueueLimit(float time)=>Math.Min(26,Cap(time)+6);
        public static bool NormalReleaseAllowed(float time,float next,int active)=>time>=next&&active<Cap(time);
        public static bool BonusGem(int kills,int power)=>kills>0&&kills%4==0&&power<3;
    }
    public static class MotionRules
    {
        public const float GroundFriction=7.8f,GroundAcceleration=11.5f,AirAcceleration=14.2f,GroundSpeed=11.4f,AirWishSpeed=2.8f,JumpSpeed=9.4f,CoyoteWindow=.085f,JumpBuffer=.12f;
        public static float WishSpeed(bool grounded,float wish,float max)=>grounded?max*wish:Math.Min(AirWishSpeed,max*wish);
        public static bool CanJump(float buffer,bool grounded,float coyote)=>buffer>0&&(grounded||coyote>0);
        public static int TapBurstRemaining(int count)=>Math.Max(0,count-1);
    }
}
