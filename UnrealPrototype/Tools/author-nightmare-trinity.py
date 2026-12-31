"""Original Bone Breaker, Whisper Mother, and Grave Reaper, Blender 4.3.2.
Derived from our own Builder helpers. No external models or texture assets.
Coordinates: author X=lateral, -Y=forward, Z=up. RCW1 source +Z forward; exporter reflects to glTF -Z forward.
"""
import argparse,sys,math,struct,hashlib,json
from pathlib import Path
from collections import Counter
import bpy,bmesh,numpy as np
from mathutils import Vector
p=argparse.ArgumentParser();p.add_argument('--root',default='.');a=p.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
OUT=Path(a.root).resolve()/'UnrealPrototype/SourceAssets/NightmareTrinity'
OUT.mkdir(parents=True,exist_ok=True)
TAU=math.tau
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
BOUNDS={'BoneBreaker':((-.80,-.80,-1.10),(.80,.80,1.10)),'WhisperMother':((-.68,-.60,-1.05),(.68,.60,1.05)),'GraveReaper':((-.62,-.73,-.42),(.62,.73,.42))}
RADII={'BoneBreaker':.90,'WhisperMother':.78,'GraveReaper':.80}
BUDGET={'BoneBreaker':12000,'WhisperMother':15000,'GraveReaper':12000}
def atlas(region,u,v):return (.015+.97*u,(region+.065+.87*v)/6)
def image(name,pixels,fmt,space):
    h,w=pixels.shape[:2];im=bpy.data.images.new(name,w,h,alpha=pixels.shape[2]==4)
    im.colorspace_settings.name=space
    if pixels.shape[2]==3:pixels=np.concatenate((pixels,np.ones((h,w,1))),axis=2)
    im.pixels.foreach_set(np.clip(pixels,0,1).astype(np.float32).flatten())
    im.filepath_raw=str(OUT/name);im.file_format=fmt
    bpy.context.scene.render.image_settings.quality=93;im.save();im.pack();return im
