"""Original Maw and Sentinel armor for Ember Abyss, Blender 4.3.2.
Run: blender -b -t 4 --python Art/Blender/build_enemy_armor142.py -- --root .
Exports bounded, shared UEM1 meshes and original albedo/tangent-normal atlases.
The visual meshes do not author gameplay data, collision, joints or lights.
"""
import argparse, sys, math, struct, json, hashlib, uuid, re
from pathlib import Path
import bpy,bmesh,numpy as np
from mathutils import Vector
p=argparse.ArgumentParser();p.add_argument('--root',default='.');p.add_argument('--preview',default='');p.add_argument('--skip-render',action='store_true')
a=p.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
ROOT=Path(a.root).resolve();OUT=ROOT/'Assets/Resources/BlenderEnemies';SRC=ROOT/'Art/Blender';TAU=math.tau
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
SPECS={
'Maw':dict(limit=(.54,.35,.455),budget=2000,colors=((.39,.23,.20),(.88,.58,.29),(.075,.035,.038)),metal=.23,rough=.48),
'Knight':dict(limit=(1.22,1.22,.89),budget=2100,colors=((.24,.32,.37),(.62,.67,.46),(.045,.07,.092)),metal=.50,rough=.39),
'KnightGuard':dict(limit=(.57,.43,.20),budget=1100,colors=((.21,.34,.34),(.74,.58,.30),(.04,.085,.075)),metal=.61,rough=.38)
}
PROFILES={
'Maw':[(.13,-.34,.19),(.35,-.28,.32),(.46,-.17,.41),(.49,-.02,.43),(.43,.14,.40),(.30,.26,.31),(.13,.33,.15),(.022,.35,.03)],
'Knight':[(.12,-1.13,.14),(.36,-.94,.34),(.62,-.69,.55),(.78,-.31,.65),(1.06,.08,.72),(1.12,.34,.70),(.67,.61,.51),(.38,.72,.34),(.05,.81,.065)]}

def uv_texture(name,s):
    n=512;v,u=np.mgrid[0:n,0:n]/float(n); ang=u*TAU
    if name=='Maw':
        base_pattern=np.cos(8*ang+1.6*np.sin(v*TAU));band=np.maximum(0,np.cos(TAU*(6*v+.12*np.cos(4*ang))))**15
        scratches=np.maximum(0,np.sin(47*ang+TAU*13*v+np.cos(8*ang)))**25
        edge=np.maximum(0,np.cos(8*ang+1.6*np.sin(v*TAU)+.58))**19
        engraved=np.maximum(0,np.cos(TAU*(6*v+.32*np.abs(np.sin(4*ang)))))**25
    elif name=='Knight':
        base_pattern=np.cos(5*ang+2.7*v);band=np.maximum(0,np.cos(TAU*(5*v+.18*np.abs(np.sin(2*ang)))))**16
        scratches=np.maximum(0,np.sin(57*ang-TAU*25*v+np.sin(5*ang)))**26
        edge=np.maximum(0,np.cos(10*ang+4*v))**28
        engraved=np.maximum(0,np.sin(14*ang+TAU*9*v+2*np.sin(3*ang)))**20
    else:
        x=2*u-1;y=2*v-1;rad=np.sqrt(x*x+y*y);theta=np.arctan2(y,x)
        base_pattern=np.cos(12*theta+3*rad);band=np.maximum(0,np.cos(TAU*4.8*rad))**18
        scratches=np.maximum(0,np.sin(28*theta+TAU*11*rad))**24
        edge=np.maximum(0,np.cos(10*theta))**22
        engraved=np.maximum(0,np.cos(24*theta+TAU*3.5*rad))**22 * np.exp(-((rad-.72)/.28)**4)
    noise=.027*np.sin(73*ang+19*np.sin(v*TAU*4))+.034*np.sin(37*ang+TAU*29*v)*np.sin(13*ang-TAU*41*v)+.06*np.sin(11*ang-TAU*3*v)
    corrosion=np.maximum(0,np.sin(41*ang+TAU*15*v)*np.cos(31*ang-TAU*14*v))**8
    base=np.array(s['colors'][0])[None,None,:]*(.86+.15*base_pattern+.21*v+noise)[...,None]
    dark=np.array(s['colors'][2])[None,None,:];metal=np.array(s['colors'][1])[None,None,:]
    shade=np.clip(.76*band+.31*corrosion,0,.91)[...,None];color=base*(1-shade)+dark*shade
    inlay=np.clip(.43*edge+.23*engraved+.20*scratches,0,.62)[...,None]
    color=np.clip(color*(1-inlay)+metal*inlay,0,1)
    height=(.12*base_pattern-.24*band+.17*edge+.10*engraved+.08*scratches-.08*corrosion+noise)[::2,::2]
    dx=(np.roll(height,-1,axis=1)-np.roll(height,1,axis=1))*1.22;dy=np.gradient(height,axis=0)*1.95
    normal=np.stack((-dx,-dy,np.ones_like(height)),axis=2);normal/=np.linalg.norm(normal,axis=2)[...,None]
    def image(label,pix,file,fmt,space):
        h,w=pix.shape[:2];im=bpy.data.images.new(label,w,h,alpha=False);im.colorspace_settings.name=space
        im.pixels.foreach_set(np.concatenate((pix,np.ones((h,w,1))),axis=2).astype(np.float32).flatten());im.filepath_raw=str(file);im.file_format=fmt
        bpy.context.scene.render.image_settings.quality=93;im.save();im.pack();return im
    diffuse=image(name+' aged plates',color,OUT/(name+'Plating.jpg'),'JPEG','sRGB');norm=image(name+' relief',normal*.5+.5,OUT/(name+'Normal.png'),'PNG','Non-Color')
    mat=bpy.data.materials.new(name+' combat material');mat.use_nodes=True;nodes=mat.node_tree.nodes;links=mat.node_tree.links;bs=nodes.get('Principled BSDF')
    tx=nodes.new('ShaderNodeTexImage');tx.image=diffuse;links.new(tx.outputs['Color'],bs.inputs['Base Color'])
    nt=nodes.new('ShaderNodeTexImage');nt.image=norm;nm=nodes.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.77
    links.new(nt.outputs['Color'],nm.inputs['Color']);links.new(nm.outputs['Normal'],bs.inputs['Normal']);bs.inputs['Metallic'].default_value=s['metal'];bs.inputs['Roughness'].default_value=s['rough'];return mat

