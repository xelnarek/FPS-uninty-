# Original Gothic Cinder Golem and Ash Wisp redesign

Only the two existing IDs `SM_CinderGolem` and `SM_AshWisp` change. The
older fc0 inputs remain byte-identical in SourceAssets/Expansion and retain
their earlier provenance. The later Codex 3a1cb190 geometry was separately
decoded and rendered: it adds armour plates/rivets and cloth vanes but
retains a toy-like silhouette, and Wisp's outward talons increase its bound
by ~4.4%. That raw asset set is not imported. The new meshes and textures
are original Blender-authored project artwork, not copied from it.

- Golem: chipped basalt shells, articulated mineral claws and rock feet,
  more curved and asymmetric horns, a ribbed furnace cage and weathered
  bronze/amber details. 6,366 vertices, 9,316 triangles.
- Wisp: floating skeletal hood and dark eye sockets, curved exposed ribs,
  articulated bony claws, and flowing ragged ash shroud instead of a cone.
  9,056 vertices, 14,034 triangles. The denser shroud/face can be evaluated
  for a lower LOD after actual UE performance measurements.
- Both preserve exact old six float32 RCW1 axis bounds, +X gameplay facing,
  unchanged identity glTF node/pivot, stable asset names, unit convention,
  and one opaque PBR material with base/normal/ORM roles. No new emission,
  shader, skeletal animation, collision, hitbox, AI, light or gameplay code.
- Shared handcrafted 2048² albedo and 1024² tangent normal + packed maps
  (R metallic, G AO, B unused, A smoothness). Five padded atlas lanes:
  dark basalt, weathered bronze, bone, burnt cloth, amber. Amber cues are
  base color, not an emissive light or bloom request. We preserve the
  existing .65 normal strength and conventional packed ORM conversion.
- 0 collapsed geometry, nondegenerate UVs, all vertices referenced,
  consistently oriented watertight component edges. Full pack 23 mesh IDs
  and 67 texture bindings; only these two manifest rows changed versus
  exact a015333 source; other 21 rows byte-identical.

## Authoring and verification

`blender -b -t 6 --python UnrealPrototype/Tools/author-expansion-thralls.py -- --root . --preview <path.png>`

The editable packed `SourceAssets/ExpansionDetail/GothicThralls.blend`,
generator, report and source maps are retained. The source authoring helper
was adapted from this project's existing original ring/tube author. An
independent re-run produced byte-identical five engine source files and
report. The .blend contains both models separated for editing; exported
mesh files were generated from each model at its own unchanged local pivot.

Portable full exporter + validation and staged verification, ORM channel
suite, pack tamper tests and independent raw source topology test must
pass. Actual Blender imported 23/23 glTF meshes. Native UE importer,
packaged build, facing/hitbox and renderer performance are still to be
verified. In particular inspect telegraphs, eyes and silhouette readability
at combat distances, visual extent versus collision, and stress/benchmark
hordes including the denser Wisp. Do not equate Blender studio render with
Unreal frame or promise unmeasured performance.
