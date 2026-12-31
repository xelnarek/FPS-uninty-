"""Original modular centipede and nightmare colossus, Blender 4.3.2.
Derived from our own Builder helpers. No external models or texture assets.
Coordinates: author X=lateral, -Y=forward, Z=up. RCW1 source +Z forward; exporter reflects to glTF -Z forward.
"""
import argparse,sys,math,struct,hashlib,json
from pathlib import Path
from collections import Counter
import bpy,bmesh,numpy as np
from mathutils import Vector
p=argparse.ArgumentParser();p.add_argument('--root',default='.');a=p.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
OUT=Path(a.root).resolve()/'UnrealPrototype/SourceAssets/SegmentedNightmares'
OUT.mkdir(parents=True,exist_ok=True)
TAU=math.tau
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
BOUNDS={'CentipedeHead':((-.40,-.40,-.32),(.40,.40,.32)),'CentipedeSegment':((-.35,-.38,-.26),(.35,.38,.26)),'NightmareColossus':((-.94,-.94,0),(.94,.94,4))}
RADII={'CentipedeHead':.52,'CentipedeSegment':.46,'NightmareColossus':1.}
BUDGET={'CentipedeHead':12000,'CentipedeSegment':5000,'NightmareColossus':24000}
def atlas(region,u,v):return (.015+.97*u,(region+.065+.87*v)/5)
def image(name,pixels,fmt,space):
    h,w=pixels.shape[:2];im=bpy.data.images.new(name,w,h,alpha=pixels.shape[2]==4)
    im.colorspace_settings.name=space
    if pixels.shape[2]==3:pixels=np.concatenate((pixels,np.ones((h,w,1))),axis=2)
    im.pixels.foreach_set(np.clip(pixels,0,1).astype(np.float32).flatten())
    im.filepath_raw=str(OUT/name);im.file_format=fmt
    bpy.context.scene.render.image_settings.quality=93;im.save();im.pack();return im