class MeshBuilder:
    def __init__(self):self.verts=[];self.faces=[];self.uvs=[];self.components=0
    def vert(self,p):self.verts.append(p);return len(self.verts)-1
    def face(self,ids,uv):self.faces.append(tuple(ids));self.uvs.append(tuple(uv))
    def part(self,contours,sides,point,texture_uv,caps=True):
        self.components+=1;rows=[];uvrows=[]
        for t in contours:
            row=[];uv=[]
            for i in range(sides):
                b=i/sides;row.append(self.vert(point(t,b)));uv.append(texture_uv(t,b))
            rows.append(row);uvrows.append(uv)
        for j in range(len(rows)-1):
            for i in range(sides):
                k=(i+1)%sides
                uv=[texture_uv(contours[j],i/sides),texture_uv(contours[j+1],i/sides),texture_uv(contours[j+1],(i+1)/sides),texture_uv(contours[j],(i+1)/sides)]
                self.face((rows[j][i],rows[j+1][i],rows[j+1][k],rows[j][k]),uv)
        if caps:
            for j in (0,-1):
                avg=tuple(sum(self.verts[ii][c] for ii in rows[j])/sides for c in range(3));center=self.vert(avg);uv0=tuple(sum(u[c] for u in uvrows[j])/sides for c in range(2))
                for i in range(sides):
                    k=(i+1)%sides;self.face((center,rows[j][i],rows[j][k]),(uv0,uvrows[j][i],uvrows[j][k]))
    def build(self,name,s):
        mesh=bpy.data.meshes.new(name+' original combat sculpt');mesh.from_pydata(self.verts,[],self.faces);mesh.update();assert not mesh.validate(),name+' invalid mesh'
        lay=mesh.uv_layers.new(name='Plating UV')
        for poly,co in zip(mesh.polygons,self.uvs):
            poly.use_smooth=True
            for i,uv in zip(poly.loop_indices,co):lay.data[i].uv=uv
        bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free();mesh.update()
        ob=bpy.data.objects.new(name+' original armor',mesh);bpy.context.collection.objects.link(ob);ob.data.materials.append(uv_texture(name,s));return ob

def smooth_profile(name,t):
    pr=PROFILES[name];f=max(0,min(1,t))*(len(pr)-1);j=min(int(f),len(pr)-2);a=f-j;bef,p,q,aft=pr[max(0,j-1)],pr[j],pr[j+1],pr[min(len(pr)-1,j+2)]
    def curve(k):return min(max(.5*(2*p[k]+(-bef[k]+q[k])*a+(2*bef[k]-5*p[k]+4*q[k]-aft[k])*a*a+(-bef[k]+3*p[k]-3*q[k]+aft[k])*a*a*a),min(p[k],q[k])),max(p[k],q[k]))
    return curve(0),p[1]+(q[1]-p[1])*a,curve(2)

