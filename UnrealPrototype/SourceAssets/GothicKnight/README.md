# Gothic Knight – original Ember Abyss enemy art

Original Blender 4.3.2 procedural sculpt using project-authored forms and
texture generation; no downloaded game meshes, copyrighted models, third-party
textures, paid content or extra Unreal packages. Reuses the existing project's
organic mesh exporter and atlas framework. Source model and packed original
textures retained in `GothicKnight.blend`.

The previous 2,880-triangle Knight is replaced by a 14,958-triangle / 9,568
export-vertex model. Closed individual forged components: layered curved
pauldrons, horned visor, articulated-look gauntlet and greave plates, chest
emblem, leather panels and metallic trim. This is a **rigid visual mesh**;
existing runtime motion/weak-point and collision logic are untouched. It does
not claim a skeletal rig. The 59 individually manifold closed components have
22,437 welded edges, nondegenerate UVs and outward winding. The exact original
bounds and pivot are preserved; registered `SM_Knight` ID unchanged. Original
Unity Knight assets untouched.

Albedo 1024², tangent-space normal and linear packed metal/AO/smoothness 512².
Existing deterministic glTF converter emits a single material with ORM and
normal scale .65; no emissive texture. UE import validates real texture roles
and sRGB/linear color space. Existing runtime eye/telegraph remains.

Reproduction:
```
blender -b -t 6 --python UnrealPrototype/Tools/author-gothic-knight.py -- --root . --preview Knight.png
node UnrealPrototype/Tools/export-assets.mjs .
node UnrealPrototype/Tools/validate-assets.mjs .
node UnrealPrototype/Tools/test-orm.mjs
node UnrealPrototype/Tools/validate-assets.mjs --staged
```
Use a clean generated import for Unreal; regenerate content assets and perform
native RTX perf/playtest before release. At 48 enemies all using this mesh the
worst-case model triangle total would be 717,984 before culling; real enemy
mix and native frame timing must be measured, not assumed.
