"""Original campaign-only 42m arena, deterministic Blender authoring/export.

blender -b --python Art/Blender/build_campaign_c42.py
No external assets. Source Blender and all outputs are a dormant campaign map.
Coordinates in JSON/C42M payload are Unity metres (Y up, +Z forward).
No existing gameplay constants are modified.
"""
import bpy, math, struct, json, os, sys
from pathlib import Path
from mathutils import Vector
from collections import defaultdict
ROOT=Path(__file__).resolve().parents[2]
ART=ROOT/'Art/Blender';RES=ROOT/'Assets/Resources/CampaignC42';RES.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
for mat in list(bpy.data.materials):bpy.data.materials.remove(mat)
stone=bpy.data.materials.new('WetBasalt visual guide');stone.diffuse_color=(.17,.185,.21,1);stone.use_nodes=True;ps=stone.node_tree.nodes.get('Principled BSDF');ps.inputs['Base Color'].default_value=(.105,.125,.15,1);ps.inputs['Metallic'].default_value=.03;ps.inputs['Roughness'].default_value=.53
bronze=bpy.data.materials.new('PatinatedBronze visual guide');bronze.diffuse_color=(.31,.16,.075,1);bronze.use_nodes=True;ps=bronze.node_tree.nodes.get('Principled BSDF');ps.inputs['Base Color'].default_value=(.28,.13,.047,1);ps.inputs['Metallic'].default_value=.62;ps.inputs['Roughness'].default_value=.36
MAT={'Stone':stone,'Bronze':bronze}
# Preview with the actual authorized project PBR library if present. The map
# does NOT duplicate these textures in its Resources payload. Saved .blend
# uses relative paths to canonical repository material files.
material_root=Path(os.environ.get('C42_MATERIAL_ROOT',str(ROOT/'Assets/Art/MaterialLibrary')))
for key,kind in [('Stone','WetBasalt'),('Bronze','PatinatedBronze')]:
    mat=MAT[key];nt=mat.node_tree;nd=nt.nodes;links=nt.links;bs=nd.get('Principled BSDF')
    for suffix in ('Albedo','Normal','MetalAO_Smooth'):
        filename=kind+'_'+suffix+'.png';path=material_root/filename
        if not path.exists():continue
        image=bpy.data.images.load(str(path));image.colorspace_settings.name='sRGB' if suffix=='Albedo' else 'Non-Color'
        image['C42CanonicalTexture']=filename
        tex=nd.new('ShaderNodeTexImage');tex.image=image
        if suffix=='Albedo':links.new(tex.outputs['Color'],bs.inputs['Base Color'])
        elif suffix=='Normal':
            normal=nd.new('ShaderNodeNormalMap');normal.inputs['Strength'].default_value=.82;links.new(tex.outputs['Color'],normal.inputs['Color']);links.new(normal.outputs['Normal'],bs.inputs['Normal'])
        else:
            image.alpha_mode='CHANNEL_PACKED';sep=nd.new('ShaderNodeSeparateColor');links.new(tex.outputs['Color'],sep.inputs['Color']);links.new(sep.outputs['Red'],bs.inputs['Metallic'])
            inv=nd.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;links.new(tex.outputs['Alpha'],inv.inputs[1]);links.new(inv.outputs[0],bs.inputs['Roughness'])

objects=defaultdict(list); collisions=[]; zones=[]
R=42.;SAFE=40.9
def axes(theta):
    r=(math.cos(theta),math.sin(theta));t=(math.sin(theta),-math.cos(theta));return r,t
def W(theta,u,v,z):
    r,t=axes(theta);return (r[0]*v+t[0]*u,r[1]*v+t[1]*u,z)
def unity(p):return (p[0],p[2],p[1])
def uv_for(p,n):
    axis=max(range(3),key=lambda j:abs(n[j]));a,b=[i for i in range(3) if i!=axis];return (p[a]*.49+12,p[b]*.49+12)
