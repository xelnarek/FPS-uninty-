using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace EmberArena
{
    // One world-space mesh and material. No physics, extra lights, RNG or per-frame geometry allocations.
    public sealed class LivingArchitecture:MonoBehaviour
    {
        GameLoopManager game;
        Material skin;
        Mesh mesh;
        MeshRenderer surface;
        bool safeMesh;
        static readonly int PhaseId=Shader.PropertyToID("_Phase"), AttentionId=Shader.PropertyToID("_Attention");
        static Vector3 Direction(float angle)=>new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
        public void Setup(GameLoopManager owner,RetroAssets assets)
        {
            game=owner;
            var shader=Resources.Load<Shader>("LivingCathedral");
            if(!shader||!shader.isSupported)return;
            skin=assets.Own(new Material(shader));
            var vertices=new List<Vector3>(LivingArchitectureRules.VertexBudget);
            var normals=new List<Vector3>(LivingArchitectureRules.VertexBudget);
            var tex=new List<Vector2>(LivingArchitectureRules.VertexBudget);
            var faces=new List<int>(LivingArchitectureRules.VertexBudget*6);
            const int sides=6;
            // Each path is tubular, tapering, with longitudinal UV for pulses. Six sides and
            // interpolated normals are sufficient at this distance; no transparency/overdraw.
            void Tube(System.Func<float,Vector3> path,int segments,float width,float phase)
            {
                int start=vertices.Count;
                for(int j=0;j<=segments;j++){
                    float u=j/(float)segments;
                    Vector3 p=path(u);
                    Vector3 axis=(path(Mathf.Min(1,u+.01f))-path(Mathf.Max(0,u-.01f))).normalized;
                    Vector3 a=Vector3.Cross(axis,Vector3.up);
                    if(a.sqrMagnitude<.01f)a=Vector3.Cross(axis,Vector3.right);
                    a.Normalize();Vector3 b=Vector3.Cross(axis,a).normalized;
                    float thickness=width*Mathf.Lerp(1f,.32f,u)*(1+.18f*Mathf.Sin(u*21+phase));
                    for(int i=0;i<sides;i++){
                        float phi=i*Mathf.PI*2/sides;
                        Vector3 n=a*Mathf.Cos(phi)+b*Mathf.Sin(phi);vertices.Add(p+n*thickness);
                        normals.Add(n);tex.Add(new Vector2(u,phase));
                        if(j==segments)continue;
                        int k=start+j*sides+i,l=start+j*sides+(i+1)%sides;
                        faces.Add(k);faces.Add(l);faces.Add(k+sides);
                        faces.Add(l);faces.Add(l+sides);faces.Add(k+sides);
                    }
                }
            }
            int pillars=LivingArchitectureRules.Pillars;
            for(int i=0;i<pillars;i++){
                float angle=i*Mathf.PI*2/pillars,next=(i+1)*Mathf.PI*2/pillars;
                Vector3 n=Direction(angle),side=Vector3.Cross(Vector3.up,n);
                Vector3 origin=n*27.15f;
                Vector3 Main(float u)=>origin+Vector3.up*Mathf.Lerp(-1.3f,8.35f,u)+side*(.42f*Mathf.Sin(u*9+i))+
                    n*(.15f*Mathf.Sin(u*16+i));
                Tube(Main,12,.35f,i*.72f);
                for(int sign=-1;sign<=1;sign+=2){
                    Vector3 root=Main(sign<0?.35f:.47f);
                    Vector3 Branch(float u)=>root+Vector3.up*(4.9f*u)+side*(sign*(.95f*Mathf.Sin(u*2.35f)))+
                        n*(.18f*Mathf.Sin(u*8+sign));
                    Tube(Branch,8,.24f,i*.72f+sign*.9f);
                }
                // Root-like growth follows the existing cathedral arch, inset from masonry.
                Vector3 p=n*28.7f,q=Direction(next)*28.7f,mid=(p+q)*.5f,across=(q-p).normalized;
                Vector3 radial=mid.normalized;
                float half=Vector3.Distance(p,q)*.5f;
                for(int sign=-1;sign<=1;sign+=2){
                    Vector3 Arch(float u)=>mid+across*(sign*half*Mathf.Cos(u*Mathf.PI*.5f))-radial*.79f+
                        Vector3.up*(7.6f+4.0f*u+.20f*Mathf.Sin(u*12+i));
                    Tube(Arch,9,.23f,i*.72f+sign*.4f);
                }
            }
            safeMesh=vertices.Count<=LivingArchitectureRules.VertexBudget;
            foreach(var v in vertices)if(v.x*v.x+v.z*v.z<LivingArchitectureRules.InnerRadius*LivingArchitectureRules.InnerRadius)safeMesh=false;
            if(!safeMesh)return;
            mesh=assets.Own(new Mesh{name="Organic cathedral veins"});mesh.SetVertices(vertices);mesh.SetNormals(normals);
            mesh.SetUVs(0,tex);mesh.SetTriangles(faces,0);mesh.RecalculateBounds();
            var bounds=mesh.bounds;bounds.Expand(.18f);mesh.bounds=bounds;
            var node=assets.MeshObject(transform,"Żywa katedra — naczynia",mesh,skin,Vector3.zero);
            surface=node.GetComponent<MeshRenderer>();surface.shadowCastingMode=ShadowCastingMode.Off;surface.receiveShadows=false;surface.enabled=false;
        }
        void LateUpdate(){Pose();}
        void Pose()
        {
            if(!surface||!game.Player||!game.Renderer||!game.Pool||!game.Prologue)return;
            bool visible=(game.Playing||game.Paused)&&!game.Prologue.Active&&(!game.Presentation||!game.Presentation.OpenActive);surface.enabled=visible;
            if(!visible)return;
            float phase=LivingArchitectureRules.Phase(game.GameTime,game.Player.ReduceMotion,game.Renderer.Quality);
            float intensity=LivingArchitectureRules.Intensity(game.Sanity.Value,game.Pool.ActiveBoss!=null,game.Player.ReduceMotion,game.Renderer.Quality);
            skin.SetFloat(PhaseId,phase);skin.SetFloat(AttentionId,intensity);
        }
        public float SmokePhase(){if(!game.SmokeMode||!surface)return -1;Pose();return skin.GetFloat(PhaseId);}
        public bool VerifySmoke()
        {
            if(!game.SmokeMode||!surface||!safeMesh||!mesh||!skin.shader.isSupported)return false;Pose();
            bool inView=false;
            for(int i=0;i<LivingArchitectureRules.Pillars;i++){
                var point=game.Player.View.WorldToViewportPoint(Direction(i*Mathf.PI*2/LivingArchitectureRules.Pillars)*27.15f+Vector3.up*4.8f);
                if(point.z>0&&point.x>.02f&&point.x<.98f&&point.y>.02f&&point.y<.98f){inView=true;break;}
            }
            return surface.enabled&&mesh.vertexCount>3000&&mesh.vertexCount<=LivingArchitectureRules.VertexBudget&&
                inView&&
                surface.shadowCastingMode==ShadowCastingMode.Off&&!surface.receiveShadows&&
                !surface.GetComponent<Collider>()&&!surface.GetComponent<Light>()&&!surface.GetComponent<EnemyBase>();
        }
    }
}
