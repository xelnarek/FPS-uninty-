"""Original hand-authored low-poly ritual reliquaries, Blender 4.3.2.
Run from anywhere: blender -b --python Art/Blender/build_ritual_reliquaries.py
Six semantic silhouettes, single mineral/bone/metal/inlay atlas, real studio render.
"""
import bpy,bmesh,math,struct,json
from pathlib import Path
from mathutils import Vector
import numpy as np
ROOT=Path(__file__).resolve().parents[2]; ART=ROOT/'Art/Blender'; RES=ROOT/'Assets/Resources/BlenderRitual';RES.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
regions=[(.020,.405),(.435,.675),(.705,.865),(.91,.97)]; V=[];F=[];U=[];S=[]
def reset():V.clear();F.clear();U.clear();S.clear()
def face(ids,coords,mat,smooth=False):
    lo,hi=regions[mat];F.append(ids);U.append([(lo+(hi-lo)*max(0,min(1,u)),.02+.96*max(0,min(1,v))) for u,v in coords]);S.append(smooth)
def lathe(pr,n,mat=0,flute=0,phase=0):
    off=len(V); z0,z1=pr[0][0],pr[-1][0]
    for z,r in pr:
        for j in range(n):
            a=j*2*math.pi/n+phase; rr=r*(1+flute*math.cos(6*a));V.append((rr*math.cos(a),rr*math.sin(a),z))
    for k in range(len(pr)-1):
        bottom=(pr[k][0]-z0)/(z1-z0);top=(pr[k+1][0]-z0)/(z1-z0)
        for j in range(n):
            a=off+k*n+j;b=off+k*n+(j+1)%n;face([a,b,b+n,a+n],[(j/n,bottom),((j+1)/n,bottom),((j+1)/n,top),(j/n,top)],mat)
    for k in [0,len(pr)-1]:
        ids=[off+k*n+j for j in range(n)];r=pr[k][1];face(ids,[(.5+V[j][0]/(2.4*r),.5+V[j][1]/(2.4*r)) for j in ids],mat)
def relief(poly,d,mat,y=0,bevel=.82):
    # Closed sculpture with bevelled shoulders, X/Z silhouette; front/back symmetrical.
    start=len(V);n=len(poly);cx=sum(x for x,z in poly)/n;cz=sum(z for x,z in poly)/n;w=max(x for x,z in poly)-min(x for x,z in poly);h=max(z for x,z in poly)-min(z for x,z in poly)
    for depth,scale in [(-d*.5,bevel),(-d*.32,1),(d*.32,1),(d*.5,bevel)]:
        for x,z in poly:V.append((cx+(x-cx)*scale,y+depth,cz+(z-cz)*scale))
    uv=[(.5+(x-cx)/w,.5+(z-cz)/h) for x,z in poly]
    for k in [0,3]:face([start+k*n+j for j in range(n)],uv,mat)
    for k in range(3):
        for j in range(n):
            a=start+k*n+j;b=start+k*n+(j+1)%n;face([a,b,b+n,a+n],[(j/n,k/3),((j+1)/n,k/3),((j+1)/n,(k+1)/3),(j/n,(k+1)/3)],mat)
def tube(points,radii,mat,n=6,closed=False):
    off=len(V);length=len(points);pts=[Vector(v) for v in points]
    for k,p in enumerate(pts):
        tangent=(pts[(k+1)%length if closed else min(k+1,length-1)]-pts[(k-1)%length if closed else max(k-1,0)]).normalized();a=tangent.cross(Vector((0,1,0)))
        if a.length<.05:a=tangent.cross(Vector((1,0,0)))
        a.normalize();b=tangent.cross(a).normalized()
        for j in range(n):
            t=j*2*math.pi/n;V.append(tuple(p+(math.cos(t)*a+math.sin(t)*b)*radii[k]))
    for k in range(length if closed else length-1):
        for j in range(n):
            a=off+k*n+j;b=off+k*n+(j+1)%n;c=off+((k+1)%length)*n+(j+1)%n;d=off+((k+1)%length)*n+j
            face([a,b,c,d],[(j/n,k/length),((j+1)/n,k/length),((j+1)/n,(k+1)/length),(j/n,(k+1)/length)],mat,True)
    if not closed:
        for k in [0,length-1]:face([off+k*n+j for j in range(n)],[(.5+.45*math.cos(j*2*math.pi/n),.5+.45*math.sin(j*2*math.pi/n)) for j in range(n)],mat)
def circle(rx,rz,z,ry=0.0,tilt=0):
    return [(rx*math.cos(i*math.tau/24),ry*math.sin(i*math.tau/24)+tilt*math.cos(i*math.tau/24),z+rz*math.sin(i*math.tau/24)) for i in range(24)]
