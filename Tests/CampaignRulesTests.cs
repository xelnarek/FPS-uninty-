using System;
using System.Text.Json;
using EmberArena;

static class CampaignRulesTests
{
    static int checks;
    static void Check(bool success,string label){checks++;if(!success)throw new Exception("Campaign: "+label);}
    static CampaignSession Start(EmberProfile p,int id){Check(CampaignSession.TryStart(p.campaign,id,out var run),"start "+id);return run;}
    static CampaignTelemetry Target(CampaignMission m,float seconds,int damage)=>new CampaignTelemetry(seconds,m.Kills,m.Gems,m.Evades,m.Bells,damage);
    public static void Run(){
        checks=0;
        int count=EmberVoices.ModeClips.Length;
        Check(count==RunOptions.ModeCount-1&&EmberVoices.ModeLines.Length==count,"four non-cinematic openings");
        foreach(int mode in new[]{RunOptions.Survival,RunOptions.Rush,RunOptions.Daily,RunOptions.Expedition}){
            Check(EmberVoices.ShouldIntroduce(mode,count,0,0)&&EmberVoices.ModeLines[mode].Length>20,"subtitled opening "+mode);
            Check(!EmberVoices.ShouldIntroduce(mode,count,1<<mode,0)&&EmberVoices.ShouldIntroduce(mode,count,1<<mode,1),"first vs always");
            Check(!EmberVoices.ShouldIntroduce(mode,count,0,2),"manual only");
        }
        Check(!EmberVoices.ShouldIntroduce(RunOptions.Campaign,count,0,1)&&!EmberVoices.ShouldIntroduce(-1,count,0,0),"no double intro");
        for(int i=0;i<CampaignCatalog.ActCount;i++){
            int index=EmberVoices.BossIndex(CampaignCatalog.At(3*i+2).Boss.Value);
            Check(index==i&&EmberVoices.BossLines[index].Length>0&&EmberVoices.BossClips[index].Length>0,"boss dialogue "+i);
            Check(EmberVoices.ActLines[i].Length>0&&EmberVoices.Titles[i].Length>0,"cinematic "+i);
        }
        Check(EmberVoices.BossIndex(EnemyKind.Spider)==-1,"no minor taunt");
        Check(EmberVoices.ShotDuration(9)>9+EmberVoices.LeadIn&&EmberVoices.CaptionDuration(6)>6&&EmberVoices.CaptionDuration(0)>=3,"caption duration");
        Check(CampaignWideRules.Radius==36&&CampaignWideRules.SafeRadius==34.9f,"wide radius and 1.1m margin");
        for(int i=1;i<=CampaignWideRules.FloorRings;i++)
            Check(CampaignWideRules.RingRadius(i)-CampaignWideRules.RingRadius(i-1)==.5f,"half metre floor pitch");
        Check(CampaignWideRules.RingRadius(CampaignWideRules.FloorRings)==CampaignWideRules.Radius,"physical rim matches arena");
        foreach(float limit in new[]{20.8f,21f,21.3f,21.4f,21.5f,21.6f,21.8f,22f}){
            Check(CampaignWideRules.MovementLimit(limit,false)==limit,"unchanged small arena");
            Check(Math.Abs((CampaignWideRules.Radius-CampaignWideRules.MovementLimit(limit,true))-(ArenaRules.Radius-limit))<.00001,"clearance");
        }
        for(int scene=0;scene<3;scene++)for(int i=0;i<360;i+=15){
            double a=i*Math.PI/180;float x=40*(float)Math.Cos(a),z=40*(float)Math.Sin(a); Check(CampaignWideRules.Clamp(ref x,ref z)&&Math.Abs(Math.Sqrt(x*x+z*z)-34.9)<.001,"wide guard "+i);
            float h=CampaignWideRules.Height(30*(float)Math.Cos(a),30*(float)Math.Sin(a),scene);
            Check(h>=.34f&&h<=.45f&&CampaignWideRules.Height(8,0,scene)==0&&CampaignWideRules.Height(36,0,scene)==0,"outer terrace and level hub/rim "+scene);
            float inner=CampaignWideRules.Height(17.5f*(float)Math.Cos(a),17.5f*(float)Math.Sin(a),scene);
            float middle=CampaignWideRules.Height(25*(float)Math.Cos(a),25*(float)Math.Sin(a),scene);
            float outer=CampaignWideRules.Height(31.5f*(float)Math.Cos(a),31.5f*(float)Math.Sin(a),scene);
            Check(inner>=.25f&&inner<=.33f&&middle>=.57f&&middle<=.73f&&outer>=.34f&&outer<=.45f,
                "three distinct walkable height bands "+scene);
            Check(CampaignWideRules.TrySpawn(i, x,z,null,out float sx,out float sz)&&CampaignWideRules.AtFloor(sx,sz)&&(sx-x)*(sx-x)+(sz-z)*(sz-z)>=144,"safe wider spawn "+i);
        }
        for(int scene=0;scene<4;scene++)for(double angle=0;angle<Math.PI*2;angle+=Math.PI/12){
            double prior=CampaignWideRules.Height((float)(10*Math.Cos(angle)),(float)(10*Math.Sin(angle)),scene);
            for(double radius=10.25;radius<=35;radius+=.25){
                double h=CampaignWideRules.Height((float)(radius*Math.Cos(angle)),(float)(radius*Math.Sin(angle)),scene);
                Check(h>=0&&h<=.73&&Math.Abs(h-prior)/.25<=.31,"continuous ramp slope scene="+scene+" radius="+radius);
                prior=h;
            }
        }
        Check(Math.Abs(CampaignWideRules.Height(25,0,0)-CampaignWideRules.Height(25,0,2))>.02f,
            "campaign scene profiles vary terrace alignment");
        Check(!CampaignWideRules.TrySpawn(0,0,0,(x,z)=>false,out _,out _),"no invalid spawn fallback");
        float rx=50,ry=-8,rz=0;Check(CampaignWideRules.Recover(ref rx,ref ry,ref rz)&&rx==0&&rz==0&&ry==.12f,"recover clear hub");
        var p=new EmberProfile();p.Repair();
        Check(p.campaign.Completed==0&&p.campaign.TotalStars==0&&p.campaign.Unlocked(0)&&!p.campaign.Unlocked(1),"fresh profile");
        Check(!CampaignSession.TryStart(p.campaign,1,out _)&&!CampaignSession.TryStart(p.campaign,-1,out _),"locked and invalid missions");
        var fail=Start(p,0);Check(fail.Fail()&&!fail.Sample(Target(fail.Mission,20,0))&&!p.BankCampaign(fail,out _),"failed mission cannot bank");
        var initial=Start(p,0);var m0=initial.Mission;
        Check(!initial.Sample(new CampaignTelemetry(float.NaN,12,0,0,0,0))&&!initial.Sample(new CampaignTelemetry(20,-1,0,0,0,0)),"invalid telemetry");
        Check(!initial.Sample(new CampaignTelemetry(10,12,0,0,0,0))&&initial.KillsLeft==0&&initial.SecondsLeft==10,"time gate");
        Check(!initial.Sample(new CampaignTelemetry(9,12,0,0,0,0))&&!initial.Sample(new CampaignTelemetry(20,11,0,0,0,0)),"monotonic telemetry");
        int balance=p.credits,lifetime=p.experience,modeCount=RunOptions.ModeCount;
        Check(initial.Sample(Target(m0,m0.ParSeconds+1,m0.DamageLimit+1))&&initial.Stars==1,"one star");
        Check(p.BankCampaign(initial,out var first)&&first.Credits==m0.FirstReward&&first.Next==1&&p.credits-balance==m0.FirstReward,"first reward");
        Check(!p.BankCampaign(initial,out _)&&p.campaign.Unlocked(1),"bank once");
        var threshold=Start(p,0);
        Check(threshold.OnTime&&threshold.ParTimeLeft==m0.ParSeconds&&threshold.WithinDamageLimit,"initial HUD goals");
        Check(threshold.Sample(Target(m0,m0.ParSeconds,m0.DamageLimit))&&threshold.ParTimeLeft==0&&threshold.Stars==3,"inclusive star thresholds");
        Check(!initial.OnTime&&!initial.WithinDamageLimit&&initial.ParTimeLeft==0,"expired star thresholds");
        var replay=Start(p,0);Check(replay.Sample(Target(m0,m0.Seconds,0))&&replay.Stars==3,"three star replay");
        Check(p.BankCampaign(replay,out var upgrade)&&upgrade.Credits==20&&upgrade.Record&&p.campaign.TotalStars==3,"upgrade rewards only delta");
        var repeat=Start(p,0);repeat.Sample(Target(m0,m0.Seconds,0));Check(p.BankCampaign(repeat,out var again)&&again.Credits==0&&!again.Record,"no replay farming");
        for(int i=1;i<CampaignCatalog.Count;i++){
            var run=Start(p,i);var m=run.Mission;
            Check(m.Act==i/3+1&&m.Level==i%3+1&&m.Scene==(i<3?0:i<6?2:1),"act scene "+i);
            if(m.Boss.HasValue)Check(!run.DefeatBoss(m.Boss.Value),"boss before gate ignored");
            if(m.Gems>0)Check(!run.Sample(new CampaignTelemetry(m.Seconds,m.Kills,m.Gems-1,m.Evades,m.Bells,0))&&run.GemsLeft==1,"physical gem gate");
            if(m.Evades>0)Check(!run.Sample(new CampaignTelemetry(m.Seconds,m.Kills,m.Gems,m.Evades-1,m.Bells,0)),"evade gate");
            if(m.Bells>0)Check(!run.Sample(new CampaignTelemetry(m.Seconds,m.Kills,m.Gems,m.Evades,m.Bells-1,0)),"actual bell gate");
            Check(run.Sample(Target(m,m.Seconds,0)),"objective gate "+i);
            if(m.Boss.HasValue){
                Check(run.Phase==CampaignPhase.BossReady&&!p.BankCampaign(run,out _),"boss phase "+i);
                Check(!run.DefeatBoss(EnemyKind.SkullI),"wrong boss ignored");
                Check(!run.Sample(Target(m,m.Seconds+5,0))&&run.DefeatBoss(m.Boss.Value),"exact boss completes");
            }
            Check(run.Phase==CampaignPhase.Complete&&run.Stars==3&&p.BankCampaign(run,out var result),"mission bank "+i);
            Check(p.campaign.Completed==i+1,"next level "+i);
        }
        Check(p.campaign.TotalStars==27&&p.campaign.Completed==9&&p.experience==lifetime&&RunOptions.ModeCount==modeCount,"27 stars, unchanged mode/lifetime");
        var opts=new JsonSerializerOptions{IncludeFields=true};
        var restored=JsonSerializer.Deserialize<CampaignProgress>(JsonSerializer.Serialize(p.campaign,opts),opts);
        restored.Repair();Check(restored.Completed==9&&restored.TotalStars==27&&restored.BestMillisAt(8)>0,"offline fields roundtrip");
        var malformed=new CampaignProgress{stars=new[]{6,-1,3,3},bestMillis=new[]{-5,1000,123,333}};
        malformed.Repair();Check(malformed.Completed==1&&malformed.TotalStars==3&&malformed.BestMillisAt(0)==0&&malformed.StarsAt(2)==0,"corruption clamped, no skipped unlocks");
        var legacy=new EmberProfile{campaign=null,experience=123,credits=80,shopVersion=2};
        legacy.Repair();Check(legacy.campaign.Completed==0&&legacy.experience==123&&legacy.credits==80,"legacy fields preserved");
        var archive=new EchoArchive{format=1,profile=p,best=0,classic=0};
        Check(archive.Valid(),"campaign export accepted");
        var savedCampaign=p.campaign;p.campaign=null;Check(archive.Valid(),"legacy echo missing campaign accepted");p.campaign=savedCampaign;
        p.campaign.stars[2]=4;Check(!archive.Valid(),"malformed campaign echo rejected");p.campaign.stars[2]=3;
        p.AddRecord(new ArenaRunRecord{seconds=20,score=100,mode=RunOptions.Campaign});
        Check(p.Records(RunOptions.Campaign,0).Length==0,"campaign cannot pollute mode rankings");
        Console.WriteLine("Campaign rules PASS: "+checks+" checks, 3 acts, 9 missions, persistent rewards");
    }
}