def body(name,s):
    B=MeshBuilder();limits=s['limit'];maw=name=='Maw'
    def surf(t,b,o=0):
        t=max(0,min(1,t));rx,y,rz=smooth_profile(name,t);ang=b*TAU
        ridge=(.90+.10*max(0,math.cos(8*ang+1.6*math.sin(t*TAU)))**3-.085*max(0,math.cos(TAU*(6*t+.12*math.cos(4*ang))))**9) if maw else (.88+.14*max(0,math.cos(5*ang+2.7*t))**3-.085*max(0,math.cos(TAU*(5*t+.18*abs(math.sin(2*ang)))))**10)
        r=ridge+o;x=rx*math.cos(ang)*r;z=rz*math.sin(ang)*r
        # Open maw silhouette: a bite-shaped rim; sentinel: exposed rear soul socket.
        if maw and z>0:z*=1-.34*math.exp(-((y+.015)/.13)**2)*math.exp(-(x/.29)**4)
        if not maw and z<0:z*=1-.59*math.exp(-((y-.24)/.28)**2)*math.exp(-(x/.32)**4)
        x=max(-limits[0],min(limits[0],x));z=max(-limits[2],min(limits[2],z));return (x,-z,y)
    B.part([i/29 for i in range(30)],40,lambda t,b:surf(t,b),lambda t,b:(b,t))
    # Separate closed scale plates, broad shoulders and layered abdominal armor.
    plates=[]
    if maw:
        # Crown and rear spine: staggered, large, deeply curved chitin scales.
        for t in (.31,.53,.73):
            for b in (.04,.46,.60,.78,.94):
                plates.append((t,b,.112,.063,.20))
    else:
        # Paired flared pauldrons, chest panels, and descending cuirass ribs.
        for t,b,spanT,spanB,r in ((.67,.008,.18,.086,.18),(.67,.50,.18,.086,.18),(.47,.02,.15,.082,.14),(.47,.48,.15,.082,.14),(.29,.06,.12,.066,.15),(.29,.44,.12,.066,.15),(.64,.19,.15,.066,.10),(.64,.31,.15,.066,.10),(.44,.19,.13,.057,.12),(.44,.31,.13,.057,.12),(.22,.13,.10,.045,.11),(.22,.37,.10,.045,.11)):
            plates.append((t,b,spanT,spanB,r))
    for t,b,spanT,spanB,ridge in plates:
        # Closed relief with an embedded rim, softly beveled face, sharpened tip.
        n=10;rows=[];uvs=[];B.components+=1;uv_center=max(spanB+.01,min(1-spanB-.01,b))
        for rad,off in ((1.0,-.025),(.62,ridge)):
            ids=[];uv=[]
            for i in range(n):
                phi=TAU*i/n;tt=max(.07,min(.91,t+spanT*rad*math.sin(phi)*(1.12 if math.sin(phi)>0 else .87)));bb=b+spanB*rad*math.cos(phi)*(.62+.38*abs(math.sin(phi)))
                ids.append(B.vert(surf(tt,bb,off)));uv.append((uv_center+bb-b,tt))
            rows.append(ids);uvs.append(uv)
        hi=B.vert(surf(t,b,ridge*.90));lo=B.vert(surf(t,b,-.05));mid=(uv_center,t)
        for i in range(n):
            k=(i+1)%n;B.face((rows[0][i],rows[0][k],rows[1][k],rows[1][i]),(uvs[0][i],uvs[0][k],uvs[1][k],uvs[1][i]));B.face((rows[1][i],rows[1][k],hi),(uvs[1][i],uvs[1][k],mid));B.face((rows[0][k],rows[0][i],lo),(uvs[0][k],uvs[0][i],mid))
    return B

def guard(s):
    B=MeshBuilder();# lobed clerical shield, swept wings, inset center for original guard sigil
    def pt(t,b):
        ang=b*TAU;radius,depth=t; c=math.cos(ang);sn=math.sin(ang)
        # angular mandible-shaped outer frame, lower pointe
        lobe=.91+.09*math.cos(6*ang);x=.56*c*radius*lobe;y=(.38 if sn>=0 else .43)*sn*radius*lobe
        z=depth-.13*(abs(x)/.56)**1.85+(.022*math.cos(6*ang)*radius)
        return (x,-z,y)
    # front/back: multiple solid closed rings, no zero-area center ring
    B.part([(.055,-.075),(.62,-.11),(.91,-.085),(1.0,-.035),(.97,.035),(.89,.092),(.63,.12),(.055,.105)],64,pt,lambda t,b:(.5+.49*t[0]*math.cos(TAU*b),.5+.49*t[0]*math.sin(TAU*b)))
    # extra broad inset wing ridges with flat caps; single material and draw call
    for side in (-1,1):
        for row in (-1,1):
            def point(t,b,side=side,row=row):
                angle=TAU*b;x=side*(.29+math.cos(angle)*.14*t[0]);y=row*(.15+math.sin(angle)*.075*t[0]);z=.105-.13*(abs(x)/.56)**1.8+t[1];return (x,-z,y)
            B.part([(.2,-.018),(1,-.005),(.57,.035),(.2,.042)],16,point,lambda t,b,side=side,row=row:(.5+side*(.25+.12*t[0]*math.cos(TAU*b)),.5+row*(.16+.1*t[0]*math.sin(TAU*b))))
    return B

