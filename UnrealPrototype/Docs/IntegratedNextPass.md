# Integrated next-generation source candidate

This candidate extends exact 2aff6a6c7c1ff7a3f06d15abc483406785c5f34f. It is not a native Win64 or Android release.
The Unity FPS, LOBO and Remix asset files are not changed.

## Portable evidence

- Compact bounds-based relic placement, camera-independent critically damped movement, and UE 5.9 first-person primitive scale.
- Rounded magic feedback, existing Magic V2 projectile rules, lower eye/marker glow, and death easing.
- Bounded weather pool, card HUD, opt-in adaptive TSR, and corrected PR #109 enemy locomotion (including fractional Maw rush).
- Original gothic Knight and CC0 photographic stone: regenerated 16 glTF models / 46 texture bindings.
- With canonical LF source hashing for procedural architecture, the trusted manifest has exactly identical geometry-buffer and texture hashes and is now byte-reproducible across checkout newline styles.
- Complete portable CI comprises 11 C++20 rule suites, synthesized cue tests, ORM tests, log-diagnostics tests, original-source and staged asset validation, and byte-identical regenerated manifest. These portable gates do not establish native build, visual quality or frame-time acceptance.

## Native gates for the next separate clean Windows run

Follow NativeQA.md in an isolated candidate checkout, only when the user's active game/editor and worker are closed. Build, import, native smoke (with VideoSmoke), benchmark 22 and 48 entities, actual Play, package, then VerifyPackage. Do not silently use older cooked Content/Ember or a prior package. A preview must be distinctly labeled; a full release requires manual coverage.

NativeQA now additionally requires all of:
- EMBER NATIVE WEATHER PASS: real noncolliding pool, ash/rain transforms, fog restoration.
- EMBER NATIVE AUTO SCALE PASS: real CVar readback/restoration; policy remains tested with synthetic measurements plus actual benchmark/play measurements.
- EMBER NATIVE ENEMY MOTION PASS: actual newly respawned runtime actor makes bounded horizontal pursuit displacement over .30 simulation seconds; existing earlier pause gate checks no movement. This marker is not a complete movement benchmark or proof of the exact 221 cm Maw rush, which is independently covered in portable rule tests.

Visual/manual coverage: capture three spell forms and Joanna crossbow in 1280x720, 1920x1080, and a wide aspect, including aiming, recoil, walking, turning, jumping, dash, switch, landing and near-wall/enemy views. Verify that first-person model stays outside reticle and does not intersect scene; read actual logs for first-person primitive compatibility. Check all five enemy telegraphs, stop/sway decay against blockers, face lock during windup, committed Maw rush, torso/eye traces, death collision disable, single hit, and scale/readability of the new Knight. Check weather starts and ends in live play, no state progression while paused, no blocked silhouette, and contrast of fog and new stone materials. Measure sustained real High/Ultra FPS, VRAM and frame times at manual 100%, 125% and AUTO. Preserve desktop video mode confirm/revert, actual viewport, save/settings, and existing startup, audio, pause, retry and package gates. Record actual images/logs and do not infer native success from source checks.
