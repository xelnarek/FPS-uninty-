"""Original Library of Madness archive module for Ember Abyss, Blender 4.3.
Run: blender -b -t 4 --python build_library_shelf.py -- /path/to/output
RLB1: Unity x,y,z, outward normals, UV; little-endian eight floats per vertex and uint16 indices.
No external assets. Origin at floor. Blender +Y/front converts to Unity -Z.
"""
import bpy, math, struct, random, json, sys, pathlib
import numpy as np
from mathutils import Vector
import bmesh
ROOT=pathlib.Path(sys.argv[sys.argv.index('--')+1]) if '--' in sys.argv else pathlib.Path(__file__).parent
ROOT.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
rng=random.Random(142119)
V=[];F=[];UV=[];materials=[]
# 8 original atlas regions, stone / carved walnut / bronze / parchment / four cloth spines.
STONE,WOOD,BRONZE,PAGE,RED,GREEN,VIOLET,BLUE=range(8)

def uv(material,u,v):
    col,row=material%4,material//4
    return ((col+.045+.91*u)/4,(row+.045+.91*v)/2)
def polygon(pts,mat,coords=None):
    off=len(V);V.extend(pts);F.append(tuple(range(off,off+len(pts))))
    if coords is None:coords=[(0,0),(1,0),(1,1),(0,1)] if len(pts)==4 else [(0,.25),(1,.25),(.5,1)]
    UV.append([uv(mat,*x) for x in coords]);materials.append(mat)
