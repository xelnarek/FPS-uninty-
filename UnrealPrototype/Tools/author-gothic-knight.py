"""Original Gothic Knight armor anatomy; Blender 4.3.2, no external assets.
blender -b -t 6 --python UnrealPrototype/Tools/author-gothic-knight.py -- --root . --preview /tmp/gothic-knight.png
"""
import argparse,sys,math,struct,hashlib,json
from pathlib import Path
from collections import Counter
import bpy,bmesh,numpy as np
from mathutils import Vector
p=argparse.ArgumentParser();p.add_argument('--root',default='.');p.add_argument('--preview',default='')
a=p.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
OUT=Path(a.root).resolve()/'UnrealPrototype/SourceAssets/GothicKnight'
OUT.mkdir(parents=True,exist_ok=True)
TAU=math.tau
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
# Exact old glTF envelope mapped to Blender (x, depth, up), retaining original scaling/pivot.
BOUNDS={'Knight':((-1.22,-.7002,-1.13),(1.22,.6304,.81))}
# Atlas rows: shell / flesh / bone / luminous organ. Guard padding avoids cross-region bilinear bleed.
def atlas(region,u,v):return (.015+.97*u,(region+.055+.89*v)/4)
def image(name,pixels,fmt,space):
    h,w=pixels.shape[:2];im=bpy.data.images.new(name,w,h,alpha=pixels.shape[2]==4)
    im.colorspace_settings.name=space
    if pixels.shape[2]==3:pixels=np.concatenate((pixels,np.ones((h,w,1))),axis=2)
    im.pixels.foreach_set(np.clip(pixels,0,1).astype(np.float32).flatten())
    im.filepath_raw=str(OUT/name);im.file_format=fmt
    bpy.context.scene.render.image_settings.quality=93;im.save();im.pack();return im
def material(name):
    N=1024;v,u=np.mgrid[0:N,0:N]/float(N);r=np.minimum(3,(v*4).astype(int));q=(v*4)%1
    # Cellular pores, striated plates, branching vascular ridges; deterministic and seamless in U.
    vein=np.maximum(0,np.cos(TAU*(9*u+1.3*q+.11*np.sin(TAU*(5*u-2*q)))))**34
    fiss=np.maximum(0,np.cos(TAU*(17*u-3*q+.17*np.sin(TAU*(3*u+q)))))**26
    ribs=np.maximum(0,np.cos(TAU*(6*q+.07*np.sin(TAU*8*u))))**18
    pore=np.sin(TAU*(87*u+33*q))*np.sin(TAU*(49*u-63*q))
    grain=.035*np.sin(TAU*(37*u+23*q))+.022*np.cos(TAU*(79*u-21*q))+.018*pore
    dark=np.clip(.55*vein+.3*fiss+.11*np.maximum(pore,0),0,.8)
    ridge=np.clip(.51*ribs+.21*fiss+.12*np.maximum(0,pore),0,.8)
    palette=np.array([[.20,.225,.245],[.34,.235,.12],[.57,.51,.37],[.22,.065,.060]])
    light=np.array([[.43,.46,.49],[.68,.46,.22],[.79,.72,.56],[.40,.13,.10]])
    c=palette[r]*(1+grain[...,None]*1.4);edge=ridge*(r!=3)*.32;c=c*(1-edge[...,None])+light[r]*edge[...,None]
    c*=1-dark[...,None]*np.choose(r,[.54,.72,.28,.18])[...,None]
    relief=.07*ribs*(r==0)-.15*vein-.07*fiss+.04*pore+.20*grain
    a=image(name+'Albedo.jpg',c,'JPEG','sRGB')
    h=relief[::2,::2];dx=(np.roll(h,-1,1)-np.roll(h,1,1))*1.6;dy=np.gradient(h,axis=0)*1.8
    n=np.stack((-dx,-dy,np.ones_like(h)),axis=2);n/=np.linalg.norm(n,axis=2)[...,None]
    nm=image(name+'Normal.png',n*.5+.5,'PNG','Non-Color')
    metallic=np.clip(np.choose(r,[.78,.66,.05,.025])+.12*ridge-.10*dark,0,1)[::2,::2]
    ao=np.clip(1-.50*dark-.16*np.maximum(0,-relief),.42,1)[::2,::2]
    smooth=np.clip(np.choose(r,[.43,.48,.29,.26])+.17*ridge-.19*dark,.16,.88)[::2,::2]
    pm=image(name+'Packed.png',np.stack((metallic,ao,np.zeros_like(ao),smooth),2),'PNG','Non-Color')
    m=bpy.data.materials.new(name+' organic atlas');m.use_nodes=True;nt=m.node_tree;bs=nt.nodes.get('Principled BSDF')
    t=nt.nodes.new('ShaderNodeTexImage');t.image=a;nt.links.new(t.outputs['Color'],bs.inputs['Base Color'])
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

