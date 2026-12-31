"""Original Gothic cathedral hanging decor; Blender 4.3.2, no external assets.
blender -b -t 6 --python UnrealPrototype/Tools/author-gothic-decor.py -- --root . --preview /tmp/gothic-decor.png
"""
import argparse,sys,math,struct,hashlib,json
from pathlib import Path
from collections import Counter
import bpy,bmesh,numpy as np
from mathutils import Vector
p=argparse.ArgumentParser();p.add_argument('--root',default='.');p.add_argument('--preview',default='')
a=p.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
OUT=Path(a.root).resolve()/'UnrealPrototype/SourceAssets/GothicDecor'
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

def material(name):
    """Four atlas regions: hammered black iron, bronze trim, soot, red damask."""
    N=1024
    v,u=np.mgrid[0:N,0:N]/float(N)
    r=np.minimum(3,(v*4).astype(int));q=(v*4)%1
    scratch=np.maximum(0,np.cos(TAU*(23*u-1.6*q+.045*np.sin(TAU*(5*u+q)))))**34
    oxid=np.clip(.5+.18*np.sin(TAU*(9*u+3*q))+.17*np.cos(TAU*(7*u-13*q)),0,1)
    dents=np.sin(TAU*(40*u+13*q))*np.sin(TAU*(17*u-41*q))
    grain=.025*np.sin(TAU*(89*u+47*q))+.022*np.cos(TAU*(53*u-33*q))
    dark=np.clip(.52*scratch+.29*oxid+.12*np.maximum(0,dents),0,.8)
    shade=np.array([[.18,.19,.20],[.40,.26,.12],[.095,.071,.045],[.34,.043,.058]])
    c=shade[r]*(1+grain[...,None]*2.2)
    c*=1-dark[...,None]*np.choose(r,[.54,.48,.61,.48])[...,None]
    # Original embroidered sigil, double border, asymmetric weave stains. No borrowed design.
    uu=(u-.5)/.43;vv=(q-.46)/.34
    lam=np.abs(uu)+np.abs(vv)
    ring=np.exp(-((lam-.78)/.035)**2)
    eye=np.exp(-((np.hypot(uu,vv*1.65)-.36)/.035)**2)
    pupil=np.exp(-((uu/.07)**2+(vv/.18)**2))
    rays=np.maximum(0,np.cos(TAU*8*np.arctan2(vv,uu)/TAU))**18*np.exp(-((lam-.54)/.12)**2)
    border=(np.exp(-((u-.078)/.012)**2)+np.exp(-((u-.922)/.012)**2)+np.exp(-((q-.10)/.009)**2)+np.exp(-((q-.90)/.009)**2))
    emblem=np.clip(ring+eye+pupil*.5+rays*.6+border*.85,0,1)*(r==3)
    weave=.045*np.sin(TAU*112*u)*np.cos(TAU*112*q)
    c+=(r==3)[...,None]*weave[...,None]*np.array([.30,.06,.045])
    c=c*(1-emblem[...,None]*.88)+np.array([.55,.36,.13])*emblem[...,None]*.88
    relief=.07*dents-.12*scratch+.17*grain+emblem*.07+(r==3)*weave*.35
    a=image(name+'Albedo.jpg',c,'JPEG','sRGB')
    h=relief[::2,::2];dx=(np.roll(h,-1,1)-np.roll(h,1,1))*1.6;dy=np.gradient(h,axis=0)*1.6
    n=np.stack((-dx,-dy,np.ones_like(h)),axis=2);n/=np.linalg.norm(n,axis=2)[...,None]
    nm=image(name+'Normal.png',n*.5+.5,'PNG','Non-Color')
    metallic=np.clip(np.choose(r,[.86,.68,.04,.018])-.18*dark,0,1)[::2,::2]
    ao=np.clip(1-.50*dark,.45,1)[::2,::2]
    smooth=np.clip(np.choose(r,[.49,.53,.27,.25])-.15*dark,.13,.63)[::2,::2]
    packed=image(name+'Packed.png',np.stack((metallic,ao,np.zeros_like(ao),smooth),2),'PNG','Non-Color')
    m=bpy.data.materials.new(name+' forged and embroidered atlas');m.use_nodes=True
    nt=m.node_tree;bs=nt.nodes.get('Principled BSDF')
    tex=nt.nodes.new('ShaderNodeTexImage');tex.image=a;nt.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
    tex=nt.nodes.new('ShaderNodeTexImage');tex.image=nm;nn=nt.nodes.new('ShaderNodeNormalMap');nn.inputs['Strength'].default_value=.65;nt.links.new(tex.outputs['Color'],nn.inputs['Color']);nt.links.new(nn.outputs['Normal'],bs.inputs['Normal'])
    tex=nt.nodes.new('ShaderNodeTexImage');tex.image=packed;sp=nt.nodes.new('ShaderNodeSeparateColor');nt.links.new(tex.outputs['Color'],sp.inputs['Color']);nt.links.new(sp.outputs['Red'],bs.inputs['Metallic'])
    inv=nt.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;nt.links.new(tex.outputs['Alpha'],inv.inputs[1]);nt.links.new(inv.outputs[0],bs.inputs['Roughness'])
    return m

