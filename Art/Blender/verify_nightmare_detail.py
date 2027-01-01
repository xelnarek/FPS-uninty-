"""Independent runtime-format, species coverage, atlas and bound validation."""
import hashlib, json, struct,re, math
from pathlib import Path
from PIL import Image
root=Path(__file__).resolve().parents[2];out=root/'Assets/Resources/NightmareArt'
source=(root/'Assets/Scripts/ArenaRules.cs').read_text()
names=[x.strip() for x in re.search(r'enum EnemyKind\s*\{([^}]+)\}',source).group(1).split(',')]
casters=['Squid','OracleBoss','Wraith','TideLord','EchoStalker','RuinHarbinger']
report=json.loads((root/'Art/Blender/nightmare_detail160_report.json').read_text())
assert len(names)==22 and set(report)==set(names+['Bolt'+x for x in casters]+['FragmentBone','FragmentArmor','FragmentIchor'])
hashes=set()
for name,r in report.items():
    raw=(out/(name+'.bytes')).read_bytes();magic,n,k=struct.unpack_from('<4sII',raw)
    assert magic==b'UEM1' and 3<=n<=2400 and k%3==0 and k<=n*12 and len(raw)==12+16*n+k*2
    data=list(struct.iter_unpack('<6h2H',raw[12:12+16*n]));ids=struct.unpack_from('<'+'H'*k,raw,12+16*n)
    assert max(ids)<n and n==r['vertices'] and k//3==r['triangles']
    limit=(.29,)*3 if name.startswith('Bolt') else (.22,)*3 if name.startswith('Fragment') else (1.6,1.65,1.6)
    if name in names:assert r['anchorCount']>0 and r['anchorSurface'] and r['maximumOutside']<=.0025
    assert all(all(abs(v[i]/10000)<=limit[i] for i in range(3)) and .97<=sum((x/32767)**2 for x in v[3:6])<=1.03 for v in data)
    digest=hashlib.sha256(raw).hexdigest();assert digest==r['sha256'] and digest not in hashes,name
    hashes.add(digest)
for name,mode,linear in [('DetailAlbedo.png','RGB',False),('DetailNormal.png','RGB',True),('DetailPacked.png','RGBA',True)]:
    with Image.open(out/name) as im:
        assert im.size==(512,512) and im.mode==mode and im.getextrema()[0][0]<im.getextrema()[0][1]
    meta=(out/(name+'.meta')).read_text();assert 'enableMipMap: 1' in meta and f'sRGBTexture: {int(not linear)}' in meta
print('NIGHTMARE RESOURCE PASS:',len(names),'species,',len(casters),'hostile projectiles, 3 fracture shapes;',sum(r['triangles'] for r in report.values()),'triangles; anchors corrected',sum(r['correctedRoots'] for r in report.values()),'/',sum(r['anchorCount'] for r in report.values()))
