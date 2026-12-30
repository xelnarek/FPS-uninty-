"""Original 1.30 Blender sculpt: six shared, layered enemy armor meshes.
Run blender -b -t 4 --python Art/Blender/build_enemy_armor130.py -- --root . --preview /tmp/armor.png
The UEM1 binary stores one mesh, one material/renderer per existing shell.
No external assets and no gameplay/collider changes.
"""
import argparse, math, sys, struct, json, hashlib, uuid
from pathlib import Path
import bpy, bmesh, numpy as np
from mathutils import Vector

p=argparse.ArgumentParser()
p.add_argument('--root',default='.')
p.add_argument('--preview',default='')
A=p.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
ROOT=Path(A.root).resolve()
OUT=ROOT/'Assets/Resources/BlenderEnemies'
SRC=ROOT/'Art/Blender'
TAU=math.tau

def spec(profile, rings, sides, limits, colors, style, plates, budget=2500, atlas=512):
    return dict(profile=profile,rings=rings,sides=sides,limits=limits,colors=colors,style=style,plates=plates,budget=budget,atlas=atlas)

squid=[(.21,-.76,.20),(.43,-.62,.35),(.57,-.35,.48),(.62,-.06,.55),(.56,.25,.53),(.46,.49,.43),(.24,.72,.24),(.035,.80,.035)]
SPECS={
    'Veil':spec([(.22,-1.10,.25),(.65,-.93,.48),(.92,-.50,.68),(1.13,-.11,.76),(1.01,.35,.82),(.83,.78,.62),(.43,1.10,.36),(.045,1.22,.045)],35,48,(1.22,1.22,.89),((.23,.20,.29),(.75,.49,.27),(.055,.032,.08)),3,16,2500,1024),
    'Oracle':spec([(.10,-.95,.13),(.49,-.76,.44),(.80,-.39,.64),(.87,.0,.74),(.78,.40,.60),(.45,.73,.39),(.05,.93,.05)],34,48,(.95,.95,.80),((.25,.25,.43),(.81,.57,.23),(.065,.065,.13)),2,12,2500,1024),
    'Tide':spec([(.26,-.76,.23),(.59,-.60,.53),(.60,-.36,.54),(.48,-.04,.45),(.40,.27,.39),(.28,.50,.30),(.15,.71,.18),(.035,.80,.045)],32,44,(.675,.80,.60),((.20,.43,.42),(.76,.52,.24),(.05,.12,.15)),4,14,2300,1024),
    'Squid':spec(squid,32,44,(.675,.80,.60),((.27,.53,.45),(.79,.65,.32),(.075,.16,.15)),0,10,2050),
    'Spider':spec([(.06,-.34,.08),(.28,-.26,.32),(.46,-.10,.42),(.51,.03,.43),(.43,.19,.36),(.27,.30,.24),(.02,.35,.02)],30,40,(.54,.35,.455),((.42,.24,.23),(.88,.36,.15),(.11,.065,.065)),1,10,1950),
    'Centipede':spec([(.07,-.30,.08),(.32,-.23,.25),(.44,-.09,.35),(.47,.08,.37),(.36,.25,.29),(.06,.32,.06)],19,32,(.52,.32,.41),((.28,.32,.25),(.76,.42,.18),(.075,.09,.07)),5,8,1050),
}

def profile(s,t):
    v=s['profile']; f=max(0,min(1,t))*(len(v)-1); j=min(int(f),len(v)-2); a=f-j
    b,p,q,d=v[max(0,j-1)],v[j],v[j+1],v[min(len(v)-1,j+2)]
    def curve(k):
        x=.5*(2*p[k]+(-b[k]+q[k])*a+(2*b[k]-5*p[k]+4*q[k]-d[k])*a*a+(-b[k]+3*p[k]-3*q[k]+d[k])*a*a*a)
        return min(max(x,min(p[k],q[k])),max(p[k],q[k]))
    return curve(0),p[1]+(q[1]-p[1])*a,curve(2)

def waves(t,a,st):
    harmonics=(9,6,7,5,8,5)[st]; twist=(.9,.7,-4.8,1.1,-3.1,.4)[st]; rows=(5,6,4,4,9,4)[st]
    main=math.cos(harmonics*a+twist*t)
    flutes=max(0,main)**3
    seam=max(0,math.cos(TAU*(rows*t+.18*math.sin(3*a+st))))**10
    rib=max(0,math.cos(2*harmonics*a+twist*t*1.7+.55*math.sin(5*t)))**10
    # Deeply cut joints around separate armor pieces, not a featureless lathe.
    if st==0:return .89+.17*flutes-.052*seam+.055*rib
    if st==2:return .80+.22*flutes-.085*seam+.07*rib
    if st==3:return .84+.19*flutes-.055*seam+.05*rib
    if st==4:return .84+.13*flutes-.14*seam+.05*rib
    return .86+.16*flutes-.10*seam+.04*rib

