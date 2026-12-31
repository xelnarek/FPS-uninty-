# EMBER ABYSS - Unreal PC arena survival (source candidate)
Independent Unreal Engine 5.9 project, intentionally NOT merged into Unity main. No dependency or change to Remix, LOBO, or Android. This is the first playable-port source candidate with a real game flow, NOT a compiled or natively verified release.

See [gameplay and class rules](Docs/GameplayFlow.md) and [native acceptance](Docs/NativeQA.md). Use a fresh project copy and matching staged assets for this revision. Do not mix with an in-progress import.

## Quick launch with staged assets

After the existing Unreal session finishes, extract the source archive with GeneratedImport to a new folder under `D:\unreal eng`. Run `Graj.cmd` there with PowerShell 7, Node.js and the UE 5.9 Windows build toolchain available. This sequentially checks staging, builds the editor module, imports, runs the native smoke and opens the game with sound. Later launches reuse matching evidence. For a Git checkout without staging, use the export below first. The launcher never installs tools or terminates workers.

## What is here
- Windows DX12/SM6, Lumen software indirect lighting and reflections, Virtual Shadow Maps and TSR. Use hardware Lumen only as an explicit A/B experiment after baseline; DLSS/Reflex is not bundled.
- C++ first-person arena survival: menu, settings, start, pause/resume, retry and results; WASD, mouse, jump, LMB fantasy pulse, seven enemy types (Knight, Maw, Oracle, BellPriest, Shatterling, CinderGolem, AshWisp) with distinct warning, strike and recovery timings, hit/death effects, escalating waves, health and arena edge guard. Persistent Unity progression/saves are not ported.
- Original Unity source assets decoded from UEM1/RCW1 into glTF 2.0: authored Riven column, Knight, Maw, Oracle, Orb, Lance and Star, plus 52m radius floor, wider foundation, new 50.5m boundary inlay, cardinal gate routes, four climbable six-step gothic overlooks and an outer gothic colonnade, BellPriest and Shatterling. Imported base color/normal maps, explicit material factors; authored WetBasalt, OssifiedStone, PatinatedBronze and two matching enemy packed maps converted losslessly to glTF RGB ORM (R=AO, G=255-smoothness, B=metal), shared by occlusion and metallic-roughness, without gamma or alpha premultiplication. Authored height/POM is still pending. Other legacy meshes retain constant PBR factors. Static architecture and map meshes use Nanite on import; mobile unsupported in this experiment. Blender 4.3.2 adds two enemy meshes, four upgraded relic/crossbow meshes, three projectile meshes and six arena prop types with 3 PBR texture sets (albedo, tangent normal and packed ORM). The playable disc grows from 36m to 52m radius (about 2.1x floor area).
- The script does not copy entire Unity project or mutate original assets; generated glTF and Unreal assets are local ignored outputs.

