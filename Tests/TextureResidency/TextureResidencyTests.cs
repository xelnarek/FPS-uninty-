using System;
using EmberArena;
static class TextureResidencyTests{
    static int checks;
    static void Check(bool condition){checks++;if(!condition)throw new Exception("Texture policy assertion "+checks);}
    static int Budget(int q,bool mobile,bool ultra,int ram,int vram)=>TextureResidencyRules.BudgetMb(q,mobile,ultra,ram,vram);
    static void Main(){
        Check(Budget(2,true,true,2048,8192)==64);
        Check(Budget(2,true,false,4096,0)==128);
        Check(Budget(2,true,false,8192,0)==192);
        Check(Budget(2,true,true,0,0)==96);
        Check(Budget(0,true,false,8192,1024)==64);
        Check(Budget(1,true,false,8192,1024)==96);
        Check(Budget(2,false,true,16384,6144)==640);
        Check(Budget(2,false,false,16384,6144)==384);
        Check(Budget(2,false,true,4096,6144)==256);
        Check(Budget(2,false,true,16384,2048)==256);
        Check(Budget(2,false,true,0,0)==256);
        foreach(int ram in new[]{int.MinValue,-1,0,1,512,1024,1536,2048,3072,4096,6144,8192,16384,32768,int.MaxValue})
        foreach(int gpu in new[]{int.MinValue,-1,0,1,256,512,1024,2048,4096,6144,8192,16384,int.MaxValue})
        foreach(bool mobile in new[]{false,true}){
            int low=Budget(0,mobile,false,ram,gpu),mid=Budget(1,mobile,false,ram,gpu),high=Budget(2,mobile,false,ram,gpu),ultra=Budget(3,mobile,true,ram,gpu);
            Check(low>0&&low<=mid&&mid<=high&&high<=ultra);
            Check(ultra<=(mobile?192:640));Check(Budget(-100,mobile,false,ram,gpu)==low);
            Check(Budget(int.MaxValue,mobile,true,ram,gpu)==ultra);
            if(mobile){Check(high==ultra);Check(high==Budget(2,true,false,ram,0));}
            else if(gpu>0)Check(ultra<=Math.Max(64,gpu/8));
        }
        Console.WriteLine("EMBER TEXTURE RESIDENCY RULES PASS: "+checks+" checks");
    }
}