def metadata(name):
    pairs=[('.bytes','Spider.bytes.meta'),('Plating.jpg','SpiderPlating.jpg.meta'),('Normal.png','SpiderNormal.png.meta')]
    for suffix,template in pairs:
        src=(OUT/template).read_text();guid=uuid.uuid5(uuid.NAMESPACE_URL,'ember-1.42/original-enemy/'+name+suffix).hex;src=re.sub(r'^guid: [0-9a-f]{32}$','guid: '+guid,src,flags=re.M);(OUT/(name+suffix+'.meta')).write_text(src)

def export(obj,name,s,components):
    m=obj.data;m.calc_loop_triangles();uv=m.uv_layers.active.data;data=[];indices=[];lookup={}
    def xyz(v):return (v.x,v.z,-v.y)
    for tri in m.loop_triangles:
        for i in tri.loops:
            loop=m.loops[i];p=xyz(m.vertices[loop.vertex_index].co);n=xyz(m.corner_normals[i].vector);u=uv[i].uv
            tup=tuple(round(k*10000) for k in p)+tuple(max(-32767,min(32767,round(k*32767))) for k in n)+tuple(max(0,min(65535,round(k*65535))) for k in u)
            if tup not in lookup:lookup[tup]=len(data);data.append(tup)
            indices.append(lookup[tup])
    assert len(data)<=s['budget'],(name,len(data),s['budget'])
    assert all(abs(v[k]/10000)<=s['limit'][k]+.0001 for v in data for k in range(3)),name+' bounds'
    assert all(.98<sum((x/32767)**2 for x in v[3:6])<1.02 for v in data),name+' normals'
    f=OUT/(name+'.bytes');f.write_bytes(struct.pack('<4sII',b'UEM1',len(data),len(indices))+b''.join(struct.pack('<6h2H',*v) for v in data)+struct.pack('<'+'H'*len(indices),*indices));metadata(name)
    return dict(vertices=len(data),triangles=len(indices)//3,min=[min(v[k] for v in data)/10000 for k in range(3)],max=[max(v[k] for v in data)/10000 for k in range(3)],components=components,budget=s['budget'],atlas=512,normal=256,sha256=hashlib.sha256(f.read_bytes()).hexdigest())
report={};objects={}
for name,s in SPECS.items():
    B=guard(s) if name=='KnightGuard' else body(name,s);ob=B.build(name,s);report[name]=export(ob,name,s,B.components);objects[name]=ob;print(name,report[name],flush=True)
# Store the real production mesh sources in an organized layout.
objects['Maw'].location=(-2,-.1,-.25);objects['Maw'].scale=(1.6,1.6,1.6)
objects['Knight'].location=(0,0,.10);objects['KnightGuard'].location=(2.0,0,.3)
bpy.context.preferences.filepaths.save_version=0;bpy.ops.wm.save_as_mainfile(filepath=str(SRC/'EnemyArmor142.blend'),compress=True)
(SRC/'enemy_armor142_report.json').write_text(json.dumps(report,indent=2)+'\n')
if not a.skip_render:
    def area(name,loc,energy,color,size):
        d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.color=color;d.shape='DISK';d.size=size;o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);o.location=loc;o.rotation_euler=(-o.location).to_track_quat('-Z','Y').to_euler()
    area('Warm key',(-4,-6,5),1100,(1,.72,.49),4.4);area('Cool fill',(5,-4,2),1000,(.58,.81,1),4.2);area('Back rim',(0,4,4),1250,(.58,.78,1),3.7)
    cd=bpy.data.cameras.new('Studio');cam=bpy.data.objects.new('Studio',cd);bpy.context.collection.objects.link(cam);cam.location=(3,-10,3);cam.rotation_euler=(-cam.location).to_track_quat('-Z','Y').to_euler();cd.type='ORTHO';cd.ortho_scale=6.7
    scene=bpy.context.scene;scene.camera=cam;scene.render.engine='CYCLES';scene.cycles.samples=24;scene.cycles.use_denoising=False;scene.render.resolution_x=1440;scene.render.resolution_y=820;scene.render.resolution_percentage=100;scene.world.color=(.10,.10,.10);scene.view_settings.view_transform='AgX';scene.render.image_settings.file_format='PNG';scene.render.filepath=a.preview or str(SRC/'enemy_armor142_preview.png');bpy.ops.render.render(write_still=True)
print('BLENDER ORIGINAL ARMOR 142 EXPORT PASS')
