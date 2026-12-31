# Oko Otchłani (source candidate)

The existing black sun / M_Eclipse is unchanged. The separate eye actor is beyond a different arch sightline, at (3650, -6300, 3000) cm, aimed towards the playable disk, with a 15m-scale eyeball. It has no attack, collision, nav influence, gameplay/score, light, shadow or artificial emission. Fixed benchmark scenes exclude it; actual play and the menu/intro view retain it. Three original glTF assets use a physically shaded, veined bone sclera, dark ochre/rust fibrous iris, and a concave dark pupil. Mesh count 3; 2,791 vertices, 5,400 triangles, six RGB texture bindings. No optical/gravitational lensing or refraction is claimed.

The bounded gaze is a separate pivot following the actual current pawn in 3D only while gameplay runs. Yaw ±23°, pitch ±18°, smooth exponential response (frame-rate-independent below the hitch cap), and pupil ratio 0.92–1.62 use the existing Dread (0–100) as a **visual proxy**, not the future sanity/event system. Menus/pause do not advance it. The imported iris/pupil orientation is checked from actual bounds before enabling it. This is purely visual.

The deterministic original authoring script uses NumPy/Pillow only offline:
```
python UnrealPrototype/Tools/author-observer-eye.py
python -B UnrealPrototype/Tests/test_observer_assets.py
```
Committed glTF, BIN and PNG sources are independent of the existing 16-mesh export manifest. Import is delegated by import_ember.py to import_observer_eye.py. It verifies all source SHA256, opaque non-emissive glTF PBR, one mesh per import, expected path, actual opaque lit material and sRGB base/linear normal textures. Existing assets must match the source identity; no existing asset is replaced or deleted on stale/partial input.

Required native evidence: next clean Editor import and package must emit EMBER OBSERVER IMPORT READY; three actual material-role checks; actual game smoke/package EMBER OBSERVER READY and GAZE ACTIVE. New marker checks in NativeQA fail closed if assets or material import missing. Inspect screenshots from pawn level through the arches under clear/ash/fog, inspect non-emissive lit shading and decal read, actual gaze follow as player moves on both sides, Dread dilation, and absence during fixed benchmark. Check no collision or combat targeting, no shadow or light inflation. The native markers have **not** been run in this source-only batch; a Blender studio preview is not an Unreal capture.
