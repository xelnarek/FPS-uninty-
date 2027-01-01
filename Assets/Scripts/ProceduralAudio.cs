using UnityEngine;

namespace EmberArena
{
    public enum Sfx { SprayShot,ShotgunShot,HomingShot,GemChime,SpawnBass,EnemyHit,EnemyDeflect,EnemyDeath,HitTick,LevelUpChord,PlayerDeath,SkullLoop,SquidLoop,CentipedeLoop,SpiderHop,BossCue,Enrage,CriticalHit,AbyssWhisper,BellStrike,LanceCrack,ScytheRush,StarScatter,OrbThunder }
    [DefaultExecutionOrder(-100)]
    public sealed class ProceduralAudio : MonoBehaviour
    {
        readonly AudioClip[] clips=new AudioClip[(int)Sfx.OrbThunder+1];
        const int SampleRate=24000;
        AudioSource[] emitters;readonly float[] emitterGain=new float[32];AudioSource wind,heartbeat;AudioClip windClip,heartbeatClip;
        public float SfxVolume{get;private set;}=1;public float AmbientVolume{get;private set;}=.55f;public int EnrageCueCount{get;private set;}public int CriticalHitCueCount{get;private set;}
        float ambientLevel,heartLevel;int next;float lastSpawn=-10;public bool CriticalPlaying=>Ready&&emitters[30].isPlaying;public bool CriticalHitPlaying=>Ready&&emitters[29].isPlaying;public bool Ready { get; private set; }
        public AudioClip Clip(Sfx kind)=>clips[(int)kind];
        public void Init()
        {
            if(Ready)return;
            for(int i=0;i<clips.Length;i++)clips[i]=Generate((Sfx)i);
            emitters=new AudioSource[32];
            for(int i=0;i<emitters.Length;i++){var o=new GameObject("SFX channel");o.transform.SetParent(transform,false);var a=o.AddComponent<AudioSource>();a.playOnAwake=false;a.spatialBlend=1;a.rolloffMode=AudioRolloffMode.Logarithmic;a.minDistance=2;a.maxDistance=32;emitters[i]=a;}
            SfxVolume=ArenaControlRules.Volume(PlayerPrefs.GetFloat("emberarena.volume",1),1f);AmbientVolume=ArenaControlRules.Volume(PlayerPrefs.GetFloat("emberarena.ambient",.55f),.55f);
            windClip=AtmosphereClip(false);heartbeatClip=AtmosphereClip(true);wind=AmbientSource("Arena air",windClip);heartbeat=AmbientSource("Danger heartbeat",heartbeatClip);Ready=true;
        }
        public void Play(Sfx kind,Vector3 position,float volume=1,float pitch=1,bool local=false)
        {
            if(!Ready)return;
            int index;
            if(kind==Sfx.BossCue||kind==Sfx.Enrage)index=30;
            else if(kind==Sfx.LevelUpChord||kind==Sfx.PlayerDeath)index=31;
            else if(kind==Sfx.CriticalHit)index=29;
            else {index=next++%29;for(int i=0;i<29;i++){int candidate=(index+i)%29;if(!emitters[candidate].isPlaying){index=candidate;break;}}}
            AudioSource a=emitters[index];a.Stop();a.transform.position=position;a.spatialBlend=local?0:1;a.clip=Clip(kind);emitterGain[index]=ArenaControlRules.Volume(volume,0f);a.volume=emitterGain[index]*SfxVolume;a.pitch=pitch;a.Play();if(kind==Sfx.Enrage)EnrageCueCount++;if(kind==Sfx.CriticalHit)CriticalHitCueCount++;
        }
        public void PlaySpawn(Vector3 position,bool boss){if(boss){Play(Sfx.BossCue,position,.95f,1);return;}if(Time.unscaledTime-lastSpawn<.15f)return;lastSpawn=Time.unscaledTime;Play(Sfx.SpawnBass,position,.4f);}
        AudioSource AmbientSource(string name,AudioClip clip){var o=new GameObject(name);o.transform.SetParent(transform,false);var a=o.AddComponent<AudioSource>();a.clip=clip;a.loop=true;a.playOnAwake=false;a.spatialBlend=0;a.volume=0;return a;}
        public void SetVolumes(float sfx,float ambient){SfxVolume=ArenaControlRules.Volume(sfx,1f);AmbientVolume=ArenaControlRules.Volume(ambient,.55f);if(!Ready)return;for(int i=0;i<emitters.Length;i++)emitters[i].volume=emitterGain[i]*SfxVolume;}
        float speechGain=1;
        public void UpdateAtmosphere(float dt,float intensity,float danger,bool speaking=false){if(!Ready)return;
            speechGain=Mathf.MoveTowards(speechGain,speaking ? .48f : 1f,dt*(speaking?4f:1.6f));
            ambientLevel=Mathf.MoveTowards(ambientLevel,intensity,2*dt);heartLevel=Mathf.MoveTowards(heartLevel,danger,3*dt);
            if(!wind.isPlaying)wind.Play();if(!heartbeat.isPlaying)heartbeat.Play();
            wind.volume=(.06f+ambientLevel*.2f)*AmbientVolume*speechGain;heartbeat.volume=heartLevel*.45f*AmbientVolume*speechGain;heartbeat.pitch=.85f+heartLevel*.65f;
        }
        public bool VerifySmokeAmbient(){float s=SfxVolume,a=AmbientVolume;SetVolumes(.37f,.61f);UpdateAtmosphere(1,.7f,.8f);bool result=wind.isPlaying&&heartbeat.isPlaying&&heartbeat.volume>.1f&&Mathf.Abs(SfxVolume-.37f)<.001f&&Mathf.Abs(AmbientVolume-.61f)<.001f;float before=wind.volume;
            UpdateAtmosphere(1,.7f,.8f,true);result&=wind.volume<before*.6f;
            UpdateAtmosphere(1,.7f,.8f);result&=Mathf.Abs(wind.volume-before)<.001f;
            SetVolumes(s,a);return result;}
        public void ResetAudio(){speechGain=1;lastSpawn=-10;ambientLevel=heartLevel=0;if(!Ready)return;for(int i=0;i<emitters.Length;i++)emitters[i].Stop();wind.Stop();heartbeat.Stop();}
        // Non-musical sound effects: filtered wind noise and a two-pulse heartbeat.
        static AudioClip AtmosphereClip(bool pulse){
            int n=(int)(SampleRate*(pulse?1f:4f));var samples=new float[n];float low=0;var rng=new System.Random(pulse?602:503);
            for(int i=0;i<n;i++){float t=i/(float)SampleRate,u=i/(float)n,value;
                if(pulse){float env=0;if(t<.13f)env=Mathf.Sin(t/.13f*Mathf.PI)*Mathf.Exp(-7*t);else if(t>.18f&&t<.29f)env=Mathf.Sin((t-.18f)/.11f*Mathf.PI)*.65f;value=Mathf.Sin(t*2*Mathf.PI*57)*env*.55f;}
                else{float raw=(float)(rng.NextDouble()*2-1);low=Mathf.Lerp(low,raw,.035f);value=(low*1.6f+raw*.09f)*(.45f+.35f*Mathf.Sin(u*Mathf.PI)*Mathf.Sin(u*Mathf.PI));}
                samples[i]=Mathf.Clamp(value*Mathf.Min(1,Mathf.Min(i,n-1-i)/120f),-.9f,.9f);
            }var clip=AudioClip.Create(pulse?"Danger pulse":"Arena air",n,1,SampleRate,false);clip.SetData(samples,0);return clip;
        }
        public void StopWhisper(){if(!Ready)return;var whisper=Clip(Sfx.AbyssWhisper);foreach(var emitter in emitters)if(emitter.clip==whisper&&emitter.isPlaying)emitter.Stop();}
        // Original filtered breath/noise, contains no speech or melody.
        static AudioClip Whisper(){
            int n=SampleRate*2;var data=new float[n];float low=0,mid=0;var rng=new System.Random(18431);
            for(int i=0;i<n;i++){
                float u=i/(float)n,raw=(float)(rng.NextDouble()*2-1);
                low=Mathf.Lerp(low,raw,.035f);mid=Mathf.Lerp(mid,raw,.21f);
                float body=Mathf.Sin(Mathf.PI*u),breath=(.53f+.47f*Mathf.Sin(u*Mathf.PI*2+.4f));
                data[i]=Mathf.Clamp((mid-low)*body*body*breath*1.6f,-.8f,.8f);
            }
            var clip=AudioClip.Create("Abyss breath",n,1,SampleRate,false);clip.SetData(data,0);return clip;
        }
        public static Sfx FocusSound(FocusMode mode)=>mode==FocusMode.Lance?Sfx.LanceCrack:
            mode==FocusMode.Scythe?Sfx.ScytheRush:mode==FocusMode.EmberStar?Sfx.StarScatter:
            mode==FocusMode.StormOrb?Sfx.OrbThunder:Sfx.ShotgunShot;

