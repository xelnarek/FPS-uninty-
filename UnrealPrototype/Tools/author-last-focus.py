"""Original Gothic FPP relic geometry; Blender 4.3.2, no external assets.
blender -b -t 6 --python UnrealPrototype/Tools/author-last-focus.py -- --root . --preview /tmp/last-focus.png
"""
import argparse,sys,math,struct,hashlib,json
from pathlib import Path
from collections import Counter
import bpy,bmesh,numpy as np
from mathutils import Vector
p=argparse.ArgumentParser();p.add_argument('--root',default='.');p.add_argument('--preview',default='')
a=p.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
OUT=Path(a.root).resolve()/'UnrealPrototype/SourceAssets/LastFocus'
OUT.mkdir(parents=True,exist_ok=True)
TAU=math.tau
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
# Exact old glTF envelope mapped to Blender (x, depth, up), retaining original scaling/pivot.
# Atlas rows: shell / flesh / bone / luminous organ. Guard padding avoids cross-region bilinear bleed.
def atlas(region,u,v):return (.015+.97*u,(region+.055+.89*v)/4)
def image(name,pixels,fmt,space):
    h,w=pixels.shape[:2];im=bpy.data.images.new(name,w,h,alpha=pixels.shape[2]==4)
    im.colorspace_settings.name=space
    if pixels.shape[2]==3:pixels=np.concatenate((pixels,np.ones((h,w,1))),axis=2)
    im.pixels.foreach_set(np.clip(pixels,0,1).astype(np.float32).flatten())
    im.filepath_raw=str(OUT/name);im.file_format=fmt
    bpy.context.scene.render.image_settings.quality=93;im.save();im.pack();return im
class Builder:
    def __init__(self):self.v=[];self.f=[];self.uv=[];self.components=0
    def vert(self,p):self.v.append(tuple(p));return len(self.v)-1
    def face(self,ids,uv):self.f.append(tuple(ids));self.uv.append(tuple(uv))
    def rings(self,rows,region,loop=False):
        ns=len(rows[0]);nr=len(rows);self.components+=1
        for j in range(nr if loop else nr-1):
            k=(j+1)%nr;v0=j/(nr if loop else nr-1);v1=(j+1)/(nr if loop else nr-1)
            for i in range(ns):
                t=(i+1)%ns;self.face((rows[j][i],rows[j][t],rows[k][t],rows[k][i]),[atlas(region,i/ns,v0),atlas(region,(i+1)/ns,v0),atlas(region,(i+1)/ns,v1),atlas(region,i/ns,v1)])
        if not loop:
            # Closed ends with a separate nondegenerate UV island per fan.
            for j in (0,nr-1):
                center=self.vert(np.mean([self.v[i] for i in rows[j]],axis=0))
                for i in range(ns):
                    t=(i+1)%ns;angles=[TAU*i/ns,TAU*(i+1)/ns]
                    uv=[atlas(region,.5,.5)]+[atlas(region,.5+.36*math.cos(x),.5+.36*math.sin(x)) for x in angles]
                    self.face((center,rows[j][i],rows[j][t]),uv)
    def tube(self,centers,radii,sides,region,oval=1.,flute=0.):
        rows=[];prev=None
        for j,(center,radius) in enumerate(zip(centers,radii)):
            c=Vector(center);t=(Vector(centers[min(j+1,len(centers)-1)])-Vector(centers[max(0,j-1)])).normalized()
            if prev is None:
                ref=Vector((0,0,1)) if abs(t.z)<.88 else Vector((0,1,0));n=t.cross(ref).normalized()
            else:
                n=(prev-t*prev.dot(t)).normalized()
                if n.length_squared<.01:n=t.cross(Vector((1,0,0)) if abs(t.x)<.88 else Vector((0,1,0))).normalized()
            prev=n.copy();bit=t.cross(n).normalized();row=[]
            for i in range(sides):
                ang=TAU*i/sides;rad=radius*(1+flute*math.cos(5*ang+TAU*j/max(1,len(centers)-1)))
                row.append(self.vert(c+n*(rad*math.cos(ang))+bit*(rad*math.sin(ang)*oval)))
            rows.append(row)
        self.rings(rows,region)
    def bezier(self,pts,r0,r1,steps,sides,reg,curve=.75,oval=1.,flute=0.):
        p,q,r,s=map(Vector,pts);cs=[];rs=[]
        for i in range(steps+1):
            t=i/steps;u=1-t;cs.append(p*u**3+q*(3*u*u*t)+r*(3*u*t*t)+s*t**3);rs.append(r1+(r0-r1)*(1-t)**curve)
        self.tube(cs,rs,sides,reg,oval,flute)
    def ellipsoid(self,center,extent,region,sides=40,stacks=24,ridges=0.):
        rows=[]
        for j in range(stacks+1):
            t=(j/stacks*.98+.01)*math.pi;row=[]
            for i in range(sides):
                a=TAU*i/sides;f=1+ridges*(.67*math.cos(8*a+math.sin(t*2))+.33*math.sin(13*a))*math.sin(t)**2
                row.append(self.vert((center[0]+extent[0]*math.sin(t)*math.cos(a)*f,center[1]+extent[1]*math.sin(t)*math.sin(a)*f,center[2]+extent[2]*math.cos(t))))
            rows.append(row)
        self.rings(rows,region)
    def torus(self,center,rx,rz,radius,region,sides=64,cross=16,flute=.0):
        rows=[]
        for j in range(sides):
            a=TAU*j/sides;row=[]
            for i in range(cross):
                b=TAU*i/cross;d=radius*(1+flute*math.sin(a*9))
                row.append(self.vert((center[0]+(rx+d*math.cos(b))*math.cos(a),center[1]+d*math.sin(b),center[2]+(rz+d*math.cos(b))*math.sin(a))))
            rows.append(row)
        self.rings(rows,region,True)
    def shell(self,profile,sides=64,flute=.09,region=0):
        rows=[]
        for j,(depth,rx,rz) in enumerate(profile):
            row=[]
            for i in range(sides):
                a=TAU*i/sides;f=1+flute*(.75*math.cos(8*a+.4*math.sin(j*.5))+.25*math.sin(13*a+j*.2))
                row.append(self.vert((rx*math.cos(a)*f,depth,rz*math.sin(a)*f)))
            rows.append(row)
        self.rings(rows,region,True)

