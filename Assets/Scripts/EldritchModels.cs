using UnityEngine;
namespace EmberArena
{
    // Shared, deliberately authored silhouettes. No external model or runtime per-enemy mesh allocation.
    public static class EldritchModels
    {
        public static Mesh Skull()=>Lathe("Ossuary cranium",new[]{
            new Vector3(.055f,-.41f,.09f),new Vector3(.23f,-.34f,.23f),new Vector3(.30f,-.19f,.29f),
            new Vector3(.37f,-.05f,.34f),new Vector3(.34f,.10f,.34f),new Vector3(.36f,.25f,.31f),
            new Vector3(.28f,.37f,.26f),new Vector3(.13f,.425f,.13f),new Vector3(.025f,.44f,.025f)
        },44, .016f,3, .008f,true);
        public static Mesh Squid()=>Lathe("Scalloped abyssal mantle",new[]{
            new Vector3(.21f,-.76f,.20f),new Vector3(.43f,-.62f,.35f),new Vector3(.57f,-.35f,.48f),
            new Vector3(.62f,-.06f,.55f),new Vector3(.56f,.25f,.53f),new Vector3(.46f,.49f,.43f),
            new Vector3(.24f,.72f,.24f),new Vector3(.035f,.80f,.035f)
        },44,.10f,6,.055f,false);
        public static Mesh Spider()=>Lathe("Ribbed arachnid carapace",new[]{
            new Vector3(.06f,-.34f,.08f),new Vector3(.28f,-.26f,.32f),new Vector3(.46f,-.10f,.42f),
            new Vector3(.51f,.03f,.43f),new Vector3(.43f,.19f,.36f),new Vector3(.27f,.30f,.24f),new Vector3(.02f,.35f,.02f)
        },36,.065f,5,.022f,false);
        public static Mesh Centipede()=>Lathe("Segmented chitin shell",new[]{
            new Vector3(.07f,-.30f,.08f),new Vector3(.32f,-.23f,.25f),new Vector3(.44f,-.09f,.35f),
            new Vector3(.47f,.08f,.37f),new Vector3(.36f,.25f,.29f),new Vector3(.06f,.32f,.06f)
        },28,.09f,4,.012f,false);
        public static Mesh Veil()=>Lathe("Veil Guardian obsidian mask",new[]{
            new Vector3(.22f,-1.10f,.25f),new Vector3(.65f,-.93f,.48f),new Vector3(.92f,-.50f,.68f),
            new Vector3(1.13f,-.11f,.76f),new Vector3(1.01f,.35f,.82f),new Vector3(.83f,.78f,.62f),
            new Vector3(.43f,1.10f,.36f),new Vector3(.045f,1.22f,.045f)
        },44,.08f,5,.022f,false);
        public static Mesh Oracle()=>Lathe("Oracle ridged starseed",new[]{
            new Vector3(.10f,-.95f,.13f),new Vector3(.49f,-.76f,.44f),new Vector3(.80f,-.39f,.64f),
            new Vector3(.87f,.0f,.74f),new Vector3(.78f,.40f,.60f),new Vector3(.45f,.73f,.39f),new Vector3(.05f,.93f,.05f)
        },48,.12f,7,.055f,false);
        // A genuine flying creature profile, no weapon crescent or spider-body reuse.
        public static Mesh MothThorax()=>Lathe("Rift moth segmented thorax",new[]{
            new Vector3(.045f,-.27f,.10f),new Vector3(.18f,-.21f,.31f),new Vector3(.25f,-.10f,.42f),
            new Vector3(.29f,.015f,.44f),new Vector3(.24f,.13f,.37f),new Vector3(.16f,.22f,.26f),new Vector3(.035f,.27f,.08f)
        },24,.082f,7,.035f,false);
        // Closed corrugated chitin membrane. Each mirrored side is authored
        // once and shared by every pooled moth, with UVs for the existing carapace.
        public static Mesh MothWing(float sign)
        {
            sign=sign<0?-1:1;
            const int span=16,chord=10,stride=chord+1,count=(span+1)*stride;
            var v=new Vector3[count*2];var uv=new Vector2[v.Length];
            var tris=new System.Collections.Generic.List<int>(2200);
            for(int i=0;i<=span;i++)for(int j=0;j<=chord;j++){
                float u=i/(float)span,t=j/(float)chord,q=t*2-1;
                float plume=Mathf.Pow(Mathf.Max(0,Mathf.Sin(Mathf.PI*u)),.62f);
                float width=.075f+.46f*plume;
                // Swept blade edge and trailing scallops, but no detached tip.
                float center=-.05f-.23f*u+.10f*Mathf.Sin(Mathf.PI*u);
                float rear=q<0?1+.13f*Mathf.Sin(u*Mathf.PI*7f):1f;
                float z=center+q*width*rear;
                float y=.17f*plume*(1-q*q)+.07f*u*u+.035f*Mathf.Cos((u*8+q*.5f)*Mathf.PI)*plume;
                float thickness=.013f+.024f*plume*(1-q*q);
                int k=i*stride+j;v[k]=new Vector3(sign*1.40f*u,y+thickness,z);v[k+count]=new Vector3(sign*1.40f*u,y-thickness,z);
                uv[k]=uv[k+count]=new Vector2(u,t);
            }
            void Tri(int a,int b,int c,bool reverse){tris.Add(a);tris.Add(reverse?c:b);tris.Add(reverse?b:c);}
            void Rim(int a,int b){Tri(a,b,a+count,sign<0);Tri(b,b+count,a+count,sign<0);}
            for(int i=0;i<span;i++)for(int j=0;j<chord;j++){
                int a=i*stride+j,b=a+1,c=a+stride,d=c+1;
                Tri(a,b,c,sign<0);Tri(b,d,c,sign<0);
                Tri(a+count,c+count,b+count,sign<0);Tri(b+count,c+count,d+count,sign<0);
            }
            for(int i=0;i<span;i++){Rim(i*stride,(i+1)*stride);Rim((i+1)*stride+chord,i*stride+chord);}
            for(int j=0;j<chord;j++){Rim(j+1,j);Rim(span*stride+j,span*stride+j+1);}
            var mesh=new Mesh{name=sign<0?"Moth left chitin membrane":"Moth right chitin membrane"};
            mesh.vertices=v;mesh.uv=uv;mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;
        }
        static Mesh Lathe(string name,Vector3[] profile,int sides,float lobe,int harmonics,float twist,bool skull)
        {
            // Bounded cubic radius interpolation and a duplicated UV seam with welded
            // normals. Shape and hitboxes are unchanged; all meshes remain shared.
            const int subdivisions=4;
            var points=new Vector3[(profile.Length-1)*subdivisions+1];
            for(int i=0;i<points.Length;i++){
                float f=i/(float)subdivisions;int a=Mathf.Min((int)f,profile.Length-2);float t=f-a;
                var before=profile[Mathf.Max(0,a-1)];var p=profile[a];var q=profile[a+1];var after=profile[Mathf.Min(profile.Length-1,a+2)];
                points[i]=new Vector3(VisualDepthRules.SmoothRadius(before.x,p.x,q.x,after.x,t),Mathf.Lerp(p.y,q.y,t),
                    VisualDepthRules.SmoothRadius(before.z,p.z,q.z,after.z,t));
            }
            profile=points;sides+=12;int stride=sides+1,rings=profile.Length,n=rings*stride;
            var v=new Vector3[n+2];var uv=new Vector2[n+2];var indices=new int[((rings-1)*sides*2+sides*2)*3];int k=0;
            for(int y=0;y<rings;y++)for(int x=0;x<=sides;x++){
                float originalY=y*.75f;
                float walk=(x%sides)*(Mathf.PI*2/sides)+twist*originalY;float ax=Mathf.Cos(walk),az=Mathf.Sin(walk);
                float ripple=1+lobe*Mathf.Cos(walk*harmonics+originalY*.45f);var spec=profile[y];
                var p=new Vector3(ax*spec.x*ripple,spec.y,az*spec.z*ripple);
                if(skull&&p.z>0){float eye=Mathf.Exp(-Mathf.Pow((Mathf.Abs(p.x)-.16f)/.10f,2)-Mathf.Pow((p.y-.09f)/.11f,2));p.z-=eye*.105f;float cheek=Mathf.Exp(-Mathf.Pow((Mathf.Abs(p.x)-.27f)/.12f,2)-Mathf.Pow((p.y+.11f)/.13f,2));p.z+=cheek*.055f;}
                int i=y*stride+x;v[i]=p;uv[i]=new Vector2(x/(float)sides,y/(float)(rings-1));
            }
            for(int y=0;y<rings-1;y++)for(int x=0;x<sides;x++){int a=y*stride+x,b=a+1,c=a+stride,d=b+stride;indices[k++]=a;indices[k++]=c;indices[k++]=b;indices[k++]=b;indices[k++]=c;indices[k++]=d;}
            int bottom=n,top=n+1;v[bottom]=new Vector3(0,profile[0].y,0);v[top]=new Vector3(0,profile[rings-1].y,0);
            uv[bottom]=new Vector2(.5f,0);uv[top]=new Vector2(.5f,1);
            for(int x=0;x<sides;x++){indices[k++]=bottom;indices[k++]=x;indices[k++]=x+1;indices[k++]=top;indices[k++]=(rings-1)*stride+x+1;indices[k++]=(rings-1)*stride+x;}
            var mesh=new Mesh{name=name};mesh.vertices=v;mesh.uv=uv;mesh.triangles=indices;
            FinishSeamed(mesh,rings,sides);return mesh;
        }
        static void FinishSeamed(Mesh mesh,int rings,int sides){
            mesh.RecalculateNormals();
            var normals=mesh.normals;int stride=sides+1;
            for(int y=0;y<rings;y++){int a=y*stride,b=a+sides;Vector3 normal=(normals[a]+normals[b]).normalized;normals[a]=normals[b]=normal;}
            mesh.normals=normals;mesh.RecalculateTangents();mesh.RecalculateBounds();
        }
        public static Mesh Tendril()
        {
            const int rings=20,sides=12,stride=sides+1;var v=new Vector3[rings*stride+2];var uv=new Vector2[v.Length];var tri=new int[((rings-1)*sides*2+sides*2)*3];int at=0;
            for(int i=0;i<rings;i++){float t=i/(float)(rings-1);float y=.49f-t*1.04f;float center=.19f*t*t;float r=Mathf.Lerp(.104f,.022f,t)*(1+.09f*Mathf.Cos(t*10*Mathf.PI));
                for(int j=0;j<=sides;j++){float a=(j%sides)*Mathf.PI*2/sides;int k=i*stride+j;v[k]=new Vector3(center+r*Mathf.Cos(a),y,r*Mathf.Sin(a));uv[k]=new Vector2(j/(float)sides,t);}}
            for(int i=0;i<rings-1;i++)for(int j=0;j<sides;j++){int a=i*stride+j,b=a+1,c=a+stride,d=b+stride;tri[at++]=a;tri[at++]=b;tri[at++]=c;tri[at++]=b;tri[at++]=d;tri[at++]=c;}
            int cap=rings*stride;v[cap]=new Vector3(0,.49f,0);v[cap+1]=new Vector3(.19f,-.55f,0);uv[cap]=new Vector2(.5f,0);uv[cap+1]=new Vector2(.5f,1);
            for(int j=0;j<sides;j++){tri[at++]=cap;tri[at++]=j+1;tri[at++]=j;tri[at++]=cap+1;tri[at++]=(rings-1)*stride+j;tri[at++]=(rings-1)*stride+j+1;}
            var m=new Mesh{name="Curved segmented tendril"};m.vertices=v;m.uv=uv;m.triangles=tri;FinishSeamed(m,rings,sides);return m;
        }
        public static Mesh Torus()
        {
            const int n=32,m=8;var v=new Vector3[n*m];var uv=new Vector2[n*m];var t=new int[n*m*6];int k=0;
            for(int i=0;i<n;i++){float a=i*2*Mathf.PI/n;for(int j=0;j<m;j++){float b=j*2*Mathf.PI/m;float r=1+.12f*Mathf.Cos(b);int x=i*m+j;v[x]=new Vector3(Mathf.Cos(a)*r,.12f*Mathf.Sin(b),Mathf.Sin(a)*r);uv[x]=new Vector2(i/(float)n,j/(float)m);int c=((i+1)%n)*m+j,d=i*m+(j+1)%m,e=((i+1)%n)*m+(j+1)%m;t[k++]=x;t[k++]=d;t[k++]=c;t[k++]=d;t[k++]=e;t[k++]=c;}}
            var mesh=new Mesh{name="Chased bronze iris ring"};mesh.vertices=v;mesh.uv=uv;mesh.triangles=t;mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;
        }
        public static Mesh PlatformEdge(float radius)
        {
            const int n=96;var v=new Vector3[n*4];var uv=new Vector2[n*4];var tri=new int[n*6];
            for(int i=0;i<n;i++){float a=i*Mathf.PI*2/n,b=(i+1)*Mathf.PI*2/n;var d0=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));var d1=new Vector3(Mathf.Cos(b),0,Mathf.Sin(b));int k=i*4;
                v[k]=d0*radius;v[k+1]=d1*radius;v[k+2]=d0*(radius-.25f)+Vector3.down*(1.15f+.22f*Mathf.Sin(i*.73f));v[k+3]=d1*(radius-.25f)+Vector3.down*(1.15f+.22f*Mathf.Sin((i+1)*.73f));
                uv[k]=new Vector2(i*.3f,1);uv[k+1]=new Vector2((i+1)*.3f,1);uv[k+2]=new Vector2(i*.3f,0);uv[k+3]=new Vector2((i+1)*.3f,0);
                int t=i*6;tri[t]=k;tri[t+1]=k+1;tri[t+2]=k+2;tri[t+3]=k+1;tri[t+4]=k+3;tri[t+5]=k+2;
            }
            var m=new Mesh{name="Floating arena stone rim"};m.vertices=v;m.uv=uv;m.triangles=tri;m.RecalculateNormals();m.RecalculateBounds();return m;
        }
    }
}
