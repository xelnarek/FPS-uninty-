# Arena PC menu and gameplay flow

This is a runtime Canvas HUD, not a render-lab screen or a frontend disconnected from gameplay.

- A nine-second intro uses the arena camera. Click, Enter or Escape skips to the main menu.
- Main: start opens class selection, settings include volume, exit quits. Nothing spawns and simulation time does not advance until start.
- During a run: Escape pauses. Resume restores suspended movement, retry clears old enemies and resets the existing pawn, and main menu ends the attempt without recording a completed-run record.
- Results: reached on death; retry or return to main. Records are session-local and include completed runs only.
- Settings: real Unreal scalability presets (low / medium / high / ultra), mouse sensitivity, horizontal FOV, FPS limit and vsync. Settings persist locally. Ultra is the engine scalability level, not a claim of hardware ray tracing.
- Menu mouse hit regions, keyboard selection and drawing consume a single 960×540 logical coordinate contract. Benchmark mode remains fixed-camera and bypasses the menu, input and gameplay clock.
- No new package, UMG asset, map or renderer dependency.

## Blood, echoes and dread

Warden starts with 125 life. Seer trades durability (80) for 1.4 base damage. Revenant starts at 100, heals 1.5 on kills and has a shorter dash cooldown. Joanna starts at 95 with a crossbow. Q switches between explosive, piercing and spread bolts. Direct hits mark a creature for four seconds. Press E to send Kluska after it. The bite deals 1.5 damage and the next direct bolt to the same target within three seconds deals 75% extra damage. The six-second cooldown starts on dispatch. The hound follows without blocking movement. Both models use rigid meshes with procedural movement. Retry keeps the class and clears run upgrades. Return to main to change class.

Q cycles the three authored weapons. LMB fires pooled bolts with swept collisions. The orb splashes within 2.2 m without duplicating direct damage. The lance pierces the first enemy and hits up to two. The star casts five shards across an 18-degree fan. Projectiles retain their form when the player switches weapons. F or left Ctrl spends a 3.65 m dash over 0.18 s. Evading an attack grants a 1.7 s riposte and removes dread. At 75 dread incoming damage grows by 25%. Taking damage increases dread, killing reduces it. Five kills in a chain with gaps below 2.8 s grant 25% extra power. Oracle and BellPriest award two echoes, others one. On reaching the goal, the action freezes for a choice of three distinct gifts drawn from six. The next goal costs two more echoes. Upgrades last one run.

## Enemy pressure and aim

The early spawn interval is 2.45 seconds. Enemies gradually accelerate, gain durability and lead moving targets during pursuit. Close and ranged attackers reserve separate telegraph slots. A blocked actor takes a short lateral step before resuming pursuit. Windup keeps its original locked direction and timing. Attack cues and glancing hit reactions must remain readable at high density.

Capsules constrain movement. Separate animated torso boxes and emissive weak-point spheres block visibility sweeps. Direct weak-point hits deal 1.75 times damage. Knockback applies in pursuit and recovery, preserving committed attacks. The red arc points to the last attacker. The results panel identifies the final blow.

## Skill tree

Press Tab during a run to pause and open three branches. Each even level through 18 grants one point, independent of the random pact choice. Pick sequential tiers using left/right and Enter or the mouse. Tab or Escape returns to combat. Retry clears the tree.

| Branch | First tier | Second tier | Third tier |
| --- | --- | --- | --- |
| Blood | +20 current and maximum HP | +2 HP per kill | 25% less incoming damage |
| Abyss | +20% power | +35% projectile speed | Execute targets left at 0.75 HP or below |
| Shade | 20% shorter dash cooldown | Three-second riposte | First perfect evade per dash heals 8 HP |

## Source verification

From UnrealPrototype with the C++ compiler installed:

    cl /nologo /std:c++20 /utf-8 /W4 /WX /c Tests\FlowTests.cpp

The constexpr assertions cover transition safety, the menu/benchmark simulation gate, navigation and click rectangles across landscape and ultrawide viewports, setting cycles and session records.

## Native follow-up checklist (requires a working Unreal Windows toolchain)

1. Launch the normal game, skip the intro. Main menu appears over the arena; wait ten seconds. Health, age, kills and enemy count do not change; mouse is visible.
2. Start and choose a class by mouse, then repeat using arrow keys and Enter. Gameplay acquires look input and the first click does not also cast an attack. Movement and jump work.
3. Escape during a run. Age and enemy chase/damage stop, cursor returns. Resume; the same attempt and actors continue.
4. Trigger death. Results show the actual time, wave and defeated count. Retry; exactly one existing player remains, old wraiths are cleared, new age/kills/health reset and spawning resumes.
5. From pause or results, return to main and start again. Toggle settings and verify actual FOV, mouse response, quality, FPS cap and vsync; relaunch to verify persistence.
6. Resize window and test mouse hit regions at 1280×720, 1920×1080, 2560×1080. Capture actual menu and gameplay screenshots; check text overflow and pointer alignment.
7. Launch existing -EmberBenchmark=22 and =48 modes. The fixed camera and existing log summary must run without a menu or gameplay input.

Native visual or behavioral acceptance is not established by a compile-only source test.


## Display settings

Fresh settings request native desktop resolution, Ultra (Epic level 3), and TSR 100%. Settings offer 100%, 110% or 120% combat time dilation. Use left/right or up/down for menu and card selection. The resolution selector cycles supported display modes at the desktop aspect ratio up to native resolution. Reconfirm in 15 seconds or the previous mode returns. The TSR input scale cycles 67/75/85/100 within the engine range. Ultra uses full-resolution Lumen reflections and 200% TSR history, which increases VRAM cost. Select quality before fine-tuning the resolution scale. High is the starting profile for measurements on a 6 GiB card. The [NVIDIA UE 5.9 DLSS beta](https://developer.nvidia.com/rtx/dlss/get-started) is restricted to Preview 2 and is not required.

## Arena floor material refinement (native screenshot follow-up)

The source WetBasalt mask showed low-roughness patches (p10 0.259, median 0.635), which appeared overly glossy and repetitive in the verified preview. Only SM_AbyssFloor uses a deterministic matte ORM treatment: R=AO and B=metal stay exact, G=140+round(115*(255-smoothness)/255) in 8-bit linear space. Floor UV density is 0.27 repeats/m rather than 0.49 and the neutral-warm linear base-color factor is [0.78,0.74,0.68,1]. All other meshes/textures must match the preceding candidate hashes. The change needs a real native visual review; source tests do not establish aesthetic or performance success.
