"""Original Bell Priest & Shatterling silhouette upgrade, Blender 4.3.2.
blender -b -t 4 --python Art/Blender/build_enemy_threats159.py -- --root . --preview /tmp/threats159.png
Maps are original deterministic procedural artwork, not copied from another game.
"""
import argparse, math, sys, struct, json, hashlib, uuid, re
from collections import Counter
from pathlib import Path
import bpy, bmesh, numpy as np
from mathutils import Vector
p=argparse.ArgumentParser();p.add_argument('--root',default='.');p.add_argument('--preview',default='')
a=p.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
ROOT=Path(a.root).resolve();OUT=ROOT/'Assets/Resources/BlenderEnemies';SRC=ROOT/'Art/Blender'
TAU=math.tau
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
SPECS={
    'BellPriest':dict(limit=(.65,.80,.60),budget={'High':1800,'Low':650},base=(.37,.25,.12),edge=(.78,.57,.26),dark=(.065,.047,.075),metal=.61,rough=.42),
    'Shatterling':dict(limit=(.54,.35,.455),budget={'High':1800,'Low':650},base=(.17,.145,.18),edge=(.80,.26,.055),dark=(.022,.014,.025),metal=.32,rough=.36),
}
def meta(file,template):
    source=(OUT/template).read_text()
    guid=uuid.uuid5(uuid.NAMESPACE_URL,'ember-1.59/threats/'+file).hex
    (OUT/(file+'.meta')).write_text(re.sub(r'[ \t]+$','',re.sub(r'^guid: [0-9a-f]{32}$','guid: '+guid,source,flags=re.M),flags=re.M))
def image(name, pixels, fmt, space):
    h,w=pixels.shape[:2];im=bpy.data.images.new(name,w,h,alpha=pixels.shape[2]==4)
    im.colorspace_settings.name=space
    if pixels.shape[2]==3:pixels=np.concatenate((pixels,np.ones((h,w,1))),axis=2)
    im.pixels.foreach_set(np.clip(pixels,0,1).astype(np.float32).flatten())
    im.filepath_raw=str(OUT/name);im.file_format=fmt
    bpy.context.scene.render.image_settings.quality=91;im.save();im.pack()
    return im

