"""Export WetBasalt height from exactly the authored periodic channel function.

Usage: python Art/Blender/export_wet_basalt_height.py
Requires numpy; original PBR authoring script remains canonical.
No Blender scene initialization, no altered albedo/normal maps.
"""
import ast, math, sys, json, struct, zlib, binascii, hashlib
from pathlib import Path
import numpy as np
root=Path(__file__).resolve().parents[2]
src=root/'Art/Blender/build_pbr_material_library.py'
names={'noise','saturate','blend','smooth','crack_field','channels','chunk','png','quant','sample_seam'}
parsed=ast.parse(src.read_text())
keep=[p for p in parsed.body if isinstance(p,ast.FunctionDef) and p.name in names]
assert len(keep)==len(names)
exec(compile(ast.Module(body=keep,type_ignores=[]),str(src),'exec'))
out=root/'Assets/Art/MaterialLibrary/WetBasalt_Height.png'
rgb,height,metal,ao,sm,gain=channels('WetBasalt',1024)
height8=quant(height)
hRGB=np.repeat(height8[:,:,None],3,axis=2)
png(out,hRGB)
stat=sample_seam(hRGB)
assert height8.min()<height8.max() and stat['p99_ratio'] < 1.12
print(json.dumps({'material':'WetBasalt','size':1024,'gain':gain,'min_height':float(height.min()),'max_height':float(height.max()),'encoded_min':int(height8.min()),'encoded_max':int(height8.max()),'seam':stat},indent=2))
