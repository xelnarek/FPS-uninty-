"""Author original Unreal expansion assets in Blender 4.3.2.

Run:
  blender -b -t 4 --python Art/Blender/build_unreal_expansion.py -- --root . --no-render

Outputs are generated, never hand-edited:
  UnrealPrototype/SourceAssets/Expansion/*.bytes + texture PNGs
  Art/Blender/UnrealExpansion.blend
The .bytes files use RCW1 float geometry, matching the Unreal exporter.
Coordinates are authored Z-up in Blender and converted to glTF Y-up.
"""
import bpy
import math
import json
import struct
import hashlib
import zlib
import argparse
import sys
from pathlib import Path
from mathutils import Vector

def arguments():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    parser = argparse.ArgumentParser()
    parser.add_argument("--root", default=".")
    parser.add_argument("--no-render", action="store_true")
    parser.add_argument("--resolution", type=int, default=1024)
    return parser.parse_args(args)

OPT = arguments()
ROOT = Path(OPT.root).resolve()
ART = ROOT / "Art" / "Blender"
OUT = ROOT / "UnrealPrototype" / "SourceAssets" / "Expansion"
ART.mkdir(parents=True, exist_ok=True)
OUT.mkdir(parents=True, exist_ok=True)
TEX = max(512, min(2048, OPT.resolution))
ASSETS = []

def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for datablocks in (bpy.data.meshes, bpy.data.curves, bpy.data.cameras, bpy.data.lights):
        for item in list(datablocks):
            if item.users == 0:
                datablocks.remove(item)

def hash32(x, y, seed):
    n = (x * 374761393 + y * 668265263 + seed * 1442695041) & 0xffffffff
    n = ((n ^ (n >> 13)) * 1274126177) & 0xffffffff
    return ((n ^ (n >> 16)) & 0xffffffff) / 4294967295.0

def write_raw_png(path, size, pixels):
    """Write deterministic linear RGBA8 PNG: only IHDR, IDAT and IEND."""
    def chunk(kind, data):
        head = struct.pack(">I", len(data)) + kind + data
        return head + struct.pack(">I", zlib.crc32(kind + data) & 0xffffffff)
    rows = bytearray()
    for y in range(size):
        rows.append(0)  # fixed None filter
        base = y * size * 4
        for i in range(base, base + size * 4):
            rows.append(max(0, min(255, int(round(pixels[i] * 255.0)))))
    header = struct.pack(">IIBBBBB", size, size, 8, 6, 0, 0, 0)
    payload = (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) +
               chunk(b"IDAT", zlib.compress(bytes(rows), 9)) + chunk(b"IEND", b""))
    path.write_bytes(payload)
    return bpy.data.images.load(str(path), check_existing=True)