def material():
    # 5 texture lanes: scorched chitin, exposed tendons, bone, dry iron, old scar.
    # Shared 2K base and 1K tangent normal/packed maps: no emissive channels.
    N=2048;v,u=np.mgrid[0:N,0:N]/float(N);r=np.minimum(4,(v*5).astype(int));q=(v*5)%1
    noise=.42*np.sin(TAU*(7*u+3*q+.10*np.sin(TAU*5*q)))+.26*np.sin(TAU*(19*u-7*q))+.16*np.cos(TAU*(41*u+17*q))+.08*np.sin(TAU*(89*u-43*q))
    crack=np.exp(-np.abs(np.sin(TAU*(3*u+2*q+.16*np.sin(TAU*(2*u-q))+.075*np.sin(TAU*(11*u+7*q)))))*23)
    secondary=np.exp(-np.abs(np.sin(TAU*(7*u-3*q+.14*np.sin(TAU*(4*u+q)))))*34)
    pitting=.5+.5*np.sin(TAU*(79*u+37*q))*np.cos(TAU*(47*u-61*q))
    striae=np.exp(-np.abs(np.sin(TAU*(17*u+q+.25*np.sin(TAU*3*q))))*8)
    grooves=np.clip(crack*.8+secondary*.36,0,1)
    palette=np.array([[.12,.105,.09],[.19,.043,.045],[.39,.34,.26],[.17,.155,.145],[.095,.026,.031]])
    light=np.array([[.30,.24,.17],[.36,.096,.081],[.66,.59,.45],[.35,.31,.25],[.24,.063,.050]])
    mix=np.clip(.15+noise*.32+.15*pitting,0,.7)
    color=palette[r]*(1-mix[...,None])+light[r]*mix[...,None]
    color*=1-grooves[...,None]*np.choose(r,[.64,.73,.32,.55,.72])[...,None]
    color*=1-.14*pitting[...,None];color*=1-striae[...,None]*np.choose(r,[.10,.36,.15,.13,.25])[...,None]
    albedo=image('NightmareAlbedo.jpg',color,'JPEG','sRGB')
    relief=(.12*noise-.24*grooves+.085*(pitting-.5)-.10*striae*(r==1))[::2,::2]
    dx=(np.roll(relief,-1,1)-np.roll(relief,1,1))*1.6;dy=np.gradient(relief,axis=0)*1.8
    normal=np.stack((-dx,-dy,np.ones_like(relief)),2);normal/=np.linalg.norm(normal,axis=2)[...,None]
    nm=image('NightmareNormal.png',normal*.5+.5,'PNG','Non-Color')
    metallic=np.clip(np.choose(r,[.035,.011,.015,.52,.008])+.055*noise-.10*grooves,0,1)[::2,::2]
    ao=np.clip(1-.48*grooves-.17*pitting,.36,1)[::2,::2]
    smooth=np.clip(np.choose(r,[.32,.52,.25,.34,.44])+.11*noise-.16*grooves,.06,.65)[::2,::2]
    pm=image('NightmarePacked.png',np.stack((metallic,ao,np.zeros_like(ao),smooth),2),'PNG','Non-Color')
    m=bpy.data.materials.new('Nightmare organic weathered PBR');m.use_nodes=True;nt=m.node_tree;bs=nt.nodes.get('Principled BSDF')
    t=nt.nodes.new('ShaderNodeTexImage');t.image=albedo;nt.links.new(t.outputs['Color'],bs.inputs['Base Color'])
    t=nt.nodes.new('ShaderNodeTexImage');t.image=nm;nn=nt.nodes.new('ShaderNodeNormalMap');nn.inputs['Strength'].default_value=.65;nt.links.new(t.outputs['Color'],nn.inputs['Color']);nt.links.new(nn.outputs['Normal'],bs.inputs['Normal'])
    t=nt.nodes.new('ShaderNodeTexImage');t.image=pm;sp=nt.nodes.new('ShaderNodeSeparateColor');nt.links.new(t.outputs['Color'],sp.inputs['Color']);nt.links.new(sp.outputs['Red'],bs.inputs['Metallic'])
    inv=nt.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;nt.links.new(t.outputs['Alpha'],inv.inputs[1]);nt.links.new(inv.outputs[0],bs.inputs['Roughness'])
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
    def normalized_mesh(self,name,mat):
        src=np.asarray(self.v);lo,hi=map(np.asarray,BOUNDS[name]);sp=src.max(0)-src.min(0);assert np.all(sp>.01)
        scaled=lo+(src-src.min(0))/sp*(hi-lo)
        rr=np.linalg.norm(scaled[:,:2],axis=1);limit=RADII[name]-.00015
        scaled[:,:2]*=np.minimum(1,limit/np.maximum(rr,1e-10))[:,None]
        assert np.allclose(scaled.min(0),lo,atol=.00005) and np.allclose(scaled.max(0),hi,atol=.00005),(name,scaled.min(0),scaled.max(0))
        self.v=scaled.tolist()
        mesh=bpy.data.meshes.new(name);mesh.from_pydata(self.v,[],self.f);mesh.update();assert not mesh.validate()
        uv=mesh.uv_layers.new(name='Nightmare atlas')
        for poly,coords in zip(mesh.polygons,self.uv):
            poly.use_smooth=True
            for i,t in zip(poly.loop_indices,coords):uv.data[i].uv=t
        bm=bmesh.new();bm.from_mesh(mesh)
        assert all(e.is_manifold for e in bm.edges),name+' boundary'
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free();mesh.update()
        ob=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(ob);mesh.materials.append(mat);return ob

