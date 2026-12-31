"""Original Gothic Cinder Golem and Ash Wisp redesign, Blender 4.3.2.
Derived only from our own existing ring/tube authoring helpers; no external model.
Preserves the original RCW1 pivot and exact float32 source envelopes.
"""
import argparse,sys,math,struct,hashlib,json
from pathlib import Path
from collections import Counter
import bpy,bmesh,numpy as np
from mathutils import Vector
p=argparse.ArgumentParser();p.add_argument('--root',default='.');p.add_argument('--preview',default='')
a=p.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
OUT=Path(a.root).resolve()/'UnrealPrototype/SourceAssets/ExpansionDetail'
OUT.mkdir(parents=True,exist_ok=True)
BASELINE=OUT.parent/'Expansion'
TAU=math.tau
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
def original_bounds(name):
    raw=(BASELINE/(name+'.bytes')).read_bytes()
    magic,n,m=struct.unpack_from('<4sII',raw);assert magic==b'RCW1'
    pos=np.frombuffer(raw,dtype='<f4',count=n*8,offset=12).reshape(n,8)[:,:3]
    lo,hi=pos.min(0),pos.max(0)
    # Author lateral X, forward -Y, up Z; game faces +X after RCW export.
    return ((float(lo[2]),-float(hi[0]),float(lo[1])),(float(hi[2]),-float(lo[0]),float(hi[1])))
BOUNDS={name:original_bounds(name) for name in ('CinderGolem','AshWisp')}
def atlas(region,u,v):return (.015+.97*u,(region+.065+.87*v)/5)
def image(name,pixels,fmt,space):
    h,w=pixels.shape[:2];im=bpy.data.images.new(name,w,h,alpha=pixels.shape[2]==4)
    im.colorspace_settings.name=space
    if pixels.shape[2]==3:pixels=np.concatenate((pixels,np.ones((h,w,1))),axis=2)
    im.pixels.foreach_set(np.clip(pixels,0,1).astype(np.float32).flatten())
    im.filepath_raw=str(OUT/name);im.file_format=fmt
    bpy.context.scene.render.image_settings.quality=93;im.save();im.pack();return im

