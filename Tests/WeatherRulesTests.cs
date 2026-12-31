using System;
using EmberArena;
static class WeatherRulesTests {
    static void Check(bool b,string msg){if(!b)throw new Exception(msg);}
    public static void Run(){
        int seen=0;
        for(int seed=1;seed<=200;seed++){
            var a=new AbyssWeatherClock(seed);var b=new AbyssWeatherClock(seed);
            a.Advance(39,true,true,true);Check(a.Phase==AbyssWeatherPhase.Clear,"no early weather");
            a.Advance(47,true,true,true);b.Advance(47,true,true,true);
            Check(a.Kind==b.Kind&&a.Phase==AbyssWeatherPhase.Forecast&&a.Remaining==3&&a.MoveMultiplier==1,"seeded forecast no penalty");
            seen|=1<<(int)a.Kind;
            a.Advance(float.NaN,true,true,true);Check(a.Remaining==3,"invalid time unchanged");
            a.Advance(50,true,true,false);Check(a.Phase==AbyssWeatherPhase.Active&&a.Intensity==0,"fade starts gently");
            a.Advance(52,true,true,false);float expected=a.Kind==AbyssWeatherKind.AshenBlizzard?.84f:.92f;
            Check(Math.Abs(a.MoveMultiplier-expected)<.00001f&&a.FogMultiplier(2)>a.FogMultiplier(0)&&a.FogMultiplier(0)>1,"movement and fog bounded");
            Check(a.FogMultiplier(2)<=1.28001f,"fog limit");
            a.Advance(63,true,true,false);Check(a.Intensity==.5f&&a.MoveMultiplier>expected,"fade out");
            a.Advance(64,true,true,false);Check(a.Phase==AbyssWeatherPhase.Clear&&a.MoveMultiplier==1&&a.FogMultiplier(2)==1,"restored after transient episode");
            a.Advance(99,true,true,true);Check(a.Phase==AbyssWeatherPhase.Clear,"cooldown");
            a.Advance(150,true,false,true);Check(a.Phase==AbyssWeatherPhase.Clear,"ordinary event wins");
            a.Advance(151,true,true,true);Check(a.Phase==AbyssWeatherPhase.Forecast&&a.Kind!=b.Kind,"alternates weather");
            a.Advance(154,true,true,false);a.Advance(156,false,true,false);Check(a.MoveMultiplier==1&&a.Kind==AbyssWeatherKind.None,"cancel on arena exit");
        }
        Check(seen==6,"both weather kinds reachable");
        for(int q=0;q<3;q++)Check(AbyssWeatherClock.ParticleBudget(true,q)<=AbyssWeatherClock.ParticleBudget(false,q)&&AbyssWeatherClock.ParticleBudget(true,q)<=112&&AbyssWeatherClock.ParticleBudget(false,q)<=256,"mobile and desktop particle cap");
        Console.WriteLine("ABYSS WEATHER PASS: 200 seeds, forecast, fade, cancellation, cooldown, movement/fog limits, pool budgets");
    }
}