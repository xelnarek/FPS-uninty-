using System;
using System.Collections.Generic;
namespace EmberArena
{
    public static class TacticalMapRules
    {
        public const int EnemyMarkerCap=10;
        public const float Radius=ArenaRules.Radius, RefreshSeconds=.20f;
        static readonly float[] Sizes={104,96,88,80,72};
        public readonly struct Point {public readonly float X,Y;public Point(float x,float y){X=x;Y=y;}}
        static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        public static Point Project(float x,float z,float radius=Radius){
            if(!Finite(x)||!Finite(z)||!Finite(radius)||radius<=0)return new Point(0,0);
            double norm=Math.Sqrt((double)x*x+(double)z*z);double scale=norm>radius?1d/norm:1d/radius;
            return new Point((float)(x*scale),(float)(z*scale));
        }
        public static bool Visible(float distanceSquared,float sight,bool inView,bool blocked,float radius=Radius){
            if(!inView||blocked||!Finite(sight)||!Finite(radius)||radius<=0||!Finite(distanceSquared)||sight<=0||distanceSquared<0)return false;
            sight=Math.Min(radius,sight);return distanceSquared<=sight*sight;
        }
        // Captions and fixed touch controls have priority. Search only at layout
        // changes, prefer the outer flanks; never force an overlay into cramped space.
        public static bool Clear(CaptionBox box,float w,float h,IList<CaptionBox> blocked){
            if(!box.Inside(w,h)||box.W<71.99f||box.W>104.01f||Math.Abs(box.H-box.W)>.01f)return false;
            for(int i=0;i<blocked.Count;i++)if(box.Overlaps(blocked[i],6))return false;
            return true;
        }
        // Prefer a gap between both HUD rails, but never hide a useful map just
        // because empty regions below those rails were conservatively reserved.
        public static bool TryPlacePreferred(float w,float h,IList<CaptionBox> blocked,out CaptionBox result){
            result=default;if(blocked==null)return false;
            var preferred=new List<CaptionBox>(blocked);
            float left=Math.Min(235,w*.26f),right=Math.Min(255,w*.27f);
            preferred.Add(new CaptionBox(0,0,left,h));preferred.Add(new CaptionBox(w-right,0,right,h));
            return TryPlace(w,h,preferred,out result)||TryPlace(w,h,blocked,out result);
        }
        public static bool TryPlace(float w,float h,IList<CaptionBox> blocked,out CaptionBox result){
            result=default;if(!Finite(w)||!Finite(h)||w<=16||h<=16||blocked==null)return false;
            const float margin=8,gap=7; // one logical pixel reserve for projected canvas rounding
            foreach(float size in Sizes){
                if(w<size+2*margin||h<size+2*margin)continue;
                float score=float.PositiveInfinity;
                // Candidate edges: screen, and immediately beside every reserved rectangle.
                for(int xi=-2;xi<blocked.Count*2;xi++){
                    float x=xi==-2?margin:xi==-1?w-size-margin:(xi%2==0?blocked[xi/2].X-size-gap:blocked[xi/2].X+blocked[xi/2].W+gap);
                    x=Math.Max(margin,Math.Min(w-size-margin,x));
                    for(int yi=-3;yi<blocked.Count*2;yi++){
                        float y=yi==-3?h*.55f-size*.5f:yi==-2?margin:yi==-1?h-size-margin:(yi%2==0?blocked[yi/2].Y-size-gap:blocked[yi/2].Y+blocked[yi/2].H+gap);
                        y=Math.Max(margin,Math.Min(h-size-margin,y));
                        float cost=Math.Min(x,w-size-x)*1.6f+Math.Abs(y-(h*.55f-size*.5f));
                        if(cost>=score)continue;
                        var candidate=new CaptionBox(x,y,size,size);bool clear=true;
                        for(int i=0;i<blocked.Count;i++)if(candidate.Overlaps(blocked[i],gap)){clear=false;break;}
                        if(clear){score=cost;result=candidate;}
                    }
                }
                if(!float.IsPositiveInfinity(score))return true;
            }
            return false;
        }
    }
}
