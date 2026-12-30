# URP — inventory and parity gate

Restore point: Built-in main `e35196dd870cbcefef7b6f6be7dbd77bec6ee9c6`, tree `a3f42863e9b4fb8796926120017f1d0482d32a92`. This work starts at preflight #58, `d370d899b3363eca22eae6d9edec301de6625e45`. Main remains on Built-in. The preflight metadata is reused unchanged.

## Renderer dependencies to migrate in an actual Unity 6000.6.12f1 Editor

- `Assets/Editor/ArenaBuild.cs` anchors Built-in `Standard`, `Diffuse`, `Sprites/Default`, `UI/Default` and `Unlit/Color`. It explicitly fails if `Standard` is absent and creates `ArenaShaderAnchor.mat`; normal and emission variants are anchored. An URP build needs explicit compatible shader and variant anchors. Do not remove the Built-in path from the restore point.
- `Assets/Scripts/RetroAssets.cs` constructs materials at runtime, starting with the shader from the resource anchor and then `Standard`, `Universal Render Pipeline/Lit`, `Diffuse` and `Sprites/Default` fallbacks. Audit every material property and keyword, including `_Glossiness`, `_Metallic`, `_BumpMap`, `_BumpScale`, `_NORMALMAP` and emission, against actual URP shaders. A shader name fallback alone does not establish material parity.
- All eight tracked shaders in `Assets/Resources` include `UnityCG.cginc`: `AbyssColorGrade`, `AbyssHorizon`, `ContactShadow`, `Knell`, `LivingCathedral`, `PhantomVeil`, `UndertowFog` and `WatcherSkin`. Treat each as a separate port and validate transparency, depth, normals, lighting and variants. `AbyssColorGrade` includes `EMBER_DESKTOP_GLOW` and requires separate presentation validation.
- `Assets/Scripts/RetroRenderer.cs` renders the world into a `RenderTexture`, displays it through `RawImage` and applies grading there. It chooses ARGBHalf or ARGB32 based on support and quality. Verify camera stacking, render texture lifecycle, filter modes, color space and grading on URP. Do not assume Render Graph or post-processing automatically reproduces this path.
- `Packages/manifest.json` has no URP dependency. Establish the exact supported package through the installed Editor, and create pipeline/renderer assets and quality assignments in that Editor. Do not hand-edit scene or settings YAML or infer a package version from the Unity major version.

## Gate before any main migration

1. Run the existing 1.27.0 Built-in test suite and capture the 73-frame baseline against the verified source. Retain the current branch and APK/portable build as restore points.
2. In a separate experimental branch install a version verified by the Editor, configure pipeline and quality assets, then implement and test the eight shader ports and material/variant anchors. Keep an explicit rollback to the Built-in branch.
3. Build Windows DX11 and Android ARM64, and actually validate Vulkan and GLES3 on capable devices. Compare four directions of each arena, fog, shadows, relics, enemies, intro, UI and all 73 regression frames. Examine logs and images for unsupported or pink shaders, strip errors and changed presentation. Run C# and save/profile migration tests.
4. Measure frame time and memory on real target hardware; compare presets and accessibility settings. WARP smoke timings are not Android performance data. Do not claim parity from successful compilation alone.

## Current verification and limitations

`python3 scripts/check-unity-meta.py` passed with 114 unique GUIDs and tracked asset coverage. `ProjectSettings/ProjectVersion.txt` reports 6000.6.12f1; this environment has no identified Unity Editor. This document is a source inventory, not evidence that URP, Render Graph, SRP Batcher, Android graphics APIs, HDR output or shader parity work. No package, graphics settings, scene, material or shader has been changed in this step.

## Repeatable source inventory

Run `python3 scripts/urp-inventory.py --output /tmp/ember-urp-inventory.json`. The JSON records shader include directives, pragmas and literal resource loaders, plus matching material and render-target source lines with line numbers. Run it on each candidate branch and compare outputs to identify newly introduced dependencies before the Editor parity pass. This is static discovery, not shader compilation. Dynamic names, indirect material calls, shader includes outside `Assets/Resources`, and visual or performance regressions still require manual and runtime investigation.
