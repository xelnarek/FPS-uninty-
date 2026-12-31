"""Measure silhouette visibility in actual Blender studio front render, not native UE.
Requires Pillow + numpy; output grayscale downsample and numerical metrics. No asset mutation.
"""
import argparse,json
from pathlib import Path
import numpy as np
from PIL import Image
p=argparse.ArgumentParser();p.add_argument('front',type=Path);p.add_argument('source',type=Path);p.add_argument('out',type=Path);a=p.parse_args()
a.out.mkdir(parents=True,exist_ok=True)
im=Image.open(a.front).convert('RGB');g=im.convert('L').resize((400,250),Image.Resampling.LANCZOS)
g.save(a.out/'nightmare-distance-grayscale.png')
g=np.asarray(g).astype(float);bg=float(np.median(g[:12,:]));entries={}
for i,name in enumerate(('BoneBreaker','WhisperMother','GraveReaper')):
    band=g[:,i*400//3:(i+1)*400//3];mask=band>=bg+10;ys,xs=np.where(mask);assert len(xs)>200,(name,len(xs))
    bright=band[mask];bbox=[int(xs.min()),int(ys.min()),int(xs.max()),int(ys.max())]
    p50=float(np.percentile(bright,50));p95=float(np.percentile(bright,95))
    assert p50-bg>20 and p95-bg>45,(name,p50,p95,bg)
    entries[name]={'maskPixels':len(xs),'bbox':bbox,'foregroundMedian':p50,'foregroundP95':p95,'medianDelta':p50-bg,'p95Delta':p95-bg}
maps={f:np.asarray(Image.open(a.source/f)).astype(float) for f in ('TrinityAlbedo.jpg','TrinityNormal.png','TrinityPacked.png')}
lanes=[]
for i in range(6):
    def lane(x):
        h=x.shape[0];return x[int(h*(5-i)/6)+10:int(h*(6-i)/6)-10]
    al,n,pack=map(lane,maps.values());l=al[...,0]*.2126+al[...,1]*.7152+al[...,2]*.0722;rough=255-pack[...,3]
    assert n[...,0].std()>5 and n[...,1].std()>4
    q05,q95=np.percentile(rough,[5,95]);assert q95-q05>=20
    lanes.append({'lane':i,'albedoLumaStd':round(float(l.std()),3),'normalXStd':round(float(n[...,0].std()),3),'normalYStd':round(float(n[...,1].std()),3),'roughnessP05':float(q05),'roughnessP95':float(q95)})
out={'studioLuminanceBackground':bg,'diagnosticSize':[400,250],'silhouettes':entries,'textureLanes':lanes,'nativeRuntimeVerified':False}
(a.out/'nightmare-studio-metrics.json').write_text(json.dumps(out,indent=2)+'\n');print(json.dumps(out,indent=2))
