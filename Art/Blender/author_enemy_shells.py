"""Original Ember Abyss shell sculpt and material sheets, Blender 4.3+.
Run: blender -b -t 4 --python Art/Blender/author_enemy_shells.py -- --root .
The UEM1 export is quantized Blender mesh data (no external importer/plugin).
"""
import argparse, math, os, struct, sys, json
from pathlib import Path
import bpy
import numpy as np
from mathutils import Vector

def args():
    p = argparse.ArgumentParser()
    p.add_argument('--root', default='.')
    p.add_argument('--preview', default='')
    return p.parse_args(sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else [])
A = args(); ROOT = Path(A.root).resolve()
OUT = ROOT / 'Assets/Resources/BlenderEnemies'; OUT.mkdir(parents=True,exist_ok=True)
SRC = ROOT / 'Art/Blender'; SRC.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
TAU=math.tau

# Same envelope as 1.23.0, with intentional interior relief and asymmetric
# organic plates. Unity y is Blender z, Unity z = -Blender y.
SPECS={
'Squid': dict(profile=[(.21,-.76,.20),(.43,-.62,.35),(.57,-.35,.48),(.62,-.06,.55),(.56,.25,.53),(.46,.49,.43),(.24,.72,.24),(.035,.80,.035)],rings=32,sides=48,envelope=(.675,.60),colors=((.31,.60,.54),(.87,.64,.27),(.10,.18,.18)),style=0),
'Spider': dict(profile=[(.06,-.34,.08),(.28,-.26,.32),(.46,-.10,.42),(.51,.03,.43),(.43,.19,.36),(.27,.30,.24),(.02,.35,.02)],rings=27,sides=48,envelope=(.54,.455),colors=((.41,.25,.23),(.91,.42,.18),(.13,.085,.09)),style=1),
'Oracle': dict(profile=[(.10,-.95,.13),(.49,-.76,.44),(.80,-.39,.64),(.87,.0,.74),(.78,.40,.60),(.45,.73,.39),(.05,.93,.05)],rings=31,sides=52,envelope=(.95,.80),colors=((.26,.24,.43),(.80,.64,.35),(.075,.085,.15)),style=2),
}
def smooth_profile(profile,t):
    f=t*(len(profile)-1); j=min(int(f),len(profile)-2); a=f-j
    before=profile[max(0,j-1)]; p=profile[j]; q=profile[j+1]; after=profile[min(len(profile)-1,j+2)]
    def curve(k):
        x=.5*((2*p[k])+(-before[k]+q[k])*a+(2*before[k]-5*p[k]+4*q[k]-after[k])*a*a+(-before[k]+3*p[k]-3*q[k]+after[k])*a*a*a)
        return min(max(x,min(p[k],q[k])),max(p[k],q[k]))
    return curve(0),p[1]+(q[1]-p[1])*a,curve(2)

def relief(t,a,style):
    # Recessed sculpted bands, smooth shoulders; keep silhouette bounded.
    if style==0:
        flute=max(0,math.cos(6*a+2.6*t))**2.5
        gill=max(0,math.cos(TAU*(9*t+.15*math.sin(3*a))))**8
        ridge=max(0,math.cos(12*a-1.6*t))**8
        return .87+.19*flute-.12*gill*(1-t)*.7+.045*ridge*math.sin(math.pi*t)
    if style==1:
        plate=max(0,math.cos(6*a+.4*math.sin(t*7)))**2
        seams=max(0,math.cos(TAU*(6*t+.18*math.cos(2*a))))**10
        dorsal=max(0,math.cos(2*a))**7
        return .90+.13*plate-.14*seams+.07*dorsal*math.sin(math.pi*t)
    blade=max(0,math.cos(7*a-4.8*t))**3
    incision=max(0,math.cos(14*a-9.6*t))**10
    return .86+.24*blade-.075*incision+.035*math.sin(TAU*(3*t+.3*math.sin(2*a)))

