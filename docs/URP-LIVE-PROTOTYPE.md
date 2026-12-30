# Live URP prototype — checkpoint, not a release

Base: stable 1.27.0 commit `0eea4d2d1972b3cd297b3ed97c8b1c3b30de2bf5`. A separate rollback copy was made before changing packages. Unity 6000.6.12f1 loaded the existing project under the owner's activated license. The restricted session alone could not read licensing/OS state; regular authorized editor launch reached Pipeline ready. No new license was activated.

## Real editor evidence

- Unity Package Manager search returned exact recommended and latest compatible URP 17.6.0; installed via the real Editor API, verified package assembly reports 17.6.0. Pipeline 1.2.0 is a development control package on this prototype only.
- Before setup: Built-in Graphics; all six Quality levels inherit it. Eight custom shaders, one embedded FBX Standard material, representative `Assets/Scenes/Arena.unity` (runtime-generated arena).
- Created `Assets/Graphics/EmberURP.asset` and `Assets/Graphics/EmberURP_Renderer.asset` using Unity's `UniversalRenderPipelineAsset.Create` and `LoadBuiltinRendererData`. Reloaded the saved assets and verified the default renderer reference (index 0), HDR-buffer support, SRP Batcher and render scale 1.0. Unity generated its Global Settings and default Volume profile.
- Graphics still refers to Built-in (`m_CustomRenderPipeline: {fileID: 0}`). No runtime, material, scene, build or APK changes. No HDR display output claim. Console compilation false/0 new errors in command log; Console ground-truth reported one error after package import, with package shader warnings, not yet resolved. This is intentionally a **partial** migration, not proof of game rendering.

## Gate for next phase

Use the existing editor, snapshot embedded source materials, port runtime material/shader anchor handling (`Standard` vs URP Lit) and eight Built-in shaders before activating the pipeline in the prototype. Validate output and all six Quality assignments, assigned renderer, actual camera/render texture/HUD, Android and Windows builds, visual QA and save regressions. Device FPS and HDR output must be measured independently. Preserve Built-in on main. Keep package-control tooling local to prototype; remove it from any future production branch after verification. Do not copy auto-generated unrelated ProjectSettings or import changes into main.

Reference: Unity official 6000.6 migration guide, https://docs.unity.com/en-us/engine/6000.6/manual/render-pipelines/universal-render-pipeline/introduction/installing-and-configuring-urp/upgrading-from-birp

## Material bridge checkpoint (17:43 CET)

Rebased the isolated work onto main `e81ede61c09105c4ea8d0a7f795da423995d8ed0` (relic VFX + wet basalt PBR). Actual editor red test: setting the hidden URP Lit `_Glossiness` property to 0.15 left visible `_Smoothness` at 0.5. `ArenaMaterialPipeline` now routes tint, smoothness, packed metallic/AO texture and reflection flags to the real shader properties. Runtime and build anchors select actual current pipeline shader; changes preserve existing numeric material values and use the same source maps; no game mechanics touched. Verified real Unity compile (generation 2, no errors), 17 material contract assertions using real Standard and URP Lit, four temporary live URP selection assertions including rejection of wrong anchor, independent restore query true; final console ground-truth 0 errors. Tests outside Assets: `Tests/UrpMaterialContracts.cs`, `Tests/UrpPipelineSelection.cs`. Built-in still active. Eight custom shader ports and real gameplay/native visual QA remain before any production migration.
All four existing .NET project suites exited 0 (Rules, 3059 Momentum assertions, 153 MenuDeck, 1179 Editorial UI). NU1900 advisory-feed lookup timed out in the restricted network; no test failed.

## Explicit custom URP shader passes (17:54 CET)

All eight production shaders now have an explicit URP SubShader using Core.hlsl, HLSL transforms, per-material buffers and URP texture macros where required; original eight Built-in SubShaders verified byte-for-byte unchanged (ignoring line ending/outer whitespace). After a red test found missing explicit URP passes in all eight, actual RTX 2060 Direct3D12 render requests in the live Editor drew each shader to a 64x64 temporary RenderTexture. All eight selected the URP pass, compiled (including desktop glow keyword), produced colored center samples distinct from the background and no magenta pixels at the sample. This is a material/shader render contract, not real arena parity. Temporary camera, materials, texture and pipeline assignment restored; independent restore query true and current Console ground truth 0 errors. `Tests/UrpShaderContracts.cs` records reproducible checks. Real game URP build/scene, visual parity, Android measurements and active quality settings remain pending.