def stand(kind):
    # Wide low foot inside the existing trigger, nothing can block player motion.
    lathe([(.025,.54),(.067,.64),(.14,.64),(.21,.56),(.25,.36),(.30,.34)],10,0,phase=math.pi/10)
    lathe([(.11,.648),(.13,.652),(.155,.618)],10,2,phase=math.pi/10)
    lathe([(.25,.34),(.31,.28),(.42,.22),(.69,.17),(.82,.24),(.89,.30),(.94,.24)],12,0,.10)
    lathe([(.30,.29),(.34,.30),(.38,.27)],12,2)
    lathe([(.80,.24),(.85,.31),(.90,.31),(.94,.26)],12,2)
    for j in range(6):
        a=j*math.tau/6; pts=[(.32*math.cos(a),.32*math.sin(a),.24),(.25*math.cos(a),.25*math.sin(a),.42),(.18*math.cos(a),.18*math.sin(a),.68),(.29*math.cos(a),.29*math.sin(a),.87)]
        tube(pts,[.037,.045,.032,.019],1,n=5)
    # Thin, restrained inlay rather than glowing cuboid.
    lathe([(.19,.57),(.202,.575),(.213,.56)],10,3,phase=math.pi/10)
def eye(z,scale=1):
    # Almond geometry, open surrounding frame, sharpened vertical iris on both sides.
    poly=[(-.54,0),(-.39,.16),(-.2,.27),(0,.31),(.2,.27),(.39,.16),(.54,0),(.39,-.16),(.2,-.27),(0,-.31),(-.2,-.27),(-.39,-.16)]
    points=[(x*scale,0,z+y*scale) for x,y in poly];tube(points,[.064*scale]*len(points),2,8,True)
    relief([(x*.89*scale,z+y*.79*scale) for x,y in poly],.145*scale,0)
    for s in [-1,1]:
        relief([(0,z+.221*scale),(.092*scale,z+.08*scale),(.066*scale,z-.12*scale),(0,z-.225*scale),(-.066*scale,z-.12*scale),(-.092*scale,z+.08*scale)],.03*scale,1,s*.075*scale)
        relief([(0,z+.16*scale),(.029*scale,z+.035*scale),(0,z-.16*scale),(-.029*scale,z-.035*scale)],.012*scale,3,s*.101*scale)
    for sign in (-1,1):tube([(sign*.48*scale,0,z),(sign*.58*scale,0,z+.15*scale),(sign*.35*scale,0,z+.35*scale),(sign*.1*scale,0,z+.43*scale)],[.038*scale,.047*scale,.038*scale,.011*scale],1,6)
def shield(z,scale=1):
    poly=[(-.45,.33),(-.17,.38),(0,.50),(.17,.38),(.45,.33),(.39,-.12),(.25,-.28),(0,-.48),(-.25,-.28),(-.39,-.12)]
    relief([(x*scale,z+y*scale) for x,y in poly],.20*scale,2)
    for sign in [-1,1]:
        relief([(x*.86*scale,z+y*.84*scale) for x,y in poly],.039*scale,0,sign*.096*scale)
        for side in [-1,1]:
            tube([(side*.29*scale,sign*.112*scale,z+.24*scale),(side*.19*scale,sign*.136*scale,z+.08*scale),(side*.13*scale,sign*.13*scale,z-.12*scale),(0,sign*.13*scale,z-.29*scale)],[.036*scale,.032*scale,.025*scale,.012*scale],1,6)
        relief([(0,z+.26*scale),(.12*scale,z+.085*scale),(0,z-.08*scale),(-.12*scale,z+.085*scale)],.022*scale,3,sign*.134*scale)
def blades(z,scale=1):
    # Distinct swept double talons, no swords-as-floating orange diamonds.
    for sign in [-1,1]:
        poly=[(.04,-.40),(.30,-.24),(.48,.015),(.50,.28),(.40,.49),(.35,.25),(.22,.09),(.09,.04),(.16,-.16)]
        relief([(sign*x*scale,z+y*scale) for x,y in poly],.16*scale,1)
        inner=[(.09,-.30),(.28,-.20),(.42,.025),(.43,.23),(.39,.32),(.31,.17),(.20,.045),(.13,.015),(.18,-.15)]
        for s in [-1,1]:relief([(sign*x*scale,z+y*scale) for x,y in inner],.024*scale,2,s*.078*scale)
        for s in [-1,1]:tube([(sign*.19*scale,s*.095*scale,z-.16*scale),(sign*.31*scale,s*.095*scale,z-.06*scale),(sign*.37*scale,s*.095*scale,z+.1*scale)],[.019*scale,.018*scale,.01*scale],3,6)
    lathe([(z-.45*scale,.1*scale),(z-.40*scale,.17*scale),(z-.34*scale,.16*scale),(z-.27*scale,.08*scale)],10,2)
