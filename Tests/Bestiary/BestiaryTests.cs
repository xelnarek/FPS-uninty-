using System;
using EmberArena;
static class BestiaryTests
{
    static void Check(bool success,string label){if(!success)throw new Exception(label);}
    static void Main(){
        Check(ArenaCodex.EnemyCount==22&&(int)EnemyKind.RuinHarbinger==19&&(int)EnemyKind.AbyssStitcher==20&&(int)EnemyKind.RiftFission==21,"catalog extended with old IDs preserved");
        var profile=new EmberProfile();var before=profile.enemyKills;
        for(int i=0;i<ArenaCodex.EnemyCount;i++){
            var kind=(EnemyKind)i;
            Check(BestiaryRules.Attack(kind).Length>12&&BestiaryRules.Weak(kind).Length>12&&BestiaryRules.Threat(kind).Length>3,"complete dossier "+kind);
            Check(BestiaryRules.Progress(kind,-1)==0&&BestiaryRules.Rank(kind,-1)==0,"negative kill guard");
            int last=0;
            for(int rank=1;rank<=3;rank++){
                int next=BestiaryRules.Next(kind,last);
                Check(next>last&&BestiaryRules.Rank(kind,next-1)==rank-1&&BestiaryRules.Rank(kind,next)==rank,"exact tier boundary "+kind);
                last=next;
            }
            Check(BestiaryRules.Progress(kind,int.MaxValue)==1&&BestiaryRules.Rank(kind,int.MaxValue)==3,"bounded max "+kind);
        }
        Check(BestiaryRules.Next(EnemyKind.VeilBoss,0)==1&&BestiaryRules.Next(EnemyKind.TideWarden,1)==5&&BestiaryRules.Next(EnemyKind.SkullI,0)==5,"boss mastery scales fairly");
        Check(BestiaryRules.HasWeakPoint(EnemyKind.AbyssKnight)&&BestiaryRules.HasWeakPoint(EnemyKind.Centipede)&&!BestiaryRules.HasWeakPoint(EnemyKind.SkullI)&&!BestiaryRules.HasWeakPoint((EnemyKind)99),"weak target distinctions");
        Check(ReferenceEquals(before,profile.enemyKills)&&profile.Discovered==0&&profile.credits==0&&profile.totalKills==0,"read-only progression");
        Console.WriteLine("BESTIARY RULES PASS: 22 dossiers, rank boundaries, progression and read-only profile");
    }
}
