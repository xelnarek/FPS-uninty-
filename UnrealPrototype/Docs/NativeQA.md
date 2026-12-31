# Unreal 5.9 first build and native acceptance

This procedure is source readiness, not evidence that the game has already compiled or run. It does not install an SDK, change security settings, delete projects, or close existing Editor/game processes. Use PowerShell 7 from an existing checkout/staging copy under **D:\unreal eng\** (separate from UE_5.9). Engine must be UE 5.9.0; install Microsoft Windows SDK 10.0.26100.0 through normal vendor setup and accept licensing/UAC yourself. The SDK validation command checks the reported VALID marker, not only exit code. The local DDC override is process-scoped and points into this project on D; some Windows/UE logs and tooling still use C, so keep free disk space.

## While an import is active

Leave the editor and workers running. From this revision, `node Tools/check-logs.mjs` scans project logs, QA run logs and the current user's UBT log read-only. Pass explicit log paths when the running copy is elsewhere or to isolate one attempt. A progress marker is not a pass. Exit 1 indicates error signals, 2 indicates unavailable inputs. The first ten findings per log include line numbers. Check timestamps because older runs may also be present.

Use a separate clean checkout for this revision **after** the active process finishes. Regenerate the export or use matching staging (35 bindings including Focus albedo, normal and AO). Earlier staging and generated assets lack the new material identity, FX and sounds. Keep the existing project's edits and evidence intact.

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

Import runs the documented full-editor Python invocation with UnrealEditor-Cmd.exe -ExecutePythonScript=...; it is not assumed to be a headless commandlet because the script uses a loaded level and Editor asset systems. If this import fails, open the compiled project normally, use File > Execute Python Script and select Content/Python/import_ember.py. Inspect the error log and rerun the scripted Import stage in a fresh RunId after confirming all 18 assets and map saved. The importer refuses stale generated assets; do not delete user content to bypass that gate. Use a fresh project copy if necessary.

The Development-only -EmberSmoke flow checks intro skip, class selection, a spawned knight, suspended enemy and projectile during pause, resume, a swept projectile kill, three additional test rewards to reach the draft, a pact and skill point, real Hurt() results, reset, respawn, directional light priorities, rim clamp and outward braking, fall recovery, aimed LMB fire and death removal. It exits itself and emits EMBER NATIVE SMOKE PASS or FAIL. The new Development marker must prove real configured IDs 5/6, mesh and hit zones, tell and death. Art markers must separately say READY for environment and all seven enemy meshes. This is not a screenshot check nor substitute for actual playtesting.

Benchmark launches 22 then 48 original benchmark variants without enemy AI/effects, using fixed camera. It records wall-clock mean/p95/p99/FPS and samples process resident memory every half second after warmup. It checks renderer CVars, the actual viewport, screen percentage, vsync and frame cap. The test deliberately fails if resolution/settings do not match the request. This is a fixed rendering comparison, not live gameplay performance or GPU measurement; capture GPU utilization/VRAM with normal profiling tools separately. For High vs Ultra comparison use separately documented runs rather than comparing different settings silently.

Launch a normal Development game with `-EmberProfile` for separate ten-second combat windows. Each `EMBER COMBAT PROFILE` line reports wave, current enemies, sample count, FPS, p95/p99 and process resident MiB. Menu, draft and pause time are excluded. Check 1080p at 75% and 100% TSR, then the native display mode. Cross-check dedicated VRAM in an external GPU profiler.

## Manual acceptance before packaging

Launch the imported map using Unreal Editor standalone game (not the synthetic smoke). Confirm:
- menuInput: main menu mouse/keyboard, start, pause/resume, retry, results, close; verify ultrawide mouse hit targets.
- combatReadability: all seven enemy types after the documented time gates; distinguish telegraphs, avoid attacks, all three weapon impacts and death FX, verify weak-point damage, single credit for piercing and blast hits, last attacker and directional damage, no invisible collisions.
- arenaBoundary: test all eight movement directions at the edge, jump and landing, no falling off.
- materials: inspect all imported meshes, floor/arches/bronze at a distance, valid ORM linear sRGB off/mask compression, albedo color sRGB on, normal map correct handedness, no missing textures.
- settings: quality, FOV, mouse sensitivity, frame cap and vsync changes actually work and persist.
- intro: watch the full camera descent and repeat with skip by mouse, Enter and Escape.
- audio: check all five directional warnings, impact, death, dash, ambient wind, danger pulse, mute and saved volume using audio-enabled play.
- progression: play all classes, earn echoes, select gifts with mouse and keyboard, spend Tab skill points, check perfect evade, panic threshold and reset.
- performance: review benchmark JSON and profile live horde frame times, RAM and dedicated GPU memory on the target GPU. Check repeated retries for growth.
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
      "intro": false,
      "audio": false,
      "progression": false,
      "performance": false,
      "cleanExit": false
    }

