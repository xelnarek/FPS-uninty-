"""Original periodic PBR material library authored in Blender 4.3.2.
blender -b --python Art/Blender/build_pbr_material_library.py
Optional: append -- --full-2k to generate 2048 normal and mask masters too.
No external images, no upscale; every map evaluated from periodic analytic fields.
The saved .blend points to the staged Unity textures using relative paths.
"""
import bpy, math, sys, json, struct, zlib, binascii
from pathlib import Path
from mathutils import Vector
import numpy as np
ROOT=Path(__file__).resolve().parents[2];RES=ROOT/'Assets/Art/MaterialLibrary';ART=ROOT/'Art/Blender';RES.mkdir(parents=True,exist_ok=True)
FULL='--full-2k' in sys.argv;DETAIL=2048 if FULL else 1024
# Continuous toroidal noise grid. Every octave is periodic and bilinearly interpolated
# with cubic easing. X/Y grid frequencies are integers, including oriented scratches.
def noise(n,seed,nx,ny=None):
    ny=ny or nx;rng=np.random.default_rng(seed);g=rng.random((ny,nx),dtype=np.float32)
    x=np.arange(n,dtype=np.float32)*nx/n;y=np.arange(n,dtype=np.float32)*ny/n
    ix=np.floor(x).astype(np.int32);iy=np.floor(y).astype(np.int32);tx=x-ix;ty=y-iy;tx=(tx*tx*(3-2*tx)).astype(np.float32);ty=(ty*ty*(3-2*ty)).astype(np.float32)
    a=g[iy[:,None]%ny,ix[None,:]%nx];b=g[iy[:,None]%ny,(ix[None,:]+1)%nx];c=g[(iy[:,None]+1)%ny,ix[None,:]%nx];d=g[(iy[:,None]+1)%ny,(ix[None,:]+1)%nx]
    return ((a+(b-a)*tx[None,:])*(1-ty[:,None])+(c+(d-c)*tx[None,:])*ty[:,None]).astype(np.float32)
def saturate(a):return np.clip(a,0,1)
def blend(a,b,t):return a+(b-a)*t
def smooth(a,lo,hi):t=saturate((a-lo)/(hi-lo));return t*t*(3-2*t)
def crack_field(n,seed,cells=11):
    # Periodic nearest/second-nearest feature distances form fine polygonal natural
    # cracks, not a grid. Toroidal cells wrap consistently across all four edges.
    rng=np.random.default_rng(seed);centers=rng.random((cells,cells,2),dtype=np.float32)*.76+.12
    q=np.arange(n,dtype=np.float32)*cells/n;ix=q.astype(np.int32);t=q-ix
    nearest=np.full((n,n),100,np.float32);second=nearest.copy()
    for dx in (-2,-1,0,1,2):
        for dy in (-2,-1,0,1,2):
            c=centers[(ix[:,None]+dy)%cells,(ix[None,:]+dx)%cells];d=(dx+c[:,:,0]-t[None,:])**2+(dy+c[:,:,1]-t[:,None])**2
            second=np.minimum(second,np.maximum(nearest,d));nearest=np.minimum(nearest,d)
    return np.sqrt(second)-np.sqrt(nearest)
