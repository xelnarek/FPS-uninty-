# Original Ember Abyss material library — open arena prototype

**Art intent:** wet, near-black blue-grey basalt/obsidian with fine rain films and fractured mineral grain; aged bronze with tarnished copper-green corrosion and small raking highlights. Retain the game's restrained saturated combat accents for gameplay signals only. Non-emissive surfaces (no new glow).

Prototype: `ArenaBuild.Setup` references the three wet basalt maps from a generated `OpenBasaltAnchor.mat` in Resources. Runtime loads it only for the open-arena floor and rim, falling back to the existing material if unavailable. The bronze set remains staged. This branch is experimental and has not yet passed native visual or mobile performance verification. Built-in render pipeline only. No scene or importer metadata is hand-edited.

## Files and channel contract

`Assets/Art/MaterialLibrary` contains the following two same-UV material sets:

| Role | File suffix | Resolution | Data space | Usage |
|---|---|---|---|---|
| Albedo | `_Albedo.png` | 2048×2048 | sRGB | BaseColor/BaseMap; dark dielectric basalt or copper-corrosion color |
| Tangent normal | `_Normal.png` | 1024×1024 | linear / Normal Map | +Y tangent-space RGB; Blender/Unity normal slot, strength ~0.6–1.0 at adult-scale tiling |
| Packed surface | `_MetalAO_Smooth.png` | 1024×1024 | linear, alpha source preserved | R metallic, G occlusion, B reserved (=1), A smoothness (=1−roughness) |

Same packed texture can feed existing Built-in Standard or URP Lit metallic map (R and A) and occlusion map (G), without a separately stored AO map. Use `_MetallicGlossMap`, `_OcclusionMap`, `_BumpMap`; albedo via `_MainTex` or `_BaseMap` depending on verified pipeline. No alpha transparency or emission. Blender material uses roughness = 1−A, metallic = R; G is available for Unity indirect occlusion rather than fake painted shadow. Start at ~1 meter per repeat on surfaces and evaluate at game camera distance. Do not apply high-frequency stone to characters, floor markers or HUD.

### Detail and mobile budget

The 2048 albedo samples are genuinely evaluated from five periodic octaves plus procedural crack/corrosion fields, not resized legacy art. Normal + mask are separately evaluated at 1024 using the same analytic field and UVs, not upscaled. Default source combined ~7.1 MiB PNG on disk; all six unreferenced files add zero intentional assets to the current player content. Default importer max 2048 (desktop) and Android/WebGL 1024, trilinear repeat, mipmaps, aniso 4, compressed automatic format, no CPU-readable duplicate, no alpha-dilation; only the packed surface keeps source alpha. Automatic GPU format follows the actual target settings rather than assuming ASTC support. At ASTC 6×6 all six 1024² maps would occupy approximately 3.6 MiB including mipmaps, depending on format/fallback; at uncompressed RGBA32 approximately 32 MiB (not measured). Packed maps use channel alpha, not texture transparency; avoid split alpha. On desktop a deliberate `--full-2k` source generation can raise normal + masks to 2K; do not activate it on mobile before actual profiling.

## Reproducibility and evidence

Blender 4.3.2 original `Art/Blender/build_pbr_material_library.py`: `blender -b --python Art/Blender/build_pbr_material_library.py`; optional `-- --full-2k` generates native 2K normal/packed maps from the same analytic surface. `Art/Blender/pbr_surface_library.blend` is a real four-object studio comparison with actual mapped PBR Principled BSDF material graphs and relative paths to the six textures (no redundant packed copies). `pbr_surface_comparison.jpg` is a real Blender Cycles render: left uniform calibration material, right newly authored maps; top bronze, bottom basalt. It is not a screenshot of the current game nor a before/after game-build comparison.

Seeded toroidal value noise wraps at every octave; periodic 5×5 nearest-cell search wraps rock fracture features; normal derivatives wrap via cyclic central differences. Texture samples use periodic coordinates and compare the cyclic edge-neighbor delta to ordinary internal gradients, rather than forcing identical duplicated edge pixels. Validation JSON records per-map edge and internal line-gradient metrics, normal length/range, roughness, metallic and occlusion; PNG inspector independently verifies bytes, dimensions and alpha. Both 1024 mappings have real variation. Source only; Unity native import and actual target GPU compression, 3D game appearance, mobile frame time and APK inclusion will require a running Editor and matching native QA, then integration separately.

Importer references: [Unity texture import settings](https://docs.unity3d.com/6000.0/Documentation/Manual/class-TextureImporter.html), [per-platform override settings](https://docs.unity3d.com/6000.0/Documentation/Manual/class-TextureImporter-type-specific.html), [TextureImporterPlatformSettings](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/TextureImporterPlatformSettings.html). Current studio render verification only; live editor unavailable.
