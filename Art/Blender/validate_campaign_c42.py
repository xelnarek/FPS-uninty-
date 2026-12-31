"""Independent profile and binary validation. CPU only; not a Unity play test."""
import json,struct,math,uuid,hashlib
from pathlib import Path
from collections import deque
import numpy as np
ROOT=Path(__file__).resolve().parents[2];RES=ROOT/'Assets/Resources/CampaignC42';P=json.loads((RES/'CampaignC42.json').read_text())
assert P['activeByDefault'] is False and P['mode']=='FutureCampaignOnly'
assert P['floorRadius']==42 and P['safeRadius']==40.9 and len(P['zones'])==4
assert len(P['spawnRing']['fixedAnchors'])==48 and len(P['colliders'])==32
stats={'lod0_triangles':0,'lod1_triangles':0,'lod0_vertices':0,'lod1_vertices':0,'sha256':{}}
for c in P['visualChunks']:
    f=RES/c['file'];raw=f.read_bytes();assert raw[:4]==b'C42M'
    nv,ni=struct.unpack_from('<ii',raw,4)
    assert (nv,ni)==(c['vertices'],c['indices']) and nv<65536 and ni%3==0 and len(raw)==12+nv*32+ni*2
    v=np.frombuffer(raw,'<f4',count=nv*8,offset=12).reshape(nv,8);idx=np.frombuffer(raw,'<u2',count=ni,offset=12+nv*32).reshape(-1,3)
    assert idx.max()<nv and np.isfinite(v).all() and (np.linalg.norm(v[:,[0,2]],axis=1)<=42.001).all()
    assert v[:,1].min()>=-1.901 and v[:,1].max()<=5.2
    assert (np.abs(np.linalg.norm(v[:,3:6],axis=1)-1)<.01).all()
    tri=v[idx];cross=np.cross(tri[:,1,:3]-tri[:,0,:3],tri[:,2,:3]-tri[:,0,:3]);assert np.min(np.linalg.norm(cross,axis=1))>1e-8,(c['file'],'degenerate')
    assert (np.sum(cross*tri[:,:,3:6].sum(axis=1),axis=1)>0).all(),(c['file'],'winding')
    lod=c['lod'];stats[f'lod{lod}_triangles']+=ni//3;stats[f'lod{lod}_vertices']+=nv
    stats['sha256'][c['file']]=hashlib.sha256(raw).hexdigest()
assert stats['lod0_triangles']<8000 and stats['lod1_triangles']<3000
assert stats['lod1_triangles']<stats['lod0_triangles']*.5
# Floor physics mesh at 160 segments: effective inradius exceeds mathematical clamp.
inradius=42*math.cos(math.pi/160);assert inradius-40.9>1.08
def local(c,x,z):
    a=math.radians(c['yaw']);dx=x-c['center'][0];dz=z-c['center'][2]
    return math.cos(a)*dx-math.sin(a)*dz,math.sin(a)*dx+math.cos(a)*dz
def dims(c):return (c['size'][0],c['size'][2]) if c['kind']=='box' else (c['width'],c['length'])
def clearance(c,x,z):
    u,v=local(c,x,z);w,d=dims(c)
    return math.hypot(max(0,abs(u)-w*.5),max(0,abs(v)-d*.5))
outer=0
for c in P['colliders']:
    w,d=dims(c);a=math.radians(c['yaw'])
    for u in (-w/2,w/2):
      for v in (-d/2,d/2):
        x=c['center'][0]+math.cos(a)*u+math.sin(a)*v;z=c['center'][2]-math.sin(a)*u+math.cos(a)*v
        outer=max(outer,math.hypot(x,z));assert math.hypot(x,z)<33.1
    assert clearance(c,0,0)>10
    if c['kind']=='wedge':
        assert c['rise']==.95 and c['width']>=4.8 and math.atan(c['rise']/c['length'])<=math.atan(.25)
        # Exact low-floor / high-platform boundary: endpoints coincide with the
        # corresponding terrace edges, so no abrupt stepoffset discontinuity.
        terrace=next(b for b in P['colliders'] if b['id']==c['id'].split('_')[0]+'_terrace')
        ux,uz=local(terrace,c['center'][0],c['center'][2]);assert abs(ux)<1e-5
        boundary=uz+(.5*c['length'] if c['highAtPositiveZ'] else -.5*c['length'])
        assert abs(abs(boundary)-terrace['size'][2]*.5)<1e-5
        assert abs(c['rise']-(terrace['center'][1]+terrace['size'][1]/2))<1e-5
