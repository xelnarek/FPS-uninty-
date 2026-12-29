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
        public bool HomingEnabled => Level >= 3;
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
            if (!HomingEnabled || Charges <= 0) return false;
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
}
