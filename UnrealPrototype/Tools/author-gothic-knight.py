"""Original Gothic Knight: the Hollow Penitent, sculpted armor anatomy; Blender 4.3.2.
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
    palette=np.array([[.14,.175,.185],[.25,.18,.12],[.42,.39,.33],[.14,.034,.027]])
    light=np.array([[.35,.39,.41],[.49,.34,.19],[.62,.56,.45],[.28,.065,.042]])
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
    def plate(self,profile,region,sides=20,ridge=.09):
        """Closed tapered armor loft: horizontal profiles, angular central keel.
        No spheres; variable section widths form sculpted iron and bone plates.
        Profile entries are (height, lateral centre, depth centre, half-width, half-depth).
        """
        rows=[]
        for j,(z,cx,cy,rx,ry) in enumerate(profile):
            row=[]
            for i in range(sides):
                a=TAU*i/sides
                # Narrow raised ridges on broad planes, with a more angular front keel.
                ca,sa=math.cos(a),math.sin(a)
                f=1+ridge*(.65*math.cos(4*a)+.35*math.cos(8*a+.15*j))
                keel=.11*ry*max(0.,-sa)**7
                row.append(self.vert((cx+rx*ca*f,cy+ry*sa*f-keel,z)))
            rows.append(row)
        self.rings(rows,region)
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
    # Hollow Penitent. Asymmetric, angular iron over exposed ribs/bone. The
    # broad original envelope is retained by normalized_mesh; the centre profile
    # is intentionally narrow so the negative spaces read at arena distances.
    b=Builder()
    # Rib cage and tapered waist: overlapping sculpted planes, not round joints.
    b.plate([(-.46,0,.045,.13,.15),(-.28,0,.045,.18,.18),(-.07,0,.035,.28,.22),(.19,0,.02,.37,.25),(.34,0,.035,.30,.19),(.40,0,.055,.17,.13)],0,28,.14)
    b.plate([(-.63,0,.03,.16,.13),(-.51,0,.04,.26,.19),(-.38,0,.05,.22,.15),(-.29,0,.05,.15,.13)],1,20,.14)
    b.plate([(-.43,0,-.17,.085,.045),(-.18,0,-.25,.087,.055),(.11,0,-.32,.08,.063),(.29,0,-.36,.055,.045),(.38,0,-.34,.021,.022)],2,16,.22)
    # Forward upper sternum weak-point aperture (dark red, no emissive texture).
    # It reaches in front of the ribs so the unchanged runtime weak-point sits
    # at an authored narrow recess rather than a floating round gem.
    b.plate([(.19,0,-.403,.026,.012),(.27,0,-.418,.077,.022),(.38,0,-.426,.034,.015),(.43,0,-.400,.009,.009)],3,16,.15)
    for side in (-1,1):
        for j in range(5):
            z=.26-j*.105
            b.bezier([(side*.045,-.296,z-.075),(side*.15,-.34,z+.015),(side*(.29-.021*j),-.25,z+.043),(side*(.36-.028*j),-.10,z+.002)],.044-.003*j,.009,12,12,2,.8,.69,.08)
        # Tattered hanging armor splints; preserve negative space between legs.
        b.plate([(-.88,side*.26,.08,.027,.035),(-.64,side*.25,.055,.087,.066),(-.40,side*.29,.035,.115,.106),(-.31,side*.24,.06,.073,.064)],0,20,.18)
    # Narrow wedge helm, sharpened brow with two small non-emissive sockets.
    b.plate([(.31,0,-.018,.071,.092),(.40,0,-.045,.112,.129),(.50,0,-.055,.16,.145),(.62,0,-.03,.185,.144),(.72,0,.005,.12,.105),(.81,0,.035,.056,.052)],0,24,.13)
    # Dark iron mask, with narrow irregular bone fangs below the visor instead
    # of a broad cream faceplate. The left seam is chipped and uneven.
    b.plate([(.35,0,-.197,.025,.033),(.45,0,-.241,.064,.047),(.57,0,-.25,.098,.039),(.68,0,-.177,.065,.033)],0,20,.18)
    for side in (-1,1):
        for j in range(3):
            x=side*(.018+j*.024);z=.45+.012*j
            b.bezier([(x,-.275,z+.024),(x,-.29,z),(x+side*.008,-.287,z-.029),(x+side*.008,-.263,z-.044-(.012 if side<0 else 0))],.014,.005,7,9,2,.75,.66,.07)
    b.bezier([(-.085,-.235,.615),(-.057,-.271,.56),(-.072,-.276,.49),(-.034,-.268,.43)],.015,.007,11,10,1,.75,.68,.04)
    # Tight, slanted black-red eye seams, no ivory hemisphere or painted glow.
    for side in (-1,1):
        b.bezier([(side*.032,-.288,.585),(side*.073,-.293,.604),(side*.127,-.265,.622),(side*.153,-.204,.625)],.015,.009,9,10,3,.8,.68,.02)
        b.bezier([(side*.025,-.278,.622),(side*.081,-.267,.652),(side*.144,-.202,.678),(side*.159,-.10,.66)],.025,.012,10,10,0,.75,.70,.03)
    # Jagged offset horn splinters: asymmetry beats a symmetrical toy crown.
    b.bezier([(-.115,.01,.66),(-.21,.06,.78),(-.38,.13,.95),(-.43,.035,.92)],.066,.007,16,12,2,.72,.74,.12)
    b.bezier([(.12,.03,.65),(.20,.15,.76),(.25,.20,.87),(.19,.16,.88)],.057,.006,14,12,0,.76,.76,.10)
    b.bezier([(0,.118,.63),(-.07,.20,.77),(.06,.26,.88),(.035,.23,.91)],.040,.006,10,10,1,.85,.66,.08)
    # Pauldrons have angular hooked silhouettes, not ellipsoidal shoulder balls.
    for side in (-1,1):
        wide=.27 if side<0 else .19
        b.plate([(.03,side*.43,.05,.10,.10),(.16,side*.49,.04,wide,.19),(.29,side*.48,.055,wide*.90,.17),(.40,side*.42,.08,.11,.08)],0,24,.18)
        for j in range(3):
            x=side*(.41+j*.065);z=.23-j*.065
            b.bezier([(side*.28,-.11,z),(x,-.23,z+.13),(side*(.73+.065*j),-.12,z+.075),(side*(.79+.045*j),.10,z-.08)],.061-.007*j,.012,12,12,1,.78,.62,.06)
        # Long angular forearm and exposed bone tendon. Left hangs longer, with a
        # cruel hook made from existing organic sweep geometry (not a weapon prefab).
        elbow=side*(.70 if side<0 else .60);hand=side*(.81 if side<0 else .71)
        b.bezier([(side*.49,.075,.09),(side*.61,.045,-.14),(elbow,.02,-.25),(elbow,-.025,-.34)],.095,.055,14,14,0,.9,.70,.09)
        b.plate([(-.66 if side<0 else -.54,hand,-.10,.055,.065),(-.51,hand,-.07,.105,.104),(-.37,elbow,-.015,.12,.13),(-.24,elbow,.04,.067,.067)],0,20,.19)
        b.bezier([(side*.52,-.13,.05),(side*.65,-.18,-.21),(hand,-.20,-.41),(hand,-.18,-.55)],.035,.010,13,10,2,.7,.70,.05)
        for j in range(3):
            z=(-.63 if side<0 else -.55)-j*.040
            b.bezier([(hand+side*.045,-.15,z+.035),(hand+side*(.075+.05*j),-.18,z-.05),(hand+side*(.09+.05*j),-.13,z-.13),(hand+side*(.045+.045*j),-.07,z-.16)],.030,.006,10,10,2,.76,.65,.06)
        # Tapered greaves with protruding knee barbs and a skeletal foot profile.
        xx=side*(.17 if side<0 else .20)
        b.plate([(-.79,xx,.045,.072,.077),(-.58,xx,.025,.117,.13),(-.44,side*.18,.03,.13,.135),(-.30,side*.16,.05,.085,.092)],0,20,.17)
        b.plate([(-1.04,xx,-.02,.067,.079),(-.88,xx,-.015,.105,.105),(-.72,xx,.018,.12,.135),(-.62,xx,.045,.073,.069)],0,20,.16)
        b.bezier([(xx,-.17,-.65),(xx+side*.05,-.225,-.70),(xx,-.21,-.78),(xx,-.18,-.99)],.037,.008,13,10,2,.8,.75,.05)
        b.plate([(-1.11,xx,-.14,.115,.20),(-1.04,xx,-.135,.121,.22),(-.98,xx,-.065,.085,.12)],0,20,.12)
        for j in range(2):
            x=xx+side*(.04+j*.055)
            b.bezier([(x,-.23,-1.052),(x,-.30,-1.069),(x,-.335,-1.073),(x,-.33,-1.093)],.019,.005,7,9,2,.8,.65)
    # Jagged asymmetric spine, broken back-banners sculpted as iron spines.
    for j in range(5):
        z=.31-j*.155
        b.bezier([(0,.18,z),(0,.31,z+.042),(.065 if j%2 else -.045,.43,z+.075),(.025,.485,z+.14)],.042,.006,10,12,2,.72,.75,.06)
    b.bezier([(-.18,.16,.23),(-.30,.31,.16),(-.34,.40,-.28),(-.27,.28,-.68)],.053,.009,15,12,1,.72,.70,.05)
    b.bezier([(.20,.15,.21),(.31,.28,.05),(.39,.30,-.20),(.29,.25,-.54)],.048,.008,13,12,1,.72,.70,.05)
    # Single thin iron collar and jagged chest frame (no decorative orb/disc).
    b.bezier([(-.12,-.33,.26),(-.16,-.37,.32),(-.08,-.42,.41),(-.02,-.425,.39)],.024,.007,8,10,0,.8,.65,.02)
    b.bezier([(.12,-.33,.26),(.16,-.37,.32),(.08,-.42,.41),(.02,-.425,.39)],.024,.007,8,10,0,.8,.65,.02)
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