def gravity(z,scale=1):
    for tilt in [-.24,.24]:tube(circle(.46*scale,.47*scale,z,.12*scale,tilt*scale),[.053*scale]*24,2,6,True)
    relief([(0,z+.33*scale),(.135*scale,z+.13*scale),(.12*scale,z-.13*scale),(0,z-.33*scale),(-.12*scale,z-.13*scale),(-.135*scale,z+.13*scale)],.22*scale,0)
    for s in [-1,1]:relief([(0,z+.19*scale),(.061*scale,z+.06*scale),(0,z-.19*scale),(-.061*scale,z+.06*scale)],.025*scale,3,s*.105*scale)
    for sign in [-1,1]:tube([(sign*.42*scale,-.03,z-.10*scale),(sign*.48*scale,0,z),(sign*.42*scale,.03,z+.10*scale)],[.029*scale,.035*scale,.029*scale],1,6)
# Original textured atlas — basalt, aged bone, oxidised brass, restrained luminous inlay.
size=512;rng=np.random.default_rng(745892);y,x=np.mgrid[0:size,0:size].astype(np.float32)/(size-1);n=.55*np.sin((x*7+y*3)*math.tau)+.27*np.sin((x*19-y*14)*math.tau+.7)+.18*np.sin((x*49+y*33)*math.tau+1.9)+.09*rng.normal(size=x.shape);vein=np.exp(-np.abs(np.sin((x*5+y*2+.17*n)*math.tau))*24)
color=np.zeros((size,size,3),np.float32);mask=np.zeros((size,size),np.float32)
for lo,hi,base,k in [(0,.42,[.21,.23,.26],0),(.42,.69,[.60,.53,.42],1),(.69,.89,[.40,.29,.16],2),(.89,1.01,[.42,.40,.37],3)]:
    m=(x>=lo)&(x<hi);rgb=np.array(base)[None,:]*(1+.30*n[m,None]);rgb+=vein[m,None]*np.array([.055,.052,.043]);
    if k==2:
        ox=np.maximum(0,(n[m]-.12)*.9)[:,None];rgb=rgb*(1-ox)+np.array([.12,.29,.24])*ox
    if k==3:mask[m]=(.82+.14*n[m]).clip(.62,1)
    color[m]=rgb.clip(.025,.86)
def texture(name,file,data,cs='sRGB',fmt='PNG'):
    h,w,_=data.shape;im=bpy.data.images.new(name,width=w,height=h,alpha=False);im.colorspace_settings.name=cs;im.pixels.foreach_set(np.concatenate((data,np.ones((h,w,1),np.float32)),axis=2).astype(np.float32).ravel());im.filepath_raw=str(RES/file);im.file_format=fmt;im.save();im.pack();return im