def obj(name,verts,faces,zone,material,lod,bevel=0):
    m=bpy.data.meshes.new(name);m.from_pydata(verts,[],faces);m.update()
    uv=m.uv_layers.new(name='Surface meter UV')
    for f in m.polygons:
        for i in f.loop_indices:uv.data[i].uv=uv_for(m.vertices[m.loops[i].vertex_index].co,f.normal)
    o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);o.data.materials.append(MAT[material])
    o['zone']=zone;o['lod']=lod;o['materialKey']=material
    if bevel:
        mod=o.modifiers.new('Chipped stone bevel','BEVEL');mod.width=bevel;mod.segments=1;mod.affect='EDGES'
    objects[zone,material,lod].append(o);return o
def box(name,theta,u,v,w,d,h,bottom,zone,material,lod,bevel=0):
    p=[W(theta,u+x*w/2,v+y*d/2,bottom+z*h) for z in (0,1) for x,y in ((-1,-1),(1,-1),(1,1),(-1,1))]
    return obj(name,p,[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],zone,material,lod,bevel)
def prism(name,theta,u,v,w,d,bottom,top,zone,material,lod,n=8):
    verts=[]
    for z in (bottom,top):
        for i in range(n):
            t=math.pi*2*i/n+math.pi/n;verts.append(W(theta,u+math.cos(t)*w*.5,v+math.sin(t)*d*.5,z))
    faces=[tuple(range(n-1,-1,-1)),tuple(range(n,n*2))]+[(i,(i+1)%n,(i+1)%n+n,i+n)for i in range(n)]
    return obj(name,verts,faces,zone,material,lod)
def ramp(name,theta,u,v,w,d,h,up,zone,lod):
    z0,z1=(0,h) if up else (h,0)
    # Closed wedge; top surface matches the actual collision slope exactly.
    p=[W(theta,u-w/2,v-d/2,-.08),W(theta,u+w/2,v-d/2,-.08),W(theta,u+w/2,v+d/2,-.08),W(theta,u-w/2,v+d/2,-.08),
       W(theta,u-w/2,v-d/2,z0),W(theta,u+w/2,v-d/2,z0),W(theta,u+w/2,v+d/2,z1),W(theta,u-w/2,v+d/2,z1)]
    obj(name,p,[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],zone,'Stone',lod)
def box_c(id,theta,u,v,w,d,h,bottom,walk=False):
    collisions.append(dict(id=id,kind='box',center=list(unity(W(theta,u,v,bottom+h/2))),size=[w,h,d],yaw=90-math.degrees(theta),walkableTop=walk))
def ramp_c(id,theta,u,v,w,d,h,up):
    collisions.append(dict(id=id,kind='wedge',center=list(unity(W(theta,u,v,0))),width=w,length=d,rise=h,bottom=-.08,highAtPositiveZ=up,yaw=90-math.degrees(theta),walkableTop=True,slopeDegrees=round(math.degrees(math.atan(h/d)),6)))
def arc_mark(name,theta,u,v,r,width,z,material,lod,start=0,end=2*math.pi,n=48):
    count=max(5,int(n*(end-start)/(2*math.pi)))
    p=[]
    for rr in (r-width/2,r+width/2):
        p.extend(W(theta,u+rr*math.cos(start+(end-start)*i/count),v+rr*math.sin(start+(end-start)*i/count),.012) for i in range(count+1))
    nn=count+1
    obj(name,p,[(i,nn+i,nn+i+1,i+1)for i in range(count)],z,material,lod)