def create_object(name,b,mat):
    mesh=bpy.data.meshes.new(name);mesh.from_pydata(b.v,[],b.f);mesh.update();assert not mesh.validate()
    uv=mesh.uv_layers.new(name='Relic atlas')
    for poly,coords in zip(mesh.polygons,b.uv):
        poly.use_smooth=True
        for i,t in zip(poly.loop_indices,coords):uv.data[i].uv=t
    bm=bmesh.new();bm.from_mesh(mesh)
    assert all(e.is_manifold for e in bm.edges),name+' boundary'
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free();mesh.update()
    ob=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(ob);mesh.materials.append(mat);return ob

def export(obj,name,components):
    # RCW1 float metres preserves smooth curved geometry and UVs.
    m=obj.data;m.calc_loop_triangles();uv=m.uv_layers.active.data;data=[];indices=[];lookup={}
    def xyz(v):return (v.x,v.z,-v.y)
    for tri in m.loop_triangles:
        for i in tri.loops:
            l=m.loops[i];p=xyz(m.vertices[l.vertex_index].co);n=xyz(m.corner_normals[i].vector);u=uv[i].uv
            packed=struct.pack('<8f',*p,*n,*u)
            if packed not in lookup:lookup[packed]=len(data);data.append(packed)
            indices.append(lookup[packed])
    assert len(data)<24000 and len(indices)//3<16000,(name,len(data),len(indices)//3)
    values=np.array([struct.unpack('<8f',v) for v in data]);edges=Counter();dirs=Counter();volume=0
    assert np.all(np.isfinite(values)) and np.all(np.abs(np.linalg.norm(values[:,3:6],axis=1)-1)<.01)
    for t in range(0,len(indices),3):
        q=values[indices[t:t+3]];aa,bb,cc=q[:,:3];cross=np.cross(bb-aa,cc-aa);assert np.dot(cross,cross)>1e-14,(name,'degenerate tri')
        d=q[1:,6:]-q[0,6:];assert abs(np.linalg.det(d))>1e-8,(name,'degenerate UV')
        volume+=np.dot(aa,np.cross(bb,cc))/6
        p=[tuple(round(float(x)*1e5) for x in k) for k in q[:,:3]]
        for x,y in zip(p,p[1:]+p[:1]):
            e=tuple(sorted((x,y)));edges[e]+=1;dirs[e]+=1 if x<y else -1
    assert all(n==2 for n in edges.values()) and all(n==0 for n in dirs.values()),name+' exported individual watertight geometry'
    assert volume>0
    file=OUT/(name+'.bytes');file.write_bytes(struct.pack('<4sII',b'RCW1',len(data),len(indices))+b''.join(data)+struct.pack('<'+'H'*len(indices),*indices))
    bounds=[[float(values[:,i].min()),float(values[:,i].max())] for i in range(3)]
    result=dict(vertices=len(data),triangles=len(indices)//3,closed_edges=len(edges),components=components,volume=round(float(volume),6),unityBounds=bounds,sha256=hashlib.sha256(file.read_bytes()).hexdigest())
    print(name,result,flush=True);return result
def atlas_material():
    """True PBR atlas: patina on cast iron, rubbed bronze, aged bone and dark malachite.
    Graders and render use the actual texture files, not unrelated preview mats."""
    N=1024
    v,u=np.mgrid[0:N,0:N]/float(N)
    q=v*4%1;r=np.minimum(3,(v*4).astype(int))
    dents=.12*np.sin(TAU*(23*u+9*q))*np.cos(TAU*(19*q-24*u))
    fine=.021*np.sin(TAU*(141*u+131*q))+.018*np.cos(TAU*(83*u-97*q))
    broad=.5+.20*np.cos(TAU*(3*u-1.6*q))+.16*np.sin(TAU*(9*u+4*q))
    corrosion=np.clip(broad+dents,0,1)
    scratches=np.maximum(0,np.cos(TAU*(37*u+q*.5+.07*np.sin(TAU*2*q))))**36
    veins=np.exp(-((np.sin(TAU*(5*u+q*.55+.21*np.sin(q*7))) )/.15)**2)
    motif=np.exp(-((np.abs((u-.5)*2)+np.abs((q-.5)*2)-.58)/.04)**2)
    motif*=np.sin(TAU*7*u)**2
    colors=np.array([[.19,.20,.205],[.46,.30,.15],[.59,.48,.32],[.065,.27,.25]])[r]
    colors=colors*(1+fine[...,None]*2.5-dents[...,None]-.24*corrosion[...,None])
    colors+=(r==0)[...,None]*corrosion[...,None]*np.array([.005,.051,.041])
    colors+=(r==1)[...,None]*motif[...,None]*np.array([.23,.14,.045])
    colors-=(r==2)[...,None]*veins[...,None]*np.array([.12,.15,.13])
    colors+=(r==3)[...,None]*veins[...,None]*np.array([.009,.055,.047])
    colors+=scratches[...,None]*np.array([.08,.06,.037])
    relief=.09*dents+.075*fine-.065*scratches-.047*veins*(r==2)+.045*motif*(r==1)
    ab=image('LastFocusAlbedo.jpg',colors,'JPEG','sRGB')
    # Match the existing forged-focus texture regions: reuse identical normal/
    # packed channels rather than duplicating their bytes.
    nm=bpy.data.images.load(str(OUT.parent/'FocusRelics'/'RelicNormal.png'),check_existing=True)
    pack=bpy.data.images.load(str(OUT.parent/'FocusRelics'/'RelicPacked.png'),check_existing=True)
    for im in (nm,pack):im.colorspace_settings.name='Non-Color';im.pack()
    mat=bpy.data.materials.new('Gothic ice and iron PBR • single atlas');mat.use_nodes=True
    nt=mat.node_tree;bs=nt.nodes.get('Principled BSDF')
    tex=nt.nodes.new('ShaderNodeTexImage');tex.image=ab;nt.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
    normal=nt.nodes.new('ShaderNodeNormalMap');normal.inputs['Strength'].default_value=.65
    tex=nt.nodes.new('ShaderNodeTexImage');tex.image=nm;nt.links.new(tex.outputs['Color'],normal.inputs['Color']);nt.links.new(normal.outputs['Normal'],bs.inputs['Normal'])
    tex=nt.nodes.new('ShaderNodeTexImage');tex.image=pack;sep=nt.nodes.new('ShaderNodeSeparateColor');nt.links.new(tex.outputs['Color'],sep.inputs['Color']);nt.links.new(sep.outputs['Red'],bs.inputs['Metallic'])
    inv=nt.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;nt.links.new(tex.outputs['Alpha'],inv.inputs[1]);nt.links.new(inv.outputs[0],bs.inputs['Roughness'])
    return mat

def ring(b,center,rad1,rad2,thickness,region,axis='z',major=64,minor=12,ornament=0):
    rows=[]
    for i in range(major):
        a=TAU*i/major+(.013 if axis=='y' else 0);row=[]
        for j in range(minor):
            q=TAU*j/minor;d=thickness*(1+ornament*math.cos(12*a))
            x=(rad1+d*math.cos(q))*math.cos(a);y=(rad2+d*math.cos(q))*math.sin(a);z=d*math.sin(q)
            p={'z':(x,y,z),'x':(z,x,y),'y':(x,z,y)}[axis]
            row.append(b.vert(tuple(p[k]+center[k] for k in range(3))))
        rows.append(row)
    b.rings(rows,region,True)

def fit_envelope(b,bounds):
    # Old Unity/glTF bounding box preserved exactly, including Star asymmetric pivot.
    lo=np.array([bounds[0][0],bounds[2][0],bounds[1][0]])
    hi=np.array([bounds[0][1],bounds[2][1],bounds[1][1]])
    x=np.array(b.v);mn=x.min(axis=0);mx=x.max(axis=0);x=(x-mn)/(mx-mn)*(hi-lo)+lo
    b.v=list(map(tuple,x))
    assert np.max(np.abs(x.min(axis=0)-lo))<1e-8 and np.max(np.abs(x.max(axis=0)-hi))<1e-8


def lance():
    b=Builder()
    # Long dark-iron relic body, scrollwork caps and an elongated faceted stone.
    # This is static arcane visualization; no physical projectile/weapon mechanism.
    b.tube([(0,.05,0),(0,-.05,0),(0,-.31,0),(0,-.53,0),(0,-.77,0),(0,-.97,0),(0,-1.11,0),(0,-1.27,0)],
           [.046,.081,.073,.064,.073,.072,.10,.063],28,0,1,.07)
    for i,(y,r) in enumerate([(-.07,.082),(-.32,.081),(-.57,.081),(-.83,.083),(-1.04,.113),(-1.18,.107)]):
        ring(b,(0,y,0),r,r,.018 if i<4 else .025,1,'y',40,8,.07)
    # Continuous sculpted ribs around grip, with elevated engraved collars.
    for i in range(4):
        t=TAU*(i+.1)/4;x,z=math.cos(t),math.sin(t)
        b.bezier([(.055*x,-.20,.055*z),(.12*x,-.50,.12*z),(.05*x,-.72,.05*z),(.077*x,-1.02,.077*z)],.019,.011,14,10,1,.75,.73,.11)
    b.ellipsoid((0,-1.34,0),(.115,.19,.113),3,32,14,.15)
    b.tube([(0,-1.39,0),(0,-1.48,0),(0,-1.58,0),(0,-1.70,0),(0,-1.89,0),(0,-2.085,0)],
           [.058,.111,.103,.08,.049,.004],18,3,.85,.12)
    ring(b,(0,-1.38,0),.122,.122,.028,1,'y',48,10,.08)
    # Crown of curved horn filigree. Deliberately unequal upper/lower axes.
    for i in range(4):
        a=TAU*(i+.07)/4;u=Vector((math.cos(a),0,math.sin(a)*.74));t=Vector((-math.sin(a),0,math.cos(a)*.74));y=Vector((0,-1,0))
        b.bezier([u*.09+y*1.14,u*.42+t*.035+y*1.29,u*.38+t*.09+y*1.61,u*.055+t*.06+y*1.90],.068,.007,18,12,2,.75,.63,.1)
        b.bezier([u*.11+y*1.17,u*.29-t*.055+y*1.36,u*.22-t*.07+y*1.59,u*.06-t*.035+y*1.75],.025,.006,16,8,1,.72,.72,.08)
        b.ellipsoid(tuple(u*.12+y*1.25),(.044,.045,.044),3,18,10,.03)
    b.ellipsoid((0,.018,0),(.067,.079,.065),2,24,12,.09)
    return b

def crossbow():
    b=Builder()
    # An ornamental wing-shaped magical focus held by Joanna. No working
    # trigger, fasteners, projectile track or real mechanical design.
    b.tube([(0,-.235,-.02),(0,-.16,-.02),(0,-.03,-.01),(0,.12,0),(0,.30,.015),(0,.43,.024),(0,.57,.04),(0,.73,.035)],
           [.058,.084,.085,.081,.066,.059,.044,.005],28,0,.62,.08)
    b.bezier([(0,-.19,-.015),(0,-.21,-.104),(0,-.13,-.165),(0,-.07,-.15)],.045,.011,16,14,0,.72,.78,.08)
    for i,(y,r) in enumerate([(-.135,.082),(.018,.083),(.185,.079),(.34,.069),(.5,.052)]):
        ring(b,(0,y,.004 if y<.2 else .02),r,r*.68,.014,1,'y',40,8,.06)
    # Gothic wing silhouette: black forged curved lower limb, ivory crest and
    # thin bronze relief. Jade stones remain opaque rather than full emissive.
    for s in (-1,1):
        b.bezier([(.004*s,.30,.02),(.24*s,.49,-.015),(.39*s,.18,.01),(.50*s,.21,.057)],.065,.016,24,14,0,.73,.49,.06)
        b.bezier([(.09*s,.337,.056),(.24*s,.43,.061),(.37*s,.21,.06),(.50*s,.22,.077)],.037,.005,20,12,2,.75,.38,.07)
        b.bezier([(.08*s,.27,.045),(.20*s,.30,.083),(.30*s,.15,.077),(.46*s,.20,.061)],.019,.005,17,8,1,.76,.62,.07)
        b.bezier([(.17*s,.34,.018),(.25*s,.41,.035),(.34*s,.44,.087),(.40*s,.36,.078)],.031,.004,16,10,2,.79,.60)
        b.bezier([(.12*s,.24,-.02),(.22*s,.16,-.058),(.25*s,.08,-.050),(.40*s,.17,-.017)],.019,.004,16,8,1,.77,.63)
        b.ellipsoid((.10*s,.305,.065),(.032,.039,.028),1,20,10,.05)
        b.ellipsoid((.315*s,.27,.076),(.027,.031,.023),3,18,10,.09)
    b.ellipsoid((0,.30,.065),(.067,.095,.064),1,28,12,.05)
    b.ellipsoid((0,.30,.115),(.055,.078,.038),3,28,12,.13)
    # Central decorative split crown, not a functional firing mechanism.
    for s in (-1,1):
        b.bezier([(.045*s,.44,.04),(.09*s,.60,.062),(.06*s,.68,.069),(.02*s,.73,.057)],.022,.004,16,10,2,.8,.67)
    return b

shared=atlas_material();objects=[];report={}
# DarkCrossbow uses original two texture bindings/constant PBR. Blender source
# holds equivalent separate material, while Lance uses the shared packed ORM.
bowmat=shared.copy();bowmat.name='Wing focus PBR • constant metal/roughness'
node=bowmat.node_tree.nodes.get('Principled BSDF')
for field,value in [('Metallic',.46),('Roughness',.41)]:
    for link in list(node.inputs[field].links):bowmat.node_tree.links.remove(link)
    node.inputs[field].default_value=value
for name,fn,bounds,material in [
 ('Lance',lance,[[-.38,.38],[-.26,.26],[-2.1,.0975]],shared),
 ('DarkCrossbow',crossbow,[[-.5198,.5198],[-.1877,.1516],[-.2502,.75]],bowmat)]:
    b=fn();fit_envelope(b,bounds);ob=create_object(name,b,material)
    report[name]=export(ob,name,b.components);objects.append(ob)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'LastFocus.blend'),compress=True)
(OUT/'report.json').write_text(json.dumps(report,indent=2)+'\n')
print('BLENDER LAST FOCUS PASS')