def paint(name,s):
    n=512;v,u=np.mgrid[0:n,0:n]/float(n);ang=TAU*u
    noise=.035*np.sin(71*ang+TAU*23*v)*np.sin(37*ang-TAU*15*v)+.025*np.sin(51*ang-TAU*31*v)+.028*np.cos(23*ang+TAU*10*v)
    if name=='BellPriest':
        # Continuous bell fluting, ornamental chased ring, engraved glyph marks.
        flutes=np.maximum(0,np.cos(8*ang))**16
        bands=np.maximum.reduce([np.exp(-((v-k)/.012)**2) for k in (.055,.15,.29,.43,.53)])
        grooves=np.maximum(0,np.cos(8*ang+math.pi))**18
        glyph=np.maximum(0,np.cos(32*ang+2.7*np.sin(v*TAU*17)))**24*np.exp(-((v-.34)/.07)**4)
        wear=np.maximum(0,np.sin(47*ang+TAU*20*v))**26*.13
        inner=np.clip((v-.60)*9,0,1)
        shape=.82+.17*np.cos(8*ang)+noise
        darkmask=np.clip(.48*grooves+.63*inner+.25*glyph,0,.92)
        edge=np.clip(.62*bands+.28*flutes+.38*glyph+wear,0,.72)*(1-inner*.88)
        relief=.17*flutes+.25*bands-.23*grooves-.14*glyph+noise
    else:
        # Six shard-aligned bands and branching fissures; glassy fractured edges.
        x=(u*6)%1; borders=np.exp(-((x-.04)/.034)**2)+np.exp(-((x-.96)/.034)**2)
        ridge=np.maximum(0,np.cos(6*ang+TAU*(2.5*v+.18*np.sin(3*ang))))**26
        vein=np.maximum(0,np.cos(18*ang-TAU*4.1*v+.80*np.sin(6*ang)))**30
        cracks=np.clip(.86*ridge+.55*vein+.72*borders,0,1)
        inner=np.clip((v-.70)*8,0,1)
        shape=.85+.22*np.cos(6*ang+.9*np.sin(v*TAU*2))+noise
        darkmask=np.clip(.52*cracks+.56*inner,0,.89)
        edge=np.clip(cracks*.67+.11*np.maximum(0,np.sin(39*ang+TAU*18*v))**24,0,.80)*(1-.55*inner)
        relief=.14*np.cos(6*ang)-.27*cracks+.14*borders+noise
    base=np.array(s['base'])[None,None,:]*shape[...,None]
    col=base*(1-darkmask[...,None])+np.array(s['dark'])[None,None,:]*darkmask[...,None]
    col=col*(1-edge[...,None])+np.array(s['edge'])[None,None,:]*edge[...,None]
    albedo=image(name+'Plating.jpg',col,'JPEG','sRGB')
    h=relief[::2,::2];dx=(np.roll(h,-1,axis=1)-np.roll(h,1,axis=1))*1.1;dy=np.gradient(h,axis=0)*1.5
    normal=np.stack((-dx,-dy,np.ones_like(h)),axis=2);normal/=np.linalg.norm(normal,axis=2)[...,None]
    nm=image(name+'Normal.png',normal*.5+.5,'PNG','Non-Color')
    metallic=np.clip(s['metal']+.23*edge-.25*darkmask,0,1)[::2,::2]
    ao=np.clip(1-.50*darkmask-.17*np.maximum(0,-relief),.32,1)[::2,::2]
    smooth=np.clip(1-s['rough']+.22*edge-.24*darkmask,.18,.84)[::2,::2]
    packed=image(name+'Packed.png',np.stack((metallic,ao,np.zeros_like(ao),smooth),axis=2),'PNG','Non-Color')
    for f,t in ((name+'Plating.jpg','SpiderPlating.jpg.meta'),(name+'Normal.png','SpiderNormal.png.meta'),(name+'Packed.png','SpiderPacked.png.meta')):meta(f,t)
    m=bpy.data.materials.new(name+' original engraved material');m.use_nodes=True;nt=m.node_tree;bs=nt.nodes.get('Principled BSDF')
    tex=nt.nodes.new('ShaderNodeTexImage');tex.image=albedo;nt.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
    normaltex=nt.nodes.new('ShaderNodeTexImage');normaltex.image=nm;node=nt.nodes.new('ShaderNodeNormalMap');node.inputs['Strength'].default_value=.72;nt.links.new(normaltex.outputs['Color'],node.inputs['Color']);nt.links.new(node.outputs['Normal'],bs.inputs['Normal'])
    pt=nt.nodes.new('ShaderNodeTexImage');pt.image=packed;split=nt.nodes.new('ShaderNodeSeparateColor');nt.links.new(pt.outputs['Color'],split.inputs['Color']);nt.links.new(split.outputs['Red'],bs.inputs['Metallic'])
    bs.inputs['Roughness'].default_value=s['rough']
    return m

class Builder:
    def __init__(self):self.v=[];self.f=[];self.uv=[]
    def vertex(self,x,y,z):self.v.append((x,-z,y));return len(self.v)-1
    def face(self,ids,uv):self.f.append(tuple(ids));self.uv.append(tuple(uv))
    def mesh(self,name,mat,smooth):
        mesh=bpy.data.meshes.new(name);mesh.from_pydata(self.v,[],self.f);mesh.update()
        assert not mesh.validate(),name+' topology invalid'
        layer=mesh.uv_layers.new(name='Plating UV')
        for poly,coords in zip(mesh.polygons,self.uv):
            poly.use_smooth=smooth
            for i,uv in zip(poly.loop_indices,coords):layer.data[i].uv=uv
        bm=bmesh.new();bm.from_mesh(mesh)
        assert all(e.is_manifold for e in bm.edges),name+' nonmanifold'
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free();mesh.update()
        ob=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(ob);mesh.materials.append(mat);return ob

