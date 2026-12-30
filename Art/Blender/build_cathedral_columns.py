"""Original cathedral pillar, authored/materialized/rendered inside Blender 4.3.
Build: blender -b --python Art/Blender/build_cathedral_columns.py
Writes a reproducible .blend, packed runtime mesh, 512 albedo and normal atlas.
All coordinates are metres; Y faces inward in Blender, mapped to -Z in Unity.
"""
import bpy, math, struct, random, json
from pathlib import Path
from mathutils import Vector
import numpy as np
import bmesh
ROOT=Path(__file__).resolve().parents[2]
ART=ROOT/'Art/Blender'; RES=ROOT/'Assets/Resources/BlenderWorld'
RES.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
regions=[(.025,.565),(.61,.79),(.83,.975)]
V=[];F=[];U=[];M=[];S=[]
def uv(material,u,v):
    start,end=regions[material];return (start+(end-start)*max(0,min(1,u)),.02+.96*max(0,min(1,v)))
def face(indices,coords,mat,smooth=False):
    F.append(tuple(indices));U.append(tuple(uv(mat,*x) for x in coords));M.append(mat);S.append(smooth)
def lathe(profile,n,mat=0,flute=0,smooth=False,phase=0):
    """Closed rotational masonry; profile=(height,radius), true UV seam, optional flutes."""
    off=len(V); z0,z1=profile[0][0],profile[-1][0]
    for k,(z,r) in enumerate(profile):
        for j in range(n):
            theta=2*math.pi*j/n+phase
            rr=r*(1+flute*math.cos(theta*8))
            V.append((rr*math.cos(theta),rr*math.sin(theta),z))
    for k in range(len(profile)-1):
        v0=(profile[k][0]-z0)/max(.001,z1-z0);v1=(profile[k+1][0]-z0)/max(.001,z1-z0)
        for j in range(n):
            a=off+k*n+j;b=off+k*n+(j+1)%n;c=b+n;d=a+n
            face([a,b,c,d],[(j/n,v0),((j+1)/n,v0),((j+1)/n,v1),(j/n,v1)],mat,smooth)
    for k,normal in [(0,-1),(len(profile)-1,1)]:
        z,r=profile[k];ids=[off+k*n+j for j in range(n)];
        if normal==-1:ids=ids[::-1]
        face(ids,[(.5+V[j][0]/max(.001,2.4*r),.5+V[j][1]/max(.001,2.4*r)) for j in ids],mat)

def fin(poly,angle,thickness,mat=0):
    """Extruded tracery blade: polygon is radius/height, tangential thickness."""
    radial=Vector((math.cos(angle),math.sin(angle),0)); tangent=Vector((-math.sin(angle),math.cos(angle),0)); off=len(V);n=len(poly)
    xmin,xmax=min(x for x,z in poly),max(x for x,z in poly);zmin,zmax=min(z for x,z in poly),max(z for x,z in poly)
    for sign in (-1,1):
        for r,z in poly:V.append(tuple(radial*r+tangent*(thickness*sign*.5)+Vector((0,0,z))))
    coords=[((r-xmin)/max(.001,xmax-xmin),(z-zmin)/max(.001,zmax-zmin)) for r,z in poly]
    face([off+i for i in range(n)],coords,mat)
    face([off+n+i for i in reversed(range(n))],coords[::-1],mat)
    for j in range(n):
        k=(j+1)%n;face([off+j,off+n+j,off+n+k,off+k],[(0,0),(1,0),(1,1),(0,1)],mat)

def relief_plate(shape,ybase,yfront,mat):
    """Inward-facing beveled relief; shape in X/Z, faces local +Y."""
    off=len(V);n=len(shape);cx=sum(x for x,z in shape)/n;cz=sum(z for x,z in shape)/n
    w=max(x for x,z in shape)-min(x for x,z in shape);h=max(z for x,z in shape)-min(z for x,z in shape)
    for y,s in ((ybase,1),(yfront,.88)):
        for x,z in shape:V.append((cx+(x-cx)*s,y,cz+(z-cz)*s))
    coords=[(.5+(x-cx)/w,.5+(z-cz)/h) for x,z in shape]
    face([off+i for i in range(n)],coords,mat);face([off+n+i for i in reversed(range(n))],coords[::-1],mat)
    for j in range(n):
        k=(j+1)%n;face([off+j,off+n+j,off+n+k,off+k],[(0,0),(1,0),(1,1),(0,1)],mat)

