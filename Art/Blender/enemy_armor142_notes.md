# Original combat armor — Ember Abyss 1.42

Authoring: Blender 4.3.2, actual editable packed source `EnemyArmor142.blend` and deterministic `build_enemy_armor142.py`. The exported meshes contain baked three-dimensional plating, not flat shader-only embellishments. The studio render is visual evidence of the actual exported shell components; it is **not a Unity gameplay screenshot**. The unchanged in-game skull mask, joints, fangs, eyes, gems and guard sigil are attached by the existing game code.

| Asset | Original new armor vertices | Triangles | closed sculpt components | Color/normal |
|---|---:|---:|---:|---|
| Maw shell, aged copper and layered ossuary chitin | 1562 | 3000 | 16 | 512² / 256² |
| AbyssKnight cuirass, scaled slate metal and rear core recess | 1496 | 2880 | 13 | 512² / 256² |
| KnightGuard, single carved aged bronze shield | 778 | 1536 | 5 | 512² / 256² |

Maw replaces only the former Spider shell (1452 vertices); the Knight cuirass replaces the former Veil shell (2133 vertices). The shield now uses one renderer instead of five SpiderShell renderers (5 × 1452 vertices), while its original pivot, guard seal and animation remain unchanged. The two enemies together therefore use substantially fewer submitted vertices. No additional colliders, lights, per-spawn allocations, mechanics, IDs, new enemies or save changes. Textures use the existing material pipeline, mipmaps, Android overrides and the original fallback models/materials. All new normals and geometry remain bounded; no external assets used.

Rebuild: `blender -b -t 4 --python Art/Blender/build_enemy_armor142.py -- --root .`
Verify: `python Art/Blender/verify_enemy_armor142.py` (Pillow needed only for offline QA).

The offline validator verifies all triangle indices, nondegenerate outward-facing winding, unit normals, exact mesh bounds and hashes, texture dimensions, normal importer flags/Android caps, and globally unique Unity GUIDs. `RetroAssets.VerifyBlenderArt` now additionally checks all three exact imported mesh vertex counts, distinct real models and imported material normals. Native Windows/Android compilation and gameplay smoke are still required before shipping.