def material():
    # 5 texture lanes: scorched chitin, exposed tendons, bone, dry iron, old scar.
    # Shared 2K base and 1K tangent normal/packed maps: no emissive channels.
    N=2048;v,u=np.mgrid[0:N,0:N]/float(N);r=np.minimum(5,(v*6).astype(int));q=(v*6)%1
    noise=.42*np.sin(TAU*(7*u+3*q+.10*np.sin(TAU*5*q)))+.26*np.sin(TAU*(19*u-7*q))+.16*np.cos(TAU*(41*u+17*q))+.08*np.sin(TAU*(89*u-43*q))
    crack=np.exp(-np.abs(np.sin(TAU*(3*u+2*q+.16*np.sin(TAU*(2*u-q))+.075*np.sin(TAU*(11*u+7*q)))))*23)
    secondary=np.exp(-np.abs(np.sin(TAU*(7*u-3*q+.14*np.sin(TAU*(4*u+q)))))*34)
    pitting=.5+.5*np.sin(TAU*(79*u+37*q))*np.cos(TAU*(47*u-61*q))
    striae=np.exp(-np.abs(np.sin(TAU*(17*u+q+.25*np.sin(TAU*3*q))))*8)
    grooves=np.clip(crack*.8+secondary*.36,0,1)
    palette=np.array([[.115,.10,.080],[.19,.043,.045],[.39,.34,.26],[.135,.085,.155],[.095,.026,.031],[.38,.16,.025]])
    light=np.array([[.30,.24,.17],[.36,.096,.081],[.66,.59,.45],[.25,.16,.26],[.24,.063,.050],[.72,.38,.075]])
    mix=np.clip(.15+noise*.32+.15*pitting,0,.7)
    color=palette[r]*(1-mix[...,None])+light[r]*mix[...,None]
    color*=1-grooves[...,None]*np.choose(r,[.64,.73,.32,.55,.72,.28])[...,None]
    color*=1-.14*pitting[...,None];color*=1-striae[...,None]*np.choose(r,[.10,.36,.15,.25,.25,.15])[...,None]
    albedo=image('TrinityAlbedo.jpg',color,'JPEG','sRGB')
    relief=(.12*noise-.24*grooves+.085*(pitting-.5)-.10*striae*(r==1))[::2,::2]
    dx=(np.roll(relief,-1,1)-np.roll(relief,1,1))*1.6;dy=np.gradient(relief,axis=0)*1.8
    normal=np.stack((-dx,-dy,np.ones_like(relief)),2);normal/=np.linalg.norm(normal,axis=2)[...,None]
    nm=image('TrinityNormal.png',normal*.5+.5,'PNG','Non-Color')
    metallic=np.clip(np.choose(r,[.14,.011,.015,.02,.008,.018])+.055*noise-.10*grooves,0,1)[::2,::2]
    ao=np.clip(1-.48*grooves-.17*pitting,.36,1)[::2,::2]
    smooth=np.clip(np.choose(r,[.29,.52,.25,.33,.44,.25])+.11*noise-.16*grooves,.06,.65)[::2,::2]
    pm=image('TrinityPacked.png',np.stack((metallic,ao,np.zeros_like(ao),smooth),2),'PNG','Non-Color')
    m=bpy.data.materials.new('Nightmare organic weathered PBR');m.use_nodes=True;nt=m.node_tree;bs=nt.nodes.get('Principled BSDF')
    t=nt.nodes.new('ShaderNodeTexImage');t.image=albedo;nt.links.new(t.outputs['Color'],bs.inputs['Base Color'])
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
        scaled=lo+(src-src.min(0))/sp*(hi-lo)
        rr=np.linalg.norm(scaled[:,:2],axis=1);limit=RADII[name]-.00015
        scaled[:,:2]*=np.minimum(1,limit/np.maximum(rr,1e-10))[:,None]
        assert np.allclose(scaled.min(0),lo,atol=.00005) and np.allclose(scaled.max(0),hi,atol=.00005),(name,scaled.min(0),scaled.max(0))
        # Prevent accidental microscopic vertex-to-vertex contacts between
        # separate closed authored components. Move only a non-extremal,
        # non-marker component by <=0.2mm: no change in topology, hit envelope,
        # UV layout or perceptible silhouette. This is intentionally local to Reaper.
        if name=='GraveReaper':
            parent=list(range(len(scaled)))
            def find(i):
                while parent[i]!=i:
                    parent[i]=parent[parent[i]];i=parent[i]
                return i
            for face in self.f:
                r=find(face[0])
                for i in face[1:]:parent[find(i)]=r
            groups={}
            for i in range(len(scaled)):groups.setdefault(find(i),[]).append(i)
            marked=set()
            for face,coords in zip(self.f,self.uv):
                if any(v>5/6 for _,v in coords):marked.add(find(face[0]))
            def contacts(points):
                owners={}
                for root,ids in groups.items():
                    for i in ids:owners.setdefault(tuple(np.rint(points[i]*1e5).astype(np.int64)),set()).add(root)
                return {k:rs for k,rs in owners.items() if len(rs)>1}
            before=contacts(scaled);moves=0
            while before:
                roots=set.union(*before.values())
                resolved=False
                for root in sorted(roots,key=lambda r:(len(groups[r]),r)):
                    if root in marked:continue
                    ids=groups[root]
                    # Do not shift extremal geometry defining the signed AABB.
                    if np.any(np.abs(scaled[ids]-lo)<.00001) or np.any(np.abs(scaled[ids]-hi)<.00001):continue
                    for axis in (0,1,2):
                        for sign in (-1,1):
                            trial=scaled.copy();trial[ids,axis]+=sign*.0002
                            if np.any(trial[ids]<lo) or np.any(trial[ids]>hi) or np.linalg.norm(trial[ids,:2],axis=1).max()>RADII[name]-.00005:continue
                            new=contacts(trial)
                            if len(new)<len(before):
                                scaled=trial;before=new;moves+=1;resolved=True;break
                        if resolved:break
                    if resolved:break
                assert resolved and moves<=12,('Unable to separate microscopic contact',name,len(before))
            print(name,'microscopic component translations (0.2 mm):',moves,flush=True)
        assert np.allclose(scaled.min(0),lo,atol=.00005) and np.allclose(scaled.max(0),hi,atol=.00005)
        self.v=scaled.tolist()
        mesh=bpy.data.meshes.new(name);mesh.from_pydata(self.v,[],self.f);mesh.update();assert not mesh.validate()
        uv=mesh.uv_layers.new(name='Nightmare atlas')
        for poly,coords in zip(mesh.polygons,self.uv):
            poly.use_smooth=True
            for i,t in zip(poly.loop_indices,coords):uv.data[i].uv=t
        bm=bmesh.new();bm.from_mesh(mesh)
        assert all(e.is_manifold for e in bm.edges),name+' boundary'
        bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free();mesh.update()
        ob=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(ob);mesh.materials.append(mat);return ob

