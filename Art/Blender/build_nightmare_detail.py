"""Original 1.60 anatomical detail and hostile ammunition. Blender 4.x.
Run: blender -b -t 4 --python Art/Blender/build_nightmare_detail.py
All dimensions are Unity metres. Keep existing gameplay hulls/weak points.
"""
import bpy,bmesh,math,struct,json,hashlib,uuid,re
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from collections import Counter
ROOT=Path(__file__).resolve().parents[2]; OUT=ROOT/'Assets/Resources/NightmareArt'; OUT.mkdir(exist_ok=True)
TAU=math.tau
def guid(name): return uuid.uuid5(uuid.NAMESPACE_URL,'ember/nightmare-160/'+name).hex
def meta(name): (OUT/(name+'.meta')).write_text('fileFormatVersion: 2\nguid: '+guid(name)+'\n')
(OUT.parent/'NightmareArt.meta').write_text('fileFormatVersion: 2\nguid: '+guid('folder')+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
def B(p): return (p[0],-p[2],p[1])
# Runtime body transforms are expressed in the Visual root coordinate system.
# The sculpt is attached to the animated shell with an inverse parent transform.
BODY_SPECS={
    'Squid':('Squid',(1,1,1),(0,0,0)), 'Centipede':('Centipede',(1,1,1),(0,0,0)),
    'Spider':('Spider',(1,1,1),(0,0,0)), 'Spiderling':('Spider',(1,1,1),(0,0,0)),
    'VeilBoss':('Veil',(1,1,1),(0,0,0)), 'OracleBoss':('Oracle',(1,1,1),(0,0,0)),
    'Wraith':('Squid',(.74,.85,.74),(0,0,0)), 'Maw':('Maw',(1.25,1.18,1.45),(0,0,0)),
    'BellPriest':('BellPriestHigh',(.81,.81,.81),(0,.32,0)), 'Shatterling':('ShatterlingHigh',(.66,.66,.66),(0,0,0)),
    'AbyssKnight':('Knight',(.68,.84,.67),(0,0,0)),
    'Undertow':('Tide',(.82,.92,.72),(0,0,0)), 'TideWarden':('Tide',(.82,.92,.72),(0,0,0)),
    'TideLord':('Tide',(.82,.92,.72),(0,0,0)), 'RuinHarbinger':('Tide',(.65,.82,.65),(0,0,0)),
    'AbyssStitcher':('StitcherAnatomy',(1,1,1),(0,0,0)), 'RiftFission':('FissionAnatomy',(1,1,1),(0,0,0)),
}
class Surface:
    def __init__(self,v,faces,n,label):
        self.bvh=BVHTree.FromPolygons(v,faces,all_triangles=True); self.faces=faces;self.normals=n;self.label=label
    def closest(self,p):
        loc,normal,index,d=self.bvh.find_nearest(p)
        n=sum((self.normals[i] for i in self.faces[index]),Vector((0,0,0)))
        if normal.dot(n)<0:normal=-normal
        return loc,normal,d
class Ellipsoid:
    def __init__(self,r,label):self.r=Vector(r);self.label=label
    def closest(self,p):
        axis=Vector(tuple(p[i]/self.r[i] for i in range(3)))
        if axis.length<1e-6:axis=Vector((0,1,0))
        axis.normalize();q=Vector(tuple(axis[i]*self.r[i] for i in range(3)))
        n=Vector(tuple(q[i]/self.r[i]**2 for i in range(3))).normalized()
        return q,n,(p-q).length
def body_surface(name):
    if name in BODY_SPECS:
        mesh,scale,offset=BODY_SPECS[name]
        data=(ROOT/'Assets/Resources/BlenderEnemies'/(mesh+'.bytes')).read_bytes()
        _,n,k=struct.unpack_from('<4sII',data)
        rows=list(struct.iter_unpack('<6h2H',data[12:12+16*n]))
        verts=[Vector(tuple(v[i]*.0001*scale[i]+offset[i] for i in range(3))) for v in rows]
        normals=[Vector(tuple(v[i+3]/32767/scale[i] for i in range(3))).normalized() for v in rows]
        idx=struct.unpack_from('<'+'H'*k,data,12+16*n)
        return Surface(verts,[idx[i:i+3] for i in range(0,k,3)],normals,mesh+' UEM1')
    if name in ('SkullI','SkullII'):
        # Actual checked-in Unity Mesh, channel 0 float3 positions and channel 1 normals.
        text=(ROOT/'Assets/Resources/RelicSkull.asset').read_text()
        n=int(re.search(r'm_VertexCount: (\d+)',text).group(1))
        data=bytes.fromhex(re.search(r'_typelessdata: ([0-9a-f]+)',text).group(1))
        idxraw=bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-f]+)',text).group(1))
        assert len(data)==48*n and len(idxraw)%6==0
        verts=[Vector(struct.unpack_from('<3f',data,i*48)) for i in range(n)]
        normals=[Vector(struct.unpack_from('<3f',data,i*48+12)) for i in range(n)]
        idx=struct.unpack('<'+'H'*(len(idxraw)//2),idxraw)
        return Surface(verts,[idx[i:i+3] for i in range(0,len(idx),3)],normals,'RelicSkull Unity mesh')
    if name=='SpiderEgg':return Ellipsoid((.215,.305,.215),'runtime scaled sphere')
    if name=='EchoStalker':return Ellipsoid((.66,.84,.38),'authored Cleft carapace ellipsoid')
    if name=='RiftMoth':
        # Vertex profile from EldritchModels.MothThorax, piecewise interpolated.
        profile=[(.045,-.27,.10),(.18,-.21,.31),(.25,-.10,.42),(.29,.015,.44),(.24,.13,.37),(.16,.22,.26),(.035,.27,.08)]
        v=[];n=[];f=[];sides=48
        for rx,y,rz in profile:
            for i in range(sides):
                a=TAU*i/sides;v.append(Vector((rx*math.cos(a),y,rz*math.sin(a))));n.append(Vector((math.cos(a),0,math.sin(a))))
        for j in range(len(profile)-1):
            for i in range(sides):
                a=j*sides+i;b=j*sides+(i+1)%sides;c=a+sides;d=b+sides;f.extend([(a,b,c),(b,d,c)])
        return Surface(v,f,n,'runtime moth thorax profile')
    return None

class Sculpt:
    def __init__(self,surface=None): self.v=[];self.f=[];self.uv=[];self.surface=surface;self.anchor_count=0;self.corrected=0;self.max_shift=0;self.max_outside=0
    def add(self,p):self.v.append(B(p));return len(self.v)-1
    def face(self,ids,uv):self.f.append(ids);self.uv.append(uv)
    def horn(self,a,b,c,r,band=0,sides=8,steps=6,flare=.15):
        # Curving keratin hook, elliptical roots and ridged thickness; closed, rounded tip.
        a,b,c=map(Vector,(a,b,c)); rings=[];uvs=[]
        if self.surface:
            self.anchor_count+=1
            q,n,d=self.surface.closest(a)
            outside=(a-q).dot(n)
            if outside>.001:
                anchor=q-n*min(r*.42,.045)
                correction=anchor-a
                self.corrected+=1;self.max_shift=max(self.max_shift,correction.length)
                a=anchor;b+=correction*.33
                # A concave shell can return a neighboring face after the first projection.
                for _ in range(3):
                    q,n,d=self.surface.closest(a)
                    if (a-q).dot(n)<=.001:break
                    adjustment=q-n*min(r*.42,.045)-a
                    a+=adjustment;b+=adjustment*.33
                self.max_shift=max(self.max_shift,(a-anchor+correction).length)
            q,n,d=self.surface.closest(a)
            outside=max(0,(a-q).dot(n))
            if outside>.0025:
                # A sharply folded or split shell can give competing normals.
                # Place the cap directly on the measured surface, never in midair.
                adjustment=q-n*.0005-a
                a+=adjustment;b+=adjustment*.33
                q,n,d=self.surface.closest(a);outside=max(0,(a-q).dot(n))
            self.max_outside=max(self.max_outside,outside)
            assert outside<=.0025,(self.surface.label,outside,r)
        for j in range(steps+1):
            t=j/steps;pos=(1-t)**2*a+2*(1-t)*t*b+t*t*c
            tangent=(2*(1-t)*(b-a)+2*t*(c-b)).normalized()
            up=Vector((0,0,1)) if abs(tangent.z)<.88 else Vector((0,1,0))
            x=tangent.cross(up).normalized();y=tangent.cross(x).normalized()
            radius=r*(.075+.925*(1-t)**.78)*(1+flare*math.sin(t*math.pi*5))
            ring=[]
            for k in range(sides):
                ang=TAU*k/sides;ridge=1+.09*math.cos(ang*3+t*4)
                p=pos+radius*ridge*(math.cos(ang)*x+.77*math.sin(ang)*y)
                ring.append(self.add(p))
            rings.append(ring)
        def uv(i,t):return ((band+(i/sides)*.84+.08)/3,.06+t*.88)
        for j in range(steps):
            for i in range(sides):
                k=(i+1)%sides
                self.face((rings[j][i],rings[j][k],rings[j+1][k],rings[j+1][i]),(uv(i,j/steps),uv(i+1,j/steps),uv(i+1,(j+1)/steps),uv(i,(j+1)/steps)))
        # N-gon caps use a separate tile region; Blender triangulates them.
        for j in (0,steps):
            pts=tuple(rings[j]); coords=tuple(((band+.5+.31*math.cos(TAU*i/sides))/3,.5+.31*math.sin(TAU*i/sides)) for i in range(sides))
            self.face(pts,coords)
    def pair(self,a,b,c,r,band=0,**kw):
        for s in (-1,1):
            def mirror(p):return (s*p[0],p[1],p[2])
            self.horn(mirror(a),mirror(b),mirror(c),r,band,**kw)
    def crest(self,rx,ry,z,n,r,band,reach=.17):
        for i in range(n):
            angle=math.pi*(.10+.80*i/max(1,n-1));x=math.cos(angle);y=math.sin(angle)
            self.horn((rx*x,ry*y,z),(rx*x*1.12,ry*y+reach*.51,z-.08),(rx*x*1.14,ry*y+reach,z-.18),r,band)
    def finish(self,name,limit):
        mesh=bpy.data.meshes.new(name);mesh.from_pydata(self.v,[],self.f);mesh.update()
        assert not mesh.validate(),name
        layer=mesh.uv_layers.new(name='Nightmare atlas')
        for poly,coords in zip(mesh.polygons,self.uv):
            poly.use_smooth=True
            for i,p in zip(poly.loop_indices,coords):layer.data[i].uv=p
        bm=bmesh.new();bm.from_mesh(mesh);assert all(e.is_manifold for e in bm.edges),name
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free();mesh.update();mesh.calc_loop_triangles()
        obj=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(obj)
        data=[];idx=[];seen={}
        def U(v):return (v.x,v.z,-v.y)
        for tri in mesh.loop_triangles:
            for i in tri.loops:
                p=U(mesh.vertices[mesh.loops[i].vertex_index].co);n=U(mesh.corner_normals[i].vector);uv=mesh.uv_layers.active.data[i].uv
                row=tuple(round(x*10000) for x in p)+tuple(round(max(-1,min(1,x))*32767) for x in n)+tuple(round(max(0,min(1,x))*65535) for x in uv)
                if row not in seen:seen[row]=len(data);data.append(row)
                idx.append(seen[row])
        assert 3<=len(data)<=2400 and len(idx)<=len(data)*12,name
        assert all(abs(v[i]/10000)<=limit[i] for v in data for i in range(3)),(name,'bounds')
        # Validate exported geometry, not only Blender data.
        assert all(.97<=sum((x/32767)**2 for x in v[3:6])<=1.03 for v in data),name
        edges=Counter()
        for i in range(0,len(idx),3):
            p,q,r=[tuple(data[j][:3]) for j in idx[i:i+3]]
            assert Vector(tuple(q[k]-p[k] for k in range(3))).cross(Vector(tuple(r[k]-p[k] for k in range(3)))).length_squared>0,name
            for a,b in [(p,q),(q,r),(r,p)]:edges[tuple(sorted((a,b)))]+=1
        assert all(v==2 for v in edges.values()),name
        raw=struct.pack('<4sII',b'UEM1',len(data),len(idx))+b''.join(struct.pack('<6h2H',*v) for v in data)+struct.pack('<'+'H'*len(idx),*idx)
        file=OUT/(name+'.bytes');file.write_bytes(raw);meta(file.name)
        return obj,dict(vertices=len(data),triangles=len(idx)//3,sha256=hashlib.sha256(raw).hexdigest(),bounds=[max(abs(v[i]/10000) for v in data) for i in range(3)],
            anchorSurface=self.surface.label if self.surface else None,anchorCount=self.anchor_count,correctedRoots=self.corrected,maximumRootShift=round(self.max_shift,5),maximumOutside=round(self.max_outside,5))
# Exact enum names; offsets tailored to the assembled animated bodies, not hitboxes.
names=['Squid','SkullI','SkullII','Centipede','Spider','SpiderEgg','Spiderling','VeilBoss','OracleBoss','Wraith','Maw','RiftMoth','BellPriest','Shatterling','AbyssKnight','Undertow','TideWarden','TideLord','EchoStalker','RuinHarbinger','AbyssStitcher','RiftFission']
def anatomy(name):
    s=Sculpt(body_surface(name))
    if name=='Squid':
        # Hooked flank gills, directional crest; exposed crystal on +X left clear.
        for j in range(3):
            y=.38-j*.28
            s.pair((.40,y,-.28),(.60,y-.08,-.42),(.47,y-.24,-.58),.065,2)
        s.crest(.29,.64,-.10,3,.073,0,.24)
    elif name in ('SkullI','SkullII'):
        e=name=='SkullII'
        s.pair((.19,.02,.22),(.32,-.06,.27),(.29,-.25,.36),.065,0)
        s.pair((.21,.22,-.08),(.30,.39,-.10),(.25,.55 if e else .42,-.22),.085,0)
        if e:s.pair((.29,.04,-.11),(.43,.11,-.25),(.44,-.06,-.39),.072,2)
    elif name=='Centipede':
        s.pair((.29,.12,-.06),(.47,.16,-.19),(.49,.08,-.33),.069,2,steps=4)
        s.pair((.22,.20,.10),(.31,.28,.05),(.39,.27,-.11),.055,0,steps=4)
    elif name in ('Spider','Spiderling'):
        s.pair((.17,-.015,.43),(.31,-.03,.54),(.19,-.12,.70),.069,0)
        s.pair((.33,.16,-.13),(.44,.30,-.20),(.41,.37,-.35),.077,2)
        if name=='Spider':s.pair((.28,.07,-.32),(.40,.16,-.43),(.31,.23,-.52),.062,1)
    elif name=='SpiderEgg':
        # Fleshy sutures on the egg shell, not sharp objects with an extra hitbox.
        for i in range(6):
            a=TAU*i/6
            s.horn((.15*math.cos(a),.18,.15*math.sin(a)),(.22*math.cos(a+.2),.04,.22*math.sin(a+.2)),(.08*math.cos(a+.4),-.19,.08*math.sin(a+.4)),.033,1)
        s.crest(.09,.24,-.015,3,.029,0,.08)
    elif name in ('VeilBoss','OracleBoss'):
        veil=name=='VeilBoss';rx=.76 if veil else .61;ry=.83 if veil else .62
        s.crest(rx,ry,-.35,7,.13 if veil else .10,2,.34 if veil else .27)
        for j in range(3):
            y=.20-j*.29
            s.pair((rx*.77,y,-.50),(rx*1.12,y-.08,-.65),(rx*.98,y-.30,-.82),.11 if veil else .09,0)
    elif name=='Wraith':
        s.pair((.23,.42,-.15),(.39,.64,-.17),(.28,.83,-.31),.075,0)
        for j in range(3):
            y=.10-j*.19
            s.pair((.33,y,-.18),(.43,y-.16,-.30),(.30,y-.41,-.49),.056,1)
    elif name=='Maw':
        # Mandible side hooks, no geometry over the exposed animated heart.
        s.pair((.37,.11,.41),(.56,.07,.63),(.49,-.13,.77),.082,0)
        s.pair((.34,-.13,.32),(.51,-.22,.45),(.58,-.16,.65),.075,0)
        s.pair((.32,.22,-.19),(.43,.38,-.29),(.38,.47,-.43),.074,2)
    elif name=='RiftMoth':
        s.pair((.14,.14,.18),(.28,.35,.23),(.36,.38,.42),.042,0)
        s.pair((.19,-.05,.05),(.30,-.20,.18),(.25,-.25,.37),.049,2)
        s.pair((.17,.02,-.31),(.26,.09,-.45),(.18,.17,-.56),.05,1)
    elif name=='BellPriest':
        # Tarnished ribs wrapping the outside of its bell, clear lower clapper.
        for i in range(6):
            a=TAU*i/6
            s.horn((.32*math.cos(a),.46,.32*math.sin(a)),(.46*math.cos(a),.21,.46*math.sin(a)),(.51*math.cos(a+.13),-.15,.51*math.sin(a+.13)),.061,2)
        s.crest(.19,.62,-.13,3,.064,0,.22)
    elif name=='Shatterling':
        # Rear and flank shard crest: front ignition heart stays exposed.
        for i in range(5):
            a=-math.pi+i*math.pi/4
            s.horn((.23*math.cos(a),.12,.23*math.sin(a)),(.31*math.cos(a),.25,.31*math.sin(a)),(.29*math.cos(a+.24),.34,.29*math.sin(a+.24)),.054,2,flare=.02)
    elif name=='AbyssKnight':
        s.pair((.41,.33,-.10),(.65,.48,-.17),(.54,.77,-.32),.115,2)
        s.pair((.34,-.18,-.34),(.51,-.22,-.40),(.53,-.42,-.50),.073,0)
        s.pair((.35,.20,-.35),(.46,.13,-.54),(.45,-.03,-.69),.063,2)
    elif name in ('Undertow','TideWarden','TideLord'):
        rank=['Undertow','TideWarden','TideLord'].index(name)
        for i in range(3+rank*2):
            a=TAU*i/(3+rank*2)
            s.horn((.41*math.cos(a),.20,.37*math.sin(a)-.10),(.51*math.cos(a),.41,.46*math.sin(a)-.15),(.48*math.cos(a+.26),.61,.44*math.sin(a+.26)-.20),.064,2)
        s.pair((.31,-.20,.30),(.46,-.29,.31),(.39,-.39,.45),.066,0)
    elif name=='EchoStalker':
        s.pair((.29,.15,.03),(.41,.34,-.14),(.30,.51,-.31),.072,2)
        s.pair((.27,-.15,-.06),(.43,-.25,-.01),(.40,-.40,.26),.057,0)
    elif name=='RuinHarbinger':
        s.crest(.29,.52,-.17,5,.075,2,.22)
        s.pair((.28,-.16,-.18),(.46,-.35,-.24),(.48,-.37,.06),.068,0)
    elif name=='AbyssStitcher':
        for j in range(3):
            y=.39-j*.22
            s.pair((.39,y,-.12),(.54,y-.04,-.20),(.47,y-.22,-.39),.057,1)
        s.pair((.29,.45,.12),(.40,.64,.06),(.30,.73,-.13),.069,0)
    elif name=='RiftFission':
        s.pair((.48,.20,-.16),(.65,.37,-.23),(.57,.48,-.41),.083,2)
        s.pair((.37,-.12,.25),(.54,-.22,.30),(.49,-.31,.45),.068,1)
        s.crest(.29,.46,-.16,3,.065,0,.14)
    return s
report={};objects=[]
for index,name in enumerate(names):
    o,r=anatomy(name).finish(name,(1.6,1.65,1.6));o.location=(index%6*3.2,index//6*3.2,0);objects.append(o);report[name]=r
# Six ranged archetypes, each projectile has a separate real silhouette and a red hostile core.
casters=['Squid','OracleBoss','Wraith','TideLord','EchoStalker','RuinHarbinger']
for i,name in enumerate(casters):
    s=Sculpt();N=[3,6,2,5,4,3][i]
    s.horn((0,0,-.24),(0,0,-.03),(0,0,.25),.095 if i!=2 else .073,1,sides=12,steps=7)
    for k in range(N):
        a=TAU*k/N
        def p(r,z,offset=0):return (r*math.cos(a+offset),r*math.sin(a+offset),z)
        s.horn(p(.045,-.18),p(.18 if i!=1 else .20,.00,.16),p(.075,.21 if i%2==0 else .13,.55),.042 if i!=5 else .055,2,sides=7,steps=5)
    o,r=s.finish('Bolt'+name,(.29,.29,.29));o.location=(i*1.3,-4,0);objects.append(o);report['Bolt'+name]=r
# Three real fracture silhouettes. Teeth splinter, plate shards and compressed ichor
# are distinct geometry rather than rescaled player-projectile diamonds.
for idx,name in enumerate(('FragmentBone','FragmentArmor','FragmentIchor')):
    s=Sculpt()
    if idx==0:
        s.horn((-.035,-.145,0),(.01,.012,.018),(.055,.14,-.024),.073,0,sides=7,steps=4,flare=.21)
    elif idx==1:
        s.horn((-.10,-.11,.01),(.01,.02,-.02),(.12,.12,.02),.088,2,sides=5,steps=3,flare=.05)
    else:
        s.horn((0,-.135,.015),(.025,.01,-.005),(-.025,.11,.015),.095,1,sides=9,steps=5,flare=.29)
    o,r=s.finish(name,(.22,.22,.22));o.location=(idx*1.1,-5.5,0);objects.append(o);report[name]=r
# Editable material preview uses the same authored atlas as the game.
mat=bpy.data.materials.new('Nightmare detail atlas');mat.use_nodes=True
nodes=mat.node_tree.nodes;links=mat.node_tree.links;bs=nodes.get('Principled BSDF')
def tex(name,noncolor=False):
    im=bpy.data.images.load(str(OUT/name),check_existing=True)
    if noncolor:im.colorspace_settings.name='Non-Color'
    im.filepath='//../../Assets/Resources/NightmareArt/'+name;node=nodes.new('ShaderNodeTexImage');node.image=im;return node
if (OUT/'DetailAlbedo.png').exists():
    bc=tex('DetailAlbedo.png');nm=tex('DetailNormal.png',True);pm=tex('DetailPacked.png',True)
    links.new(bc.outputs['Color'],bs.inputs['Base Color'])
    normal=nodes.new('ShaderNodeNormalMap');normal.inputs['Strength'].default_value=.87
    links.new(nm.outputs['Color'],normal.inputs['Color']);links.new(normal.outputs['Normal'],bs.inputs['Normal'])
    separate=nodes.new('ShaderNodeSeparateColor');links.new(pm.outputs['Color'],separate.inputs['Color'])
    links.new(separate.outputs['Red'],bs.inputs['Metallic']);invert=nodes.new('ShaderNodeMath');invert.operation='SUBTRACT';invert.inputs[0].default_value=1
    links.new(pm.outputs['Alpha'],invert.inputs[1]);links.new(invert.outputs[0],bs.inputs['Roughness'])
for o in objects:o.data.materials.append(mat)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'Art/Blender/NightmareDetails160.blend'),compress=True)
(ROOT/'Art/Blender/nightmare_detail160_report.json').write_text(json.dumps(report,indent=2)+'\n')
print('NIGHTMARE ART PASS',len(report),'meshes',sum(x['triangles'] for x in report.values()),'triangles')