# Solid basalt plinth, chamfered shoulders and concentric face moulding.
lathe([(-1.55,1.58),(-1.42,1.63),(-.78,1.63),(-.66,1.54),(-.60,1.30),(.17,1.30),(.30,1.19)],12,2,0,False,math.pi/12)
lathe([(.27,1.17),(.36,1.26),(.60,1.26),(.72,1.16),(.80,1.16),(.87,1.02),(.99,1.02),(1.12,.84)],16,0,0,False,math.pi/16)
lathe([(.60,1.265),(.64,1.285),(.69,1.285),(.73,1.20)],16,1,0,False,math.pi/16)
# Actual fluted stone shaft, eight relief ridges, taper and grooved courses.
lathe([(1.08,.82),(1.28,.88),(1.43,.83),(2.70,.81),(2.77,.76),(2.84,.81),(4.38,.76),(4.45,.71),(4.52,.76),(6.18,.72),(6.25,.67),(6.32,.72),(7.52,.65),(7.72,.69),(7.83,.77)],24,0,.105,True)
lathe([(1.18,.87),(1.25,.96),(1.31,.96),(1.38,.86)],16,1,0,True)
# Capitals: carved outward petals sweep into the arches, not floating boxes.
lathe([(7.71,.76),(7.81,.87),(7.97,.83),(8.20,1.12),(8.31,1.22),(8.47,1.22),(8.56,1.10),(8.62,.92)],16,0,.055,True)
lathe([(8.29,1.235),(8.34,1.28),(8.39,1.28),(8.43,1.235)],16,1,0,True)
for i in range(8):
    a=i*math.pi/4
    fin([(.68,7.41),(.83,7.62),(1.17,8.24),(1.27,8.35),(.89,8.38),(.66,8.10)],a,.15,1 if i%2==0 else 0)
# High, pierced-looking gothic silhouette: tapered obsidian crown, buttress feathers, gold ribs.
lathe([(8.57,.96),(8.77,.99),(9.05,.86),(9.3,.81),(10.2,.72),(11.25,.51),(12.2,.33),(13.1,.12),(13.62,.035)],16,2,.07,True)
lathe([(8.76,1.01),(8.80,1.04),(8.91,.96),(8.97,.92)],16,1,0,True)
for i in range(4):
    a=i*math.pi/2+math.pi/4
    fin([(.82,8.92),(1.25,9.0),(1.04,9.64),(1.15,10.41),(.87,11.06),(.50,11.83),(.36,11.12),(.63,9.94)],a,.17,0)
    fin([(.81,9.05),(1.13,9.16),(.98,9.72),(.91,10.45),(.61,11.24),(.48,11.48),(.70,10.17)],a,.048,1)
# Inward-facing carved seal, integrating the visual motif rather than a new light.
relief_plate([(-.39,3.8),(0,4.52),(.39,3.8),(.28,3.25),(0,2.95),(-.28,3.25)],.68,.94,2)
relief_plate([(-.27,3.74),(0,4.28),(.27,3.74),(0,3.22)],.92,1.02,1)
relief_plate([(-.14,3.74),(0,4.02),(.14,3.74),(0,3.47)],1.00,1.085,2)
# Keep all decorative geometry at a common local origin. Recalculate consistent outward normals.
mesh=bpy.data.meshes.new('Riven Cathedral column mesh');mesh.from_pydata(V,[],F);mesh.update()
obj=bpy.data.objects.new('Riven Cathedral column',mesh);bpy.context.collection.objects.link(obj)
uv_layer=mesh.uv_layers.new(name='Atlas UV')
for p,coords,mat,smooth in zip(mesh.polygons,U,M,S):
    p.material_index=mat;p.use_smooth=smooth
    for loop,coord in zip(p.loop_indices,coords):uv_layer.data[loop].uv=coord
bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free();mesh.update()
# Procedural texture atlas authored into Blender Image assets; deterministic coherent mineral veins.
size=512; rng=np.random.default_rng(84219)
y,x=np.mgrid[0:size,0:size].astype(np.float32)/(size-1)
def coherent(a,b):
    return .55*np.sin((a*6+b*2)*2*np.pi)+.29*np.sin((a*13-b*8)*2*np.pi+.8)+.16*np.sin((a*37+b*19)*2*np.pi+1.6)
noise=(coherent(x,y)+.12*rng.normal(size=x.shape)).astype(np.float32)
vein=np.exp(-np.abs(np.sin((x*4+y*1.6+.15*noise)*np.pi*2))*21)
height=(.48+.11*noise-.08*vein).astype(np.float32)
base=np.empty((size,size,3),np.float32)
stone=np.array([.38,.34,.33],np.float32);gold=np.array([.56,.36,.19],np.float32);obsidian=np.array([.19,.18,.25],np.float32)
for lo,hi,col,k in [(0,.585,stone,0),(.585,.81,gold,1),(.81,1.001,obsidian,2)]:
    mask=(x>=lo)&(x<hi);n=noise[mask];v=vein[mask];ys=y[mask]
    rgb=col[None,:]*(1+.23*n[:,None])
    if k==0:rgb+=v[:,None]*np.array([.08,.058,.043]);rgb*=.94+.08*np.cos(ys[:,None]*np.pi*4)
    if k==1:
        patina=np.maximum(0,(n-.22)*1.3);rgb=(1-patina[:,None]) * rgb + patina[:,None]*np.array([.13,.37,.31]);rgb+=v[:,None]*np.array([.08,.04,.019])
    if k==2:rgb+=v[:,None]*np.array([.06,.04,.095])
    base[mask]=np.clip(rgb,.035,.87)
# Work in sRGB encoded bytes for Unity and Blender color texture.
rgba=np.concatenate((np.clip(base,0,1),np.ones((size,size,1),np.float32)),axis=2)
tex=bpy.data.images.new('Column mineral / bronze / obsidian atlas',width=size,height=size,alpha=False);tex.colorspace_settings.name='sRGB';tex.pixels.foreach_set(rgba.ravel());tex.filepath_raw=str(RES/'RivenColumnAlbedo.jpg');tex.file_format='JPEG';tex.save();tex.pack()
# Tangent-space normal: derivatives of continuous height field, modest relief, no complex noise shader in game.
height=height.reshape(256,2,256,2).mean(axis=(1,3));dy,dx=np.gradient(height);norm=np.stack((-dx*6,-dy*6,np.ones_like(dx)),axis=-1);norm/=np.linalg.norm(norm,axis=-1,keepdims=True)
nrgba=np.concatenate((norm*.5+.5,np.ones((256,256,1),np.float32)),axis=2)
normal=bpy.data.images.new('Column tangent normal',width=256,height=256,alpha=False);normal.colorspace_settings.name='Non-Color';normal.pixels.foreach_set(nrgba.ravel());normal.filepath_raw=str(RES/'RivenColumnNormal.png');normal.file_format='PNG';normal.save();normal.pack()
mat=bpy.data.materials.new('Riven cathedral atlas');mat.use_nodes=True
nodes=mat.node_tree.nodes;links=mat.node_tree.links;bsdf=nodes.get('Principled BSDF');bsdf.inputs['Roughness'].default_value=.5
image=nodes.new('ShaderNodeTexImage');image.image=tex;image.interpolation='Linear';links.new(image.outputs['Color'],bsdf.inputs['Base Color'])
normalnode=nodes.new('ShaderNodeTexImage');normalnode.image=normal;nn=nodes.new('ShaderNodeNormalMap');nn.inputs['Strength'].default_value=.7;links.new(normalnode.outputs['Color'],nn.inputs['Color']);links.new(nn.outputs['Normal'],bsdf.inputs['Normal'])
for _ in range(3):mesh.materials.append(mat)
# Export triangle soup with exact normals and UV seams; dedupe by all 8 float fields.
mesh.calc_loop_triangles();data=[];indices=[];unique={};tris=0
for tri in mesh.loop_triangles:
    for li in tri.loops:
        loop=mesh.loops[li];p=mesh.vertices[loop.vertex_index].co;n=mesh.corner_normals[li].vector;u=mesh.uv_layers.active.data[li].uv
        vals=tuple(round(f,6) for f in (*[p.x,p.z,-p.y],*[n.x,n.z,-n.y],u.x,u.y));
        if vals not in unique:unique[vals]=len(data);data.append(vals)
        indices.append(unique[vals])
    tris+=1
