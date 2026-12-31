"""Original Bell Priest & Shatterling upgrade for Unreal. Blender 4.3.2.
Derived mesh-building/export helpers from this repo's author-organic-threats.py.
Run: blender -b --python Tools/author-threats-detail.py -- --root . --preview /tmp/threats-detail.png
"""
import argparse,sys,math,struct,hashlib,json
from pathlib import Path
from collections import Counter
import bpy,bmesh,numpy as np
from mathutils import Vector
p=argparse.ArgumentParser();p.add_argument('--root',default='.');p.add_argument('--preview',default='')
a=p.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
OUT=Path(a.root).resolve()/'UnrealPrototype/SourceAssets/ThreatsDetail'
OUT.mkdir(parents=True,exist_ok=True)
TAU=math.tau
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
# Exact old glTF envelope mapped to Blender (x, depth, up), retaining original scaling/pivot.
BOUNDS={'BellPriest':((-.625,-.5687,-.655),(.625,.5687,.755)),'Shatterling':((-.5264,-.3968,-.3437),(.5264,.416,.3439))}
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
    # Four UV atlas rows: bronze / black cloth or basalt / ivory / copper-ruby.
    patina=(.5+.5*np.sin(TAU*(9*u+3*q+.2*np.sin(TAU*(5*u-2*q)))))**3
    grooves=np.maximum(0,np.cos(TAU*(21*u+1.6*q+.16*np.sin(TAU*(9*u+q)))))**24
    ribs=np.maximum(0,np.cos(TAU*(8*q+.07*np.sin(TAU*4*u))))**18
    pore=np.sin(TAU*(91*u+43*q))*np.sin(TAU*(73*u-61*q))
    grain=.035*np.sin(TAU*(37*u+23*q))+.022*np.cos(TAU*(79*u-21*q))+.018*pore
    dark=np.clip(.47*grooves+.22*patina+.08*np.maximum(pore,0),0,.8)
    ridge=np.clip(.48*ribs+.22*grooves+.12*np.maximum(0,pore),0,.8)
    if name=='BellPriest':
        palette=np.array([[.37,.235,.12],[.095,.053,.058],[.72,.63,.45],[.36,.096,.055]])
        highlight=np.array([[.73,.46,.17],[.24,.08,.07],[.91,.84,.65],[.74,.34,.12]])
    else:
        palette=np.array([[.19,.24,.25],[.10,.10,.12],[.62,.55,.44],[.36,.13,.065]])
        highlight=np.array([[.43,.58,.55],[.23,.26,.28],[.87,.80,.62],[.68,.37,.11]])
    c=palette[r]*(1+grain[...,None]*2.2);edge=ridge*.64;c=c*(1-edge[...,None])+highlight[r]*edge[...,None]
    c*=1-dark[...,None]*np.choose(r,[.52,.62,.27,.39])[...,None]
    # Patinated metal gets a restrained teal oxidation pattern; no emissive texture.
    verd=np.array([.13,.31,.29]);w=(r==0)*patina*.36;c=c*(1-w[...,None])+verd*w[...,None]
    relief=.20*ribs-.20*grooves-.085*patina+.065*pore+.35*grain
    a=image(name+'Albedo.jpg',c,'JPEG','sRGB')
    h=relief[::2,::2];dx=(np.roll(h,-1,1)-np.roll(h,1,1))*1.6;dy=np.gradient(h,axis=0)*1.8
    n=np.stack((-dx,-dy,np.ones_like(h)),axis=2);n/=np.linalg.norm(n,axis=2)[...,None]
    nm=image(name+'Normal.png',n*.5+.5,'PNG','Non-Color')
    metallic=np.clip(np.choose(r,[.69 if name=='BellPriest' else .18,.025,.08,.38])+.08*ridge-.10*dark,0,1)[::2,::2]
    ao=np.clip(1-.50*dark-.16*np.maximum(0,-relief),.42,1)[::2,::2]
    smooth=np.clip(np.choose(r,[.49,.22,.33,.48])+.16*ridge-.18*dark,.12,.76)[::2,::2]
    pm=image(name+'Packed.png',np.stack((metallic,ao,np.zeros_like(ao),smooth),2),'PNG','Non-Color')
    m=bpy.data.materials.new(name+' bronze, bone and volcanic atlas');m.use_nodes=True;nt=m.node_tree;bs=nt.nodes.get('Principled BSDF')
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
        self.v=(lo+(src-src.min(0))/sp*(hi-lo)).tolist()
        mesh=bpy.data.meshes.new(name);mesh.from_pydata(self.v,[],self.f);mesh.update();assert not mesh.validate()
        uv=mesh.uv_layers.new(name='Organic atlas')
        for poly,coords in zip(mesh.polygons,self.uv):
            poly.use_smooth=True
            for i,t in zip(poly.loop_indices,coords):uv.data[i].uv=t
        bm=bmesh.new();bm.from_mesh(mesh)
        assert all(e.is_manifold for e in bm.edges),name+' boundary'
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free();mesh.update()
        ob=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(ob);mesh.materials.append(mat);return ob

