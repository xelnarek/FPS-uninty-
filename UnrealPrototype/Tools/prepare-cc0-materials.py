"""Reproduce the runtime maps from verified official Poly Haven original downloads.
    Requires Pillow/NumPy. PNG 16-bit RGB/RGBA is reduced to 8-bit by reading the
    high byte (Pillow RGB converts 16 to 8 on decode), no gamma/color transform.
    Unity-packed R=metal,G=AO,B=0,A=1-rough is for existing exporter only.
"""
import json, hashlib, shutil, sys
from pathlib import Path
import numpy as np
from PIL import Image
def digest(p): return hashlib.sha256(p.read_bytes()).hexdigest()
def prepare(src, dst):
    dst.mkdir(parents=True,exist_ok=True)
    records=json.loads((src/'provenance.json').read_text())
    records=[item for item in records if item['asset'] in ('monastery_stone_floor','castle_wall_varriation')]
    assert len(records)==6
    for item in records:
        name=item['filename']; p=src/name
        assert p.stat().st_size==item['bytes'] and digest(p)==item['sha256']
        with Image.open(p) as image:
            assert image.size==(2048,2048)
            arr=np.array(image.convert('RGB'))
            assert arr.dtype==np.uint8
        target=dst/name
        if item['role']=='base':
            shutil.copyfile(p,target)
        elif item['role']=='normal':
            Image.fromarray(arr,'RGB').save(target,compress_level=7)
        else:
            assert item['role']=='arm'
            target=dst/name.replace('_arm_','_packed_')
            output=np.zeros((*arr.shape[:2],4),np.uint8)
            output[:,:,0]=arr[:,:,2];output[:,:,1]=arr[:,:,0];output[:,:,3]=255-arr[:,:,1]
            assert np.array_equal(output[:,:,0],arr[:,:,2]) and np.array_equal(output[:,:,1],arr[:,:,0]) and np.array_equal(255-output[:,:,3],arr[:,:,1])
            Image.fromarray(output,'RGBA').save(target,compress_level=7)
        item['runtime']={'filename':target.name,'bytes':target.stat().st_size,'sha256':digest(target),'conversion': {'base':'original bytes','normal':'16-bit linear GL RGB to 8-bit RGB','arm':'16-bit linear ARM to 8-bit Unity-style RGBA for exporter'}[item['role']]}
    (dst/'provenance.json').write_text(json.dumps(records,indent=2)+'\n')
if __name__=='__main__': prepare(*map(Path,sys.argv[1:]))
