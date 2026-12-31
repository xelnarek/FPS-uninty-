using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;
namespace EmberArena
{
    // One small camera and one actual-model replica, only while a dossier is open.
    // The staging object is always inactive; no AI, physics, or audio is copied.
    public sealed class BestiaryPreview:MonoBehaviour,IDragHandler
    {
        const int Layer=30;
        static readonly Vector3 Studio=new Vector3(10000,10000,10000);
        RawImage image;GameLoopManager game;RenderTexture target;GameObject stage;Camera view;Transform pivot,body;
        readonly List<Transform> weak=new List<Transform>();readonly List<RectTransform> dots=new List<RectTransform>();
        float angle;bool dragging,showMarkers=true;int parts;
        public bool Ready=>view&&target&&parts>0;
        public int MarkerCount=>weak.Count;
        public void Setup(GameLoopManager owner,RawImage output){game=owner;image=output;}
        public void Show(EnemyKind kind){
            Clear();if(!game||!image||!isActiveAndEnabled)return;
            stage=new GameObject("Bestiary isolated studio");stage.transform.position=Studio;stage.layer=Layer;
            target=new RenderTexture(Application.isMobilePlatform?256:384,Application.isMobilePlatform?256:384,16,RenderTextureFormat.ARGB32){name="Specimen preview",antiAliasing=1};
            if(!target.Create()){Clear();return;}
            var cameraObject=Child(stage.transform,"Specimen camera");view=cameraObject.AddComponent<Camera>();view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=new Color(.064f,.035f,.055f,1);view.cullingMask=1<<Layer;view.orthographic=true;view.orthographicSize=1.38f;view.nearClipPlane=.1f;view.farClipPlane=12;view.allowHDR=false;view.allowMSAA=false;view.targetTexture=target;view.depth=-10;
            view.transform.position=Studio+new Vector3(0,0,5);view.transform.rotation=Quaternion.LookRotation(Vector3.back);
            var urp=view.GetUniversalAdditionalCameraData();urp.renderPostProcessing=false;urp.renderShadows=false;urp.volumeLayerMask=0;
            Lamp("Warm study",new Vector3(-2,2,3),new Color(1,.75f,.45f),5.2f);
            Lamp("Cold rim",new Vector3(2,.8f,-2),new Color(.38f,.80f,1),4.3f);
            Lamp("Front fill",new Vector3(1,-.4f,3),new Color(.86f,.77f,.88f),3.0f);
            pivot=Child(stage.transform,"Specimen turntable").transform;body=Child(pivot,"Display body").transform;
            var temporary=new GameObject("Inactive build specimen");temporary.SetActive(false);
            temporary.transform.SetParent(stage.transform,false);
            try {
                var source=ObjectPool.AddEnemyComponent(temporary,kind).BuildBestiarySpecimen(game,game.Assets,kind);
                // The live centipede starts with its segments overlapping; arrange the same
                // nine authored segments into a readable S-shaped study pose.
                if(kind==EnemyKind.Centipede){for(int i=0;i<source.childCount;i++){var segment=source.GetChild(i);segment.localPosition=new Vector3(Mathf.Sin(i*.53f)*.65f,0,-.62f*i);segment.localRotation=Quaternion.Euler(0,Mathf.Cos(i*.53f)*24,0);}}
                if(kind==EnemyKind.Maw){var upper=source.Find("Upper jaw");var lower=source.Find("Lower jaw");if(upper)upper.localRotation=Quaternion.Euler(-33,0,0);if(lower)lower.localRotation=Quaternion.Euler(37,0,0);}
                CopyTree(source,body);
                var bounds=BoundsOf(body);
                float scale=2.1f/Mathf.Max(.1f,bounds.size.magnitude);
                body.localScale*=scale;body.localPosition-=pivot.InverseTransformPoint(bounds.center)*scale;
                angle=kind==EnemyKind.AbyssKnight?145:kind==EnemyKind.Squid?35:18;showMarkers=true;dragging=false;
                image.texture=target;image.color=Color.white;ApplyPose();
            } finally {Destroy(temporary);}
        }
        GameObject Child(Transform parent,string name){var o=new GameObject(name);o.layer=Layer;o.transform.SetParent(parent,false);return o;}
        void Lamp(string name,Vector3 position,Color color,float intensity){var o=Child(stage.transform,name);o.transform.localPosition=position;var light=o.AddComponent<Light>();light.type=LightType.Point;light.color=color;light.range=8;light.intensity=intensity;light.shadows=LightShadows.None;light.cullingMask=1<<Layer;}
        void CopyTree(Transform source,Transform targetTransform){
            targetTransform.localPosition=source.localPosition;targetTransform.localRotation=source.localRotation;targetTransform.localScale=source.localScale;
            var mesh=source.GetComponent<MeshFilter>();var render=source.GetComponent<MeshRenderer>();
            if(mesh&&mesh.sharedMesh&&render&&render.enabled){var f=targetTransform.gameObject.AddComponent<MeshFilter>();f.sharedMesh=mesh.sharedMesh;var r=targetTransform.gameObject.AddComponent<MeshRenderer>();r.sharedMaterials=render.sharedMaterials;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;parts++;}
            var box=source.GetComponent<EnemyHitbox>();if(box&&box.isWeakPoint){weak.Add(targetTransform);var o=new GameObject("Weak-point note",typeof(RectTransform),typeof(Image));o.transform.SetParent(image.transform,false);var dot=o.GetComponent<Image>();dot.color=new Color(1,.78f,.24f,.94f);dot.raycastTarget=false;var rect=dot.rectTransform;rect.sizeDelta=new Vector2(8,8);dots.Add(rect);}
            for(int i=0;i<source.childCount;i++){var c=source.GetChild(i);CopyTree(c,Child(targetTransform,c.name).transform);}
        }
        static Bounds BoundsOf(Transform root){var all=root.GetComponentsInChildren<MeshRenderer>();if(all.Length==0)return new Bounds(root.position,Vector3.one);var result=all[0].bounds;for(int i=1;i<all.Length;i++)result.Encapsulate(all[i].bounds);return result;}
        public void Rotate(float delta){dragging=true;angle=Mathf.Repeat(angle+delta,360);ApplyPose();}
        public void ToggleMarkers(){showMarkers=!showMarkers;ApplyPose();}
        public void OnDrag(PointerEventData e){if(Ready)Rotate(e.delta.x*.6f);}
        void Update(){if(!Ready)return;if(!dragging&&!game.Player.ReduceMotion){angle=Mathf.Repeat(angle+Time.unscaledDeltaTime*17,360);ApplyPose();}}
        void ApplyPose(){if(!Ready)return;pivot.localRotation=Quaternion.Euler(10,angle,0);for(int i=0;i<dots.Count;i++){var p=view.WorldToViewportPoint(weak[i].position);dots[i].gameObject.SetActive(showMarkers&&p.z>0&&p.x>=0&&p.x<=1&&p.y>=0&&p.y<=1);dots[i].anchorMin=dots[i].anchorMax=new Vector2(p.x,p.y);dots[i].anchoredPosition=Vector2.zero;}}
        public bool VisualOnly(){return Ready&&stage.GetComponentsInChildren<EnemyBase>().Length==0&&stage.GetComponentsInChildren<Collider>().Length==0&&stage.GetComponentsInChildren<AudioSource>().Length==0&&parts==body.GetComponentsInChildren<MeshRenderer>().Length;}
        public void Clear(){if(stage){stage.SetActive(false);Destroy(stage);}stage=null;view=null;body=null;pivot=null;if(image){image.texture=null;image.color=new Color(.064f,.035f,.055f,1);}if(target){target.Release();Destroy(target);}target=null;parts=0;weak.Clear();foreach(var dot in dots)if(dot){dot.gameObject.SetActive(false);Destroy(dot.gameObject);}dots.Clear();}
        void OnDisable(){Clear();}
        void OnDestroy(){Clear();}
    }
}