def ring_z(b,z,r,thick,region,sides=48,cross=10,flute=.0):
    rows=[]
    for j in range(sides):
        a=TAU*j/sides;row=[]
        for i in range(cross):
            angle=TAU*i/cross;t=thick*(1+flute*math.cos(8*a))
            row.append(b.vert(((r+t*math.cos(angle))*math.cos(a),(r+t*math.cos(angle))*math.sin(a),z+t*math.sin(angle))))
        rows.append(row)
    b.rings(rows,region,True)

def bell():
    b=Builder()
    # Thick hollow flared bronze bell with an unblocked downward mouth, smooth
    # fluted wall and distinct inner surface. Profile forms a closed shell.
    profile=[(.51,.092),(.55,.14),(.48,.22),(.40,.27),(.29,.30),(.17,.31),(.06,.32),(-.07,.35),(-.20,.40),(-.31,.47),(-.40,.53),(-.46,.55),(-.49,.54),(-.505,.49),(-.47,.45),(-.37,.42),(-.24,.35),(-.1,.29),(.1,.25),(.30,.22),(.41,.16),(.44,.082)]
    rows=[]
    for z,r in profile:
        rows.append([b.vert((r*(1+.032*math.cos(8*a))*math.cos(a),r*(1+.032*math.cos(8*a))*math.sin(a),z)) for a in [TAU*i/64 for i in range(64)]])
    b.rings(rows,0,True)
    ring_z(b,-.435,.535,.026,2,64,12,.08)
    ring_z(b,-.295,.452,.024,0,56,10,.08)
    ring_z(b,.365,.288,.020,2,48,10,.04)
    ring_z(b,.495,.153,.022,0,32,10)
    b.ellipsoid((0,0,.60),(.14,.14,.12),2,28,12,.04)
    # Clapper inside mouth, projecting discreetly; physical not glow.
    b.bezier([(0,0,.32),(0,0,.11),(.02,0,-.27),(.015,0,-.45)],.043,.051,8,14,0,.7)
    b.ellipsoid((.015,0,-.52),(.095,.088,.105),3,24,12,.05)
    # Gothic arch-like ribs and hooked crown teeth; raised ribs catch rim light.
    for i in range(8):
        a=TAU*i/8;dx,dy=math.cos(a),math.sin(a)
        b.bezier([(.27*dx,.27*dy,.31),(.30*dx,.30*dy,.19),(.40*dx,.40*dy,-.17),(.49*dx,.49*dy,-.34)],.025,.018,10,10,2,.8,.72)
        b.bezier([(.15*dx,.15*dy,.48),(.29*dx,.29*dy,.60),(.29*dx,.29*dy,.77),(.17*dx,.17*dy,.69)],.036,.01,8,10,0,.73,.71)
    # Three dark ragged textile pendants curve down from shoulder locks.
    for i in range(3):
        a=TAU*(i+.33)/3;dx,dy=math.cos(a),math.sin(a)
        b.bezier([(.37*dx,.37*dy,-.19),(.57*dx,.57*dy,-.24),(.64*dx,.64*dy,-.47),(.47*dx,.47*dy,-.63)],.067,.005,13,12,1,.65,.26,.16)
    return b