def bell(lod):
    # Closed thick annular profile, actual interior and flared underside.
    # Top hanger hole is intentional; this is a single manifold bell, not two overlapping shells.
    profile=[(.062,.755),(.145,.75),(.165,.70),(.185,.65),(.295,.60),(.355,.54),(.382,.46),(.390,.36),(.398,.28),(.420,.255),(.420,.225),(.400,.20),(.405,.02),(.425,-.15),(.447,-.27),(.480,-.38),(.54,-.48),(.59,-.54),(.62,-.565),(.635,-.595),(.625,-.63),(.60,-.655),(.52,-.655),(.49,-.575),(.455,-.46),(.405,-.285),(.35,-.10),(.30,.095),(.245,.29),(.204,.46),(.155,.59),(.062,.66)]
    d=[0.]
    for j in range(len(profile)):
        t=profile[(j+1)%len(profile)];k=profile[j];d.append(d[-1]+math.hypot(t[0]-k[0],t[1]-k[1]))
    keep=list(range(len(profile))) if lod=='High' else [0,2,4,6,8,9,10,11,13,16,19,21,22,24,26,28,31]
    N=40 if lod=='High' else 20
    b=Builder();rows=[]
    for j in keep:
        r,y=profile[j];row=[]
        for i in range(N):
            ang=TAU*i/N
            # Smooth sculpted eight-petal fluting, strongest on shoulder; narrower at rim.
            fl=.93+.075*math.cos(8*ang)*math.sin(math.pi*min(1,max(0,(y+.65)/1.4)))+.045*math.cos(4*ang)
            if j>=22:fl=.96+.025*math.cos(8*ang)
            row.append(b.vertex(r*math.cos(ang)*fl,y,r*math.sin(ang)*.91*fl))
        rows.append(row)
    for k,j in enumerate(keep):
        nj=keep[(k+1)%len(keep)];v0=d[j]/d[-1];v1=d[nj]/d[-1] if nj else 1.
        for i in range(N):
            t=(i+1)%N
            b.face((rows[k][i],rows[k][t],rows[(k+1)%len(rows)][t],rows[(k+1)%len(rows)][i]),((i/N,v0),((i+1)/N,v0),((i+1)/N,v1),(i/N,v1)))
    return b

def shatter(lod):
    # Six separate thick, faceted obsidian petals around the visible fire core.
    # Open seams are genuine separation; each individual petal is a closed solid.
    stations=[(-.415,.12,.08,.54),(-.32,.30,.18,.64),(-.20,.46,.30,.83),(-.065,.51,.34,.86),(.075,.46,.30,.83),(.205,.35,.23,.69),(.345,.225,.145,.45),(.395,.155,.095,.30)]
    if lod=='Low':stations=[stations[i] for i in (0,2,3,5,7)]
    S=5 if lod=='High' else 3 # angular samples per surface
    b=Builder()
    for part in range(6):
        rows=[];uvrows=[]
        skew=math.sin(part*2.39)*.028
        for z,outer,inner,span in stations:
            row=[];uv=[]
            for inward in (False,True):
                for i in (range(S) if not inward else range(S-1,-1,-1)):
                    f=i/(S-1);angle=TAU*(part+.5+(f-.5)*span)/6;rad=(inner if inward else outer)*(1+.035*math.cos(part*2.1))
                    # Central ridge rises along each shovel-like volcanic shard.
                    rad*=1+.04*math.sin(math.pi*f)
                    y=rad*.66*math.sin(angle);x=rad*math.cos(angle)
                    row.append(b.vertex(x,y,z+skew*(1-abs(z)/.43)))
                    uv.append(((part+(f*.94+.03 if inward else f))/6,(z+.415)/.81*(.27 if inward else .66)+(.72 if inward else .025)))
            rows.append(row);uvrows.append(uv)
        for j in range(len(rows)-1):
            for i in range(2*S):
                k=(i+1)%(2*S)
                b.face((rows[j][i],rows[j][k],rows[j+1][k],rows[j+1][i]),(uvrows[j][i],uvrows[j][k],uvrows[j+1][k],uvrows[j+1][i]))
        # Close each tip with a nondegenerate fan split across the wall thickness.
        for j in (0,len(rows)-1):
            for i in range(S-1):
                q=(i,i+1,2*S-2-i,2*S-1-i)
                b.face(tuple(rows[j][k] for k in q),tuple(uvrows[j][k] for k in q))
    return b