def box(center,size,mat,angle=0,front=None):
    # Angle is in front plane; book lean and cracked shelf angles preserved.
    cx,cy,cz=center;a,b,c=[q*.5 for q in size];co,si=math.cos(angle),math.sin(angle)
    pts=[]
    for x,y,z in [(-a,-b,-c),(a,-b,-c),(a,b,-c),(-a,b,-c),(-a,-b,c),(a,-b,c),(a,b,c),(-a,b,c)]:
        pts.append((cx+co*x+si*z,cy+y,cz-si*x+co*z))
    for k,face in enumerate([(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]):
        # book's exposed spine faces +Y, pages opposite, top and sides.
        fm=front if k==4 and front is not None else mat
        polygon([pts[i] for i in face],fm)
def prism(poly,back,front,mat):
    # Planar XZ shape with extrusion along Y. All polygons convex.
    n=len(poly);p=[(x,back,z) for x,z in poly]+[(x,front,z) for x,z in poly]
    coords=[];xs=[x for x,z in poly];zs=[z for x,z in poly]
    for x,z in poly:coords.append(((x-min(xs))/max(.001,max(xs)-min(xs)),(z-min(zs))/max(.001,max(zs)-min(zs))))
    polygon(p[:n],mat,coords);polygon(p[n:][::-1],mat,coords[::-1]);
    for j in range(n):polygon([p[j],p[(j+1)%n],p[(j+1)%n+n],p[j+n]],mat)
def block_arch(span,base,height,width,depth,mat,segments=12):
    # An ogival silhouette: slope smoothly outwards at spring and turns into pointed apex.
    # Separate tapered masonry wedges; cracks achieved by deliberate tiny joint spacing.
    def shape(t):
        side=-1 if t<.5 else 1
        a=abs(2*t-1)
        return span*side*math.sin(a*math.pi/2),base+height*(1-a**1.25)
    for j in range(segments):
        t0=(j+.032)/segments;t1=(j+.968)/segments
        a=np.array(shape(t0));b=np.array(shape(t1));d=b-a;d=d/np.linalg.norm(d);n=np.array([-d[1],d[0]])*width*.5
        poly=[tuple(a-n),tuple(b-n),tuple(b+n),tuple(a+n)]
        prism(poly,depth[0],depth[1],mat)
def circle(cx,cz,r,w,back,front,mat,n=20):
    for j in range(n):
        t=2*math.pi*j/n;u=2*math.pi*(j+1)/n
        poly=[(cx+rr*math.cos(ang),cz+rr*math.sin(ang)) for rr,ang in [(r-w,t),(r,t),(r,u),(r-w,u)]]
        prism(poly,back,front,mat)

# Stone plinth: tiered foot, two strong vertical buttresses, carved bronze shoulder caps.
box((0,-.05,.17),(8.85,1.9,.34),STONE)
box((0,.03,.43),(8.55,1.68,.22),BRONZE)
box((0,0,.60),(8.7,1.74,.18),STONE)
box((0,-.60,3.8),(8.2,.26,6.2),WOOD)
for sign in (-1,1):
    x=4.14*sign
    box((x,0,3.47),(.52,1.48,5.75),STONE)
    for b in [.76,1.02,6.04,6.26]:box((x,.06,b),(.74,1.7,.16),BRONZE)
    box((x,.10,6.55),(.78,1.72,.35),STONE)
    box((x-.14*sign,.80,3.48),(.10,.10,4.90),BRONZE)
    box((x+.14*sign,.80,3.48),(.10,.10,4.90),BRONZE)
    # Spike crowned buttress
    prism([(x-.36,6.70),(x+.36,6.70),(x,8.48)],-.68,.83,STONE)
    prism([(x-.12,7.88),(x+.12,7.88),(x,8.66)],-.55,.74,BRONZE)
    # Librarian rails / bookcase pilasters; separate distinct relief from stone
    box((1.22*sign,.10,3.25),(.25,1.25,5.25),WOOD)
    box((1.22*sign,.76,3.25),(.07,.07,5.05),BRONZE)
# Archive crest carved framing, slender inner arch, golden external ribs.
block_arch(4.10,6.38,4.20,.46,(-.63,.72),STONE,16)
block_arch(3.83,6.39,3.96,.14,(.64,.86),BRONZE,16)
# Gothic apex and recessed central obscure manuscript chamber.
prism([(-.24,10.36),(.24,10.36),(0,11.02)],(-.5),.82,BRONZE)
prism([(-1.04,2.24),(1.04,2.24),(1.04,6.36),(0,7.30),(-1.04,6.36)],-.70,-.47,WOOD)
block_arch(1.11,4.94,2.0,.22,(-.52,.62),WOOD,10)
block_arch(.95,4.95,1.77,.10,(.59,.78),BRONZE,10)
circle(0,6.10,.83,.13,.69,.83,BRONZE,16)
prism([(-.25,6.10),(0,6.57),(.25,6.10),(0,5.63)],.70,.83,VIOLET)
for x in (-.35,.35):box((x,.74,6.1),(.065,.065,.63),BRONZE,x*.65)
# Shelf decks with one nasty crack; shelves alternate widths and broken fragments, not identical slats.
for row,z in enumerate([1.10,2.34,3.68,5.02]):
    for sign in (-1,1):
        xc=sign*2.68
        if row==2 and sign==1:
            box((2.02,.16,z), (1.45,1.35,.19),WOOD,-.08)
            box((3.47,.16,z-.11),(1.21,1.30,.19),WOOD,.13)
            box((2.02,.86,z+.01),(1.45,.08,.105),BRONZE,-.08)
            box((3.47,.83,z-.10),(1.21,.08,.105),BRONZE,.13)
        else:
            box((xc,.16,z),(2.63,1.45,.19),WOOD)
            box((xc,.89,z+.02),(2.63,.075,.105),BRONZE)
        x=sign*2.67-1.11
        last=x+2.25
        for k in range(7):
            width=rng.uniform(.19,.32);height=rng.uniform(.51,.91);depth=rng.uniform(.48,.82);lean=rng.uniform(-.10,.10)
            if row==2 and sign==1:continue # visible empty broken deck, no floating volumes
            if k in ((3,) if row%2==0 else (5,)):
                x+=.24;continue
            if x+width>last:break
            color=rng.choice([RED,GREEN,VIOLET,BLUE]);cx=x+width*.5;cy=.40-rng.uniform(0,.09);cz=z+.10+height*.5
            box((cx,cy,cz),(width,depth,height),PAGE,lean,front=color)
            # original copper spine caps; not every book dressed identically.
            if k%3==0:box((cx,cy+depth*.5+.023,cz),(width*.83,.045,height*.78),color,lean)
            x+=width+.035
# Reading lectern centered in module; sealed tome and decorative metal ridges.
box((0,.10,.95),(1.72,1.26,.39),STONE)
box((0,.18,2.12),(.42,.85,2.01),WOOD)
box((0,.18,3.19),(1.78,1.3,.19),BRONZE)
box((-.36,.33,3.40),(.67,.91,.26),PAGE,-.08,front=RED)
box((.36,.33,3.40),(.67,.91,.26),PAGE,.08,front=RED)
box((0,.83,3.38),(.08,.14,.27),BRONZE)
# Ladder hung on the right, with bronze rails and offset broken rung.
for x in (3.14,3.64):box((x,1.03,3.23),(.10,.11,4.56),BRONZE)
for z in [1.32,1.83,2.36,2.89,3.95,4.47,5.0]:box((3.39,1.03,z),(.64,.10,.085),BRONZE)
box((3.25,1.03,3.39),(.28,.11,.08),BRONZE,-.28)
# Small fallen closed books at plinth
for k in range(5):box((-1.15-k*.33,.78,.85+k*.02),(.31,.43,.13),PAGE,.08*k,front=RED if k%2 else BLUE)

# Mesh from generated authored topology, UV atlas and independent render materials.
mesh=bpy.data.meshes.new('The Unwritten Archive — original module');mesh.from_pydata(V,[],F);mesh.update()
uv_layer=mesh.uv_layers.new(name='Library Atlas UV')
for p,coords in zip(mesh.polygons,UV):
    for i,coord in zip(p.loop_indices,coords):uv_layer.data[i].uv=coord
# Recalculate normals for all independently constructed surfaces using explicit cross position tests.
# Since polygon helper emitted disconnected points, weld only exact coincident coordinates before normal calculation,
# preserving UV corners. Adjacent boxes do not share coincident corners except intersecting ornamental seams.
bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=1e-6);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free();mesh.update()
obj=bpy.data.objects.new('Library of Madness | Unwritten Archive',mesh);bpy.context.collection.objects.link(obj)
# Original tile atlas with mineral mottling, vertical woodgrain, oxidized bronze and handwritten spines.
N=1024;T=256;H=512
Y,X=np.mgrid[0:N,0:N].astype(np.float32);base=np.zeros((N,N,3),np.float32);height=np.zeros((N,N),np.float32)
np_rng=np.random.default_rng(142119)
colors=[(.26,.26,.30),(.21,.115,.073),(.49,.32,.13),(.65,.53,.35),(.34,.076,.085),(.11,.24,.18),(.25,.135,.30),(.085,.20,.29)]
for i in range(8):
    y0=(i//4)*H;x0=(i%4)*T
    yy,xx=np.mgrid[0:H,0:T].astype(np.float32);u=xx/T;v=yy/H
    nr=np_rng.normal(0,1,(H,T));coarse=(np.sin(u*29+v*11)+np.sin(u*51-v*17)+.7*np.sin(v*83+u*7))*.33
    fine=nr*.13+np.sin(u*147+v*179)*.10
    pattern=coarse*.11+fine*.10
    if i==STONE:
        veins=np.exp(-np.abs(np.sin(u*17+v*23+.65*np.sin(v*18)))*24);pattern-=veins*.075
        h=.4+coarse*.12+fine*.058-veins*.08
    elif i==WOOD:
        g=np.sin(102*u+2.2*np.sin(v*17)+1.1*np.sin(v*47)+3*np.sin(u*19+v*4))
        grooves=np.sin(320*u+1.4*np.sin(v*14)+2*np.sin(u*33+v*9))
        pattern=.052*g+.018*grooves+.036*coarse+.015*nr
        h=.45+.046*g+.021*grooves+.013*nr
    elif i==BRONZE:
        patina=(np.sin(u*32+v*24)+np.sin(v*29-u*23))*.5
        pattern=.08*coarse+.035*fine-.045*patina
        h=.47+coarse*.045+fine*.035
    elif i==PAGE:
        lines=np.sin(v*math.pi*155+u*.3)
        pattern=.055*lines+.04*coarse+.008*nr
        h=.52+lines*.018+fine*.014
    else:
        # Stamped brass spine ornament: inset gold edge, horizontal fillets, ornamental diamond and worn linework.
        weave=np.sin(u*math.pi*82)*np.sin(v*math.pi*150)
        pattern=.04*coarse+.012*weave+.007*nr
        edge=((np.abs(u-.09)<.012)|(np.abs(u-.91)<.012)) & (v>.07)&(v<.93)
        fillet=np.zeros_like(u,dtype=bool)
        for f in [.105,.15,.28,.71,.85,.895]:fillet |= (np.abs(v-f)<.011)&(u>.14)&(u<.86)
        dia=np.abs((np.abs(u-.5)*1.5+np.abs(v-.5)*2)-.37)<.019
        # illegible tiny engraved glyphs, non-language linear marks.
        glyph=(v>.36)&(v<.64)&(((np.sin((u-.17)*63)>0.88)&(np.sin(v*173)>.1))|((np.sin(v*95)>.94)&(u>.24)&(u<.76)))
        gild=(edge|fillet|dia|glyph)&(nr>-.85)
        h=.45+.016*weave+.038*gild+.018*coarse
    rgb=np.array(colors[i],np.float32)[None,None,:]+pattern[...,None]*np.array([.92,.84,.72],np.float32)
    if i==BRONZE:rgb+=np.maximum(0,patina)[...,None]*np.array([-.10,.025,.02])
    if i>=4:rgb[gild]=np.array([.59,.40,.19])+coarse[gild,None]*.08
    base[y0:y0+H,x0:x0+T]=np.clip(rgb,.035,.92);height[y0:y0+H,x0:x0+T]=h
rgba=np.concatenate((base,np.ones((N,N,1),np.float32)),axis=2)
color=bpy.data.images.new('Original library atlas',width=N,height=N,alpha=False);color.colorspace_settings.name='sRGB';color.pixels.foreach_set(rgba.ravel());color.filepath_raw=str(ROOT/'LibraryShelfAlbedo.jpg');color.file_format='JPEG';color.save();color.pack()
# Moderate tangent-normal amplitude; downsample 2x to retain Android memory budget.
h=height.reshape(512,2,512,2).mean((1,3));dy,dx=np.gradient(h);norm=np.stack([-dx*2.7,-dy*2.7,np.ones_like(h)],axis=-1);norm/=np.linalg.norm(norm,axis=2)[...,None]
nrgba=np.concatenate((norm*.5+.5,np.ones((512,512,1),np.float32)),axis=2)
normal=bpy.data.images.new('Original library tangent normal',width=512,height=512,alpha=False);normal.colorspace_settings.name='Non-Color';normal.pixels.foreach_set(nrgba.ravel());normal.filepath_raw=str(ROOT/'LibraryShelfNormal.png');normal.file_format='PNG';normal.save();normal.pack()
mat=bpy.data.materials.new('Quarried marble, walnut, bronze and forbidden cloth');mat.use_nodes=True;nodes=mat.node_tree.nodes;links=mat.node_tree.links;bsdf=nodes.get('Principled BSDF');bsdf.inputs['Roughness'].default_value=.60;bsdf.inputs['Metallic'].default_value=.12
tex=nodes.new('ShaderNodeTexImage');tex.image=color;links.new(tex.outputs['Color'],bsdf.inputs['Base Color'])
nt=nodes.new('ShaderNodeTexImage');nt.image=normal;nn=nodes.new('ShaderNodeNormalMap');nn.inputs['Strength'].default_value=.72;links.new(nt.outputs['Color'],nn.inputs['Color']);links.new(nn.outputs['Normal'],bsdf.inputs['Normal']);mesh.materials.append(mat)
# Export, strict independent structural checks, no degenerate triangles.
mesh.calc_loop_triangles();data=[];indices=[];unique={}
for tri in mesh.loop_triangles:
    for li in tri.loops:
        lp=mesh.loops[li];p=mesh.vertices[lp.vertex_index].co;n=mesh.corner_normals[li].vector;u=mesh.uv_layers.active.data[li].uv
        vals=tuple(round(float(f),6) for f in (p.x,p.z,-p.y,n.x,n.z,-n.y,u.x,u.y))
        if vals not in unique:unique[vals]=len(data);data.append(vals)
        indices.append(unique[vals])
A=np.array(data,np.float32);I=np.array(indices).reshape(-1,3);P=A[:,:3];B=A[:,3:6]
cross=np.cross(P[I[:,1]]-P[I[:,0]],P[I[:,2]]-P[I[:,0]]);norms=np.linalg.norm(cross,axis=1);orientation=np.einsum('ij,ij->i',cross,B[I].mean(axis=1));lo=P.min(axis=0).tolist();hi=P.max(axis=0).tolist()
assert len(data)<=6000,(len(data),len(indices));assert len(indices)<=12000;assert np.isfinite(A).all();assert (norms>1e-8).all();assert (orientation>0).all(),float(orientation.min());assert lo[1]>=0 and hi[1]<=13 and max(abs(lo[0]),abs(hi[0]))<=5 and max(abs(lo[2]),abs(hi[2]))<=2.5;assert (A[:,6:]>=0).all() and (A[:,6:]<=1).all();assert np.allclose(np.linalg.norm(B,axis=1),1,atol=.002)
with (ROOT/'LibraryShelf.bytes').open('wb') as out:
    out.write(struct.pack('<4sII',b'RLB1',len(data),len(indices)))
    for row in data:out.write(struct.pack('<8f',*row))
    out.write(struct.pack('<'+'H'*len(indices),*indices))
report={'format':'RLB1','vertices':len(data),'indices':len(indices),'triangles':len(I),'bounds_min':lo,'bounds_max':hi,'orientation_percent':float((orientation>0).mean()*100),'degenerate':int((norms<=1e-8).sum()),'normals_unit':True,'uv_atlas':True,'atlas_px':1024,'normal_px':512,'batch_instances':8,'batch_vertices':len(data)*8,'batch_triangles':len(I)*8,'asset_origin':'Original procedural geometry and textures, authored and saved in Blender 4.3.2'}
(ROOT/'library_shelf_validation.json').write_text(json.dumps(report,indent=2)+'\n');print('WORLD ART VALIDATED:',report,flush=True)
# Real asset studio render, front three-quarter perspective, carefully lit with cool ambient + amber highlights.
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.01));floor=bpy.context.object;floor.name='Studio Slate';fl=bpy.data.materials.new('Studio slate');fl.diffuse_color=(.045,.055,.075,1);floor.data.materials.append(fl)
def point(o,target):o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
def area(name,loc,energy,color,size):
    d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.color=color;d.shape='DISK';d.size=size;o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);o.location=loc;point(o,(0,0,5.1))
area('Amber carving key',(-7,10,14),2600,(1,.71,.39),8);area('Cold archive fill',(6,10,8),1800,(.58,.73,1),8);area('Moonlight rim',(2,-5,13),1800,(.48,.65,1),6)
scene=bpy.context.scene;scene.world.color=(.10,.12,.15);scene.render.engine='CYCLES';scene.cycles.samples=40;scene.cycles.use_denoising=False;scene.render.resolution_x=850;scene.render.resolution_y=1000;scene.render.resolution_percentage=100
camera=bpy.data.objects.new('Studio camera',bpy.data.cameras.new('Studio camera'));bpy.context.collection.objects.link(camera);camera.location=(9.0,28,12);point(camera,(0,0,5.6));camera.data.type='ORTHO';camera.data.ortho_scale=13.8;scene.camera=camera;scene.view_settings.view_transform='AgX';scene.render.filepath=str(ROOT/'LibraryShelfPreview.png')
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'LibraryShelf.blend'),compress=True)
bpy.ops.render.render(write_still=True)
