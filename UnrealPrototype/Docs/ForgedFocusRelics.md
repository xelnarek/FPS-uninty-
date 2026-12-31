# Forged focus reliks — source candidate
Two original static mesh replacements for PC Unreal, not Unity/mobile. Original mesh paths and one-material primitive identity remain `SM_Orb` and `SM_Star`. Existing Lance, DarkCrossbow, bolt meshes, actual hit/aim/cooldown and all gameplay C++ are untouched. The viewmodel continues to use the real bounding sphere / center and existing spring motion.

| Focus | Previous triangles | Authored triangles | Export vertices | Closed components |
|--|--:|--:|--:|--:|
| Orb | 1,296 | 15,680 | 9,385 | 33 |
| Star | 1,244 | 15,000 | 8,991 | 33 |

Orb: layered open armillary cage, bone talons, cast iron rings, bronze inlay and garnet cabochons; open center retains the existing runtime glow. Star: six curved ivory petals, forged backing, individual bronze relief and stone beads. Both use a shared original 1024² base/normal/packed atlas with independently authored metallic, ambient occlusion and roughness values. No baked bright emission; existing dynamic core is preserved. Original signed envelopes are held within 1e-6 and identity node/pivot unchanged.

Blender source `SourceAssets/FocusRelics/FocusRelics.blend`, author script `Tools/author-focus-relics.py`. RCW1 geometry files contain original authored vertices/normals/UVs/indices. Execute `blender -b -t 6 --python UnrealPrototype/Tools/author-focus-relics.py -- --root .` to regenerate the source art (Blender 4.3.2). The exporter and validator verify hashes, geometry, role/UV/index/normal, closed surfaces and exactly 33 welded components for each model. Base source remains unchanged.

`preview-focus-relics.py` imports the exact exported glTF files and renders previous vs new from an elevated FPP-like viewpoint: top old, bottom new; left Orb, right Star. This is a studio visual review and does not prove native runtime appearance or FPS. On Windows run isolated clean staging with UE 5.9 (existing generated mesh digest preflight intentionally rejects stale assets); require actual 23-mesh import, real cm bounds, FPP startup/menu visible, switching Orb/Lance/Star, recoil and magical bolt impact smoke. Verify hand/relic fit and no center reticle occlusion at 1080p and ultrawide before a new package. No change to benchmark behavior.