def export(obj,name,budget,limits):
    mesh=obj.data;mesh.calc_loop_triangles();uv=mesh.uv_layers.active.data;data=[];indices=[];lookup={}
    def xyz(v):return (v.x,v.z,-v.y)
    # Use authored loop normals; flat obsidian facets export normal splits.
    for tri in mesh.loop_triangles:
        for i in tri.loops:
            loop=mesh.loops[i];p=xyz(mesh.vertices[loop.vertex_index].co);n=xyz(mesh.corner_normals[i].vector);u=uv[i].uv
            tup=tuple(round(k*10000) for k in p)+tuple(max(-32767,min(32767,round(k*32767))) for k in n)+tuple(max(0,min(65535,round(k*65535))) for k in u)
            if tup not in lookup:lookup[tup]=len(data);data.append(tup)
            indices.append(lookup[tup])
    assert len(data)<=budget,(name,len(data),budget)
    assert all(abs(v[k]/10000)<=limits[k]+.0001 for v in data for k in range(3)),name+' bounds'
    assert all(.98<sum((x/32767)**2 for x in v[3:6])<1.02 for v in data),name+' normals'
    file=OUT/(name+'.bytes')
    file.write_bytes(struct.pack('<4sII',b'UEM1',len(data),len(indices))+b''.join(struct.pack('<6h2H',*v) for v in data)+struct.pack('<'+'H'*len(indices),*indices))
    meta(name+'.bytes','Spider.bytes.meta')
    # Weld the exported positions (UV and normal splits are intentional).
    edges=Counter();directions=Counter();volume=0
    for t in range(0,len(indices),3):
        p=[tuple(data[indices[t+i]][:3]) for i in range(3)]
        va,vb,vc=map(lambda x:np.asarray(x,dtype=np.float64)*.0001,p)
        cr=np.cross(vb-va,vc-va)
        assert np.dot(cr,cr)>1.e-14,(name,'degenerate')
        u,v,w=[data[indices[t+i]][6:] for i in range(3)]
        assert (v[0]-u[0])*(w[1]-u[1])-(v[1]-u[1])*(w[0]-u[0])!=0,(name,'degenerate UV',t)
        volume+=np.dot(va,np.cross(vb,vc))/6
        for x,y in zip(p,p[1:]+p[:1]):
            e=tuple(sorted((x,y)));edges[e]+=1;directions[e]+=1 if x<y else -1
    assert all(count==2 for count in edges.values()) and all(x==0 for x in directions.values()),(name,'export manifold/winding')
    assert abs(volume)>1.e-5,(name,'volume')
    return dict(vertices=len(data),triangles=len(indices)//3,closed_edges=len(edges),volume=round(volume,6),min=[min(v[k] for v in data)/10000 for k in range(3)],max=[max(v[k] for v in data)/10000 for k in range(3)],sha256=hashlib.sha256(file.read_bytes()).hexdigest())

report={};objects={}
for name,s in SPECS.items():
    material=paint(name,s)
    for lod in ('High','Low'):
        b=bell(lod) if name=='BellPriest' else shatter(lod)
        ob=b.mesh(name+lod,material,name=='BellPriest')
        result=export(ob,name+lod,s['budget'][lod],s['limit']);report[name+lod]=result;objects[name+lod]=ob;print(name,lod,result,flush=True)
    assert report[name+'Low']['vertices']<report[name+'High']['vertices']
    assert report[name+'Low']['triangles']<report[name+'High']['triangles']
# Source scene has all 4 authored models and packed textures. Low variants offset behind.
for i,name in enumerate(SPECS):
    x=(-.9 if i==0 else .9)
    objects[name+'High'].location=(x,0,0)
    objects[name+'Low'].location=(x,2.4,0)
    objects[name+'Low'].hide_render=True
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(SRC/'EnemyThreats159.blend'),compress=True)
(SRC/'enemy_threats159_report.json').write_text(json.dumps(report,indent=2)+'\n')
if a.preview:
    def light(name,loc,energy,color,size):
        d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.color=color;d.shape='DISK';d.size=size;o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);o.location=loc;o.rotation_euler=(-o.location).to_track_quat('-Z','Y').to_euler()
    light('Bronze key',(-3,-4,4.2),650,(1,.72,.44),3)
    light('Cold rim',(3,3,3.8),850,(.45,.64,1),2.6)
    light('Low fill',(0,-4,-1.2),300,(.67,.75,1),3.2)
    camData=bpy.data.cameras.new('Studio');cam=bpy.data.objects.new('Studio',camData);bpy.context.collection.objects.link(cam);cam.location=(.2,-7,-.38);cam.rotation_euler=(Vector((0,0,.06))-cam.location).to_track_quat('-Z','Y').to_euler();camData.type='ORTHO';camData.ortho_scale=3.55
    scene=bpy.context.scene;scene.camera=cam;scene.render.engine='CYCLES';scene.cycles.samples=36;scene.cycles.use_denoising=False;scene.render.resolution_x=1440;scene.render.resolution_y=820;scene.render.resolution_percentage=100;scene.world.color=(.075,.075,.075);scene.view_settings.view_transform='AgX';scene.render.image_settings.file_format='PNG';scene.render.filepath=a.preview;bpy.ops.render.render(write_still=True)
print('BLENDER ORIGINAL THREATS 159 EXPORT PASS')
