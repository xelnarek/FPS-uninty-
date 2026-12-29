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
}
