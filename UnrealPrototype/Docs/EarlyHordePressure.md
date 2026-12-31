# First minute encounter pressure

Source candidate on exact 39e49c9. The original loop had two independent
delays: only Knights until 15s, Oracle not allowed until 45s, Bell Priest
90s, Shatterling 150s, Golem 210s, Wisp 300s; ordinary spawn positions
were fixed at 29m arena radius. A stationary centre player could wait
roughly 17 seconds for the first possible Knight strike even though the
game appeared to contain enemies. This is a source-side diagnosis, not a
claim that each player's real combat had identical timing.

## Actual runtime changes

- First four successful ordinary actors: Knight, Maw, Knight, Oracle.
  Failed placement attempts don't consume the ordinal, so they cannot
  silently substitute away these roles. More distinct archetypes enter
  the first minute: close burst, committed rush, locked area, heavy and
  self-destructive pressure. The existing actual attack clocks, warning
  duration, audio/marks, one-impact protection, phases and damage remain.
- First 6s cap4, then 7 at6s, 12 at15s, 16 at30s, 20 at45s, 22 at60s,
  then the existing 26/34/42/48 age bands. Early release intervals are
  shorter, with bounded one-at-a-time catch-up. No accumulated spawn debt,
  mass teleport or new enemy HP. Existing vitality stays 1 through 60s.
- Ordinary spawns before 90s sample player-relative 14.5–17.5m anchors
  with deterministic angle variation. First Knight is in the forward arc
  when safely possible. Later ordinary anchors return to the 29m ring.
  Every ordinary anchor is at least 12m from the player, at most 31m
  from arena centre; out-of-bound candidates are rejected, not clamped
  toward the player. Up to 12 attempts, existing collision-aware actor
  spawn, one spawn maximum per scheduler tick. Actual safe floor and
  movement clamps remain unchanged. Current mesh registry used, no new
  enemy assets or changed IDs.
- Existing pursuit is slightly higher in early play but identical from
  90s onwards. Ordinary Maw starts leading a moving target earlier,
  Shatterling has strong flanking, Knight moderate flanking, caster
  approaches are restrained. Oracle keeps its prior retreat and Ash Wisp
  can also preserve space. Committed warnings/locks, rush direction/speed,
  shared attack reservations and all Ritual-gate movement/clock policies
  remain unchanged. The ordinary scheduler still stops for Ritual gates.
  Class loadout, weapon cast, perks, profile, UI and Ritual goals unchanged.

## Executed portable tests

'PressureTests' simulates the actual one-release cadence at 20Hz, with
old/new schedules and a stationary-target straight-line contact estimate.
Actual travel, collision avoidance, camera, attack reservation, aim,
damage and weather affect in-game timing; these figures are not a native
playtest and no class-specific kill speed is promised.

| No-kill scenario | previous | candidate |
| --- | ---: | ---: |
| 20s actor count / distinct kinds | 10 / 2 | 11 / 4 |
| 30s actor count / distinct kinds | 12 / 2 | 12 / 4 |
| 60s actor count / distinct kinds | 18 / 3 | 20 / 7 |
| earliest possible stationary contact | 17.24s | 7.86s |

First ordinary spawn times in the no-kill source simulation: Knight 1.00s,
Maw 2.60s, Oracle 5.80s, Bell Priest 16.10s, Shatterling 31.05s, Golem
45.05s, Wisp 45.95s. The Oracle's estimated warning release is under 12s.
Several types are available even if a player hasn't killed any enemies.
The no-kill case is intentionally dangerous; active kills reopen slots.

Ritual stage1 retains the real threshold 150s and 24 kills. A conservative
availability model only removes enemies whose straight-line estimated
contact time has arrived, checking the actual Ritual rules. At one kill
opportunity every 3s, first24 old/new 89/77s (44/48 kills at150s); at
one every 5s first24 133/123s (27/29 kills). This establishes spawn supply,
not particular weapon efficacy, guaranteed survival or a shorter stage.

199,584 deterministic combinations of player position, facing, age,
enemy and ordinal each retained at least one valid sample, with min
12m separation and interior boundary. Executable EnemyRules tests preserve
one committed impact, no hitch-skipped tells, all seven attack rhythms,
and 48 global cap. Runtime emits bounded `EMBER EARLY ENCOUNTER SPAWN`
lines for the first 20 ordinals within the first minute, only after an
actual actor is created/configured. Log includes exact age/kind, distance
and imported mesh name (or explicit fallback).

## Native acceptance

Play the actual first 60s from fresh menu in Survival and Ritual stage1,
each starting class at least once. Inspect logs for first three genuine
patterns and safe separation, no placeholder mesh, no attack before its
tell, no sudden corpse/spawn burst, correct horizontal/vertical dodge and
real health balance. Compare first 60s and later horde GPU/frame times,
24-kill stage1 viability, gate transitions, pause/retry and no falling
out of arena. Source-only test success does not replace Native UE QA.
