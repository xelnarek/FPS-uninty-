"""Generate original non-emissive glTF eye meshes and PBR textures.
Authoring only; runtime/editor import needs no NumPy or Pillow.
GLTF -Z is the authored gaze axis; runtime validates imported bounds and realigns.
"""
from pathlib import Path
import hashlib, json, math, struct, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(sys.argv[1]) if len(sys.argv)>1 else Path(__file__).resolve().parents[1]/"SourceAssets"/"ObserverEye"
ROOT.mkdir(parents=True,exist_ok=True)
rng = np.random.default_rng(90714)

def digest(path): return hashlib.sha256(path.read_bytes()).hexdigest()
def noise(h,w,n):
    data=rng.random((n,n),dtype=np.float32)
    return np.asarray(Image.fromarray(data).resize((w,h),Image.Resampling.BICUBIC),dtype=np.float32).clip(0,1)
def blend(a,b,t): return np.array(a)[None,None,:]*(1-t[...,None])+np.array(b)[None,None,:]*t[...,None]
def rgb(name,data): Image.fromarray(np.uint8(np.clip(data,0,1)*255+.5),'RGB').save(name,optimize=True)
def normal(name,height,strength):
    dy,dx=np.gradient(height)
    out=np.stack((-dx*strength,dy*strength,np.ones_like(height)),axis=-1)
    out/=np.linalg.norm(out,axis=-1,keepdims=True)
    rgb(name,out*.5+.5)
def sclera(folder):
    h,w=512,1024
    haze=.58*noise(h,w,12)+.28*noise(h,w,43)+.14*noise(h,w,154)
    skin=blend((.28,.205,.17),(.63,.54,.42),haze)
    # Branching blood vessels, irregular width; no bright painted artery stripes.
    mask=Image.new("L",(w,h),0);draw=ImageDraw.Draw(mask)
    for i in range(43):
        x=float(rng.uniform(0,w));y=float(rng.uniform(10,h-10))
        angle=float(rng.uniform(-math.pi,math.pi));length=int(rng.integers(45,180))
        pts=[]
        for t in range(length):
            angle+=float(rng.uniform(-.13,.13))
            x+=math.cos(angle)*1.3;y+=math.sin(angle)*1.3
            pts.append((x,y))
        if len(pts)>3:
            draw.line(pts,fill=int(rng.integers(100,185)),width=int(rng.integers(2,5)))
            for u in (len(pts)//3,2*len(pts)//3):
                x0,y0=pts[u];ang=angle+float(rng.choice([-1,1]))*.9
                br=[]
                for t in range(25):
                    br.append((x0,y0));ang+=float(rng.uniform(-.14,.14));x0+=math.cos(ang);y0+=math.sin(ang)
                draw.line(br,fill=90,width=int(rng.integers(1,3)))
    vein=np.asarray(mask.filter(ImageFilter.GaussianBlur(.8)),dtype=np.float32)/255
    skin=skin*(1-vein[...,None])+np.array((.24,.016,.018))[None,None,:]*vein[...,None]
    grain=noise(h,w,300)
    skin*=.93+.14*grain[...,None]
    rgb(folder/"Base.png",skin)
    normal(folder/"Normal.png",haze*.14+grain*.025-vein*.06,12)
def iris(folder):
    n=768; y,x=np.mgrid[-1:1:complex(n),-1:1:complex(n)];r=np.sqrt(x*x+y*y);a=np.arctan2(y,x)
    # Nested angular filaments and irregular concentric strata. The limbus
    # stays dark and nonemissive, with warm ochre fibres over rust-black.
    ang=np.sin(a*43+4*np.sin(r*20+a*9))+np.sin(a*79+r*31)*.55+np.sin(a*20+2.7*np.sin(r*77))* .46
    fine=np.sin(a*149+7*np.sin(r*37+a*11))*.28
    fibres=np.clip(.5+.18*(ang+fine),0,1)
    rings=.7+.3*np.sin(r*79+2*np.sin(a*11)+.4*np.sin(a*39))
    texture=.6*fibres+.18*rings+.22*noise(n,n,62)
    color=blend((.115,.042,.022),(.68,.42,.15),texture)
    limbus=np.clip((1-r)/.13,0,1)
    center=np.clip((r-.21)/.15,0,1)
    color*= (.24+.76*limbus)[...,None]*(.58+.42*center)[...,None]
    rgb(folder/"Base.png",color)
    normal(folder/"Normal.png",(.1*fibres+.055*rings)*limbus+noise(n,n,180)*.024,14)
def pupil(folder):
    n=192;h=noise(n,n,25)
    rgb(folder/"Base.png",blend((.014,.009,.009),(.028,.017,.016),h))
    normal(folder/"Normal.png",h*.02,5)
def normalized(v):
    l=math.sqrt(sum(x*x for x in v));return tuple(x/l for x in v)
def cross(u,v):return (u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0])
def orient(p,n,faces):
    out=[]
    for a,b,c in faces:
        u=tuple(p[b][i]-p[a][i] for i in range(3));v=tuple(p[c][i]-p[a][i] for i in range(3));cr=cross(u,v)
        assert sum(x*x for x in cr)>1e-14
        if sum(cr[i]*(n[a][i]+n[b][i]+n[c][i]) for i in range(3))<0:b,c=c,b
        out.extend((a,b,c))
    return out
