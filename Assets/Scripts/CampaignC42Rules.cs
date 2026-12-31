using System;

namespace EmberArena
{
    // Dormant, opt-in campaign map profile; no call sites in legacy survival.
    // Values match Resources/CampaignC42/CampaignC42.json. Do not substitute
    // these into the legacy ArenaRules or MobileAssistRules constants.
    public static class CampaignC42Rules
    {
        public const float FloorRadius=42f, SafeRadius=40.9f;
        public const float SpawnMin=34f, SpawnMax=39f, AnchorRadius=36.8f, MinSpawnDistance=12f;
        public const int AnchorCount=48;
        public static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        public static bool AtFloor(float x,float z)=>Finite(x)&&Finite(z)&&(double)x*x+(double)z*z<=(double)FloorRadius*FloorRadius;
        // Use double magnitude to avoid overflow for corrupt float inputs.
        public static bool Clamp(ref float x,ref float z)
        {
            if(!Finite(x)||!Finite(z)){x=z=0;return true;}
            double sq=(double)x*x+(double)z*z;
            if(sq<=(double)SafeRadius*SafeRadius)return false;
            double m=SafeRadius/Math.Sqrt(sq);x=(float)(x*m);z=(float)(z*m);return true;
        }
        // Hub is clear at every LOD. In a bad vertical state do not warp onto
        // arbitrary terrain or into cover: return to the known clear start.
        public static bool Recover(ref float x,ref float y,ref float z)
        {
            if(!Finite(x)||!Finite(z)||!Finite(y)||y<-.7f){x=z=0;y=.12f;return true;}
            return Clamp(ref x,ref z);
        }
        public static bool SpawnEligible(float x,float z,float playerX,float playerZ,float clearance)
        {
            if(!Finite(x)||!Finite(z)||!Finite(playerX)||!Finite(playerZ)||!Finite(clearance)||clearance<0||clearance>2.2f)return false;
            double rr=(double)x*x+(double)z*z;
            double dx=(double)x-playerX,dz=(double)z-playerZ;
            return rr>=SpawnMin*SpawnMin&&rr<=SpawnMax*SpawnMax&&rr<=(SafeRadius-clearance)*(SafeRadius-clearance)&&dx*dx+dz*dz>=MinSpawnDistance*MinSpawnDistance;
        }
        // Same 48 canonical anchors as map-data. Caller may reject blocked
        // areas with a query; no illegal last-attempt spawn fallback.
        public static bool TrySpawn(int start,float playerX,float playerZ,float clearance,Func<float,float,bool> clear,out float x,out float z)
        {
            x=z=0;int first=((start%AnchorCount)+AnchorCount)%AnchorCount;
            for(int i=0;i<AnchorCount;i++)
            {
                double a=(first+i*17)%AnchorCount*2*Math.PI/AnchorCount;
                float px=AnchorRadius*(float)Math.Cos(a),pz=AnchorRadius*(float)Math.Sin(a);
                if(SpawnEligible(px,pz,playerX,playerZ,clearance)&&(clear==null||clear(px,pz))){x=px;z=pz;return true;}
            }
            return false;
        }
        public static bool ValidRamp(float rise,float length,float width)=>Finite(rise)&&Finite(length)&&Finite(width)&&rise>0&&rise<=1.2f&&length>=4f&&width>=3.5f&&rise/length<=.25f;
    }
}