        // One-shot transient, textured body and short tail. No gameplay RNG or per-shot synthesis.
        internal static float[] SpellSamples(Sfx kind){
            bool orb=kind==Sfx.OrbThunder,blade=kind==Sfx.ScytheRush,star=kind==Sfx.StarScatter;
            int n=(int)(SampleRate*(orb?.48:blade?.29:star?.19:.25));
            var samples=new float[n];
            var random=new System.Random(2719+(int)kind);
            double low=0,phase=0;
            for(int i=0;i<n;i++){
                double t=i/(double)SampleRate,u=i/(double)n;
                double noise=random.NextDouble()*2-1;
                low+=(noise-low)*(orb?.06:blade?.15:.34);
                double hz=orb?49+151*System.Math.Exp(-32*t):blade?180+820*u:
                    star?1280+1150*u:320+1630*System.Math.Exp(-29*t);
                phase+=2*System.Math.PI*hz/SampleRate;
                double wave=System.Math.Sin(phase),edge=noise-low;
                double body;
                if(orb)body=.48*wave+.2*System.Math.Sin(phase*1.52)+low*.75+edge*.35*System.Math.Exp(-52*t);
                else if(blade)body=(low*1.12+edge*.15+.22*wave)*System.Math.Sin(System.Math.PI*System.Math.Sqrt(u));
                else if(star)body=(.33*wave+.21*System.Math.Sin(phase*2.13)+.18*edge)*(.68+.32*System.Math.Cos(193*t));
                else body=.36*wave+.26*System.Math.Sin(phase*.21)+.53*edge*System.Math.Exp(-36*t);
                double envelope=System.Math.Min(1,t/.002)*(1-u)*(1-u);
                samples[i]=(float)System.Math.Max(-.92,System.Math.Min(.92,body*envelope));
            }
            return samples;
        }
        static AudioClip Generate(Sfx s)
        {
            if(s==Sfx.AbyssWhisper)return Whisper();
            if((int)s>=(int)Sfx.LanceCrack){
                var samples=SpellSamples(s);
                var shot=AudioClip.Create(s.ToString(),samples.Length,1,SampleRate,false);
                shot.SetData(samples,0);return shot;
            }
            // Single inharmonic bell impact, not a song. Synthesized once at initialization.
            if(s==Sfx.BellStrike){
                int count=SampleRate*2;var tone=new float[count];var rngBell=new System.Random(140);
                for(int i=0;i<count;i++){
                    float t=i/(float)SampleRate,attack=Mathf.Min(1,t/.004f),tail=Mathf.Min(1,(count-1-i)/240f);
                    float wave=.44f*Mathf.Sin(2*Mathf.PI*98*t)*Mathf.Exp(-2.2f*t)+.23f*Mathf.Sin(2*Mathf.PI*251*t)*Mathf.Exp(-3.1f*t)+.15f*Mathf.Sin(2*Mathf.PI*419*t)*Mathf.Exp(-4.3f*t)+.08f*(float)(rngBell.NextDouble()*2-1)*Mathf.Exp(-55*t);
                    tone[i]=Mathf.Clamp(wave*attack*tail,-.9f,.9f);
                }
                var bell=AudioClip.Create("Bronze resonance strike",count,1,SampleRate,false);bell.SetData(tone,0);return bell;
            }
            bool loop=s==Sfx.SkullLoop||s==Sfx.SquidLoop||s==Sfx.CentipedeLoop;
            float seconds=loop?1.2f:s==Sfx.LevelUpChord?.65f:s==Sfx.PlayerDeath?.8f:s==Sfx.BossCue?.78f:s==Sfx.Enrage?.92f:s==Sfx.SpawnBass?.5f:s==Sfx.ShotgunShot?.22f:s==Sfx.GemChime?.24f:s==Sfx.CriticalHit?.16f:.11f;
            int n=(int)(seconds*SampleRate);var data=new float[n];var rng=new System.Random(111+(int)s*913);
            float[] basis={440,112,620,960,54,170,380,92,820,330,56,94,58,76,210,47,83,1180};
            float freq=basis[(int)s],phase=0;
            for(int i=0;i<n;i++)
            {
                float t=i/(float)SampleRate,u=t/seconds;
                float env=loop?.35f+.24f*Mathf.Sin(2*Mathf.PI*2*t):Mathf.Min(1,t/.004f)*Mathf.Pow(1-u,2f);
                float hz=freq*(1f-(s==Sfx.GemChime||s==Sfx.HomingShot?-.7f:.57f)*u);
                phase+=2*Mathf.PI*hz/SampleRate;float sine=Mathf.Sin(phase),noise=(float)(rng.NextDouble()*2-1);
                float harmonic=Mathf.Sin(phase*2.013f)*.24f;
                float sample=s==Sfx.CriticalHit?(.38f*sine+.31f*Mathf.Sin(phase*1.63f)*Mathf.Exp(-u*2f)+.23f*noise*Mathf.Exp(-u*8f)):s==Sfx.Enrage?(.52f*sine+.24f*Mathf.Sin(phase*1.414f)+.18f*noise):s==Sfx.BossCue?(.62f*sine+.24f*Mathf.Sin(phase*.51f)+.12f*noise): (s==Sfx.ShotgunShot||s==Sfx.SprayShot||s==Sfx.EnemyDeath||s==Sfx.EnemyHit)?(.54f*noise+.38f*sine):
                    s==Sfx.LevelUpChord?(.41f*Mathf.Sin(phase)+.27f*Mathf.Sin(phase*1.25f)+.22f*Mathf.Sin(phase*1.5f)):(.54f*sine+harmonic+.09f*noise);
                if(loop)env*=Mathf.Min(1,Mathf.Min(t,seconds-t)/.035f);
                data[i]=Mathf.Clamp(sample*env*.78f,-.95f,.95f);
            }
            var clip=AudioClip.Create(s.ToString(),n,1,SampleRate,false);clip.SetData(data,0);return clip;
        }
        void OnDestroy(){for(int i=0;i<clips.Length;i++)if(clips[i])Destroy(clips[i]);if(windClip)Destroy(windClip);if(heartbeatClip)Destroy(heartbeatClip);}
    }
}