def material():
    # Five texture lanes: charcoal stone, corroded metal, calcified bone,
    # frayed soot cloth, and restrained incandescent ochre (no emission).
    N=2048;v,u=np.mgrid[0:N,0:N]/float(N);r=np.minimum(4,(v*5).astype(int));q=(v*5)%1
    noise=.5*np.sin(TAU*(7*u+3*q+.10*np.sin(TAU*5*q)))+.26*np.sin(TAU*(19*u-7*q))+.16*np.cos(TAU*(41*u+17*q))+.08*np.sin(TAU*(89*u-43*q))
    crack=np.exp(-np.abs(np.sin(TAU*(3*u+2*q+.16*np.sin(TAU*(2*u-q))+.075*np.sin(TAU*(11*u+7*q)))))*23)
    secondary=np.exp(-np.abs(np.sin(TAU*(7*u-3*q+.14*np.sin(TAU*(4*u+q)))))*34)
    pitting=.5+.5*np.sin(TAU*(79*u+37*q))*np.cos(TAU*(47*u-61*q))
    weave=.5+.5*np.sin(TAU*98*u)*np.cos(TAU*76*q)
    grooves=np.clip(crack*.8+secondary*.36,0,1);patina=np.clip(.5+noise*.65,0,1)
    palette=np.array([[.15,.17,.18],[.29,.19,.095],[.47,.42,.31],[.12,.105,.115],[.59,.16,.026]])
    bright=np.array([[.31,.34,.34],[.52,.38,.20],[.74,.65,.49],[.19,.17,.18],[.88,.37,.075]])
    mix=np.clip(.1+noise*.30+.15*pitting,0,.7)
    color=palette[r]*(1-mix[...,None])+bright[r]*mix[...,None]
    color*=1-grooves[...,None]*np.choose(r,[.72,.44,.28,.20,.63])[...,None]
    color*=1-.15*pitting[...,None]*(r!=4)[...,None]
    color*=(1-.20*weave[...,None]*(r==3)[...,None])
    color=np.clip(color+((r==1)*np.maximum(0,noise)*.075)[...,None]*np.array([.03,.22,.15]),0,1)
    albedo=image('ThrallAlbedo.jpg',color,'JPEG','sRGB')
    relief=(.12*noise-.24*grooves+.085*(pitting-.5)+.055*weave*(r==3))[::2,::2]
    dx=(np.roll(relief,-1,1)-np.roll(relief,1,1))*1.6;dy=np.gradient(relief,axis=0)*1.8
    normal=np.stack((-dx,-dy,np.ones_like(relief)),2);normal/=np.linalg.norm(normal,axis=2)[...,None]
    nm=image('ThrallNormal.png',normal*.5+.5,'PNG','Non-Color')
    metallic=np.clip(np.choose(r,[.03,.68,.015,.0,.10])+.09*noise-.13*grooves,0,1)[::2,::2]
    ao=np.clip(1-.48*grooves-.17*pitting,.36,1)[::2,::2]
    smooth=np.clip(np.choose(r,[.23,.47,.29,.12,.43])+.12*noise-.16*grooves,.06,.65)[::2,::2]
    pm=image('ThrallPacked.png',np.stack((metallic,ao,np.zeros_like(ao),smooth),2),'PNG','Non-Color')
    m=bpy.data.materials.new('Gothic thralls weathered PBR');m.use_nodes=True;nt=m.node_tree;bs=nt.nodes.get('Principled BSDF')
    t=nt.nodes.new('ShaderNodeTexImage');t.image=albedo;nt.links.new(t.outputs['Color'],bs.inputs['Base Color'])
    t=nt.nodes.new('ShaderNodeTexImage');t.image=nm;nn=nt.nodes.new('ShaderNodeNormalMap');nn.inputs['Strength'].default_value=.65;nt.links.new(t.outputs['Color'],nn.inputs['Color']);nt.links.new(nn.outputs['Normal'],bs.inputs['Normal'])
    t=nt.nodes.new('ShaderNodeTexImage');t.image=pm;sp=nt.nodes.new('ShaderNodeSeparateColor');nt.links.new(t.outputs['Color'],sp.inputs['Color']);nt.links.new(sp.outputs['Red'],bs.inputs['Metallic'])
    inv=nt.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;nt.links.new(t.outputs['Alpha'],inv.inputs[1]);nt.links.new(inv.outputs['Value'],bs.inputs['Roughness'])
    return m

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
        steps=max(5,round(steps*.78));sides=max(8,round(sides*.82))
        p,q,r,s=map(Vector,pts);cs=[];rs=[]
        for i in range(steps+1):
            t=i/steps;u=1-t;cs.append(p*u**3+q*(3*u*u*t)+r*(3*u*t*t)+s*t**3);rs.append(r1+(r0-r1)*(1-t)**curve)
        self.tube(cs,rs,sides,reg,oval,flute)
    def ellipsoid(self,center,extent,region,sides=40,stacks=24,ridges=0.):
        sides=max(16,round(sides*.70));stacks=max(8,round(stacks*.70))
        rows=[]
        for j in range(stacks+1):
            t=(j/stacks*.98+.01)*math.pi;row=[]
            for i in range(sides):
                a=TAU*i/sides;f=1+ridges*(.67*math.cos(8*a+math.sin(t*2))+.33*math.sin(13*a))*math.sin(t)**2
                row.append(self.vert((center[0]+extent[0]*math.sin(t)*math.cos(a)*f,center[1]+extent[1]*math.sin(t)*math.sin(a)*f,center[2]+extent[2]*math.cos(t))))
            rows.append(row)
        self.rings(rows,region)
    def torus(self,center,rx,rz,radius,region,sides=64,cross=16,flute=.0):
        sides=max(20,round(sides*.8));cross=max(8,round(cross*.8))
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
    def normalized_mesh(self,name,mat):
        src=np.asarray(self.v);lo,hi=map(np.asarray,BOUNDS[name]);sp=src.max(0)-src.min(0);assert np.all(sp>.01)
        self.v=(lo+(src-src.min(0))/sp*(hi-lo)).tolist()
        mesh=bpy.data.meshes.new(name);mesh.from_pydata(self.v,[],self.f);mesh.update();assert not mesh.validate()
        uv=mesh.uv_layers.new(name='Knight atlas')
        for poly,coords in zip(mesh.polygons,self.uv):
            poly.use_smooth=True
            for i,t in zip(poly.loop_indices,coords):uv.data[i].uv=t
        bm=bmesh.new();bm.from_mesh(mesh)
        assert all(e.is_manifold for e in bm.edges),name+' boundary'
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free();mesh.update()
        ob=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(ob);mesh.materials.append(mat);return ob