anchors=P['spawnRing']['fixedAnchors'];minclear=min(clearance(c,p[0],p[2]) for c in P['colliders'] for p in anchors)
assert minclear>4 and max(math.hypot(p[0],p[2]) for p in anchors)<P['safeRadius']-2.2
# Conservative navigation flood: even treat every terrace/ramp as impassable,
# expanded .8 m for wide enemies. A continuous route remains from all 48
# outer-ring anchors to the hub. Actual AI routing still requires integration.
step=.5;N=168;axis=(np.arange(N)-N//2)*step
X,Z=np.meshgrid(axis,axis,indexing='ij');walk=X*X+Z*Z<=(P['safeRadius']-.8)**2
for c in P['colliders']:
    a=math.radians(c['yaw']);dx=X-c['center'][0];dz=Z-c['center'][2];u=np.cos(a)*dx-np.sin(a)*dz;v=np.sin(a)*dx+np.cos(a)*dz
    w,d=dims(c);dist=np.hypot(np.maximum(0,np.abs(u)-w*.5),np.maximum(0,np.abs(v)-d*.5))
    walk &= dist>.8
start=(N//2,N//2);seen=np.zeros(walk.shape,dtype=bool);seen[start]=True;q=deque([start])
while q:
    i,j=q.popleft()
    for di,dj in [(1,0),(-1,0),(0,1),(0,-1)]:
        a,b=i+di,j+dj
        if 0<=a<N and 0<=b<N and walk[a,b] and not seen[a,b]:seen[a,b]=True;q.append((a,b))
for p in anchors:
    ij=(round(p[0]/step)+N//2,round(p[2]/step)+N//2);assert seen[ij]
assert seen.sum()==walk.sum()
# Exhaustive anchor-selection geometry, maximum search bounded at 48.
for i in range(360):
    for radius in (0,10,20,30,40.9):
        x,z=radius*math.cos(math.radians(i)),radius*math.sin(math.radians(i))
        assert any(math.hypot(p[0]-x,p[2]-z)>=12 for p in anchors)
rule=(ROOT/'Assets/Scripts/CampaignC42Rules.cs').read_text();assert 'FloorRadius=42f, SafeRadius=40.9f' in rule and 'AnchorCount=48' in rule and 'AnchorRadius=36.8f' in rule
stats.update(profile=P['id'],activeByDefault=False,colliders=len(P['colliders']),spawnAnchors=len(anchors),spawnMinObstacleClearance=round(minclear,4),maxColliderRadius=round(outer,4),floorInradius=round(inradius,6),edgeMargin=round(inradius-40.9,6),rampSlopeDegrees=round(math.degrees(math.atan(.95/4.8)),6),navigationGridCells=int(walk.sum()),navigationReachableCells=int(seen.sum()),spawnPlayerCases=1800,nativeUnity=False,csharpCompiled=False)
(ART:=ROOT/'Art/Blender'/'campaign_c42_validation.json').write_text(json.dumps(stats,indent=2)+'\n')
print(json.dumps({k:v for k,v in stats.items() if k!='sha256'},indent=2))
# Asset GUIDs deterministic and unique; TextAsset runtime loading, no importer
# settings outside this dormant profile.
ns=uuid.UUID('e5288571-217a-4554-8aef-714707e04ef9')
for f in [*(RES.glob('*.bytes')),RES/'CampaignC42.json']:
    guid=uuid.uuid5(ns,f.relative_to(ROOT).as_posix()).hex
    Path(str(f)+'.meta').write_text(f'fileFormatVersion: 2\nguid: {guid}\nTextScriptImporter:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
folder=Path(str(RES)+'.meta');folder.write_text(f'fileFormatVersion: 2\nguid: {uuid.uuid5(ns,RES.relative_to(ROOT).as_posix()).hex}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
src=ROOT/'Assets/Scripts/CampaignC42Rules.cs'
Path(str(src)+'.meta').write_text(f'fileFormatVersion: 2\nguid: {uuid.uuid5(ns,src.relative_to(ROOT).as_posix()).hex}\nMonoImporter:\n  externalObjects: {{}}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {{instanceID: 0}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
