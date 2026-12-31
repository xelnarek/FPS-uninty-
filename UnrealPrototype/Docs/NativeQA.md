# Unreal 5.9 first build and native acceptance

This procedure is source readiness, not evidence that the game has already compiled or run. It does not install an SDK, change security settings, delete projects, or close existing Editor/game processes. Use PowerShell 7 from an existing checkout/staging copy under **D:\unreal eng\** (separate from UE_5.9). Engine must be UE 5.9.0; install Microsoft Windows SDK 10.0.26100.0 through normal vendor setup and accept licensing/UAC yourself. The SDK validation command checks the reported VALID marker, not only exit code. The local DDC override is process-scoped and points into this project on D; some Windows/UE logs and tooling still use C, so keep free disk space.

## Commands (explicit execution required)

Use one RunId, e.g. first-win64. Without -Execute every invocation only prints the plan.
If you have the full original Unity asset checkout, pass -UnityRoot with that root. If using the portable source+GeneratedImport ZIP, use -UseStagedAssets; the staged validator verifies every binary mesh and texture against the checked-in manifest, including ORM decoding, geometry and the two included authored enemy source snapshots. It does not claim another comparison to unavailable raw Unity masks.

    pwsh -File Tools\NativeQA.ps1
    pwsh -File Tools\NativeQA.ps1 -Stage Preflight -Execute
    pwsh -File Tools\NativeQA.ps1 -Stage Export -RunId first-win64 -Execute -UseStagedAssets
    pwsh -File Tools\NativeQA.ps1 -Stage Build -RunId first-win64 -Execute
    pwsh -File Tools\NativeQA.ps1 -Stage Import -RunId first-win64 -Execute
    pwsh -File Tools\NativeQA.ps1 -Stage Smoke -RunId first-win64 -Execute
    pwsh -File Tools\NativeQA.ps1 -Stage Benchmark -RunId first-win64 -Execute -ResX 1920 -ResY 1080 -ScreenPercentage 75

Import runs the documented full-editor Python invocation with UnrealEditor-Cmd.exe -ExecutePythonScript=...; it is not assumed to be a headless commandlet because the script uses a loaded level and Editor asset systems. If this import fails, open the compiled project normally, use File > Execute Python Script and select Content/Python/import_ember.py. Inspect the error log and rerun the scripted Import stage in a fresh RunId after confirming all 11 assets and map saved. The importer refuses stale generated assets; do not delete user content to bypass that gate. Use a fresh project copy if necessary.

The Development-only -EmberSmoke flow checks actual menu freeze, start, spawned actor, suspended enemy position and elapsed clock during pause, resume, real Hurt() results, reset and respawn, and verifies directional light priority, actual runtime rim clamp/outward brake and fall recovery, aimed LMB trace through enemy durability/kill credit/death removal. It exits itself and emits EMBER NATIVE SMOKE PASS or FAIL. Art markers must separately say READY for environment and all five enemy meshes. This is not a screenshot check nor substitute for actual playtesting.

Benchmark launches 22 then 48 original benchmark variants without enemy AI/effects, using fixed camera. It records wall-clock mean/p95/p99/FPS and checks the actual viewport, screen percentage, vsync and frame cap. The test deliberately fails if resolution/settings do not match the request. This is a fixed rendering comparison, not live gameplay performance or GPU measurement; capture GPU utilization/VRAM with normal profiling tools separately. For High vs Ultra comparison use separately documented runs rather than comparing different settings silently.

## Manual acceptance before packaging

Launch the imported map using Unreal Editor standalone game (not the synthetic smoke). Confirm:
- menuInput: main menu mouse/keyboard, start, pause/resume, retry, results, close; verify ultrawide mouse hit targets.
- combatReadability: all five enemy types after the documented time gates; distinguish telegraphs, avoid attacks, pulse hits/death FX, no invisible collisions.
- arenaBoundary: test all eight movement directions at the edge, jump and landing, no falling off.
- materials: inspect all imported meshes, floor/arches/bronze at a distance, valid ORM linear sRGB off/mask compression, albedo color sRGB on, normal map correct handedness, no missing textures.
- settings: quality, FOV, mouse sensitivity, frame cap and vsync changes actually work and persist.
- cleanExit: return to menu/exit without hangs, errors or crashes.

Save a manual JSON record after the above is genuinely verified. Use the sourceDigest, assetDigest and importDigest from Saved/EmberQA/first-win64/smoke.json, and only set passed flags after real observations. Example schema (all placeholders false by design):

    {
      "sourceDigest": "COPY_ACTUAL_SHA256",
      "assetDigest": "COPY_ACTUAL_SHA256",
      "importDigest": "COPY_ACTUAL_SHA256",
      "menuInput": false,
      "combatReadability": false,
      "arenaBoundary": false,
      "materials": false,
      "settings": false,
      "cleanExit": false
    }

Then explicitly run:

    pwsh -File Tools\NativeQA.ps1 -Stage Package -RunId first-win64 -ManualQaPath "D:\unreal eng\manual-qa.json" -Execute

A specifically labeled **Development preview** may use `-DevelopmentPreview` with `combatReadability` and `arenaBoundary` explicitly false only if the corresponding real native combat and boundary markers pass. The four fundamental visual/manual flags (menu input, materials, settings, clean exit) remain mandatory. It does not claim full manual coverage or production quality.

The script checks matching source digest, source-specific evidence, map and all required mesh assets before UAT BuildCookRun -build -cook -stage -pak -archive. The output must contain an executable and cooked data. UE packaging settings belong in DefaultGame.ini (UProjectPackagingSettings is config=Game); the /Game/Ember directory is always cooked because runtime LoadObject does not establish a cook reference. Then run:

    pwsh -File Tools\NativeQA.ps1 -Stage VerifyPackage -RunId first-win64 -Execute

VerifyPackage launches the real portable bootstrap EXE and requires both art READY markers, native gameplay/combat/boundary checks and clean exit with no fallback, producing separate verifypackage.json evidence. Repeat the manual checklist before claiming a tested full release.

Official UE 5.9 references: [Python editor scripting](https://dev.epicgames.com/documentation/en-us/unreal-engine/scripting-the-unreal-editor-using-python), [Build/cook/package](https://dev.epicgames.com/documentation/en-us/unreal-engine/build-operations-cooking-packaging-deploying-and-running-projects-in-unreal-engine), [Running UE](https://dev.epicgames.com/documentation/en-us/unreal-engine/running-unreal-engine), [Derived Data Cache](https://dev.epicgames.com/documentation/en-us/unreal-engine/using-derived-data-cache-in-unreal-engine), [Command line flags](https://dev.epicgames.com/documentation/en-us/unreal-engine/unreal-engine-command-line-arguments-reference).
