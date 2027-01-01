using UnityEngine;

namespace EmberArena
{
    // One visible cache at a time; the held weapon is run-local and expires cleanly.
    public sealed class WeaponDropSystem : MonoBehaviour
    {
        GameLoopManager game;
        RetroAssets assets;
        ArenaRandom random;
        Transform pickupRoot,pickupHalo;
        readonly GameObject[] pickupItems=new GameObject[3];
        DropWeaponKind pickupKind,lastDrop;
        Vector3 pickupOrigin;
        float pickupAge,pickupLifetime,activeRemaining,lastDropGameTime;
        int killsSinceDrop,bossesSinceDrop;
        bool hasDroppedThisRun;

        public DropWeaponKind ActiveWeapon { get; private set; }
        public bool HasActiveWeapon=>WeaponDropRules.Valid(ActiveWeapon)&&activeRemaining>0;
        public float Remaining=>HasActiveWeapon?activeRemaining:0;
        public bool PickupVisible=>pickupKind!=DropWeaponKind.None&&pickupRoot&&pickupRoot.gameObject.activeSelf;
        public string HudLabel=>HasActiveWeapon?WeaponDropRules.Name(ActiveWeapon)+"  /  "+Mathf.CeilToInt(activeRemaining)+"s":"";
        public int DisplayId=>HasActiveWeapon?500+(int)ActiveWeapon*100+Mathf.CeilToInt(activeRemaining):0;

        public void Setup(GameLoopManager owner,RetroAssets style)
        {
            game=owner;assets=style;random=new ArenaRandom(game.Random.Seed^0x57454150);
            pickupRoot=new GameObject("Rare weapon cache").transform;
            pickupRoot.SetParent(transform,false);
            var halo=assets.MeshObject(pickupRoot,"Cache floor seal",assets.Ring,assets.ProjectileCore,Vector3.zero).transform;
            halo.localScale=Vector3.one*1.35f;pickupHalo=halo;
            for(int i=0;i<3;i++)
            {
                var kind=(DropWeaponKind)(i+1);
                var item=new GameObject(WeaponDropRules.Name(kind));item.transform.SetParent(pickupRoot,false);
                var material=WeaponDropArt.ProjectileMaterial(assets,kind);
                var model=assets.MeshObject(item.transform,"Forged weapon core",WeaponDropArt.ProjectileMesh(assets,kind),material,new Vector3(0,.27f,0)).transform;
                float scale=kind==DropWeaponKind.GravityMaul?.64f:.50f;
                model.localScale=Vector3.one*scale;
                var crown=assets.MeshObject(item.transform,"Weapon cache crown",assets.IrisRim,material,new Vector3(0,.30f,0)).transform;
                crown.localScale=new Vector3(.82f,.42f,.82f);
                item.SetActive(false);pickupItems[i]=item;
            }
            pickupRoot.gameObject.SetActive(false);
            hasDroppedThisRun=false;lastDropGameTime=0;
            ActiveWeapon=DropWeaponKind.None;
            game.Player.Weapon.SetDropWeaponVisual(DropWeaponKind.None);
        }

        // Called only when a real enemy dies. No kill is invented by a visual or phantom.
        public void RegisterKill(Vector3 position,bool boss)
        {
            if(game==null||!game.Playing)return;
            // Keep combat progress during a visible cache or temporary weapon.
            // Eligibility is checked only after the current pickup/weapon is gone.
            killsSinceDrop++;
            if(boss)bossesSinceDrop++;
            if(HasActiveWeapon||PickupVisible)return;
            bool campaign=game.Campaign!=null;
            float secondsSinceDrop=hasDroppedThisRun?game.GameTime-lastDropGameTime:0f;
            if(!WeaponDropRules.Due(killsSinceDrop,bossesSinceDrop,hasDroppedThisRun,secondsSinceDrop,campaign))return;
            var kind=WeaponDropRules.Choose(random.Range(0,10000),lastDrop);
            SpawnPickup(position,kind);
            killsSinceDrop=0;bossesSinceDrop=0;
        }

        void SpawnPickup(Vector3 position,DropWeaponKind kind)
        {
            if(!WeaponDropRules.Valid(kind))return;
            pickupKind=kind;pickupOrigin=position;pickupAge=0;pickupLifetime=WeaponDropRules.PickupSeconds;
            hasDroppedThisRun=true;lastDropGameTime=game.GameTime;
            for(int i=0;i<pickupItems.Length;i++)pickupItems[i].SetActive(i==(int)kind-1);
            pickupRoot.position=position+Vector3.up*.85f;pickupRoot.rotation=Quaternion.identity;
            pickupRoot.gameObject.SetActive(true);
            game.Audio.Play(Sfx.GemChime,position,.45f,1.42f,true);
        }

        void Update()
        {
            if(game==null||!game.Playing)return;
            float dt=Time.deltaTime;
            if(HasActiveWeapon)
            {
                activeRemaining=Mathf.Max(0,activeRemaining-dt);
                if(activeRemaining<=0)SetActiveWeapon(DropWeaponKind.None);
            }
            if(!PickupVisible)return;
            pickupAge+=dt;pickupLifetime-=dt;
            if(pickupLifetime<=0){ClearPickup();return;}
            pickupRoot.position=pickupOrigin+Vector3.up*(.86f+Mathf.Sin(pickupAge*3.8f)*.13f);
            pickupRoot.Rotate(Vector3.up,78f*dt,Space.World);
            if(pickupHalo)
            {
                float pulse=1+Mathf.Sin(pickupAge*5.2f)*.07f;
                pickupHalo.localScale=Vector3.one*(1.28f*pulse);
            }
            if((game.Player.transform.position-pickupRoot.position).sqrMagnitude<=
                WeaponDropRules.PickupRadius*WeaponDropRules.PickupRadius)
                CollectPickup();
        }

        void CollectPickup()
        {
            var picked=pickupKind;
            Vector3 position=pickupRoot.position;
            ClearPickup();
            if(!WeaponDropRules.Valid(picked))return;
            SetActiveWeapon(picked);
            activeRemaining=WeaponDropRules.ActiveSeconds;
            game.Pool.Impact(position,WeaponDropArt.ProjectileMaterial(assets,picked),
                WeaponDropRules.ImpactScale(picked),true,false,WeaponDropRules.ProjectileForm(picked));
            game.Pool.FormSparks(position,Application.isMobilePlatform?4:8,WeaponDropRules.ProjectileForm(picked));
            game.Audio.Play(Sfx.LevelUpChord,position,.74f,1.18f,true);
        }

        void SetActiveWeapon(DropWeaponKind kind)
        {
            ActiveWeapon=kind;
            if(kind==DropWeaponKind.None)activeRemaining=0;
            else lastDrop=kind;
            if(game&&game.Player&&game.Player.Weapon)game.Player.Weapon.SetDropWeaponVisual(kind);
        }

        void ClearPickup()
        {
            pickupKind=DropWeaponKind.None;
            if(pickupRoot)pickupRoot.gameObject.SetActive(false);
            for(int i=0;i<pickupItems.Length;i++)if(pickupItems[i])pickupItems[i].SetActive(false);
        }

        public void Reset()
        {
            ClearPickup();SetActiveWeapon(DropWeaponKind.None);
            killsSinceDrop=0;bossesSinceDrop=0;lastDrop=DropWeaponKind.None;
            pickupAge=pickupLifetime=activeRemaining=lastDropGameTime=0;
            hasDroppedThisRun=false;
            if(random!=null&&game!=null&&game.Random!=null)random.Reseed(game.Random.Seed^0x57454150);
        }
    }
}
