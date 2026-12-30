# Momentum Flow — guardrails and native acceptance

Baseline: Ember Abyss 1.23.0, `71e5cb92e231cba3f15f4c5054176dcfe2cdd9c0`. This is a separate test-only contribution; it does not implement Momentum Flow or alter gameplay, version, saves, enemies, weapons or the existing test project.

## Run the deterministic baseline

```sh
dotnet run --project Tests/MomentumRegression/MomentumRegression.csproj
dotnet run --project Tests/RulesTests.csproj
```

The first command exercises existing production `MotionRules`, `BodyCollisionRules`, `MobileAssistRules`, `RiftStep` and `ArenaRules.ClampFrame` across input magnitudes, 20/30/60/120 Hz and a clamped long frame, body sizes, headings and safe-rim projections. It deliberately does not prescribe the new air acceleration or bunny-hop algorithm. No simulated duplicate of `PlayerController` is used.

## Native acceptance for the forthcoming Momentum Flow

Use a new branch from current Main; merge this test-only change or run the tests on the candidate. Keep actual production controller speed, input, and positions as the observations, not just a copy of the proposed formulas.

- Standing / analog joystick neutral: no automatic acceleration or jumping; half deflection remains controllable. Verify keyboard and all four touch layouts.
- Ground run → jump → landing → timed re-jump: retain purposeful momentum on a correctly timed re-jump; late/no re-jump applies ground friction. Do not let a held button create an unearned speed advantage. Compare three repeated runs, including deliberately late input.
- At 30/60/120 Hz simulation inputs and a long frame: 19.5 units/s horizontal cap unless explicitly justified, no NaN/infinite velocity, no instant direction reversal, no double jump from repeated input. Verify the actual integrated `PlayerController` velocity and displacement.
- Jump buffer and coyote interval: one queued input = one jump; test just before/after each window; Dagger Jump operates only through its existing trigger. Dash preserves cooldown, ward and damage handling; never compound current strafe motion with dash distance.
- Near arena rim: tangential run, outward jump and diagonal dash with Safe Arena enabled, airborne height not reset, no void death or escape. Deliberate risk mode (if Safe Arena disabled) keeps old fall rule. Test contact with two opponents and fast motion at maximum speed, jump over low enemy, landing on/near enemy and retreat from overlap. Verify existing contact cooldown, no extra free points and no regression of opposite magical projectile interception.
- HUD: speed feedback is legible and motion-safe; reduced motion setting still suppresses FOV/shake amplification. Normal view remains readable while moving, and the touch layout stays usable.
- Full native Windows smoke retains all 1.23.0 markers and captures, including `EMBER COLLISION BODIES PASS` and `EMBER CAPTION COMPOSITOR PASS`. Add a Momentum marker and captures only after genuine controller checks. Android ARM64 build + actual phone playtest; disclose when physical FPS or battery are not measured. Retain all profile IDs and save schemas.

For debugging a repeated startup smoke failure, record startup Active, displayed-frame index, elapsed and audio length at the failure; the D3D11 decoder warning is not evidence that the packed JPEG frame intro failed. Do not simply suppress this check.
