"""Matched studio shot for original Blender sources (not Unity/UE gameplay).
blender -b <OrganicThreats.blend> -t 6 --python preview-organic-threats.py -- <output.png>
"""
import bpy,sys
from mathutils import Vector
from pathlib import Path
out=sys.argv[sys.argv.index('--')+1]
def light(name,loc,energy,color,size):
    d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.color=color;d.shape='DISK';d.size=size
    o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);o.location=loc
    o.rotation_euler=(-o.location).to_track_quat('-Z','Y').to_euler()
light('Warm rim',(-3,1,3),550,(1,.72,.54),2.6)
light('Cold rim',(3,1,2),650,(.58,.72,.85),2.5)
light('Soft front',(-.4,-5,2.1),520,(.86,.89,1),3.7)
camera_data=bpy.data.cameras.new('Studio');camera=bpy.data.objects.new('Studio',camera_data);bpy.context.collection.objects.link(camera)
camera.location=(.35,-7,.6);camera.rotation_euler=(Vector((.12,0,.04))-camera.location).to_track_quat('-Z','Y').to_euler()
camera_data.type='ORTHO';camera_data.ortho_scale=4.2
s=bpy.context.scene;s.camera=camera;s.render.engine='CYCLES';s.cycles.samples=24;s.cycles.use_denoising=False
s.render.resolution_x=1440;s.render.resolution_y=900;s.render.resolution_percentage=100
s.world.use_nodes=True;s.world.node_tree.nodes.get('Background').inputs['Color'].default_value=(.025,.032,.045,1)
s.world.node_tree.nodes.get('Background').inputs['Strength'].default_value=.22
s.view_settings.view_transform='AgX';s.render.image_settings.file_format='PNG';s.render.filepath=out
bpy.ops.render.render(write_still=True)