def breaker():
    b=Builder()
    # Broad mineral shield: hooked sagittal crest and layered uneven shell; rear is exposed.
    b.ellipsoid((0,.03,.20),(.47,.35,.58),1,26,16,.10)
    b.ellipsoid((0,.05,-.36),(.33,.25,.30),4,24,14,.08)
    # Concave front armor plate loft: horned tapered perimeter, thick through-body profile.
    b.shell([(.13,.25,.32),(.03,.46,.54),(-.17,.54,.67),(-.38,.49,.65),(-.53,.39,.56),(-.58,.26,.43),(-.48,.20,.30),(-.20,.17,.22)],40,.18,0)
    # Dense central shield plate covers the front tissue opening; explicit armored face.
    b.ellipsoid((-.025,-.49,-.06),(.275,.11,.44),0,16,12,.17)
    # Overlapping angular scute ridges converge off-center; avoid a smooth circular shield.
    for side in (-1,1):
        for j in range(3):
            z=-.08+j*.24
            b.bezier([(side*.12,-.49,z+.24),(side*.37,-.58,z+.16),(side*.45,-.48,z+.04),(side*.22,-.43,z-.11)],.070,.014,8,8,2,.75,.48,.12)
        # Exposed rear ribs & red muscle tendons.
        for j in range(3):
            z=-.15+j*.24
            b.bezier([(side*.08,.32,z-.06),(side*.31,.40,z+.10),(side*.38,.32,z+.17),(side*.30,.20,z+.08)],.042,.006,10,8,1,.75,.72)
        # Broad shoulders and disproportionately heavy low fists, bony knuckle blades.
        b.bezier([(side*.40,.01,.58),(side*.63,.04,.48),(side*.62,-.13,.10),(side*.64,-.25,-.22)],.18,.13,14,12,0,.70,.85,.10)
        b.ellipsoid((side*.62,-.18,-.21),(.18,.22,.21),0,22,12,.15)
        for j in range(3):
            x=side*.62+(j-1)*.075
            b.bezier([(x,-.30,-.18),(x,-.42,-.22),(x,-.45,-.36),(x*.95,-.40,-.40)],.041,.006,8,8,2,.75,.58,.09)
        # Short heavy digitigrade legs.
        b.bezier([(side*.22,.05,-.35),(side*.31,-.04,-.56),(side*.30,.09,-.72),(side*.27,.04,-.93)],.14,.085,12,12,1,.72,.83,.08)
        b.ellipsoid((side*.27,-.06,-.95),(.14,.20,.11),0,20,12,.09)
        for j in range(2):
            x=side*.27+(j-.5)*.11
            b.bezier([(x,-.16,-.95),(x,-.25,-.99),(x,-.28,-1.03),(x,-.26,-1.05)],.045,.007,7,8,2,.70,.62)
    # Recessed rear weak spot: a small ochre scar in red tissue, not luminous eye.
    b.ellipsoid((0,.54,.24),(.15,.10,.15),4,24,14,.05)
    b.bezier([(-.055,.61,.20),(-.025,.64,.27),(.025,.64,.29),(.055,.61,.24)],.021,.014,8,10,5,.75,.65)
    b.bezier([(0,.24,-.36),(0,.39,-.06),(.02,.40,.37),(-.01,.31,.60)],.076,.039,14,10,2,.75,.68)
    # Head with skull ridge low behind towering off-axis horn crest.
    b.ellipsoid((-.04,-.01,.71),(.19,.20,.22),4,22,12,.06)
    b.bezier([(-.15,-.15,.77),(-.31,-.18,.94),(-.25,-.25,1.08),(-.08,-.29,1.03)],.075,.008,12,10,2,.7,.62,.12)
    b.bezier([(.07,-.20,.70),(.31,-.26,.90),(.34,-.32,.93),(.27,-.34,.83)],.068,.009,11,10,0,.75,.65,.09)
    return b

