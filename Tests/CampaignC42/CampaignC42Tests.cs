using System;
using EmberArena;
public static class CampaignC42Tests
{
    static int checks;
    static void Check(bool success){checks++;if(!success)throw new Exception("Campaign C42 failed check "+checks);}
    public static void Main(){
        Check(CampaignC42Rules.AtFloor(41.99f,0));Check(!CampaignC42Rules.AtFloor(42.01f,0));Check(!CampaignC42Rules.AtFloor(float.NaN,0));
        for(int i=0;i<360;i+=3){double rad=i*Math.PI/180;float x=(float)Math.Cos(rad)*100,z=(float)Math.Sin(rad)*100;Check(CampaignC42Rules.Clamp(ref x,ref z));Check(Math.Abs(Math.Sqrt((double)x*x+(double)z*z)-40.9)<.001);Check(CampaignC42Rules.AtFloor(x,z));}
        float x0=1,y0=-1,z0=4;Check(CampaignC42Rules.Recover(ref x0,ref y0,ref z0)&&x0==0&&z0==0&&y0==.12f);
        x0=float.PositiveInfinity;y0=1;z0=4;Check(CampaignC42Rules.Recover(ref x0,ref y0,ref z0)&&x0==0&&z0==0);
        Check(CampaignC42Rules.ValidRamp(.95f,4.8f,4.8f));Check(!CampaignC42Rules.ValidRamp(3,4,4));
        for(int i=0;i<48;i++){double a=i*Math.PI*2/48;float px=(float)Math.Cos(a)*40.9f,pz=(float)Math.Sin(a)*40.9f;Check(CampaignC42Rules.TrySpawn(i,px,pz,2.2f,null,out float x,out float z));Check(CampaignC42Rules.SpawnEligible(x,z,px,pz,2.2f));}
        Check(!CampaignC42Rules.TrySpawn(-1,0,0,.4f,(_,_)=>false,out _,out _));
        Check(!CampaignC42Rules.SpawnEligible(43,0,0,0,1));Check(!CampaignC42Rules.SpawnEligible(36.8f,0,35,0,1));
        Console.WriteLine("C42 pure rule checks passed: "+checks);
    }
}