def floor(lod,n):
    p=[(0,0,0)]+[(R*math.cos(2*math.pi*i/n),R*math.sin(2*math.pi*i/n),0)for i in range(n)]
    obj('Campaign circular floor',p,[(0,1+i,1+(i+1)%n)for i in range(n)],'Floor','Stone',lod)
    p=[]
    for z in (-1.9,0):
        p.extend((R*math.cos(2*math.pi*i/n),R*math.sin(2*math.pi*i/n),z)for i in range(n))
    obj('Campaign split cliff',p,[(i,(i+1)%n,(i+1)%n+n,i+n)for i in range(n)],'Floor','Stone',lod)
    # Thin bronze inlaid ring clearly marks mathematical safety boundary.
    rings=[[],[]]
    for j,r in enumerate((SAFE-.045,SAFE+.045)):
        rings[j]=[(r*math.cos(2*math.pi*i/n),r*math.sin(2*math.pi*i/n),.009)for i in range(n)]
    obj('Boundary bronze inlay',rings[0]+rings[1],[(i,n+i,n+(i+1)%n,(i+1)%n)for i in range(n)],'Floor','Bronze',lod)
    arc_mark('Hub arrival ring',0,0,0,8.4,.15,'Floor','Bronze',lod,n=n//2)
    arc_mark('Outer travel ring',0,0,0,33.6,.09,'Floor','Bronze',lod,n=n)
    # Large directional inlays keep the hub recognizable without geometry
    # colliders. Their path width remains unchanged at both detail levels.
    for i in range(4):
        theta=math.radians(i*90)
        box('Cardinal route inscription',theta,0,12.0,.22,5.0,.014,0,'Floor','Bronze',lod)
        box('Cardinal route inscription tip',theta,0,15.2,.72,.14,.014,0,'Floor','Bronze',lod)
def create_zone(i,theta,name,lod):
    z=f'Zone{i+1}'
    # A low, connected terrace: inward and outward ramps, central clear top.
    w,d,h=8.6,6.8,.95;v=23.;rampL=4.8;rampW=4.8
    box(name+' terrace',theta,0,v,w,d,h,0,z,'Stone',lod,0)
    ramp(name+' inner approach',theta,0,v-d/2-rampL/2,rampW,rampL,h,True,z,lod)
    ramp(name+' outer approach',theta,0,v+d/2+rampL/2,rampW,rampL,h,False,z,lod)
    if lod==0:
        box_c(z+'_terrace',theta,0,v,w,d,h,0,True)
        ramp_c(z+'_inner_ramp',theta,0,v-d/2-rampL/2,rampW,rampL,h,True)
        ramp_c(z+'_outer_ramp',theta,0,v+d/2+rampL/2,rampW,rampL,h,False)
        zones.append(dict(id=z,name=name,center=list(unity(W(theta,0,v,0))),angleDegrees=math.degrees(theta),profile='Terrace'+str(i+1)))
    for k in range(i+2):
        a=(2*math.pi/(i+2))*k+.17
        arc_mark(name+' sector sigil '+str(k),theta,0,v,8.2,.16,z,'Bronze',lod,a,a+.48,n=48)
    # Inlaid stripes and carved bronze bands remain below stepOffset, non-colliding.
    for side in (-1,1):
        box(name+' terrace edge inlay',theta,side*3.1,v,.15,6.30,.025,h-.004,z,'Bronze',lod,0)
        # Main solid cover; open walkway around both ends.
        u=side*7.6;dWall=3.65;hWall=1.48
        box(name+' broken cover',theta,u,v,1.08,dWall,hWall,0,z,'Stone',lod,.07 if lod==0 else 0)
        if lod==0:box_c(z+'_cover_'+str(side),theta,u,v,.96,3.55,1.40,0,False)
        box(name+' cover plinth',theta,u,v,1.24,dWall+.12,.18,0,z,'Stone',lod,.035 if lod==0 else 0)
        box(name+' cover crown',theta,u,v,1.10,dWall-.18,.16,hWall-.08,z,'Stone',lod,.035 if lod==0 else 0)
        for k in range(2 if lod==0 else 1):
            box(name+' bronze crack strap',theta,u,v+(-.74 if k==0 else .74),1.10,.14,.12,hWall+.04,z,'Bronze',lod,.015 if lod==0 else 0)
        if lod==0:
            # Broken ribs differ in each sector; never raise a hidden collider.
            for k in range(2+(i%2)):
                vv=v-1.24+k*.84
                box(name+' exposed masonry rib',theta,u+side*.49,vv,.20,.16,.92,.28,z,'Stone',lod,.035)
    # Distinct ritual markers atop a broad octagonal stone base. Single
    # primitive collision protects the visible core; filigree is cosmetic.
    u=(1 if i%2==0 else -1)*6.6;rv=30.;height=3.35+.30*i
    prism(name+' totem plinth',theta,u,rv,2.25,2.25,0,.26,z,'Stone',lod,8)
    prism(name+' totem collar',theta,u,rv,1.62,1.62,.24,.63,z,'Stone',lod,8)
    prism(name+' totem core',theta,u,rv,1.08,1.08,.61,height,z,'Stone',lod,8 if lod==0 else 6)
    prism(name+' bronze crown',theta,u,rv,1.62,1.62,height-.16,height+.14,z,'Bronze',lod,8)
    prism(name+' obsidian tip',theta,u,rv,.72,.72,height+.14,height+.53,z,'Stone',lod,6)
    if lod==0:
        box_c(z+'_totem_plinth',theta,u,rv,2.0,2.0,.26,0,True)
        box_c(z+'_totem_collar',theta,u,rv,1.45,1.45,.37,.26,False)
        box_c(z+'_totem_core',theta,u,rv,1.10,1.10,height+.14-.63,.63,False)
        for k in range(4):
            a=math.pi/2*k;du=math.cos(a)*.56;dv=math.sin(a)*.56
            box(name+' bronze rib',theta,u+du,rv+dv,.12,.12,height-.88,.71,z,'Bronze',lod,.018)
        # Pillar colour/texture variation comes from existing PBR bronze, not extra lights.
        for k in range(i+1):
            prism(name+' totem glyph ring',theta,u,rv,1.25,1.25,.78+k*.45,.88+k*.45,z,'Bronze',lod,8)
for lod,n in ((0,160),(1,96)):
    floor(lod,n)
    for i,name in enumerate(('Krużganki Popiołu','Sanktuarium Echa','Próg Czarnej Gwiazdy','Ołtarz Milczenia')):
        create_zone(i,math.radians(45+90*i),name,lod)

# C42M format: 4 ASCII bytes, LE I32 vcount, I32 icount,
# per vertex x,y,z,nx,ny,nz,u,v float32; indices uint16 LE, clockwise Unity faces.
def write_chunk(key,objs):
    zone,material,lod=key;verts=[];idx=[];cache={}
    dg=bpy.context.evaluated_depsgraph_get()
    for o in objs:
        ev=o.evaluated_get(dg);m=ev.to_mesh();m.calc_loop_triangles()
        for tri in m.loop_triangles:
            # Blender's coordinate reflection Y/Z requires winding reversal.
            for k in (0,2,1):
                li=tri.loops[k];p=m.vertices[m.loops[li].vertex_index].co
                n=m.corner_normals[li].vector;u=uv_for(p,n)
                values=(*unity(p),*unity(n),*u)
                q=tuple(round(float(x),6)for x in values)
                if q not in cache:cache[q]=len(verts);verts.append(values)
                idx.append(cache[q])
        ev.to_mesh_clear()
    assert len(verts)<=65535 and len(idx)%3==0
    file=f'C42_{zone}_{material}_LOD{lod}.bytes'
    with (RES/file).open('wb') as f:
        f.write(b'C42M'+struct.pack('<ii',len(verts),len(idx)))
        for v in verts:f.write(struct.pack('<8f',*v))
        f.write(struct.pack('<'+str(len(idx))+'H',*idx))
    return dict(file=file,zone=zone,material=material,lod=lod,vertices=len(verts),indices=len(idx),triangles=len(idx)//3,
                bounds=[[round(min(v[j]for v in verts),5),round(max(v[j]for v in verts),5)] for j in range(3)])
chunks=[write_chunk(k,objects[k])for k in sorted(objects.keys())]
anchors=[]
for i in range(48):
    a=2*math.pi*i/48;anchors.append([round(36.8*math.cos(a),6),0,round(36.8*math.sin(a),6)])
profile=dict(schema='ember.campaign-map.c42.v1',id='campaign-c42-ritual-complex',activeByDefault=False,
    mode='FutureCampaignOnly',units='metres',axis='Unity X,Y,Z',floorRadius=R,safeRadius=SAFE,
    floorCollision={'kind':'flatDisk','radius':R,'segments':160,'y':0,'voidRecoveryY':-.7},
    heroStart=[0,.12,0],spawnRing={'min':34,'max':39,'anchorCount':len(anchors),'fixedAnchors':anchors,'minPlayerDistance':12},
    navPolicy={'blockCoverAndTotem':True,'rampRequiresHeightAwareRouting':True,'fallbackTreatAllStructuresBlocked':True},
    zones=zones,colliders=collisions,visualChunks=chunks,materialContract={'Stone':'WetBasalt existing Albedo/Normal/MetalAO_Smooth','Bronze':'PatinatedBronze existing Albedo/Normal/MetalAO_Smooth'})
(RES/'CampaignC42.json').write_text(json.dumps(profile,indent=2)+'\n')
# Save source with high-detail visible and low-detail hidden in viewport/render.
for (z,m,l),obs in objects.items():
    coll=bpy.data.collections.new(f'{z}_{m}_LOD{l}');bpy.context.scene.collection.children.link(coll)
    for o in obs:
        for c in list(o.users_collection):c.objects.unlink(o)
        coll.objects.link(o)
    coll.hide_render=l!=0;coll.hide_viewport=l!=0
def aim(o,p):o.rotation_euler=(Vector(p)-o.location).to_track_quat('-Z','Y').to_euler()
def area(n,p,e,c,size):
    data=bpy.data.lights.new(n,'AREA');data.energy=e;data.color=c;data.shape='DISK';data.size=size
    o=bpy.data.objects.new(n,data);bpy.context.collection.objects.link(o);o.location=p;aim(o,(0,0,0))
area('Cold abyss sky',(0,-22,65),28500,(.56,.74,1),40)
area('Warm raking stone',(26,22,32),22000,(1,.56,.27),22)
sc=bpy.context.scene;sc.world.color=(.075,.075,.09)
cam=bpy.data.objects.new('Campaign overview',bpy.data.cameras.new('Campaign overview'));bpy.context.collection.objects.link(cam);cam.location=(57,-70,95);aim(cam,(0,0,0));cam.data.type='ORTHO';cam.data.ortho_scale=96;sc.camera=cam
sc.render.engine='CYCLES';sc.cycles.samples=24;sc.cycles.use_denoising=False;sc.render.resolution_x=960;sc.render.resolution_y=960;sc.render.resolution_percentage=100;sc.view_settings.view_transform='AgX';sc.render.filepath=str(ART/'CampaignC42Preview.png')
initial_location=cam.location.copy();initial_rotation=cam.rotation_euler.copy()
if '--no-render' not in sys.argv:
    bpy.ops.render.render(write_still=True)
    target=Vector(W(math.radians(45),0,23,0))
    cam.location=target+Vector((16,-19,17));aim(cam,target);cam.data.ortho_scale=25
    sc.render.resolution_x=1000;sc.render.resolution_y=850;sc.render.filepath=str(ART/'CampaignC42ZonePreview.png');bpy.ops.render.render(write_still=True)
cam.location=initial_location;cam.rotation_euler=initial_rotation;cam.data.ortho_scale=96
sc.render.resolution_x=960;sc.render.resolution_y=960;sc.render.filepath=str(ART/'CampaignC42Preview.png')
for image in bpy.data.images:
    if 'C42CanonicalTexture' in image:image.filepath='//../../Assets/Art/MaterialLibrary/'+image['C42CanonicalTexture']
bpy.ops.wm.save_as_mainfile(filepath=str(ART/'CampaignC42.blend'),compress=True)
print('C42 geometry',sum(c['triangles']for c in chunks if c['lod']==0),sum(c['triangles']for c in chunks if c['lod']==1),'colliders',len(collisions),'chunks',len(chunks))
