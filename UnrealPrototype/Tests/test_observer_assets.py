"""Portable preflight: exact source hashes, actual glTF buffers/UVs/winding/PBR.
No Unreal import or renderer here; native gates must run separately.
"""
import hashlib,json,math,runpy,shutil,struct,tempfile
from pathlib import Path
project=Path(__file__).resolve().parents[1]
source=project/"SourceAssets"/"ObserverEye"
helper=runpy.run_path(str(project/"Content"/"Python"/"import_observer_eye.py"))
verify=helper["verify_payload"]
entries=verify(source)
totals=[0,0]
for e in entries:
    path=source/e["name"];g=json.loads((path/(e["name"]+".gltf")).read_text());data=(path/"Mesh.bin").read_bytes()
    primitive=g["meshes"][0]["primitives"][0]
    def read(a,n):
        accessor=g["accessors"][a];view=g["bufferViews"][accessor["bufferView"]]
        code="f" if accessor["componentType"]==5126 else "H"
        return struct.unpack_from("<"+code*(accessor["count"]*n),data,view["byteOffset"])
    p=read(primitive["attributes"]["POSITION"],3);norm=read(primitive["attributes"]["NORMAL"],3);uv=read(primitive["attributes"]["TEXCOORD_0"],2);idx=read(primitive["indices"],1)
    assert len(p)==len(norm)==3*e["vertices"] and len(uv)==2*e["vertices"] and len(idx)==3*e["triangles"]
    assert all(math.isfinite(x) for x in (*p,*norm,*uv)) and max(idx)<e["vertices"] and min(uv)>=0 and max(uv)<=1
    for i in range(0,len(norm),3):assert .99<=math.sqrt(sum(x*x for x in norm[i:i+3]))<=1.01
    for i in range(0,len(idx),3):
        a,b,c=(v*3 for v in idx[i:i+3]);u=[p[b+k]-p[a+k] for k in range(3)];v=[p[c+k]-p[a+k] for k in range(3)]
        cr=(u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0])
        assert sum(x*x for x in cr)>1e-14 and sum(cr[k]*(norm[a+k]+norm[b+k]+norm[c+k]) for k in range(3))>0
    z=p[2::3]
    if e["name"]=="SM_ObserverIris":assert max(z)<-.8 and min(z)<-1.0
    if e["name"]=="SM_ObserverPupil":assert max(z)<-1.02 and min(z)<max(z)-.02
    for name in ("Base.png","Normal.png"):
        raw=(path/name).read_bytes()
        assert raw[:8]==b"\x89PNG\r\n\x1a\n" and raw[12:16]==b"IHDR"
        w,h,bitdepth,colortype=struct.unpack_from(">IIBB",raw,16)
        assert 128<=w<=1024 and 128<=h<=1024 and bitdepth==8 and colortype==2
    totals[0]+=e["vertices"];totals[1]+=e["triangles"]
assert totals==[2791,5400]
with tempfile.TemporaryDirectory() as d:
    copy=Path(d)/"eye";shutil.copytree(source,copy)
    f=copy/"SM_ObserverIris"/"Mesh.bin";raw=f.read_bytes();f.write_bytes(raw[:-1]+bytes([raw[-1]^1]))
    try: verify(copy);raise AssertionError("tampered mesh passed")
    except RuntimeError as err:assert "SHA mismatch" in str(err)
    f.write_bytes(raw)
    # Even a maliciously rehashed emissive graph must fail the material policy.
    f=copy/"SM_ObserverIris"/"SM_ObserverIris.gltf";g=json.loads(f.read_text());g["materials"][0]["emissiveFactor"]=[.1,.2,.3];f.write_text(json.dumps(g))
    manifest=json.loads((copy/"manifest.json").read_text())
    next(x for x in manifest if x["name"]=="SM_ObserverIris")["files"][f.name]=hashlib.sha256(f.read_bytes()).hexdigest()
    (copy/"manifest.json").write_text(json.dumps(manifest))
    try: verify(copy);raise AssertionError("emissive graph passed")
    except RuntimeError as err:assert "nonemissive" in str(err)
print(f"EMBER OBSERVER SOURCE PASS: {totals[0]} vertices, {totals[1]} triangles, six RGB texture hashes, PBR/winding/UV, tamper rejection")

# Preflight the complete destination set before touching any existing asset.
class MockMesh: pass
class MockLibrary:
    mode="clean"
    def does_asset_exist(self,path):return self.mode=="stale" and path.endswith("SM_ObserverIris")
    def load_asset(self,path):return MockMesh()
    def get_metadata_tag(self,*args):return "stale"
    def does_directory_exist(self,path):return self.mode=="partial" and path.endswith("SM_ObserverPupil")
    def list_assets(self,*args,**kwargs):return ["partial"]
class MockUnreal:
    StaticMesh=MockMesh
    EditorAssetLibrary=MockLibrary()
assert len(helper["preflight_destinations"](project,MockUnreal))==3
for mode in ("stale","partial"):
    MockUnreal.EditorAssetLibrary.mode=mode
    try:helper["preflight_destinations"](project,MockUnreal);raise AssertionError(mode+" destination passed")
    except RuntimeError as err:assert mode in str(err).lower()
print("EMBER OBSERVER DESTINATION PREFLIGHT PASS: clean, stale and partial fixtures")