atlas=texture('Weathered dark reliquaries','ReliquaryAlbedo.jpg',color,fmt='JPEG');em=texture('Restrained carved inlay','ReliquaryEmission.png',np.repeat(mask[:,:,None],3,axis=2),'Non-Color')
ht=(.5+.09*n-.035*vein).reshape(256,2,256,2).mean(axis=(1,3));dy,dx=np.gradient(ht);N=np.stack((-dx*6,-dy*6,np.ones_like(dx)),axis=-1);N/=np.linalg.norm(N,axis=-1,keepdims=True);normal=texture('Mineral relief','ReliquaryNormal.png',N*.5+.5,'Non-Color')
colors=[(.62,.27,.87),(.19,.67,.72),(.91,.33,.13),(.19,.77,.53),(.91,.51,.13),(.53,.29,.82)]
names=['BellEye','BellShelter','BellHunt','RelicVeil','RelicHaste','RelicGravity'];reports=[];objects=[]
for i,name in enumerate(names):
    reset()
    if i<3:stand(i);[eye,shield,blades][i](1.25,1)
    else:[shield,blades,gravity][i-3](0,1)
    mesh=bpy.data.meshes.new(name);mesh.from_pydata(V,[],F);mesh.update();obj=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(obj);objects.append(obj)
    uv=mesh.uv_layers.new(name='Atlas');
    for p,coords,smooth in zip(mesh.polygons,U,S):
        p.use_smooth=smooth
        for li,coord in zip(p.loop_indices,coords):uv.data[li].uv=coord
    bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free();mesh.update()
    mat=bpy.data.materials.new(name+' mineral atlas');mat.use_nodes=True;nodes=mat.node_tree.nodes;links=mat.node_tree.links;bsdf=nodes.get('Principled BSDF');bsdf.inputs['Roughness'].default_value=.48;bsdf.inputs['Metallic'].default_value=.18;bsdf.inputs['Emission Color'].default_value=(*colors[i],1);bsdf.inputs['Emission Strength'].default_value=.80
    al=nodes.new('ShaderNodeTexImage');al.image=atlas;links.new(al.outputs['Color'],bsdf.inputs['Base Color']);no=nodes.new('ShaderNodeTexImage');no.image=normal;nn=nodes.new('ShaderNodeNormalMap');nn.inputs['Strength'].default_value=.65;links.new(no.outputs['Color'],nn.inputs['Color']);links.new(nn.outputs['Normal'],bsdf.inputs['Normal']);ee=nodes.new('ShaderNodeTexImage');ee.image=em;links.new(ee.outputs['Color'],bsdf.inputs['Emission Strength']);mesh.materials.append(mat)
    mesh.calc_loop_triangles();data=[];indices=[];unique={}
    for tri in mesh.loop_triangles:
        for li in tri.loops:
            lp=mesh.loops[li];p=mesh.vertices[lp.vertex_index].co;n=mesh.corner_normals[li].vector;u=mesh.uv_layers.active.data[li].uv;row=tuple(round(f,6) for f in (p.x,p.z,-p.y,n.x,n.z,-n.y,u.x,u.y));
            if row not in unique:unique[row]=len(data);data.append(row)
            indices.append(unique[row])
    A=np.array(data,np.float32);I=np.array(indices).reshape(-1,3);P=A[:,:3];N=A[:,3:6];cross=np.cross(P[I[:,1]]-P[I[:,0]],P[I[:,2]]-P[I[:,0]]);norms=np.linalg.norm(cross,axis=1);orient=np.einsum('ij,ij->i',cross,N[I].mean(axis=1));assert (norms>1e-8).all() and (orient>0).all(),(name,float(norms.min()),float(orient.min()))
    assert len(data)<3000 and len(I)<2500 and np.abs(P[:,[0,2]]).max()<.75 and (A[:,6:]>=0).all() and (A[:,6:]<=1).all()
    assert P[:,1].min()>=(-.55 if i>=3 else -.01) and P[:,1].max()<(.60 if i>=3 else 1.85)
    with (RES/(name+'.bytes')).open('wb') as out:
        out.write(struct.pack('<4sII',b'RLY1',len(data),len(indices)))
        for row in data:out.write(struct.pack('<8f',*row))
        out.write(struct.pack('<'+'H'*len(indices),*indices))
    reports.append(dict(name=name,vertices=len(data),triangles=len(I),minimum=P.min(axis=0).tolist(),maximum=P.max(axis=0).tolist(),orientation=100,degenerate=0))
(ART/'ritual_reliquary_validation.json').write_text(json.dumps(reports,indent=2)+'\n');print('ALL 6 MODELS VERIFIED',reports)
# Studio display of actual authored mesh; three rear altars, three hovering front relic variants.
for i,obj in enumerate(objects):obj.location=((i%3-1)*1.58,0 if i<3 else 1.58,0 if i<3 else .68);obj.rotation_euler.z=(-.14,0,.14)[i%3]
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.008));floor=bpy.context.object;floor.name='Studio basalt';mat=bpy.data.materials.new('Studio slate');mat.diffuse_color=(.075,.095,.13,1);floor.data.materials.append(mat)
def point(o,p):o.rotation_euler=(Vector(p)-o.location).to_track_quat('-Z','Y').to_euler()
def area(name,loc,energy,color,size):
    d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.color=color;d.shape='DISK';d.size=size;o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);o.location=loc;point(o,(0,.6,.87))
area('Amber key',(-4,4,5),550,(1,.72,.48),4);area('Cold rim',(4,-4,4),720,(.38,.61,1),3);area('Cool front',(0,5,3),230,(.68,.78,1),4)
scene=bpy.context.scene;scene.world.color=(.075,.09,.13);scene.render.engine='CYCLES';scene.cycles.samples=32;scene.cycles.use_denoising=False;scene.render.resolution_x=1440;scene.render.resolution_y=1000;scene.render.resolution_percentage=100
camera=bpy.data.objects.new('Studio camera',bpy.data.cameras.new('Studio camera'));bpy.context.collection.objects.link(camera);camera.location=(.8,7.1,4.1);point(camera,(0,.68,.85));camera.data.type='ORTHO';camera.data.ortho_scale=5.8;scene.camera=camera;scene.view_settings.view_transform='AgX';scene.render.filepath=str(ART/'ritual_reliquary_preview.png');bpy.ops.wm.save_as_mainfile(filepath=str(ART/'ritual_reliquary_source.blend'),compress=True);bpy.ops.render.render(write_still=True)
