using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;

using System.Collections.Generic;
namespace EmberArena
{
    // One small camera and one actual-model replica, only while a dossier is open.
    // The staging object is always inactive; no AI, physics, or audio is copied.
    public sealed class BestiaryPreview:MonoBehaviour,IDragHandler
    {
        const int Layer=30;
        static readonly Vector3 Studio=new Vector3(0,200,0);
        RawImage image;GameLoopManager game;RenderTexture target;GameObject stage;Camera view;Transform pivot,body;
        readonly List<Transform> weak=new List<Transform>();readonly List<RectTransform> dots=new List<RectTransform>();
        float angle;bool dragging,showMarkers=true;int parts;Material studioMaterial;CommandBuffer draw;MeshRenderer[] renderers;MeshFilter[] filters;MaterialPropertyBlock[][] inks;
        public bool Ready=>view&&target&&studioMaterial&&draw!=null&&parts>0;
        public int MarkerCount=>weak.Count;
        public void Setup(GameLoopManager owner,RawImage output){game=owner;image=output;}
        public void Show(EnemyKind kind){
            Clear();if(!game||!image||!isActiveAndEnabled)return;
            stage=new GameObject("Bestiary isolated studio");stage.transform.position=Studio;stage.layer=Layer;
            target=new RenderTexture(Application.isMobilePlatform?256:384,Application.isMobilePlatform?256:384,24,RenderTextureFormat.ARGB32){name="Specimen preview",antiAliasing=1};
            if(!target.Create()){Clear();return;}
            var cameraObject=Child(stage.transform,"Specimen camera");view=cameraObject.AddComponent<Camera>();view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=new Color(.064f,.035f,.055f,1);view.cullingMask=1<<Layer;view.orthographic=true;view.orthographicSize=1.38f;view.nearClipPlane=.1f;view.farClipPlane=12;view.allowHDR=false;view.allowMSAA=false;view.aspect=1;view.enabled=false;
            view.transform.position=Studio+new Vector3(0,0,5);view.transform.rotation=Quaternion.LookRotation(Vector3.back);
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
                PrepareDraw();
                angle=kind==EnemyKind.AbyssKnight?145:kind==EnemyKind.Squid?35:18;showMarkers=true;dragging=false;
                image.texture=target;image.color=Color.white;ApplyPose();
            } finally {Destroy(temporary);}
        }
        GameObject Child(Transform parent,string name){var o=new GameObject(name);o.layer=Layer;o.transform.SetParent(parent,false);return o;}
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
        void ApplyPose(){if(!Ready)return;pivot.localRotation=Quaternion.Euler(10,angle,0);RenderSpecimen();for(int i=0;i<dots.Count;i++){var p=view.WorldToViewportPoint(weak[i].position);dots[i].gameObject.SetActive(showMarkers&&p.z>0&&p.x>=0&&p.x<=1&&p.y>=0&&p.y<=1);dots[i].anchorMin=dots[i].anchorMax=new Vector2(p.x,p.y);dots[i].anchoredPosition=Vector2.zero;}}
        // The studio is deliberately independent of the gameplay camera, URP
        // render graph, scene fog and SSAO. The disabled camera supplies projection only.
        void PrepareDraw(){
            var shader=Resources.Load<Shader>("BestiaryStudy");if(!shader||!shader.isSupported)return;
            studioMaterial=new Material(shader){name="Specimen study lighting",hideFlags=HideFlags.HideAndDontSave};
            draw=new CommandBuffer{name="Bestiary render texture"};
            renderers=body.GetComponentsInChildren<MeshRenderer>();filters=new MeshFilter[renderers.Length];inks=new MaterialPropertyBlock[renderers.Length][];
            for(int i=0;i<renderers.Length;i++){
                var renderer=renderers[i];filters[i]=renderer.GetComponent<MeshFilter>();var materials=renderer.sharedMaterials;
                inks[i]=new MaterialPropertyBlock[filters[i].sharedMesh.subMeshCount];
                for(int j=0;j<inks[i].Length;j++){
                    var original=materials.Length>0?materials[Mathf.Min(j,materials.Length-1)]:null;
                    var ink=inks[i][j]=new MaterialPropertyBlock();
                    var color=original&&original.HasProperty("_BaseColor")?original.GetColor("_BaseColor"):original&&original.HasProperty("_Color")?original.GetColor("_Color"):Color.white;
                    string property=original&&original.HasProperty("_BaseMap")?"_BaseMap":"_MainTex";
                    var texture=original&&original.HasProperty(property)?original.GetTexture(property):null;
                    var scale=original&&original.HasProperty(property)?original.GetTextureScale(property):Vector2.one;
                    var offset=original&&original.HasProperty(property)?original.GetTextureOffset(property):Vector2.zero;
                    var emission=original&&original.HasProperty("_EmissionColor")?original.GetColor("_EmissionColor"):Color.black;
                    ink.SetColor("_StudyColor",color);ink.SetTexture("_StudyTexture",texture?texture:Texture2D.whiteTexture);
                    ink.SetVector("_StudyTexture_ST",new Vector4(scale.x,scale.y,offset.x,offset.y));ink.SetColor("_StudyEmission",emission);
                }
                // No world rendering; the replica is used only by the explicit studio pass.
                renderer.enabled=false;
            }
        }
        void RenderSpecimen(){
            if(!Ready)return;
            var vp=GL.GetGPUProjectionMatrix(view.projectionMatrix,true)*view.worldToCameraMatrix;
            draw.Clear();draw.SetRenderTarget(target);draw.SetViewport(new Rect(0,0,target.width,target.height));
            draw.ClearRenderTarget(true,true,new Color(.064f,.035f,.055f,1));
            for(int i=0;i<renderers.Length;i++){
                var model=filters[i].transform.localToWorldMatrix;var normal=model.inverse.transpose;
                for(int j=0;j<inks[i].Length;j++){
                    var ink=inks[i][j];ink.SetMatrix("_StudyMvp",vp*model);ink.SetMatrix("_StudyNormal",normal);
                    draw.DrawMesh(filters[i].sharedMesh,Matrix4x4.identity,studioMaterial,j,0,ink);
                }
            }
            Graphics.ExecuteCommandBuffer(draw);
        }
        // Verify actual raster output, not merely the existence of geometry or a marker.
        public bool VerifyRenderedPixels(){
            if(!game.SmokeMode||!Ready||image.texture!=target||!image.gameObject.activeInHierarchy)return false;
            var previous=RenderTexture.active;Texture2D read=null;
            try{
                RenderTexture.active=target;read=new Texture2D(target.width,target.height,TextureFormat.RGBA32,false);
                read.ReadPixels(new Rect(0,0,target.width,target.height),0,0,false);read.Apply(false,false);
                var pixels=read.GetPixels32();var background=pixels[0];int visible=0;int x0=target.width,y0=target.height,x1=0,y1=0;
                for(int y=0;y<target.height;y++)for(int x=0;x<target.width;x++){
                    var c=pixels[y*target.width+x];int delta=Mathf.Max(Mathf.Abs(c.r-background.r),Mathf.Max(Mathf.Abs(c.g-background.g),Mathf.Abs(c.b-background.b)));
                    if(delta<18||Mathf.Max(c.r,Mathf.Max(c.g,c.b))<28)continue;visible++;x0=Mathf.Min(x0,x);y0=Mathf.Min(y0,y);x1=Mathf.Max(x1,x);y1=Mathf.Max(y1,y);
                }
                bool pass=visible>pixels.Length*.015f&&visible<pixels.Length*.80f&&x1-x0>target.width*.12f&&y1-y0>target.height*.12f;
                Debug.Log("EMBER BESTIARY PIXELS "+(pass?"PASS":"FAIL")+": "+visible+" / "+pixels.Length+" contrasting model pixels; bounds "+(x1-x0)+" x "+(y1-y0));return pass;
            }finally{RenderTexture.active=previous;if(read)Destroy(read);}
        }
        public bool VisualOnly(){return Ready&&stage.GetComponentsInChildren<EnemyBase>().Length==0&&stage.GetComponentsInChildren<Collider>().Length==0&&stage.GetComponentsInChildren<AudioSource>().Length==0&&parts==body.GetComponentsInChildren<MeshRenderer>().Length;}
        public void Clear(){if(draw!=null){draw.Dispose();draw=null;}if(studioMaterial)Destroy(studioMaterial);studioMaterial=null;renderers=null;filters=null;inks=null;if(stage){stage.SetActive(false);Destroy(stage);}stage=null;view=null;body=null;pivot=null;if(image){image.texture=null;image.color=new Color(.064f,.035f,.055f,1);}if(target){target.Release();Destroy(target);}target=null;parts=0;weak.Clear();foreach(var dot in dots)if(dot){dot.gameObject.SetActive(false);Destroy(dot.gameObject);}dots.Clear();}
        void OnDisable(){Clear();}
        void OnDestroy(){Clear();}
    }
}
