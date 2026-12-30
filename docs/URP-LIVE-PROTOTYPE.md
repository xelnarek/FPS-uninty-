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