## Build and open on Windows
1. Install Unreal Engine 5.9 and Visual Studio 2026 C++ game-development tools with Windows SDK 10.0.26100.0; keep sufficient disk space for engine, compiler and derived data. No SDK distribution included.
2. In this branch's root: `blender -b -t 4 --python Art/Blender/build_unreal_expansion.py -- --root .
   node UnrealPrototype/Tools/export-assets.mjs .`
   Validate output: `node UnrealPrototype/Tools/validate-assets.mjs .` and `node UnrealPrototype/Tools/test-orm.mjs`.
3. Open `UnrealPrototype/EmberUE.uproject` and build its native module (Development Editor, Win64). If the default map is missing, open an empty level.
4. In Unreal Editor, run the Python file `UnrealPrototype/Content/Python/import_ember.py` via Tools > Execute Python Script. It imports the glTF meshes/materials, enables Nanite on the static arena, and creates the dedicated map. Do not run during Play In Editor.
5. Play the generated map (skip the intro or watch it, pick a class, WASD, mouse, Space, F or left Ctrl to dodge, LMB, Escape for pause). Package Win64 Development only after verifying this path. Native compilation, import and play testing remain required before release.

## Acceptance / comparison
- Git source and output mesh manifest, per-mesh vertex/index bounds and hashes; no fake visual results.
- Real scene review: confirm units, faces facing out, UV/normal handedness, material import, collision, visible first-person relic, enemies, and safe circular boundary.
- Measure 22 and 48 enemies under repeatable camera/geometry at 1280x720, 1920x1080 and 2560x1440. Record whole-game frametime and p95/p99, GPU utilization/VRAM, not just generated/presented frames.
- Compare Unity 1.56/1.57 same hardware and settings. UE Lumen/TSR default software profile first; hardware Lumen and NVIDIA DLSS Super Resolution optional after real benchmark.
- Verify source compile, native run, actual screenshots and offline Windows build before declaring ready. Do not open a merge PR to Unity main.

## Gameplay/benchmark commands
Hold LMB for repeated fantasy pulses; R restarts from pause or after defeat. Survival horde cap increases 6/12/18/26/34/42/48 as time passes; tougher variants enter after 15 and 45 seconds, BellPriest from 90s and Shatterling from 150s. Jumping over opponents now respects vertical contact distance, and the circular guard removes outward velocity while preserving tangential movement.
In packaged Development build or editor standalone game, launch with `-EmberBenchmark=22` or `-EmberBenchmark=48` (optionally `-ResX=1920 -ResY=1080 -windowed -log`). This creates a fixed-camera grid with enemy AI and player input disabled, 5-second warmup then 20 seconds of wall-clock frame intervals. Look for EMBER BENCH RESULT (mean/p95/p99 ms and FPS). Missing enemies or inadequate samples produce EMBER BENCH INVALID. This isolates render workload for the original three benchmark variants, without enemy AI or effects; does not measure live AI, GPU VRAM, or shipping performance. Disable frame caps/vsync for like-for-like comparison and repeat three times.
The standalone rules can be checked in a Visual Studio Developer Command Prompt from this directory: cl /nologo /c /std:c++17 /W4 /WX /utf-8 /constexpr:steps10000000 Tests\PressureTests.cpp. This does not compile or validate Unreal-facing C++ or native graphics.

Importer uses Unreal 5.9 Interchange via synchronous AssetImportTask and validates source image hashes. Existing generated mesh assets lacking the matching material digest stop the import instead of overwriting content; use a clean generated-content copy. Check actual imported UE ORM texture sRGB disabled (Masks compression), base texture sRGB enabled, normal texture linear/normal-map compression, and tangent normal orientation in engine. The export validates original authored texels, not identical Unity runtime lighting/smoothness multipliers or UE material compilation.

Source checks: see Docs/GameplayFlow.md, Docs/abyss-architecture.md and Tests/EmberEnemyRulesTests.cpp. The latter is a standalone C++ test for the seven stable IDs, attack windows, impact boundaries, one-hit-per-strike, pause-safe countdown design and deterministic spawn gates. Full Unreal C++/UHT, imported asset and runtime verification remain pending.

For a repeatable first native build, use Tools/NativeQA.ps1 (dry-run unless -Execute) and Docs/NativeQA.md. The optional portable staging verifier validates supplied GeneratedImport against the checked-in asset manifest. Native QA markers and packaging gates are source-only until actual compile/import/run succeeds.


The editor import creates the emissive projectile and eclipse materials and synthesizes 21 mono sound effects with the bundled Python standard library. The High scalability overrides target software Lumen, VSM, volumetric fog and TSR. Benchmark timings and memory figures must be collected on the actual hardware.

Additional checks from UnrealPrototype include `blender -b --factory-startup --python-exit-code 1 --python Tools/check-blender.py` after export, `python -B Tests/test_sfx.py`, `node --test Tests/check-logs.test.mjs`, and the standalone C++20 Tests/RunTests.cpp executable.
