using System;
using System.IO;
using System.Text.Json;
using EmberArena;

public static class CampaignC42LoaderTests
{
    static int checks;
    static void Check(bool success,string context){checks++;if(!success)throw new Exception("C42 loader failed: "+context);}
    static CampaignC42Manifest Read(string file)=>JsonSerializer.Deserialize<CampaignC42Manifest>(File.ReadAllText(file),new JsonSerializerOptions{IncludeFields=true});
    public static void Main(string[] args)
    {
        string baseDir=args.Length==0?Directory.GetCurrentDirectory():args[0],root=Path.Combine(baseDir,"Assets","Resources","CampaignC42"),manifestFile=Path.Combine(root,"CampaignC42.json");
        var data=Read(manifestFile);Check(data.Validate(out var error),"valid manifest "+error);
        int chunks=0;
        foreach(var c in data.visualChunks)
        {
            var raw=File.ReadAllBytes(Path.Combine(root,c.file));Check(CampaignC42Payload.TryDecode(raw,c.vertices,c.indices,out var decoded,out error),c.file+" "+error);
            Check(decoded.VertexCount==c.vertices&&decoded.Indices.Length==c.indices,"exact records "+c.file);chunks++;
            var wrong=(byte[])raw.Clone();wrong[0]=0;
            Check(!CampaignC42Payload.TryDecode(wrong,c.vertices,c.indices,out _,out _),"wrong magic "+c.file);
            Check(!CampaignC42Payload.TryDecode(raw[..^1],c.vertices,c.indices,out _,out _),"truncation "+c.file);
            Check(!CampaignC42Payload.TryDecode(raw,c.vertices+1,c.indices,out _,out _),"wrong count "+c.file);
            wrong=(byte[])raw.Clone();Buffer.BlockCopy(BitConverter.GetBytes(float.NaN),0,wrong,12,4);
            Check(!CampaignC42Payload.TryDecode(wrong,c.vertices,c.indices,out _,out _),"nonfinite vertex "+c.file);
            wrong=(byte[])raw.Clone();int firstIndex=12+c.vertices*32;wrong[firstIndex]=255;wrong[firstIndex+1]=255;
            Check(!CampaignC42Payload.TryDecode(wrong,c.vertices,c.indices,out _,out _),"out-of-bounds index "+c.file);
            wrong=(byte[])raw.Clone();wrong[firstIndex+2]=wrong[firstIndex];wrong[firstIndex+3]=wrong[firstIndex+1];
            Check(!CampaignC42Payload.TryDecode(wrong,c.vertices,c.indices,out _,out _),"degenerate triangle "+c.file);
            wrong=(byte[])raw.Clone();byte a=wrong[firstIndex+2],b=wrong[firstIndex+3];wrong[firstIndex+2]=wrong[firstIndex+4];wrong[firstIndex+3]=wrong[firstIndex+5];wrong[firstIndex+4]=a;wrong[firstIndex+5]=b;
            Check(!CampaignC42Payload.TryDecode(wrong,c.vertices,c.indices,out _,out _),"reversed triangle "+c.file);
        }
        Check(chunks==20,"20 chunks");
        data=Read(manifestFile);data.activeByDefault=true;Check(!data.Validate(out _),"active by default rejected");
        data=Read(manifestFile);data.visualChunks[0].file="../foo.bytes";Check(!data.Validate(out _),"path escape");
        data=Read(manifestFile);data.visualChunks[1]=data.visualChunks[0];Check(!data.Validate(out _),"duplicate chunk");
        data=Read(manifestFile);data.floorCollision.radius=24;Check(!data.Validate(out _),"wrong floor radius");
        data=Read(manifestFile);data.colliders[0].center[0]=float.NaN;Check(!data.Validate(out _),"nonfinite solid");
        data=Read(manifestFile);data.colliders[1].center[0]+=.5f;Check(!data.Validate(out _),"ramp gap");
        data=Read(manifestFile);data.colliders[3].center[0]=37;Check(!data.Validate(out _),"spawn intrusion");
        data=Read(manifestFile);data.colliders[4]=data.colliders[3];Check(!data.Validate(out _),"duplicate solid");
        Console.WriteLine("C42 loader checks passed: "+checks+"; "+chunks+" actual blobs");
    }
}
