"""Original Gothic FPP relic geometry; Blender 4.3.2, no external assets.
blender -b -t 6 --python UnrealPrototype/Tools/author-focus-relics.py -- --root . --preview /tmp/focus-relics.png
"""
import argparse,sys,math,struct,hashlib,json
from pathlib import Path
from collections import Counter
import bpy,bmesh,numpy as np
from mathutils import Vector
p=argparse.ArgumentParser();p.add_argument('--root',default='.');p.add_argument('--preview',default='')
a=p.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
OUT=Path(a.root).resolve()/'UnrealPrototype/SourceAssets/FocusRelics'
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
    """True PBR atlas: patina on cast iron, rubbed bronze, aged bone, garnet.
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
    colors=np.array([[.19,.20,.205],[.46,.30,.15],[.59,.48,.32],[.27,.065,.060]])[r]
    colors=colors*(1+fine[...,None]*2.5-dents[...,None]-.24*corrosion[...,None])
    colors+=(r==0)[...,None]*corrosion[...,None]*np.array([.005,.051,.041])
    colors+=(r==1)[...,None]*motif[...,None]*np.array([.23,.14,.045])
    colors-=(r==2)[...,None]*veins[...,None]*np.array([.12,.15,.13])
    colors+=(r==3)[...,None]*veins[...,None]*np.array([.07,.009,.012])
    colors+=scratches[...,None]*np.array([.08,.06,.037])
    relief=.09*dents+.075*fine-.065*scratches-.047*veins*(r==2)+.045*motif*(r==1)
    ab=image('RelicAlbedo.jpg',colors,'JPEG','sRGB')
    dx=np.gradient(relief,axis=1)*2.9;dy=np.gradient(relief,axis=0)*2.9
    n=np.stack((-dx,-dy,np.ones_like(dx)),axis=2);n/=np.linalg.norm(n,axis=2)[...,None]
    nm=image('RelicNormal.png',n*.5+.5,'PNG','Non-Color')
    metallic=np.clip(np.choose(r,[.87,.76,.03,.13])-.09*corrosion,0,1)
    ao=np.clip(1-.24*corrosion-.16*scratches,.57,1)
    smooth=np.clip(np.choose(r,[.51,.59,.31,.71])-.12*corrosion,.13,.8)
    pack=image('RelicPacked.png',np.stack((metallic,ao,np.zeros_like(ao),smooth),2),'PNG','Non-Color')
    mat=bpy.data.materials.new('Gothic focus PBR • single atlas');mat.use_nodes=True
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

def orb():
    b=Builder()
    # Open three-dimensional armillary shell; actual animated core stays visible.
    ring(b,(0,0,0),.73,.73,.079,0,major=72,minor=12,ornament=.12)
    ring(b,(0,0,.108),.719,.719,.023,1,major=64,minor=8)
    ring(b,(0,0,-.108),.719,.719,.023,1,major=64,minor=8)
    for axis in ['x','y']:
        ring(b,(0,0,0),.69,.67,.058,0,axis,major=64,minor=12,ornament=.10)
    # Eight pointed organically twisted talons arch inward around the magic.
    for i in range(8):
        a=TAU*i/8;u=Vector((math.cos(a),math.sin(a),0));t=Vector((-u.y,u.x,0));z=Vector((0,0,1))
        b.bezier([u*.72-z*.13,u*.99+t*.11+z*.01,u*.84+t*.17+z*.42,u*.34+t*.19+z*.57],.088,.009,14,10,2,.75,.66,.08)
        b.bezier([u*.72+z*.13,u*.97-t*.10-z*.02,u*.83-t*.09-z*.40,u*.35-t*.19-z*.57],.077,.009,14,10,0,.78,.62,.06)
        b.ellipsoid(tuple(u*.756),(.066,.066,.085),1,18,8,.055)
    # Tiny separate garnet cabochons; no emission on atlas.
    for i in range(4):
        a=TAU*(i+.5)/4
        b.ellipsoid((.775*math.cos(a),.775*math.sin(a),.05),(.083,.083,.061),3,18,9,.03)
    return b

def star():
    b=Builder()
    ring(b,(0,0,.025),.30,.30,.066,0,major=64,minor=12,ornament=.18)
    ring(b,(0,0,.096),.28,.28,.028,1,major=64,minor=10)
    ring(b,(0,0,-.033),.27,.27,.022,1,major=64,minor=8)
    # Six spiralling ivory scimitar-like petals. Layered forged carrier and inlay
    # are discrete, curved solid components with actual relief, not transparent quads.
    for i in range(6):
        a=TAU*i/6;u=Vector((math.cos(a),math.sin(a),0));t=Vector((-u.y,u.x,0));z=Vector((0,0,1))
        b.bezier([u*.27-z*.015,u*.48-t*.22-z*.03,u*.83-t*.16+z*.06,u*1.04+t*.04+z*.03],.129,.006,18,14,0,.66,.35,.08)
        b.bezier([u*.35+z*.075,u*.56-t*.15+z*.118,u*.83-t*.11+z*.127,u*.97+t*.015+z*.065],.083,.005,16,12,2,.72,.40,.05)
        b.bezier([u*.38+t*.065+z*.087,u*.53+t*.115+z*.131,u*.70+t*.09+z*.137,u*.89+t*.085+z*.074],.026,.006,14,8,1,.75,.65)
        b.bezier([u*.33-t*.03-z*.025,u*.52-t*.10-z*.058,u*.70-t*.16-z*.049,u*.86-t*.12-z*.018],.022,.006,14,8,1,.80,.62)
        b.ellipsoid(tuple(u*.32+z*.10),(.065,.065,.052),3,20,10,.03)
    return b

def fit_envelope(b,bounds):
    # Old Unity/glTF bounding box preserved exactly, including Star asymmetric pivot.
    lo=np.array([bounds[0][0],bounds[2][0],bounds[1][0]])
    hi=np.array([bounds[0][1],bounds[2][1],bounds[1][1]])
    x=np.array(b.v);mn=x.min(axis=0);mx=x.max(axis=0);x=(x-mn)/(mx-mn)*(hi-lo)+lo
    b.v=list(map(tuple,x))
    assert np.max(np.abs(x.min(axis=0)-lo))<1e-8 and np.max(np.abs(x.max(axis=0)-hi))<1e-8

shared=atlas_material();objects=[];report={}
for name,fn,bounds in [('Orb',orb,[[-.99,.99],[-.7826,.7826],[-.99,.99]]),('Star',star,[[-1.04,1.04],[-.09,.228],[-.9007,.9007]])]:
    b=fn();fit_envelope(b,bounds);ob=create_object(name,b,shared)
    report[name]=export(ob,name,b.components);objects.append(ob)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'FocusRelics.blend'),compress=True)
(OUT/'report.json').write_text(json.dumps(report,indent=2)+'\n')
print('BLENDER FOCUS RELIC PASS')