def surface(s,t,a,offset=0):
    rx,y,rz=profile(s,t); st=s['style']
    twist=(.11*math.sin(t*TAU) if st in (0,4) else .045*t)
    r=waves(t,a,st)+offset
    x=rx*math.cos(a+twist)*r; z=rz*math.sin(a+twist)*r
    # Preserve the frontal weak-point and socket clearance from the previous shells.
    if z>0:
        if st==1:z*=1-.15*math.exp(-((y+.03)/.15)**2)*math.exp(-(x/.23)**2)
        elif st==2:z*=1-.24*math.exp(-((y-.15)/.48)**2)*math.exp(-(x/.48)**2)
        elif st==3:z*=1-.22*math.exp(-((y-.35)/.48)**2)*math.exp(-(x/.52)**2)
        elif st==4:z*=1-.13*math.exp(-(y/.30)**2)*math.exp(-(x/.27)**2)
    lim=s['limits']
    return (max(-lim[0],min(lim[0],x)),-max(-lim[2],min(lim[2],z)),y)

def texture(name,s):
    n=s['atlas']; y,x=np.mgrid[0:n,0:n]/float(n); a=x*TAU; st=s['style']
    h=(9,6,7,5,8,5)[st];tw=(.9,.7,-4.8,1.1,-3.1,.4)[st];rows=(5,6,4,4,9,4)[st]
    pattern=np.cos(h*a+tw*y)
    seam=np.maximum(0,np.cos(TAU*(rows*y+.18*np.sin(3*a+st))))**12
    rib=np.maximum(0,np.cos(2*h*a+tw*y*1.7+.55*np.sin(5*y)))**14
    # Interlocking chevrons, engraved filigree, worn metal flecks and mineral pits.
    zig=np.maximum(0,np.cos(TAU*(rows*y+.27*np.abs(np.sin(h*a*.5+tw*y)))))**25
    cut=np.maximum(0,np.cos(h*a+tw*y+.54))**24 * (.30+.70*np.sin(np.pi*y)**2)
    fine=(np.sin(73*a+11*np.sin(29*y))+np.sin(37*a-TAU*43*y)+np.sin(53*a+TAU*31*y))/3
    patina=.045*fine+.045*np.sin(11*a+TAU*7*y)*np.cos(21*a-TAU*3*y)
    cracks=np.maximum(0,np.sin(31*a+TAU*18*y+np.sin(5*a)*2.1))**36*np.maximum(0,np.sin(19*a-TAU*13*y))**7
    f=(.72+.18*pattern+.22*y+patina)[...,None]
    base=np.array(s['colors'][0])[None,None,:]*f
    dark=np.array(s['colors'][2])[None,None,:]; gold=np.array(s['colors'][1])[None,None,:]
    shade=np.clip(.73*seam+.24*cracks,0,.92)[...,None]
    color=(base*(1-shade)+dark*shade)
    inlay=np.clip(.24*cut+.16*zig+.13*rib,0,.52)[...,None]
    color=np.clip(color*(1-inlay)+gold*inlay,0,1)
    # Veil's front is a funerary mask, rather than a uniform tiled mantle.
    if st==3:
        angle=np.arctan2(np.sin(a-np.pi*.5),np.cos(a-np.pi*.5))
        brow=np.maximum(0,np.cos(TAU*(2.5*y-.19*np.abs(angle))))**28*np.exp(-(angle/.95)**4)*np.exp(-((y-.63)/.32)**4)
        runes=np.maximum(0,np.sin(34*a+TAU*16*y))**32*np.exp(-(angle/.22)**4)*np.exp(-((y-.31)/.22)**4)
        detail=np.clip(.38*brow+.22*runes,0,.55)[...,None];color=color*(1-detail)+gold*detail
    # Tide is corroded and striated in horizontal wave bands, not the squid palette.
    if st==4:
        tarnish=(.5+.5*np.sin(7*a-TAU*4*y+2*np.sin(3*a)))**3
        algae=np.array((.12,.28,.21))[None,None,:]
        color=color*(1-.24*tarnish[...,None])+algae*.24*tarnish[...,None]
    def img(label,pix,file,fmt,space):
        hh,ww=pix.shape[:2]; image=bpy.data.images.new(label,ww,hh,alpha=False)
        image.colorspace_settings.name=space
        rgba=np.concatenate((pix,np.ones((hh,ww,1))),axis=2).astype(np.float32)
        image.pixels.foreach_set(rgba.flatten());image.filepath_raw=str(file);image.file_format=fmt
        bpy.context.scene.render.image_settings.quality=91;image.save();image.pack();return image
    diffuse=img(name+' engraved armor',color,OUT/(name+'Plating.jpg'),'JPEG','sRGB')
    # Preserve periodic U; normal maps are half the atlas size and encoded linear.
    height=(.12*pattern-.34*seam+.22*cut+.14*zig+.12*rib-.08*cracks+patina)[::2,::2]
    dx=(np.roll(height,-1,axis=1)-np.roll(height,1,axis=1))*1.18
    dy=np.gradient(height,axis=0)*1.95
    normal=np.stack((-dx,-dy,np.ones_like(height)),axis=2);normal/=np.linalg.norm(normal,axis=2)[...,None]
    normal=img(name+' etched relief',normal*.5+.5,OUT/(name+'Normal.png'),'PNG','Non-Color')
    mat=bpy.data.materials.new(name+' combat armor');mat.use_nodes=True
    nd=mat.node_tree.nodes;lk=mat.node_tree.links; bs=nd.get('Principled BSDF')
    tex=nd.new('ShaderNodeTexImage');tex.image=diffuse;lk.new(tex.outputs['Color'],bs.inputs['Base Color'])
    normaltex=nd.new('ShaderNodeTexImage');normaltex.image=normal
    normalnode=nd.new('ShaderNodeNormalMap');normalnode.inputs['Strength'].default_value=.82
    lk.new(normaltex.outputs['Color'],normalnode.inputs['Color']);lk.new(normalnode.outputs['Normal'],bs.inputs['Normal'])
    bs.inputs['Metallic'].default_value=(.24,.17,.48,.56,.34,.33)[st]
    bs.inputs['Roughness'].default_value=(.48,.46,.39,.39,.43,.46)[st]
    return mat

