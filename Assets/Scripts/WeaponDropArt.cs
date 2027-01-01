using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace EmberArena
{
    // Original low-allocation meshes and first-person silhouettes for the three rare drops.
    // These are runtime-authored meshes, not reused enemy meshes or store assets.
    public static class WeaponDropArt
    {
        public static Mesh RepeaterProjectile()
        {
            var v=new List<Vector3>(64);var t=new List<int>(120);
            AddSpike(v,t,Vector3.zero,Vector3.forward,.98f,.105f,8);
            AddSpike(v,t,new Vector3(-.12f,0,-.22f),Vector3.forward,.34f,.038f,5);
            AddSpike(v,t,new Vector3(.12f,0,-.22f),Vector3.forward,.34f,.038f,5);
            return Finish("Rift Repeater / needle",v,t);
        }

        public static Mesh GravityProjectile()
        {
            const int segments=12,rings=8;
            var v=new Vector3[(segments+1)*(rings+1)];
            var uv=new Vector2[v.Length];
            var t=new int[segments*rings*6];
            for(int y=0;y<=rings;y++)
            {
                float latitude=Mathf.PI*y/rings;
                float sy=Mathf.Cos(latitude),ring=Mathf.Sin(latitude);
                for(int x=0;x<=segments;x++)
                {
                    float longitude=2*Mathf.PI*x/segments;
                    int i=y*(segments+1)+x;
                    v[i]=new Vector3(ring*Mathf.Cos(longitude),sy,ring*Mathf.Sin(longitude));
                    uv[i]=new Vector2(x/(float)segments,y/(float)rings);
                }
            }
            int k=0;
            for(int y=0;y<rings;y++)for(int x=0;x<segments;x++)
            {
                int a=y*(segments+1)+x,b=a+segments+1;
                t[k++]=a;t[k++]=b;t[k++]=a+1;
                t[k++]=a+1;t[k++]=b;t[k++]=b+1;
            }
            var mesh=new Mesh{name="Gravity Maul / caged singularity"};
            mesh.vertices=v;mesh.uv=uv;mesh.triangles=t;mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }

        public static Mesh SoulProjectile()
        {
            var v=new List<Vector3>(120);var t=new List<int>(240);
            AddSpike(v,t,new Vector3(0,0,-.04f),Vector3.forward,.90f,.09f,7);
            AddSpike(v,t,new Vector3(-.16f,0,-.09f),new Vector3(-.22f,0,1),.68f,.055f,6);
            AddSpike(v,t,new Vector3(.16f,0,-.09f),new Vector3(.22f,0,1),.68f,.055f,6);
            return Finish("Soul Ripper / triune barb",v,t);
        }

        static void AddSpike(List<Vector3> vertices,List<int> triangles,Vector3 center,Vector3 direction,
            float length,float radius,int sides)
        {
            Vector3 axis=direction.normalized;
            Vector3 right=Vector3.Cross(axis,Vector3.up);
            if(right.sqrMagnitude<.001f)right=Vector3.Cross(axis,Vector3.right);
            right.Normalize();Vector3 up=Vector3.Cross(right,axis).normalized;
            float[] along={-.18f*length,.08f*length,.78f*length};
            float[] widths={radius*.52f,radius,radius*.43f};
            int start=vertices.Count;
            for(int ring=0;ring<along.Length;ring++)
                for(int i=0;i<sides;i++)
                {
                    float a=2*Mathf.PI*i/sides;
                    vertices.Add(center+axis*along[ring]+(right*Mathf.Cos(a)+up*Mathf.Sin(a))*widths[ring]);
                }
            for(int ring=0;ring<2;ring++)for(int i=0;i<sides;i++)
            {
                int a=start+ring*sides+i,b=start+ring*sides+(i+1)%sides;
                int c=start+(ring+1)*sides+(i+1)%sides,d=start+(ring+1)*sides+i;
                triangles.Add(a);triangles.Add(b);triangles.Add(c);
                triangles.Add(a);triangles.Add(c);triangles.Add(d);
            }
            int tip=vertices.Count;vertices.Add(center+axis*length);
            for(int i=0;i<sides;i++)
            {
                triangles.Add(start+2*sides+i);
                triangles.Add(start+2*sides+(i+1)%sides);
                triangles.Add(tip);
            }
            int cap=vertices.Count;vertices.Add(center+axis*along[0]);
            for(int i=0;i<sides;i++)
            {
                triangles.Add(cap);triangles.Add(start+(i+1)%sides);triangles.Add(start+i);
            }
        }

        static Mesh Finish(string name,List<Vector3> vertices,List<int> triangles)
        {
            var mesh=new Mesh{name=name};
            if(vertices.Count>65535)mesh.indexFormat=IndexFormat.UInt32;
            mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }

        public static Mesh ProjectileMesh(RetroAssets assets,DropWeaponKind kind)
            =>kind==DropWeaponKind.RiftRepeater?assets.WeaponRepeaterProjectile:
              kind==DropWeaponKind.GravityMaul?assets.WeaponGravityProjectile:
              kind==DropWeaponKind.SoulRipper?assets.WeaponSoulProjectile:assets.Dagger;

        public static Material ProjectileMaterial(RetroAssets assets,DropWeaponKind kind)
            =>kind==DropWeaponKind.RiftRepeater?assets.WeaponRepeaterMaterial:
              kind==DropWeaponKind.GravityMaul?assets.WeaponGravityMaterial:
              kind==DropWeaponKind.SoulRipper?assets.WeaponSoulMaterial:assets.ProjectileEmber;

        static Transform Part(RetroAssets a,Transform parent,string name,Mesh mesh,Material mat,
            Vector3 pos,Vector3 scale,Vector3 rotation)
        {
            var t=a.MeshObject(parent,name,mesh,mat,pos).transform;
            t.localScale=scale;t.localRotation=Quaternion.Euler(rotation);return t;
        }

        public static void BuildHeldModels(RetroAssets a,Transform hand,Transform[] models)
        {
            for(int i=0;i<3;i++)
            {
                var kind=(DropWeaponKind)(i+1);
                var root=new GameObject(Name(kind)).transform;root.SetParent(hand,false);
                root.localPosition=new Vector3(0,.075f,.105f);root.localRotation=Quaternion.identity;models[i]=root;
                if(kind==DropWeaponKind.RiftRepeater)
                {
                    Part(a,root,"Forged repeating barrel",a.WeaponRepeaterProjectile,a.Metal,new Vector3(0,.015f,.22f),
                        new Vector3(.52f,.52f,.70f),Vector3.zero);
                    Part(a,root,"Repeater ignition crystal",a.Gem,a.WeaponRepeaterMaterial,new Vector3(0,.045f,.02f),
                        new Vector3(.28f,.22f,.28f),new Vector3(0,0,45));
                    for(int j=0;j<3;j++)
                    {
                        var ring=Part(a,root,"Copper accelerator coil",a.IrisRim,a.Metal,
                            new Vector3(0,.015f,.10f+j*.14f),new Vector3(.15f,.12f,.15f),new Vector3(90,0,0));
                        ring.localScale*=1f-j*.12f;
                    }
                    for(int side=-1;side<=1;side+=2)
                        Part(a,root,"Side stabilizer",a.Dagger,a.Obsidian,new Vector3(side*.085f,.005f,.25f),
                            new Vector3(.26f,.27f,.75f),new Vector3(90,0,side*9));
                }
                else if(kind==DropWeaponKind.GravityMaul)
                {
                    Part(a,root,"Gravity maul haft",a.ShardSpine,a.Metal,new Vector3(0,-.005f,.04f),
                        new Vector3(.34f,.34f,1.28f),new Vector3(90,0,0));
                    Part(a,root,"Gravity maul head",a.WeaponGravityProjectile,a.WeaponGravityMaterial,
                        new Vector3(0,.045f,.38f),new Vector3(.46f,.46f,.46f),Vector3.zero);
                    Part(a,root,"Outer gyroscope",a.IrisRim,a.Verdigris,new Vector3(0,.045f,.38f),
                        new Vector3(.54f,.39f,.54f),new Vector3(28,0,18));
                    Part(a,root,"Inner gyroscope",a.IrisRim,a.Metal,new Vector3(0,.045f,.38f),
                        new Vector3(.42f,.31f,.42f),new Vector3(-32,0,-26));
                }
                else
                {
                    Part(a,root,"Soul Ripper pronged head",a.WeaponSoulProjectile,a.WeaponSoulMaterial,
                        new Vector3(0,.015f,.30f),new Vector3(.58f,.58f,.56f),Vector3.zero);
                    Part(a,root,"Soul Ripper haft",a.ShardSpine,a.Metal,new Vector3(0,-.01f,.025f),
                        new Vector3(.27f,.27f,1.22f),new Vector3(90,0,0));
                    for(int j=0;j<3;j++)
                    {
                        var link=Part(a,root,"Suspended chain link",a.IrisRim,a.Verdigris,
                            new Vector3(0,.02f,-.08f+j*.105f),new Vector3(.105f,.075f,.105f),
                            new Vector3(90,j*31,0));
                        link.localScale*=1f-j*.08f;
                    }
                    for(int side=-1;side<=1;side+=2)
                        Part(a,root,"Hooked side barb",a.Crescent,a.Metal,new Vector3(side*.105f,.02f,.30f),
                            new Vector3(.30f,.38f,.30f),new Vector3(-20,0,side*53));
                }
                root.gameObject.SetActive(false);
            }
        }

        public static string Name(DropWeaponKind kind)=>WeaponDropRules.Name(kind);
    }
}
