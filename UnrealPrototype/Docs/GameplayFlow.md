# Arena PC menu and gameplay flow

This is a runtime Canvas HUD, not a render-lab screen or a frontend disconnected from gameplay.

- Main: start, settings, exit. Nothing spawns and simulation time does not advance until start.
- During a run: Escape pauses. Resume restores suspended movement, retry clears old enemies and resets the existing pawn, and main menu ends the attempt without recording a completed-run record.
- Results: reached on death; retry or return to main. Records are session-local and include completed runs only.
- Settings: real Unreal scalability presets (low / medium / high / ultra), mouse sensitivity, horizontal FOV, FPS limit and vsync. Settings persist locally. Ultra is the engine scalability level, not a claim of hardware ray tracing.
- Menu mouse hit regions, keyboard selection and drawing consume a single 960×540 logical coordinate contract. Benchmark mode remains fixed-camera and bypasses the menu, input and gameplay clock.
- No new package, UMG asset, map or renderer dependency.

## Source verification

From UnrealPrototype with the C++ compiler installed:

    cl /nologo /std:c++20 /utf-8 /W4 /WX /c Tests\FlowTests.cpp

The constexpr assertions cover transition safety, the menu/benchmark simulation gate, navigation and click rectangles across landscape and ultrawide viewports, setting cycles and session records.

## Native follow-up checklist (requires a working Unreal Windows toolchain)

1. Launch the normal game. Main menu appears over the arena; wait ten seconds. Health, age, kills and enemy count do not change; mouse is visible.
2. Start by mouse, then repeat using arrow keys and Enter. Gameplay acquires look input and the first click does not also cast an attack. Movement and jump work.
3. Escape during a run. Age and enemy chase/damage stop, cursor returns. Resume; the same attempt and actors continue.
4. Trigger death. Results show the actual time, wave and defeated count. Retry; exactly one existing player remains, old wraiths are cleared, new age/kills/health reset and spawning resumes.
5. From pause or results, return to main and start again. Toggle settings and verify actual FOV, mouse response, quality, FPS cap and vsync; relaunch to verify persistence.
6. Resize window and test mouse hit regions at 1280×720, 1920×1080, 2560×1080. Capture actual menu and gameplay screenshots; check text overflow and pointer alignment.
7. Launch existing -EmberBenchmark=22 and =48 modes. The fixed camera and existing log summary must run without a menu or gameplay input.

Native visual or behavioral acceptance is not established by a compile-only source test.
