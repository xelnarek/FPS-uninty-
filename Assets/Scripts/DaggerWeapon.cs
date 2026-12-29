using UnityEngine;

namespace EmberArena
{
    public sealed class DaggerWeapon : MonoBehaviour
    {
        GameLoopManager game;
        PlayerController player;
        Light handLight;
        Material handMaterial;
        Renderer crystalRenderer;
        Transform flare;
        readonly Transform[] blades=new Transform[3];
        GameObject ring,castRing;Renderer castRenderer;float castPulse;
        float holdTime,carry,quiet,modeCooldown,recoil;
        bool previous,spraying;
        int lastLevel;
        Vector3 handRest;
        public bool Firing { get; private set; } public bool CastVisible=>castRing&&castRing.activeSelf;public float FocusReady=>Mode==FocusMode.Daggers?1:Mathf.Clamp01(1-modeCooldown/FocusRules.Interval(Mode));
        public FocusMode Mode{get;private set;}
        public string ModeName=>Mode==FocusMode.Lance?"LANCA PUSTKI":Mode==FocusMode.Scythe?"SIERP ŻNIWIARZA":Mode==FocusMode.EmberStar?"GWIAZDA POPIOŁU":Mode==FocusMode.StormOrb?"OKO BURZY":"SZTYLETY";
        public void CycleMode()=>SelectMode(FocusRules.Next(Mode,game.Rules.Level));
        public bool SelectMode(FocusMode value){if(!FocusRules.Unlocked(value,game.Rules.Level))return false;if(Mode==value)return true;Mode=value;holdTime=carry=0;previous=spraying=false;modeCooldown=Mathf.Max(modeCooldown,.18f);ApplyLevel();return true;}
        public bool AttractGems => ArenaRules.Magnet(Firing,quiet,game.Playing);
        public void Setup(GameLoopManager manager,PlayerController owner,RetroAssets assets)
        {
            game=manager;player=owner;handRest=player.Hand.localPosition;
            handMaterial=assets.Surface(new Color(.82f,.12f,.06f),new Color(2.4f,.12f,.035f));
            var crystal=assets.MeshObject(player.Hand,"Focus crystal",assets.Gem,handMaterial,new Vector3(0,.11f,.05f));crystal.transform.localScale=Vector3.one*.36f;crystalRenderer=crystal.GetComponent<Renderer>();
            ring=assets.MeshObject(player.Hand,"Focusing halo",assets.Gem,handMaterial,new Vector3(0,.12f,.06f));ring.transform.localScale=new Vector3(.52f,.055f,.52f);
            castRing=assets.MeshObject(player.Hand,"Transient spell aperture",assets.IrisRim,assets.ProjectileEmber,new Vector3(0,.085f,.30f));castRing.transform.localRotation=Quaternion.Euler(-90,0,0);castRenderer=castRing.GetComponent<Renderer>();castRing.SetActive(false);handLight=RetroAssets.Glow(player.Hand,new Color(1,.15f,.05f),6,1.7f);
            flare=assets.MeshObject(castRing.transform,"Ślad zapłonu",assets.ImpactStar,assets.ProjectileCore,Vector3.zero).transform;
            flare.localRotation=Quaternion.Euler(90,0,0);
            for(int i=0;i<3;i++){
                var blade=assets.MeshObject(player.Hand,"Pióro rękawicy",assets.Dagger,assets.Metal,Vector3.zero);
                blades[i]=blade.transform;
            }
            ResetWeapon();
        }
        public void ResetWeapon(){Mode=FocusMode.Daggers;holdTime=carry=quiet=modeCooldown=recoil=castPulse=0;if(castRing)castRing.SetActive(false);previous=spraying=Firing=false;lastLevel=0;ApplyLevel();}
        void ApplyLevel()
        {
            lastLevel=game.Rules.Level;
            Color color=lastLevel==1?new Color(1,.17f,.07f):lastLevel==2?new Color(1,.54f,.08f):lastLevel==3?new Color(.65f,.2f,1):new Color(.23f,.95f,1);
            if(Mode==FocusMode.Lance)color=new Color(.18f,.72f,1f);else if(Mode==FocusMode.Scythe)color=new Color(.25f,1f,.42f);else if(Mode==FocusMode.EmberStar)color=new Color(1f,.75f,.08f);else if(Mode==FocusMode.StormOrb)color=new Color(.76f,.40f,1f);
            if(handMaterial.HasProperty("_Color"))handMaterial.color=color;if(handMaterial.HasProperty("_EmissionColor"))handMaterial.SetColor("_EmissionColor",color*(1.7f+lastLevel*.4f));
            handLight.color=color;handLight.intensity=1.35f+lastLevel*.34f;handLight.range=5+lastLevel;
            ring.SetActive(lastLevel>=2);ring.transform.localScale=new Vector3(.42f+lastLevel*.06f,.055f,.42f+lastLevel*.06f);
        }
        public void Tick(float dt,bool fire,bool homing)
        {
            if(lastLevel!=game.Rules.Level)ApplyLevel();
            quiet=Mathf.Max(0,quiet-dt);
            bool homingActive=homing&&game.Rules.HomingReady;Firing=fire||homingActive;recoil=Mathf.MoveTowards(recoil,0,dt*6.5f);
            modeCooldown=Mathf.Max(0,modeCooldown-dt*game.Relics.FireRate);
            if(Mode!=FocusMode.Daggers){
                if(fire){quiet=.18f;if(modeCooldown<=0){CastFocus();modeCooldown=FocusRules.Interval(Mode);}}
                previous=false;spraying=false;holdTime=carry=0;
            }
            else if(fire)
            {
                quiet=.22f;if(!previous){holdTime=0;carry=0;spraying=false;Shoot(false,false,0);recoil=.72f;Pulse();game.Audio.Play(Sfx.SprayShot,player.transform.position,.4f,.94f,true);game.Pool.Sparks(player.View.transform.position+player.View.transform.forward*.85f,2);}
                holdTime+=dt;
                if(holdTime>=.11f){spraying=true;carry+=dt*game.Rules.SprayRate*game.Relics.FireRate;int n=Mathf.Min((int)carry,8);carry-=n;for(int i=0;i<n;i++)Shoot(false,false,i);if(n>0){if(castPulse<=0)Pulse();recoil=Mathf.Max(recoil,.37f);game.Audio.Play(Sfx.SprayShot,player.transform.position,.3f,Random.Range(.90f,1.12f),true);if((Time.frameCount&3)==0)game.Pool.Sparks(player.View.transform.position+player.View.transform.forward*.9f,1);}}
            }
            if(Mode==FocusMode.Daggers&&!fire&&previous&&!spraying){Burst();quiet=.25f;}
            if(homingActive)
            {
                game.HomingAccumulator+=dt*10f*game.Relics.FireRate;while(game.HomingAccumulator>=1f){game.HomingAccumulator-=1f;if(!game.Rules.SpendHoming())break;quiet=.2f;Shoot(true,false,0);Pulse();game.Audio.Play(Sfx.HomingShot,player.transform.position,.5f,1f,true);}
            }
            else game.HomingAccumulator=0;
            previous=Mode==FocusMode.Daggers&&fire;
            if(ring.activeSelf)ring.transform.Rotate(0,(game.Score.Overdrive?180:90)*dt,0);
            float flash=player.ReduceMotion?0:Mathf.Clamp01(castPulse/.16f);
            handLight.intensity=1.35f+lastLevel*.34f+flash*flash*1.6f;
            castPulse=Mathf.Max(0,castPulse-dt);if(castRing.activeSelf!=(castPulse>0))castRing.SetActive(castPulse>0);if(castRing.activeSelf){float outwards=1-castPulse/.16f;float size=.09f+outwards*.19f;castRing.transform.localScale=new Vector3(size,.16f,Mode==FocusMode.Lance?size*.72f:size);castRing.transform.localPosition=new Vector3(0,.085f,.25f+outwards*.22f);}
            if(castRing.activeSelf){
                float t=castPulse/.16f;
                flare.localScale=Vector3.one*t*(player.ReduceMotion?.48f:1.18f);
                flare.localRotation=Quaternion.Euler(90,t*56,0);
            }
            for(int i=0;i<3;i++){
                float fan=Mode==FocusMode.Scythe?66:Mode==FocusMode.Lance?10:Mode==FocusMode.EmberStar?42:Mode==FocusMode.StormOrb?85:29;
                var turn=Quaternion.Euler(0,0,(i-1)*fan);
                blades[i].localPosition=new Vector3(0,.044f,.058f)+turn*Vector3.up*(.091f+recoil*.024f);
                blades[i].localRotation=turn*Quaternion.Euler(58-24*recoil,0,0);
                blades[i].localScale=new Vector3(.20f,Mode==FocusMode.Lance&&i==1?.59f:.29f,.19f);
            }
            player.Hand.localPosition=Vector3.Lerp(player.Hand.localPosition,handRest+new Vector3(0,recoil*.022f,-recoil*.075f),Mathf.Min(1,dt*18));player.PoseHand(dt,Firing,recoil);
        }
        void Pulse(){
            castPulse=.16f;
            var a=game.Assets;
            castRenderer.sharedMaterial=game.Score.Overdrive?a.ProjectileAmber:
                Mode==FocusMode.Lance||Mode==FocusMode.Daggers&&lastLevel==4?a.ProjectileCyan:
                Mode==FocusMode.Scythe?a.ProjectileGreen:Mode==FocusMode.EmberStar?a.ProjectileAmber:Mode==FocusMode.StormOrb?a.ProjectileViolet:lastLevel==3?a.ProjectileViolet:lastLevel==2?a.ProjectileAmber:a.ProjectileEmber;
        }
        void CastFocus()
        {
            Transform camera=player.View.transform;int count=FocusRules.Count(Mode);
            // Distinct fictional spell forms. Neither changes the original dagger tiers or homing charges.
            for(int i=0;i<count;i++){
                float angle=count==1?0:Mathf.Lerp(-24,24,i/(float)(count-1));
                Vector3 dir;
                if(Mode==FocusMode.EmberStar){
                    // Four rays form a cross around the center, not another horizontal fan.
                    float radians=i*Mathf.PI*.5f;
                    dir=(camera.forward+(camera.right*Mathf.Cos(radians)+camera.up*Mathf.Sin(radians))*.09f).normalized;
                }else dir=Quaternion.AngleAxis(angle,camera.up)*camera.forward;
                game.Pool.SpawnDagger(camera.position+dir*.65f,dir,false,FocusRules.Strength(Mode),i==0,Mode);
            }
            recoil=1;Pulse();game.Audio.Play(Mode==FocusMode.StormOrb||Mode==FocusMode.Lance?Sfx.HomingShot:Sfx.ShotgunShot,player.transform.position,.7f,Mode==FocusMode.StormOrb?.56f:Mode==FocusMode.EmberStar?1.35f:Mode==FocusMode.Lance?.8f:1.04f,true);
            game.Pool.Sparks(camera.position+camera.forward*1.3f,Mode==FocusMode.Lance?4:9);player.Kick(Mode==FocusMode.Lance?1.2f:.9f);
        }
        void Burst()
        {
            for(int i=0;i<MotionRules.TapBurstRemaining(game.Rules.BurstCount);i++)Shoot(false,true,i);recoil=1;Pulse();
            game.Audio.Play(Sfx.ShotgunShot,player.transform.position,.86f,1,true);player.Kick(1.4f);game.Pool.Sparks(player.View.transform.position+player.View.transform.forward*1.35f,8);
            player.DaggerJump(player.View.transform.forward);game.Pool.RepelGems(player.View.transform.position,player.View.transform.forward);
        }
        void Shoot(bool homing,bool burst,int index)
        {
            Transform camera=player.View.transform;Vector3 dir=camera.forward;
            float spread=(homing?.02f:burst?.25f:.038f)*game.Relics.AccuracyMultiplier;
            Vector2 r=ArenaRandomVectors.InsideUnitCircle(game.Random)*spread;dir=(dir+camera.right*r.x+camera.up*r.y).normalized;
            game.Pool.SpawnDagger(camera.position+dir*.65f,dir,homing,burst?1.7f:1f,index%5==0||homing);
        }
    }
}