def head():
    b=Builder()
    # Broad armored scute, true recessed mouth, forward opposed mandibles.
    b.shell([(.32,.15,.115),(.30,.20,.14),(.20,.27,.19),(.03,.31,.23),(-.13,.30,.21),(-.25,.25,.17),(-.29,.19,.13),(-.17,.16,.09),(.02,.12,.08),(.20,.075,.05)],40,.12,0)
    b.ellipsoid((0,.06,0),(.14,.12,.12),4,24,12,.07)
    for s in (-1,1):
        b.bezier([(s*.18,.04,.13),(s*.29,-.10,.21),(s*.35,-.23,.12),(s*.25,-.32,.04)],.055,.008,12,12,0,.75,.75,.08)
        b.bezier([(s*.19,-.13,-.05),(s*.32,-.24,-.20),(s*.26,-.37,-.20),(s*.065,-.43,-.10)],.064,.004,14,12,2,.8,.60,.09)
        b.bezier([(s*.13,-.20,.04),(s*.20,-.26,-.04),(s*.16,-.37,-.07),(s*.07,-.41,-.04)],.037,.003,10,10,2,.7,.60)
        # Three small uneven fangs embedded in fleshy mouth edge.
        for j in range(3):
            x=s*(.048+j*.055);z=.12-.015*j
            b.bezier([(x,-.232,z),(x,-.30,z-.02),(x*.95,-.34,z-.05),(x*.65,-.31,z-.09)],.019,.003,7,8,2,.8,.66)
        # Segmented antenna, rear horns, and ridged cheek folds.
        b.bezier([(s*.13,.09,.19),(s*.16,-.11,.31),(s*.36,-.21,.33),(s*.41,-.04,.22)],.035,.003,14,10,0,.68,.70,.12)
        for j in range(2):
            b.bezier([(s*.19,.16-j*.08,.14),(s*.32,.13-j*.08,.06),(s*.30,-.10-j*.05,-.015),(s*.23,-.16-j*.03,-.08)],.025,.004,8,8,1,.75,.72)
    # dorsal spine thorn asymmetrical
    b.bezier([(0,.08,.14),(.01,.18,.25),(-.025,.30,.34),(.02,.37,.31)],.054,.005,11,10,2,.7,.7,.08)
    return b

def segment():
    b=Builder()
    # Compact arched chitin scute and soft rear articulation: one shared repeated module.
    b.shell([(.36,.135,.10),(.28,.15,.14),(.19,.19,.21),(.02,.23,.24),(-.15,.22,.21),(-.27,.16,.13),(-.34,.125,.09),(-.15,.063,.05),(.14,.055,.05)],32,.08,0)
    b.ellipsoid((0,.10,-.04),(.13,.21,.10),1,20,10,.06)
    # Four curved, tapered walking claws. Each remains within its radial contact envelope.
    for s in (-1,1):
        for j in (-1,1):
            y=j*.12
            b.bezier([(s*.13,y,.02),(s*.26,y+.02,-.04),(s*.34,y+.04,-.16),(s*.33,y-.10,-.26)],.044,.004,10,10,2,.7,.65,.08)
        # Side gill / layered tendon.
        b.bezier([(s*.14,.25,.02),(s*.23,.11,.06),(s*.26,-.10,.04),(s*.15,-.22,-.06)],.030,.006,8,8,1,.75,.68)
    b.bezier([(0,-.045,.18),(.008,.08,.26),(.015,.23,.24),(0,.31,.17)],.041,.004,9,10,0,.7,.68,.1)
    return b

