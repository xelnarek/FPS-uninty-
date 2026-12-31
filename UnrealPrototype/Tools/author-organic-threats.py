"""Original curved organic threat anatomy; Blender 4.3.2, no external assets.
blender -b -t 6 --python UnrealPrototype/Tools/author-organic-threats.py -- --root . --preview /tmp/organic-threats.png
"""
import argparse,sys,math,struct,hashlib,json
from pathlib import Path
from collections import Counter
import bpy,bmesh,numpy as np
from mathutils import Vector
p=argparse.ArgumentParser();p.add_argument('--root',default='.');p.add_argument('--preview',default='')
a=p.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
OUT=Path(a.root).resolve()/'UnrealPrototype/SourceAssets/OrganicThreats'
OUT.mkdir(parents=True,exist_ok=True)
TAU=math.tau
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
# Exact old glTF envelope mapped to Blender (x, depth, up), retaining original scaling/pivot.
BOUNDS={'Maw':((-0.54,-0.3671,-0.34),(.54,.455,.35)),'Oracle':((-.95,-.6139,-.95),(.8991,.8,.93))}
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
    # Desaturated weathered bone, coagulated tissue, black mineral/flesh and tiny amber organs.
    # No bright cyan/gold shell bands or full-face luminous irises.
    if name=='Maw':
        palette=np.array([[.15,.095,.075],[.18,.032,.038],[.48,.39,.29],[.28,.070,.018]])
        light=np.array([[.28,.19,.15],[.39,.075,.075],[.69,.61,.47],[.70,.22,.045]])
    else:
        palette=np.array([[.10,.105,.098],[.14,.043,.053],[.46,.44,.36],[.24,.058,.021]])
        light=np.array([[.18,.23,.21],[.29,.095,.085],[.65,.63,.53],[.64,.18,.04]])
    emitColor=np.array([.56,.09,.015])
    c=palette[r]*(1+grain[...,None]*2.4);edge=ridge*(r!=3)*.40;c=c*(1-edge[...,None])+light[r]*edge[...,None]
    c*=1-dark[...,None]*np.choose(r,[.54,.72,.28,.18])[...,None]
    # Iris-like luminous organ with dark pupil, concentric rim and narrow radial striation.
    iris=np.sin(math.pi*q)**.8;radial=.65+.35*np.sin(TAU*(31*u+.27*np.sin(TAU*3*q)))
    glow=np.clip(iris*radial,0,1)*(r==3)
    c=np.where((r==3)[...,None],palette[3]*(.30+.7*iris[...,None])+light[3]*.28*glow[...,None],c)
    relief=.20*ribs*(r==0)-.20*vein-.12*fiss+.095*pore+.35*grain
    a=image(name+'Albedo.jpg',c,'JPEG','sRGB')
    h=relief[::2,::2];dx=(np.roll(h,-1,1)-np.roll(h,1,1))*1.6;dy=np.gradient(h,axis=0)*1.8
    n=np.stack((-dx,-dy,np.ones_like(h)),axis=2);n/=np.linalg.norm(n,axis=2)[...,None]
    nm=image(name+'Normal.png',n*.5+.5,'PNG','Non-Color')
    metallic=np.clip(np.choose(r,[.07,.01,.025,.02])+.12*ridge-.10*dark,0,1)[::2,::2]
    ao=np.clip(1-.50*dark-.16*np.maximum(0,-relief),.42,1)[::2,::2]
    smooth=np.clip(np.choose(r,[.32,.56,.26,.45])+.17*ridge-.19*dark,.16,.88)[::2,::2]
    pm=image(name+'Packed.png',np.stack((metallic,ao,np.zeros_like(ao),smooth),2),'PNG','Non-Color')
    em=image(name+'Emission.png',emitColor[None,None,:]*(glow[::2,::2,None]*.36),'PNG','sRGB')
    m=bpy.data.materials.new(name+' organic atlas');m.use_nodes=True;nt=m.node_tree;bs=nt.nodes.get('Principled BSDF')
    t=nt.nodes.new('ShaderNodeTexImage');t.image=a;nt.links.new(t.outputs['Color'],bs.inputs['Base Color'])
    t=nt.nodes.new('ShaderNodeTexImage');t.image=nm;nn=nt.nodes.new('ShaderNodeNormalMap');nn.inputs['Strength'].default_value=.65;nt.links.new(t.outputs['Color'],nn.inputs['Color']);nt.links.new(nn.outputs['Normal'],bs.inputs['Normal'])
    t=nt.nodes.new('ShaderNodeTexImage');t.image=pm;sp=nt.nodes.new('ShaderNodeSeparateColor');nt.links.new(t.outputs['Color'],sp.inputs['Color']);nt.links.new(sp.outputs['Red'],bs.inputs['Metallic'])
    inv=nt.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;nt.links.new(t.outputs['Alpha'],inv.inputs[1]);nt.links.new(inv.outputs[0],bs.inputs['Roughness'])
    t=nt.nodes.new('ShaderNodeTexImage');t.image=em;nt.links.new(t.outputs['Color'],bs.inputs['Emission Color']);bs.inputs['Emission Strength'].default_value=.85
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

