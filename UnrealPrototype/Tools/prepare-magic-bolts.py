"""Repair selectively admitted Codex-authored fantasy projectile art at pinned
7cf19c76. No AI, projectile physics, spawn, damage or runtime logic changes.

Keep original bytes under SourceAssets/MagicBolts/Originals. Repair only
degenerate/weld-collapsed triangles; surviving float vertex attributes remain
byte-identical. Downsample the original 1024 PBR atlas to 512 for small FX.
"""
from pathlib import Path
from collections import Counter, defaultdict
import hashlib, json, math, struct
import numpy as np
from PIL import Image

ROOT=Path(__file__).resolve().parents[1]/"SourceAssets/MagicBolts"
SRC=ROOT/"Originals"
COMMIT="7cf19c76d011e1fcb28f4bc75557fac40769cdf5"
REPO="https://github.com/xelnarek/FPS-uninty-"
MESHES={
 "OrbBolt":("4fee1e3039efe33edda94f28079bb6c298c3d14a","105b4ca324cd8afecfdcb5c4ffe67e4f3f260495d55ed0c82d007c32bbe643fd",96,9),
 "LanceBolt":("6d8acc566acda6de633ad1a487adbbf5d0c1e380","aec54842c3c96e1e83450a52c4afc2b8fafa93d507f27687ec5081855a9642fd",36,6),
 "StarBolt":("9f0385bf71e2476db1e77aef4c75ae45a6921477","8b57a884b5cc6643c5ea6248b04dd21bd2ac34ea27a539f01f8ba88dd993fdaa",128,12)}
TEXTURES={
 "ExpansionRelic_Albedo.png":("a7a34f2984431f031724cb962a311d7f6d626bc7","BoltAlbedo.png"),
 "ExpansionRelic_Normal.png":("15c96d8b9645a6e4e56e6c6886d1e7dfcb28dfef","BoltNormal.png"),
 "ExpansionRelic_Packed.png":("6e6309770dee6c4b66b284d2484ae5e2adc6549d","BoltPacked.png")}

def sha(data): return hashlib.sha256(data).hexdigest()
def git_sha(data): return hashlib.sha1(f"blob {len(data)}\0".encode()+data).hexdigest()
def original(name,blob):
    data=(SRC/name).read_bytes()
    assert git_sha(data)==blob, "Original Git blob changed: "+name
    return data,{"repo":REPO,"commit":COMMIT,"path":"UnrealPrototype/SourceAssets/Expansion/"+name,
                 "git_blob":blob,"sha256":sha(data),"bytes":len(data)}
def sub(a,b): return tuple(x-y for x,y in zip(a,b))
def cross(a,b): return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
def dot(a,b): return sum(x*y for x,y in zip(a,b))
def weld(v): return tuple(round(x*1e5) for x in v[:3])
def components(edges):
    graph=defaultdict(set)
    for a,b in edges: graph[a].add(b);graph[b].add(a)
    seen=set();count=0
    for p in graph:
        if p in seen: continue
        count+=1;todo=[p];seen.add(p)
        while todo:
            for q in graph[todo.pop()]:
                if q not in seen: seen.add(q);todo.append(q)
    return count

