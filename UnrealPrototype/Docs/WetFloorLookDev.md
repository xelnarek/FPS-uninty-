# Wet floor: optional native look-development

The verified 36m disk has a photographic stone material. Its floor-specific
ORM conversion deliberately remaps roughness to 140..255 (55%-100%, actual
source samples about 70%-99%). The visual problem is an almost entirely
matte floor, not the lack of another mesh. This candidate keeps all 23
catalogue meshes and their manifest, collision cylinder, floor transform,
boundary, lighting and fog unchanged.

## Material

An additional original arena-space 1K linear mask controls a single opaque
Default Lit material. It samples the **same three imported** base, normal,
and ORM textures, plus one small mask. Normal strength varies from .65 to
.18, roughness from the original dry ORM to .14, and base color from existing
stone tint to 67% of its dry linear value. Metallic is always 0 (the original
stone packed metallic channel is also entirely zero), specular .5 to .25,
AO strength .7. No emissive contribution, translucency, extra plane, geometry
offset, displacement, collision, additional lights, material tick, Substrate
flag, clear-coat global setting or reflection-plane pass.

This models a local dielectric film using ordinary Default Lit shading, not
a separately simulated water body or a claimed physical double-layer coat.
Existing Lumen/SSR/quality settings determine actual reflections. Reflections
of unlit emissive eclipse cannot be guaranteed; only native A/B can verify
directional performance and appearance.

## Native opt-in (default dry path is intact)

1. Export and import the normal verified catalogue from a clean generated
   content copy, using the existing pipeline. For the optional native test
   set the environment variable `EMBER_WET_FLOOR=1` for the **editor import**
   process. Example in PowerShell: `$env:EMBER_WET_FLOOR = '1'`.
   The existing importer invokes the independent `import_wet_floor.py` after
   all original imports are verified. It refuses to modify the original
   floor, ambiguous texture roles, virtual textures, wrong mask digest,
   incompatible imported roles or stale lookdev assets.
2. Expect `EMBER WET FLOOR LOOKDEV READY 4 texture bindings, opaque dielectric`.
   Inspect the actual material graph and shader compilation errors in UE.
   Verify the material has four project-owned bindings and Nanite/ISM
   usage. The optional material is in `/Game/Ember/LookDev/WetFloor`,
   under the existing always-cook path.
3. Build/cook normally. Launch exact same build twice, first without new
   flag, second with `-EmberWetFloor`. The latter logs
   `EMBER WET FLOOR LOOKDEV ACTIVE`; if the asset is missing it logs a
   warning and uses the verified dry material. No new menu setting.
4. Capture identical camera positions, High/Ultra and low fallback, RTX
   GPU time, lighting stability across eclipse, visibility of enemies,
   and rim readability. Reject if low quality is excessively glossy, if
   shader compile fails, if existing dry visuals change, or if costs
   regress beyond a small measured margin. Do not enable by default until
   this native test passes. Remove env var and omit launch flag for baseline.

Portable: `python -m unittest discover -s Tests -p test_wet_floor.py -v`.
Blender preview: `blender -b --python Tools/preview-wet-floor.py -- <folder>`.
Preview renders the exact photograph/mask on a 36m disk under representative
studio lights and does not simulate or claim Unreal renderer output.

UE 5.9 official reference: [Texture Material Expressions](https://dev.epicgames.com/documentation/unreal-engine/texture-material-expressions-in-unreal-engine);
[Vector Operation Material Expressions](https://dev.epicgames.com/documentation/unreal-engine/vector-operation-material-expressions-in-unreal-engine).
Latest indexed Python API [MaterialEditingLibrary 5.8](https://dev.epicgames.com/documentation/en-us/unreal-engine/python-api/class/MaterialEditingLibrary) documents the graph creation/connect methods used here;
engine-specific node/primitives must still be verified in actual UE5.9.