def make_texture_set(label, base, seed, metallic, roughness):
    size = TEX
    a_pixels = [0.0] * (size * size * 4)
    n_pixels = [0.0] * (size * size * 4)
    p_pixels = [0.0] * (size * size * 4)
    heights = [0.0] * (size * size)
    for y in range(size):
        for x in range(size):
            i = y * size + x
            broad = math.sin((x + seed * 13) * .027) * math.cos((y - seed * 7) * .021)
            grain = hash32(x, y, seed) - .5
            pits = hash32(x // 5, y // 5, seed + 17)
            seam = max(0.0, 1.0 - abs(math.sin((x * .013 + y * .009 + seed) * math.pi * 2)) * 22.0)
            h = .48 + broad * .095 + grain * .10 + (pits - .5) * .08 - seam * .045
            heights[i] = h
            wear = max(0.0, min(1.0, .70 + broad * .10 + grain * .22 - seam * .23))
            cavity = max(0.0, min(1.0, .83 - (1.0 - pits) * .18 - seam * .10))
            for c in range(3):
                factor = wear * (1.0 if c == 0 else .96 if c == 1 else .91)
                a_pixels[i * 4 + c] = max(0.0, min(1.0, base[c] * factor))
            a_pixels[i * 4 + 3] = 1.0
            p_pixels[i * 4 + 0] = max(0.0, min(1.0, metallic + grain * .06 - seam * .08))
            p_pixels[i * 4 + 1] = cavity
            p_pixels[i * 4 + 2] = .0
            # Packed alpha stores smoothness; exporter converts A -> roughness.
            p_pixels[i * 4 + 3] = max(0.0, min(1.0, 1.0 - roughness + broad * .025 + grain * .025))
    # Derive a tangent normal from the generated height field, with wrapped
    # sampling so there is no artificial bright seam at the texture borders.
    for y in range(size):
        ym = (y - 1) % size
        yp = (y + 1) % size
        for x in range(size):
            xm = (x - 1) % size
            xp = (x + 1) % size
            i = y * size + x
            dx = (heights[y * size + xp] - heights[y * size + xm]) * 2.4
            dy = (heights[yp * size + x] - heights[ym * size + x]) * 2.4
            nx, ny, nz = -dx, -dy, 1.0
            length = math.sqrt(nx * nx + ny * ny + nz * nz)
            n_pixels[i * 4 + 0] = nx / length * .5 + .5
            n_pixels[i * 4 + 1] = ny / length * .5 + .5
            n_pixels[i * 4 + 2] = nz / length * .5 + .5
            n_pixels[i * 4 + 3] = 1.0

    # PNG albedo bytes are sRGB-encoded; normal and packed masks remain linear.
    albedo_pixels = list(a_pixels)
    for i in range(0, len(albedo_pixels), 4):
        for channel in range(3):
            value = max(0.0, min(1.0, albedo_pixels[i + channel]))
            albedo_pixels[i + channel] = 12.92 * value if value <= .0031308 else 1.055 * (value ** (1.0 / 2.4)) - .055
    images = []
    for pixels, suffix, color_space in (
        (albedo_pixels, "Albedo", "sRGB"),
        (n_pixels, "Normal", "Non-Color"),
        (p_pixels, "Packed", "Non-Color"),
    ):
        image = write_raw_png(OUT / (label + "_" + suffix + ".png"), size, pixels)
        image.colorspace_settings.name = color_space
        if suffix == "Packed":
            image.alpha_mode = "CHANNEL_PACKED"
        image.pack()
        images.append(image)
    albedo, normal, packed = images
    mat = bpy.data.materials.new(label + "_PBR")
    mat.diffuse_color = (*base, 1.0)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    bsdf = nodes.get("Principled BSDF")
    color_node = nodes.new("ShaderNodeTexImage")
    color_node.image = albedo
    color_node.label = "sRGB base color"
    links.new(color_node.outputs["Color"], bsdf.inputs["Base Color"])
    normal_node = nodes.new("ShaderNodeTexImage")
    normal_node.image = normal
    normal_node.label = "Linear tangent normal"
    nmap = nodes.new("ShaderNodeNormalMap")
    nmap.inputs["Strength"].default_value = .82
    links.new(normal_node.outputs["Color"], nmap.inputs["Color"])
    links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])
    packed_node = nodes.new("ShaderNodeTexImage")
    packed_node.image = packed
    packed_node.label = "Linear packed: R metallic / G AO / A smoothness"
    separate = nodes.new("ShaderNodeSeparateColor")
    links.new(packed_node.outputs["Color"], separate.inputs["Color"])
    links.new(separate.outputs["Red"], bsdf.inputs["Metallic"])
    inverse = nodes.new("ShaderNodeMath")
    inverse.operation = "SUBTRACT"
    inverse.inputs[0].default_value = 1.0
    links.new(packed_node.outputs["Alpha"], inverse.inputs[1])
    links.new(inverse.outputs[0], bsdf.inputs["Roughness"])
    return mat

MATERIALS = {
    "enemy": make_texture_set("ExpansionEnemy", (.22, .17, .12), 41, .48, .54),
    "relic": make_texture_set("ExpansionRelic", (.29, .13, .055), 73, .78, .34),
    "stone": make_texture_set("ExpansionStone", (.12, .145, .18), 107, .16, .68),
}

def deselect():
    bpy.ops.object.select_all(action="DESELECT")

def finish_primitive(obj, bevel=0.0, smooth=False):
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    if bevel > 0:
        mod = obj.modifiers.new("Machined edge chamfer", "BEVEL")
        mod.width = bevel
        mod.segments = 2
        bpy.ops.object.modifier_apply(modifier=mod.name)
    if smooth:
        for poly in obj.data.polygons:
            poly.use_smooth = True
    return obj

def cube(name, loc, dims, bevel=.04, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=rot)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = dims
    return finish_primitive(obj, bevel, False)

def sphere(name, loc, scale, segments=20, rings=12):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, radius=1, location=loc)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    return finish_primitive(obj, 0, True)

def cylinder(name, loc, radius, depth, vertices=12, rot=(0, 0, 0), bevel=.025):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.object
    obj.name = name
    return finish_primitive(obj, bevel, False)