def mother():
    b=Builder()
    # Hollow, elongated hood opening: face nested deep in calcified purple membrane.
    b.shell([(.43,.11,.24),(.34,.26,.42),(.18,.36,.56),(-.03,.39,.61),(-.25,.33,.50),(-.45,.29,.43),(-.52,.23,.36),(-.38,.18,.29),(-.15,.15,.23),(.12,.11,.20)],48,.13,3)
    b.ellipsoid((0,-.21,.38),(.21,.16,.29),2,28,18,.07)
    b.ellipsoid((0,-.33,.35),(.13,.09,.19),4,24,14,.04)
    # Angular orbital hollows, broken asymmetric jaw with dangling lower fangs.
    for s in (-1,1):
        b.bezier([(s*.05,-.30,.53),(s*.20,-.35,.54),(s*.22,-.41,.38),(s*.10,-.44,.28)],.045,.006,10,10,2,.8,.58,.08)
        for j in range(3):
            x=s*(.038+j*.044)
            b.bezier([(x,-.39,.31),(x,-.42,.27),(x*.94,-.44,.20),(x*.82,-.43,.17)],.019,.003,7,8,2,.8,.72)
        # Torn curled hood seams, thin ridges converge above the forehead.
        for j in range(3):
            b.bezier([(s*.18,.10,.55-j*.07),(s*.43,-.02,.52-j*.20),(s*.44,-.29,.17-j*.18),(s*.32,-.35,-.10-j*.19)],.037,.005,13,10,3,.75,.62,.10)
    b.ellipsoid((0,.06,-.10),(.25,.26,.43),1,26,16,.07)
    # Rib cage and hanging limbs, uneven curved silhouettes.
    for s in (-1,1):
        for j in range(3):
            z=.03-j*.18
            b.bezier([(s*.05,.10,z),(s*.28,.14,z+.09),(s*.30,-.19,z-.08),(s*.09,-.27,z-.15)],.038,.007,11,10,2,.72,.63,.08)
        b.bezier([(s*.27,.07,.07),(s*.52,.10,-.26),(s*.65,-.08,-.60),(s*.47,-.28,-.85)],.095,.019,17,12,1,.72,.80,.07)
        for j in range(3):
            z=-.75-j*.056; x=s*(.45+j*.045)
            b.bezier([(x,-.23,z),(x*1.12,-.32,z-.11),(x*.92,-.42,z-.16),(x*.66,-.42,z-.23)],.029,.004,11,10,2,.75,.65)
    for i in range(5):
        a=TAU*(i+.22)/5;dx,dy=math.cos(a),math.sin(a)
        b.bezier([(.17*dx,.15*dy,-.26),(.35*dx,.22*dy,-.54),(.55*dx+.04*math.sin(i),.40*dy,-.78),(.45*dx,.45*dy,-1.10+.15*math.sin(i*2))],.051,.004,16,10,3,.7,.75,.14)
    # Front weak core below jaw, muted ochre line framed by the organic scar.
    b.ellipsoid((0,-.46,.05),(.104,.055,.096),4,22,12,.04)
    b.bezier([(-.045,-.52,.05),(-.015,-.54,.08),(.023,-.54,.08),(.045,-.52,.05)],.016,.009,8,8,5,.7,.52)
    # Tall irregular cowl tips.
    b.bezier([(-.19,.10,.56),(-.29,.16,.76),(-.20,-.03,.94),(-.08,-.22,.91)],.055,.008,10,10,3,.75,.62)
    b.bezier([(.19,.15,.56),(.31,.18,.71),(.30,-.02,.78),(.24,-.19,.72)],.049,.005,10,10,3,.75,.62)
    return b

