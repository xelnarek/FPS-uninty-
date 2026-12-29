using System;

namespace EmberArena
{
    // Small deterministic RNG for run decisions. It is intentionally independent
    // of UnityEngine.Random so visual effects cannot alter enemy or perk rolls.
    public sealed class ArenaRandom
    {
        uint state;
        public int Seed { get; private set; }

        public ArenaRandom(int seed) { Reseed(seed); }

        public void Reseed(int seed)
        {
            Seed=seed;
            state=unchecked((uint)seed);
            if(state==0)state=0x9E3779B9u;
        }

        uint NextUInt()
        {
            uint x=state;
            x^=x<<13;
            x^=x>>17;
            x^=x<<5;
            state=x;
            return x;
        }

        public float Value => (NextUInt()>>8)*(1f/16777216f);

        public int Range(int minInclusive,int maxExclusive)
        {
            if(maxExclusive<=minInclusive)return minInclusive;
            uint bound=unchecked((uint)(maxExclusive-minInclusive));
            uint threshold=unchecked(0u-bound)%bound;
            uint value;
            do { value=NextUInt(); } while(value<threshold);
            return minInclusive+(int)(value%bound);
        }

        public float Range(float minInclusive,float maxExclusive)
        {
            if(float.IsNaN(minInclusive)||float.IsInfinity(minInclusive))minInclusive=0;
            if(float.IsNaN(maxExclusive)||float.IsInfinity(maxExclusive))maxExclusive=minInclusive;
            if(maxExclusive<=minInclusive)return minInclusive;
            return minInclusive+(maxExclusive-minInclusive)*Value;
        }

        public int Sign()=> (NextUInt()&1u)==0u?-1:1;
    }
}