def rock(b,center,extent,region=0,sides=12,phase=0):
    # Chipped, asymmetric mineral shell with genuine multiple intersecting strata.
    rows=[]
    for j,(z,r) in enumerate(((-1,.38),(-.78,.76),(-.35,1),(.2,.94),(.71,.74),(1,.35))):
        row=[]
        for i in range(sides):
            th=TAU*i/sides
            rough=1+.14*math.sin(3*th+phase+.3*j)+.065*math.cos(5*th-.47*j)
            x=center[0]+extent[0]*r*math.cos(th)*rough
            y=center[1]+extent[1]*r*math.sin(th)*rough
            zz=center[2]+extent[2]*(z+.06*math.cos(th*4+phase))
            row.append(b.vert((x,y,zz)))
        rows.append(row)
    b.rings(rows,region)

def curl(b,points,r0,r1,steps=10,sides=12,region=1,oval=.82,flute=.03):
    b.bezier(points,r0,r1,steps,sides,region,.75,oval,flute)

def golem():
    b=Builder()
    # Broad hunched torso, tight waist and massive segmented stone shoulders.
    rock(b,(0,.06,1.82),(.78,.53,.75),0,16,.3)
    rock(b,(0,.06,1.01),(.40,.39,.42),0,12,1.1)
    # Visible cracked furnace stone surrounded by a ribbed forged cage.
    b.ellipsoid((0,-.52,1.70),(.34,.17,.43),4,28,16,.08)
    for s in (-1,1):
        for j in range(3):
            z=1.30+.24*j
            curl(b,[(s*.055,-.70,z),(s*.24,-.71,z+.10),(s*.54,-.54,z+.16),(s*.68,-.26,z+.14)],.088,.044,12,12,1,.65)
        curl(b,[(s*.08,-.64,2.13),(s*.21,-.68,2.26),(s*.57,-.52,2.35),(s*.78,-.19,2.27)],.11,.048,12,12,0,.69)
        # Asymmetric weathered shoulder ridges built as overlapping stone shards.
        rock(b,(s*.90,.08,2.13),(.57,.48,.44),0,14,.7+s*.4)
        for j in range(2):
            rock(b,(s*(1.06+j*.12),-.02,2.15-.23*j),(.44-.07*j,.43,.29),0,10,1.5+j+s)
        curl(b,[(s*.85,.04,2.38),(s*1.04,.02,2.68),(s*1.26,.15,2.89),(s*1.38,.29,2.72)],.15,.018,12,12,2,.75)
        rock(b,(s*1.23,.09,1.47),(.30,.36,.57),0,12,2+s)
        # Knuckle armor and articulated mineral claws, not spherical fists.
        rock(b,(s*1.34,-.04,.88),(.32,.33,.32),0,12,.5+s)
        for j in range(3):
            shift=(j-1)*.15
            curl(b,[(s*(1.31+shift),-.18,1.0),(s*(1.39+shift),-.36,.83),(s*(1.35+shift),-.48,.67),(s*(1.24+shift),-.43,.62)],.105,.037,10,10,2,.8)
        curl(b,[(s*1.12,-.20,1.76),(s*1.34,-.38,1.59),(s*1.49,-.23,1.36),(s*1.34,.04,1.20)],.074,.039,12,10,1,.7)
        # Bent solid legs and broad three-toed monolithic feet.
        rock(b,(s*.37,.07,.63),(.34,.35,.47),0,12,2.5+s)
        rock(b,(s*.39,.04,.22),(.29,.32,.28),0,12,.6+s)
        for j in range(3):
            rock(b,(s*.39+(j-1)*.16,-.25,.10),(.10,.31,.105),0,9,j+s)
    # Recessed mask: no round eyes welded onto spherical head.
    rock(b,(0,.07,2.67),(.31,.30,.40),0,13,.4)
    b.ellipsoid((0,-.22,2.65),(.25,.135,.26),3,24,16,.025)
    for s in (-1,1):
        b.ellipsoid((s*.105,-.342,2.70),(.085,.035,.038),4,20,10,.03)
        curl(b,[(s*.025,-.36,2.74),(s*.11,-.40,2.82),(s*.24,-.31,2.87),(s*.29,-.16,2.78)],.065,.024,10,10,1,.75)
        curl(b,[(s*.22,-.13,2.90),(s*.40,-.08,3.10),(s*.49,.04,3.34),(s*.37,.16,3.44)],.14,.012,13,12,0,.76)
        curl(b,[(s*.13,-.31,2.56),(s*.22,-.32,2.51),(s*.18,-.21,2.43),(s*.07,-.19,2.45)],.043,.010,9,10,2,.7)
    # Upright vertebral ridges on the back silhouette.
    for j in range(4):
        z=1.28+.32*j
        curl(b,[(0,.38,z),(.015,.51,z+.09),(.03,.65,z+.13),(.014,.63,z+.28)],.13,.019,10,10,0,.75)
    return b