def channels(kind,n):
    seed=29183 if kind=='WetBasalt' else 52811
    macro=noise(n,seed,5);mid=noise(n,seed+1,19);small=noise(n,seed+2,57);grain=noise(n,seed+3,173);micro=noise(n,seed+4,381)
    f=.56*macro+.27*mid+.12*small+.05*grain
    if kind=='WetBasalt':
        edge=crack_field(n,seed+5,9);seam=1-smooth(edge,.009,.040);rim=smooth(edge,.015,.045)*(1-smooth(edge,.047,.09))
        pools=smooth(.8*macro+.2*mid,.49,.70);pits=smooth(grain,.62,.9)*smooth(small,.53,.78)
        mineral=smooth(mid*.57+small*.43,.48,.75);layer=saturate(.64*f+.16*grain+.2*micro)
        shade=blend(.7,1.3,layer);base=np.array([.114,.137,.157],dtype=np.float32)
        rgb=base*shade[:,:,None]+mineral[:,:,None]*np.array([.072,.075,.075],np.float32)+rim[:,:,None]*np.array([.028,.026,.024],np.float32)-seam[:,:,None]*np.array([.065,.070,.075],np.float32)-pools[:,:,None]*np.array([.021,.025,.02],np.float32)
        # Smooth rain films bridge pores; open fissures carry genuine relief from height, not painted shadow.
        height=.36+.23*f+.033*small+.026*grain+.012*micro-.12*seam-.038*pits+.025*rim
        metallic=np.full((n,n),.018,np.float32);rough=saturate(.69-.43*pools-.12*mineral+.16*seam+.10*pits)
        occlusion=saturate(.98-.45*seam-.15*pits);gain=.013
    else:
        streak=noise(n,seed+5,23,191);scratch=smooth(streak,.73,.96)*(1-smooth(noise(n,seed+6,39,9),.43,.67));score=smooth(noise(n,seed+7,283,20),.77,.98)*smooth(mid,.30,.68)
        patina=smooth(.60*macro+.25*mid+.15*small,.42,.67);pock=smooth(grain,.62,.87)*smooth(patina,.28,.8);edge=smooth(f,.35,.64)
        clean=np.array([.33,.205,.117],np.float32);verdigris=np.array([.075,.199,.156],np.float32)
        rgb=blend(clean,verdigris,patina[:,:,None])*(.80+.35*edge[:,:,None])
        rgb+=scratch[:,:,None]*np.array([.092,.078,.050],np.float32);rgb-=pock[:,:,None]*np.array([.034,.046,.039],np.float32)
        height=.45+.075*macro+.045*mid+.025*small+.026*grain+.013*micro+.07*patina-.045*pock-.026*scratch-.012*score
        metallic=blend(.90,.20,patina);rough=saturate(blend(.30,.78,patina)+.08*pock-.08*scratch);occlusion=saturate(.98-.19*patina-.22*pock);gain=.012
    shift=(n//4,n//8)
    return *(np.roll(item,shift,axis=(0,1)) for item in (saturate(rgb),height,metallic,saturate(occlusion),1-rough)),gain
# PNG is written directly in data space from Blender's numpy arrays, preserving exact
# encoded normals and packed values (not a scene-linear colour-management conversion).
def chunk(tag,payload):return struct.pack('>I',len(payload))+tag+payload+struct.pack('>I',binascii.crc32(tag+payload)&0xffffffff)
def png(path,a):
    a=np.asarray(a,dtype=np.uint8);h,w,c=a.shape;typ={3:2,4:6}[c];rows=[];prev=np.zeros(w*c,dtype=np.uint8)
    for row in a.reshape(h,w*c):
        up=row-prev;left=row.copy();left[c:]-=row[:-c]
        # Choose predictor with smallest residual in wrapped signed bytes.
        choices=(row,left,up);sc=[np.abs(q.view(np.int8).astype(np.int16)).sum() for q in choices];j=int(np.argmin(sc));rows.append(bytes([j])+choices[j].tobytes());prev=row
    path.write_bytes(b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',w,h,8,typ,0,0,0))+chunk(b'IDAT',zlib.compress(b''.join(rows),9))+chunk(b'IEND',b''))
def quant(a):return np.round(saturate(a)*255).astype(np.uint8)
def sample_seam(a):
    # Texture samples straddle period boundary; matching last==first is not required,
    # but their cyclic neighbour delta must be no larger than ordinary local gradients.
    a=a.astype(np.int16);xx=np.abs(np.roll(a,-1,axis=1)-a);yy=np.abs(np.roll(a,-1,axis=0)-a)
    edge=float(max(xx[:,-1].mean(),yy[-1,:].mean()));interior=float(max(xx[:,:-1].mean(),yy[:-1,:].mean()));p99=float(max(np.percentile(xx[:,:-1].mean(axis=(0,2)),99),np.percentile(yy[:-1,:].mean(axis=(1,2)),99)));return dict(edge_mean_delta=round(edge,4),interior_mean_delta=round(interior,4),p99_line_delta=round(p99,4),ratio=round(edge/max(.01,interior),4),p99_ratio=round(edge/max(.01,p99),4))
reports=[];images={}
for kind in ['WetBasalt','PatinatedBronze']:
    rgb,height,metal,ao,smoothness,gain=channels(kind,2048)
    # Lossless 2K albedo retains genuine authored texels; platform compression happens only on import.
    color=quant(rgb);png(RES/(kind+'_Albedo.png'),color);cstat=sample_seam(color);assert cstat['p99_ratio']<1.12,(kind,cstat)
    del rgb,height,metal,ao,smoothness,color
    rgb,height,metal,ao,smoothness,gain=channels(kind,DETAIL)
    # Central derivatives wrap all edges. Physical height amplitude in metres per texture repeat;
    # resampling at 1K and 2K uses the same surface and finite difference baseline.
    dx=(np.roll(height,-1,axis=1)-np.roll(height,1,axis=1))*DETAIL*.5;dy=(np.roll(height,-1,axis=0)-np.roll(height,1,axis=0))*DETAIL*.5
    normal=np.stack((-dx*gain,-dy*gain,np.ones_like(dx)),axis=-1);normal/=np.linalg.norm(normal,axis=-1,keepdims=True)
    normal8=quant(normal*.5+.5);packed=quant(np.stack((metal,ao,np.ones_like(ao),smoothness),axis=-1));png(RES/(kind+'_Normal.png'),normal8);png(RES/(kind+'_MetalAO_Smooth.png'),packed)
    nstat=sample_seam(normal8);pstat=sample_seam(packed);assert nstat['p99_ratio']<1.12 and pstat['p99_ratio']<1.12,(kind,nstat,pstat)
    decoded=normal8.astype(np.float32)/127.5-1;length=np.linalg.norm(decoded,axis=-1);assert length.min()>.987 and length.max()<1.013 and (decoded[:,:,2]>.1).all()
    print(kind,'normal',nstat,'mask',pstat,'unit interval',float(length.min()),float(length.max()))
    stats={'material':kind,'albedo_size':2048,'detail_size':DETAIL,'normal_min_length':round(float(length.min()),6),'normal_max_length':round(float(length.max()),6),'normal_min_z':round(float(decoded[:,:,2].min()),6),'normal_std':round(float(decoded[:,:,:2].std()),6),'roughness_range':[round(float((1-smoothness).min()),4),round(float((1-smoothness).max()),4)],'metallic_range':[round(float(metal.min()),4),round(float(metal.max()),4)],'occlusion_range':[round(float(ao.min()),4),round(float(ao.max()),4)],'seam':{'albedo':cstat,'normal':nstat,'packed':pstat}}
    reports.append(stats)
    for suffix in ['Albedo','Normal','MetalAO_Smooth']:
        p=RES/(kind+'_'+suffix+'.png');im=bpy.data.images.load(str(p));im.colorspace_settings.name='sRGB' if suffix=='Albedo' else 'Non-Color';im.filepath='//../../Assets/Art/MaterialLibrary/'+p.name;images[kind,suffix]=im
    del rgb,height,metal,ao,smoothness,normal,normal8,packed,dx,dy,decoded,length
(ART/'pbr_surface_validation.json').write_text(json.dumps(reports,indent=2)+'\n')
# Actual Blender PBR comparison: two plain calibration stones on left, full maps on right.
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
def material(kind,detail):
    m=bpy.data.materials.new(kind+(' / Authored maps' if detail else ' / Uniform baseline'));m.use_nodes=True;nt=m.node_tree;n=nt.nodes;links=nt.links;p=n.get('Principled BSDF');p.inputs['Base Color'].default_value=(.06,.07,.08,1) if kind=='WetBasalt' else (.15,.079,.035,1);p.inputs['Metallic'].default_value=.02 if kind=='WetBasalt' else .75;p.inputs['Roughness'].default_value=.48
    if detail:
        for suffix,loc in [('Albedo',(-720,400)),('Normal',(-720,0)),('MetalAO_Smooth',(-720,-400))]:
            im=n.new('ShaderNodeTexImage');im.label=suffix;im.image=images[kind,suffix];im.location=loc
            if suffix=='Albedo':links.new(im.outputs['Color'],p.inputs['Base Color'])
            elif suffix=='Normal':nn=n.new('ShaderNodeNormalMap');nn.location=(-350,0);nn.inputs['Strength'].default_value=1;links.new(im.outputs['Color'],nn.inputs['Color']);links.new(nn.outputs['Normal'],p.inputs['Normal'])
            else:
                # PNG alpha must be interpreted as data, not transparency premultiplication.
                im.image.alpha_mode='CHANNEL_PACKED';sep=n.new('ShaderNodeSeparateColor');sep.location=(-360,-270);links.new(im.outputs['Color'],sep.inputs['Color']);links.new(sep.outputs['Red'],p.inputs['Metallic']);inv=n.new('ShaderNodeMath');inv.operation='SUBTRACT';inv.inputs[0].default_value=1;inv.location=(-120,-400);links.new(im.outputs['Alpha'],inv.inputs[1]);links.new(inv.outputs[0],p.inputs['Roughness'])
    return m
def set_uv(obj):
    # One physical meter is one texture repeat, stable triplanar-style face UVs (not stretched strips).
    data=obj.data;uv=data.uv_layers.active or data.uv_layers.new(name='Surface meter UV')
    for poly in data.polygons:
        axis=max(range(3),key=lambda j:abs(poly.normal[j]));a,b=[i for i in range(3) if i!=axis]
        for li in poly.loop_indices:
            v=data.vertices[data.loops[li].vertex_index].co;uv.data[li].uv=(v[a]*1.17+.5,v[b]*1.17+.5)
for row,kind in enumerate(['WetBasalt','PatinatedBronze']):
    for col,detail in enumerate([False,True]):
        loc=((col-.5)*2.65,(row-.5)*1.95,.58);bpy.ops.mesh.primitive_cube_add(size=2,location=loc);obj=bpy.context.object;obj.name=kind+(' Detailed' if detail else ' Uniform');obj.scale=(1.03,.72,.48);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);set_uv(obj);obj.data.materials.append(material(kind,detail));bevel=obj.modifiers.new('Stone chipped edge','BEVEL');bevel.width=.165;bevel.segments=5;mod=obj.modifiers.new('Weighted normals','WEIGHTED_NORMAL');mod.keep_sharp=True
# Stage cards, stable row/column labels supplied by file name and docs; no floating overlays obscure surface.
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,0));floor=bpy.context.object;floor.name='Studio baseline';m=bpy.data.materials.new('Studio slate');m.diffuse_color=(.027,.035,.049,1);floor.data.materials.append(m)
def point(o,p):o.rotation_euler=(Vector(p)-o.location).to_track_quat('-Z','Y').to_euler()
def area(name,loc,energy,color,size):
    d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.color=color;d.shape='RECTANGLE';d.size=size;d.size_y=size*1.25;o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);o.location=loc;point(o,(0,0,.7))
area('Cool broad key',(-4,-2,7),790,(.65,.78,1),4);area('Warm raking glints',(4,1.8,4.7),1020,(1,.69,.43),2.1);area('Soft top',(0,4,7),350,(.75,.91,1),4)
scene=bpy.context.scene;scene.world.color=(.08,.09,.13);scene.render.engine='CYCLES';scene.cycles.samples=36;scene.cycles.use_denoising=False;scene.render.resolution_x=1440;scene.render.resolution_y=1120;scene.render.resolution_percentage=100
camera=bpy.data.objects.new('Studio camera',bpy.data.cameras.new('Studio camera'));bpy.context.collection.objects.link(camera);camera.location=(.2,-6.8,8.5);point(camera,(0,0,.45));camera.data.type='ORTHO';camera.data.ortho_scale=6.9;scene.camera=camera;scene.view_settings.view_transform='AgX';scene.render.filepath=str(ART/'pbr_surface_comparison.png');bpy.ops.wm.save_as_mainfile(filepath=str(ART/'pbr_surface_library.blend'),compress=True);bpy.ops.render.render(write_still=True)
