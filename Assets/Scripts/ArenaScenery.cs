using System.Collections.Generic;
using UnityEngine;

namespace EmberArena
{
    // One static mesh per material. All architectural masses stay beyond the playable disc.
    // Inlays are visual only and sit above the floor; no extra colliders or per-frame updates.
    public static class ArenaScenery
    {
        sealed class Batch
        {
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> triangles = new List<int>();
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {
                int i=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
                float w=Vector3.Distance(a,b)*.45f,h=Vector3.Distance(a,d)*.45f;
                uv.Add(Vector2.zero);uv.Add(new Vector2(w,0));uv.Add(new Vector2(w,h));uv.Add(new Vector2(0,h));
                triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);triangles.Add(i);triangles.Add(i+2);triangles.Add(i+3);
            }
            public void Trapezoid(Vector3 bottom,Vector3 top,float bw,float bd,float tw,float td,Quaternion rotation)
            {
                Vector3 A=bottom+rotation*new Vector3(-bw/2,0,-bd/2),B=bottom+rotation*new Vector3(bw/2,0,-bd/2),C=bottom+rotation*new Vector3(bw/2,0,bd/2),D=bottom+rotation*new Vector3(-bw/2,0,bd/2);
                Vector3 E=top+rotation*new Vector3(-tw/2,0,-td/2),F=top+rotation*new Vector3(tw/2,0,-td/2),G=top+rotation*new Vector3(tw/2,0,td/2),H=top+rotation*new Vector3(-tw/2,0,td/2);
                Quad(A,B,C,D);Quad(E,H,G,F);Quad(A,E,F,B);Quad(B,F,G,C);Quad(C,G,H,D);Quad(D,H,E,A);
            }
            public void Box(Vector3 center,Vector3 size,Quaternion rotation)
            {
                // Armature coordinates are local to the rotated box, including its vertical axis.
                Vector3 x=rotation*Vector3.right*size.x*.5f,y=rotation*Vector3.up*size.y*.5f,z=rotation*Vector3.forward*size.z*.5f;
                Vector3 a=center-x-y-z,b=center+x-y-z,c=center+x-y+z,d=center-x-y+z;
                Vector3 e=center-x+y-z,f=center+x+y-z,g=center+x+y+z,h=center-x+y+z;
                Quad(a,b,c,d);Quad(e,h,g,f);Quad(a,e,f,b);Quad(b,f,g,c);Quad(c,g,h,d);Quad(d,h,e,a);
            }
            public void Beam(Vector3 a,Vector3 b,float width,float depth,Vector3 outward)
            {
                Vector3 direction=b-a;if(direction.sqrMagnitude<.0001f)return;
                Quaternion q=Quaternion.LookRotation(outward,direction.normalized);
                Box((a+b)*.5f,new Vector3(width,direction.magnitude+.035f,depth),q);
            }
            public void Ribbon(float radius,float width,float y,int segments)
            {
                for(int i=0;i<segments;i++){
                    float a=i*2*Mathf.PI/segments,b=(i+1)*2*Mathf.PI/segments;
                    Quad(Direction(a)*(radius-width*.5f)+Vector3.up*y,Direction(b)*(radius-width*.5f)+Vector3.up*y,
                        Direction(b)*(radius+width*.5f)+Vector3.up*y,Direction(a)*(radius+width*.5f)+Vector3.up*y);
                }
            }
            public void Finish(Transform parent,RetroAssets assets,string name,Material material)
            {
                if(vertices.Count==0)return;
                var mesh=assets.Own(new Mesh{name=name});mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
                var piece=assets.MeshObject(parent,name,mesh,material,Vector3.zero);
                var renderer=piece.GetComponent<MeshRenderer>();
                bool architectural=name=="Cathedral ashlar and voussoirs"||name=="Carved ribs and capitals";
                if(renderer&&architectural){
                    renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
                    renderer.receiveShadows=true;
                }
            }
        }
        static Vector3 Direction(float a)=>new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
        public static void Build(Transform parent,RetroAssets assets)
        {
            var scenery=new GameObject("Cathedral of the Empty Sky");scenery.transform.SetParent(parent,false);var t=scenery.transform;
            var masonry=new Batch();var pale=new Batch();var dark=new Batch();var filigree=new Batch();var magenta=new Batch();var copper=new Batch();
            var ashlar=assets.Surface(new Color(.54f,.42f,.39f),new Color(.035f,.023f,.019f));
            var relief=assets.Surface(new Color(.66f,.58f,.52f),new Color(.049f,.035f,.029f));
            var bronze=assets.Surface(new Color(.63f,.39f,.20f),new Color(.16f,.075f,.022f));
            var shadow=assets.Surface(new Color(.13f,.106f,.18f),new Color(.028f,.018f,.045f)); ashlar.mainTexture=assets.Stone.mainTexture;relief.mainTexture=assets.Stone.mainTexture;ArenaMaterialPipeline.SetSmoothness(ashlar,.1f);
            bronze.mainTexture=assets.Metal.mainTexture;
            bronze.SetFloat("_Metallic",.57f);ArenaMaterialPipeline.SetSmoothness(bronze,.49f);
            var stoneNormal=assets.Stone.GetTexture("_BumpMap");
            if(stoneNormal){
                foreach(var m in new[]{ashlar,relief}){
                    m.EnableKeyword("_NORMALMAP");m.SetTexture("_BumpMap",stoneNormal);m.SetFloat("_BumpScale",.62f);
                }
            }
            // Broken rose windows hang beyond the rim. Amber light on the
            // cardinal gates makes rotation legible even without the HUD.
            for(int gate=0;gate<4;gate++){
                float angle=(gate+.5f)*Mathf.PI*.5f-Mathf.PI/6;
                var normal=Direction(angle);var tangent=Vector3.Cross(Vector3.up,normal);
                var center=normal*36f+Vector3.up*11.5f;
                var light=gate%2==0?copper:magenta;
                Vector3 Petal(float a,float r)=>center+(Mathf.Cos(a)*tangent+Mathf.Sin(a)*Vector3.up)*r;
                for(int j=0;j<32;j++){
                    float a=j*Mathf.PI/16,b=(j+1)*Mathf.PI/16;
                    dark.Beam(Petal(a,4.6f),Petal(b,4.6f),.44f,.56f,normal);
                    filigree.Beam(Petal(a,4.23f),Petal(b,4.23f),.10f,.23f,normal);
                    light.Beam(Petal(a,1.28f),Petal(b,1.28f),.14f,.22f,normal);
                    if(j%2==0){
                        var point=Petal(a,4.04f);
                        light.Beam(point,Petal(b,1.42f),.10f,.11f,normal);
                        light.Beam(point,Petal(a-Mathf.PI/16,1.42f),.10f,.11f,normal);
                        if(j%4==0)dark.Beam(point,Petal(a,5.55f),.26f,.34f,normal);
                    }
                }
            }
            bool authoredColumns=ArenaBlenderColumns.TryBuild(t,assets);
            const int bays=12;const float radius=28.7f;
            for(int i=0;i<bays;i++){
                float a=i*2*Mathf.PI/bays,b=(i+1)*2*Mathf.PI/bays;var p=Direction(a)*radius;var next=Direction(b)*radius;
                var across=(next-p).normalized;var outward=Vector3.Cross(across,Vector3.up).normalized;
                if(Vector3.Dot(outward,(p+next)*.5f)<0)outward=-outward;
                Quaternion pillar=Quaternion.LookRotation(Direction(a),Vector3.up);
                // Original procedural pillar is retained as a fallback for invalid or missing Blender resources.
                if(!authoredColumns){
                    dark.Box(p+Vector3.down*.5f,new Vector3(3.1f,2.1f,3.2f),pillar);
                    masonry.Box(p+Vector3.up*.62f,new Vector3(2.15f,.8f,2.2f),pillar);
                    pale.Box(p+Vector3.up*1.14f,new Vector3(1.95f,.25f,2f),pillar);
                    masonry.Trapezoid(p+Vector3.up*1.25f,p+Vector3.up*7.8f,1.42f,1.42f,1.12f,1.12f,pillar);
                    for(int j=0;j<4;j++){
                        var face=Direction(a+j*Mathf.PI*.5f);var rib=p+face*.72f;
                        pale.Trapezoid(rib+Vector3.up*1.25f,rib+Vector3.up*7.8f,.27f,.27f,.18f,.18f,Quaternion.LookRotation(face,Vector3.up));
                    }
                    for(int j=0;j<5;j++)dark.Box(p+Vector3.up*(1.9f+j*1.12f),new Vector3(1.5f,.045f,1.5f),pillar);
                    pale.Trapezoid(p+Vector3.up*7.8f,p+Vector3.up*8.34f,1.2f,1.2f,2.1f,2.1f,pillar);
                    masonry.Box(p+Vector3.up*8.48f,new Vector3(2.08f,.28f,2.08f),pillar);
                    dark.Trapezoid(p+Vector3.up*8.62f,p+Vector3.up*(12.5f+(i%3)*.65f),1.6f,1.6f,.06f,.06f,pillar);
                    var shrine=p-Direction(a)*1.0f;
                    copper.Trapezoid(shrine+Vector3.up*3.1f,shrine+Vector3.up*3.48f,.78f,.55f,.34f,.26f,pillar);
                    (i%2==0?copper:magenta).Trapezoid(shrine+Vector3.up*3.46f,shrine+Vector3.up*4.12f,.26f,.26f,0.015f,0.015f,pillar);
                }else{
                    // The Blender relief already defines the sealed eye; an existing amber/violet
                    // material is retained as a small cardinal accent, not a new light.
                    var jewel=p-Direction(a)*1.12f+Vector3.up*3.74f;
                    (i%2==0?copper:magenta).Box(jewel,new Vector3(.11f,.31f,.06f),pillar);
                }
                // Two voussoir curves meet at a high apex (pointed gothic arch). A thin inner trim
                // follows the same arch without covering the negative space or the enemy silhouettes.
                var mid=(p+next)*.5f;float half=Vector3.Distance(p,next)*.5f;
                for(int side=-1;side<=1;side+=2){
                    Vector3 Previous(float u)=>mid+across*(side*half*Mathf.Cos(u*Mathf.PI*.5f))+Vector3.up*(7.95f+4.0f*u);
                    for(int j=0;j<8;j++){
                        float start=j/8f,end=(j+1)/8f;var v0=Previous(start);var v1=Previous(end);
                        masonry.Beam(v0,v1,.94f,.86f,outward);pale.Beam(v0-Vector3.up*.53f-outward*.40f,v1-Vector3.up*.53f-outward*.40f,.17f,.12f,outward);
                        if(j%2==0)dark.Beam(v0+Vector3.up*.46f,v1+Vector3.up*.46f,.14f,.95f,outward);
                    }
                }
                // Secondary high arch crest and suspended sigil: distinct silhouettes behind the combat lane.
                                // Narrow tracery and suspended bronze reliquary, built as the same static batches.
                for(int window=-1;window<=1;window++){
                    var centre=mid+across*(window*half*.52f)+outward*.65f;
                    float span=half*.19f;
                    for(int side=-1;side<=1;side+=2){
                        var foot=centre+across*side*span+Vector3.up*1.1f;var spring=foot+Vector3.up*3.9f;
                        masonry.Beam(foot,spring,.19f,.32f,outward);
                        for(int j=0;j<6;j++){float u=j/6f,v=(j+1)/6f;var x=centre+across*side*span*Mathf.Cos(u*Mathf.PI*.5f)+Vector3.up*(5+2.2f*u);var y=centre+across*side*span*Mathf.Cos(v*Mathf.PI*.5f)+Vector3.up*(5+2.2f*v);pale.Beam(x,y,.23f,.25f,outward);}
                    }
                    var sill=centre+Vector3.up*1.05f;dark.Beam(sill-across*span,sill+across*span,.36f,.42f,outward);
                    var bead=centre+Vector3.up*4.8f;var face=Quaternion.LookRotation(outward,Vector3.up);
                    filigree.Box(bead,new Vector3(.6f,.60f,.13f),face*Quaternion.Euler(0,0,45));
                    (window==0?magenta:copper).Box(bead,new Vector3(.26f,.26f,.17f),face*Quaternion.Euler(0,0,45));
                }
                var crest=mid+Vector3.up*11.7f;
                copper.Box(crest,new Vector3(.82f,.86f,.22f),Quaternion.LookRotation(outward,Vector3.up)*Quaternion.Euler(0,0,45));
                magenta.Box(mid+Vector3.up*10.4f,new Vector3(.19f,.8f,.18f),Quaternion.LookRotation(outward,Vector3.up));
                // A second, much more distant broken buttress gives the backdrop parallax.
                var far=Direction(a+.14f)*37f;dark.Trapezoid(far-Vector3.up*4,far+Vector3.up*(9f+(i%4)*2),2.6f,2.4f,.42f,.42f,pillar);
            }
            // Cyclopean eyes and bent monoliths outside the playable circle.
            // Static geometry, no added lights, colliders, or renderers.
            for(int i=0;i<6;i++){
                float a=(i+.28f)*Mathf.PI/3;Vector3 n=Direction(a),u=Vector3.Cross(Vector3.up,n);
                Vector3 p=n*33.5f+Vector3.up*5.5f;
                Quaternion face=Quaternion.LookRotation(n,Vector3.up);
                for(int side=-1;side<=1;side+=2){
                    Vector3 foot=n*34.8f+u*(side*3.9f)-Vector3.up*2;
                    Vector3 shoulder=p+u*(side*3.1f)+Vector3.up*2.7f;
                    Vector3 tip=p+u*(side*.65f)+Vector3.up*7.5f;
                    dark.Beam(foot,shoulder,1.15f,1.55f,n);
                    dark.Beam(shoulder,tip,.78f,1.15f,n);
                    filigree.Beam(foot-u*side*.44f,shoulder-u*side*.44f,.13f,.19f,n);
                }
                // A narrow almond-shaped sigil floats above the stone, framed in obsidian.
                for(int j=0;j<20;j++){
                    float a0=j*Mathf.PI/10,a1=(j+1)*Mathf.PI/10;
                    Vector3 A(float w)=>p+u*(Mathf.Cos(w)*2.1f)+Vector3.up*(Mathf.Sin(w)*.88f);
                    dark.Beam(A(a0),A(a1),.31f,.39f,n);
                    magenta.Beam(A(a0)-n*.23f,A(a1)-n*.23f,.075f,.10f,n);
                }
                copper.Box(p-n*.30f,new Vector3(.20f,1.40f,.13f),face);
            }
            // Flat copper and obsidian bands: scale cues while strafing, never raised obstacles.
            dark.Ribbon(21.54f,.60f,.016f,96);filigree.Ribbon(21.27f,.055f,.023f,96);filigree.Ribbon(21.80f,.055f,.023f,96);
            dark.Ribbon(15.7f,.36f,.016f,96);filigree.Ribbon(15.70f,.045f,.023f,96);
            dark.Ribbon(8.15f,.20f,.016f,64);filigree.Ribbon(8.15f,.035f,.023f,64);
            dark.Ribbon(3.65f,.38f,.016f,48);filigree.Ribbon(3.47f,.045f,.023f,48);filigree.Ribbon(3.83f,.045f,.023f,48);
            for(int i=0;i<24;i++){
                float a=i*Mathf.PI/12;var dir=Direction(a);var q=Quaternion.LookRotation(dir,Vector3.up);
                for(int j=0;j<3;j++)filigree.Box(dir*(19.0f+j*.52f)+Vector3.up*.031f,new Vector3(.045f+j*.13f,.006f,.21f),q);
                if(i%3==0){var c=dir*5.7f+Vector3.up*.028f;filigree.Box(c,new Vector3(.075f,.007f,1.4f),q);filigree.Box(c,new Vector3(.65f,.007f,.07f),q);}
            }
            // A tide clock carved into the floor. All 96 former edge/centre
            // GameObjects share the existing metal and masonry batches.
            for(int i=0;i<64;i++){
                var d=Direction(i*Mathf.PI/32);
                (i%8==0?copper:dark).Box(d*23.75f+Vector3.up*.025f,new Vector3(.5f,.04f,.20f),Quaternion.LookRotation(d));
            }
            for(int i=0;i<24;i++){
                var n=Direction(i*Mathf.PI/12);var side=Vector3.Cross(Vector3.up,n);
                var p=n*22.48f+Vector3.up*.029f;
                (i%3==0?magenta:filigree).Quad(p-n*.48f,p-side*.15f,p+n*.55f,p+side*.15f);
                if(i%3==0){
                    Vector3 origin=n*2+Vector3.up*.021f;
                    dark.Box(origin,new Vector3(.14f,.014f,.52f),Quaternion.LookRotation(n));
                }
                // Long, forked hour hands and suture-like enamel inlays.
                float length=i%3==0?2.45f:1.04f;
                var c=n*12+Vector3.up*.022f;
                dark.Quad(c-n*length,c-side*.52f,c+n*length,c+side*.52f);
                c+=Vector3.up*.007f;
                filigree.Quad(c-n*length,c-side*.26f,c+n*length,c+side*.26f);
                for(int sign=-1;sign<=1;sign+=2){
                    Vector3 a=c+side*(sign*.62f);
                    filigree.Quad(a-n*.51f,a-side*.06f,a+n*.51f,a+side*.06f);
                }
            }
            masonry.Finish(t,assets,"Cathedral ashlar and voussoirs",ashlar);pale.Finish(t,assets,"Carved ribs and capitals",relief);
            dark.Finish(t,assets,"Obsidian trim, spires and inlaid rings",shadow);filigree.Finish(t,assets,"Copper floor sigils",bronze);
            magenta.Finish(t,assets,"Distant violet sigils",assets.Violet);copper.Finish(t,assets,"Amber crest and lanterns",assets.Amber);
        }
    }
}
