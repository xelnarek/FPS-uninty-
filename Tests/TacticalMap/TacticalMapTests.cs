using System;
using System.Collections.Generic;
using EmberArena;
static class TacticalMapTests
{
    static void Check(bool success,string label){if(!success)throw new Exception(label);}
    static List<CaptionBox> Reserved(float w,float h,int layout){
        var list=new List<CaptionBox>();void Reserve(float x,float y,float a,float b)=>list.Add(new CaptionBox(x-a*.5f,y-b*.5f,a,b));
        list.Add(new CaptionBox(0,h-230,225,230));list.Add(new CaptionBox(w-250,h-235,250,235));
        Reserve(w*.5f,h-35,230,70);Reserve(w*.5f,h-91,330,52);Reserve(w*.5f,h-135,340,30);Reserve(w*.5f,h-180,300,45);
        Reserve(w*.5f,h*.5f,116,112);Reserve(w*.5f,14,248,19);
        foreach(var b in CaptionLayout.TouchArtwork(w,h,layout))list.Add(b);
        for(int i=0;i<EditorialUi.TouchCount;i++){var r=EditorialUi.TouchCell(i,layout,w,h);Reserve(r.X+w*.5f,r.Y+h*.5f,r.W,r.H);}
        return list;
    }
    static void Main(){
        var p=TacticalMapRules.Project(24,0);Check(p.X==1&&p.Y==0,"edge radius");p=TacticalMapRules.Project(24,24);Check(Math.Abs(p.X*p.X+p.Y*p.Y-1)<.0001,"diagonal clamp");
        p=TacticalMapRules.Project(float.MaxValue,float.MaxValue);Check(Math.Abs(p.X*p.X+p.Y*p.Y-1)<.001,"extreme edge clamp");p=TacticalMapRules.Project(float.NaN,0);Check(p.X==0&&p.Y==0,"nonfinite safe");
        Check(TacticalMapRules.Visible(81,9,true,false)&&!TacticalMapRules.Visible(81.01f,9,true,false)&&!TacticalMapRules.Visible(1,9,false,false)&&!TacticalMapRules.Visible(1,9,true,true)&&!TacticalMapRules.Visible(625,30,true,false)&&!TacticalMapRules.Visible(1,float.NaN,true,false),"fog/frustum/occlusion/r24 limits");
        int visible=0,hidden=0;
        foreach(var size in new[]{(960f,540f),(1100f,540f),(864f,510f),(540f,960f),(490f,860f)})for(int layout=0;layout<ArenaControlRules.LayoutCount;layout++){
            var list=Reserved(size.Item1,size.Item2,layout);if(CaptionLayout.TryPlace(size.Item1,size.Item2,list,out var c,out var w)){list.Add(c);list.Add(w);}
            if(TacticalMapRules.TryPlacePreferred(size.Item1,size.Item2,list,out var box)){Check(TacticalMapRules.Clear(box,size.Item1,size.Item2,list),"map overlaps reserved area "+size+" layout "+layout);visible++;}else hidden++;
        }
        Check(visible>=16,"map available for practical landscape and portrait areas, available="+visible);
        // A crowded 16:9 screen with empty space below the left HUD rail.
        var crowded=new List<CaptionBox>{new CaptionBox(0,250,235,290),new CaptionBox(105,0,855,540),new CaptionBox(0,0,105,135)};
        Check(TacticalMapRules.TryPlacePreferred(960,540,crowded,out var fallback)&&TacticalMapRules.Clear(fallback,960,540,crowded)&&fallback.X<105,"empty rail fallback without overlay");Check(TacticalMapRules.Clear(new CaptionBox(fallback.X-.1f,fallback.Y-.1f,fallback.W+.2f,fallback.H+.2f),960,540,crowded),"reserve for real canvas transform rounding");
        Check(!TacticalMapRules.TryPlace(100,100,new[]{new CaptionBox(0,0,100,100)},out _),"tight screen hides rather than overlaps");
        Console.WriteLine("TACTICAL MAP PASS: fog/frustum/occlusion, boundary, "+visible+" safe placements / "+hidden+" hidden crowded layouts");
    }
}