def cone(name, loc, radius1, radius2, depth, vertices=10, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cone_add(vertices=vertices, radius1=radius1, radius2=radius2, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.object
    obj.name = name
    return finish_primitive(obj, .015, False)

def torus(name, loc, major, minor, rot=(0, 0, 0), major_segments=32):
    bpy.ops.mesh.primitive_torus_add(major_segments=major_segments, minor_segments=8, location=loc,
                                    major_radius=major, minor_radius=minor, rotation=rot)
    obj = bpy.context.object
    obj.name = name
    return finish_primitive(obj, 0, True)

def poly_curve(name, points, radius):
    curve = bpy.data.curves.new(name + "_Curve", "CURVE")
    curve.dimensions = "3D"
    curve.resolution_u = 2
    curve.bevel_depth = radius
    curve.bevel_resolution = 3
    spline = curve.splines.new("POLY")
    spline.points.add(len(points) - 1)
    for point, co in zip(spline.points, points):
        point.co = (*co, 1)
    obj = bpy.data.objects.new(name, curve)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.convert(target="MESH")
    obj = bpy.context.object
    return finish_primitive(obj, 0, True)

def build_cinder_golem():
    sphere("Furnace heart", (0, 0, 1.55), (.64, .54, .72))
    cylinder("Heart guard collar", (0, 0, 1.48), .91, .22, 12)
    cube("Torso basalt shell", (0, 0, 1.62), (1.55, .82, 1.62), .18)
    cube("Abdominal slab", (0, -.04, .91), (1.05, .72, .62), .12)
    for side in (-1, 1):
        cube("Shoulder mantle", (side * .98, 0, 2.03), (.82, 1.05, .78), .15, (0, side * .08, side * .15))
        cylinder("Upper arm", (side * 1.22, 0, 1.34), .34, .94, 10, (0, side * .13, 0))
        sphere("Stone fist", (side * 1.28, -.02, .79), (.48, .45, .42), 16, 10)
        cube("Thigh armor", (side * .43, .02, .47), (.62, .68, .84), .10)
        cube("Foot block", (side * .46, .22, .12), (.78, .95, .28), .06)
        cone("Shoulder spike", (side * 1.16, 0, 2.72), .30, .015, .88, 8, (0, side * .35, side * .1))
        cone("Elbow blade", (side * 1.52, -.02, 1.48), .23, .02, .70, 8, (0, side * .75, 0))
    sphere("Crest skull", (0, 0, 2.64), (.55, .49, .47), 18, 12)
    cube("Forehead plate", (0, -.38, 2.78), (.72, .20, .30), .07)
    for side in (-1, 1):
        cone("Hearth horn", (side * .42, .02, 3.06), .25, .02, .92, 9, (0, side * .50, side * .12))
        sphere("Eye socket", (side * .20, -.45, 2.66), (.12, .08, .10), 12, 8)
    for z, radius in ((1.05, .75), (1.58, .92), (2.12, .76)):
        torus("Rib binding", (0, 0, z), radius, .055, (math.pi / 2, 0, 0))
    for side in (-1, 1):
        cube("Chest rune rail", (side * .50, -.44, 1.73), (.10, .09, .66), .025, (0, 0, side * .18))
    cylinder("Back furnace vent", (0, .47, 1.68), .34, .25, 12, (math.pi / 2, 0, 0))

    # Layered impact armor, a visible furnace retainer and segmented feet.
    cube("Cinder overlapping breastplate", (0, -.475, 1.98), (1.08, .14, .58), .08)
    cube("Cinder throat gorget", (0, -.43, 2.37), (.82, .15, .22), .06)
    cube("Cinder jaw guard", (0, -.43, 2.40), (.62, .14, .19), .045)
    torus("Cinder furnace front retainer", (0, -.565, 1.56), .40, .045, (math.pi / 2, 0, 0))
    for side in (-1, 1):
        cube("Cinder shoulder facing", (side * .97, -.55, 2.13), (.58, .13, .43), .06,
             (0, side * .10, side * .13))
        cube("Cinder forearm shield", (side * 1.25, -.36, 1.30), (.50, .14, .36), .07,
             (0, side * .08, 0))
        torus("Cinder elbow seal", (side * 1.24, 0, 1.51), .34, .035)
        cube("Cinder knee guard", (side * .43, -.36, .50), (.54, .13, .34), .06)
        for toe in (-1, 0, 1):
            cube("Cinder segmented toe", (side * .46 + toe * .19, -.30, .12),
                 (.18, .22, .20), .03)
    for index in range(5):
        x = (index - 2) * .17
        cube("Cinder chest rivet", (x, -.565, 1.98), (.055, .045, .075), .018)

def build_ash_wisp():
    cone("Tattered lower shroud", (0, 0, .54), .24, .69, 1.02, 12)
    sphere("Spectral torso", (0, 0, 1.25), (.53, .42, .73), 18, 12)
    sphere("Hollow hood", (0, -.02, 2.05), (.62, .53, .62), 20, 12)
    cone("Hood peak", (0, .02, 2.48), .35, .02, .75, 10)
    cube("Face shadow plate", (0, -.48, 1.99), (.50, .09, .40), .04)
    for side in (-1, 1):
        cone("Crown prong", (side * .43, .03, 2.40), .22, .01, .82, 9, (0, side * .45, 0))
        cylinder("Rib arm", (side * .75, 0, 1.28), .13, .86, 8, (0, side * .25, side * .24))
        sphere("Claw palm", (side * .86, -.02, .84), (.19, .20, .27), 12, 8)
        for k in range(3):
            cone("Finger talon", (side * (.87 + .10 * (k - 1)), -.05, .55), .075, .008, .35, 7, (0, side * .25, 0))
    for z, radius in ((.93, .66), (1.32, .78), (1.72, .62)):
        torus("Ectoplasm orbit", (0, 0, z), radius, .035, (math.pi / 2, 0, 0))
    for side in (-1, 1):
        poly_curve("Trailing wisp", [(side * .28, .10, .55), (side * .52, .12, .10), (side * .72, .05, -.34), (side * .95, -.04, -.58)], .055)

    # A ribbed shroud, raised brow and layered cloth vanes give the wisp a
    # stronger silhouette without adding skeletons or runtime components.
    cube("Ash hood brow ridge", (0, -.51, 2.20), (.54, .10, .15), .035)
    cone("Ash tapered chin", (0, -.47, 1.77), .19, .035, .34, 8)
    torus("Ash reliquary collar", (0, -.03, 1.62), .47, .045, (math.pi / 2, 0, 0))
    for index, z in enumerate((1.08, 1.30, 1.52)):
        width = .30 + index * .035
        poly_curve("Ash rib arch", [(-width, -.375, z), (-width * .65, -.425, z + .10),
                                    (0, -.45, z + .14), (width * .65, -.425, z + .10),
                                    (width, -.375, z)], .025)
    for side in (-1, 1):
        for index in range(3):
            cone("Ash layered shroud vane",
                 (side * (.28 + index * .12), .05 + index * .06, .48 - index * .18),
                 .23 - index * .035, .018, .74 - index * .08, 8,
                 (side * .20, side * (.28 + index * .08), side * .18))
        cube("Ash wrist bracer", (side * .78, -.13, 1.08), (.27, .16, .20), .035,
             (0, side * .16, side * .18))
        cone("Ash outer talon", (side * 1.02, -.08, .69), .10, .008, .42, 8,
             (0, side * .34, 0))

def build_crossbow():
    cube("Crossbow central stock", (0, 0, .08), (.46, .58, 2.0), .13)
    cube("Upper rail", (0, -.03, .68), (.30, .44, 1.34), .055)
    cube("Grip", (0, -.04, -.92), (.42, .62, .66), .09, (.24, 0, 0))
    cube("Trigger guard", (0, -.34, -.56), (.30, .10, .40), .055)
    cube("Bow limb", (0, 0, .88), (3.25, .22, .32), .09)
    for side in (-1, 1):
        cone("Limb tip", (side * 1.62, 0, .88), .16, .035, .42, 8, (0, side * .22, 0))
        cube("Bronze limb brace", (side * .87, -.14, .88), (.18, .12, .46), .03, (0, 0, side * .20))
    poly_curve("Bow string", [(-1.72, -.04, .88), (0, -.04, .08), (1.72, -.04, .88)], .025)
    cylinder("Relic chamber", (0, -.10, .40), .32, .22, 12, (math.pi / 2, 0, 0))
    torus("Chamber bezel", (0, -.25, .40), .27, .045, (math.pi / 2, 0, 0))
    for z in (-.90, -.45, .02, .50, .94):
        cube("Engraved stock band", (0, -.31, z), (.48, .045, .055), .012)
    sphere("Back sight", (0, .04, 1.14), (.14, .12, .18), 12, 8)

    # A machined upper bridge, twin side rails and exposed adjustment hardware.
    cube("Crossbow upper bridge", (0, -.30, 1.12), (.56, .13, .18), .035)
    cube("Crossbow lower rail", (0, -.34, -.16), (.20, .10, .78), .03)
    for side in (-1, 1):
        cube("Crossbow side cheek", (side * .235, -.12, .25), (.11, .26, .86), .035,
             (0, 0, side * .045))
        cylinder("Crossbow bow axle", (side * 1.16, -.04, .88), .105, .32, 10,
                 (math.pi / 2, 0, 0))
        sphere("Crossbow axle cap", (side * 1.16, -.225, .88), (.105, .035, .105), 12, 8)
        for z in (-.72, -.42, -.12, .18, .48):
            sphere("Crossbow stock rivet", (side * .245, -.34, z), (.028, .025, .028), 8, 6)
    for z in (.12, .28, .44, .60):
        cube("Crossbow top rail tooth", (0, -.255, z), (.19, .09, .045), .012)

def build_orb_focus():
    sphere("Focus core", (0, 0, 0), (.58, .58, .58), 24, 16)
    for rot in ((0, 0, 0), (math.pi / 2, 0, 0), (0, math.pi / 2, 0)):
        torus("Orb cage ring", (0, 0, 0), .83, .075, rot)
    for i in range(8):
        a = i * math.tau / 8
        cone("Orb thorn", (.98 * math.cos(a), .98 * math.sin(a), .0), .14, .015, .40, 8,
             (0, .25 * math.sin(a), -a))
    cylinder("Orb pommel", (0, 0, -1.02), .25, .36, 10)
    for i in range(8):
        a = i * math.tau / 8
        sphere("Orb cage jewel", (1.02 * math.cos(a), 1.02 * math.sin(a), .10),
               (.095, .095, .095), 12, 8)
        cone("Orb cage locking tooth", (.72 * math.cos(a), .72 * math.sin(a), .0),
             .095, .018, .24, 8, (0, .18 * math.sin(a), -a))

def build_lance_focus():
    cylinder("Lance haft", (0, 0, 0), .12, 3.10, 12)
    for z in (-1.12, -.46, .52, 1.04):
        torus("Lance grip ring", (0, 0, z), .17, .035)
    cone("Lance spearhead", (0, 0, 1.93), .42, 0.0, 1.18, 10)
    cone("Lance counterweight", (0, 0, -1.77), .23, .06, .48, 10)
    for side in (-1, 1):
        cone("Lance wing", (side * .28, 0, 1.42), .20, .015, .68, 8, (0, side * .65, 0))
    torus("Lance socket", (0, 0, 1.29), .24, .045)
    sphere("Lance crown jewel", (0, -.035, 1.50), (.16, .12, .20), 14, 10)
    for side in (-1, 1):
        cube("Lance haft inlay", (side * .075, -.105, -.10), (.045, .025, 1.12), .012,
             (0, side * .035, side * .035))
        cone("Lance guard thorn", (side * .37, 0, 1.50), .105, .012, .40, 8,
             (0, side * .65, side * .12))

def build_star_focus():
    sphere("Star heart", (0, 0, 0), (.43, .43, .43), 20, 12)
    torus("Star halo", (0, 0, 0), .78, .065, (math.pi / 2, 0, 0))
    for i in range(5):
        a = i * math.tau / 5
        cone("Star point", (.84 * math.cos(a), .84 * math.sin(a), 0), .25, 0, .88, 8,
             (0, .15 * math.sin(a), -a))
        sphere("Star rivet", (.57 * math.cos(a), .57 * math.sin(a), .08), (.11, .11, .11), 10, 6)
    cylinder("Star pommel", (0, 0, -.80), .23, .30, 10)
    for i in range(5):
        a = i * math.tau / 5
        sphere("Star halo jewel", (.78 * math.cos(a), .78 * math.sin(a), .04),
               (.085, .085, .085), 12, 8)
        cone("Star inner barb", (.57 * math.cos(a), .57 * math.sin(a), .06),
             .085, .008, .30, 8, (0, .15 * math.sin(a), -a))

def build_gate():
    cube("Gate left pier", (-3.65, 0, 2.0), (.98, 1.5, 4.0), .15)
    cube("Gate right pier", (3.65, 0, 2.0), (.98, 1.5, 4.0), .15)
    for side in (-1, 1):
        cube("Gate plinth", (side * 3.65, 0, .26), (1.38, 1.95, .52), .09)
        cube("Gate capital", (side * 3.65, 0, 3.76), (1.28, 1.72, .52), .10)
        for z in (1.10, 2.05, 2.95):
            cube("Pier bronze inset", (side * 3.65, -.78, z), (.38, .08, .22), .04)
    points = []
    for i in range(25):
        a = math.pi - math.pi * i / 24
        points.append((3.65 * math.cos(a), 0, 4.05 + 3.65 * math.sin(a)))
    poly_curve("Broken cathedral arch", points, .34)
    for z in (4.15, 7.0):
        torus("Arch seal", (0, 0, z), 3.20 if z > 6 else 3.45, .055, (math.pi / 2, 0, 0))
    sphere("Gate keystone", (0, -.06, 7.72), (.48, .32, .48), 14, 8)
    cone("Gate crown", (0, 0, 8.27), .38, .02, .78, 8)

def build_obelisk():
    cylinder("Obelisk footing", (0, 0, .20), 1.08, .40, 8)
    cone("Obelisk lower body", (0, 0, 1.47), .78, .48, 2.20, 8)
    cylinder("Obelisk upper shaft", (0, 0, 3.07), .48, 1.35, 8, bevel=.015)
    cone("Obelisk crown", (0, 0, 4.05), .48, .015, .68, 8)
    for z in (.72, 1.75, 2.65, 3.60):
        torus("Obelisk binding", (0, 0, z), .57 if z < 2 else .40, .045)
    cube("Obelisk face relief", (0, -.49, 2.55), (.25, .08, 1.42), .035)

def build_brazier():
    cylinder("Brazier foot", (0, 0, .18), .72, .36, 10)
    cone("Brazier pedestal", (0, 0, .86), .58, .29, 1.12, 10)
    cylinder("Brazier stem", (0, 0, 1.62), .31, .62, 10)
    cone("Brazier bowl", (0, 0, 2.08), .78, .43, .52, 12)
    torus("Brazier rim", (0, 0, 2.35), .68, .075)
    for i in range(6):
        a = i * math.tau / 6
        cone("Brazier crown tooth", (.66 * math.cos(a), .66 * math.sin(a), 2.65), .16, .015, .72, 7)
    sphere("Ashfire core", (0, 0, 2.70), (.30, .30, .54), 14, 9)

def build_reliquary():
    cube("Reliquary body", (0, 0, .78), (1.65, 1.12, 1.20), .14)
    cube("Reliquary lid", (0, 0, 1.49), (1.82, 1.25, .28), .10)
    cube("Reliquary foot", (0, 0, .16), (1.92, 1.38, .30), .06)
    for side in (-1, 1):
        cube("Reliquary corner strap", (side * .73, -.58, .84), (.17, .09, 1.05), .035)
        torus("Reliquary handle", (side * .50, -.62, 1.55), .22, .045, (math.pi / 2, 0, 0))
    cube("Reliquary seal plate", (0, -.62, .92), (.42, .09, .50), .055)
    sphere("Reliquary lock", (0, -.69, .94), (.14, .06, .16), 12, 8)

def build_rubble():
    pieces = [
        ((-.45, -.12, .28), (.58, .44, .54)),
        ((.36, .12, .22), (.50, .40, .42)),
        ((.05, .42, .12), (.64, .30, .24)),
        ((-.16, .05, .64), (.28, .26, .42)),
        ((.50, -.20, .48), (.25, .24, .36)),
    ]
    for loc, scale in pieces:
        sphere("Basalt rubble chunk", loc, scale, 10, 6)

def build_terrace():
    # A compact gothic overlook with a broad, climbable six-step approach.
    cube("Terrace basalt deck", (0, 0, 1.72), (10.0, 8.0, .56), .16)
    cube("Terrace bronze front inlay", (0, -3.96, 1.74), (8.2, .10, .18), .035)
    for x in (-4.25, 4.25):
        for y in (-3.15, 3.15):
            cube("Terrace support pier", (x, y, .82), (.78, .78, 1.64), .10)
            cube("Terrace pier capital", (x, y, 1.58), (1.02, 1.02, .22), .05)
        cube("Terrace parapet", (x, 0, 2.18), (.34, 5.8, .72), .07)
        for y in (-2.0, 0.0, 2.0):
            cube("Terrace parapet inset", (x * .91, y, 2.22), (.08, .58, .28), .025)
    cube("Terrace rear lintel", (0, 3.68, 2.32), (8.7, .38, .52), .08)
    for i in range(6):
        rise = (i + 1) * .30
        distance = 4.55 + i * .92
        cube("Terrace broad approach step", (0, distance, rise - .15),
             (5.0, 1.02, .30), .045)
    for x in (-3.35, 3.35):
        cube("Terrace stair cheek", (x, 6.85, .95), (.38, 5.8, .58), .07)
    cylinder("Terrace central seal", (0, -.25, 2.04), .62, .12, 12)
    torus("Terrace seal ring", (0, -.25, 2.12), .72, .045)

def build_orb_bolt():
    sphere("Orb bolt incandescent core", (0, 0, 0), (.42, .42, .42), 20, 12)
    for rot in ((0, 0, 0), (math.pi / 2, 0, 0), (0, math.pi / 2, 0)):
        torus("Orb bolt containment ring", (0, 0, 0), .58, .055, rot)
    for i in range(6):
        a = i * math.tau / 6
        cone("Orb bolt crystal barb", (.62 * math.cos(a), .62 * math.sin(a), .0),
             .12, .012, .36, 8, (0, .22 * math.sin(a), -a))
    cylinder("Orb bolt aft socket", (0, 0, -.54), .22, .28, 10)

def build_lance_bolt():
    cylinder("Lance bolt spine", (0, 0, 0), .105, 1.48, 12)
    cone("Lance bolt piercing head", (0, 0, .92), .28, .012, .74, 10)
    cone("Lance bolt tail", (0, 0, -.86), .16, .025, .32, 8)
    for side in (-1, 1):
        cube("Lance bolt stabilizer", (side * .19, 0, -.46),
             (.38, .08, .28), .025, (0, side * .25, side * .08))
    torus("Lance bolt collar", (0, 0, .48), .16, .035)

def build_star_bolt():
    sphere("Star bolt heart", (0, 0, 0), (.30, .30, .30), 18, 10)
    torus("Star bolt halo", (0, 0, 0), .48, .045, (math.pi / 2, 0, 0))
    for i in range(8):
        a = i * math.tau / 8
        cone("Star bolt point", (.55 * math.cos(a), .55 * math.sin(a), 0),
             .16, .008, .48, 8, (0, .18 * math.sin(a), -a))
    cone("Star bolt forward needle", (0, 0, .62), .18, 0, .62, 9)
    cylinder("Star bolt rear cap", (0, 0, -.47), .18, .24, 9)

def set_uv_and_export(obj, name, material_key):
    mesh = obj.data
    mesh.update()
    mesh.calc_loop_triangles()
    if not mesh.uv_layers:
        uv_layer = mesh.uv_layers.new(name="StoneScaleUV")
    else:
        uv_layer = mesh.uv_layers.active
    for poly in mesh.polygons:
        n = poly.normal
        axis = max(range(3), key=lambda k: abs(n[k]))
        for li in poly.loop_indices:
            co = mesh.vertices[mesh.loops[li].vertex_index].co
            if axis == 0:
                u, v = co.y, co.z
            elif axis == 1:
                u, v = co.x, co.z
            else:
                u, v = co.x, co.y
            uv_layer.data[li].uv = (u * .34, v * .34)
    mesh.calc_loop_triangles()
    vertices = []
    indices = []
    lookup = {}
    all_points = []
    for tri in mesh.loop_triangles:
        # Blender Z-up -> glTF Y-up, so reverse winding for the axis swap.
        for slot in (0, 2, 1):
            li = tri.loops[slot]
            loop = mesh.loops[li]
            co = mesh.vertices[loop.vertex_index].co
            no = mesh.corner_normals[li].vector
            uv = uv_layer.data[li].uv
            values = (float(co.x), float(co.z), float(co.y),
                      float(no.x), float(no.z), float(no.y),
                      float(uv.x), float(uv.y))
            key = tuple(round(v, 6) for v in values)
            if key not in lookup:
                lookup[key] = len(vertices)
                vertices.append(values)
            indices.append(lookup[key])
            all_points.append((co.x, co.z, co.y))
    if len(vertices) < 24 or len(indices) < 72 or len(vertices) > 65535 or len(indices) % 3:
        raise RuntimeError(f"{name}: invalid mesh size vertices={len(vertices)} indices={len(indices)}")
    output = OUT / (name[3:] + ".bytes")
    with output.open("wb") as handle:
        handle.write(b"RCW1")
        handle.write(struct.pack("<II", len(vertices), len(indices)))
        for row in vertices:
            handle.write(struct.pack("<8f", *row))
        handle.write(struct.pack("<" + str(len(indices)) + "H", *indices))
    digest = hashlib.sha256(output.read_bytes()).hexdigest()
    bounds = [[round(min(p[k] for p in all_points), 5), round(max(p[k] for p in all_points), 5)] for k in range(3)]
    return {
        "name": name, "file": output.name, "format": "RCW1", "vertices": len(vertices),
        "triangles": len(indices) // 3, "bounds_glTF": bounds, "sha256": digest,
        "material": material_key
    }

def build_asset(name, family, builder):
    deselect()
    before = set(bpy.data.objects)
    builder()
    parts = [o for o in bpy.data.objects if o not in before]
    if not parts:
        raise RuntimeError(name + ": Blender builder created no geometry")
    for item in parts:
        item.select_set(True)
        bpy.context.view_layer.objects.active = item
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    deselect()
    for item in parts:
        item.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    obj = bpy.context.object
    obj.name = name
    obj.data.name = name + "_Mesh"
    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    obj.location = (0, 0, 0)
    obj.rotation_euler = (0, 0, 0)
    obj.scale = (1, 1, 1)
    # Gameplay-facing convention: enemies look along +X, not Blender's -Y.
    if name in ("SM_CinderGolem", "SM_AshWisp"):
        for vertex in obj.data.vertices:
            x, y, z = vertex.co
            vertex.co = Vector((-y, x, z))
    # Hand-held lance/crossbow shafts point forward along +X in the FPS view.
    elif name in ("SM_DarkCrossbowForge", "SM_LanceFocusMk2", "SM_OrbBolt", "SM_LanceBolt", "SM_StarBolt"):
        for vertex in obj.data.vertices:
            x, y, z = vertex.co
            vertex.co = Vector((z, x, y))
    obj.data.update()
    obj.data.materials.clear()
    obj.data.materials.append(MATERIALS[family])
    obj["EmberAsset"] = name
    obj["MaterialFamily"] = family
    for poly in obj.data.polygons:
        poly.use_smooth = True
    record = set_uv_and_export(obj, name, family)
    ASSETS.append(record)
    return obj

def add_gallery_scene(objects):
    floor_mat = bpy.data.materials.new("PreviewOnly_Black")
    floor_mat.diffuse_color = (.055, .068, .086, 1)
    floor_mat.use_nodes = True
    floor_mat.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value = (.055, .068, .086, 1)
    bpy.ops.mesh.primitive_plane_add(size=46, location=(0, 0, -.42))
    plane = bpy.context.object
    plane.name = "Preview only - not exported"
    plane.data.materials.append(floor_mat)
    # A three-row gallery keeps every authored item visible in the source .blend.
    for index, obj in enumerate(objects):
        col = index % 6
        row = index // 6
        obj.location = ((col - 2.5) * 5.3, (row - 1.0) * 6.0, 0)
        obj["GalleryIndex"] = index
    def aim(light, target):
        light.rotation_euler = (Vector(target) - light.location).to_track_quat("-Z", "Y").to_euler()
    data = bpy.data.lights.new("Cool studio key", "AREA")
    data.energy = 4600
    data.shape = "DISK"
    data.size = 16
    key = bpy.data.objects.new("Cool studio key", data)
    bpy.context.collection.objects.link(key)
    key.location = (0, -13, 20)
    aim(key, (0, 0, 1))
    data = bpy.data.lights.new("Warm rim", "AREA")
    data.energy = 2900
    data.color = (1.0, .34, .12)
    data.size = 14
    rim = bpy.data.objects.new("Warm rim", data)
    bpy.context.collection.objects.link(rim)
    rim.location = (13, 7, 11)
    aim(rim, (0, 0, 1))
    data = bpy.data.lights.new("Soft frontal fill", "AREA")
    data.energy = 3200
    data.color = (.52, .66, 1.0)
    data.shape = "DISK"
    data.size = 22
    fill = bpy.data.objects.new("Soft frontal fill", data)
    bpy.context.collection.objects.link(fill)
    fill.location = (-15, 1, 16)
    aim(fill, (0, 1.5, 1.0))
    cam_data = bpy.data.cameras.new("Expansion gallery camera")
    cam = bpy.data.objects.new("Expansion gallery camera", cam_data)
    bpy.context.collection.objects.link(cam)
    cam.location = (19, -29, 22)
    aim(cam, (0, 1.5, 1.1))
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = 38
    bpy.context.scene.camera = cam
    world = bpy.data.worlds.new("Ember Expansion Preview") if not bpy.data.worlds else bpy.data.worlds[0]
    bpy.context.scene.world = world
    world.color = (.12, .15, .20)
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 8
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 840
    scene.render.resolution_percentage = 100
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.exposure = .35
    scene.view_settings.gamma = 1.0
    scene.render.filepath = str(ART / "UnrealExpansionPreview.png")
    if not OPT.no_render:
        bpy.ops.render.render(write_still=True)

def main():
    clear_scene()
    objects = []
    objects.append(build_asset("SM_CinderGolem", "enemy", build_cinder_golem))
    objects.append(build_asset("SM_AshWisp", "enemy", build_ash_wisp))
    objects.append(build_asset("SM_DarkCrossbowForge", "relic", build_crossbow))
    objects.append(build_asset("SM_OrbFocusMk2", "relic", build_orb_focus))
    objects.append(build_asset("SM_LanceFocusMk2", "relic", build_lance_focus))
    objects.append(build_asset("SM_StarFocusMk2", "relic", build_star_focus))
    objects.append(build_asset("SM_AbyssGate", "stone", build_gate))
    objects.append(build_asset("SM_AbyssObelisk", "stone", build_obelisk))
    objects.append(build_asset("SM_AbyssBrazier", "stone", build_brazier))
    objects.append(build_asset("SM_AbyssReliquary", "stone", build_reliquary))
    objects.append(build_asset("SM_AbyssRubble", "stone", build_rubble))
    objects.append(build_asset("SM_AbyssTerrace", "stone", build_terrace))
    objects.append(build_asset("SM_OrbBolt", "relic", build_orb_bolt))
    objects.append(build_asset("SM_LanceBolt", "relic", build_lance_bolt))
    objects.append(build_asset("SM_StarBolt", "relic", build_star_bolt))
    add_gallery_scene(objects)
    manifest = {
        "schema": "ember.unreal-expansion.v1",
        "blender": bpy.app.version_string,
        "coordinates": "Blender Z-up -> glTF Y-up metres; UE import converts to centimetres",
        "mapRadiusMetres": 52,
        "playableRadiusMetres": 50.5,
        "assets": ASSETS,
        "textures": [
            {"file": label + suffix + ".png", "role": role}
            for label in ("ExpansionEnemy_", "ExpansionRelic_", "ExpansionStone_")
            for suffix, role in (("Albedo", "base"), ("Normal", "normal"), ("Packed", "orm"))
        ],
    }
    manifest_path = OUT / "manifest.json"
    manifest_path.write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
    blend_path = ART / "UnrealExpansion.blend"
    bpy.ops.wm.save_as_mainfile(filepath=str(blend_path), compress=True)
    print("EMBER BLENDER EXPANSION PASS:", len(ASSETS), "models;",
          sum(x["triangles"] for x in ASSETS), "triangles; textures", len(manifest["textures"]))
    print("EMBER BLENDER MANIFEST:", manifest_path)
    print("EMBER BLENDER SOURCE:", blend_path)

if __name__ == "__main__":
    main()
