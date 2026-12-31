"""Validate 1.42 UEM1 geometry, textures, normals, mobile import and asset IDs."""
from pathlib import Path
import struct,json,re,hashlib,math
from PIL import Image,ImageStat
ROOT=Path(__file__).resolve().parents[2];assets=ROOT/'Assets/Resources/BlenderEnemies';report=json.load(open(ROOT/'Art/Blender/enemy_armor142_report.json'))
limits={'Maw':(.54,.35,.455),'Knight':(1.22,1.22,.89),'KnightGuard':(.57,.43,.20)}
assert set(report)==set(limits)
ids={}
for f in (ROOT/'Assets').rglob('*.meta'):
    m=re.search(r'^guid: ([0-9a-f]{32})$',f.read_text(errors='replace'),re.M)
    if m:ids.setdefault(m[1],[]).append(f)
for name,s in report.items():
    p=assets/(name+'.bytes');b=p.read_bytes();magic,n,m=struct.unpack_from('<4sII',b);assert magic==b'UEM1' and n==s['vertices'] and m==s['triangles']*3 and m%3==0
    assert len(b)==12+16*n+2*m and n<=s['budget'] and hashlib.sha256(b).hexdigest()==s['sha256']
    verts=[struct.unpack_from('<6h2H',b,12+i*16) for i in range(n)];ix=struct.unpack_from('<'+'H'*m,b,12+16*n);assert max(ix)<n
    assert all(abs(v[i]/10000)<=limits[name][i]+.0001 for i in range(3) for v in verts)
    assert all(.98<sum((x/32767)**2 for x in v[3:6])<1.02 for v in verts)
    outward=0
    for ia,ib,ic in zip(ix[::3],ix[1::3],ix[2::3]):
        a,b,c=(verts[i] for i in (ia,ib,ic));u=[b[i]-a[i] for i in range(3)];w=[c[i]-a[i] for i in range(3)];cross=(u[1]*w[2]-u[2]*w[1],u[2]*w[0]-u[0]*w[2],u[0]*w[1]-u[1]*w[0]);assert any(cross)
        outward+=sum(cross[i]*(a[i+3]+b[i+3]+c[i+3]) for i in range(3))>0
    assert outward==m//3
    for suffix,size,isnormal in [('Plating.jpg',512,False),('Normal.png',256,True)]:
        f=assets/(name+suffix);im=Image.open(f);im.load();assert im.size==(size,size) and min(ImageStat.Stat(im.convert('RGB')).stddev[:2])>2
        meta=Path(str(f)+'.meta').read_text();assert 'enableMipMap: 1' in meta
        platform=re.search(r'buildTarget: Android\n\s*maxTextureSize: (\d+)([\s\S]*?)(?=  - serializedVersion:|\Z)',meta);assert platform and int(platform[1])==size and 'overridden: 1' in platform[2]
        if isnormal:assert 'textureType: 1' in meta and 'sRGBTexture: 0' in meta
        guid=re.search(r'^guid: ([0-9a-f]{32})$',meta,re.M)[1];assert len(ids[guid])==1
    guid=re.search(r'^guid: ([0-9a-f]{32})$',Path(str(p)+'.meta').read_text(),re.M)[1];assert len(ids[guid])==1
    print(f'{name}: {n} vertices, {m//3} triangles, {outward}/{m//3} correctly oriented, 512/256 maps and Android caps, unique GUIDs')
assert report['KnightGuard']['vertices'] < 5*1452
print('EMBER 142 ORIGINAL ARMOR VALIDATION PASS')