def shatter():
    b=Builder()
    # Core of fossilised bone inside a crown of six twisted volcanic shards.
    b.ellipsoid((0,0,0),(.21,.17,.19),1,32,16,.20)
    b.ellipsoid((0,-.135,.02),(.12,.06,.105),2,24,12,.08)
    for i in range(6):
        a=TAU*i/6;dx,dy=math.cos(a),math.sin(a)
        z=.075*math.sin(a*2)
        # Layered petals with an asymmetric tapered bevel, hooked up/down,
        # replacing the primitive six slabs while keeping the same envelope.
        b.bezier([(.12*dx,.12*dy,z),(.32*dx-.05*dy,.32*dy+.05*dx,z+.11),(.54*dx+.06*dy,.46*dy-.06*dx,z+.19),(.42*dx,.42*dy,z+.31)],.092,.012,15,12,0,.63,.42,.18)
        b.bezier([(.13*dx,.13*dy,z),(.26*dx+.06*dy,.26*dy-.06*dx,z-.08),(.44*dx,.43*dy,z-.18),(.39*dx+.06*dy,.39*dy-.06*dx,z-.31)],.075,.012,13,10,1,.68,.46,.14)
        # Ivory fossil spur along each dark shard root.
        b.bezier([(.17*dx,.17*dy,z+.015),(.27*dx,.27*dy,z+.030),(.36*dx+.035*dy,.36*dy-.035*dx,z+.095),(.38*dx,.38*dy,z+.16)],.035,.010,9,10,2,.70,.64)
    # Central three copper inclusions, visible in torchlight instead of neon.
    for x,z in [(-.055,.035),(.055,.035),(0,-.047)]:
        b.ellipsoid((x,-.185,z),(.032,.023,.030),3,12,6,.05)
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
for name,fn in [('BellPriest',bell),('Shatterling',shatter)]:
    b=fn();ob=b.normalized_mesh(name,material(name));report[name]=export(ob,name,b.components);objects.append(ob)
for i,o in enumerate(objects):o.location=(i*1.65-.825,0,0)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'ThreatsDetail.blend'),compress=True)
(OUT/'report.json').write_text(json.dumps(report,indent=2)+'\n')
if a.preview:
    def light(name,loc,energy,color,size):
        d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.color=color;d.shape='DISK';d.size=size;o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);o.location=loc;o.rotation_euler=(-o.location).to_track_quat('-Z','Y').to_euler()
    light('Warm rim',(-3,1,3),600,(1,.45,.18),2.6);light('Cold rim',(3,1,2),750,(.24,.82,1),2.5);light('Soft front',(-.4,-5,2.1),410,(.78,.85,1),3.7)
    camera_data=bpy.data.cameras.new('Studio');camera=bpy.data.objects.new('Studio',camera_data);bpy.context.collection.objects.link(camera);camera.location=(.35,-7,.9);camera.rotation_euler=(Vector((.12,0,.04))-camera.location).to_track_quat('-Z','Y').to_euler();camera_data.type='ORTHO';camera_data.ortho_scale=3.35
    scene=bpy.context.scene;scene.camera=camera;scene.render.engine='CYCLES';scene.cycles.samples=24;scene.cycles.use_denoising=False;scene.render.resolution_x=1100;scene.render.resolution_y=700;scene.render.resolution_percentage=100
    scene.world.use_nodes=True;scene.world.node_tree.nodes.get('Background').inputs['Color'].default_value=(.025,.032,.045,1);scene.world.node_tree.nodes.get('Background').inputs['Strength'].default_value=.22
    scene.view_settings.view_transform='AgX';scene.render.image_settings.file_format='PNG';scene.render.filepath=a.preview;bpy.ops.render.render(write_still=True)
print('BLENDER THREATS DETAIL PASS')
