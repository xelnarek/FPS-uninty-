"""Blender-only lookdev comparison, using the exact photo and wetness source maps."""
import bpy
import math
import sys
from pathlib import Path
from mathutils import Vector

ROOT=Path(__file__).resolve().parents[1]
DEST=Path(sys.argv[sys.argv.index('--')+1]) if '--' in sys.argv else ROOT/'Saved/WetFloorPreview'
DEST.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
bpy.ops.mesh.primitive_circle_add(vertices=128,radius=36,fill_type='NGON')
floor=bpy.context.object
floor.name='Verified 36m disk (same UV0)'
mesh=floor.data
uv=mesh.uv_layers.new(name='SourceUV')
for face in mesh.polygons:
    for li in face.loop_indices:
        p=mesh.vertices[mesh.loops[li].vertex_index].co
        # Blender image V grows upward; glTF image UV0 V grows down.
        uv.data[li].uv=(12+0.27*p.x,1-(12-0.27*p.y))
mat=bpy.data.materials.new('Wet floor material approximation')
floor.data.materials.append(mat)
mat.use_nodes=True
n=mat.node_tree.nodes;l=mat.node_tree.links
n.clear()
def node(typ): return n.new(typ)
def image(path,space):
    t=node('ShaderNodeTexImage'); t.image=bpy.data.images.load(str(path),check_existing=True)
    t.image.colorspace_settings.name=space
    return t
def mathnode(op,a=None,b=None):
    k=node('ShaderNodeMath');k.operation=op
    for i,x in enumerate((a,b)):
        if x is None:continue
        if isinstance(x,(float,int)):k.inputs[i].default_value=x
        else:l.new(x,k.inputs[i])
    return k.outputs[0]
def multiply_color(a,b):
    k=node('ShaderNodeMixRGB');k.blend_type='MULTIPLY';k.inputs[0].default_value=1
    for i,x in enumerate((a,b),1):
        if isinstance(x,tuple):k.inputs[i].default_value=x
        else:l.new(x,k.inputs[i])
    return k.outputs[0]
def mix(a,b,alpha):
    k=node('ShaderNodeMixRGB');l.new(alpha,k.inputs[0])
    for i,x in enumerate((a,b),1):
        if isinstance(x,tuple):k.inputs[i].default_value=x
        else:l.new(x,k.inputs[i])
    return k.outputs[0]
p=ROOT/'SourceAssets/CC0Materials'
base=image(p/'monastery_stone_floor_diff_2k.jpg','sRGB')
normal=image(p/'monastery_stone_floor_nor_gl_2k.png','Non-Color')
packed=image(p/'monastery_stone_floor_packed_2k.png','Non-Color')
packed.image.alpha_mode='CHANNEL_PACKED'
mask=image(ROOT/'SourceAssets/WetFloor/AbyssWetness.png','Non-Color');mask.extension='EXTEND'
uvn=node('ShaderNodeTexCoord')
# Use Generated on the exact disk: x/y normalized 0..1. Flip y as PNG/glTF conventions require.
sep=node('ShaderNodeSeparateXYZ');l.new(uvn.outputs['Generated'],sep.inputs[0])
coords=node('ShaderNodeCombineXYZ');l.new(sep.outputs['X'],coords.inputs['X']);l.new(sep.outputs['Y'],coords.inputs['Y'])
l.new(coords.outputs[0],mask.inputs['Vector'])
channel=node('ShaderNodeSeparateColor');l.new(mask.outputs['Color'],channel.inputs[0])
wetStrength=node('ShaderNodeValue');wetStrength.outputs[0].default_value=1
wet=mathnode('MULTIPLY',channel.outputs[0],wetStrength.outputs[0])
dry=multiply_color(base.outputs['Color'],(.78,.74,.68,1))
wetColor=multiply_color(dry,(.67,.67,.67,1))
color=mix(dry,wetColor,wet)
dryRough=mathnode('ADD',140/255,mathnode('MULTIPLY',115/255,mathnode('SUBTRACT',1,packed.outputs['Alpha'])))
rough=mathnode('ADD',mathnode('MULTIPLY',dryRough,mathnode('SUBTRACT',1,wet)),mathnode('MULTIPLY',wet,.14))
nm=node('ShaderNodeNormalMap');l.new(normal.outputs['Color'],nm.inputs['Color'])
l.new(mathnode('SUBTRACT',.65,mathnode('MULTIPLY',wet,.47)),nm.inputs['Strength'])
bsdf=node('ShaderNodeBsdfPrincipled');out=node('ShaderNodeOutputMaterial')
l.new(color,bsdf.inputs['Base Color']);l.new(rough,bsdf.inputs['Roughness']);l.new(nm.outputs[0],bsdf.inputs['Normal'])
bsdf.inputs['Metallic'].default_value=0
l.new(mathnode('SUBTRACT',.5,mathnode('MULTIPLY',wet,.25)),bsdf.inputs['Specular IOR Level'])
l.new(bsdf.outputs[0],out.inputs[0])
# Studio-only light panels, unchanged between A/B, deliberately not the UE arena.
def area(name,loc,at,power,color,size):
    data=bpy.data.lights.new(name,'AREA');data.energy=power;data.color=color;data.shape='DISK';data.size=size
    obj=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(obj)
    obj.location=loc;obj.rotation_euler=(Vector(at)-obj.location).to_track_quat('-Z','Y').to_euler()
area('Amber reflected panel',(9,2,6),(0,0,0),3400,(1,.55,.27),3.0)
area('Cold reflected panel',(-8,9,6),(0,0,0),3000,(.58,.72,1),3.8)
area('Soft fill',(0,-8,8),(0,0,0),1800,(.85,.88,1),6.5)
camera_data=bpy.data.cameras.new('Studio');camera=bpy.data.objects.new('Studio',camera_data)
bpy.context.collection.objects.link(camera);camera.location=(0,-16,3.8)
camera.rotation_euler=(Vector((0,5,0))-camera.location).to_track_quat('-Z','Y').to_euler();camera_data.lens=25
scene=bpy.context.scene;scene.camera=camera
scene.world.color=(.055,.055,.055)
scene.render.engine='CYCLES';scene.cycles.samples=48
scene.cycles.use_denoising=False
scene.render.resolution_x=960;scene.render.resolution_y=540;scene.render.resolution_percentage=100
scene.view_settings.view_transform='AgX'
for name,alpha in [('dry',0),('wet',1)]:
    wetStrength.outputs[0].default_value=alpha
    scene.render.filepath=str(DEST/(name+'.png'))
    bpy.ops.render.render(write_still=True)
print('Blender studio A/B complete',DEST)