def wisp():
    b=Builder()
    # Long floating spine, shoulder arches, shroud ribbons. Distinct from heavy golem.
    b.ellipsoid((0,.055,1.50),(.27,.24,.70),3,28,20,.14)
    b.ellipsoid((0,.08,2.04),(.37,.28,.36),3,28,16,.07)
    for s in (-1,1):
        # Exposed rib cage emerges through an ash cloak, organic curved ribs.
        for j in range(5):
            z=1.20+.17*j;rr=.29+.04*math.sin(j*.7)
            curl(b,[(s*.032,-.28,z-.05),(s*rr,-.39,z+.06),(s*(rr+.08),-.20,z+.12),(s*.24,.06,z+.07)],.052,.020,12,10,2,.85)
        curl(b,[(s*.11,.03,2.12),(s*.43,.02,2.05),(s*.67,.13,1.90),(s*.65,.22,1.67)],.155,.07,12,12,3,.42,.10)
        # Thin bowed bones, claw fingers, asymmetry at tip.
        curl(b,[(s*.49,.06,1.91),(s*.75,-.10,1.65),(s*.89,-.14,1.24),(s*.76,-.28,1.18)],.095,.046,14,12,2,.72)
        b.ellipsoid((s*.77,-.27,1.12),(.115,.087,.16),2,18,12,.04)
        for j in range(3):
            shift=(j-1)*.075
            curl(b,[(s*.77+shift,-.28,1.12),(s*.88+shift,-.38,.96),(s*.93+shift,-.43,.78),(s*.84+shift,-.39,.72)],.039,.009,10,9,2,.82)
        # Ragged shroud ribbons, thin cross section and asymmetric trailing tips.
        for j in range(4):
            q=j/3
            curl(b,[(s*(.22+.13*q),.06+.16*q,1.34+.18*q),(s*(.44+.18*q),.23+.11*q,.81),(s*(.64+.16*q),.35-.13*q,.15), (s*(.25+.63*q),.40-.11*q,-.48+.18*math.sin(j*1.7+s))],.15-.021*j,.008,18,12,3,.28,.09)
        curl(b,[(s*.21,.19,2.14),(s*.45,.26,2.40),(s*.56,.23,2.66),(s*.43,.10,2.77)],.105,.013,12,10,3,.5,.08)
        curl(b,[(s*.18,-.10,2.36),(s*.31,-.02,2.51),(s*.44,.06,2.72),(s*.31,.18,2.82)],.070,.008,12,10,2,.68)
    # Real skeletal face with dark socket volumes and curved hood rim.
    b.ellipsoid((0,-.05,2.35),(.265,.215,.30),2,30,18,.06)
    b.ellipsoid((0,-.175,2.13),(.17,.115,.15),2,24,16,.06)
    for s in (-1,1):
        b.ellipsoid((s*.105,-.226,2.39),(.083,.040,.075),3,24,12,.02)
        b.ellipsoid((s*.105,-.262,2.40),(.024,.012,.020),4,18,10,.02)
        curl(b,[(s*.018,-.255,2.49),(s*.10,-.27,2.52),(s*.20,-.23,2.49),(s*.245,-.12,2.40)],.043,.018,10,10,2,.64)
        curl(b,[(s*.16,-.17,2.28),(s*.22,-.23,2.22),(s*.17,-.27,2.14),(s*.09,-.24,2.11)],.037,.014,9,10,2,.72)
        curl(b,[(s*.14,.06,2.71),(s*.35,-.06,2.64),(s*.41,-.26,2.43),(s*.29,-.34,2.17)],.115,.048,13,12,3,.75,.10)
    # Nasal recess and irregular little teeth read as calcified skull, not a toy face.
    b.ellipsoid((0,-.250,2.278),(.039,.024,.062),3,18,12,.07)
    b.ellipsoid((0,-.269,2.165),(.12,.026,.057),3,22,12)
    for i in range(5):
        x=(i-2)*.038;b.ellipsoid((x,-.286,2.171+.004*math.sin(2*i)),(.013,.016,.018+.006*(i%2)),2,12,8)
    # Flowing wisps along back, avoid a ring or toy orbit.
    for i in range(3):
        q=(i-1)*.18
        curl(b,[(q,.19,1.22),(q*1.8,.40,.77),(q*2.7,.29,.02),(q*1.5,.51,-.60+.12*abs(i-1))],.115,.007,18,11,3,.34,.12)
    return b

