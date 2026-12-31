"""Original supernatural first-person censer and grimoire models, Blender 4.3.2.
No external assets or real weapon mechanisms. Uses existing RCW1 geometry conventions.
"""
import argparse,sys,math,struct,hashlib,json
from pathlib import Path
from collections import Counter
import bpy,bmesh,numpy as np
from mathutils import Vector
p=argparse.ArgumentParser();p.add_argument('--root',default='.');p.add_argument('--preview',default='')
a=p.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
OUT=Path(a.root).resolve()/'UnrealPrototype/SourceAssets/ExpandedFocus'
OUT.mkdir(parents=True,exist_ok=True)
TAU=math.tau
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
# Exact old glTF envelope mapped to Blender (x, depth, up), retaining original scaling/pivot.
# Atlas rows: shell / flesh / bone / luminous organ. Guard padding avoids cross-region bilinear bleed.
def atlas(region,u,v):return (.015+.97*u,(region+.065+.87*v)/6)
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
    bad=[(e,n,dirs[e]) for e,n in edges.items() if n!=2 or dirs[e]!=0]
    if bad: print('bad edges',name,len(bad),bad[:12],flush=True)
    assert not bad,name+' exported individual watertight geometry'
    assert volume>0
    file=OUT/(name+'.bytes');file.write_bytes(struct.pack('<4sII',b'RCW1',len(data),len(indices))+b''.join(data)+struct.pack('<'+'H'*len(indices),*indices))
    bounds=[[float(values[:,i].min()),float(values[:,i].max())] for i in range(3)]
    result=dict(vertices=len(data),triangles=len(indices)//3,closed_edges=len(edges),components=components,volume=round(float(volume),6),unityBounds=bounds,sha256=hashlib.sha256(file.read_bytes()).hexdigest())
    print(name,result,flush=True);return result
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


def material():
    # 6 deliberately distinct horizontal atlas lanes: iron, bronze, patinated
    # bone/paper, leather, ember cracks, violet glyphs. All from original maths.
    N=1024
    v,u=np.mgrid[0:N,0:N]/float(N)
    q=v*6%1;r=np.minimum(5,(v*6).astype(int))
    rng=np.random.default_rng(9541)
    fine=rng.normal(0,.026,(N,N))
    broad=.5+.24*np.sin(TAU*(4*u+2*q))+.18*np.cos(TAU*(11*u-q*5))
    pitting=.12*np.sin(TAU*(41*u+17*q))*np.cos(TAU*(21*q-31*u))
    leather=.06*np.sin(TAU*(85*u+23*q))+.04*np.cos(TAU*(116*q-55*u))
    pages=.04*np.cos(TAU*(q*103+.2*np.sin(u*19)))+.025*np.sin(TAU*u*18)
    crack=np.exp(-((np.sin(TAU*(4*u+.57*q+.09*np.sin(q*15))))/.10)**2)
    cross=np.exp(-((np.cos(TAU*(5*q+u*.44+.12*np.sin(u*23))))/.09)**2)
    vein=np.clip(crack+.45*cross,0,1)
    glyph=np.exp(-((np.abs(2*u-1)+np.abs(2*q-1)-.68)/.07)**2)
    colors=np.array([[.115,.102,.093],[.40,.26,.12],[.59,.48,.34],[.17,.085,.075],[.17,.07,.035],[.14,.073,.22]])[r]
    colors*=1+2*fine[...,None]+pitting[...,None]-.20*broad[...,None]
    colors+=(r==1)[...,None]*broad[...,None]*np.array([.02,.08,.04])
    colors+=(r==2)[...,None]*pages[...,None]*np.array([1.,.75,.45])
    colors+=(r==3)[...,None]*leather[...,None]
    colors+=(r==4)[...,None]*vein[...,None]*np.array([.74,.19,.015])
    colors+=(r==5)[...,None]*glyph[...,None]*np.array([.42,.19,.65])
    relief=pitting*.045+fine*.08+(r==3)*leather*.1+(r==2)*pages*.1-(r==4)*vein*.07+(r==5)*glyph*.05
    gy,gx=np.gradient(relief);normal=np.stack((-gx*9,-gy*9,np.ones_like(relief)),axis=2);normal/=np.linalg.norm(normal,axis=2)[...,None]
    ao=np.clip(.92-relief*2, .75,1)
    met=np.array([.72,.66,.08,.035,.04,.22])[r]
    rough=np.clip(np.array([.73,.65,.82,.86,.92,.61])[r]+pitting*.4,.5,.98)
    packed=np.stack((met,ao,np.zeros_like(met),1-rough),axis=2)
    emission=(r==4)[...,None]*vein[...,None]*np.array([.88,.17,.018])+(r==5)[...,None]*glyph[...,None]*np.array([.18,.065,.37])
    ab=image('FocusExpandedAlbedo.jpg',colors,'JPEG','sRGB')
    nm=image('FocusExpandedNormal.png',normal*.5+.5,'PNG','Non-Color')
    pm=image('FocusExpandedPacked.png',packed,'PNG','Non-Color')
    em=image('FocusExpandedEmission.png',emission,'PNG','sRGB')
    mat=bpy.data.materials.new('New relics • iron leather coal / PBR atlas');mat.use_nodes=True
    nt=mat.node_tree;bs=nt.nodes.get('Principled BSDF')
    def tex(im):
        node=nt.nodes.new('ShaderNodeTexImage');node.image=im;return node
    nt.links.new(tex(ab).outputs['Color'],bs.inputs['Base Color'])
    normal=nt.nodes.new('ShaderNodeNormalMap');normal.inputs['Strength'].default_value=.65;nt.links.new(tex(nm).outputs['Color'],normal.inputs['Color']);nt.links.new(normal.outputs['Normal'],bs.inputs['Normal'])
    t=tex(pm);sep=nt.nodes.new('ShaderNodeSeparateColor');nt.links.new(t.outputs['Color'],sep.inputs['Color']);nt.links.new(sep.outputs['Red'],bs.inputs['Metallic'])
    inv=nt.nodes.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;nt.links.new(t.outputs['Alpha'],inv.inputs[1]);nt.links.new(inv.outputs[0],bs.inputs['Roughness'])
    nt.links.new(tex(em).outputs['Color'],bs.inputs['Emission Color']);bs.inputs['Emission Strength'].default_value=1
    return mat

def censer():
    b=Builder()
    # Open, visibly perforated octagonal lantern. Hollow lattice above solid
    # brazier, not a solid ball. Eight individually forged ribs around coals.
    b.tube([(0,0,-.76),(0,0,-.68),(0,0,-.58),(0,0,-.43)],
           [.10,.25,.43,.48],32,0,1,.05)
    for z,rad,w in [(-.44,.45,.037),(-.32,.46,.021),(.32,.33,.028),(.41,.30,.043),(.51,.20,.028)]:
        ring(b,(0,0,z),rad,rad,w,1,'z',36,8,.065)
    # cage ribs from lower bowl arching towards roof; clear view between.
    for i in range(8):
        a=TAU*(i+.07)/8;u=Vector((math.cos(a),math.sin(a),0));z=Vector((0,0,1))
        b.bezier([u*.43-z*.42,u*.63-z*.21,u*.53+z*.17,u*.27+z*.43],.048,.035,12,10,0,.8,.58,.08)
        b.bezier([u*.43-z*.32,u*.47-z*.14,u*.43+z*.10,u*.29+z*.40],.019,.012,10,8,1,.8,.66,.03)
        b.ellipsoid(tuple(u*.45-z*.40),(.046,.046,.048),1,12,6,.04)
        # bronze openwork braces/pointed window arches
        t=Vector((-math.sin(a),math.cos(a),0))
        b.bezier([u*.45+t*.11-z*.32,u*.48+t*.33-z*.05,u*.40+t*.24+z*.25,u*.30+t*.04+z*.36],.021,.014,10,8,1,.8,.75,.03)
    b.tube([(0,0,.405),(0,0,.50),(0,0,.56),(0,0,.64)], [.27,.20,.09,.045],32,0,1,.07)
    b.ellipsoid((0,0,-.17),(.265,.26,.31),4,28,12,.30)
    for i in range(5):
        a=TAU*i/5
        b.ellipsoid((.13*math.cos(a),.13*math.sin(a),-.31),(.105,.092,.14),4,12,7,.27)
    # Four freely hanging interlocked alternating orientations. Everything
    # decorative, static geometry; no physical simulation or weapon function.
    for i in range(4):
        axis='x' if i%2 else 'y'
        ring(b,(0,0,.66+i*.115),.073,.106,.019,0,axis,24,8,.03)
    ring(b,(0,0,1.14),.14,.095,.028,1,'x',32,10,.03)
    return b

def box(b,center,x,z,depth,bevel,region):
    # A true closed chamfered rectangular solid, with front/back raised central
    # surfaces. Coordinate plane x/z, extrusion y. All UV faces nondegenerate.
    rows=[]
    for y,k in [(-depth*.5,.92),(-depth*.5+bevel,1),(depth*.5-bevel,1),(depth*.5,.92)]:
        a=x*k;h=z*k;s=min(bevel,.24*a,.24*h)
        shape=[(-a+s,-h),(a-s,-h),(a,-h+s),(a,h-s),(a-s,h),(-a+s,h),(-a,h-s),(-a,-h+s)]
        rows.append([b.vert((center[0]+px,center[1]+y,center[2]+pz)) for px,pz in shape])
    b.rings(rows,region)

def book():
    b=Builder()
    # Closed, offset thick book with visible paper signatures and independent
    # covers. The large readable silhouette is unlike a ball, staff or star.
    box(b,(0,0,0),.43,.67,.29,.035,2)
    box(b,(-.025,-.18,.00),.50,.73,.11,.027,3)
    box(b,(-.025,.18,.00),.50,.73,.11,.027,3)
    # Heavy rolled leather spine + ridged bronze bands; page-edge grooves.
    b.tube([(-.48,0,-.63),(-.48,0,-.47),(-.48,0,-.17),(-.48,0,.17),(-.48,0,.47),(-.48,0,.63)],[.108,.118,.123,.123,.118,.108],20,3,.83,.03)
    for z in (-.49,-.18,.18,.49):
        ring(b,(-.48,0,z),.126,.105,.018,1,'z',28,8,.01)
    for z in np.linspace(-.57,.57,13):
        b.tube([(.427,-.125,float(z)),(.44,-.06,float(z)),(.44,.07,float(z)),(.427,.125,float(z))],[.008]*4,8,2,.75)
    # Four bone/bronze corner guards. Raised cover border and central seal
    # consist of actual geometric bars rather than flat texture-only detail.
    decorative_start=(len(b.v),len(b.f),b.components)
    for s in (-1,1):
        for t in (-1,1):
            box(b,(s*.383,-.235,t*.614),.085,.073,.038,.009,1)
            b.bezier([(s*.435,-.246,t*.53),(s*.47,-.244,t*.64),(s*.39,-.247,t*.70),(s*.25,-.241,t*.66)],.018,.013,10,8,2,.7,.62)
    for s in (-1,1):
        b.tube([(s*.34,-.245,-.49),(s*.34,-.245,-.22),(s*.34,-.245,.22),(s*.34,-.245,.49)],[.015]*4,10,1,.78)
        b.tube([(-.29,-.245,s*.55),(0,-.245,s*.55),(.29,-.245,s*.55)],[.015]*3,10,1,.78)
    # Diamond-like occult seal with bone cage and a compact violet inlay.
    for i in range(4):
        a=TAU*(i/4+.125);z0=TAU*((i+1)/4+.125)
        p0=(.23*math.cos(a),-.251,.28*math.sin(a));p1=(.23*math.cos(z0),-.251,.28*math.sin(z0))
        p=(.035*math.cos(a),-.253,.035*math.sin(a))
        b.tube([p0,p1],[.019,.019],12,1,.74)
        b.tube([p,p0],[.011,.011],8,2,.75)
    b.ellipsoid((0,-.262,0),(.066,.032,.105),5,24,12,.09)
    # Matching raised back-cover ornaments: camera-facing side is visible
    # regardless of Unity/glTF handedness and native FPP orientation.
    v0,f0,c0=decorative_start;offset=len(b.v)-v0
    b.v.extend([(x,-y,z) for x,y,z in b.v[v0:]])
    b.f.extend([tuple(i+offset for i in reversed(f)) for f in b.f[f0:]])
    b.uv.extend([tuple(reversed(uv)) for uv in b.uv[f0:]])
    b.components+=b.components-c0
    # Twin heavy ornamental clasps over fore-edge, no real mechanism.
    for z in (-.32,.32):
        b.bezier([(.35,-.24,z),(.56,-.21,z),(.57,.19,z),(.35,.235,z)],.045,.039,16,12,1,.85,.66,.03)
        box(b,(.31,-.27,z),.083,.055,.05,.01,2)
        b.ellipsoid((.31,-.302,z),(.034,.013,.028),1,12,8,.05)
    return b

def separate_touching_components(builder):
    # Blender mesh islands are already closed. Ensure that two decorative
    # islands do not accidentally become joined by a single exactly coincident
    # point at the export's 1e-5 welding tolerance. Shift only affected
    # islands by sub-millimetre amounts along the cover normal.
    graph=[set() for _ in builder.v]
    for face in builder.f:
        for i,j in zip(face,face[1:]+face[:1]):
            graph[i].add(j);graph[j].add(i)
    visited=set();used=set();islands=0;adjusted=0
    key=lambda point:tuple(round(float(x)*1e5) for x in point)
    for i in range(len(builder.v)):
        if i in visited:continue
        todo=[i];visited.add(i);part=[];islands+=1
        while todo:
            q=todo.pop();part.append(q)
            for j in graph[q]:
                if j not in visited:visited.add(j);todo.append(j)
        nudge=0
        while any(key((builder.v[q][0],builder.v[q][1]+nudge,builder.v[q][2])) in used for q in part):
            nudge+=.000071
            assert nudge<.001,'Unexpected extensive island coincidence'
        if nudge:adjusted+=1
        for q in part:
            x,y,z=builder.v[q];builder.v[q]=(x,y+nudge,z);used.add(key(builder.v[q]))
    assert islands==builder.components
    print('Separated accidental single-point island contacts:',adjusted,flush=True)

mat=material();report={}
for name,fn in [('EmberCenser',censer),('VoidGrimoire',book)]:
    builder=fn();separate_touching_components(builder);obj=create_object(name,builder,mat)
    report[name]=export(obj,name,builder.components)
    obj['intent']='Static fictional FPP focus; inactive until runtime integration'
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'ExpandedFocus.blend'),compress=True)
(OUT/'report.json').write_text(json.dumps(report,indent=2)+'\n')
print('BLENDER EXPANDED FOCUS PASS',flush=True)