def repair(name,info):
    blob,expected_hash,expected_removed,expected_parts=info
    data,origin=original(name+".bytes",blob)
    assert sha(data)==expected_hash
    magic,n,m=struct.unpack_from("<4sII",data)
    assert magic==b"RCW1" and m%3==0 and len(data)==12+n*32+m*2 and n<65536
    rows=[struct.unpack_from("<8f",data,12+32*i) for i in range(n)]
    assert all(all(math.isfinite(x) for x in row) and abs(math.hypot(*row[3:6])-1)<.01 for row in rows)
    indices=struct.unpack_from("<"+"H"*m,data,12+32*n)
    assert max(indices)<n
    retained=[];removed=0;edges=Counter();directions=Counter();volume=0.
    for j in range(0,m,3):
        tri=indices[j:j+3];a,b,c=[rows[i] for i in tri]
        p=[weld(v) for v in (a,b,c)]
        x=cross(sub(b[:3],a[:3]),sub(c[:3],a[:3]))
        if len(set(p))<3 or math.hypot(*x)<1e-8:
            removed+=1;continue
        assert abs((b[6]-a[6])*(c[7]-a[7])-(b[7]-a[7])*(c[6]-a[6]))>1e-8, (name,"UV collapse")
        assert dot(x,tuple(a[i]+b[i]+c[i] for i in (3,4,5)))>=-1e-8, (name,"wrong normal winding")
        volume+=dot(a[:3],cross(b[:3],c[:3]))/6
        for a1,b1 in zip(p,p[1:]+p[:1]):
            e=tuple(sorted((a1,b1)));edges[e]+=1;directions[e]+=1 if a1<b1 else -1
        retained.extend(tri)
    assert removed==expected_removed and volume>0 and all(n==2 for n in edges.values()) and all(x==0 for x in directions.values())
    assert components(edges)==expected_parts
    lookup={};compact=[];new_indices=[]
    # Move only byte-identical surviving vertex records; no decimation, UV
    # replacement, smoothing or shift to a different pivot/forward direction.
    for i in retained:
        if i not in lookup:
            lookup[i]=len(compact);compact.append(data[12+i*32:12+(i+1)*32])
        new_indices.append(lookup[i])
    output=struct.pack("<4sII",b"RCW1",len(compact),len(new_indices))+b"".join(compact)+struct.pack("<"+"H"*len(new_indices),*new_indices)
    outrows=[rows[i] for i in lookup]
    bounds=lambda r:[[min(v[i] for v in r),max(v[i] for v in r)] for i in range(3)]
    assert bounds(outrows)==bounds(rows), "Original source envelope changed"
    (ROOT/(name+".bytes")).write_bytes(output)
    print(name,n,m//3,"->",len(compact),len(new_indices)//3,"closed",len(edges),"parts",expected_parts)
    return {"name":"SM_"+name,"original":origin,"derived":{"file":name+".bytes","sha256":sha(output),"vertices":len(compact),"triangles":len(new_indices)//3,"removedDegenerate":removed,"closedEdges":len(edges),"components":expected_parts,"sourceBounds":bounds(outrows)}}

def down2(x):
    return x.reshape(512,2,512,2,x.shape[-1]).mean(axis=(1,3))
def quantize(x):
    return np.clip(np.round(x*255),0,255).astype(np.uint8)
def textures():
    results=[]
    for name,(blob,target) in TEXTURES.items():
        data,origin=original(name,blob)
        with Image.open(SRC/name) as image:
            assert image.size==(1024,1024) and image.mode=="RGBA"
            rgba=np.asarray(image,dtype=np.float32)/255
        if "Albedo" in name:
            rgb=rgba[:,:,:3]
            lin=np.where(rgb<=.04045,rgb/12.92,((rgb+.055)/1.055)**2.4)
            low=down2(lin)
            out=np.where(low<=.0031308,low*12.92,1.055*low**(1/2.4)-.055)
            mode="RGB";method="2x2 linear-light box then sRGB"
        elif "Normal" in name:
            normals=down2(rgba[:,:,:3]*2-1);length=np.linalg.norm(normals,axis=-1,keepdims=True)
            assert np.all(length>.01)
            out=.5+.5*normals/length;mode="RGB";method="2x2 linear vector mean then renormalize; no green flip"
        else:
            out=down2(rgba);mode="RGBA";method="2x2 linear channel mean; preserve Unity packed metal/AO/smooth channels"
        Image.fromarray(quantize(out),mode).save(ROOT/target,compress_level=7)
        runtime=(ROOT/target).read_bytes()
        results.append({"original":origin,"derived":{"file":target,"sha256":sha(runtime),"width":512,"height":512,"method":method}})
    return results

if __name__=="__main__":
    report={"schema":"ember.magic-bolts.selective.v1","sourceCommit":COMMIT,"sourceRepo":REPO,
            "purpose":"asset-only optional visual shapes; MagicV2 is not modified or activated",
            "meshes":[repair(name,info) for name,info in MESHES.items()],"textures":textures()}
    (ROOT/"provenance.json").write_text(json.dumps(report,indent=2)+"\n")
    print("EMBER MAGIC BOLT REPAIR PASS",sum(x["derived"]["removedDegenerate"] for x in report["meshes"]),"removed; fixed topology, exact envelopes")
