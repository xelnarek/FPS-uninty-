using System;
using EmberArena;
public static class EditorialUiTests
{
    static int checks;
    static void Check(bool passed,string why){checks++;if(!passed)throw new Exception(why);}
    public static void Main(){
        foreach(bool tall in new[]{false,true}){
            float w=EditorialUi.Width(tall),h=EditorialUi.Height(tall);
            for(int i=0;i<18;i++){
                var cell=EditorialUi.MainCell(i,tall,true);Check(cell.Inside(w,h),"Main safe "+i);
                for(int j=0;j<i;j++)Check(!cell.Overlap(EditorialUi.MainCell(j,tall,true)),"Main overlap "+i+"/"+j);
            }
            for(int i=0;i<HeroRules.Count;i++){
                var cell=EditorialUi.HeroRow(i,tall);Check(cell.H>=40&&cell.W>=160,"Hero hit area");
                for(int j=0;j<i;j++)Check(!cell.Overlap(EditorialUi.HeroRow(j,tall)),"Hero overlap");
            }
            for(int i=0;i<7;i++){
                var cell=EditorialUi.SettingRow(i,tall);Check(cell.H>=40&&cell.W>=460,"Settings hit area");
                for(int j=0;j<i;j++)Check(!cell.Overlap(EditorialUi.SettingRow(j,tall)),"Settings overlap");
            }
        }
        Check(EditorialUi.Form(2)=="Oko Burzy"&&EditorialUi.Form(4)=="Sierp"&&EditorialUi.Form(6)=="Gwiazda Popiołu","Real starting weapon");
        Check(EditorialUi.Stat(4,0)=="+35 PŻ"&&EditorialUi.Stat(1,1)=="+12%"&&EditorialUi.Stat(3,2)=="+20%"&&EditorialUi.Stat(4,3)=="+8%","Real class stats");
        Check(EditorialUi.Passive(5).Contains("25")&&EditorialUi.Passive(6).Contains("×2"),"Passive");
        foreach(var s in new[]{(960f,540f),(1920f,1080f),(720f,1060f),(500f,900f),(310f,540f),(860f,490f)}){
            bool tall=EditorialUi.Portrait(s.Item1,s.Item2);float w=EditorialUi.Width(tall),h=EditorialUi.Height(tall),k=EditorialUi.Scale(s.Item1,s.Item2,w,h);
            Check(w*k<=s.Item1-15.99f&&h*k<=s.Item2-15.99f,"Responsive");
        }
        foreach(var s in new[]{(960f,540f),(890f,490f),(800f,430f),(960f,1500f),(520f,900f)}){
            for(int layout=0;layout<ArenaControlRules.LayoutCount;layout++)for(int i=0;i<EditorialUi.TouchCount;i++){
                var cell=EditorialUi.TouchCell(i,layout,s.Item1,s.Item2);Check(cell.Inside(s.Item1,s.Item2),"Touch bounds "+i);
                for(int j=0;j<i;j++)Check(!cell.Overlap(EditorialUi.TouchCell(j,layout,s.Item1,s.Item2)),"Touch overlap "+i+"/"+j);
            }
        }
        Check(MobileActionStyle.Edge(0,0)>0.8f&&MobileActionStyle.Edge(.96f,.96f)<0,"Faceted plate, not a circle or rectangle");
        Check(MobileActionStyle.Edge(.88f,0)>0&&MobileActionStyle.Edge(0,.88f)>0,"Broad flat metal face");
        Check(MobileActionStyle.FaceHeight(0,0)>MobileActionStyle.FaceHeight(.93f,0),"Raised 3D bevel");
        Check(MobileActionStyle.IconBottom>MobileActionStyle.LabelTop&&MobileActionStyle.LabelBottom>MobileActionStyle.ChargeTop,"Separate icon, label and charge bands");
        foreach(var s in new[]{(960f,540f),(890f,490f),(800f,430f),(960f,1500f),(520f,900f)})for(int layout=0;layout<ArenaControlRules.LayoutCount;layout++)for(int k=0;k<EditorialUi.TouchCount;k++){
            var c=EditorialUi.TouchCell(k,layout,s.Item1,s.Item2);Check(c.W>=42&&c.H>=38,"Usable touch area");
        }
        Check(EditorialUi.MasteryBonus(0,0)==0&&EditorialUi.MasteryBonus(0,3)==12&&EditorialUi.MasteryBonus(6,2)==8,"Actual weapon mastery bonuses");
        Check(EditorialUi.RunGiftBonus(0)==0&&EditorialUi.RunGiftBonus(6)==6,"Separate temporary gift bonus");
        Check(EditorialUi.TouchWidth(0)>=92&&EditorialUi.TouchWidth(3)>=76,"Larger fire and weapon touch targets");
        Check(EditorialUi.TouchY(0)<EditorialUi.TouchY(1)&&EditorialUi.TouchY(2)<EditorialUi.TouchY(3)&&EditorialUi.TouchY(3)<EditorialUi.TouchY(4),"Thumb action grouping");
        Check(DamageNumberRules.Amount(10,8.75f)==1.25f&&DamageNumberRules.Amount(1,-5)==1&&DamageNumberRules.Amount(8,8)==0,"Only effective damage, cap overkill");
        Check(DamageNumberRules.Amount(8,10)==0&&DamageNumberRules.Amount(float.NaN,0)==0&&DamageNumberRules.Amount(10,float.NaN)==0,"Reject healing and invalid values");
        Check(DamageNumberRules.Display(.25f)=="0.3"&&DamageNumberRules.Display(2.4f)=="2"&&DamageNumberRules.Display(0)=="","Short fractional damage labels");
        foreach(bool tall in new[]{false,true}){
            float width=tall?520:800,height=tall?740:500;
            for(int i=0;i<5;i++){
                var tab=EditorialUi.SettingTab(i,tall);Check(tab.Inside(width,height),"Settings tab");
                for(int j=0;j<i;j++)Check(!tab.Overlap(EditorialUi.SettingTab(j,tall)),"Settings tab overlap");
                for(int j=0;j<7;j++)Check(!tab.Overlap(EditorialUi.SettingRow(j,tall)),"Settings tab-row overlap");
            }
            for(int page=0;page<5;page++)for(int j=0;j<EditorialUi.SettingCount(page);j++)Check(EditorialUi.SettingRow(j,tall).Inside(width,height),"Setting bounds");
            for(int i=0;i<HeroRules.Count;i++)Check(EditorialUi.HeroRow(i,tall).Inside(tall?520:800,tall?900:500),"Hero roster bounds");
        }
        for(int i=0;i<EvolutionRules.Forms;i++){
            var mode=(FocusMode)i;int tier=EditorialUi.UnlockTier(mode);
            Check(tier>=1&&tier<=4&&FocusRules.Unlocked(mode,tier)&&(tier==1||!FocusRules.Unlocked(mode,tier-1)),"Weapon unlock real rule "+mode);
            Check(EditorialUi.WeaponStats(mode).Length>20&&EditorialUi.WeaponEvolution(mode).Length>15&&EditorialUi.WeaponUse(mode).Length>10,"Complete arsenal card "+mode);
        }
        Check(EditorialUi.WeaponStats(FocusMode.Lance).Contains("4,8")&&EditorialUi.WeaponStats(FocusMode.Scythe).Contains("7")&&EditorialUi.WeaponEvolution(FocusMode.StormOrb).Contains("3,2"),"Actual weapon stats and recipes");
        for(int i=0;i<HeroRules.Count;i++)Check(EditorialUi.HeroTactic(i).Length>15,"Class tactic "+i);
        Console.WriteLine("EDITORIAL UI PASS "+checks+" checks");
    }
}
