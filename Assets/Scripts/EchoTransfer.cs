using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace EmberArena
{
    // An offline, portable profile. Preferences, devices and unfinished runs stay local.
    [Serializable]
    public sealed class EchoArchive
    {
        public int format;
        public EmberProfile profile;
        public float best,classic;
        public bool Valid(){
            var p=profile;
            if(format!=1||p==null||p.version!=1||!TimeValid(best)||!TimeValid(classic))return false;
            if(!p.ValidCores()||p.experience<0||p.deaths<0||p.credits<0||p.totalKills<0||p.bosses<0||p.bestCombo<0||
               p.ranks==null||p.ranks.Length!=EmberProfile.Skills||p.shopRanks==null||p.shopRanks.Length!=EmberProfile.ShopItems||
               p.enemyKills==null||(p.enemyKills.Length!=18&&p.enemyKills.Length!=19&&p.enemyKills.Length!=20&&p.enemyKills.Length!=ArenaCodex.EnemyCount)||!p.HeroUnlocked(p.selectedHero))return false;
            foreach(int n in p.ranks)if(n<0||n>EmberProfile.MaxRank)return false;
            // Legacy EMBER1 profiles have no mastery field; new ones must be bounded.
            if(p.heroMastery!=null){if(p.heroMastery.Length!=HeroRules.Count)return false;foreach(int n in p.heroMastery)if(n<0||n>3)return false;}
            if(!p.ValidHeroAffinity())return false;
            if(p.campaign!=null&&!p.campaign.ValidArchive())return false;
            foreach(int n in p.enemyKills)if(n<0)return false;
            for(int i=0;i<p.shopRanks.Length;i++)if(p.shopRanks[i]<0||p.shopRanks[i]>p.ShopCap(i))return false;
            return p.Points>=0&&RecordsValid(p.topRuns,5)&&RecordsValid(p.variantRuns,5*RunOptions.Campaign*3*HeroRules.Count);
        }
        static bool TimeValid(float t)=>t>=0&&!float.IsInfinity(t);
        static bool RecordsValid(ArenaRunRecord[] rows,int cap){
            if(rows==null||rows.Length>cap)return false;
            foreach(var r in rows)if(r==null||!r.Valid||r.hero<0||r.hero>=HeroRules.Count||
                r.mode==RunOptions.Campaign||r.mode!=RunOptions.ClampMode(r.mode)||r.difficulty!=RunOptions.Clamp(r.difficulty)||
                r.wave<0||r.kills<0||r.combo<0||r.bosses<0||r.gems<0)return false;
            return true;
        }
    }

    public static class EchoTransfer
    {
        // The digest catches accidental changes in transit. It does not authenticate the player.
        public const int Limit=128*1024;
        const string Prefix="EMBER1.";
        static readonly Encoding Utf8=new UTF8Encoding(false,true);
        public static string Pack(string json){
            if(string.IsNullOrEmpty(json)||json.Length>Limit)return null;
            byte[] plain=Utf8.GetBytes(json);
            if(plain.Length>Limit)return null;
            using(var output=new MemoryStream()){
                using(var zip=new GZipStream(output,CompressionLevel.Fastest,true))zip.Write(plain,0,plain.Length);
                var bytes=output.ToArray();
                using(var hash=SHA256.Create())
                    return Prefix+Convert.ToBase64String(hash.ComputeHash(bytes),0,16)+"."+Convert.ToBase64String(bytes);
            }
        }
        public static bool TryUnpack(string code,out string json){
            json=null;
            if(string.IsNullOrEmpty(code)||code.Length>Limit*2)return false;
            code=code.Trim();
            int split=Prefix.Length+24;
            if(!code.StartsWith(Prefix,StringComparison.Ordinal)||code.Length<=split+1||code[split]!='.')return false;
            try{
                var bytes=Convert.FromBase64String(code.Substring(split+1));
                using(var hash=SHA256.Create())
                    if(code.Substring(Prefix.Length,24)!=Convert.ToBase64String(hash.ComputeHash(bytes),0,16))return false;
                using(var source=new MemoryStream(bytes))
                using(var zip=new GZipStream(source,CompressionMode.Decompress))
                using(var output=new MemoryStream()){
                    var block=new byte[2048];
                    int n;
                    while((n=zip.Read(block,0,block.Length))>0){
                        if(output.Length+n>Limit)return false;
                        output.Write(block,0,n);
                    }
                    json=Utf8.GetString(output.ToArray());
                    return json.Length>1&&json[0]=='{'&&json[json.Length-1]=='}';
                }
            }catch(Exception e)when(e is InvalidDataException||e is FormatException||e is IOException||e is ArgumentException){return false;}
        }
    }
}