def giant():
    b=Builder()
    # Tall asymmetrical anatomy, exposed sternum / rib cage and muscle masses; no sphere stack.
    b.ellipsoid((0,.04,2.50),(.45,.30,.70),1,28,18,.14)
    b.ellipsoid((0,.08,1.66),(.34,.26,.42),0,28,16,.12)
    b.bezier([(0,.20,1.76),(.025,.25,2.31),(-.02,.29,2.95),(0,.25,3.32)],.14,.073,20,14,2,.70,.72,.10)
    # Long legs, offset bent knees and broad clawed feet; leg muscles separate from sinew.
    for s in (-1,1):
        knee=s*.31
        b.bezier([(s*.21,.04,1.75),(s*.37,-.02,1.30),(knee,-.12,.91),(s*.23,.16,.29)],.20,.105,16,14,1,.70,.82,.08)
        b.bezier([(knee,-.13,1.05),(s*.32,-.13,.70),(s*.27,.17,.38),(s*.24,.08,.13)],.13,.08,12,12,0,.70,.80,.08)
        b.ellipsoid((s*.25,.02,.14),(.18,.28,.13),0,24,12,.1)
        for j in range(3):
            x=s*.25+(j-1)*.095
            b.bezier([(x,-.11,.14),(x,-.25,.10),(x,-.37,.078),(x*1.02,-.40,.035)],.055,.008,8,8,2,.7,.7)
        b.bezier([(s*.27,.09,1.56),(s*.39,-.10,1.35),(s*.38,-.16,1.13),(s*.27,-.23,.91)],.087,.018,12,10,2,.7,.68)
    # Rounded exposed ribs sweep around an open black sternum wound.
    for s in (-1,1):
        for i in range(5):
            z=2.16+i*.18
            b.bezier([(s*.11,.14,z+.09),(s*.54,.10,z+.075),(s*.50,-.31,z-.03),(s*.12,-.36,z-.08)],.050,.016,14,10,2,.84,.72,.06)
        b.bezier([(s*.14,.09,2.93),(s*.35,.045,3.13),(s*.55,-.03,3.02),(s*.47,-.15,2.88)],.13,.052,12,12,0,.75,.7,.1)
    b.bezier([(0,-.28,1.93),(0,-.34,2.20),(.025,-.36,2.70),(-.02,-.27,2.98)],.10,.045,14,12,2,.65,.6)
    # Arms differ: right three hooked cleaver-like bone fingers, left long armored talons.
    for s in (-1,1):
        b.bezier([(s*.43,.02,3.07),(s*.87,.10,2.89),(s*.74,-.03,2.38),(s*.60,-.28,2.08+(s==1)*.27)],.20,.105,17,14,1,.74,.72,.08)
        b.bezier([(s*.72,-.06,2.47),(s*.76,-.15,2.29),(s*.70,-.31,2.09),(s*.59,-.41,1.78+(s==1)*.30)],.14,.075,14,12,0,.68,.75,.11)
        b.ellipsoid((s*.59,-.36,1.94+(s==1)*.30),(.13,.16,.20),0,24,14,.08)
        for j in range(3):
            shift=(j-1)*.065;z=1.94+(s==1)*.30+shift
            b.bezier([(s*.58+shift,-.47,z),(s*.67+shift,-.56,z-.14),(s*.59+shift,-.70,z-.37),(s*.40+shift,-.66,z-.41)],.073 if s==1 else .043,.008,14,12,2,.65,.65,.08)
        for i in range(2):
            b.bezier([(s*.42,.10,2.91-i*.19),(s*.60,.12,3.03-i*.21),(s*.75,.07,2.83-i*.18),(s*.65,-.10,2.69-i*.19)],.08,.015,11,10,3,.75,.7)
    # Ruptured sternum tusk and shoulder spines define the actual signed extents.
    b.bezier([(0,-.28,2.37),(.025,-.53,2.28),(-.018,-.93,2.13),(0,-.94,1.95)],.10,.009,14,12,2,.75,.66,.07)
    for s in (-1,1):
        b.bezier([(s*.46,.09,3.04),(s*.72,.055,3.20),(s*.96,.05,3.13),(s*1.04,.02,3.00)],.10,.007,14,12,0,.7,.62,.1)
        # Fascia ridges flanking exposed thigh and upper-arm muscle.
        for j in range(2):
            q=(j-.5)*.09
            b.bezier([(s*.26+q,-.12,1.65),(s*.37+q,-.22,1.40),(s*.32+q,-.24,1.12),(s*.24+q,-.12,.96)],.035,.007,10,8,1,.75,.62)
    # Elongated skull, recessed facial cavity, hooked cheek spines and asym horn crown.
    b.ellipsoid((0,.055,3.31),(.26,.26,.40),0,26,16,.12)
    b.ellipsoid((0,-.21,3.25),(.14,.08,.18),4,24,14,.07)
    for s in (-1,1):
        b.bezier([(s*.07,.04,3.47),(s*.25,-.15,3.52),(s*.25,-.23,3.28),(s*.13,-.28,3.10)],.072,.009,12,12,2,.75,.63,.1)
        b.bezier([(s*.14,.10,3.51),(s*.25,.19,3.74),(s*.22,-.03,3.91-(s==-1)*.13),(s*.13,-.12,3.85-(s==-1)*.16)],.073,.007,13,12,2,.7,.7,.1)
        for j in range(3):
            b.bezier([(s*(.035+j*.044),-.29,3.27),(s*(.035+j*.044),-.34,3.21),(s*(.030+j*.040),-.33,3.14),(s*(.02+j*.035),-.30,3.12)],.025,.003,7,8,2,.8,.68)
        # Sinew hanging under jaw, not eyes made of spheres.
        b.bezier([(s*.10,-.20,3.10),(s*.16,-.30,2.92),(s*.19,-.24,2.73),(s*.11,-.29,2.64)],.025,.004,11,10,1,.75,.64)
    # Several asym spine protrusions read as a viable hulking silhouette from the rear.
    for i in range(4):
        z=2.35+i*.21
        b.bezier([(0,.23,z),(.028,.48,z+.08),(-.03,.90,z+.27),(.02,.94,z+.39)],.086,.008,11,10,2,.7,.68)
    return b

