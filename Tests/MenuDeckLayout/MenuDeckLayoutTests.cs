using System;
using EmberArena;

static class MenuDeckLayoutTests
{
    static int checks;
    static void Check(bool yes,string label){++checks;if(!yes)throw new Exception(label);}
    static void Main(){
        // Exact 16:9 design space, narrow safe areas, ultrawide and portrait.
        float[,] spaces={{960,540},{853,480},{780,438},{2400,1080},{540,960},{960,2133},{420,720},{480,270},{300,180},{960,400}};
        for(int i=0;i<spaces.GetLength(0);i++)for(int state=0;state<3;state++){
            float w=spaces[i,0],h=spaces[i,1];bool main=state==0;float scale=MenuDeckLayout.Scale(w,h),x=MenuDeckLayout.DockX(w,h,main);
            Check(MenuDeckLayout.Fits(w,h,main),"safe-area fit "+i+" / "+state);
            Check(scale>0&&scale<=1,"no enlargement or invalid scale");
            Check(Math.Abs(x)+MenuDeckLayout.Width*scale/2<=w/2-MenuDeckLayout.Margin+.001f,"horizontal containment");
            Check(MenuDeckLayout.Height*scale/2<=h/2-MenuDeckLayout.Margin+.001f,"vertical containment");
            bool wide=main&&w>=780&&w/h>=1.38f;
            Check(wide?x<0:x==0,"portrait/pause/death center; wide main left dock");
        }
        Check(MenuDeckLayout.Scale(960,540)==1,"reference landscape uses full typography");
        Check(MenuDeckLayout.Scale(540,960)>0.98f,"portrait uses nearly full design scale");
        Check(!MenuDeckLayout.Fits(16,16,true),"reject zero usable area");
        Console.WriteLine("MENU DECK LAYOUT PASS: "+checks+" checks across ten safe areas and three states");
    }
}
