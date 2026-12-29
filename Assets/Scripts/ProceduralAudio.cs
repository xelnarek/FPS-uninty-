using UnityEngine;

namespace EmberArena
{
    public enum Sfx { SprayShot,ShotgunShot,HomingShot,GemChime,SpawnBass,EnemyHit,EnemyDeflect,EnemyDeath,HitTick,LevelUpChord,PlayerDeath,SkullLoop,SquidLoop,CentipedeLoop,SpiderHop,BossCue }
    [DefaultExecutionOrder(-100)]
    public sealed class ProceduralAudio : MonoBehaviour
    {
        readonly AudioClip[] clips=new AudioClip[16];
        const int SampleRate=24000;
        AudioSource[] emitters;int next;float lastSpawn=-10;public bool CriticalPlaying=>Ready&&emitters[30].isPlaying;public bool Ready { get; private set; }
        public AudioClip Clip(Sfx kind)=>clips[(int)kind];
        public void Init()
        {
            if(Ready)return;
            for(int i=0;i<clips.Length;i++)clips[i]=Generate((Sfx)i);
            emitters=new AudioSource[32];
            for(int i=0;i<emitters.Length;i++){var o=new GameObject("SFX channel");o.transform.SetParent(transform,false);var a=o.AddComponent<AudioSource>();a.playOnAwake=false;a.spatialBlend=1;a.rolloffMode=AudioRolloffMode.Logarithmic;a.minDistance=2;a.maxDistance=32;emitters[i]=a;}
            Ready=true;
        }
        public void Play(Sfx kind,Vector3 position,float volume=1,float pitch=1,bool local=false)
        {
            if(!Ready)return;
            int index;
            if(kind==Sfx.BossCue)index=30;
            else if(kind==Sfx.LevelUpChord||kind==Sfx.PlayerDeath)index=31;
            else {index=next++%30;for(int i=0;i<30;i++){int candidate=(index+i)%30;if(!emitters[candidate].isPlaying){index=candidate;break;}}}
            AudioSource a=emitters[index];a.Stop();a.transform.position=position;a.spatialBlend=local?0:1;a.clip=Clip(kind);a.volume=Mathf.Clamp01(volume);a.pitch=pitch;a.Play();
        }
        public void PlaySpawn(Vector3 position,bool boss){if(boss){Play(Sfx.BossCue,position,.95f,1);return;}if(Time.unscaledTime-lastSpawn<.15f)return;lastSpawn=Time.unscaledTime;Play(Sfx.SpawnBass,position,.4f);}
        public void ResetAudio(){lastSpawn=-10;if(!Ready)return;for(int i=0;i<emitters.Length;i++)emitters[i].Stop();}
        static AudioClip Generate(Sfx s)
        {
            bool loop=s==Sfx.SkullLoop||s==Sfx.SquidLoop||s==Sfx.CentipedeLoop;
            float seconds=loop?1.2f:s==Sfx.LevelUpChord?.65f:s==Sfx.PlayerDeath?.8f:s==Sfx.BossCue?.78f:s==Sfx.SpawnBass?.5f:s==Sfx.ShotgunShot?.22f:s==Sfx.GemChime?.24f:.11f;
            int n=(int)(seconds*SampleRate);var data=new float[n];var rng=new System.Random(111+(int)s*913);
            float[] basis={440,112,620,960,54,170,380,92,820,330,56,94,58,76,210,47};
            float freq=basis[(int)s],phase=0;
            for(int i=0;i<n;i++)
            {
                float t=i/(float)SampleRate,u=t/seconds;
                float env=loop?.35f+.24f*Mathf.Sin(2*Mathf.PI*2*t):Mathf.Min(1,t/.004f)*Mathf.Pow(1-u,2f);
                float hz=freq*(1f-(s==Sfx.GemChime||s==Sfx.HomingShot?-.7f:.57f)*u);
                phase+=2*Mathf.PI*hz/SampleRate;float sine=Mathf.Sin(phase),noise=(float)(rng.NextDouble()*2-1);
                float harmonic=Mathf.Sin(phase*2.013f)*.24f;
                float sample=s==Sfx.BossCue?(.62f*sine+.24f*Mathf.Sin(phase*.51f)+.12f*noise): (s==Sfx.ShotgunShot||s==Sfx.SprayShot||s==Sfx.EnemyDeath||s==Sfx.EnemyHit)?(.54f*noise+.38f*sine):
                    s==Sfx.LevelUpChord?(.41f*Mathf.Sin(phase)+.27f*Mathf.Sin(phase*1.25f)+.22f*Mathf.Sin(phase*1.5f)):(.54f*sine+harmonic+.09f*noise);
                if(loop)env*=Mathf.Min(1,Mathf.Min(t,seconds-t)/.035f);
                data[i]=Mathf.Clamp(sample*env*.78f,-.95f,.95f);
            }
            var clip=AudioClip.Create(s.ToString(),n,1,SampleRate,false);clip.SetData(data,0);return clip;
        }
        void OnDestroy(){for(int i=0;i<clips.Length;i++)if(clips[i])Destroy(clips[i]);}
    }
}