def image_for(name, spec):
    n=512
    y,x=np.mgrid[0:n,0:n]/float(n)
    a=x*TAU
    style=spec['style']
    if style==0:
        pattern=np.cos(a*6+y*2.6)
        notch=np.maximum(0,np.cos(TAU*(9*y+.15*np.sin(3*a))))**8
        thread=np.maximum(0,np.cos(12*a-1.6*y))**13
        vein=thread*.67*(.45+.55*np.sin(y*np.pi)) + .15*np.maximum(0,np.cos(TAU*(9*y+.15*np.sin(3*a))+.8))**22
    elif style==1:
        pattern=np.cos(a*6+.4*np.sin(y*7))
        notch=np.maximum(0,np.cos(TAU*(6*y+.18*np.cos(2*a))))**10
        thread=np.maximum(0,np.cos(a*2))**18
        vein=np.maximum(0,np.sin(6*a+y*9))**18*.45+thread*.32 + .22*np.maximum(0,np.cos(TAU*(6*y+.18*np.cos(2*a))+.8))**18
    else:
        pattern=np.cos(a*7-4.8*y)
        notch=np.maximum(0,np.cos(14*a-9.6*y))**12
        thread=np.maximum(0,np.cos(7*a-4.8*y+.7))**22
        vein=thread*.8*(.55+.45*np.cos(y*math.pi)**2)+.18*np.maximum(0,np.sin(TAU*(4*y)+2*np.cos(7*a-4.8*y)))**26
    pores=(np.sin(47*a+11*np.sin(17*y))+np.sin(19*a-TAU*29*y)+np.sin(37*a+TAU*13*y))/3
    grit=.045*pores+.034*np.sin(11*a+TAU*7*y)*np.cos(21*a-TAU*3*y)
    tone=np.clip(.76+.18*pattern+.22*y+grit,0,1.3)[...,None]
    base=np.array(spec['colors'][0])[None,None,:]*tone
    dark=np.array(spec['colors'][2])[None,None,:]
    gold=np.array(spec['colors'][1])[None,None,:]
    c=base*(1-notch[...,None]*.70)+dark*notch[...,None]*.60
    c=c*(1-vein[...,None]*.48)+gold*vein[...,None]*.48
    c=np.clip(c,0,1)
    # Blender float image pixels are linear; PNG file receives sRGB encoding.
    rgb=c
    rgba=np.concatenate((rgb,np.ones((n,n,1))),axis=2).astype(np.float32)
    im=bpy.data.images.new(name+' hand layered plating',n,n,alpha=False)
    im.colorspace_settings.name='sRGB'
    im.pixels.foreach_set(rgba.flatten())
    im.filepath_raw=str(OUT/(name+'Plating.jpg')); im.file_format='JPEG'; bpy.context.scene.render.image_settings.quality=87; im.save()
    im.pack()
    # Tangent-space normal texture authored from the same etched surface.
    # Periodic U gradient, clamped V. Unity imports it as a normal map.
    h=(.19*pattern-.27*notch+.15*vein+grit)[::2,::2]
    dx=(np.roll(h,-1,axis=1)-np.roll(h,1,axis=1))*.42
    dy=np.gradient(h,axis=0)*.84
    norm=np.stack((-dx,-dy,np.ones_like(h)),axis=2)
    norm/=np.linalg.norm(norm,axis=2)[...,None]
    normal_rgb=(norm*.5+.5).astype(np.float32)
    normal_rgba=np.concatenate((normal_rgb,np.ones((256,256,1),dtype=np.float32)),axis=2)
    ni=bpy.data.images.new(name+' etched normal',256,256,alpha=False)
    ni.colorspace_settings.name='Non-Color';ni.pixels.foreach_set(normal_rgba.flatten())
    ni.filepath_raw=str(OUT/(name+'Normal.png'));ni.file_format='PNG';ni.save();ni.pack()
    return im

def material(name,img,style):
    m=bpy.data.materials.new(name+' plating'); m.use_nodes=True
    node=m.node_tree.nodes.get('Principled BSDF')
    tex=m.node_tree.nodes.new('ShaderNodeTexImage'); tex.image=img
    m.node_tree.links.new(tex.outputs['Color'],node.inputs['Base Color'])
    node.inputs['Metallic'].default_value=(.24,.17,.48)[style]
    node.inputs['Roughness'].default_value=(.48,.46,.39)[style]
    # Subtle material relief in the authored preview; geometry + atlas carry
    # the same look in the runtime's existing standard shader.
    bump=m.node_tree.nodes.new('ShaderNodeBump'); bump.inputs['Strength'].default_value=.22
    bump.inputs['Distance'].default_value=.024
    m.node_tree.links.new(tex.outputs['Color'],bump.inputs['Height'])
    m.node_tree.links.new(bump.outputs['Normal'],node.inputs['Normal'])
    return m

