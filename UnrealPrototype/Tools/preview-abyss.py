"""Blender composition proof of the exact glTF environment exports. Not an Unreal screenshot.
Run: blender -b -t 6 --python UnrealPrototype/Tools/preview-abyss.py -- UnrealPrototype/GeneratedImport abyss-preview.png
"""
import bpy, math, sys
from pathlib import Path
from mathutils import Vector
args=sys.argv[sys.argv.index('--')+1:]
root=Path(args[0]).resolve(); output=str(Path(args[1]).resolve())
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
def load(name):
    before=set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(root/name/(name+'.gltf')))
    return [o for o in bpy.data.objects if o not in before]
for name in ['SM_AbyssFoundation','SM_AbyssFloor','SM_AbyssRimInlay','SM_AbyssArches']:
    for o in load(name):
        if name in ['SM_AbyssFloor','SM_AbyssRimInlay']:o.location.z+=.01
columns=load('SM_RivenColumn')
for i in range(12):
    angle=i*math.tau/12
    for template in columns:
        ob=template if i==0 else template.copy()
        if i: bpy.context.collection.objects.link(ob)
        ob.location=(41*math.cos(angle),41*math.sin(angle),0)
def light(name,kind,loc,energy,color,radius=1,target=None):
    data=bpy.data.lights.new(name,kind);data.energy=energy;data.color=color
    if kind=='POINT':data.shadow_soft_size=radius
    if kind=='SUN':data.angle=.045
    ob=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(ob);ob.location=loc
    if target is not None:ob.rotation_euler=(Vector(target)-ob.location).to_track_quat('-Z','Y').to_euler()
for i in range(0,12,2):
    a=i*math.tau/12;loc=(33.7*math.cos(a),33.7*math.sin(a),2.8)
    light('Practical '+str(i),'POINT',loc,4200,(1,.32,.11) if i%4==0 else (.23,.58,1),.85)
light('Moon key','SUN',(12,-22,35),.55,(.58,.72,1),target=(0,0,0))
light('Soft backfill','SUN',(-18,10,8),.13,(.30,.42,.7),target=(0,0,0))
# Preview-only fog approximation; in UE actual ExponentialHeightFog controls scattering.
bpy.ops.mesh.primitive_cube_add(size=2,location=(0,0,5.0));fog=bpy.context.object;fog.name='Blender fog composition only';fog.scale=(54,54,10)
mat=bpy.data.materials.new('Cold ground haze');mat.use_nodes=True;nt=mat.node_tree;nt.nodes.clear();out=nt.nodes.new('ShaderNodeOutputMaterial');vol=nt.nodes.new('ShaderNodeVolumeScatter');vol.inputs['Color'].default_value=(.24,.33,.45,1);coord=nt.nodes.new('ShaderNodeTexCoord');sep=nt.nodes.new('ShaderNodeSeparateXYZ');nt.links.new(coord.outputs['Generated'],sep.inputs[0]);fade=nt.nodes.new('ShaderNodeMath');fade.operation='SUBTRACT';fade.inputs[0].default_value=1;nt.links.new(sep.outputs['Z'],fade.inputs[1]);curve=nt.nodes.new('ShaderNodeMath');curve.operation='POWER';curve.inputs[1].default_value=4;nt.links.new(fade.outputs[0],curve.inputs[0]);density=nt.nodes.new('ShaderNodeMath');density.operation='MULTIPLY';density.inputs[1].default_value=.026;nt.links.new(curve.outputs[0],density.inputs[0]);nt.links.new(density.outputs[0],vol.inputs['Density']);vol.inputs['Anisotropy'].default_value=.25;nt.links.new(vol.outputs['Volume'],out.inputs['Volume']);fog.data.materials.append(mat)
data=bpy.data.cameras.new('Wide composition');camera=bpy.data.objects.new('Wide composition',data);bpy.context.collection.objects.link(camera)
camera.location=(0,-34.5,4.7);camera.rotation_euler=(Vector((0,13,6.1))-camera.location).to_track_quat('-Z','Y').to_euler();data.lens=18
scene=bpy.context.scene;scene.camera=camera;scene.render.engine='CYCLES';scene.cycles.samples=64;scene.cycles.use_denoising=False
scene.render.resolution_x=1440;scene.render.resolution_y=810;scene.render.resolution_percentage=100
scene.world.use_nodes=True;scene.world.node_tree.nodes.get('Background').inputs['Color'].default_value=(.003,.005,.009,1);scene.world.node_tree.nodes.get('Background').inputs['Strength'].default_value=.15;scene.view_settings.view_transform='AgX';scene.view_settings.exposure=-.25
scene.render.image_settings.file_format='PNG';scene.render.filepath=output;bpy.ops.render.render(write_still=True)
print('BLENDER EXACT GLTF COMPOSITION PREVIEW PASS')
