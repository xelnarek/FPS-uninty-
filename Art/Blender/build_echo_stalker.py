import bpy, math, random
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
from mathutils import Vector
random.seed(177)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
def mat(name,c,rough=.45,metal=.0,em=0):
 m=bpy.data.materials.new(name);m.diffuse_color=(*c,1);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*c,1);p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal
 if name in ('Weathered dark chitin','Pale fractured bone'):
  noise=m.node_tree.nodes.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=34;noise.inputs['Detail'].default_value=4
  bump=m.node_tree.nodes.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.28;bump.inputs['Distance'].default_value=.035
  m.node_tree.links.new(noise.outputs['Fac'],bump.inputs['Height']);m.node_tree.links.new(bump.outputs['Normal'],p.inputs['Normal'])
 if em:p.inputs['Emission Color'].default_value=(*c,1);p.inputs['Emission Strength'].default_value=em
 return m
shell=mat('Weathered dark chitin',(.075,.052,.065),.5,.38); bone=mat('Pale fractured bone',(.53,.44,.33),.62,.08);warm=mat('Ember lens',(.32,.035,.006),.26,.3,.85);black=mat('Lightless pupil',(.005,.007,.012),.22,.25);copper=mat('Old copper',(.20,.095,.037),.36,.74)
parts=[]
def ball(name,loc,scale,material,seg=32,rings=20):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=seg,ring_count=rings,location=loc);o=bpy.context.object;o.name=name;o.scale=scale;o.data.materials.append(material);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);bpy.ops.object.shade_smooth();parts.append(o);return o
def ring(name,loc,major,minor,material,rot=(0,0,0)):
 bpy.ops.mesh.primitive_torus_add(major_segments=40,minor_segments=10,location=loc,major_radius=major,minor_radius=minor,rotation=rot);o=bpy.context.object;o.name=name;o.data.materials.append(material);bpy.ops.object.shade_smooth();parts.append(o);return o
def horn(name,a,b,r1,r2,material):
 d=Vector(b)-Vector(a);mid=(Vector(a)+Vector(b))*.5;bpy.ops.mesh.primitive_cone_add(vertices=16,radius1=r1,radius2=r2,depth=d.length,location=mid);o=bpy.context.object;o.name=name;o.rotation_euler=d.to_track_quat('Z','Y').to_euler();o.data.materials.append(material);bpy.ops.object.shade_smooth();parts.append(o);return o
ball('Cleft carapace',(0,0,1.0),(.66,.38,.84),shell)
ball('Sunken lens',(0,-.345,1.03),(.32,.12,.33),warm)
ball('Vertical pupil',(0,-.453,1.03),(.035,.024,.22),black)
ring('Iris socket',(0,-.35,1.03),.385,.055,copper,(math.pi/2,0,0))
for side in [-1,1]:
 for i in range(4):
  z=.53+i*.27;x=side*(.35+.07*i)
  horn('Rib', (side*.18,-.34,z),(x,-.32,z+.17),.09,.025,bone)
 horn('Outer horn',(side*.38,.01,1.4),(side*.92,.18,2.1),.16,.012,bone)
 horn('Lower scythe',(side*.42,.10,.65),(side*.84,-.12,.15),.13,.02,shell)
 for i in range(3):
  z=.75+i*.28;ball('Rivet',(side*.52,-.22,z),(.065,.04,.065),copper,16,10)
ring('Broken halo',(0,.17,1.12),.76,.045,copper,(math.pi/2,0,0))
for i in range(12):
 a=math.tau*i/12; horn('Halo tooth',(math.sin(a)*.74,.17,1.12+math.cos(a)*.74),(math.sin(a)*.9,.17,1.12+math.cos(a)*.9),.048,.002,bone)
# Preserve an editable multi-object source, then group meshes by material for
# a bounded number of draw calls in Unity. No per-frame geometry is generated.
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'Art/Blender/EchoStalker.blend'),compress=True)
joined=[]
groups=[[o for o in parts if o.data.materials and o.data.materials[0]==m] for m in (shell,bone,warm,black,copper)]
for group in groups:
 if not group:continue
 bpy.ops.object.select_all(action='DESELECT')
 for o in group:o.select_set(True)
 bpy.context.view_layer.objects.active=group[0];bpy.ops.object.join()
 obj=bpy.context.object;obj.name='EchoStalker_'+obj.data.materials[0].name.replace(' ','_');joined.append(obj)
bpy.ops.object.select_all(action='DESELECT')
for o in joined:o.select_set(True)
bpy.context.view_layer.objects.active=joined[0]
bpy.ops.export_scene.fbx(filepath=str(ROOT/'Assets/Resources/EchoStalker.fbx'),use_selection=True,apply_scale_options='FBX_SCALE_ALL',add_leaf_bones=False,object_types={'MESH'})
print('ECHO STALKER EXPORT',len(joined),sum(len(o.data.polygons) for o in joined))
