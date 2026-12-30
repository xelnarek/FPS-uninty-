# Riven Cathedral — Blender world art

Twelve authored gothic basalt/brass columns replace the previous blocky procedural pillars outside the playable arena. Bevelled chamfered plinths, tapered stone shaft, eight carved flutes, bronze leaf capitals, dark finials with four buttresses, and inward eye reliefs form a single atlas and crisp silhouette. Existing arches, windows, lanterns and gameplay boundaries are untouched.

## Source and budgets

- Blender 4.3.2 original authored mesh/materials, packed `.blend` studio scene and deterministic generator in `Art/Blender/`.
- Studio render shows the actual authored asset, not a Unity gameplay screenshot.
- Regenerate from repository root: `blender -b --python Art/Blender/build_cathedral_columns.py`. Runtime textures and binary are generated directly from that scene. PNG studio render is not included in Unity assets.
- RCW1 contains 2,824 vertices, 2,576 triangles, explicit normals, UVs and 16-bit indices. One batch of 12 uses 33,888 vertices / 30,912 triangles / one material. Atlas 512² albedo and 256² tangent normal. No new lights or colliders, no per-frame processing. 100% outward consistent triangles, none degenerate.
- Lower bounds remain well outside the playable radius (24). Existing procedural architecture remains the fallback if resources are missing, malformed or otherwise invalid.

## Unity validation

`ArenaBlenderColumns.Verify(Transform parent)` checks the actual live scene mesh, 12-instance batching, imported textures, normal-map keyword, geometry exclusion from the arena and absence of physics/light side effects. Run after building the arena in native smoke. A real Windows/Android runtime and actual mobile frame-time measurements remain required.