def knight():
    b=Builder()
    b.ellipsoid((0,.055,-.01),(.36,.245,.39),0,40,22,.065)
    b.ellipsoid((0,.030,-.35),(.25,.205,.28),3,32,14,.04)
    b.ellipsoid((0,-.045,.39),(.188,.17,.22),0,36,22,.04)
    b.ellipsoid((0,-.145,.395),(.135,.082,.135),3,28,16,.035)
    for s in (-1,1):
        for j in range(3):
            y=-.221+.012*j;z=.337+.052*j
            b.bezier([(s*.013,y,z),(s*.058,y-.022,z+.005),(s*.11,y-.01,z+.039),(s*.171,y+.051,z+.018)],.018,.008,8,10,0,.8,.82)
        b.bezier([(s*.11,-.095,.53),(s*.18,.020,.68),(s*.25,.042,.82),(s*.11,-.035,.74)],.039,.006,12,10,1,.75,.9)
    b.bezier([(0,-.215,.31),(0,-.254,.40),(0,-.215,.52),(0,-.12,.62)],.025,.012,10,10,1,.9,.70)
    for s in (-1,1):
        b.ellipsoid((s*.44,.040,.19),(.23,.213,.19),0,36,18,.08)
        for j in range(3):
            z=.18-j*.115;x=s*(.47+.053*j)
            b.bezier([(s*.29,-.17,z+.035),(x,-.26,z+.14),(s*(.78+.04*j),-.13,z+.055),(s*(.78+.035*j),.11,z-.105)],.073,.022,12,12,1,.74,.72,.03)
        b.bezier([(s*.57,.025,.27),(s*.76,.062,.36),(s*.91,.06,.47),(s*.96,-.07,.38)],.065,.009,12,12,0,.72,.83)
        b.bezier([(s*.58,.07,.07),(s*.67,.02,-.10),(s*.70,-.06,-.24),(s*.67,-.14,-.38)],.11,.072,12,14,0,.84,.83)
        b.ellipsoid((s*.675,-.14,-.40),(.11,.115,.145),0,24,14,.05)
        for j in range(3):
            b.bezier([(s*.72,-.22,-.34-j*.043),(s*.78,-.19,-.36-j*.043),(s*.78,-.14,-.37-j*.043),(s*.74,-.08,-.38-j*.043)],.016,.009,6,8,1,.7,.9)
        for j in range(4):
            z=.28-j*.100
            b.bezier([(s*.015,-.246,z-.08),(s*.12,-.272,z),(s*.27,-.23,z+.035),(s*.36,-.13,z+.018)],.026,.007,10,10,1,.85,.85)
        b.ellipsoid((s*.16,.01,-.53),(.145,.195,.30),0,28,16,.08)
        b.ellipsoid((s*.17,-.05,-.76),(.135,.145,.25),0,28,16,.065)
        b.ellipsoid((s*.17,-.11,-.98),(.130,.245,.085),0,28,12,.065)
        b.bezier([(s*.18,-.21,-.57),(s*.17,-.251,-.68),(s*.16,-.222,-.85),(s*.17,-.24,-.98)],.027,.007,12,10,1,.76,.8)
        b.bezier([(s*.20,.17,-.40),(s*.31,.26,-.59),(s*.22,.28,-.85),(s*.11,.25,-1.0)],.085,.020,12,11,3,.78,.72)
    b.torus((0,-.265,.042),.121,.099,.018,1,36,10,.06)
    b.ellipsoid((0,-.277,.044),(.049,.024,.072),2,24,14)
    for i in range(4):
        a=TAU*i/4;x,z=math.cos(a),math.sin(a)
        b.bezier([(.04*x,-.285,.04+.04*z),(.06*x,-.29,.04+.06*z),(.09*x,-.283,.04+.085*z),(.117*x,-.264,.04+.11*z)],.019,.005,7,9,1,.7,.8)
    b.torus((0,-.213,-.36),.105,.069,.018,1,32,10)
    b.ellipsoid((0,-.234,-.36),(.042,.027,.035),2,20,12)
    return b

