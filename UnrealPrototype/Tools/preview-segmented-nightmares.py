"""Studio proof of actual authored mesh and linked copies at 82cm spacing.
Not a runtime rendering or animation. Usage: blender -b <blend> --python <script> -- <out_dir>
"""
import bpy,sys,math
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
head=bpy.data.objects['CentipedeHead'];segment=bpy.data.objects['CentipedeSegment'];giant=bpy.data.objects['NightmareColossus']
def light(name,loc,at,energy,color,size):
    d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.color=color;d.shape='DISK';d.size=size
    o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);o.location=loc;o.rotation_euler=(Vector(at)-o.location).to_track_quat('-Z','Y').to_euler()
def stage(camera_at,look,scale,res):
    for ob in list(bpy.data.objects):
        if ob.type in ('LIGHT','CAMERA'):bpy.data.objects.remove(ob,do_unlink=True)
    at=Vector(look)
    light('Warm rim',at+Vector((-3,2,4)),at,900,(1,.69,.46),3)
    light('Cold rim',at+Vector((4,1,3)),at,1100,(.58,.72,.95),4)
    light('Soft front',at+Vector((-2,-7,4)),at,1200,(.88,.93,1),5)
    d=bpy.data.cameras.new('Studio');cam=bpy.data.objects.new('Studio',d);bpy.context.collection.objects.link(cam);cam.location=camera_at
    cam.rotation_euler=(at-cam.location).to_track_quat('-Z','Y').to_euler();d.type='ORTHO';d.ortho_scale=scale
    s=bpy.context.scene;s.camera=cam;s.render.engine='CYCLES';s.cycles.samples=24;s.cycles.use_denoising=False;s.render.resolution_x=res[0];s.render.resolution_y=res[1];s.render.resolution_percentage=100
    s.world.use_nodes=True;s.world.node_tree.nodes.get('Background').inputs['Color'].default_value=(.025,.032,.045,1)
    s.world.node_tree.nodes.get('Background').inputs['Strength'].default_value=.22;s.view_settings.view_transform='AgX';s.render.image_settings.file_format='PNG'
    return s
head.location=(0,0,.32);segment.hide_render=True;giant.hide_render=True
# 8 centers exactly .82m chord distance, bends chosen for view, actual source linked mesh copies.
x=y=0.;last=Vector((0,0,0))
for i in range(8):
    angle=.23*i+.06
    delta=Vector((.82*math.sin(angle),.82*math.cos(angle),0))
    pos=last+delta
    o=segment.copy();o.data=segment.data;o.hide_render=False;bpy.context.collection.objects.link(o)
    o.location=(pos.x,pos.y,.32);o.rotation_euler.z=-angle
    assert abs((pos-last).length-.82)<1e-5;last=pos
s=stage((7,-6,6),(2.0,2.4,.15),7.8,(1440,900));s.render.filepath=str(out/'centipede-chain.png');bpy.ops.render.render(write_still=True)
for o in bpy.data.objects:
    if o.type=='MESH':o.hide_render=True
giant.hide_render=False;giant.location=(0,0,0)
s=stage((.3,-9,3.8),(0,0,2),5.0,(1000,1300));s.render.filepath=str(out/'nightmare-colossus-front.png');bpy.ops.render.render(write_still=True)
s=stage((8,-2,3.4),(0,0,2),5.0,(1000,1300));s.render.filepath=str(out/'nightmare-colossus-side.png');bpy.ops.render.render(write_still=True)
