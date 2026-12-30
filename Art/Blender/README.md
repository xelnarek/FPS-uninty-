# Ember Abyss original Blender model pass

Blender 4.3.2 authors three shared enemy carapaces and three elite icons.
The scene file is editable, with UVs and packed original texture sheets.
Regenerate the assets and studio proof with:

```sh
blender -b -t 4 --python Art/Blender/author_enemy_shells.py -- --root . --preview /tmp/ember-enemy-proof.png
python Art/Blender/verify_enemy_exports.py
```

All art is original. The UEM1 export has 16 bytes per vertex (little-endian
signed 16-bit position in 1/10000 Unity units, signed 16-bit normalized
normal, unsigned 16-bit UV), 16-bit triangle indices, validated lengths and
bounded geometry. Unity reads one shared asset per shell during startup.
No new Collider, Light, mesh per spawn, packages or runtime skinning.
Existing animation joints, hitboxes, weak points, movement, IDs and saves
stay unchanged. The resources are loaded from BlenderEnemies; original
procedural models and materials remain fallbacks.

| Asset | Vertices (including UV corners) | Triangles |
|---|---:|---:|
| Squid, carved jade-like mantle | 1570 | 3072 |
| Spider, copper-red segmented abdomen | 1325 | 2592 |
| Oracle, helical obsidian mantle | 1645 | 3224 |
| Elite armor, beveled shield | 368 | 188 |
| Elite frenzy, beveled twin fork | 454 | 232 |
| Elite blood, beveled drop | 368 | 188 |

Each body atlas is 512 x 512, with a matching 256 x 256 normal texture and
mipmaps. The three body shells retain existing approximate extents; front
recesses keep the separate head/eyes/crystal visible. Markers are
material-colored and geometry-distinct even in grayscale.

Studio proof illustrates the actual new shell/icon assets alone, not
complete Unity enemies. Native gameplay QA is still needed. The
`RetroAssets.VerifyBlenderArt()` inspection checks real imported meshes,
texture dimensions and distinct glyphs; call it during native smoke before
rendering a Squid, Spider, and Oracle fixture and comparing the existing
elite pool/reuse captures. Do not mark the native build as tested solely
from the Blender proof.
