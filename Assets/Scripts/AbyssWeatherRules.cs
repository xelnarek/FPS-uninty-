using System;
namespace EmberArena
{
    public enum AbyssWeatherKind { None, AshenBlizzard, BloodRain }
    public enum AbyssWeatherPhase { Clear, Forecast, Active }
    public sealed class AbyssWeatherClock
    {
        public const float ForecastSeconds=3f, ActiveSeconds=14f;
        readonly ArenaRandom random;
        float now,deadline,activeSince,nextEligible;
        AbyssWeatherKind previous;
        public AbyssWeatherClock(int seed){random=new ArenaRandom(seed);Reset(seed);}
        public AbyssWeatherKind Kind{get;private set;}
        public AbyssWeatherPhase Phase{get;private set;}
        public float Remaining=>Phase==AbyssWeatherPhase.Clear?0:Math.Max(0,deadline-now);
        public float Elapsed=>Phase==AbyssWeatherPhase.Active?Math.Max(0,now-activeSince):0;
        public float Intensity=>Phase==AbyssWeatherPhase.Active?Math.Max(0,Math.Min(1,Math.Min(Elapsed/1.5f,Remaining/2f))):0;
        public float MoveMultiplier=>1-Intensity*(Kind==AbyssWeatherKind.AshenBlizzard?.16f:.08f);
        public float FogMultiplier(int darkness)=>1+Intensity*(Kind==AbyssWeatherKind.AshenBlizzard?.28f:.10f)*(darkness<=0?.65f:1f);
        public static int ParticleBudget(bool mobile,int quality)=>mobile?(quality<=0?48:quality==1?80:112):(quality<=0?80:quality==1?160:256);
        public void Reset(int seed){random.Reseed(seed^unchecked((int)0x57454154));now=deadline=activeSince=0;nextEligible=40;previous=Kind=AbyssWeatherKind.None;Phase=AbyssWeatherPhase.Clear;}
        void Clear(){Kind=AbyssWeatherKind.None;Phase=AbyssWeatherPhase.Clear;}
        // Start only when an ordinary arena event finishes. Its minimum 25s
        // quiet period safely contains the 17s forecast+episode.
        public void Advance(float seconds,bool eligible,bool eventIdle,bool idleWindowOpened)
        {
            if(float.IsNaN(seconds)||float.IsInfinity(seconds)||seconds<now)return;
            now=seconds;
            if(!eligible||!eventIdle){if(Phase!=AbyssWeatherPhase.Clear){Clear();nextEligible=now+50;}return;}
            if(Phase==AbyssWeatherPhase.Clear){
                if(!idleWindowOpened||now<nextEligible)return;
                Kind=previous==AbyssWeatherKind.None?(random.Range(0,2)==0?AbyssWeatherKind.AshenBlizzard:AbyssWeatherKind.BloodRain):previous==AbyssWeatherKind.AshenBlizzard?AbyssWeatherKind.BloodRain:AbyssWeatherKind.AshenBlizzard;
                previous=Kind;Phase=AbyssWeatherPhase.Forecast;deadline=now+ForecastSeconds;return;
            }
            if(now<deadline)return;
            if(Phase==AbyssWeatherPhase.Forecast){Phase=AbyssWeatherPhase.Active;activeSince=deadline;deadline=activeSince+ActiveSeconds;if(now<deadline)return;}
            Clear();nextEligible=now+random.Range(48f,78f);
        }
    }
}