def export(obj,name,components):
    m=obj.data;m.calc_loop_triangles();uv=m.uv_layers.active.data;data=[];indices=[];lookup={}
    def coord(v):return (-v.y,v.z,v.x)
    # RCW1 Blender -> source Y-up/positive forward. Axis transform reflects,
    # so winding is reversed. Runtime exporter then handles glTF reflection.
    for tri in m.loop_triangles:
        for i in (tri.loops[0],tri.loops[2],tri.loops[1]):
            l=m.loops[i];p=coord(m.vertices[l.vertex_index].co);n=coord(m.corner_normals[i].vector);u=uv[i].uv
            record=struct.pack('<8f',*p,*n,*u)
            if record not in lookup:lookup[record]=len(data);data.append(record)
            indices.append(lookup[record])
    assert len(data)<19000 and len(indices)//3<16000,(name,len(data),len(indices)//3)
    v=np.array([struct.unpack('<8f',q) for q in data]);t=np.array(indices).reshape(-1,3)
    p=v[t,:3];cross=np.cross(p[:,1]-p[:,0],p[:,2]-p[:,0])
    assert (np.linalg.norm(cross,axis=1)>1e-10).all(),name+' degenerate'
    duv=v[t,6:];area=(duv[:,1,0]-duv[:,0,0])*(duv[:,2,1]-duv[:,0,1])-(duv[:,1,1]-duv[:,0,1])*(duv[:,2,0]-duv[:,0,0])
    assert (np.abs(area)>1e-10).all(),name+' degenerate UV'
    assert np.all((v[:,6:]>=0)&(v[:,6:]<=1))
    assert np.allclose(np.linalg.norm(v[:,3:6],axis=1),1,atol=.0001)
    edges=Counter()
    for tri in p:
        q=[tuple(x) for x in tri]
        for x,y in zip(q,q[1:]+q[:1]):edges[tuple(sorted((x,y)))]+=1
    assert all(n==2 for n in edges.values()),name+' welded edge manifold'
    file=OUT/(name+'.bytes');file.write_bytes(struct.pack('<4sII',b'RCW1',len(data),len(indices))+b''.join(data)+struct.pack('<'+'H'*len(indices),*indices))
    old=(BASELINE/(name+'.bytes')).read_bytes();oldn=struct.unpack_from('<I',old,4)[0]
    oldp=np.frombuffer(old,dtype='<f4',count=oldn*8,offset=12).reshape(-1,8)[:,:3]
    assert np.array_equal(v[:,:3].min(0),oldp.min(0)) and np.array_equal(v[:,:3].max(0),oldp.max(0)),name+' exact envelope'
    result=dict(name='SM_'+name,file=file.name,vertices=len(data),sourceTriangles=len(indices)//3,degenerateRemoved=0,triangles=len(indices)//3,closed_edges=len(edges),components=components,sourceBounds=[[float(v[:,i].min()),float(v[:,i].max())] for i in range(3)],sha256=hashlib.sha256(file.read_bytes()).hexdigest())
    print(name,result,flush=True);return result
report=[];objects=[];mat=material()
for name,fn in [('CinderGolem',golem),('AshWisp',wisp)]:
    b=fn();ob=b.normalized_mesh(name,mat);report.append(export(ob,name,b.components));objects.append(ob)
for i,o in enumerate(objects):o.location=((i-.5)*4.5,0,0)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'GothicThralls.blend'),compress=True)
(OUT/'report.json').write_text(json.dumps(report,indent=2)+'\n')
if a.preview:
    def light(name,loc,at,energy,color,size):
        d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.color=color;d.shape='DISK';d.size=size;o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);o.location=loc;o.rotation_euler=(Vector(at)-o.location).to_track_quat('-Z','Y').to_euler()
    light('Warm rim',(-5,3,7),(0,0,1.5),3000,(1,.46,.23),6)
    light('Cold rim',(5,2,6),(0,0,1.4),3600,(.58,.73,1),6)
    light('Soft front',(-1,-8,5),(0,0,1.5),3000,(.88,.94,1),7)
    camera_data=bpy.data.cameras.new('Studio');camera=bpy.data.objects.new('Studio',camera_data);bpy.context.collection.objects.link(camera);camera.location=(1.5,-13,4.0);camera.rotation_euler=(Vector((0,0,1.38))-camera.location).to_track_quat('-Z','Y').to_euler();camera_data.type='ORTHO';camera_data.ortho_scale=9.0
    scene=bpy.context.scene;scene.camera=camera;scene.render.engine='CYCLES';scene.cycles.samples=36;scene.cycles.use_denoising=False;scene.render.resolution_x=1440;scene.render.resolution_y=780;scene.render.resolution_percentage=100
    scene.world.use_nodes=True;scene.world.node_tree.nodes.get('Background').inputs['Color'].default_value=(.025,.032,.045,1);scene.world.node_tree.nodes.get('Background').inputs['Strength'].default_value=.22
    scene.view_settings.view_transform='AgX';scene.render.image_settings.file_format='PNG';scene.render.filepath=a.preview;bpy.ops.render.render(write_still=True)
print('BLENDER GOTHIC THRALLS PASS')
