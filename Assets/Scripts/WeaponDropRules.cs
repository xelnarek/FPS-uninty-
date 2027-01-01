using System;

namespace EmberArena
{
    // Drop weapons are run-local: they never alter profile saves or unlock state.
    public enum DropWeaponKind : byte { None=0, RiftRepeater=1, GravityMaul=2, SoulRipper=3 }

    public static class WeaponDropRules
    {
        public const int MinimumKillCadence=8;
        public const int CadenceVariance=5;
        public const int BossPity=2;
        public const float ActiveSeconds=24f;
        public const float PickupSeconds=13f;
        public const float PickupRadius=1.85f;

        static int Mod(int value,int modulus)=>(int)((uint)value%(uint)modulus);
        public static int Cadence(int roll)=>MinimumKillCadence+Mod(roll,CadenceVariance);
        public static bool Due(int killsSinceDrop,int cadence,int bossesSinceDrop)
            =>killsSinceDrop>=Math.Max(MinimumKillCadence,cadence)||bossesSinceDrop>=BossPity;

        // Avoid two identical drops in a row without making the pool deterministic.
        public static DropWeaponKind Choose(int roll,DropWeaponKind previous)
        {
            if(!Valid(previous))return (DropWeaponKind)(Mod(roll,3)+1);
            // Exactly two eligible types; skip the preceding type instead of
            // redirecting its RNG bucket to one disproportionately common choice.
            int candidate=Mod(roll,2)+1;
            if(candidate>=(int)previous)candidate++;
            return (DropWeaponKind)candidate;
        }

        public static bool Valid(DropWeaponKind kind)=>
            kind==DropWeaponKind.RiftRepeater||kind==DropWeaponKind.GravityMaul||kind==DropWeaponKind.SoulRipper;

        public static string Name(DropWeaponKind kind)=>kind==DropWeaponKind.RiftRepeater?"ROZPRUWACZ SZCZELINY":
            kind==DropWeaponKind.GravityMaul?"MŁOT GRAWITACYJNY":
            kind==DropWeaponKind.SoulRipper?"ROZDZIERACZ DUSZ":"";

        public static FocusMode ProjectileForm(DropWeaponKind kind,bool alternate=false)
            =>kind==DropWeaponKind.RiftRepeater?(alternate?FocusMode.Lance:FocusMode.Daggers):
              kind==DropWeaponKind.GravityMaul?FocusMode.StormOrb:FocusMode.EmberStar;

        public static float FireInterval(DropWeaponKind kind)
            =>kind==DropWeaponKind.RiftRepeater?.075f:kind==DropWeaponKind.GravityMaul?.78f:.23f;
        public static float PrimaryPower(DropWeaponKind kind)
            =>kind==DropWeaponKind.RiftRepeater?.84f:kind==DropWeaponKind.GravityMaul?1.52f:1.04f;
        public static float ProjectileSpeedMultiplier(DropWeaponKind kind)
            =>kind==DropWeaponKind.RiftRepeater?1.36f:kind==DropWeaponKind.GravityMaul?.68f:1.04f;
        public static int AlternateCount(DropWeaponKind kind)
            =>kind==DropWeaponKind.SoulRipper?3:1;
        public static float AlternateCooldown(DropWeaponKind kind)
            =>kind==DropWeaponKind.RiftRepeater?1.10f:kind==DropWeaponKind.GravityMaul?1.42f:.96f;
        public static float AlternatePower(DropWeaponKind kind)
            =>kind==DropWeaponKind.RiftRepeater?2.45f:kind==DropWeaponKind.GravityMaul?3.65f:1.28f;
        public static bool AlternateGuided(DropWeaponKind kind)
            =>kind==DropWeaponKind.GravityMaul||kind==DropWeaponKind.SoulRipper;
        public static float ProjectileRadius(DropWeaponKind kind)
            =>kind==DropWeaponKind.GravityMaul?.28f:kind==DropWeaponKind.SoulRipper?.11f:.055f;
        public static float ImpactScale(DropWeaponKind kind)
            =>kind==DropWeaponKind.GravityMaul?1.22f:kind==DropWeaponKind.SoulRipper?.58f:.48f;
        public static float GravityRadius=>4.25f;
        public static float GravityPull=>.52f;
        public static int ChainJumps=>2;
        public static float ChainRange=>5.4f;
        public static float ChainFalloff=>.58f;
    }
}