def export(obj,name,components):
    # RCW1 float32 source accommodates actual 4m giant; identical UEM1 author axes.
    m=obj.data;m.calc_loop_triangles();uv=m.uv_layers.active.data;data=[];indices=[];lookup={}
    def xyz(v):return (v.x,v.z,-v.y)
    for tri in m.loop_triangles:
        for i in tri.loops:
            l=m.loops[i];p=xyz(m.vertices[l.vertex_index].co);n=xyz(m.corner_normals[i].vector);u=uv[i].uv
            record=struct.pack('<8f',*p,*n,*u)
            if record not in lookup:lookup[record]=len(data);data.append(record)
            indices.append(lookup[record])
    assert len(data)<32000 and len(indices)//3<=BUDGET[name],(name,len(data),len(indices)//3)
    v=np.array([struct.unpack('<8f',q) for q in data]);t=np.array(indices).reshape(-1,3)
    q=v[t,:3];cross=np.cross(q[:,1]-q[:,0],q[:,2]-q[:,0]);assert (np.linalg.norm(cross,axis=1)>1e-10).all(),name+' degenerate'
    duv=v[t,6:];area=(duv[:,1,0]-duv[:,0,0])*(duv[:,2,1]-duv[:,0,1])-(duv[:,1,1]-duv[:,0,1])*(duv[:,2,0]-duv[:,0,0])
    assert (np.abs(area)>1e-10).all(),name+' degenerate UV'
    assert np.all((v[:,6:]>=0)&(v[:,6:]<=1)) and np.allclose(np.linalg.norm(v[:,3:6],axis=1),1,atol=.0001)
    edges=Counter();dirs=Counter()
    for tri in q:
        points=[tuple(x) for x in tri]
        for x,y in zip(points,points[1:]+points[:1]):
            e=tuple(sorted((x,y)));edges[e]+=1;dirs[e]+=1 if x<y else -1
    assert all(n==2 for n in edges.values()) and all(n==0 for n in dirs.values()),name+' welded edge manifold'
    volume=float(np.einsum('ij,ij->i',q[:,0],np.cross(q[:,1],q[:,2])).sum()/6);assert volume>0
    radius=max(math.hypot(x[0],x[2]) for x in v);assert radius<=RADII[name],(name,radius)
    file=OUT/(name+'.bytes');file.write_bytes(struct.pack('<4sII',b'RCW1',len(data),len(indices))+b''.join(data)+struct.pack('<'+'H'*len(indices),*indices))
    result=dict(vertices=len(data),triangles=len(indices)//3,closed_edges=len(edges),components=components,horizontalRadiusM=radius,volume=round(volume,6),unityBounds=[[float(v[:,i].min()),float(v[:,i].max())] for i in range(3)],sha256=hashlib.sha256(file.read_bytes()).hexdigest())
    print(name,result,flush=True);return result
report={};objects=[];mat=material()
for name,fn in [('CentipedeHead',head),('CentipedeSegment',segment),('NightmareColossus',giant)]:
    b=fn();ob=b.normalized_mesh(name,mat);report[name]=export(ob,name,b.components);objects.append(ob)
# Authored local origin untouched; source stage objects separated only by transforms.
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'SegmentedNightmares.blend'),compress=True)
(OUT/'report.json').write_text(json.dumps(report,indent=2)+'\n')
print('BLENDER SEGMENTED NIGHTMARES PASS')