def maw():
    b=Builder()
    # Long split jaw, angular fleshy cheek ridges, deep throat; no circular cartoon eye.
    # Closed thick shell, with vertical jaw separation and forward-facing recessed cavity.
    profile=[(.31,.09,.07),(.30,.19,.13),(.23,.27,.18),(.12,.34,.22),(.03,.38,.24),
             (-.08,.40,.25),(-.19,.39,.24),(-.30,.36,.25),(-.35,.34,.23),(-.34,.27,.185),
             (-.29,.23,.15),(-.20,.195,.13),(-.09,.15,.10),(.10,.10,.06),(.22,.08,.05)]
    b.shell(profile,48,.085,0)
    b.ellipsoid((0,.14,-.01),(.17,.115,.12),1,24,12,.06)
    # Separate U-shaped mandibles: stepped outer jaw, blood-stained gums and hooked teeth.
    for sign in (-1,1):
        cs=[];rs=[]
        for i in range(19):
            t=i/18;a=math.pi*t
            cs.append((-.335*math.cos(a),-.32-.10*math.sin(a),sign*(.065+.165*math.sin(a))))
            rs.append(.047+.021*math.sin(a))
        b.tube(cs,rs,16,1,.78,.08)
        for i in range(9):
            x=-.275+i*.55/8;h=math.sqrt(max(.05,1-(x/.34)**2))
            z=sign*(.08+.15*h);y=-.325-.095*h
            l=.065+.067*h+.018*math.sin(i*2.7+sign)
            b.bezier([(x,y,z),(x*.95,y-.056,z-sign*l*.22),(x*.88,y-.070,z-sign*l*.67),
                      (x*.74,y-.035,z-sign*l)],.025+.008*h,.0035,8,10,2,.75,.70,.05)
    # Two opposed appendage pairs, long claw blades, reinforced segmented knuckles.
    for side in (-1,1):
        for j in range(2):
            z=.11-j*.24
            b.bezier([(side*.29,.12,z),(side*.46,.08,z+.04),(side*.54,-.055,z+.02),(side*.53,-.23,z-.04)],.075,.026,12,12,0,.7,.76,.10)
            b.bezier([(side*.53,-.22,z-.04),(side*.53,-.37,z-.07),(side*.38,-.50,z-.01),(side*.31,-.42,z+.01)],.046,.0035,13,12,2,.8,.58,.06)
        # Cheek tendons and overhanging horns obscure any ball-like silhouette.
        b.bezier([(side*.17,.18,.18),(side*.37,.03,.35),(side*.42,-.22,.31),(side*.31,-.34,.23)],.056,.009,12,12,0,.7,.70,.12)
        for j in range(3):
            b.bezier([(side*.22,.20-j*.08,.14),(side*.37,.12-j*.07,.15),(side*.35,-.1-j*.07,.05),(side*.29,-.19-j*.055,-.05)],.021,.008,8,8,1,.7,.65)
        # Restrained ember seam: visible in darkness but not a bright facial orb.
        b.bezier([(side*.22,-.28,.20),(side*.194,-.317,.198),(side*.16,-.33,.176),(side*.129,-.33,.172)],.011,.005,7,8,3,.8,.50)
    return b

