# Technical experiment: bounded 60 Hz simulation

Not enabled in the production arena. This is a pure C# clock/input module and executable contract test, not a Unity runtime integration.

## Why the current arena cannot be switched globally yet

* GameLoopManager.Update uses Time.deltaTime and ArenaRules.ClampFrame for game time, hero skill keys, director, enemies, relics, sanity, and the world.
* PlayerController.Tick polls GetKeyDown, GetAxisRaw, and consumes TouchLook. Calling it multiple times in one render frame repeats edge-triggered actions and loses accumulated pointer input. Polling only when a tick occurs can lose short taps at 120 Hz.
* ObjectPool.Tick animates visible impacts and sparks alongside collision/AI/projectiles, changes lists during ticks, and calls Physics.SyncTransforms.
* GameLoopManager owns pause, perk choice/death and portal transitions. The portal path moves player/pool but deliberately does not advance run time. Slow-time currently expires on unscaled wall time.
* Existing camera shake, visual spell pulses, HUD, Audio.UpdateAtmosphere and render effects must not scale in update count when the render rate changes.

## Contract

The module schedules 1/60-second simulation steps using unscaled frame duration and explicit time scale (0 to 1). At most six steps per frame. A hitch above 100 ms of scaled simulation time cannot create unbounded debt: whole excess steps are discarded; the remaining fractional interval survives. Wall times above 250 ms are clipped and accounted in DroppedSeconds. Record discarded time in diagnostics; do not silently relabel actual elapsed wall time as simulated survival time.

Collect continuous movement, held fire/alternate and accumulated look once per render frame (Unity input polling belongs here). Capture ordered press/release events exactly once in a FIFO. A short press and release between two simulation ticks survives. The event array is bounded to 32 entries; overflow drops oldest events, counts loss and preserves latest authoritative held state. Avoid allocations per frame. Movement/held snapshots persist for each tick; accumulated look and queued edges are consumed once.

A paused/menu/dead transition must clear input and clock debt, not re-play stale action commands on resume. On an in-frame state transition, stop executing substeps and discard pending clock and input immediately. Restart resets counters. Do not let a queued edge from a previous scene start a new round.

Slow time uses real elapsed time to expire independently of simulation time. Capture active timeScale for the frame, schedule using that value, then update the real-time timer. Unity's scaled delta must not be multiplied by timeScale again.

## Proposed staged adapter (not wired)

1. Extract SampleInputFrame out of PlayerController.Tick; synthesize the same held states and one-shot events for keyboard and event-system touch. Keep menu/pause handling at render cadence before simulation scheduling. Preserve existing key precedence.
2. Introduce a gameplay-only Player.Simulate(dt, input), including movement and aim (look deltas applied once). Keep rendering transform changes separate, and test actual physics/camera targeting. Route pulse/release events deterministically in FIFO order before held attacks; do not use release order alone to synthesize an extra attack.
3. Move one-shot skill dispatch into gameplay step (read ordered edges exactly once). Persistent firing logic may update on every simulation step, using dt, not frameCount. Audit frameCount-based sparks and audio as visual-only budgeted updates. No repeated Ultimate/Bell/dash/mode switch inside the same render frame.
4. Calculate run time, director and enemy/projectile/pickup simulation from fixed ticks. Respect game.Playing gates between every segment. Separate portal simulation policy: fixed movement/collision while run clock remains frozen, reset input/debt on act transition.
5. Detect state changes immediately after each action and simulation segment. Separate visual presentation at render cadence, with previous/current gameplay snapshots and interpolation alpha after all substeps. Maintain authoritative gameplay/collision transforms (do not render-interpolate the aim or collision ray endpoints).
6. Run seeded native Unity comparison on Windows and ARM64 Android: same scripted input timeline at 30/60/120 FPS, compare damage/casts, movement boundaries, boss/portal timing, gem pickups and RNG. Ensure transition invariants and slow time. Measure CPU P95 and frame misses under horde load. Keep the existing update path as the default until equivalent gameplay and visual behavior are verified.

## Test command

dotnet run --project Tests/FixedSimulation/FixedSimulationTests.csproj -c Release

The fixture executes 10 s of continuous movement, 2 skill events, and look deltas at each render cadence. It validates identical 600 ticks and total look, one edge per event, FIFO short tap, pause/resume, slow-time, hitch drop, aborted substeps after a transition, sanitization and bounded queue. It does NOT prove native arena equivalence, physics determinism, interpolation, or performance.
## Player input adapter (implemented, opt-in only)

Use BeginFixedInput once entering the experimental path; CaptureFixedInput once per render frame; TickFixed(dt, unscaledStep) once per allowed substep; ClearFixedInput on mode/pause/portal/death; EndFixedInput on leaving. The ordinary Tick(dt) path continues polling once per frame and uses the same snapshot simulation. QueueDash, QueueJump and TouchFire/TouchHoming now route to the latch only when enabled. The adapter coalesces same-action edges within one 16.7 ms step and synthesizes one held tick for taps that press/release between steps; keyboard mode selection keeps old per-frame precedence and last selected mode wins if multiple frame snapshots arrive before the next tick. MobileHoldTrigger may route its Mode callback through QueueWeaponCycle for the fixed path. GameLoop still owns Ultimate and Bell, which must be routed independently if a future runtime path calls them in fixed time. Touch Look Release still clears the legacy TouchLook accumulator before sampling; do not claim perfect touch parity until native tests confirm it. Do not mix Tick and TickFixed in one frame. Existing movement, collision, camera and assist algorithms remain unchanged; aim assist receives the explicit unscaledStep (for regular Tick this is Time.unscaledDeltaTime). Weapon.Tick still contains frame-based visual FX and is not fully deterministic.
