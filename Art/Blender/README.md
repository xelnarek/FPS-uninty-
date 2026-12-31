# Ember Abyss original Blender model pass

Blender 4.3.2 authors six shared enemy carapaces and the original three
elite icons. The 1.30 armor sculpt adds distinct, layered three-dimensional
plates and etched UV surfaces to Veil, Oracle, Tide, Squid, Spider and
Centipede. Tide now has its own bell-shaped shell instead of reusing
Squid. All models and texture sheets are original, with editable packed
source scene and deterministic export script.

## Regenerate and verify

- Rebuild the six armor meshes and textures with Blender 4.3.2:
  blender -b -t 4 --python Art/Blender/build_enemy_armor130.py -- --root . --preview /tmp/ember-armor-proof.png
- Verify every UEM1 index, bounds, normals, winding and payload size:
  python Art/Blender/verify_enemy_exports.py
- Verify the newly sculpted parts, atlas sizes, UV coverage, Android texture
  caps and unique GUIDs:
  python Art/Blender/verify_enemy_detail130.py

The earlier author_enemy_shells.py and EnemyCarapaces.blend remain as
historical source for the three original elite icons and 1.23 shells.
Do not regenerate the old shells after the 1.30 armor exporter.

| Model | Vertices (including UV corners) | Triangles | Baked components |
|---|---:|---:|---:|
| Veil, obsidian funerary mask | 2133 | 4128 | 17 |
| Oracle, helical starseed | 1980 | 3840 | 13 |
| Tide, corroded bell | 1806 | 3488 | 15 |
| Squid, fluted mantle | 1662 | 3216 | 11 |
| Spider, overlapping copper chitin | 1452 | 2800 | 11 |
| Centipede, layered segment | 805 | 1536 | 9 |
| Elite armor, beveled shield | 368 | 188 | - |
| Elite frenzy, beveled twin fork | 454 | 232 | - |
| Elite blood, beveled drop | 368 | 188 | - |

UEM1 uses 16 bytes per vertex (little-endian signed 16-bit position in
1/10000 Unity units, signed 16-bit normal, unsigned 16-bit UV), 16-bit
triangle indices and bounded geometry. Connected sculpted armor parts
are baked together into **one shared mesh and one existing renderer** per
shell. There are no additional Colliders, Lights, animation joints,
mesh-per-spawn allocations or packages. No mechanics, hit tests, movement,
enemy identifiers, saves or pool limits changed. Centipede stays below its
old 863-vertex procedural budget, since repeated segment cost matters.

PC boss color atlases are 1024 x 1024 with 512 x 512 tangent-space normals.
Android importer overrides retain 512 x 512 albedo and 256 x 256 normals.
Common enemy sheets remain 512/256 on both, with mipmaps and compressed
Unity import. All bounds and front weak-point recesses are kept within
the authored envelopes. Existing procedural primitives/materials remain
fallbacks if an asset cannot load.

EnemyArmor130.blend is the actual sculpt source; enemy_armor130_preview.png
is a Blender studio preview of the shells and **preview-only** eye markers,
not a screenshot of complete enemies in the game. Existing gameplay
accessories, animated tendrils, iris gems and hitboxes remain applied
inside Unity. RetroAssets.VerifyBlenderArt checks all six exact vertex
counts, distinct Tide shell, actual material/normal resolution per
platform and unchanged elite glyph imports. Native Windows and Android
QA still required before shipping.

## Unreal Engine 5.9 expansion (Blender 4.3.2)

The separate UE branch also contains an original Blender-authored expansion. The
script creates 15 original models: two new enemies (Cinder Golem and Ash Wisp), four
revised relic/crossbow meshes, three dedicated projectile meshes, and six arena props
(cardinal cathedral gate, obelisk, brazier, reliquary, clustered rubble and a climbable
terrace model placed four times). Each family has 1024px albedo, tangent normal,
and linear packed ORM source maps. Meshes are joined per asset, UV-unwrapped and
exported as RCW1 geometry with a SHA-256 manifest.

Regenerate from the repository root:

```bash
blender -b -t 4 --python Art/Blender/build_unreal_expansion.py -- --root . --resolution 1024
node UnrealPrototype/Tools/export-assets.mjs .
node UnrealPrototype/Tools/validate-assets.mjs .
```

The Blender exporter emits raw RGBA8 PNGs without gamma/profile chunks. The
Unreal converter checks the data channels before turning packed R=metal,
G=AO, A=smoothness into glTF RGB ORM. The generated UnrealExpansion.blend
is the editable authoring source; UnrealExpansionPreview.png is a Blender
studio render, not an in-game screenshot.

The expansion grows the circular play surface from 36m to 52m radius (about
2.1x area), adds four raised gothic overlooks with six-step approaches and simple invisible collision boxes, moves the safe movement limit to 50.5m, and relocates its inlays,
foundation, outer arches, columns, spawn ring and practical lights to match.
The outer rubble ring stays inside the movement boundary; the large colonnade
remains outside it. Native Unreal editor/package and real-time performance
still require the documented UE 5.9 Windows QA.
