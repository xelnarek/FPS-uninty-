"""Verify 1.30 armor without a Unity license, using only Python stdlib."""
from pathlib import Path
import math, struct, json, hashlib, re
ROOT=Path(__file__).resolve().parents[2]
ART=ROOT/'Assets/Resources/BlenderEnemies'
REPORT=json.loads((ROOT/'Art/Blender/enemy_export_report.json').read_text())
NAMES=('Veil','Oracle','Tide','Squid','Spider','Centipede')
BASE={'Veil':(2500,17),'Oracle':(2500,13),'Tide':(2300,15),'Squid':(2050,11),'Spider':(1950,11),'Centipede':(1050,9)}
GUIDS=set()

def image_size(path):
    data=path.read_bytes()
    if data.startswith(b'\x89PNG\r\n\x1a\n'):return struct.unpack_from('>II',data,16)
    assert data[:2]==b'\xff\xd8',path
    i=2
    while i<len(data):
        assert data[i]==255,path
        while data[i]==255:i+=1
        marker=data[i];i+=1
        n=struct.unpack_from('>H',data,i)[0]
        if marker in (0xc0,0xc1,0xc2,0xc3):
            h,w=struct.unpack_from('>HH',data,i+3);return w,h
        i+=n
    raise AssertionError(path)

def components(pos,idx):
    # Welding the UV seam by quantised position measures real sculpted parts.
    weld={};parent=[]
    for p in pos:
        if p not in weld:weld[p]=len(parent);parent.append(len(parent))
    def find(i):
        while parent[i]!=i:
            parent[i]=parent[parent[i]];i=parent[i]
        return i
    def connect(a,b):parent[find(a)]=find(b)
    for a,b,c in zip(idx[::3],idx[1::3],idx[2::3]):
        connect(weld[pos[a]],weld[pos[b]]);connect(weld[pos[a]],weld[pos[c]])
    return len(set(find(i) for i in range(len(parent))))

for name in NAMES:
    f=ART/(name+'.bytes')
    data=f.read_bytes(); magic,n,m=struct.unpack_from('<4sII',data)
    s=REPORT[name];budget,parts=BASE[name]
    assert magic==b'UEM1' and n==s['vertices']<=budget and m==s['triangles']*3
    assert len(data)==12+16*n+2*m and m%3==0 and m<=budget*12
    raw=[struct.unpack_from('<6h2H',data,12+i*16) for i in range(n)]
    pos=[v[:3] for v in raw];norm=[v[3:6] for v in raw]
    assert all(.98<sum((x/32767)**2 for x in v)<1.02 for v in norm)
    ix=struct.unpack_from('<'+'H'*m,data,12+16*n)
    assert max(ix)<n and min(ix)>=0
    assert components(pos,ix)==parts==s['components'], (name,components(pos,ix),parts)
    assert all(min(p[k] for p in pos)==round(10000*s['min'][k]) and max(p[k] for p in pos)==round(10000*s['max'][k]) for k in range(3))
    assert len({v[6:] for v in raw})>n*.60, (name,'UV usage')
    for suffix in ('Plating.jpg','Normal.png'):
        normal=suffix.startswith('Normal'); image=ART/(name+suffix);meta=image.with_name(image.name+'.meta').read_text()
        size=s['normal'] if normal else s['atlas']
        assert image_size(image)==(size,size),(name,suffix,image_size(image))
        assert re.search(r'^  textureType: '+str(1 if normal else 0)+r'$',meta,re.M)
        assert re.search(r'^    sRGBTexture: '+str(0 if normal else 1)+r'$',meta,re.M)
        assert re.search(r'^    enableMipMap: 1$',meta,re.M)
        android=meta.split('buildTarget: Android',1)[1].split('  - serializedVersion:',1)[0]
        assert 'maxTextureSize: '+str(min(size,256 if normal else 512)) in android and 'overridden: 1' in android
        assert 'maxTextureSize: '+str(size) in meta.split('buildTarget: DefaultTexturePlatform',1)[1].split('  - serializedVersion:',1)[0]
    for suffix in ('.bytes.meta','Plating.jpg.meta','Normal.png.meta'):
        g=re.search(r'^guid: ([0-9a-f]{32})$',(ART/(name+suffix)).read_text(),re.M)[1]
        assert g not in GUIDS,(name,g);GUIDS.add(g)
    print(f'{name:10}: {n:4} vtx, {m//3:4} tri, {parts} parts, textures {s["atlas"]}/{s["normal"]}, {hashlib.sha256(data).hexdigest()[:16]}')
print('ARMOR 1.30 DETAIL VALIDATION PASS')
