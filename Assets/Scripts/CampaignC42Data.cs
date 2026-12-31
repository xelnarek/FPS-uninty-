using System;
using System.Collections.Generic;
using System.IO;

namespace EmberArena
{
    // JsonUtility-compatible manifest subset. Nested fixedAnchors/bounds are
    // deliberately not deserialized: canonical anchor logic is pure C42Rules,
    // and binary bounds are independently validated instead of trusting JSON.
    [Serializable] public sealed class CampaignC42Manifest
    {
        public string schema,id,mode;
        public bool activeByDefault;
        public float floorRadius,safeRadius;
        public float[] heroStart;
        public Floor floorCollision;
        public Spawns spawnRing;
        public Zone[] zones;
        public Chunk[] visualChunks;
        public Solid[] colliders;
        [Serializable] public sealed class Floor{public string kind;public float radius,y,voidRecoveryY;public int segments;}
        [Serializable] public sealed class Spawns{public float min,max,minPlayerDistance;public int anchorCount;}
        [Serializable] public sealed class Zone{public string id,name,profile;public float[] center;public float angleDegrees;}
        [Serializable] public sealed class Chunk{public string file,zone,material;public int lod,vertices,indices,triangles;}
        [Serializable] public sealed class Solid
        {
            public string id,kind;public float[] center,size;
            public float yaw,width,length,rise,bottom,slopeDegrees;
            public bool highAtPositiveZ,walkableTop;
        }

        public const int ChunksPerLod=10, SolidCount=32;
        static bool F(float f)=>CampaignC42Rules.Finite(f);
        static bool V3(float[] v)=>v!=null&&v.Length==3&&F(v[0])&&F(v[1])&&F(v[2]);
        static bool Near(float f,float expected,float eps=.0002f)=>F(f)&&Math.Abs(f-expected)<=eps;
        static bool Fail(string why,out string error){error=why;return false;}
        static bool ZoneId(string s)=>s=="Zone1"||s=="Zone2"||s=="Zone3"||s=="Zone4";

        public bool Validate(out string error)
        {
            if(schema!="ember.campaign-map.c42.v1"||id!="campaign-c42-ritual-complex"||mode!="FutureCampaignOnly"||activeByDefault)return Fail("wrong map schema/id/mode",out error);
            if(!Near(floorRadius,CampaignC42Rules.FloorRadius)||!Near(safeRadius,CampaignC42Rules.SafeRadius)||
                floorCollision==null||floorCollision.kind!="flatDisk"||floorCollision.segments!=160||!Near(floorCollision.radius,floorRadius)||!Near(floorCollision.y,0)||!Near(floorCollision.voidRecoveryY,-.7f))
                return Fail("unsafe floor or guard",out error);
            if(!V3(heroStart)||!Near(heroStart[0],0)||!Near(heroStart[1],.12f)||!Near(heroStart[2],0))return Fail("unsafe hub",out error);
            if(spawnRing==null||spawnRing.anchorCount!=CampaignC42Rules.AnchorCount||!Near(spawnRing.min,CampaignC42Rules.SpawnMin)||!Near(spawnRing.max,CampaignC42Rules.SpawnMax)||!Near(spawnRing.minPlayerDistance,CampaignC42Rules.MinSpawnDistance))
                return Fail("invalid spawn contract",out error);
            if(zones==null||zones.Length!=4||visualChunks==null||visualChunks.Length!=ChunksPerLod*2||colliders==null||colliders.Length!=SolidCount)
                return Fail("unexpected map counts",out error);
            var ids=new HashSet<string>();
            foreach(var zone in zones)
                if(zone==null||!ZoneId(zone.id)||!ids.Add(zone.id)||string.IsNullOrEmpty(zone.name)||!V3(zone.center)||!Near(zone.center[1],0)||!F(zone.angleDegrees)||zone.angleDegrees<0||zone.angleDegrees>=360)
                    return Fail("invalid/duplicate zone",out error);
            ids.Clear();var totalsV=new int[2];var totalsT=new int[2];
            foreach(var c in visualChunks)
            {
                if(c==null||!(c.zone=="Floor"||ZoneId(c.zone))||!(c.material=="Stone"||c.material=="Bronze")||c.lod<0||c.lod>1||
                    c.file!="C42_"+c.zone+"_"+c.material+"_LOD"+c.lod+".bytes"||!ids.Add(c.file)||
                    c.vertices<3||c.vertices>CampaignC42Payload.MaxVertices||c.indices<3||c.indices>CampaignC42Payload.MaxIndices||c.indices%3!=0||c.triangles!=c.indices/3)
                    return Fail("invalid/duplicate chunk",out error);
                totalsV[c.lod]+=c.vertices;totalsT[c.lod]+=c.triangles;
            }
            if(totalsV[0]>14000||totalsT[0]>8000||totalsV[1]>4500||totalsT[1]>3000||totalsT[1]>=totalsT[0]*.5f)return Fail("LOD budget exceeded",out error);
            ids.Clear();int platforms=0,ramps=0,covers=0,totems=0;
            foreach(var s in colliders)
            {
                if(s==null||string.IsNullOrEmpty(s.id)||!ids.Add(s.id)||!V3(s.center)||!F(s.yaw)||Math.Abs(s.yaw)>360)return Fail("invalid/duplicate solid",out error);
                int delim=s.id.IndexOf('_');if(delim<1||!ZoneId(s.id.Substring(0,delim)))return Fail("invalid solid id",out error);
                string part=s.id.Substring(delim+1);float w,d;
                if(s.kind=="box")
                {
                    if(!V3(s.size)||s.size[0]<=0||s.size[1]<=0||s.size[2]<=0||s.size[0]>12||s.size[1]>5.2f||s.size[2]>12||
                        s.center[1]-s.size[1]*.5f<-.005f||s.center[1]+s.size[1]*.5f>5.2f)return Fail("unsafe box",out error);
                    w=s.size[0];d=s.size[2];
                    if(part=="terrace"&&s.walkableTop&&Near(s.size[1],.95f))platforms++;
                    else if((part=="cover_-1"||part=="cover_1")&&!s.walkableTop)covers++;
                    else if((part=="totem_plinth"&&s.walkableTop)||(part=="totem_collar"&&!s.walkableTop)||(part=="totem_core"&&!s.walkableTop))totems++;
                    else return Fail("unexpected solid kind/id",out error);
                }
                else if(s.kind=="wedge")
                {
                    if(!(part=="inner_ramp"||part=="outer_ramp")||s.highAtPositiveZ!=(part=="inner_ramp")||!s.walkableTop||
                        !Near(s.center[1],0)||!Near(s.bottom,-.08f)||!Near(s.rise,.95f)||!CampaignC42Rules.ValidRamp(s.rise,s.length,s.width)||
                        s.width>8||s.length>8||!Near(s.slopeDegrees,(float)(Math.Atan(s.rise/s.length)*180/Math.PI),.001f))return Fail("unsafe ramp",out error);
                    w=s.width;d=s.length;ramps++;
                }
                else return Fail("unknown collider kind",out error);
                double a=s.yaw*Math.PI/180,cs=Math.Cos(a),sn=Math.Sin(a);
                // Reject geometry intrusion into spawn annulus or the clear hub.
                for(int u=-1;u<=1;u+=2)for(int v=-1;v<=1;v+=2)
                {
                    double x=s.center[0]+cs*u*w*.5+sn*v*d*.5,z=s.center[2]-sn*u*w*.5+cs*v*d*.5;
                    if(x*x+z*z>=33.1*33.1)return Fail("solid enters spawn ring",out error);
                }
                double hu=Math.Abs(cs*s.center[0]-sn*s.center[2])-w*.5,hv=Math.Abs(sn*s.center[0]+cs*s.center[2])-d*.5;
                hu=Math.Max(0,hu);hv=Math.Max(0,hv);if(hu*hu+hv*hv<=100)return Fail("solid enters clear hub",out error);
            }
            if(platforms!=4||ramps!=8||covers!=8||totems!=12)return Fail("missing required solid roles",out error);
            // Validate actual terrace joins and all canonical spawn anchors.
            foreach(var solid in colliders)
            {
                if(solid.kind=="wedge")
                {
                    Solid terrace=null;string prefix=solid.id.Substring(0,solid.id.IndexOf('_'));
                    foreach(var b in colliders)if(b.id==prefix+"_terrace"){terrace=b;break;}
                    if(terrace==null||!Near(terrace.yaw,solid.yaw)||!Near(terrace.center[1]+terrace.size[1]*.5f,solid.rise)||solid.width>terrace.size[0])
                        return Fail("ramp terrace mismatch",out error);
                    double a=terrace.yaw*Math.PI/180,cs=Math.Cos(a),sn=Math.Sin(a);
                    double dx=solid.center[0]-terrace.center[0],dz=solid.center[2]-terrace.center[2];
                    double u=cs*dx-sn*dz,v=sn*dx+cs*dz;
                    double edge=v+(solid.highAtPositiveZ?.5:-.5)*solid.length;
                    double target=(solid.highAtPositiveZ?-.5:.5)*terrace.size[2];
                    if(Math.Abs(u)>.001||Math.Abs(edge-target)>.001)return Fail("ramp endpoint gap",out error);
                }
                float w=solid.kind=="box"?solid.size[0]:solid.width,d=solid.kind=="box"?solid.size[2]:solid.length;
                double yaw=solid.yaw*Math.PI/180,cs2=Math.Cos(yaw),sn2=Math.Sin(yaw);
                for(int i=0;i<CampaignC42Rules.AnchorCount;i++)
                {
                    double a=i*2*Math.PI/CampaignC42Rules.AnchorCount;
                    double dx=CampaignC42Rules.AnchorRadius*Math.Cos(a)-solid.center[0],dz=CampaignC42Rules.AnchorRadius*Math.Sin(a)-solid.center[2];
                    double u=Math.Max(0,Math.Abs(cs2*dx-sn2*dz)-w*.5),v=Math.Max(0,Math.Abs(sn2*dx+cs2*dz)-d*.5);
                    if(u*u+v*v<16)return Fail("spawn anchor clearance",out error);
                }
            }
            error=null;return true;
        }
    }