def sculpt(name,s):
    verts=[];faces=[];uvs=[]; R=s['rings']; N=s['sides']
    def vertex(t,a,o=0):
        verts.append(surface(s,t,a,o));return len(verts)-1
    def face(ids,coords):faces.append(ids);uvs.append(coords)
    def uv(t,a):return (a/TAU,t)
    for i in range(R):
        for j in range(N):vertex(i/(R-1),TAU*j/N)
    for i in range(R-1):
        for j in range(N):
            k=(j+1)%N; a=i*N+j;b=i*N+k;c=(i+1)*N+j;d=(i+1)*N+k
            face((a,c,d,b),((j/N,i/(R-1)),(j/N,(i+1)/(R-1)),((j+1)/N,(i+1)/(R-1)),((j+1)/N,i/(R-1))))
    bottom=len(verts);verts.append((0,0,s['profile'][0][1]));top=len(verts);verts.append((0,0,s['profile'][-1][1]))
    for j in range(N):
        k=(j+1)%N;face((bottom,j,k),((.5,0),(j/N,0),((j+1)/N,0)));face((top,(R-1)*N+k,(R-1)*N+j),((.5,1),((j+1)/N,1),(j/N,1)))
    # Sculpt curved plates as capped embossed armor pieces over each base shell.
    # Their inner rim intersects the core, so no floating or detached armor.
    # The front gap around the old iris is intentional.
    plate_ct=s['plates'];st=s['style'];L=12 if name in ('Veil','Oracle','Tide') else 10
    rows=2 if plate_ct<=12 else 3
    for i in range(plate_ct):
        row=i%rows; ring=i//rows
        count=(plate_ct-1-row)//rows+1
        center=(ring+.24+row*.40)*TAU/count
        # Avoid UV seam and frontal eye; move side plates outwards, not forwards.
        center=(center+.2)%TAU
        front=(center-math.pi*.5+math.pi)%TAU-math.pi
        if abs(front)<.61: center=math.pi*.5+(.82 if front>=0 else -.82)
        center=max(.38,min(TAU-.38,center))
        t=(.30,.57,.76)[row] if rows==3 else (.31,.65)[row]
        span_a=(.23,.27,.30,.24,.35,.28)[st];span_t=(.17,.115,.15,.19,.075,.13)[st]
        if name=='Centipede':span_a=.26;span_t=.105
        ridge=(.09,.12,.16,.13,.13,.13)[st]
        # An asymmetric pointed trailing edge gives each plate a distinctive cut.
        coords=[];ids=[]
        for r,offset in ((1.0,-.013),(.56,ridge)):
            row_ids=[];row_uv=[]
            for j in range(L):
                phi=j*TAU/L;ct=math.cos(phi);sn=math.sin(phi)
                # Make angular blade tips, narrow vertical mask panels and gill scales.
                taper=(.62+.38*abs(sn)) if st in (2,3) else (.80+.20*math.cos(2*phi+st))
                aa=center+span_a*r*ct*taper
                if st==2: aa+=.05*r*sn
                elif st==3: aa+=.09*r*sn*math.sin(center-math.pi*.5)
                elif st==4: aa+=.04*r*sn
                tt=t+span_t*r*sn*(1.0+.18*math.sin(phi)+(.23*abs(sn) if st in (2,3) else 0))
                tt=max(.07,min(.93,tt));aa=max(.02,min(TAU-.02,aa))
                row_ids.append(vertex(tt,aa,offset*(.92+.08*math.cos(3*phi))))
                row_uv.append(uv(tt,aa))
            ids.append(row_ids);coords.append(row_uv)
        high=vertex(t,center,ridge*.92);low=vertex(t,center,-.027)
        for j in range(L):
            k=(j+1)%L
            face((ids[0][j],ids[0][k],ids[1][k],ids[1][j]),(coords[0][j],coords[0][k],coords[1][k],coords[1][j]))
            face((ids[1][j],ids[1][k],high),(coords[1][j],coords[1][k],uv(t,center)))
            face((ids[0][k],ids[0][j],low),(coords[0][k],coords[0][j],uv(t,center)))
    mesh=bpy.data.meshes.new(name+' layered sculpt');mesh.from_pydata(verts,[],faces);mesh.update()
    assert not mesh.validate(),name+' invalid mesh'
    lay=mesh.uv_layers.new(name='Plating UV')
    for poly,co in zip(mesh.polygons,uvs):
        poly.use_smooth=True
        for loop,val in zip(poly.loop_indices,co):lay.data[loop].uv=val
    # Recalculate coherent outward normals on each closed component; preserve UVs.
    bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free();mesh.update()
    obj=bpy.data.objects.new(name+' - articulated chitin and metal armor',mesh);bpy.context.collection.objects.link(obj)
    obj.data.materials.append(texture(name,s));return obj

