"""Original source-only lookdev floor. Blender 4.3+; no existing assets edited.
Usage: blender -b --python Tools/author-modular-floor.py -- <output-dir>
Texture encoding: glTF OpenGL normals (+Y); UE importer converts once.
"""
import bpy
import sys, math, random, json, struct, zlib, hashlib
from pathlib import Path
import numpy as np
from mathutils import Vector
from mathutils.geometry import tessellate_polygon

OUT=Path(sys.argv[sys.argv.index("--")+1]).resolve(); OUT.mkdir(parents=True,exist_ok=True)
SEED=481920; rng=random.Random(SEED); N=128; RADIUS=36.0
SIZE=2048; CELL=SIZE//2
bpy.ops.object.select_all(action="SELECT"); bpy.ops.object.delete(use_global=False)
scene=bpy.context.scene
scene.unit_settings.system="METRIC"; scene.unit_settings.scale_length=1.0

# Original periodic multiscale wave noise, blended with high-pass grain from
# the project’s existing CC0 photographic stone (no copied slab layout).
# Atlas quadrants: cool basalt,
# black wet basalt, oxidized bronze, recessed grout. No newly fetched textures.
def png(path, arr):
    h,w,_=arr.shape
    def chunk(t,d): return struct.pack(">I",len(d))+t+d+struct.pack(">I",zlib.crc32(t+d)&0xffffffff)
    rows=b"".join(b"\0"+row.tobytes() for row in arr)
    path.write_bytes(b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",struct.pack(">IIBBBBB",w,h,8,2,0,0,0))+chunk(b"IDAT",zlib.compress(rows,6))+chunk(b"IEND",b""))
def noise(coords, count, amin, amax, seed):
    rr=random.Random(seed); y,x=coords; v=np.zeros(x.shape,np.float32)
    for _ in range(count):
        fx=rr.randint(amin,amax); fy=rr.randint(amin,amax)*rr.choice([-1,1])
        v+=np.cos((fx*x+fy*y)*2*np.pi+rr.random()*6.283185).astype(np.float32)
    return np.clip(.5+v/(2.8*math.sqrt(count)),0,1)
grid=np.indices((CELL,CELL),dtype=np.float32)/CELL
photo_path=Path(__file__).resolve().parents[1]/"SourceAssets/CC0Materials/monastery_stone_floor_diff_2k.jpg"
photo_sha=hashlib.sha256(photo_path.read_bytes()).hexdigest()
assert photo_sha=="aa12137fff1728bbbfe98b30480e33a34cba3b5c096575702c1d66939214e14a", "CC0 photograph changed; inspect before regenerating"
photo=bpy.data.images.load(str(photo_path),check_existing=True); photo.scale(CELL,CELL)
pg=np.empty(CELL*CELL*4,np.float32); photo.pixels.foreach_get(pg); pg=pg.reshape(CELL,CELL,4)[::-1,:,:3].mean(axis=-1); bpy.data.images.remove(photo)
# Blur removals at two scales preserve mineral grain and micro-pits but not the
# original repeated paving layout; use different transforms in each quadrant.
def smooth(a,passes):
 for n in range(passes): a=(a+np.roll(a,1,0)+np.roll(a,-1,0)+np.roll(a,1,1)+np.roll(a,-1,1))*.2
 return a
pg=np.clip((pg-smooth(pg,22))/(max(float(pg.std()),.035)*2),-.9,.9)
base=np.zeros((SIZE,SIZE,3),np.uint8); orm=base.copy(); nor=base.copy()
for i in range(4):
    a=noise(grid,14,1,7,SEED+i); b=noise(grid,18,8,32,SEED+i+18)
    fine=noise(grid,14,70,170,SEED+i+58); grit=noise(grid,9,180,390,SEED+i+91)
    vein=np.clip(1-abs(b-.5)*17,0,1)**4
    pits=np.clip((.22-fine)*5,0,1)
    if i==0: palette=(77,73,71); delta=(a-.5)*36+(b-.5)*19+(fine-.5)*12-vein*18-pits*10; rough=.65+.22*b; metal=np.zeros_like(a); height=.54*a+.21*b+.13*fine-.12*vein
    elif i==1: palette=(55,59,61); delta=(a-.5)*27+(b-.5)*13+(fine-.5)*9-vein*10; rough=.22+.30*a; metal=np.zeros_like(a); height=.3*a+.13*b+.047*fine-.06*vein
    elif i==2:
        oxide=np.clip((a-.49)*4,0,1); palette=(112,80,54); delta=(b-.5)*25+(fine-.5)*13-pits*20
        rough=.32+.32*oxide+.08*b; metal=.78-.48*oxide; height=.36*b+.11*fine-.13*pits
    else: palette=(42,40,43); delta=(a-.5)*16+(b-.5)*13+(fine-.5)*21; rough=.82+.14*b; metal=np.zeros_like(a); height=.25*b+.13*fine+.06*grit
    grain=np.rot90(pg,i)
    if i!=2:
        delta+=grain*(36 if i==0 else 23 if i==1 else 18)
        rough=np.clip(rough+grain*.08,.14,.99)
        height+=grain*(.23 if i==0 else .09 if i==1 else .13)
    rgb=np.stack([np.clip(c+delta,0,255) for c in palette],-1)
    if i==2: rgb=rgb*(1-oxide[...,None]*.52)+np.array([49,86,79])*oxide[...,None]*.40
    ao=np.clip(.94-.16*vein-.10*pits,0,1)
    dy,dx=np.gradient(height); vx=-dx*4.; vy=dy*4.; vz=np.ones_like(dx)
    length=np.sqrt(vx*vx+vy*vy+vz*vz)
    normal=np.stack([vx/length,vy/length,vz/length],-1)
    row=i//2; col=i%2; sl=np.s_[row*CELL:(row+1)*CELL,col*CELL:(col+1)*CELL]
    base[sl]=rgb.astype(np.uint8); orm[sl]=(np.stack([ao,rough,metal],-1)*255).astype(np.uint8); nor[sl]=((normal*.5+.5)*255).astype(np.uint8)
for name,a in [("T_ModularFloor_BC.png",base),("T_ModularFloor_ORM.png",orm),("T_ModularFloor_N_GL.png",nor)]: png(OUT/name,a)
# One atlas material; separate channels have proper semantic meaning.
mat=bpy.data.materials.new("M_ModularFloor_Atlas"); mat.use_nodes=True; mat.use_backface_culling=True
nodes=mat.node_tree.nodes; links=mat.node_tree.links; bs=nodes.get("Principled BSDF")
def image(path, linear=False):
    im=bpy.data.images.load(str(OUT/path),check_existing=True)
    im.colorspace_settings.name="Non-Color" if linear else "sRGB"
    n=nodes.new("ShaderNodeTexImage"); n.image=im; n.interpolation="Linear"; return n
bc=image("T_ModularFloor_BC.png"); links.new(bc.outputs["Color"],bs.inputs["Base Color"])
om=image("T_ModularFloor_ORM.png",True); sep=nodes.new("ShaderNodeSeparateColor"); links.new(om.outputs["Color"],sep.inputs["Color"])
links.new(sep.outputs["Green"],bs.inputs["Roughness"]); links.new(sep.outputs["Blue"],bs.inputs["Metallic"])
# glTF exporter recognizes this exact optional AO group.
grp=bpy.data.node_groups.new("glTF Material Output","ShaderNodeTree")
grp.interface.new_socket(name="Occlusion",in_out="INPUT",socket_type="NodeSocketFloat")
gn=nodes.new("ShaderNodeGroup"); gn.node_tree=grp; links.new(sep.outputs["Red"],gn.inputs["Occlusion"])
nm=image("T_ModularFloor_N_GL.png",True); nn=nodes.new("ShaderNodeNormalMap")
nn.inputs["Strength"].default_value=.75; links.new(nm.outputs["Color"],nn.inputs["Color"]); links.new(nn.outputs["Normal"],bs.inputs["Normal"])

verts=[]; faces=[]; loopuv=[]; stats={"pavers":0,"copper_segments":0,"rivets":0,"inlaid_marks":0,"fracture_tiles":0,"substrate":0}; footprints=[]
def face(indices, tile, center, span, angle, shift=(0,0)):
    faces.append(indices); out=[]
    if len(indices)==4:
        # Vertical/bevel quads cannot use planar XY UV: coincident XY at
        # different Z would produce zero tangent. Unwrap each side strip.
        edge=math.dist(verts[indices[0]],verts[indices[1]])
        rise=math.dist(verts[indices[1]],verts[indices[2]])
        du=min(.65,max(.004,edge/max(span,.01)))
        dv=min(.27,max(.004,rise/max(span,.01)))
        u0=.5-du*.5+shift[0]; v0=.5-dv*.5+shift[1]
        for u,v in [(u0,v0),(u0+du,v0),(u0+du,v0+dv),(u0,v0+dv)]:
            out.append(((tile%2+u)*.5,(1-tile//2+v)*.5))
        loopuv.append(out); return
    c,s=math.cos(angle),math.sin(angle)
    for k in indices:
        x,y,z=verts[k]; xx=(x-center[0])*c-(y-center[1])*s; yy=(x-center[0])*s+(y-center[1])*c
        # Atlas padding 8 px; preserve precision and avoid crossing material cells.
        u=.5+xx/span+shift[0]; v=.5+yy/span+shift[1]
        u=max(.012,min(.988,u)); v=max(.012,min(.988,v))
        out.append(((tile%2+u)*.5, (1-tile//2+v)*.5))
    loopuv.append(out)
def triangulated(idx,tile,center,span,angle,shift):
    ps=[Vector(verts[k]) for k in idx]
    # Blender tessellation returns indices in 4.3, Vector objects in older versions.
    bypos={tuple(p):idx[n] for n,p in enumerate(ps)}
    for tri in tessellate_polygon([ps]):
        ids=[idx[v] if isinstance(v,int) else bypos[tuple(v)] for v in tri]
        face(ids,tile,center,span,angle,shift)
def slab(poly, tile, hi=0, low=-.052, inset=.015, bevel=.014, uv_shift=(0,0), rot=0):
    # All polygon faces are CCW in XY. Bevel top inset; no coplanar overlays.
    x=sum(p[0] for p in poly)/len(poly); y=sum(p[1] for p in poly)/len(poly)
    radius=max(math.hypot(p[0]-x,p[1]-y) for p in poly)
    factor=max(.83,1-inset/max(radius,.01)); fb=max(.79,factor-bevel/max(radius,.01))
    rings=[]
    for f,z in [(factor,low),(factor,hi-bevel*.7),(fb,hi)]:
        row=[]
        for px,py in poly:
            row.append(len(verts)); verts.append((x+(px-x)*f,y+(py-y)*f,z))
        rings.append(row)
    ctr=(x,y); span=max(.4,radius*3.1)
    triangulated(rings[2],tile,ctr,span,rot,uv_shift)
    triangulated(list(reversed(rings[0])),tile,ctr,span,rot,uv_shift)
    for r in range(2):
        for i in range(len(poly)):
            j=(i+1)%len(poly); face([rings[r][i],rings[r][j],rings[r+1][j],rings[r+1][i]],tile,ctr,span,rot,uv_shift)
    footprints.append((poly,tile))
def point(r,j): a=math.tau*j/N; return (r*math.cos(a),r*math.sin(a))
def region(lo,hi,start,end): return [point(hi,j) for j in range(start,end+1)]+([point(lo,j) for j in range(end,start-1,-1)] if lo else [(0,0)])
# Continuous opaque substrate covers all gaps and original 128 segment perimeter.
slab([point(RADIUS,j) for j in range(N)],3,hi=-.056,low=-.14,inset=0,bevel=.001)
stats["substrate"]=1
# Different paver lengths each ring. Rings at 2.8, 12.2, 24.7 carry physical bronze borders.
rings=[(0,2.65,False),(2.65,2.92,True),(2.92,6.3,False),(6.3,9.3,False),(9.3,12.05,False),(12.05,12.35,True),(12.35,15.9,False),(15.9,19.1,False),(19.1,22.0,False),(22,24.5,False),(24.5,24.82,True),(24.82,28.2,False),(28.2,31.8,False),(31.8,35.65,False),(35.65,36,True)]
for ri,(lo,hi,bronze) in enumerate(rings):
    current=(ri*7)%N; limit=current+N
    mid=max(.8,(hi+lo)/2); ideal=max(2,round(3.2*N/(math.tau*mid)))
    while current<limit:
        step=min(limit-current,(4 if bronze else max(2,ideal+rng.randint(-2,3))))
        if limit-current-step==1: step+=1
        poly=region(lo,hi,current,current+step)
        meanangle=math.tau*(current+step*.5)/N
        wet=(math.sin(meanangle*2+.4*ri)+.43*math.cos(meanangle*5-1.6*ri)+rng.uniform(-.45,.45))>.82
        tile=2 if bronze else int(wet)
        # A few intentionally split pavers: two halves, physical fracture seam,
        # no missing face or elevated slab. Alternate cut along radial direction.
        split=not bronze and lo>0 and step>=4 and rng.random()<.14
        if split:
            at=current+max(2,step//2)
            for pp in [region(lo,hi,current,at),region(lo,hi,at,current+step)]:
                slab(pp,tile,inset=.026,bevel=.022,rot=meanangle+rng.uniform(-.5,.5),uv_shift=(rng.uniform(-.12,.12),rng.uniform(-.12,.12)))
                stats["pavers"]+=1
            stats["fracture_tiles"]+=1
        else:
            slab(poly,tile,hi=-.014 if bronze else 0.,inset=.011 if bronze else .023,bevel=.009 if bronze else .021,rot=meanangle+rng.uniform(-.3,.3),uv_shift=(rng.uniform(-.12,.12),rng.uniform(-.12,.12)))
            stats["copper_segments" if bronze else "pavers"]+=1
        current+=step
    if bronze:
        # Rivets are inset, visible from close range and never exceed floor Z=0.
        for j in range(1,N,4):
            px,py=point((lo+hi)*.5,j); rr=.045
            poly=[(px+rr*math.cos(math.tau*k/8),py+rr*math.sin(math.tau*k/8)) for k in range(8)]
            slab(poly,2,hi=0,low=-.023,inset=.002,bevel=.006); stats["rivets"]+=1
        # Original angular seal marks inset in the broad middle bands. Each
        # is a dark solid kite with a notch, embedded in bronze (not luminous).
        if ri in (5,10):
            for j in range(3,N,8):
                ang=math.tau*j/N; radial=(math.cos(ang),math.sin(ang)); tang=(-radial[1],radial[0]); cx,cy=point((lo+hi)*.5,j)
                corners=[(-.10,-.18),(.10,0),(-.10,.18),(-.035,0)]
                pp=[(cx+radial[0]*u+tang[0]*v,cy+radial[1]*u+tang[1]*v) for u,v in corners]
                slab(pp,3,hi=-.003,low=-.024,inset=.002,bevel=.004); stats["inlaid_marks"]+=1
mesh=bpy.data.meshes.new("SM_AbyssFloor_Modular_LookDev"); mesh.from_pydata(verts,[],faces); mesh.update(); mesh.validate(verbose=True)
uv=mesh.uv_layers.new(name="UV0")
for p,coords in zip(mesh.polygons,loopuv):
    for i,coord in zip(p.loop_indices,coords): uv.data[i].uv=coord
ob=bpy.data.objects.new(mesh.name,mesh); scene.collection.objects.link(ob); ob.data.materials.append(mat)
mesh.calc_loop_triangles()
assert max(v.co.z for v in mesh.vertices)<=1e-6
assert max(math.hypot(v.co.x,v.co.y) for v in mesh.vertices)<=36.00001
assert len(mesh.loop_triangles)<60000
# Check every triangulated face (area, finite unit normals) and closed-component edge use.
import collections
edge_use=collections.Counter()
for p in mesh.polygons:
    assert p.area>1e-10, ("degenerate",p.index)
    assert abs(p.normal.length-1)<1e-5
    for e in p.edge_keys: edge_use[tuple(sorted(e))]+=1
assert set(edge_use.values())=={2},collections.Counter(edge_use.values())
for i in range(3): assert all(math.isfinite(v.co[i]) for v in mesh.vertices)
bpy.context.view_layer.objects.active=ob; ob.select_set(True)
# Export only the original floor asset; render rig isn't part of the interchange asset.
bpy.ops.export_scene.gltf(filepath=str(OUT/"SM_AbyssFloor_Modular_LookDev.glb"),export_format="GLB",use_selection=True,export_yup=True,export_normals=True,export_tangents=True,export_texcoords=True,export_materials="EXPORT")
for im in bpy.data.images:
    if im.source=="FILE": im.pack()
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/"AbyssFloor_Modular_LookDev.blend"))
# Representative studio only: not controller/runtime screenshots. Reuse original floor materials.
world=bpy.data.worlds.new("Neutral dusk"); world.use_nodes=True; world.node_tree.nodes.get("Background").inputs[0].default_value=(.23,.25,.32,1); world.node_tree.nodes.get("Background").inputs[1].default_value=.12; scene.world=world
def area(name,loc,energy,color,size,target):
    d=bpy.data.lights.new(name,"AREA"); d.energy=energy; d.color=color; d.shape="DISK"; d.size=size
    o=bpy.data.objects.new(name,d); scene.collection.objects.link(o); o.location=loc; o.rotation_euler=(Vector(target)-o.location).to_track_quat("-Z","Y").to_euler()
area("Cool key",(0,-12,16),4500,(.68,.78,1),12,(0,0,0)); area("Warm rim",(9,12,8),2600,(1,.48,.21),7,(0,0,0)); area("Fill",(-12,5,12),2300,(.90,.92,1),11,(0,0,0))
camdata=bpy.data.cameras.new("LookDevCamera"); cam=bpy.data.objects.new("LookDevCamera",camdata); scene.collection.objects.link(cam); scene.camera=cam
scene.render.engine="CYCLES"; scene.cycles.samples=8; scene.cycles.use_denoising=False
scene.render.resolution_x=1120; scene.render.resolution_y=700; scene.render.resolution_percentage=100
scene.view_settings.view_transform="AgX"
def shot(name,pos,target,lens):
    cam.location=pos; cam.rotation_euler=(Vector(target)-cam.location).to_track_quat("-Z","Y").to_euler(); camdata.lens=lens
    scene.render.filepath=str(OUT/name); bpy.ops.render.render(write_still=True)
shot("Floor_HeadAngle.png",(0,-5,1.66),(1,4,0),24)
shot("Floor_Top.png",(0,-1,88),(0,0,0),26)
shot("Floor_Close.png",(0,-11.6,1.3),(0,-12.5,0),34)
stats.update({"seed":SEED,"mesh":ob.name,"triangles":len(mesh.loop_triangles),"vertices":len(mesh.vertices),"faces":len(mesh.polygons),"radius_m":max(math.hypot(v.co.x,v.co.y) for v in mesh.vertices),"z_m":[min(v.co.z for v in mesh.vertices),max(v.co.z for v in mesh.vertices)],"edge_incidence":dict(collections.Counter(edge_use.values())),"atlas_px":SIZE,"source_units":"metres; glTF +Y up, Unreal imports centimetres","source_provenance":"Original deterministic geometry/atlas; high-pass grain reused from existing project CC0 photograph","existing_cc0_sha256":photo_sha,"outputs":{f.name:{"bytes":f.stat().st_size,"sha256":hashlib.sha256(f.read_bytes()).hexdigest()} for f in OUT.iterdir() if f.is_file()}})
(OUT/"floor-validation.json").write_text(json.dumps(stats,indent=2))
print("EMBER MODULAR FLOOR SOURCE PASS",json.dumps(stats))
