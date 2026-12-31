# EMBER ABYSS - Unreal PC render lab (experimental)
Independent Unreal Engine 5.6 project, intentionally NOT merged into Unity main. No dependency or change to Remix, LOBO, or Android. This is a source prototype and asset importer, NOT a compiled release.

## What is here
- Windows DX12/SM6, Lumen software indirect lighting and reflections, Virtual Shadow Maps and TSR. Use hardware Lumen only as an explicit A/B experiment after baseline; DLSS/Reflex is not bundled.
- C++ first-person prototype: WASD, mouse, jump, LMB fantasy pulse, basic three enemy variants, waves, health and arena edge guard. This is not a port of progression/saves.
- Original Unity source assets decoded from UEM1/RCW1 into glTF 2.0: authored Riven column, Knight, Maw, Oracle, Orb, plus 36m radius floor and WetBasalt textures. Imported base color/normal maps, explicit material factors; authored WetBasalt packed map converted losslessly to glTF RGB ORM (R=AO, G=255-smoothness, B=metal), shared by occlusion and metallic-roughness, without gamma or alpha premultiplication. Authored height/POM is still pending. Other meshes have no original packed maps matching their UVs and retain constant PBR factors. Static arena meshes use Nanite on import; mobile unsupported in this experiment.
- The script does not copy entire Unity project or mutate original assets; generated glTF and Unreal assets are local ignored outputs.

## Build and open on Windows
1. Install Unreal Engine 5.6 and Visual Studio C++ game-development workload, Windows SDK; keep sufficient disk space for engine, compiler and derived data. No SDK distribution included.
2. In this branch's root: `node UnrealPrototype/Tools/export-assets.mjs .`
   Validate output: `node UnrealPrototype/Tools/validate-assets.mjs .` and `node UnrealPrototype/Tools/test-orm.mjs`.
3. Open `UnrealPrototype/EmberUE.uproject` and build its native module (Development Editor, Win64). If the default map is missing, open an empty level.
4. In Unreal Editor, run the Python file `UnrealPrototype/Content/Python/import_ember.py` via Tools > Execute Python Script. It imports the glTF meshes/materials, enables Nanite on the static arena, and creates the dedicated map. Do not run during Play In Editor.
5. Play the generated map (WASD, mouse, Space, LMB). Package Win64 Development only after verifying this path. Source-only project currently requires actual engine installation and compilation.

## Acceptance / comparison
- Git source and output mesh manifest, per-mesh vertex/index bounds and hashes; no fake visual results.
- Real scene review: confirm units, faces facing out, UV/normal handedness, material import, collision, visible first-person relic, enemies, and safe circular boundary.
- Measure 22 and 48 enemies under repeatable camera/geometry at 1280x720, 1920x1080 and 2560x1440. Record whole-game frametime and p95/p99, GPU utilization/VRAM, not just generated/presented frames.
- Compare Unity 1.56/1.57 same hardware and settings. UE Lumen/TSR default software profile first; hardware Lumen and NVIDIA DLSS Super Resolution optional after real benchmark.
- Verify source compile, native run, actual screenshots and offline Windows build before declaring ready. Do not open a merge PR to Unity main.

## Gameplay/benchmark commands
Hold LMB for repeated fantasy pulses; R restarts after defeat. Survival horde cap increases 6/12/18/26/34/42/48 as time passes; tougher variants enter after 15 and 45 seconds. Jumping over opponents now respects vertical contact distance, and the circular guard removes outward velocity while preserving tangential movement.
In packaged Development build or editor standalone game, launch with `-EmberBenchmark=22` or `-EmberBenchmark=48` (optionally `-ResX=1920 -ResY=1080 -windowed -log`). This creates a fixed-camera grid with enemy AI and player input disabled, 5-second warmup then 20 seconds of wall-clock frame intervals. Look for EMBER BENCH RESULT (mean/p95/p99 ms and FPS). Missing enemies or inadequate samples produce EMBER BENCH INVALID. This isolates render workload; does not measure live AI, GPU VRAM, or shipping performance. Disable frame caps/vsync for like-for-like comparison and repeat three times.
The standalone rules can be checked in a Visual Studio Developer Command Prompt from this directory: cl /nologo /c /std:c++17 /W4 /WX /utf-8 /constexpr:steps10000000 Tests\PressureTests.cpp. This does not compile or validate Unreal-facing C++ or native graphics.

Importer uses Unreal 5.9 Interchange via synchronous AssetImportTask and validates source image hashes. Existing generated mesh assets lacking the matching material digest stop the import instead of overwriting content; use a clean generated-content copy. Check actual imported UE ORM texture sRGB disabled (Masks compression), base texture sRGB enabled, normal texture linear/normal-map compression, and tangent normal orientation in engine. The export validates original authored texels, not identical Unity runtime lighting/smoothness multipliers or UE material compilation.