def export(obj,name,s):
    mesh=obj.data;mesh.calc_loop_triangles();uv=mesh.uv_layers.active.data
    out=[];idx=[];lookup={}
    def q(v,scale=10000):return int(round(v*scale))
    def xyz(v):return (v.x,v.z,-v.y)
    for tri in mesh.loop_triangles:
        for i in tri.loops:
            l=mesh.loops[i];p=xyz(mesh.vertices[l.vertex_index].co);n=xyz(mesh.corner_normals[i].vector);t=uv[i].uv
            packed=tuple(q(k) for k in p)+tuple(max(-32767,min(32767,q(k,32767))) for k in n)+tuple(max(0,min(65535,q(k,65535))) for k in t)
            if packed not in lookup:lookup[packed]=len(out);out.append(packed)
            idx.append(lookup[packed])
    assert len(out)<=s['budget'],(name,len(out),s['budget'])
    for v in out:
        for k in range(3):assert abs(v[k]/10000)<=s['limits'][k]+.0002,(name,k,v[k])
        assert .98<math.sqrt(sum((k/32767)**2 for k in v[3:6]))<1.02
    file=OUT/(name+'.bytes')
    with file.open('wb') as f:
        f.write(struct.pack('<4sII',b'UEM1',len(out),len(idx)))
        for v in out:f.write(struct.pack('<6h2H',*v))
        f.write(struct.pack('<'+'H'*len(idx),*idx))
    return dict(vertices=len(out),triangles=len(idx)//3,min=[min(v[k] for v in out)/10000 for k in range(3)],max=[max(v[k] for v in out)/10000 for k in range(3)],uv=True,bytes=file.stat().st_size,components=s['plates']+1,budget=s['budget'],atlas=s['atlas'],normal=s['atlas']//2)

def guid(name):return uuid.uuid5(uuid.NAMESPACE_URL,'https://emberabyss.local/armor130/'+name).hex
def metadata(name,s):
    f=OUT/(name+'.bytes.meta')
    if not f.exists():f.write_text('fileFormatVersion: 2\nguid: '+guid(f.name)+'\n')
    for suffix in ('Plating.jpg','Normal.png'):
        normal=suffix.startswith('Normal'); f=OUT/(name+suffix+'.meta')
        text=f.read_text() if f.exists() else (OUT/('Squid'+suffix+'.meta')).read_text()
        if not f.exists():
            import re
            text=re.sub(r'^guid: [0-9a-f]{32}$','guid: '+guid(f.name),text,count=1,flags=re.M)
        size=s['atlas']//2 if normal else s['atlas']
        # Android stays at previous 512/256, PC boss detail gains 1024/512.
        import re
        text=re.sub(r'(^  maxTextureSize: )\d+',lambda m:m[1]+str(size),text,flags=re.M)
        blocks=text.split('  - serializedVersion: 4')
        for i in range(1,len(blocks)):
            b=blocks[i]
            target=re.search(r'buildTarget: (\w+)',b)
            if not target:continue
            mobile=target[1]=='Android'; limit=min(size,256 if normal else 512) if mobile else size
            b=re.sub(r'(maxTextureSize: )\d+',lambda m:m[1]+str(limit),b,count=1)
            if mobile:b=re.sub(r'(overridden: )\d+',r'\g<1>1',b,count=1)
            blocks[i]=b
        text='  - serializedVersion: 4'.join(blocks)
        f.write_text(text)

bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
report=json.loads((SRC/'baseline_enemy_export_report.json').read_text())
objects=[]
for i,(name,s) in enumerate(SPECS.items()):
    ob=sculpt(name,s); report[name]=export(ob,name,s); metadata(name,s)
    ob.location=((i%3-1)*2.65,0,1.65 if i<3 else -1.32)
    objects.append(ob);print(name,report[name])
bpy.ops.wm.save_as_mainfile(filepath=str(SRC/'EnemyArmor130.blend'),compress=True)
(SRC/'enemy_export_report.json').write_text(json.dumps(report,indent=2)+'\n')

def simple(name,col,metal=0,rough=.45,glow=0):
    m=bpy.data.materials.new(name);m.use_nodes=True;n=m.node_tree.nodes.get('Principled BSDF')
    n.inputs['Base Color'].default_value=(*col,1);n.inputs['Metallic'].default_value=metal;n.inputs['Roughness'].default_value=rough
    if glow:n.inputs['Emission Color'].default_value=(*col,1);n.inputs['Emission Strength'].default_value=glow
    return m

# Preview-only eyes aid scale and demonstrate the kept frontal sockets.
for i,ob in enumerate(objects):
    name=list(SPECS)[i];cfg=SPECS[name]
    if name=='Veil':loc=(0,-1.13,.35);r=.27;color=(.47,.10,.80)
    elif name=='Oracle':loc=(0,-.88,.15);r=.24;color=(1,.55,.08)
    elif name=='Tide':loc=(0,-.65,0);r=.20;color=(.08,.65,.63)
    elif name=='Squid':loc=(0,-.60,.05);r=.13;color=(.23,.7,.41)
    elif name=='Spider':loc=(0,-.46,-.04);r=.11;color=(1,.35,.10)
    else:continue
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=r,location=ob.location+Vector(loc))
    eye=bpy.context.object;eye.scale=(1,.42,.82);eye.data.materials.append(simple(name+' preview focus',color,.1,.20,1.5))