Then explicitly run:

    pwsh -File Tools\NativeQA.ps1 -Stage Package -RunId first-win64 -ManualQaPath "D:\unreal eng\manual-qa.json" -Execute

A specifically labeled **Development preview** may use `-DevelopmentPreview` with `combatReadability` and `arenaBoundary` explicitly false only if the corresponding real native combat and boundary markers pass. All other manual flags remain mandatory. Preview packages can be explicitly archived with -DevelopmentPreview only after actual VerifyPackage passes. It does not claim full manual coverage or production quality.

The script checks matching source digest, source-specific evidence, map and all required mesh assets before UAT BuildCookRun -build -cook -stage -pak -archive. The output must contain an executable and cooked data. Packaging settings must remain in Config/DefaultGame.ini (config=Game), including both /Game/Ember and /Engine/BasicShapes always-cook roots. Run VerifyPackage next: actual standalone bootstrap must emit all arena, enemy, relic, magic, audio and native smoke markers and exit cleanly. The archive content digest excludes only post-launch Windows/EmberUE/Saved and Windows/Engine/Saved session data. Full release still requires actual manual QA.

Official UE 5.9 references: [Python editor scripting](https://dev.epicgames.com/documentation/en-us/unreal-engine/scripting-the-unreal-editor-using-python), [Build/cook/package](https://dev.epicgames.com/documentation/en-us/unreal-engine/build-operations-cooking-packaging-deploying-and-running-projects-in-unreal-engine), [Running UE](https://dev.epicgames.com/documentation/en-us/unreal-engine/running-unreal-engine), [Derived Data Cache](https://dev.epicgames.com/documentation/en-us/unreal-engine/using-derived-data-cache-in-unreal-engine), [Command line flags](https://dev.epicgames.com/documentation/en-us/unreal-engine/unreal-engine-command-line-arguments-reference).

## Win64 ZIP after packaged testing

First run `pwsh -File Tools\NativeQA.ps1 -Stage VerifyPackage -RunId first-win64 -Execute`. Keep the archive pristine. For a full release, launch the Development executable from a copy of the complete packaged directory and repeat every checklist item with sound. Record a separate JSON with the same manual flags, `packageDigest` from `package.json` in the run folder and `packagedRuntimeVerified` set to true only on success. Run the following in the same project and run ID.

    pwsh -File Tools\NativeQA.ps1 -Stage Zip -RunId first-win64 -ManualQaPath "D:\unreal eng\packaged-qa.json" -Execute

ZIP creation checks source, export, import and package digests, refuses overwrite and reads every compressed file back to compare SHA-256. The archive and zip.json are under Saved/EmberQA/<RunId>. ZIP omits optional .pdb copies and post-launch user Saved config; it includes SHA256SUMS.txt. The original package is preserved. To reuse a previously generated shader cache on the same installed engine, pass -SharedDdcPath to all native stages; it accepts only a verified existing D cache, rejects reparse points, and never modifies system-wide settings. Do not start a second editor/game while running native QA. The helper test `pwsh -File Tests/NativeQATests.ps1` uses temporary text files and does not launch Unreal.

The previous Dark House integration added SM_Joanna, SM_Kluska and SM_DarkCrossbow. Current Gothic Decor candidate adds SM_HangingCenser and SM_CrimsonBanner (20 imported meshes, 58 texture bindings, including the two new archetypes). Native smoke/benchmark/package gates require EMBER GOTHIC DECOR READY censers=4 banners=5. The optional Play stage runs actual uncooked game with -EmberProfile after successful native smoke. It does not record a passed manual gate by itself. Use actual measured High/Ultra output rather than claiming desktop-native Ultra FPS from the 75% High benchmark.

### Explicit development preview with partial manual coverage

A development preview is not a full release. Preserve every manual coverage flag (true only for complete observed scope), and record actual visible UI/scene review as previewVisualReview: true and a specific previewManualNotes string identifying what was and was not checked. Native gates remain mandatory: actual imported materials, natural/skip intro, audio device and real ambience/cast/spatial hit route, collision/kill credit, class and gift/talent progression, boundary, clean exit, both 22/48 benchmark results, and independently launched packaged executable. Hardware audibility and all manual class/weapon/enemy/setting permutations remain explicit unverified when incomplete. Full release and non-preview ZIP still require all manual flags true.

For an explicit Development Preview only, Package may accept -QaPolicyParentDir pointing to an immutable prior source's Tools/NativeQA.ps1 and Docs/NativeQA.md copies. This reconstructs the old full source hash substituting only those two files; all other source, asset, imported content hashes and existing PASS evidence must match. This does not bypass any native test or let changed runtime code carry forward; it records previous validated digest and current package source digest. VerifyPackage and ZIP use the current package evidence, and full release never allows this carry-forward.

Resolution hotfix: run Smoke with -VideoSmoke -ResX 1280 -ResY 720 (dedicated test copy, game closed). It previews a different supported window size, proves actual viewport and TSR scale, checks ESC restoration, waits for real 15-second automatic rollback, confirms a new size, restores previous mode and continues normal gameplay smoke. It deliberately never changes exclusive hardware desktop modes in automation; manually verify native borderless/exclusive on target monitor separately.

### Separate Observer Eye visual import

The shared export/preflight remains **18 meshes / 52 texture bindings** (including Gothic decor). The Observer Eye imports independently from three original glTF meshes with six texture bindings. Do not inflate the main manifest count. The import must emit EMBER OBSERVER IMPORT READY; real game smoke and packaged verification must emit EMBER OBSERVER READY and EMBER OBSERVER GAZE ACTIVE as well as EMBER GOTHIC DECOR READY censers=4 banners=5. See ObserverEyePass.md for visual coverage. None of these markers is asserted from portable tests alone.

Optional repaired MagicBolts adds three registered source-only visual models (main 23 / 67 bindings, ObserverEye 3 / 6 remains independent). Native import must verify real assets/materials; no active Bolt replacement is asserted. Existing MagicV2 runtime stays unchanged until native A/B and frame-time verification.


### Opt-in experimental fast preview (not a release)

`-FastExperimental` is permitted only with `-DevelopmentPreview` at Package,
VerifyPackage and Zip. It explicitly omits a **new benchmark** (evidence
`benchmarkRerun=false`); previous release results are not attributed to this
candidate. The current candidate must have exact source/asset/import-digest-bound
strict native smoke with all Video, Ritual, ObjectiveEcho, BellEye, Mind and
Book evidence. The Armory, Large Threats, Nightmare Visual/runtime, Pact Armory,
Objective Echo and other existing required markers remain mandatory. No
gameplay, render or asset changes can carry forward stale evidence.

Before Package, the short current visual review must record
`previewVisualReview`, `menuInput`, `previewCombatObserved` and `cleanExit` as
true from actual actions; explain observations and limitations in
`previewManualNotes`. All ten existing manual coverage booleans remain explicit.
Combat readability may remain false if observed defects remain.

Fast VerifyPackage requires explicit `-VideoSmoke -RitualSmoke -BellEyeSmoke
-MindSmoke -BookSmoke` and actually runs the video smoke in the portable
EXE. It retains all previous startup, class/weapon, material, combat,
objective/progression, clean exit and digest checks. No ZIP until verified.

After VerifyPackage, copy the complete verified runtime directory to a separate
folder inside this QA run and run one short physical input review. Check that the
copied package still matches the verified package digest before starting; use a disposable profile,
not the user's saved data. Record actual startup, visible menu selection,
combat and clean exit. Test LMB tap, RMB hold/release, wheel up and down with no
firing, one MMB action, weapon switch then MMB before cooldown (must not bypass),
pause/resume and first click (no stuck fire). Do not repeat all 15 direct native
recipe fixtures manually. Use a separate JSON, supplied via
`-PackagedInputQaPath` at FastExperimental Zip:

```json
{
  "packageDigest": "COPY_ACTUAL_SHA256",
  "extractedPackageDigest": "HASH_ACTUAL_REVIEW_COPY",
  "reviewBundlePath": "D:\\path\\to\\QA-run\\InputReview",
  "packagedRuntimeVerified": false,
  "previewVisualReview": false,
  "menuInput": false,
  "previewCombatObserved": false,
  "cleanExit": false,
  "previewManualNotes": "Describe actual extracted-game observations.",
  "physicalInputStatus": {
    "classSelect": "not_run",
    "lmbTap": "not_run",
    "rmbHoldRelease": "not_run",
    "wheelSwitchNoFire": "not_run",
    "mmbSingle": "not_run",
    "mmbCooldownAfterSwitch": "not_run",
    "pauseResumeNoStuckFire": "not_run"
  },
  "physicalInputNotes": {
    "classSelect": "Reason if unverified",
    "lmbTap": "Reason if unverified",
    "rmbHoldRelease": "Reason if unverified",
    "wheelSwitchNoFire": "Reason if unverified",
    "mmbSingle": "Reason if unverified",
    "mmbCooldownAfterSwitch": "Reason if unverified",
    "pauseResumeNoStuckFire": "Reason if unverified"
  }
}
```

Allowed input statuses are passed, failed, unavailable or not_run. Only an
actual pass means true. Unavailable/not_run require specific reasons and produce
false coverage and explicit limitations in zip.json, never an input-verified
claim. An observed failed input check blocks even experimental ZIP. The script rehashes
the separate review copy and rejects any mismatch or reparse point. Startup,
menu, combat, clean exit and verified package digest remain mandatory.

The folder and ZIP names end in `EXPERIMENTAL-NO-NEW-BENCHMARK`.
All three package/verify/zip records carry the explicit experimental policy and
lack of new performance measurement; only the final ZIP record can claim all
physical checks verified. Existing installations and normal full
benchmark/manual release paths remain separate and unchanged.