    // Strict LE binary decoder. No Unity dependencies: malformed payloads can
    // be rejected in fast console tests without opening the scene/editor.
    public sealed class CampaignC42Payload
    {
        public const int MaxVertices=4000,MaxIndices=18000;
        public readonly float[] Records;public readonly int[] Indices;
        public int VertexCount=>Records.Length/8;
        CampaignC42Payload(float[] records,int[] indices){Records=records;Indices=indices;}
        static bool Fail(string why,out CampaignC42Payload payload,out string error){payload=null;error=why;return false;}
        public static bool TryDecode(byte[] raw,int expectedV,int expectedI,out CampaignC42Payload payload,out string error)
        {
            if(raw==null||raw.Length<12||raw[0]!=67||raw[1]!=52||raw[2]!=50||raw[3]!=77)return Fail("C42M header",out payload,out error);
            using(var br=new BinaryReader(new MemoryStream(raw,false)))
            {
                br.BaseStream.Position=4;int v=br.ReadInt32(),n=br.ReadInt32();
                if(v<3||v>MaxVertices||n<3||n>MaxIndices||n%3!=0||v!=expectedV||n!=expectedI||raw.Length!=12+v*32+n*2)
                    return Fail("C42M counts/length",out payload,out error);
                var records=new float[v*8];var idx=new int[n];
                for(int i=0;i<v;i++)
                {
                    int j=i*8;for(int k=0;k<8;k++){float f=br.ReadSingle();if(!CampaignC42Rules.Finite(f))return Fail("C42M non-finite vertex",out payload,out error);records[j+k]=f;}
                    double x=records[j],y=records[j+1],z=records[j+2],nx=records[j+3],ny=records[j+4],nz=records[j+5];
                    double norm=nx*nx+ny*ny+nz*nz;
                    if(x*x+z*z>42.001*42.001||y<-1.902||y>5.2||norm<.98*.98||norm>1.02*1.02||Math.Abs(records[j+6])>64||Math.Abs(records[j+7])>64)
                        return Fail("C42M bounds/normal/UV",out payload,out error);
                }
                for(int i=0;i<n;i++){int k=br.ReadUInt16();if(k>=v)return Fail("C42M index",out payload,out error);idx[i]=k;}
                for(int i=0;i<n;i+=3)
                {
                    int a=idx[i]*8,b=idx[i+1]*8,c=idx[i+2]*8;
                    double ux=records[b]-records[a],uy=records[b+1]-records[a+1],uz=records[b+2]-records[a+2];
                    double vx=records[c]-records[a],vy=records[c+1]-records[a+1],vz=records[c+2]-records[a+2];
                    double nx=uy*vz-uz*vy,ny=uz*vx-ux*vz,nz=ux*vy-uy*vx;
                    double dot=nx*(records[a+3]+records[b+3]+records[c+3])+ny*(records[a+4]+records[b+4]+records[c+4])+nz*(records[a+5]+records[b+5]+records[c+5]);
                    if(nx*nx+ny*ny+nz*nz<1e-16||dot<=0)return Fail("C42M degenerate/reversed triangle",out payload,out error);
                }
                payload=new CampaignC42Payload(records,idx);error=null;return true;
            }
        }
    }
}