def area(name,loc,energy,color,size):
    data=bpy.data.lights.new(name,'AREA');data.energy=energy;data.color=color;data.shape='DISK';data.size=size
    ob=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(ob);ob.location=loc
    ob.rotation_euler=(-ob.location).to_track_quat('-Z','Y').to_euler()
area('Warm relief key',(-4,-6,6),1400,(1,.69,.43),4.6)
area('Cool fill',(5,-4,2),1050,(.46,.72,1),4.5)
area('Sculpt rim',(0,4,4),1800,(.57,.79,1),4.0)
camera_data=bpy.data.cameras.new('Studio');camera=bpy.data.objects.new('Studio',camera_data);bpy.context.collection.objects.link(camera)
camera.location=(.2,-17,1.8);camera.rotation_euler=(Vector((0,0,0))-camera.location).to_track_quat('-Z','Y').to_euler()
camera_data.type='ORTHO';camera_data.ortho_scale=8.9
scene=bpy.context.scene;scene.camera=camera;scene.render.engine='CYCLES';scene.cycles.samples=48;scene.cycles.use_denoising=False
scene.render.resolution_x=1440;scene.render.resolution_y=1000;scene.render.resolution_percentage=100
scene.world.color=(.10,.10,.10);scene.view_settings.view_transform='AgX';scene.render.image_settings.file_format='PNG'
scene.render.filepath=A.preview or str(SRC/'enemy_armor130_preview.png');bpy.ops.render.render(write_still=True)
print('BLENDER ARMOR 1.30 EXPORT PASS',json.dumps(report))
