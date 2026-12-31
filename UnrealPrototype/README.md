# EMBER ABYSS – Unreal PC render lab (experimental)
Independent Unreal Engine 5.6 project, intentionally NOT merged into Unity main. No dependency or change to Remix, LOBO, or Android. This is a source prototype and asset importer, NOT a compiled release.

## What is here
- Windows DX12/SM6, Lumen software indirect lighting and reflections, Virtual Shadow Maps and TSR. Use hardware Lumen only as an explicit A/B experiment after baseline; DLSS/Reflex is not bundled.
- C++ first-person prototype: WASD, mouse, jump, LMB fantasy pulse, basic three enemy variants, waves, health and arena edge guard. This is not a port of progression/saves.
- Original Unity source assets decoded from UEM1/RCW1 into glTF 2.0: authored Riven column, Knight, Maw, Oracle, Orb, plus 36m radius floor and WetBasalt textures. Imported base color/normal maps, explicit material factors; exact Unity packed metal/AO/smoothness map conversion and authored height/POM are intentionally pending. Static arena meshes use Nanite on import; mobile unsupported in this experiment.
- The script does not copy entire Unity project or mutate original assets; generated glTF and Unreal assets are local ignored outputs.

## Build and open on Windows
1. Install Unreal Engine 5.6 and Visual Studio C++ game-development workload, Windows SDK; keep sufficient disk space for engine, compiler and derived data. No SDK distribution included.
2. In this branch's root: `node UnrealPrototype/Tools/export-assets.mjs .`
   Validate output: `node UnrealPrototype/Tools/validate-assets.mjs`.
3. Open `UnrealPrototype/EmberUE.uproject` and build its native module (Development Editor, Win64). If the default map is missing, open an empty level.
4. In Unreal Editor, run the Python file `UnrealPrototype/Content/Python/import_ember.py` via Tools > Execute Python Script. It imports the glTF meshes/materials, enables Nanite on the static arena, and creates the dedicated map. Do not run during Play In Editor.
5. Play the generated map (WASD, mouse, Space, LMB). Package Win64 Development only after verifying this path. Source-only project currently requires actual engine installation and compilation.

## Acceptance / comparison
- Git source and output mesh manifest, per-mesh vertex/index bounds and hashes; no fake visual results.
- Real scene review: confirm units, faces facing out, UV/normal handedness, material import, collision, visible first-person relic, enemies, and safe circular boundary.
- Measure 22 and 48 enemies under repeatable camera/geometry at 1280x720, 1920x1080 and 2560x1440. Record whole-game frametime and p95/p99, GPU utilization/VRAM, not just generated/presented frames.
- Compare Unity 1.56/1.57 same hardware and settings. UE Lumen/TSR default software profile first; hardware Lumen and NVIDIA DLSS Super Resolution optional after real benchmark.
- Verify source compile, native run, actual screenshots and offline Windows build before declaring ready. Do not open a merge PR to Unity main.
