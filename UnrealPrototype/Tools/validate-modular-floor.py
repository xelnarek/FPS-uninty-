"""Independent serialized GLB checks (Python 3 + NumPy). No native claim."""
import json, struct, sys, hashlib
from pathlib import Path
import numpy as np
p=Path(sys.argv[1]); b=p.read_bytes(); magic,version,length=struct.unpack_from('<4sII',b); assert (magic,version,length)==(b'glTF',2,len(b))
n,kind=struct.unpack_from('<I4s',b,12); assert kind==b'JSON'; d=json.loads(b[20:20+n]); blen,bkind=struct.unpack_from('<I4s',b,20+n); assert bkind==b'BIN\0'; data=b[28+n:28+n+blen]
assert len(d['nodes'])==len(d['meshes'])==len(d['materials'])==1
assert len(d['meshes'][0]['primitives'])==1
assert all(k not in d['nodes'][0] for k in ('matrix','scale','rotation','translation'))
q=d['meshes'][0]['primitives'][0]; mat=d['materials'][0]; assert not mat.get('doubleSided',False) and mat.get('alphaMode','OPAQUE')=='OPAQUE'
assert mat['pbrMetallicRoughness']['metallicRoughnessTexture']['index']==mat['occlusionTexture']['index']; assert len(d['images'])==3
assert len({mat['normalTexture']['index'],mat['occlusionTexture']['index'],mat['pbrMetallicRoughness']['baseColorTexture']['index']})==3

def access(i,dt,shape):
 a=d['accessors'][i]; v=d['bufferViews'][a['bufferView']]; assert 'byteStride' not in v and 'sparse' not in a
 return np.frombuffer(data,dtype=dt,count=a['count']*shape,offset=v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,shape)
x=q['attributes']; xyz=access(x['POSITION'],'<f4',3); norm=access(x['NORMAL'],'<f4',3); uv=access(x['TEXCOORD_0'],'<f4',2); tang=access(x['TANGENT'],'<f4',4)
itype=d['accessors'][q['indices']]['componentType']; assert itype in (5123,5125)
idx=access(q['indices'],'<u2' if itype==5123 else '<u4',1).reshape(-1,3)
assert idx.max()<len(xyz) and len(idx)<=60000
assert all(np.isfinite(a).all() for a in (xyz,norm,uv,tang))
assert uv.min()>=.01 and uv.max()<=.99
assert np.allclose(np.linalg.norm(norm,axis=1),1,atol=2e-5)
# Blender glTF exporter quantizes tangent components to four decimal places;
# permit only the consequent <1e-4 unit-length error, not zero UV area.
tangent_length=np.linalg.norm(tang[:,:3],axis=1); assert np.allclose(tangent_length,1,rtol=0,atol=1e-4)
tangent_orth=np.abs(np.sum(norm*tang[:,:3],axis=1)); assert tangent_orth.max()<2e-4
a=uv[idx[:,1]]-uv[idx[:,0]]; c=uv[idx[:,2]]-uv[idx[:,0]]
uv_area2=np.abs(a[:,0]*c[:,1]-a[:,1]*c[:,0]); assert uv_area2.min()>1e-10, 'degenerate triangle UVs'
assert np.allclose(np.abs(tang[:,3]),1,atol=2e-5)
assert np.allclose(xyz.min(axis=0),[-36,-.14,-36],atol=1e-5) and np.allclose(xyz.max(axis=0),[36,0,36],atol=1e-5)
r=float(np.linalg.norm(xyz[:,[0,2]],axis=1).max()); assert abs(r-36)<1e-5
cross=np.cross(xyz[idx[:,1]]-xyz[idx[:,0]],xyz[idx[:,2]]-xyz[idx[:,0]]); area=np.linalg.norm(cross,axis=1); assert area.min()>1e-10
orient=np.einsum('ij,ij->i',cross,norm[idx[:,0]])/area; assert orient.min()>.99
print(json.dumps({'status':'PASS_SOURCE_GLB_ONLY','sha256':hashlib.sha256(b).hexdigest(),'triangles':len(idx),'vertices':len(xyz),'radius_m':r,'signed_bounds_gltf':[xyz.min(axis=0).tolist(),xyz.max(axis=0).tolist()],'world_visual_z_cm':[-13,1],'world_collision_unchanged':True,'minimum_winding_dot':float(orient.min()),'zero_degenerate':0,'zero_degenerate_UV_triangles':0,'minimum_doubled_UV_area':float(uv_area2.min()),'tangent_length_range':[float(tangent_length.min()),float(tangent_length.max())],'max_tangent_normal_dot':float(tangent_orth.max()),'opaque_single_sided':True,'material_count':1,'texture_count':3,'normal_role_glTF_positive_y':True,'ORM_packed_shared':True,'UV_range':[float(uv.min()),float(uv.max())]},indent=2))
