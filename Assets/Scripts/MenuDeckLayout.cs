using System;

namespace EmberArena
{
    // Shared layout contract for the main/pause/results deck. Logical dimensions
    // match CanvasScaler's design space; only scale/alignment change at runtime.
    public static class MenuDeckLayout
    {
        public const float Width=532,Height=488,Margin=8,XpWidth=480;
        public const float ActionY=10,ModeY=-55,DestinationY=-110,UtilityY=-158;
        public static float Scale(float width,float height)
            =>Math.Max(0,Math.Min(1,Math.Min((width-Margin*2)/Width,(height-Margin*2)/Height)));
        public static float DockX(float width,float height,bool main)
        {
            float scale=Scale(width,height);
            // Tall phones and narrow/cutout viewports stay centered. Main menu
            // only docks left on wide screens to leave the living arena visible.
            if(!main||width<780||height<=0||width/height<1.38f)return 0;
            return -width*.5f+Math.Max(Margin,width*.045f)+Width*.5f*scale;
        }
        public static bool Fits(float width,float height,bool main)
        {
            if(width<=Margin*2||height<=Margin*2)return false;
            float scale=Scale(width,height),x=DockX(width,height,main);
            return Math.Abs(x)+Width*.5f*scale<=width*.5f-Margin+.001f&&Height*.5f*scale<=height*.5f-Margin+.001f;
        }
    }
}
