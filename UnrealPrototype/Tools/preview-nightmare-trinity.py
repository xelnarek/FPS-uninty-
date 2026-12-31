"""Actual Blender studio lineup at true common metric scale (not UE gameplay).
blender -b <NightmareTrinity.blend> -t 6 --python this.py -- <output_directory>
"""
import bpy,sys
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.data.objects['BoneBreaker'].location=(-2.0,0,1.10)
bpy.data.objects['WhisperMother'].location=(0,0,1.25)
bpy.data.objects['GraveReaper'].location=(2.0,0,.42)
def light(name,loc,at,energy,color,size):
    d=bpy.data.lights.new(name,'AREA');d.energy=energy;d.color=color;d.shape='DISK';d.size=size
    o=bpy.data.objects.new(name,d);bpy.context.collection.objects.link(o);o.location=loc;o.rotation_euler=(Vector(at)-o.location).to_track_quat('-Z','Y').to_euler()
def stage(camera_at,look,scale,res,key_side):
    for ob in list(bpy.data.objects):
        if ob.type in ('LIGHT','CAMERA'):bpy.data.objects.remove(ob,do_unlink=True)
    at=Vector(look)
    light('Warm rim',at+Vector((-3,2*key_side,4)),at,900,(1,.69,.46),3)
    light('Cold rim',at+Vector((4,1*key_side,3)),at,1100,(.58,.72,.95),4)
    light('Soft front',at+Vector((-2,-7*key_side,4)),at,1400,(.88,.93,1),5)
    d=bpy.data.cameras.new('Studio');cam=bpy.data.objects.new('Studio',d);bpy.context.collection.objects.link(cam);cam.location=camera_at
    cam.rotation_euler=(at-cam.location).to_track_quat('-Z','Y').to_euler();d.type='ORTHO';d.ortho_scale=scale
    s=bpy.context.scene;s.camera=cam;s.render.engine='CYCLES';s.cycles.samples=24;s.cycles.use_denoising=False;s.render.resolution_x=res[0];s.render.resolution_y=res[1];s.render.resolution_percentage=100
    s.world.use_nodes=True;s.world.node_tree.nodes.get('Background').inputs['Color'].default_value=(.025,.032,.045,1)
    s.world.node_tree.nodes.get('Background').inputs['Strength'].default_value=.22;s.view_settings.view_transform='AgX';s.render.image_settings.file_format='PNG'
    return s
s=stage((.3,-9,1.65),(0,0,1.1),6.8,(1600,1000),1);s.render.filepath=str(out/'nightmare-trinity-front.png');bpy.ops.render.render(write_still=True)
s=stage((5,9,1.65),(0,0,1.1),6.8,(1600,1000),-1);s.render.filepath=str(out/'nightmare-trinity-rear.png');bpy.ops.render.render(write_still=True)

# Actual close material views, each centered on its authored role, no geometry changes.
for name,target,eye,span,key in (
 ("BoneBreaker",(-2,0,1.35),(-1.3,-4.5,1.65),1.85,1),
 ("WhisperMother",(0,0,1.40),(.55,-3.9,1.65),1.85,1),
 ("GraveReaper",(2,0,.42),(2.6,-3.0,1.65),1.65,1)):
    for asset in ('BoneBreaker','WhisperMother','GraveReaper'):
        bpy.data.objects[asset].hide_render=asset!=name
    s=stage(eye,target,span,(1000,1000),key)
    s.render.filepath=str(out/(name+'-detail.png'));bpy.ops.render.render(write_still=True)
