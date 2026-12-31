# Original Gothic cathedral hanging decorations

Original Blender 4.3.2 authored geometry, no borrowed game assets, no downloads
or additional technology. `GothicDecor.blend` contains both original models at
their local top-origin mounts. Reproducible source: `Tools/author-gothic-decor.py`.
One shared original PBR atlas (1024² base color, 512² GL tangent-space normal
and linear packed ORM, no emissive). Importer creates ordinary static meshes,
not Nanite or skeletal meshes. Blender cloth is a **static folded closed
fabric surface**, not simulated. Chain consists of actual alternating links;
the censer bowl and lid are separated by a real eight-rib open cage.

| Registered ID | Triangles | Export vertices | Closed parts | Physical dimensions |
|---|---:|---:|---:|---|
| SM_HangingCenser | 11,288 | 6,923 | 42 | .844 × .844 × 6.315 m |
| SM_CrimsonBanner | 6,112 | 3,605 | 9 | 2.8 × .347 × 5.144 m |

RCW1 float metre geometry preserves top pivot and supports the full >3.27m
vertical chain/fabric. Original UVs, winding, per-component closure, shader
binding, source hashes and exact mesh bounds checked by the existing exporter.
Four censer and five banner instances are asymmetrically attached to the actual
12-chord arena arch construction; no loose/floating scenery. Main source
layout `EmberDecorLayout.h` embeds the top pivot 22cm into arch stone, keeping
geometry entirely outside the 36m playable disc and >5.5m above ground.
`EmberWorld.cpp` uses two static, non-colliding/non-navigation instance groups.
There are no new point lights, cloth physics or actor updates. Nine decorative
shadow casters total 75,712 triangles before culling; UE performance remains
to be measured on the real RTX 2060. The dark bronze safety ring and existing
architectural geometry remain untouched.

Reproduction from this source branch:
```
blender -b -t 6 --python-exit-code 1 --python UnrealPrototype/Tools/author-gothic-decor.py -- --root . --preview decor-studio.png
node UnrealPrototype/Tools/export-assets.mjs .
node UnrealPrototype/Tools/validate-assets.mjs .
node UnrealPrototype/Tools/validate-assets.mjs --staged
node UnrealPrototype/Tools/test-orm.mjs
python -B UnrealPrototype/Tests/test_ue5_pipeline.py
blender -b --factory-startup --python-exit-code 1 --python UnrealPrototype/Tools/check-blender.py
blender -b -t 6 --python-exit-code 1 --python UnrealPrototype/Tools/preview-gothic-decor-stage.py -- UnrealPrototype/GeneratedImport decor-stage.png
```
Studio/stage renders are real Blender renders (stage uses exact glTF and C++
mounts with preview-only local lighting/fog); neither is a native Unreal frame.
Native smoke, benchmark, package and verify-package must contain
`EMBER GOTHIC DECOR READY censers=4 banners=5`. Confirm actual facing and
visibility from normal gameplay, no collision, no shadow/render regression.
Use a fresh generated-content staging copy; do not overwrite existing build.
