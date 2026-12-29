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
        GameObject ring;
        float holdTime,carry,quiet;
        bool previous,spraying;
        int lastLevel;
        Vector3 handRest;
        public bool Firing { get; private set; }
        public bool AttractGems => ArenaRules.Magnet(Firing,quiet,game.Playing);
        public void Setup(GameLoopManager manager,PlayerController owner,RetroAssets assets)
        {
            game=manager;player=owner;handRest=player.Hand.localPosition;
            handMaterial=assets.Surface(new Color(.82f,.12f,.06f),new Color(2.4f,.12f,.035f));
            var crystal=assets.MeshObject(player.Hand,"Focus crystal",assets.Gem,handMaterial,new Vector3(0,.11f,.05f));crystal.transform.localScale=Vector3.one*.36f;crystalRenderer=crystal.GetComponent<Renderer>();
            ring=assets.MeshObject(player.Hand,"Focusing halo",assets.Gem,handMaterial,new Vector3(0,.12f,.06f));ring.transform.localScale=new Vector3(.52f,.055f,.52f);
            handLight=RetroAssets.Glow(player.Hand,new Color(1,.15f,.05f),6,1.7f);
            ResetWeapon();
        }
        public void ResetWeapon(){holdTime=carry=quiet=0;previous=spraying=Firing=false;lastLevel=0;ApplyLevel();}
        void ApplyLevel()
        {
            lastLevel=game.Rules.Level;
            Color color=lastLevel==1?new Color(1,.17f,.07f):lastLevel==2?new Color(1,.54f,.08f):lastLevel==3?new Color(.65f,.2f,1):new Color(.23f,.95f,1);
            if(handMaterial.HasProperty("_Color"))handMaterial.color=color;if(handMaterial.HasProperty("_EmissionColor"))handMaterial.SetColor("_EmissionColor",color*(1.7f+lastLevel*.4f));
            handLight.color=color;handLight.intensity=1.35f+lastLevel*.34f;handLight.range=5+lastLevel;
            ring.SetActive(lastLevel>=2);ring.transform.localScale=new Vector3(.42f+lastLevel*.06f,.055f,.42f+lastLevel*.06f);
        }
        public void Tick(float dt,bool fire,bool homing)
        {
            if(lastLevel!=game.Rules.Level)ApplyLevel();
            quiet=Mathf.Max(0,quiet-dt);
            Firing=fire||homing;
            if(fire)
            {
                quiet=.18f;if(!previous){holdTime=0;carry=0;spraying=false;}
                holdTime+=dt;
                if(holdTime>=.11f){spraying=true;carry+=dt*game.Rules.SprayRate;int n=Mathf.Min((int)carry,8);carry-=n;for(int i=0;i<n;i++)Shoot(false,false,i);if(n>0){game.Audio.Play(Sfx.SprayShot,player.transform.position,.3f,Random.Range(.90f,1.12f),true);if((Time.frameCount&3)==0)game.Pool.Sparks(player.View.transform.position+player.View.transform.forward*.9f,1);}}
            }
            if(!fire&&previous&&!spraying){Burst();quiet=.25f;}
            if(homing&&game.Rules.HomingEnabled&&game.Rules.Charges>0)
            {
                quiet=.2f;game.HomingAccumulator+=dt*10f;while(game.HomingAccumulator>=1f){game.HomingAccumulator-=1f;if(!game.Rules.SpendHoming())break;Shoot(true,false,0);game.Audio.Play(Sfx.HomingShot,player.transform.position,.5f,1f,true);}
            }
            else game.HomingAccumulator=0;
            previous=fire;
            if(ring.activeSelf)ring.transform.Rotate(0,90*dt,0);
            player.Hand.localPosition=Vector3.Lerp(player.Hand.localPosition,handRest+(Firing?new Vector3(0,.025f,-.065f):Vector3.zero),Mathf.Min(1,dt*13));
        }
        void Burst()
        {
            for(int i=0;i<game.Rules.BurstCount;i++)Shoot(false,true,i);
            game.Audio.Play(Sfx.ShotgunShot,player.transform.position,.86f,1,true);player.Kick(1.4f);game.Pool.Sparks(player.View.transform.position+player.View.transform.forward*1.35f,8);
            player.DaggerJump(player.View.transform.forward);game.Pool.RepelGems(player.View.transform.position,player.View.transform.forward);
        }
        void Shoot(bool homing,bool burst,int index)
        {
            Transform camera=player.View.transform;Vector3 dir=camera.forward;
            float spread=(homing?.02f:burst?.25f:.038f)*game.Relics.AccuracyMultiplier;
            Vector2 r=Random.insideUnitCircle*spread;dir=(dir+camera.right*r.x+camera.up*r.y).normalized;
            game.Pool.SpawnDagger(camera.position+camera.forward*.65f,dir,homing,burst?1.7f:1f,index%5==0||homing);
        }
    }
}