def sphere():
    # 56 meridians, 28 parallels, no degenerate triangles at either pole.
    sectors,rings=56,28
    p=[(0,1,0)];n=p.copy();uv=[(.5,0)];faces=[]
    for j in range(1,rings):
        t=math.pi*j/rings
        for i in range(sectors+1):
            a=2*math.pi*i/sectors
            q=(math.sin(t)*math.cos(a),math.cos(t),math.sin(t)*math.sin(a))
            p.append(q);n.append(q);uv.append((i/sectors,j/rings))
    bottom=len(p);p.append((0,-1,0));n.append((0,-1,0));uv.append((.5,1))
    stride=sectors+1
    for i in range(sectors):
        faces.append((0,1+i,2+i))
        for j in range(rings-2):
            a=1+j*stride+i;b=a+1;c=a+stride;d=c+1
            faces += [(a,b,c),(b,d,c)]
        a=1+(rings-2)*stride+i;faces.append((a,bottom,a+1))
    return p,n,uv,orient(p,n,faces)
def disc(radius,sectors,rings,bowl=False):
    # Iris sits on a spherical surface just outside sclera. Dark bowl pupil
    # has a physically recessed centre (relative to its raised outer rim).
    p=[(0,0,-1.031 if bowl else -1.02)];n=[(0,0,-1)];uv=[(.5,.5)];faces=[]
    for j in range(1,rings+1):
        r=radius*j/rings
        for i in range(sectors):
            a=2*math.pi*i/sectors;x,y=r*math.cos(a),r*math.sin(a)
            if bowl:
                z=-1.031-.024*(r/radius)**2
                norm=normalized((-.048*x/radius**2,-.048*y/radius**2,-1))
            else:
                z=-math.sqrt(1.02**2-r*r);norm=normalized((x,y,z))
            p.append((x,y,z));n.append(norm);uv.append((.5+.5*x/radius,.5-.5*y/radius))
    for i in range(sectors):
        k=(i+1)%sectors;faces.append((0,1+i,1+k))
        for j in range(rings-1):
            a=1+j*sectors+i;b=1+j*sectors+k;c=a+sectors;d=b+sectors
            faces.extend(((a,b,c),(b,d,c)))
    return p,n,uv,orient(p,n,faces)
def gltf(name,data,author,roughness,metal):
    folder=ROOT/name;folder.mkdir(exist_ok=True)
    author(folder);p,n,uv,idx=data;blob=bytearray();views=[];accessors=[]
    def accessor(values,components,typ,component,code,target,bounds=False):
        values=list(values);items=[i for v in values for i in v] if components>1 else values
        off=len(blob);assert off%4==0
        raw=struct.pack("<"+code*len(items),*items);blob.extend(raw)
        views.append({"buffer":0,"byteOffset":off,"byteLength":len(raw),"target":target})
        while len(blob)%4:blob.append(0)
        a={"bufferView":len(views)-1,"componentType":component,"count":len(values),"type":typ}
        if bounds:
            a["min"]=[min(v[i] for v in values) for i in range(components)]
            a["max"]=[max(v[i] for v in values) for i in range(components)]
        accessors.append(a);return len(accessors)-1
    P=accessor(p,3,"VEC3",5126,"f",34962,True);N=accessor(n,3,"VEC3",5126,"f",34962)
    U=accessor(uv,2,"VEC2",5126,"f",34962);I=accessor(idx,1,"SCALAR",5123,"H",34963)
    (folder/"Mesh.bin").write_bytes(blob)
    mat={"name":"M_"+name[3:],"pbrMetallicRoughness":{"baseColorTexture":{"index":0},"metallicFactor":metal,"roughnessFactor":roughness},
         "normalTexture":{"index":1,"scale":.8},"doubleSided":False,"alphaMode":"OPAQUE"}
    document={"asset":{"version":"2.0","generator":"Ember Abyss original observer authoring"},"scene":0,"scenes":[{"nodes":[0]}],
        "nodes":[{"name":name,"mesh":0}],"meshes":[{"name":name,"primitives":[{"attributes":{"POSITION":P,"NORMAL":N,"TEXCOORD_0":U},"indices":I,"material":0}]}],
        "materials":[mat],"buffers":[{"uri":"Mesh.bin","byteLength":len(blob)}],"bufferViews":views,"accessors":accessors,
        "images":[{"uri":"Base.png"},{"uri":"Normal.png"}],"textures":[{"source":0,"sampler":0},{"source":1,"sampler":0}],
        "samplers":[{"magFilter":9729,"minFilter":9987,"wrapS":10497,"wrapT":10497}]}
    file=folder/(name+".gltf");file.write_text(json.dumps(document,indent=2)+"\n",encoding="utf-8")
    return {"name":name,"vertices":len(p),"triangles":len(idx)//3,
            "files":{f.name:digest(f) for f in [file,folder/"Mesh.bin",folder/"Base.png",folder/"Normal.png"]}}
manifest=[
    gltf("SM_ObserverSclera",sphere(),sclera,.47,.02),
    gltf("SM_ObserverIris",disc(.59,72,12),iris,.42,.06),
    gltf("SM_ObserverPupil",disc(.185,48,8,True),pupil,.32,.015),
]
(ROOT/"manifest.json").write_text(json.dumps(manifest,indent=2)+"\n",encoding="utf-8")
print([(x["name"],x["vertices"],x["triangles"]) for x in manifest])
