# Production asset pipeline: Blender → Unreal 5.9 (Win64)

The existing game has a registered static-mesh pipeline, not a blanket DCC
converter. Stable artifact format: glTF 2.0 (`.gltf + .bin + textures`). Current
source-validated roster: 23 IDs / 67 texture bindings, including CC0 stone and Gothic
Knight. Preserve registered IDs, gameplay envelopes, origins, UVs and material
slots. No USD, FBX or skeletal animation export is implemented here.

## 1. Authoring (Blender 4.3.2)
- Maintain existing Blend sources and scripts; e.g.
  `Tools/author-gothic-knight.py` and `Tools/author-organic-threats.py` produce
  UEM1 payloads and textures. Original Unity resources also contain RCW1 geometry.
  Regenerate only intended assets in a source candidate; preserve IDs and
  game collision/weak-point geometry.
- Check scale, origin/pivot, smooth/explicit normals, UVs and manifold pieces in
  Blender. Authored geometry is in metres; Blender Z-up to glTF Y-up follows
  our existing exporter, including winding correction. Do not apply a second
  axis reflection or scale factor. The glTF identity node retains the pivot.
  Unreal converts metre-scale glTF to centimetres (72m square floor bounds
  become 7200cm square), not by scaling runtime actors after import.
- Name registered meshes `SM_*`, materials `M_*`. Base color is sRGB, normal is
  linear OpenGL tangent-space glTF data; Interchange should convert to native
  orientation. Never blindly flip Green in Blender and again in Unreal. Inspect
  grazing light on known raised relief. The exporter creates linear RGB ORM:
  R=AO, G=roughness (1−smoothness), B=metal. Existing floor matte remap stays.
  A normal map does not provide true displacement; do not fake a height map.
- CC0 downloads: preserve official bytes, URL, author, CC0 license, SHA and bit
  depth in source archive. `prepare-cc0-materials.py` retains 2K pixels and
  converts only channel depth/repacking. See CC0Materials provenance/README.
  Knight is original authored art, not a third-party game model.

## 2. Atomic export & preflight (Python + Node)
From repository root, with the current checked-in manifest and assets:

```powershell
python UnrealPrototype/Tools/export_to_ue5.py --blender "C:\Program Files\Blender Foundation\Blender 4.3\blender.exe"
python UnrealPrototype/Tools/export_to_ue5.py --verify-only
python -B UnrealPrototype/Tests/test_ue5_pipeline.py
```

Use the actual installed Blender path; on Linux `--blender /usr/bin/blender`.
Omit `--blender` only if unavailable and record that roundtrip remains
unverified. Node is required. Wrapper runs the existing exporter, full/staged
validation, ORM fixtures and optional actual Blender glTF import in isolated
temporary staging. Independent Python preflight checks trusted manifest,
23 binary hashes, all texture hashes, exact glTF layout and identity pivots,
bounds, material bindings and CC0 provenance. It publishes only a successful
new local GeneratedImport. If one exists, use --verify-only or explicitly
move that generated directory to backup; no overwrite. No UE Content, Unity
assets, configuration or native build changes during export.

Full validator checks UV/normal/index/bounds and packed channels. Blender
roundtrip checks real source meshes, actual UV/material bindings and dimensions.
Neither is native UE compilation.

## 3. Native UE 5.9 Editor import
Open existing EmberUE.uproject in exact UE 5.9 Editor and build native module
if required. Stop PIE, save dirty assets/maps, use empty level if generated map
is missing. In Tools → Execute Python Script select
`Content/Python/ue5_import_and_setup.py`; or Python console:

```python
import runpy
runpy.run_path(r"C:\your\project\UnrealPrototype\Content\Python\ue5_import_and_setup.py", run_name="__main__")
```

Replace example with actual project path. Wrapper requires a 5.9 engine
version string and bounds API. It preflights the entire current pack and all
existing generated import destinations before delegating to the existing
synchronous Interchange importer. Dirty, stale and partial assets are rejected,
not deleted/replaced. Use a clean Content/Ember staging copy for fresh
imports; preserve existing game packages and saves. Existing importer writes
`/Game/Ember/Meshes/SM_*`, material roles, Nanite for five architectural meshes,
map and sounds. After success wrapper reads real StaticMesh local bounds and
checks expected centimetre dimensions and pivot offsets (horizontal axis
permutation/sign tolerated, vertical checked strictly). Actual signed facing,
collision/movement and normal orientation still require native play review.
Inspect 23 EMBER UE5 UNIT READY markers and final EMBER UE5 PIPELINE READY.
Old importer stays callable for existing CI, and the new native path remains
unverified until actual Editor execution.

## 4. Optional advanced rendering only in an isolated candidate
References verified against Epic's 5.9 documentation, **not enabled here**:
- [Nanite 5.9](https://dev.epicgames.com/documentation/unreal-engine/nanite-virtualized-geometry-in-unreal-engine?application_version=5.9):
  Static Mesh Editor → Nanite settings → Enable Nanite Support on supported
  opaque meshes. Existing importer already enables this only on static arena
  architecture. Inspect Nanite visualization, fallback mesh, collision and GPU
  cost on actual DX12/SM6 card. No blanket enemy Nanite or hardware RT.
- [Substrate 5.9](https://dev.epicgames.com/documentation/unreal-engine/overview-of-substrate-materials-in-unreal-engine?lang=en-US):
  existing projects must explicitly opt in via Project Settings → Rendering,
  then restart. Test on a **separate copy**; prefer Blendable GBuffer as a
  starting point, compare material appearance, cooking and GPU costs. Explicit
  graph conversion is not reversible in editor; never convert live material
  library automatically.
- [Nanite tessellation in 5.9](https://dev.epicgames.com/documentation/unreal-engine/working-with-naniteenabled-content):
  experimental tessellation requires project config
  `r.Nanite.AllowTessellation=1` and `r.Nanite.Tessellation=1` in isolated
  experiment, plus Enable Tessellation and true linear scalar height input to
  root Displacement. Use conservative magnitude, center and fade only if the
  feature exists and verified height map is available. It does not update
  collision/shading automatically. Never displace playable floor or safety rim
  without native physics verification. Test actual GPU VSM/frame cost first.
- [Unity-to-UE asset scale 5.9](https://dev.epicgames.com/documentation/unreal-engine/migrating-assets-from-unity-to-unreal-engine).
  Public Python API references [StaticMesh local bounds](https://dev.epicgames.com/documentation/en-us/unreal-engine/python-api/class/StaticMesh)
  and [engine version](https://dev.epicgames.com/documentation/en-us/unreal-engine/python-api/class/SystemLibrary)
  currently expose experimental 5.8 docs; wrapper requires runtime availability
  in UE5.9 rather than claiming native execution occurred in this cloud test.

No LFS migration, vendor dependency, extra engine feature, hardware flag or
new shader model has been activated by this pipeline.

Three imported repaired optional MagicBolts models are registered only for future native A/B visual testing. Current MagicV2 actor meshes, trail/material hooks and gameplay are unchanged; no runtime-active bolt replacement marker is required. ObserverEye keeps its independent three-model/six-map package and verification.