def export(obj,name,components):
    m=obj.data;m.calc_loop_triangles();uv=m.uv_layers.active.data;data=[];indices=[];lookup={}
    def xyz(v):return (v.x,v.z,-v.y)
    for tri in m.loop_triangles:
        for i in tri.loops:
            l=m.loops[i];p=xyz(m.vertices[l.vertex_index].co);n=xyz(m.corner_normals[i].vector);u=uv[i].uv
            tup=tuple(round(k*10000) for k in p)+tuple(max(-32767,min(32767,round(k*32767))) for k in n)+tuple(max(0,min(65535,round(k*65535))) for k in u)
            if tup not in lookup:lookup[tup]=len(data);data.append(tup)
            indices.append(lookup[tup])
    assert len(data)<24000 and len(indices)//3<18000,(name,len(data),len(indices)//3)
    assert all(.98<sum((x/32767)**2 for x in v[3:6])<1.02 for v in data)
    edges=Counter();dirs=Counter();volume=0
    for t in range(0,len(indices),3):
        q=[data[indices[t+i]] for i in range(3)];p=[v[:3] for v in q];aa,bb,cc=[np.asarray(x)*.0001 for x in p];cross=np.cross(bb-aa,cc-aa);assert np.dot(cross,cross)>1e-14,(name,'degenerate tri')
        u,v,w=[x[6:] for x in q];assert (v[0]-u[0])*(w[1]-u[1])-(v[1]-u[1])*(w[0]-u[0])!=0,(name,'degenerate UV')
        volume+=np.dot(aa,np.cross(bb,cc))/6
        for x,y in zip(p,p[1:]+p[:1]):
            e=tuple(sorted((x,y)));edges[e]+=1;dirs[e]+=1 if x<y else -1
    assert all(n==2 for n in edges.values()) and all(n==0 for n in dirs.values()),name+' exported manifold'
    assert volume>0
    file=OUT/(name+'.bytes');file.write_bytes(struct.pack('<4sII',b'UEM1',len(data),len(indices))+b''.join(struct.pack('<6h2H',*v) for v in data)+struct.pack('<'+'H'*len(indices),*indices))
    bounds=[[min(v[i] for v in data)/10000,max(v[i] for v in data)/10000] for i in range(3)]
    result=dict(vertices=len(data),triangles=len(indices)//3,closed_edges=len(edges),components=components,volume=round(volume,6),unityBounds=bounds,sha256=hashlib.sha256(file.read_bytes()).hexdigest())
    print(name,result,flush=True);return result
report={};objects=[]
for name,fn in [('Knight',knight)]:
    b=fn();ob=b.normalized_mesh(name,material(name));report[name]=export(ob,name,b.components);objects.append(ob)

bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'GothicKnight.blend'),compress=True)
(OUT/'report.json').write_text(json.dumps(report,indent=2)+'\n')
if a.preview:
    def light(name,loc,energy,color,size):
        d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.color=color;d.shape='DISK';d.size=size;o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);o.location=loc;o.rotation_euler=(-o.location).to_track_quat('-Z','Y').to_euler()
    light('Warm rim',(-3,1,3),600,(1,.45,.18),2.6);light('Cold rim',(3,1,2),750,(.55,.72,1),2.5);light('Soft front',(-.4,-5,2.1),410,(.78,.85,1),3.7)
    camera_data=bpy.data.cameras.new('Studio');camera=bpy.data.objects.new('Studio',camera_data);bpy.context.collection.objects.link(camera);camera.location=(1.7,-6.5,.9);camera.rotation_euler=(Vector((.12,0,.04))-camera.location).to_track_quat('-Z','Y').to_euler();camera_data.type='ORTHO';camera_data.ortho_scale=3.0
    scene=bpy.context.scene;scene.camera=camera;scene.render.engine='CYCLES';scene.cycles.samples=48;scene.cycles.use_denoising=False;scene.render.resolution_x=1140;scene.render.resolution_y=1000;scene.render.resolution_percentage=100
    scene.world.use_nodes=True;scene.world.node_tree.nodes.get('Background').inputs['Color'].default_value=(.025,.032,.045,1);scene.world.node_tree.nodes.get('Background').inputs['Strength'].default_value=.22
    scene.view_settings.view_transform='AgX';scene.render.image_settings.file_format='PNG';scene.render.filepath=a.preview;bpy.ops.render.render(write_still=True)
print('BLENDER GOTHIC KNIGHT PASS')
