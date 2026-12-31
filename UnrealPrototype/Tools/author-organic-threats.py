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
    if name=='Maw':
        palette=np.array([[.23,.155,.095],[.20,.045,.055],[.70,.57,.37],[.83,.19,.035]])
        light=np.array([[.60,.39,.19],[.48,.13,.09],[.94,.83,.57],[1,.64,.12]])
        emitColor=np.array([1.,.26,.045])
    else:
        palette=np.array([[.095,.20,.205],[.055,.10,.12],[.50,.62,.56],[.075,.62,.62]])
        light=np.array([[.27,.48,.42],[.18,.32,.28],[.77,.87,.70],[.25,1,.92]])
        emitColor=np.array([.12,.85,1.])
    c=palette[r]*(1+grain[...,None]*2.4);edge=ridge*(r!=3)*.65;c=c*(1-edge[...,None])+light[r]*edge[...,None]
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
    metallic=np.clip(np.choose(r,[.30,.035,.15,.02])+.12*ridge-.10*dark,0,1)[::2,::2]
    ao=np.clip(1-.50*dark-.16*np.maximum(0,-relief),.42,1)[::2,::2]
    smooth=np.clip(np.choose(r,[.52,.62,.30,.72])+.17*ridge-.19*dark,.16,.88)[::2,::2]
    pm=image(name+'Packed.png',np.stack((metallic,ao,np.zeros_like(ao),smooth),2),'PNG','Non-Color')
    em=image(name+'Emission.png',emitColor[None,None,:]*(glow[::2,::2,None]*.85),'PNG','sRGB')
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
    # Thick closed organic shell: actual deep hollow throat, not a black decal or flat disc.
    profile=[(.28,.11,.08),(.30,.20,.14),(.27,.29,.19),(.20,.36,.25),(.10,.40,.28),(-.01,.42,.29),(-.12,.40,.28),(-.22,.37,.265),(-.29,.34,.24),(-.33,.31,.215),(-.32,.27,.19),(-.28,.235,.155),(-.20,.20,.13),(-.10,.17,.11),(.02,.13,.09),(.15,.10,.07)]
    b.shell(profile,64,.10)
    b.ellipsoid((0,.14,0),(.21,.105,.15),1,32,14,.04)
    b.torus((0,-.31,0),.286,.19,.032,1,64,14,.16)
    b.torus((0,-.27,0),.229,.147,.020,1,56,12,.12)
    # Irregular staggered crown of curved bone teeth. Wide bases, slender hooked tips.
    for i in range(14):
        a=TAU*i/14+.10*math.sin(i*1.7);dx,dz=math.cos(a),math.sin(a)
        rr=.94+.15*math.sin(i*2.7);base=(.282*dx,-.326,.188*dz)
        tip=(.155*dx,-.368,.095*dz)
        b.bezier([base,(.253*dx,-.405,.167*dz),(.195*dx,-.406,.12*dz),tip],.034*rr,.004,9,10,2,.8,.78,.04)
    for i in range(11):
        a=TAU*(i+.48)/11;dx,dz=math.cos(a),math.sin(a)
        b.bezier([(.215*dx,-.225,.133*dz),(.205*dx,-.268,.115*dz),(.155*dx,-.283,.09*dz),(.121*dx,-.256,.065*dz)],.019,.003,6,8,2,.9,.82)
    # 6 sinuous fins/appendages lending a broad crustacean silhouette.
    for i in range(6):
        a=TAU*i/6+math.pi/6;dx,dz=math.cos(a),math.sin(a)
        b.bezier([(.32*dx,.075,.22*dz),(.49*dx,.13,.31*dz),(.54*dx,-.07,.35*dz),(.42*dx,-.22,.27*dz)],.060,.009,14,12,0,.68,.78,.09)
    # Two symmetrical fire nodes above the mouth with sculpted lids.
    for x in (-.22,.22):
        b.ellipsoid((x,-.285,.185),(.058,.034,.044),3,24,12)
        b.torus((x,-.297,.185),.058,.040,.011,2,24,8)
    return b

def oracle():
    b=Builder()
    # Ellipsoidal cephalopod carapace with alternating sculpted lobes.
    b.ellipsoid((0,.06,.10),(.50,.37,.64),0,48,24,.12)
    b.ellipsoid((0,-.21,.06),(.34,.18,.43),1,36,18,.07)
    # One large raised eye socket on the face, wrapped by a mineral-bone corona.
    b.torus((0,-.329,.19),.253,.205,.048,2,48,12,.21)
    b.torus((0,-.368,.19),.205,.162,.024,1,40,10,.08)
    b.ellipsoid((0,-.368,.19),(.201,.090,.155),3,40,16)
    # Dark pupil is a separate inset organ in front, not paint across eye atlas seam.
    b.ellipsoid((0,-.449,.19),(.065,.022,.104),1,24,12)
    # Three smaller luminous eyes along the upper crown.
    for x,z in [(-.29,.445),(0,.55),(.29,.445)]:
        b.ellipsoid((x,-.260,z),(.068,.040,.051),3,22,10)
        b.torus((x,-.275,z),.065,.048,.013,2,24,8)
    # Curved Gothic crown, sweeping inward hook-tips. True curved bevelled ridges.
    for i in range(5):
        d=(i-2)/2.;x=.33*d;z=.42+.10*(1-abs(d))
        b.bezier([(x,.14,z),(x*1.7,.20,.79),(x*1.55,-.03,.96),(x*.87,-.23,.82+.12*(1-abs(d)))],.075,.009,12,12,2,.72,.77,.13)
    # Six flowing lower tentacles, intentionally asymmetric curve phase.
    for i in range(6):
        a=TAU*(i+.5)/6;dx,dy=math.cos(a),math.sin(a)
        b.bezier([(.28*dx,.17*dy,.0),(.52*dx,.30*dy,-.32),(.89*dx,.57*dy,-.54),(.71*dx+.04*math.sin(i*2),.62*dy,-.93+.13*math.cos(i*1.5))],.092,.008,16,12,0,.62,.82,.08)
    # Layered cheek armor, curved spirals with tapered tips.
    for side in (-1,1):
        for j in range(3):
            off=j*.10; b.bezier([(side*.24,.08,.28-off),(side*.46,-.08,.24-off),(side*.51,-.27,.14-off),(side*.35,-.29,-.06-off)],.052,.008,10,10,2,.76,.84,.08)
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
