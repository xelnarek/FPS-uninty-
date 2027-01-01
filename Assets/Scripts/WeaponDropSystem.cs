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
        float pickupAge,pickupLifetime,activeRemaining;
        int killsSinceDrop,bossesSinceDrop,nextCadence;bool smokeFixture;

        public DropWeaponKind ActiveWeapon { get; private set; }
        public bool HasActiveWeapon=>WeaponDropRules.Valid(ActiveWeapon)&&activeRemaining>0;
        public float Remaining=>HasActiveWeapon?activeRemaining:0;
        public bool PickupVisible=>pickupKind!=DropWeaponKind.None&&pickupRoot&&pickupRoot.gameObject.activeSelf;
        // A spawned cache is an announced reward, not a concealed enemy.
        public bool TryCachePosition(out Vector3 position){position=PickupVisible?pickupOrigin:Vector3.zero;return PickupVisible;}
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
            nextCadence=WeaponDropRules.Cadence(random.Range(0,10000));
            ActiveWeapon=DropWeaponKind.None;
            game.Player.Weapon.SetDropWeaponVisual(DropWeaponKind.None);
        }

        // Called only when a real enemy dies. No kill is invented by a visual or phantom.
        public void RegisterKill(Vector3 position,bool boss)
        {
            if(game==null||!game.Playing||HasActiveWeapon||PickupVisible||game.SmokeMode&&!smokeFixture)return;
            killsSinceDrop++;
            if(boss)bossesSinceDrop++;
            if(!WeaponDropRules.Due(killsSinceDrop,nextCadence,bossesSinceDrop))return;
            var kind=WeaponDropRules.Choose(random.Range(0,10000),lastDrop);
            SpawnPickup(position,kind);
            killsSinceDrop=0;bossesSinceDrop=0;
            nextCadence=WeaponDropRules.Cadence(random.Range(0,10000));
        }

        void SpawnPickup(Vector3 position,DropWeaponKind kind)
        {
            if(!WeaponDropRules.Valid(kind))return;
            float x=position.x,z=position.z;game.ClampArena(ref x,ref z);
            position=new Vector3(x,game.ArenaGround(x,z),z);
            pickupKind=kind;lastDrop=kind;pickupOrigin=position;pickupAge=0;pickupLifetime=WeaponDropRules.PickupSeconds;
            for(int i=0;i<pickupItems.Length;i++)pickupItems[i].SetActive(i==(int)kind-1);
            pickupRoot.position=position+Vector3.up*.85f;pickupRoot.rotation=Quaternion.identity;
            pickupRoot.gameObject.SetActive(true);
            game.Audio.Play(Sfx.GemChime,position,.45f,1.42f,true);
        }

        public void Tick(float dt)
        {
            if(game==null||!game.Playing||dt<=0||float.IsNaN(dt)||float.IsInfinity(dt))return;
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
            activeRemaining=WeaponDropRules.ActiveSeconds;
            SetActiveWeapon(picked);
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

        public void CancelPickup()=>ClearPickup();
        void ClearPickup()
        {
            pickupKind=DropWeaponKind.None;
            if(pickupRoot)pickupRoot.gameObject.SetActive(false);
            for(int i=0;i<pickupItems.Length;i++)if(pickupItems[i])pickupItems[i].SetActive(false);
        }

        // Fixture uses actual armed pooled kills for cadence, the normal pickup
        // distance check, both live casts for each relic and real expiry.
        public bool VerifySmokeLifecycle(System.Action<DropWeaponKind> capture,System.Func<bool,Vector3,bool> mapCheck)
        {
            if(!game.SmokeMode||!game.Playing)return false;
            smokeFixture=true;try{
            game.Pool.ResetAll();Reset();game.Player.ResetPlayer();game.Player.Weapon.ResetWeapon();
            Vector3 start=game.Player.transform.position;
            int firstKills=game.Score.Kills;
            for(int i=0;i<12&&!PickupVisible;i++){
                var position=start+new Vector3(0,1.3f,7);
                if(!game.Pool.SpawnEnemy(EnemyKind.SkullI,position))return false;
                var e=game.Pool.EnemyForTacticalMap(0);
                for(int j=0;j<35&&e&&!e.Armed;j++){e.transform.position=position;e.Tick(.05f);}
                if(!e||!e.Armed)return false;
                e.transform.position=position;e.WeaponHit(FocusMode.Daggers,1000,null,e.Aim);
                if(e.Active)return false;
            }
            if(!PickupVisible||game.Score.Kills-firstKills<8||game.Score.Kills-firstKills>12||
               Mathf.Abs(pickupOrigin.y-game.ArenaGround(pickupOrigin.x,pickupOrigin.z))>.001f)return false;
            if(mapCheck==null||!mapCheck(true,pickupOrigin))return false;
            game.Player.Body.enabled=false;game.Player.transform.position=pickupOrigin+Vector3.up*.03f;game.Player.Body.enabled=true;
            Physics.SyncTransforms();Tick(.016f);
            if(!HasActiveWeapon||PickupVisible||!mapCheck(false,pickupOrigin))return false;
            bool valid=true;
            for(int i=1;i<=3;i++){
                var variant=(DropWeaponKind)i;
                game.Pool.ResetAll();Reset();game.Player.ResetPlayer();game.Player.Weapon.ResetWeapon();
                SpawnPickup(game.Player.transform.position,variant);Tick(.016f);
                valid&=HasActiveWeapon&&ActiveWeapon==variant&&!PickupVisible;
                game.Player.Weapon.Tick(.2f,true,false);
                valid&=game.Pool.VerifySmokeDropProjectiles(variant,1);
                int charge=game.Rules.Charges;game.Player.Weapon.Tick(.016f,false,true);
                int count=1+WeaponDropRules.AlternateCount(variant);
                valid&=game.Rules.Charges==charge-1&&game.Pool.VerifySmokeDropProjectiles(variant,count);
                capture?.Invoke(variant);
                Tick(WeaponDropRules.ActiveSeconds+.01f);
                valid&=!HasActiveWeapon&&!game.Player.Weapon.DropWeaponActive&&game.Pool.VerifySmokeDropProjectiles(variant,count);
            }
            game.Pool.ResetAll();Reset();game.Player.ResetPlayer();game.Player.Weapon.ResetWeapon();
            // A cache out of reach disappears when its world timer runs out.
            SpawnPickup(game.Player.transform.position+Vector3.forward*7,DropWeaponKind.RiftRepeater);
            valid&=mapCheck(true,pickupOrigin);Tick(WeaponDropRules.PickupSeconds+.01f);
            valid&=!PickupVisible&&mapCheck(false,pickupOrigin);Reset();
            return valid;
            }finally{smokeFixture=false;}
        }

        public void Reset()
        {
            ClearPickup();SetActiveWeapon(DropWeaponKind.None);
            killsSinceDrop=0;bossesSinceDrop=0;lastDrop=DropWeaponKind.None;
            pickupAge=pickupLifetime=activeRemaining=0;
            if(random!=null&&game!=null&&game.Random!=null)random.Reseed(game.Random.Seed^0x57454150);
            nextCadence=WeaponDropRules.Cadence(random!=null?random.Range(0,10000):0);
        }
    }
}
