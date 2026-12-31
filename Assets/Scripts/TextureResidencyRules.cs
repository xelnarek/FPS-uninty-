using System;

namespace EmberArena
{
    // Unity's global mip streaming target is a soft budget for both streaming
    // and resident textures, not a hard VRAM cap. Never change importer mips
    // or force resident hero/weapon maps to lower resolution.
    public static class TextureResidencyRules
    {
        public static int BudgetMb(int quality,bool mobile,bool ultra,int ramMb,int graphicsMb)
        {
            quality=Math.Max(0,Math.Min(2,quality));
            if(mobile){
                // Mobile GPU shares system RAM; driver graphicsMemorySize is not
                // reliable for this purpose. Unknown devices retain old 96 MB cap.
                int target=quality==0?64:quality==1?96:192;
                int ramCap=ramMb>0?Math.Max(48,Math.Min(192,ramMb/32)):96;
                return Math.Min(target,ramCap);
            }
            int requested=quality==0?128:quality==1?192:ultra?640:384;
            // Normally keep 7/8 of known graphics memory outside this soft
            // texture target, for render targets, shadows, geometry and OS; 64 MB is the minimum practical target.
            int vramCap=graphicsMb>0?Math.Max(64,Math.Min(640,graphicsMb/8)):256;
            int ramLimit=ramMb>0?Math.Max(64,Math.Min(640,ramMb/16)):256;
            return Math.Min(requested,Math.Min(vramCap,ramLimit));
        }
    }
}