def oracle():
    b=Builder()
    # Long asymmetric cephalopod mantle, recessed oracular face, hung skeletal crown.
    # Not a sphere with tentacles attached: layered tapered organic plates.
    b.shell([(.47,.13,.16),(.38,.25,.32),(.25,.36,.45),(.12,.40,.54),
             (-.04,.37,.53),(-.20,.31,.48),(-.30,.26,.36),(-.31,.20,.27),(-.18,.16,.22),(.08,.14,.18),(.29,.11,.14)],48,.13,0)
    b.ellipsoid((0,.01,-.05),(.26,.26,.43),1,28,16,.07)
    # One deep hooded narrow eye, dark pupil and delicate amber slit, not a luminous dome.
    b.torus((0,-.31,.20),.153,.125,.035,0,40,12,.17)
    b.ellipsoid((0,-.328,.20),(.126,.047,.094),1,28,12)
    b.bezier([(-.066,-.369,.20),(-.031,-.378,.217),(.025,-.378,.217),(.066,-.369,.20)],.014,.011,11,10,3,.8,.65)
    # Broken crown with a forward hood/shield and swept ridges atop the mantle.
    for i in range(5):
        d=(i-2)/2.;x=.23*d;z=.39+.09*(1-abs(d))
        b.bezier([(x,.10,z),(x*1.65,.16,.71),(x*1.8,-.025,.93),(x*1.05,-.27,.77+.13*(1-abs(d)))],.061,.006,13,12,2,.75,.64,.12)
    for side in (-1,1):
        for j in range(4):
            z=.30-j*.135
            b.bezier([(side*.12,.16,z),(side*.43,.02,z+.07),(side*.41,-.24,z-.045),(side*.23,-.33,z-.11)],.042,.006,12,10,0,.78,.66,.08)
        # Fleshy under-hood tendrils, branching ribs, two front claws.
        for j in range(3):
            x=side*(.10+j*.072)
            b.bezier([(x,-.21,.06),(x*1.18,-.34,-.13),(x*1.52,-.42,-.30),(x*.76,-.48,-.48-j*.07)],.037,.005,14,10,1,.72,.72,.09)
        b.bezier([(side*.28,-.04,-.10),(side*.56,-.1,-.30),(side*.72,-.31,-.56),(side*.58,-.50,-.74)],.073,.008,16,12,2,.6,.72,.06)
    # Long sweeping tentacles intentionally differentiated in phase, direction and length.
    for i in range(7):
        a=TAU*(i+.48)/7;dx,dy=math.cos(a),math.sin(a)
        k=1 if i%2 else -1
        b.bezier([(.22*dx,.19*dy,-.18),(.47*dx-.20*k*dy,.45*dy+.14*k*dx,-.39),
                  (.90*dx+.15*k*dy,.62*dy-.11*k*dx,-.77),(.66*dx-.12*k*dy,.53*dy+.11*k*dx,-.96+.12*math.cos(i*1.7))],.086,.005,20,12,1,.67,.82,.16)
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
for name,fn in [('Maw',maw),('Oracle',oracle)]:
    b=fn();ob=b.normalized_mesh(name,material(name));report[name]=export(ob,name,b.components);objects.append(ob)
for i,o in enumerate(objects):o.location=(i*2.15-.95,0,0)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'OrganicThreats.blend'),compress=True)
(OUT/'report.json').write_text(json.dumps(report,indent=2)+'\n')
if a.preview:
    def light(name,loc,energy,color,size):
        d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.color=color;d.shape='DISK';d.size=size;o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);o.location=loc;o.rotation_euler=(-o.location).to_track_quat('-Z','Y').to_euler()
    light('Warm rim',(-3,1,3),600,(1,.45,.18),2.6);light('Cold rim',(3,1,2),750,(.24,.82,1),2.5);light('Soft front',(-.4,-5,2.1),410,(.78,.85,1),3.7)
    camera_data=bpy.data.cameras.new('Studio');camera=bpy.data.objects.new('Studio',camera_data);bpy.context.collection.objects.link(camera);camera.location=(.35,-7,.9);camera.rotation_euler=(Vector((.12,0,.04))-camera.location).to_track_quat('-Z','Y').to_euler();camera_data.type='ORTHO';camera_data.ortho_scale=4.2
    scene=bpy.context.scene;scene.camera=camera;scene.render.engine='CYCLES';scene.cycles.samples=48;scene.cycles.use_denoising=False;scene.render.resolution_x=1440;scene.render.resolution_y=900;scene.render.resolution_percentage=100
    scene.world.use_nodes=True;scene.world.node_tree.nodes.get('Background').inputs['Color'].default_value=(.025,.032,.045,1);scene.world.node_tree.nodes.get('Background').inputs['Strength'].default_value=.22
    scene.view_settings.view_transform='AgX';scene.render.image_settings.file_format='PNG';scene.render.filepath=a.preview;bpy.ops.render.render(write_still=True)
print('BLENDER ORGANIC THREATS PASS')
