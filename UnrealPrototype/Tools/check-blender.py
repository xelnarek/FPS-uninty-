"""blender -b --factory-startup --python-exit-code 1 --python Tools/check-blender.py"""
import json
from pathlib import Path
import bpy

root = Path(__file__).resolve().parents[1] / "GeneratedImport"
entries = json.loads((root / "manifest.json").read_text(encoding="utf-8"))
for entry in entries:
    path = root / entry["file"]
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=str(path))
    meshes = [o for o in bpy.data.objects if o not in before and o.type == "MESH"]
    assert len(meshes) == 1, path
    obj, = meshes
    data = obj.data
    data.calc_loop_triangles()
    assert len(data.loop_triangles) == entry["triangles"], path
    assert data.uv_layers.active and len(data.materials) == 1, path
    mat = data.materials[0]
    nodes = mat.node_tree.nodes
    surface, = [n for n in nodes if n.type == 'BSDF_PRINCIPLED']
    for socket in ('Base Color', 'Normal'):
        assert surface.inputs[socket].is_linked, (path, socket)
    images = {Path(bpy.path.abspath(n.image.filepath)).resolve() for n in nodes
              if n.type == 'TEX_IMAGE' and n.image and n.image.size[0] > 0}
    assert images == {path.parent / i["filename"] for i in entry["images"]}, (path, images)
    # glTF is Y-up, Blender Z-up. Check dimensions in metres after import.
    for dim, axis in zip(obj.dimensions, (0, 2, 1)):
        lo, hi = entry["bounds"][axis]
        assert abs(dim - (hi - lo)) < .001, (path, dim, lo, hi)
    print("EMBER BLENDER", obj.name, tuple(round(d, 3) for d in obj.dimensions), len(images))
assert len(entries) == 20
print("EMBER BLENDER PASS", len(entries))