def create_shell(name,spec):
    pts=[]; faces=[]; uvs=[]; N=spec['sides']; R=spec['rings']; style=spec['style']
    for i in range(R):
        t=i/(R-1); rx,y,rz=smooth_profile(spec['profile'],t)
        for j in range(N):
            a=TAU*j/N; angle=a+(.11*math.sin(t*math.pi*2) if style==0 else .04*t)
            scale=relief(t,a,style)
            x=rx*math.cos(angle)*scale; z=rz*math.sin(angle)*scale
            # Spare existing eye/gems/weak points: sculpt front recesses, not
            # protrusions. Spider front head sits at z=.44, Oracle gem z=.88.
            if style==1 and z>0: z*=1-.15*math.exp(-((y+.03)/.15)**2)*math.exp(-(x/.23)**2)
            if style==2 and z>0: z*=1-.24*math.exp(-((y-.15)/.48)**2)*math.exp(-(x/.48)**2)
            x=max(-spec['envelope'][0],min(spec['envelope'][0],x)); z=max(-spec['envelope'][1],min(spec['envelope'][1],z))
            pts.append((x,-z,y))
    def face(ids,coords): faces.append(ids); uvs.append(coords)
    for i in range(R-1):
        for j in range(N):
            k=(j+1)%N; a=i*N+j; b=i*N+k; c=(i+1)*N+j; d=(i+1)*N+k
            face((a,c,d,b),((j/N,i/(R-1)),(j/N,(i+1)/(R-1)),((j+1)/N,(i+1)/(R-1)),((j+1)/N,i/(R-1))))
    bottom=len(pts); pts.append((0,0,spec['profile'][0][1])); top=len(pts); pts.append((0,0,spec['profile'][-1][1]))
    for j in range(N):
        k=(j+1)%N
        face((bottom,j,k),((.5,0),(j/N,0),((j+1)/N,0)))
        face((top,(R-1)*N+k,(R-1)*N+j),((.5,1),((j+1)/N,1),(j/N,1)))
    mesh=bpy.data.meshes.new(name+' sculpt');mesh.from_pydata(pts,[],faces);mesh.update()
    assert not mesh.validate(), 'invalid shell'
    uv=mesh.uv_layers.new(name='Plating UV')
    for poly,coords in zip(mesh.polygons,uvs):
        poly.use_smooth=True
        for loop,co in zip(poly.loop_indices,coords):uv.data[loop].uv=co
    mesh.update()
    obj=bpy.data.objects.new(name+' — sculpted carapace',mesh);bpy.context.collection.objects.link(obj)
    obj.data.materials.append(material(name,image_for(name,spec),style))
    return obj

def make_glyph(name, outline, thickness):
    # Extruded icon, front visible and symmetric. Double-bevel modifier is
    # evaluated into final geometry; no runtime mesh computation.
    n=len(outline); pts=[(x,-thickness*.5,z) for x,z in outline]+[(x,thickness*.5,z) for x,z in outline]
    # All outline coordinates are ordered CCW in (x,z): front -Y is outward.
    faces=[tuple(range(n)),tuple(reversed(range(n,2*n)))]
    for i in range(n):j=(i+1)%n;faces.append((i,n+i,n+j,j))
    me=bpy.data.meshes.new(name+' icon');me.from_pydata(pts,[],faces);me.update()
    ob=bpy.data.objects.new(name+' elite icon',me);bpy.context.collection.objects.link(ob)
    bevel=ob.modifiers.new('Hand-cut rounded edges','BEVEL');bevel.width=.018;bevel.segments=2
    normal=ob.modifiers.new('Plate normals','WEIGHTED_NORMAL')
    normal.keep_sharp=True
    bpy.context.view_layer.objects.active=ob; ob.select_set(True)
    bpy.ops.object.modifier_apply(modifier=bevel.name);bpy.ops.object.modifier_apply(modifier=normal.name)
    ob.select_set(False)
    uv=ob.data.uv_layers.new(name='Icon UV')
    for loop in ob.data.loops:
        pos=ob.data.vertices[loop.vertex_index].co;uv.data[loop.index].uv=((pos.x+.5),pos.z+.5)
    return ob