def ring_link(b,center,rx,rz,radius,angle,region=0,sides=16,cross=6):
    rows=[];ca,sa=math.cos(angle),math.sin(angle)
    for j in range(sides):
        a=TAU*j/sides;row=[]
        for i in range(cross):
            q=TAU*i/cross;d=(rx+radius*math.cos(q))*math.cos(a);out=radius*math.sin(q)
            row.append(b.vert((center[0]+ca*d-sa*out,center[1]+sa*d+ca*out,center[2]+(rz+radius*math.cos(q))*math.sin(a))))
        rows.append(row)
    b.rings(rows,region,True)

def lathe(b,profile,region,sides=40,flute=.03):
    rows=[]
    for j,(radius,z) in enumerate(profile):
        rows.append([b.vert((radius*(1+flute*math.cos(TAU*8*i/sides))*math.cos(TAU*i/sides),radius*(1+flute*math.cos(TAU*8*i/sides))*math.sin(TAU*i/sides),z)) for i in range(sides)])
    b.rings(rows,region,True)

def censer():
    b=Builder()
    # Single top pivot, interlocking true 3D closed links descend from the stone.
    for i in range(20):
        ring_link(b,(0,0,-.165-i*.25),.095,.166,.024,(i%2)*math.pi/2,0)
    ring_link(b,(0,0,-5.12),.15,.16,.033,math.pi/4,1,24,10)
    # Pear-shaped covered vessel with an actual hollow perforated cage, ornamented brass ribs.
    z=-5.7
    lathe(b,[(.40,z+.00),(.39,z-.11),(.36,z-.23),(.25,z-.37),(.11,z-.43),(.05,z-.43),(.08,z-.34),(.21,z-.30),(.32,z-.17),(.35,z-.06),(.35,z+.00)],0,40,.055)
    # Lid, bands and base medallion. Real curved rim geometry, non-neon furnace interior.
    lathe(b,[(.065,z+.43),(.12,z+.47),(.20,z+.45),(.28,z+.38),(.33,z+.29),(.28,z+.25),(.245,z+.31),(.16,z+.37),(.065,z+.39)],1,40,.035)
    lathe(b,[(.07,z-.40),(.15,z-.41),(.23,z-.35),(.25,z-.31),(.22,z-.29),(.15,z-.32),(.07,z-.35)],1,40,.03)
    b.ellipsoid((0,0,z-.12),(.23,.23,.20),2,28,16,.035)
    # Pierced appearance is borne by open gaps between actual sculpted exterior ribs.
    for i in range(8):
        a=TAU*i/8;dx,dy=math.cos(a),math.sin(a)
        b.bezier([(.16*dx,.16*dy,z+.39),(.47*dx,.47*dy,z+.20),(.44*dx,.44*dy,z-.18),(.15*dx,.15*dy,z-.40)],.041,.025,12,10,1,.85,.82,.05)
        # pointed ornamental shoulder hook
        b.bezier([(.30*dx,.30*dy,z+.31),(.42*dx,.42*dy,z+.39),(.42*dx,.42*dy,z+.49),(.35*dx,.35*dy,z+.43)],.031,.006,8,8,1,.83,.76)
    b.ellipsoid((0,0,z-.46),(.09,.09,.13),1,24,12)
    return b

def cloth_volume(b,nx=24,nz=32):
    # Closed thickness (not backface-only), nondegenerate UVs. Fixed rest folds,
    # no fake cloth simulation or runtime motion claimed. Swallowtail and uneven edges.
    rows=[]
    for side in (-1,1):
        layer=[]
        for j in range(nz+1):
            row=[];v=j/nz
            for i in range(nx+1):
                u=i/nx;s=2*u-1
                width=1.09*(1-.09*v)
                x=width*s+.035*math.sin(v*9+s*4)*v + .015*math.sin(v*37)*abs(s)**7*v
                length=4.2-.67*(1-abs(s))**2+.10*math.sin(u*math.pi*5)*v
                z=-.82-v*length
                y=.145*math.sin(TAU*(1.6*u+.18*v))*(.2+.8*v)+.045*math.sin(TAU*(3*u-.26*v))*v+side*.013
                row.append(b.vert((x,y,z)))
            layer.append(row)
        rows.append(layer)
    b.components+=1
    for side in range(2):
        layer=rows[side]
        for j in range(nz):
            for i in range(nx):
                uv=[atlas(3,i/nx,1-j/nz),atlas(3,(i+1)/nx,1-j/nz),atlas(3,(i+1)/nx,1-(j+1)/nz),atlas(3,i/nx,1-(j+1)/nz)]
                # Both outward surfaces carry fabric; UV mirrored only on the reverse physical side.
                if side:
                    uv=[atlas(3,1-i/nx,1-j/nz),atlas(3,1-(i+1)/nx,1-j/nz),atlas(3,1-(i+1)/nx,1-(j+1)/nz),atlas(3,1-i/nx,1-(j+1)/nz)]
                b.face([layer[j][i],layer[j][i+1],layer[j+1][i+1],layer[j+1][i]],uv)
    for j in (0,nz):
        for i in range(nx):
            b.face([rows[0][j][i],rows[0][j][i+1],rows[1][j][i+1],rows[1][j][i]],[atlas(3,i/nx,.02),atlas(3,(i+1)/nx,.02),atlas(3,(i+1)/nx,.04),atlas(3,i/nx,.04)])
    for i in (0,nx):
        for j in range(nz):
            b.face([rows[0][j][i],rows[0][j+1][i],rows[1][j+1][i],rows[1][j][i]],[atlas(3,j/nz,.02),atlas(3,(j+1)/nz,.02),atlas(3,(j+1)/nz,.04),atlas(3,j/nz,.04)])