def reaper():
    b=Builder()
    # Low, elongated ribbed chitin abdomen: pronounced forward jaw, exposed shoulder joint.
    b.shell([(.61,.08,.08),(.52,.20,.15),(.28,.29,.24),(.00,.32,.26),(-.16,.27,.19),(-.28,.20,.15),(-.34,.12,.10),(-.15,.08,.06),(.18,.045,.04)],36,.14,0)
    b.ellipsoid((0,-.18,-.02),(.22,.25,.14),1,26,14,.08)
    b.shell([(-.24,.12,.08),(-.37,.19,.15),(-.53,.20,.13),(-.62,.16,.09),(-.66,.08,.06),(-.48,.07,.04)],32,.11,4)
    for s in (-1,1):
        # Four staggered long bent spider limbs, hard rusty bone claws and thin knee hinges.
        for j in range(2):
            y=.24-j*.44
            b.bezier([(s*.22,y,.06),(s*.40,y+.10,.20),(s*.54,y-.02,.13),(s*.56,y-.10,-.05)],.071,.028,13,10,0,.7,.68,.09)
            b.bezier([(s*.56,y-.10,-.05),(s*.62,y-.17,-.14),(s*.52,y-.24,-.31),(s*.45,y-.36,-.40)],.043,.005,13,10,2,.76,.58,.07)
        # Long raptorial front hook, serrations along the blade.
        b.bezier([(s*.15,-.20,.05),(s*.36,-.32,.15),(s*.48,-.52,.03),(s*.29,-.73,-.17)],.080,.025,15,12,0,.68,.70,.08)
        b.bezier([(s*.29,-.71,-.17),(s*.25,-.78,-.29),(s*.14,-.61,-.32),(s*.10,-.55,-.23)],.065,.005,12,12,2,.76,.52,.11)
        for j in range(3):
            b.bezier([(s*(.28-j*.04),-.70+j*.065,-.20),(s*(.22-j*.03),-.71+j*.075,-.25),(s*(.17-j*.025),-.66+j*.075,-.24),(s*(.15-j*.02),-.62+j*.075,-.20)],.021,.003,7,8,2,.75,.68)
        # Bony face jaws and narrow teeth set in separate dark fleshy edge.
        b.bezier([(s*.15,-.36,-.02),(s*.21,-.51,-.08),(s*.15,-.63,-.17),(s*.07,-.68,-.10)],.042,.005,10,10,2,.75,.68)
        for j in range(3):
            x=s*(.035+j*.044)
            b.bezier([(x,-.52,.03),(x,-.58,-.02),(x*.94,-.62,-.055),(x*.82,-.59,-.085)],.017,.003,7,8,2,.75,.65)
    # Exposed weak forward neck joint, muted ochre tendon seam and dark rim.
    b.ellipsoid((0,-.66,-.13),(.08,.055,.075),1,22,12,.03)
    b.bezier([(-.038,-.70,-.13),(-.012,-.73,-.11),(.020,-.73,-.11),(.038,-.70,-.13)],.015,.008,8,8,5,.7,.58)
    # Rear spine tapered stinger, layered profile.
    for j in range(3):
        y=.10+j*.13
        b.bezier([(0,y,.19),(.03,y+.11,.29),(-.02,y+.20,.33),(0,y+.23,.27)],.047,.005,9,10,0,.72,.66,.08)
    return b

