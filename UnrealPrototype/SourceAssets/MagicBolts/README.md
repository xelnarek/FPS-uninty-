# Optional magical projectile visual shapes – source-only

Selectively admitted from the user's Codex-authored Expansion assets at exact
commit [7cf19c76](https://github.com/xelnarek/FPS-uninty-/commit/7cf19c76d011e1fcb28f4bc75557fac40769cdf5).
The original source author is the referenced repo's generator
`Art/Blender/build_unreal_expansion.py`. No protected third-party game assets.
Original source bytes are retained under Originals; `provenance.json` pins
original paths, Git blob IDs, SHA-256, source commit, exact derived hashes.
No enemy, terrain, relic mesh, audio, workflow, runtime or gameplay source has
been imported/replaced. Original relic-family texture atlas is reused **only**
for these optional visual shapes, not applied to any existing relic.

Three repaired RCW1 shapes keep the original pivot, complete physical envelope,
surviving float vertex attributes and winding. Filtered exactly 260 collapsed
faces (including repeated geometric vertex or degenerate area); all retained
triangles have noncollapsed UVs, normalized normals, outward winding and
individually closed welded connected components.

| shape | source tris | repaired tris | verts | closed parts |
|---|---:|---:|---:|---:|
| OrbBolt | 3572 | 3476 | 2773 | 9 |
| LanceBolt | 1364 | 1328 | 1096 | 6 |
| StarBolt | 3004 | 2876 | 2361 | 12 |

Original 1024² relic-family atlas converted to 512² (linear-light base
downsampling, normal vectors averaged/renormalized, no green flip, linear
packed metal/AO/smooth channels averaged without alpha premultiplication).
Stable converter creates standard glTF ORM. The optional shape source is
PBR but not emissive. Model names / IDs are registered only for actual import,
not assigned to live actors. Existing MagicV2 core, trail, sparks, impact
timing, scale, pool, damage, collision and input remain unchanged.

Reproduce:
```
python -B UnrealPrototype/Tools/prepare-magic-bolts.py
node UnrealPrototype/Tools/export-assets.mjs .
node UnrealPrototype/Tools/validate-assets.mjs .
node UnrealPrototype/Tools/validate-assets.mjs --staged
node UnrealPrototype/Tools/test-orm.mjs
python -B UnrealPrototype/Tests/test_ue5_pipeline.py
blender -b --factory-startup --python-exit-code 1 --python UnrealPrototype/Tools/check-blender.py
blender -b -t 6 --python-exit-code 1 --python UnrealPrototype/Tools/preview-magic-bolts.py -- UnrealPrototype/GeneratedImport magic-bolts-studio.png
```

Later native A/B visual integration only: cache all three UStaticMesh assets
once, validate signed forward axis (especially Lance's original long axis),
normalize body dimensions to each existing MagicV2 style's centimetre
envelope rather than adopting the old Codex uniform launch scale, preserve
the emissive readability via current existing trail/core logic, and compare
actual native hit/flash behavior and performance. Do not copy the Codex old
MagicV2-incompatible TrailClock/Burst/impact code or unrelated crossbow scale.
The separate native importer may import these assets, but no claim of active
runtime use or native validation is made here.
