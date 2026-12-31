"""Actual Blender studio render of repaired glTF assets. Not in-game footage."""
import bpy,sys
from pathlib import Path
from mathutils import Vector
args=sys.argv[sys.argv.index('--')+1:]
root=Path(args[0]).resolve();output=str(Path(args[1]).resolve())
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
for name,x in [('SM_OrbBolt',-2.7),('SM_LanceBolt',0),('SM_StarBolt',2.7)]:
    before=set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(root/name/(name+'.gltf')))
    objects=[o for o in bpy.data.objects if o not in before and o.type=='MESH']
    assert len(objects)==1
    obj=objects[0];obj.location.x+=x
def light(name,location,energy,color,size):
    data=bpy.data.lights.new(name,'AREA');data.energy=energy;data.color=color;data.shape='DISK';data.size=size
    obj=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(obj)
    obj.location=location;obj.rotation_euler=(-obj.location).to_track_quat('-Z','Y').to_euler()
light('Warm rim',(-5,1,3),1000,(1,.55,.31),4);light('Cool rim',(4,1,2),1200,(.58,.72,1),4);light('Soft front',(-.4,-5,2.1),950,(.91,.92,1),5)
data=bpy.data.cameras.new('Studio');camera=bpy.data.objects.new('Studio',data);bpy.context.collection.objects.link(camera)
camera.location=(.2,-11,3.8);camera.rotation_euler=(-camera.location).to_track_quat('-Z','Y').to_euler();data.type='ORTHO';data.ortho_scale=8.5
scene=bpy.context.scene;scene.camera=camera;scene.render.engine='CYCLES';scene.cycles.samples=48;scene.cycles.use_denoising=False;scene.render.resolution_x=1440;scene.render.resolution_y=720;scene.render.resolution_percentage=100
scene.world.use_nodes=True;scene.world.node_tree.nodes.get('Background').inputs['Color'].default_value=(.025,.032,.045,1);scene.world.node_tree.nodes.get('Background').inputs['Strength'].default_value=.22
scene.view_settings.view_transform='AgX';scene.render.image_settings.file_format='PNG';scene.render.filepath=output;bpy.ops.render.render(write_still=True)
print('EMBER MAGIC BOLT BLENDER STUDIO PASS')