def export(obj,name,budget,limits):
    mesh=obj.data; mesh.calc_loop_triangles()
    uv=mesh.uv_layers.active.data; out=[]; indices=[]; lookup={}
    def q(v,scale=10000):return int(round(v*scale))
    def xyz(v):return (v.x,v.z,-v.y)
    for tri in mesh.loop_triangles:
        for i in tri.loops:
            l=mesh.loops[i]; p=xyz(mesh.vertices[l.vertex_index].co); n=xyz(mesh.corner_normals[i].vector); t=uv[i].uv
            packed=tuple(q(k) for k in p)+tuple(max(-32767,min(32767,q(k,32767))) for k in n)+tuple(max(0,min(65535,q(k,65535))) for k in t)
            if packed not in lookup:lookup[packed]=len(out);out.append(packed)
            indices.append(lookup[packed])
    assert len(out)<=budget and len(indices)%3==0 and len(out)<65535
    for v in out:
        for k in range(3):assert abs(v[k]/10000)<=limits[k]+.0002,(name,k,v[k]/10000,limits[k])
        assert .98<math.sqrt(sum((k/32767)**2 for k in v[3:6]))<1.02
    with open(OUT/(name+'.bytes'),'wb') as f:
        f.write(struct.pack('<4sII',b'UEM1',len(out),len(indices)))
        for v in out:f.write(struct.pack('<6h2H',*v))
        f.write(struct.pack('<'+'H'*len(indices),*indices))
    mins=[min(v[k] for v in out)/10000 for k in range(3)]
    maxs=[max(v[k] for v in out)/10000 for k in range(3)]
    return dict(vertices=len(out),triangles=len(indices)//3,min=mins,max=maxs,uv=True,bytes=(OUT/(name+'.bytes')).stat().st_size)

meshes={}; shells=[]
for name,s in SPECS.items():
    ob=create_shell(name,s);shells.append(ob)
    meshes[name]=export(ob,name,2500,(s['envelope'][0],max(abs(s['profile'][0][1]),abs(s['profile'][-1][1])),s['envelope'][1]))
# Distinct readable icons: angular shell, double fork of frenzy, three-lobed
# blood droplet/crown. Remain entirely within previous halo/glyph envelope.
icons={
'EliteArmor':[(-.23,-.03),(-.28,.13),(-.18,.26),(0,.31),(.18,.26),(.28,.13),(.23,-.03),(0,-.28)],
'EliteFrenzy':[(-.27,-.28),(-.09,-.04),(-.23,-.04),(.08,.30),(.03,.065),(.25,.065),(-.08,-.30),(-.03,-.08),(-.17,-.16)],
'EliteBlood':[(0,.30),(-.29,-.015),(-.25,-.16),(-.14,-.26),(0,-.30),(.14,-.26),(.25,-.16),(.29,-.015)]
}
glyphs=[]
for i,(name,outline) in enumerate(icons.items()):
    ob=make_glyph(name,outline,.13); glyphs.append(ob)
    meshes[name]=export(ob,name,700,(.33,.34,.12))
    mat=bpy.data.materials.new(name+' marker');mat.use_nodes=True
    n=mat.node_tree.nodes.get('Principled BSDF');col=[(1,.52,.06),(.08,.84,1),(1,.12,.035)][i]
    n.inputs['Base Color'].default_value=(*col,1);n.inputs['Emission Color'].default_value=(*col,1);n.inputs['Emission Strength'].default_value=.45
    ob.data.materials.append(mat)

# A single source scene is retained as a compact .blend, plus deterministic script.
# Separate display coordinates affect preview only, not exported meshes.
for i,ob in enumerate(shells):ob.location=(i*2.40-2.4,0,.25)
for i,ob in enumerate(glyphs):ob.location=(i*2.4-2.4,-.78,-1.02)
# Save native Blender authored source before camera/lighting. No external files.
bpy.ops.wm.save_as_mainfile(filepath=str(SRC/'EnemyCarapaces.blend'),compress=True)
(SRC/'enemy_export_report.json').write_text(json.dumps(meshes,indent=2)+'\n')

def simple(name,color,rough=.7):
    m=bpy.data.materials.new(name);m.use_nodes=True;n=m.node_tree.nodes.get('Principled BSDF');n.inputs['Base Color'].default_value=(*color,1);n.inputs['Roughness'].default_value=rough;return m
bpy.ops.mesh.primitive_cube_add(size=2,location=(0,0,-1.45));floor=bpy.context.object;floor.scale=(4.8,2.7,.10);floor.data.materials.append(simple('Gothic studio plinth',(.055,.045,.065)))
def area(name,loc,energy,color,size):
    data=bpy.data.lights.new(name,'AREA');data.energy=energy;data.color=color;data.shape='DISK';data.size=size;ob=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(ob);ob.location=loc;ob.rotation_euler=(Vector((0,0,0))-ob.location).to_track_quat('-Z','Y').to_euler()
area('Warm sculpt light',(0,-4,4),900,(1,.68,.44),5)
area('Cool separating fill',(-5,-1,1.8),450,(.32,.62,1),4)
area('Rim',(1,3,4),1100,(.58,.82,1),3)
camera_data=bpy.data.cameras.new('Art proof');camera=bpy.data.objects.new('Art proof',camera_data);bpy.context.collection.objects.link(camera);camera.location=(.2,-11,3.8);camera.rotation_euler=(Vector((0,0,-.12))-camera.location).to_track_quat('-Z','Y').to_euler();camera_data.type='ORTHO';camera_data.ortho_scale=7.6
scene=bpy.context.scene;scene.camera=camera;scene.render.engine='CYCLES';scene.cycles.samples=36;scene.cycles.use_denoising=False
scene.render.resolution_x=1440;scene.render.resolution_y=800;scene.render.resolution_percentage=100
scene.world.color=(.10,.10,.10);scene.view_settings.view_transform='AgX';scene.render.image_settings.file_format='PNG'
scene.render.filepath=A.preview or str(SRC/'enemy_preview.png')
bpy.ops.render.render(write_still=True)
print('BLENDER ART EXPORT PASS',json.dumps(meshes))
