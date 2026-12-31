"""Actual glTF re-import comparison in Blender, not native Unreal capture.
Rows: previous/current. Columns: Lance/DarkCrossbow. Same camera, angle, scale and lights."""
import bpy,math,sys
from pathlib import Path
from mathutils import Vector
args=sys.argv[sys.argv.index('--')+1:]
old,new,out=map(lambda s:Path(s).resolve(),args[:3])
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
for row,root in enumerate((old,new)):
    for col,name in enumerate(('SM_Lance','SM_DarkCrossbow')):
        before=set(bpy.data.objects);bpy.ops.import_scene.gltf(filepath=str(root/name/(name+'.gltf')))
        models=[o for o in bpy.data.objects if o not in before and o.type=='MESH']
        assert len(models)==1, name
        ob=models[0];assert len(ob.data.materials)==1
        # FPP-like pitch as used in ApplyViewModelPose; close studio framing
        # deliberately exposes the detail rather than representing native HUD area.
        ob.rotation_euler=(math.radians(14 if col==0 else 9),0,math.radians(-38 if col==0 else -13))
        bpy.context.view_layer.update()
        center=sum((ob.matrix_world @ Vector(v) for v in ob.bound_box),Vector())/8
        ob.location+=Vector((2.65*(col-.5),0,2.65*(.5-row)))-center
        print(('old' if row==0 else 'new'),name,len(ob.data.vertices),len(ob.data.polygons),flush=True)
def light(name,location,energy,color,size):
    data=bpy.data.lights.new(name,'AREA');data.energy=energy;data.color=color;data.shape='DISK';data.size=size
    obj=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(obj)
    obj.location=location;obj.rotation_euler=(-obj.location).to_track_quat('-Z','Y').to_euler()
light('Copper rim',(-5,1,3),1300,(1,.69,.43),4);light('Cool rim',(4,1,2),1500,(.72,.83,1),4);light('Soft front',(-.4,-5,2.1),1200,(.94,.97,1),6)
data=bpy.data.cameras.new('Studio');camera=bpy.data.objects.new('Studio',data);bpy.context.collection.objects.link(camera)
camera.location=(0,-10,8.5);camera.rotation_euler=(-camera.location).to_track_quat('-Z','Y').to_euler();data.type='ORTHO';data.ortho_scale=5.9
scene=bpy.context.scene;scene.camera=camera;scene.render.engine='CYCLES';scene.cycles.samples=24;scene.cycles.use_denoising=False;scene.render.resolution_x=1000;scene.render.resolution_y=1000;scene.render.resolution_percentage=100
scene.world.use_nodes=True;scene.world.node_tree.nodes.get('Background').inputs['Color'].default_value=(.025,.032,.045,1);scene.world.node_tree.nodes.get('Background').inputs['Strength'].default_value=.28
scene.view_settings.view_transform='AgX';scene.render.image_settings.file_format='PNG';scene.render.filepath=str(out);bpy.ops.render.render(write_still=True)
print('LAST FOCUS GLTF REIMPORT AND STUDIO PASS')