print("Geometry counts",len(data),len(indices)//3);assert len(data)<5000 and len(indices)//3<3000
with (RES/'RivenColumn.bytes').open('wb') as out:
    out.write(struct.pack('<4sII',b'RCW1',len(data),len(indices)))
    for row in data:out.write(struct.pack('<8f',*row))
    out.write(struct.pack('<'+'H'*len(indices),*indices))
# Independent geometry report: no degenerate triangles, consistent face/vertex normals, known safe bounds.
A=np.array(data,np.float32);I=np.array(indices).reshape(-1,3);P=A[:,:3];N=A[:,3:6]
cross=np.cross(P[I[:,1]]-P[I[:,0]],P[I[:,2]]-P[I[:,0]]);norms=np.linalg.norm(cross,axis=1);assert (norms>1e-8).all()
orient=np.einsum('ij,ij->i',cross,N[I].mean(axis=1));assert (orient>0).all(),float(orient.min())
lo=P.min(axis=0).tolist();hi=P.max(axis=0).tolist();assert lo[1]>=-1.6 and hi[1]<14 and max(abs(lo[2]),abs(hi[2]))<=1.7
assert (A[:,6:]>=0).all() and (A[:,6:]<=1).all()
report={'format':'RCW1','vertices':len(data),'triangles':len(I),'bounds_min':lo,'bounds_max':hi,'orientation_percent':float((orient>0).mean()*100),'degenerate':int((norms<=1e-8).sum()),'atlas_px':512,'normal_px':256,'batch_instances':12,'batch_vertices':len(data)*12,'batch_triangles':len(I)*12}
(ART/'riven_column_validation.json').write_text(json.dumps(report,indent=2)+'\n');print('WORLD ART VALIDATED',report)
# Studio render of the real exported mesh/atlas. Show both full silhouette and inward engraved relief.
for name,loc,rot in [('Column rear',(-4.4,-1.7,0),math.pi*.55),('Column distant',(4.5,-2.5,0),-.35)]:
    cp=obj.copy();cp.data=obj.data;bpy.context.collection.objects.link(cp);cp.location=loc;cp.rotation_euler.z=rot
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-1.59));floor=bpy.context.object;floor.name='Studio ground'
fl=bpy.data.materials.new('Studio slate');fl.diffuse_color=(.075,.095,.13,1);floor.data.materials.append(fl)
# Camera and light oriented to inward face (+Y).
def point_at(o,target):o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
def area(name,loc,energy,color,size):
    d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.color=color;d.shape='DISK';d.size=size;o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);o.location=loc;point_at(o,(0,0,6));return o
area('Warm broad key',(-8,8,14),2600,(1,.72,.48),7);area('Cold rim',(7,-5,13),2600,(.42,.61,1),6);area('Front fill',(0,12,5),1200,(.69,.84,1),8)
scene=bpy.context.scene;scene.world.color=(.09,.11,.14);scene.render.engine='CYCLES';scene.cycles.samples=48;scene.cycles.use_denoising=False
scene.render.resolution_x=1440;scene.render.resolution_y=1000;scene.render.resolution_percentage=100
camera=bpy.data.objects.new('Studio camera',bpy.data.cameras.new('Studio camera'));bpy.context.collection.objects.link(camera);camera.location=(9.5,26,10);point_at(camera,(0,0,5.9));camera.data.type='ORTHO';camera.data.ortho_scale=22;scene.camera=camera
scene.view_settings.view_transform='AgX';scene.render.filepath=str(ART/'riven_column_preview.png')
bpy.ops.wm.save_as_mainfile(filepath=str(ART/'riven_column_source.blend'),compress=True)
bpy.ops.render.render(write_still=True)
