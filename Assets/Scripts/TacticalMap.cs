using UnityEngine;
using UnityEngine.UI;
namespace EmberArena
{
    // North-up arena map. One cached atlas + fixed icons; no extra camera,
    // render texture, scene objects, dynamic strings, or per-tick allocations.
    public sealed class TacticalMap:MonoBehaviour
    {
        GameLoopManager game;RectTransform area;Image player,cache;readonly Image[] targets=new Image[TacticalMapRules.EnemyMarkerCap],goals=new Image[3];
        readonly Vector3[] points=new Vector3[TacticalMapRules.EnemyMarkerCap];readonly float[] distances=new float[TacticalMapRules.EnemyMarkerCap];readonly byte[] roles=new byte[TacticalMapRules.EnemyMarkerCap];
        Sprite disc,arrow,dot,diamond,boss,portal,cacheGlyph;float next,size;bool enabledByUser=true,fitted;int targetCount,goalCount;
        static readonly Color EnemyColor=new Color(.97f,.38f,.19f),EliteColor=new Color(1,.77f,.25f),BossColor=new Color(.83f,.47f,1),PlayerColor=new Color(.86f,1,.97f),PortalColor=new Color(.30f,.93f,.78f);
        public bool UserEnabled=>enabledByUser;public bool Fitted=>fitted;public int TargetCount=>targetCount;public int GoalCount=>goalCount;public RectTransform Area=>area;
        public void Setup(GameLoopManager owner,RectTransform safe){
            game=owner;area=(RectTransform)transform;area.SetParent(safe,false);area.anchorMin=area.anchorMax=new Vector2(.5f,0);area.pivot=new Vector2(.5f,.5f);
            disc=SpriteFor(0,128);arrow=SpriteFor(1,32);dot=SpriteFor(2,32);diamond=SpriteFor(3,32);boss=SpriteFor(4,32);portal=SpriteFor(5,32);cacheGlyph=SpriteFor(6,32);
            var background=gameObject.AddComponent<Image>();background.sprite=disc;background.raycastTarget=false;
            for(int i=0;i<targets.Length;i++){targets[i]=Icon("Visible opponent",dot,EnemyColor);targets[i].gameObject.SetActive(false);}
            for(int i=0;i<goals.Length;i++){goals[i]=Icon("Known portal",portal,PortalColor);goals[i].gameObject.SetActive(false);}
            cache=Icon("Announced rare weapon cache",cacheGlyph,new Color(.40f,.91f,1));cache.gameObject.SetActive(false);
            player=Icon("Player heading",arrow,PlayerColor);gameObject.SetActive(false);
        }
        Image Icon(string name,Sprite sprite,Color color){
            var node=new GameObject(name,typeof(RectTransform),typeof(Image));node.transform.SetParent(transform,false);var icon=node.GetComponent<Image>();icon.sprite=sprite;icon.color=color;icon.raycastTarget=false;
            icon.rectTransform.anchorMin=icon.rectTransform.anchorMax=icon.rectTransform.pivot=new Vector2(.5f,.5f);return icon;
        }
        Sprite SpriteFor(int type,int n){
            var tex=game.Assets.Own(new Texture2D(n,n,TextureFormat.RGBA32,false));tex.name="Tactical map "+type;tex.filterMode=FilterMode.Bilinear;tex.wrapMode=TextureWrapMode.Clamp;
            var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                float dx=2*(x+.5f)/n-1,dy=2*(y+.5f)/n-1,r=Mathf.Sqrt(dx*dx+dy*dy);Color32 c=default;
                if(type==0){
                    if(r<=.96f)c=new Color32(10,9,16,215);
                    if(r>.85f&&r<.93f)c=new Color32(166,127,81,210);
                    if(Mathf.Abs(r-.46f)<.012f)c=new Color32(91,86,92,113);
                    if(r<.82f&&(Mathf.Abs(dx)<.009f||Mathf.Abs(dy)<.009f))c=new Color32(81,91,93,120);
                    // Bright north tick (up is +Z); tiny cross ticks mark east/west/south.
                    if(Mathf.Abs(dx)<.038f&&dy>.84f&&dy<.98f)c=new Color32(255,230,174,255);
                    if((Mathf.Abs(dy)<.019f&&Mathf.Abs(dx)>.84f&&Mathf.Abs(dx)<.95f)||(Mathf.Abs(dx)<.019f&&dy<-.84f&&dy>-.95f))c=new Color32(209,171,120,255);
                }else if(type==1){if(dy>-.74f&&dy<.94f&&Mathf.Abs(dx)<(.94f-dy)*.48f&&!(dy<-.35f&&Mathf.Abs(dx)<(-dy-.35f)*.7f))c=Color.white;}
                else if(type==2){if(r<.72f)c=Color.white;}
                else if(type==3){if(Mathf.Abs(dx)+Mathf.Abs(dy)<.94f)c=Color.white;}
                else if(type==4){if(r<.94f&&r>.59f||Mathf.Abs(dx)<.15f&&Mathf.Abs(dy)<.89f||Mathf.Abs(dy)<.15f&&Mathf.Abs(dx)<.89f)c=Color.white;}
                else if(type==5){if(Mathf.Abs(dx)+Mathf.Abs(dy)<.92f&&Mathf.Abs(dx)+Mathf.Abs(dy)>.54f)c=Color.white;}
                else if((r>.63f&&r<.95f)||(Mathf.Abs(dx)<.15f&&Mathf.Abs(dy)<.48f)||(Mathf.Abs(dy)<.15f&&Mathf.Abs(dx)<.48f))c=Color.white;
                pixels[y*n+x]=c;
            }
            tex.SetPixels32(pixels);tex.Apply(false,true);return game.Assets.Own(Sprite.Create(tex,new Rect(0,0,n,n),new Vector2(.5f,.5f),100));
        }
        public void SetUserEnabled(bool value){enabledByUser=value;if(!value){gameObject.SetActive(false);targetCount=goalCount=0;}}
        public void Place(float safeWidth,CaptionBox box,bool valid){
            fitted=valid;if(!valid||!enabledByUser){gameObject.SetActive(false);targetCount=goalCount=0;return;}
            bool resized=size!=box.W;size=box.W;area.sizeDelta=new Vector2(size,size);area.anchoredPosition=new Vector2(box.X+size*.5f-safeWidth*.5f,box.Y+size*.5f);
            float scale=size/136f;
            player.rectTransform.sizeDelta=Vector2.one*(16*scale);
            foreach(var icon in targets)icon.rectTransform.sizeDelta=Vector2.one*(11*scale);
            foreach(var icon in goals)icon.rectTransform.sizeDelta=Vector2.one*(15*scale);
            cache.rectTransform.sizeDelta=Vector2.one*(21*scale);
            if(resized&&game.Player){Position(player,game.Player.transform.position);for(int i=0;i<targetCount;i++)Position(targets[i],points[i]);for(int i=0;i<goals.Length;i++)if(game.Pool.TryTacticalPortal(i,out var p))Position(goals[i],p);}
            if(!gameObject.activeSelf){gameObject.SetActive(true);next=0;}
            RefreshCache();
        }
        void Update(){if(game&&game.Playing&&Time.unscaledTime>=next){next=Time.unscaledTime+TacticalMapRules.RefreshSeconds;RefreshNow();}}
        void Position(Image icon,Vector3 position){var p=TacticalMapRules.Project(position.x,position.z,game.ActiveArenaRadius);icon.rectTransform.anchoredPosition=new Vector2(p.X,p.Y)*size*.425f;}
        public void RefreshNow(){
            if(!game||!game.Player||!game.Pool||!fitted||!enabledByUser||!gameObject.activeInHierarchy||!game.Playing)return;
            next=Time.unscaledTime+TacticalMapRules.RefreshSeconds;targetCount=goalCount=0;
            var pl=game.Player.transform;var view=game.Player.View;var origin=view.transform.position;float sight=game.Renderer.Sight;
            Position(player,pl.position);player.rectTransform.localRotation=Quaternion.Euler(0,0,-pl.eulerAngles.y);
            for(int i=0;i<game.Pool.ActiveEnemies;i++){
                var e=game.Pool.EnemyForTacticalMap(i);if(!e||!e.Armed)continue;
                var p=e.Aim;var ray=p-origin;float dist=ray.sqrMagnitude;
                if(!TacticalMapRules.Visible(dist,sight,true,false,game.ActiveArenaRadius))continue;
                var screen=view.WorldToViewportPoint(p);bool inView=screen.z>0&&screen.x>=0&&screen.x<=1&&screen.y>=0&&screen.y<=1;
                if(!inView)continue;
                bool blocked=Physics.Raycast(origin,ray.normalized,Mathf.Max(0,Mathf.Sqrt(dist)-.08f),~0,QueryTriggerInteraction.Ignore);
                if(!TacticalMapRules.Visible(dist,sight,inView,blocked,game.ActiveArenaRadius))continue;
                // Stable nearest-first insertion; no allocations and no hidden opponent coordinates.
                int at=targetCount;while(at>0&&dist<distances[at-1])at--;
                if(at>=targets.Length)continue;
                int end=Mathf.Min(targetCount,targets.Length-1);
                for(int j=end;j>at;j--){distances[j]=distances[j-1];points[j]=points[j-1];roles[j]=roles[j-1];}
                distances[at]=dist;points[at]=p;roles[at]=(byte)(e.BossTitle!=null?2:e.Mutation!=EliteAffix.None?1:0);targetCount=Mathf.Min(targetCount+1,targets.Length);
            }
            for(int i=0;i<targets.Length;i++){
                var icon=targets[i];bool active=i<targetCount;if(icon.gameObject.activeSelf!=active)icon.gameObject.SetActive(active);if(!active)continue;
                icon.sprite=roles[i]==2?boss:roles[i]==1?diamond:dot;icon.color=roles[i]==2?BossColor:roles[i]==1?EliteColor:EnemyColor;Position(icon,points[i]);
            }
            // Expedition portals are announced world objectives, not hidden secrets.
            // Campaign counters have no spatial marker: bosses are shown only when visible.
            for(int i=0;i<goals.Length;i++){
                bool shown=game.Pool.TryTacticalPortal(i,out var p);var icon=goals[i];if(icon.gameObject.activeSelf!=shown)icon.gameObject.SetActive(shown);if(!shown)continue;
                goalCount++;icon.color=i==1?EliteColor:PortalColor;Position(icon,p);
            }
            RefreshCache();
        }
        void RefreshCache(){
            Vector3 position=default;
            bool shown=game.WeaponDrops&&game.WeaponDrops.TryCachePosition(out position);
            if(cache.gameObject.activeSelf!=shown)cache.gameObject.SetActive(shown);
            if(shown)Position(cache,position);
        }
        public bool SmokeCacheMarker(bool visible,Vector3 position){
            if(!cache||cache.gameObject.activeInHierarchy!=visible)return false;
            if(!visible)return true;
            var p=TacticalMapRules.Project(position.x,position.z,game.ActiveArenaRadius);
            return (cache.rectTransform.anchoredPosition-new Vector2(p.X,p.Y)*size*.425f).sqrMagnitude<.01f;
        }
        public bool SmokeHasVisibleRole(int role){for(int i=0;i<targetCount;i++)if(roles[i]==role&&targets[i].gameObject.activeInHierarchy)return true;return false;}
        public bool SmokeContains(Vector3 point){for(int i=0;i<targetCount;i++)if((points[i]-point).sqrMagnitude<.01f)return true;return false;}
    }
}