def banner():
    b=Builder()
    ring_link(b,(0,0,-.12),.13,.14,.026,0,0,24,10)
    # Real metal top support and angled straps connect cloth rod to hanging pivot.
    for side in (-1,1):
        b.bezier([(side*.05,0,-.24),(side*.37,0,-.40),(side*.78,0,-.61),(side*1.08,0,-.79)],.026,.026,12,10,0,.8,.82)
        b.ellipsoid((side*1.31,0,-.77),(.09,.07,.07),1,22,12)
        ring_link(b,(side*.86,0,-.83),.065,.070,.019,math.pi/2,1,16,8)
    b.tube([(-1.30,0,-.77),(-1.16,0,-.77),(1.16,0,-.77),(1.30,0,-.77)],[.035,.053,.053,.035],20,0)
    cloth_volume(b)
    return b

def create_object(name,b,mat):
    mesh=bpy.data.meshes.new(name);mesh.from_pydata(b.v,[],b.f);mesh.update();assert not mesh.validate()
    uv=mesh.uv_layers.new(name='Decor atlas')
    for poly,coords in zip(mesh.polygons,b.uv):
        poly.use_smooth=True
        for i,t in zip(poly.loop_indices,coords):uv.data[i].uv=t
    bm=bmesh.new();bm.from_mesh(mesh)
    assert all(e.is_manifold for e in bm.edges),name+' boundary'
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free();mesh.update()
    ob=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(ob);mesh.materials.append(mat);return ob

def export(obj,name,components):
    # RCW1 uses float metres, needed for hanging props exceeding +/-3.2767m.
    m=obj.data;m.calc_loop_triangles();uv=m.uv_layers.active.data;data=[];indices=[];lookup={}
    def xyz(v):return (v.x,v.z,-v.y)
    for tri in m.loop_triangles:
        for i in tri.loops:
            l=m.loops[i];p=xyz(m.vertices[l.vertex_index].co);n=xyz(m.corner_normals[i].vector);u=uv[i].uv
            packed=struct.pack('<8f',*p,*n,*u)
            if packed not in lookup:lookup[packed]=len(data);data.append(packed)
            indices.append(lookup[packed])
    assert len(data)<24000 and len(indices)//3<12000,(name,len(data),len(indices)//3)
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
report={};objects=[];shared=material('CathedralDecor')
for name,fn in [('HangingCenser',censer),('CrimsonBanner',banner)]:
    b=fn();ob=create_object(name,b,shared);report[name]=export(ob,name,b.components);objects.append(ob)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'GothicDecor.blend'),compress=True)
(OUT/'report.json').write_text(json.dumps(report,indent=2)+'\n')
if a.preview:
    for ob,x in zip(objects,(-1.4,1.35)):ob.location.x=x
    def light(name,loc,energy,color,size):
        d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.color=color;d.shape='DISK';d.size=size;o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);o.location=loc;o.rotation_euler=(Vector((0,0,-3.4))-o.location).to_track_quat('-Z','Y').to_euler()
    light('Warm rim',(-5,2,-1),1400,(1,.55,.31),5);light('Cold rim',(5,2,1),1200,(.58,.72,1),5);light('Soft front',(-.4,-5,1.1),1250,(.85,.88,1),4.7)
    camera_data=bpy.data.cameras.new('Studio');camera=bpy.data.objects.new('Studio',camera_data);bpy.context.collection.objects.link(camera);camera.location=(.2,-12,-2.8);camera.rotation_euler=(Vector((0,0,-3.15))-camera.location).to_track_quat('-Z','Y').to_euler();camera_data.type='ORTHO';camera_data.ortho_scale=7.4
    scene=bpy.context.scene;scene.camera=camera;scene.render.engine='CYCLES';scene.cycles.samples=48;scene.cycles.use_denoising=False;scene.render.resolution_x=1140;scene.render.resolution_y=1140;scene.render.resolution_percentage=100
    scene.world.use_nodes=True;scene.world.node_tree.nodes.get('Background').inputs['Color'].default_value=(.025,.032,.045,1);scene.world.node_tree.nodes.get('Background').inputs['Strength'].default_value=.20
    scene.view_settings.view_transform='AgX';scene.render.image_settings.file_format='PNG';scene.render.filepath=a.preview;bpy.ops.render.render(write_still=True)
print('BLENDER GOTHIC DECOR PASS')
