# Photographic CC0 stone materials (Unreal PC)

Active source scans, downloaded from the original Poly Haven asset pages:

- [Monastery Stone Floor](https://polyhaven.com/a/monastery_stone_floor), Amal Kumar. 2K; matte floor, original photograph albedo and tangent-space normal microrelief, AO and roughness.
- [Castle Wall Variation](https://polyhaven.com/a/castle_wall_varriation), Rob Tuytel. 2K; weathered irregular quarried masonry, used by foundation and arches.

Both licensed [CC0 1.0 via Poly Haven](https://polyhaven.com/license). All original
CDN URLs, dimensions, bit depths and SHA-256 digests are recorded in
`provenance.json`. The unmodified original archive additionally contains
Metal Plate 02 by Rob Tuytel (held for future chains and metal props, not bound
in this batch). Original archive SHA-256:
`4acea35a08eb205d608fe23e4e0628798f1f56d64d247752d8148e65e2a8a52b`.

Base color JPG is byte-identical to source. Normal maps are downsampled **in
channel bit depth only** (16→8 bits), retaining all 2048×2048 pixels and the
OpenGL tangent-space orientation required by glTF. The original 16-bit
AO/Roughness/Metal RGB is repacked into 8-bit Unity-style RGBA so the existing
deterministic exporter can emit glTF ORM. No gamma conversion or alpha
premultiplication is applied. The existing floor matte remap, color factor,
AO and normal-strength policy stay intact; the existing bronze safety rim is
unchanged. No geometry, UV, shaders, collision or gameplay changes.

Reproduction from extracted official source archive:
```
python UnrealPrototype/Tools/prepare-cc0-materials.py path/to/extracted/originals UnrealPrototype/SourceAssets/CC0Materials
node UnrealPrototype/Tools/export-assets.mjs .
node UnrealPrototype/Tools/validate-assets.mjs .
node UnrealPrototype/Tools/test-orm.mjs
node UnrealPrototype/Tools/validate-assets.mjs --staged
```
Pillow and NumPy are required only for the one-time repeatable preparation,
not Unreal import or packaged game. Re-run the existing Unreal Interchange
import and cook on a **clean** GeneratedImport / Content/Ember staging copy;
the existing importer verifies real material texture roles and color space.
The glTF manifest has changed for three geometry-identical assets. Do not copy
stale generated content from an older build. Native gameplay, frame timing and
texture streaming remain to be tested on RTX 2060 before release.