def export(obj,name,components):
    # RCW1 float32 source accommodates actual 4m giant; identical UEM1 author axes.
    m=obj.data;m.calc_loop_triangles();uv=m.uv_layers.active.data;data=[];indices=[];lookup={}
    def xyz(v):return (v.x,v.z,-v.y)
    for tri in m.loop_triangles:
        for i in tri.loops:
            l=m.loops[i];p=xyz(m.vertices[l.vertex_index].co);n=xyz(m.corner_normals[i].vector);u=uv[i].uv
            record=struct.pack('<8f',*p,*n,*u)
            if record not in lookup:lookup[record]=len(data);data.append(record)
            indices.append(lookup[record])
    assert len(data)<32000 and len(indices)//3<=BUDGET[name],(name,len(data),len(indices)//3)
    v=np.array([struct.unpack('<8f',q) for q in data]);t=np.array(indices).reshape(-1,3)
    q=v[t,:3];cross=np.cross(q[:,1]-q[:,0],q[:,2]-q[:,0]);assert (np.linalg.norm(cross,axis=1)>1e-10).all(),name+' degenerate'
    duv=v[t,6:];area=(duv[:,1,0]-duv[:,0,0])*(duv[:,2,1]-duv[:,0,1])-(duv[:,1,1]-duv[:,0,1])*(duv[:,2,0]-duv[:,0,0])
    assert (np.abs(area)>1e-10).all(),name+' degenerate UV'
    assert np.all((v[:,6:]>=0)&(v[:,6:]<=1)) and np.allclose(np.linalg.norm(v[:,3:6],axis=1),1,atol=.0001)
    edges=Counter();dirs=Counter()
    for tri in q:
        points=[tuple(x) for x in tri]
        for x,y in zip(points,points[1:]+points[:1]):
            e=tuple(sorted((x,y)));edges[e]+=1;dirs[e]+=1 if x<y else -1
    assert all(n==2 for n in edges.values()) and all(n==0 for n in dirs.values()),name+' welded edge manifold'
    volume=float(np.einsum('ij,ij->i',q[:,0],np.cross(q[:,1],q[:,2])).sum()/6);assert volume>0
    radius=max(math.hypot(x[0],x[2]) for x in v);assert radius<=RADII[name],(name,radius)
    amber=v[v[:,7]>5/6,:3]
    assert len(amber)>8
    center=(amber.min(0)+amber.max(0))/2;markerUEcm=[float(center[2]*100),float(center[0]*100),float(center[1]*100)]
    print(name,'amber marker UE cm',markerUEcm,flush=True)
    file=OUT/(name+'.bytes');file.write_bytes(struct.pack('<4sII',b'RCW1',len(data),len(indices))+b''.join(data)+struct.pack('<'+'H'*len(indices),*indices))
    result=dict(vertices=len(data),triangles=len(indices)//3,closed_edges=len(edges),components=components,markerUEcm=markerUEcm,horizontalRadiusM=radius,volume=round(volume,6),unityBounds=[[float(v[:,i].min()),float(v[:,i].max())] for i in range(3)],sha256=hashlib.sha256(file.read_bytes()).hexdigest())
    print(name,result,flush=True);return result
report={};objects=[];mat=material()
for name,fn in [('BoneBreaker',breaker),('WhisperMother',mother),('GraveReaper',reaper)]:
    b=fn();ob=b.normalized_mesh(name,mat);report[name]=export(ob,name,b.components);objects.append(ob)
# Authored local origin untouched; source stage objects separated only by transforms.
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'NightmareTrinity.blend'),compress=True)
(OUT/'report.json').write_text(json.dumps(report,indent=2)+'\n')
print('BLENDER NIGHTMARE TRINITY PASS')
