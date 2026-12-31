# Selective enemy expansion — independent b016 candidate
Base b016a9187b1e60e919d48bdacc59a15bb6e68e2c. Adopt only two original
Codex-authored meshes and three shared maps from corrected source commit
fc0b777f22c12611cda8200588981209df9890f4; see
SourceAssets/Expansion/provenance.json and Tools/enemy-expansion.mjs for
exact source SHA-256, source RCW1 geometry counts, texture channels and
immutable generator path/blob. The original authoring script remains
available at that exact commit, not duplicated or invoked automatically.
No external assets or separate open license claimed for this procedural pack.
No expansion arena, props, relic replacement or autonomous CI workflow.

* ID 5 Cinder Golem: heavy close range, enters from 210 sec, HP 8,
  speed 105, windup 1.35 sec, committed radius 230 cm, recovery 2.25 sec.
* ID 6 Ash Wisp: late ranged pressure from 300 sec, HP 4, speed 125,
  target-position telegraph, radius 240 cm, windup 1.28 sec, recovery 2.35 sec,
  idle hover. Existing 48 cap and prior five IDs unchanged.
* Existing 221 cm Maw rush, exponential movement, post-knockback locomotion,
  weak-point data (existing five values), VFX brightness, 36m arena, audio
  loop semantics, UI/video choices and weapon mechanics remain baseline.
* New enemy cue recordings are deterministic original synthesized SFX,
  not songs or third-party media. New count 21 vs 19.
* Distinct tell, crest, hit, strike and death style identifiers; seven
  death labels, compile-time ID-array cardinality. Native Development smoke
  creates actual IDs 5 and 6, checks selected mesh/hit zones/health,
  calls real tell and ReceivePulse paths and checks their style; destroys
  fixtures immediately and does not change ordinary time gates or rewards.

Asset converter strips only mathematically degenerate faces on these two
new meshes: Golem original 5328v/6744 tris, 55 removed → 6689; Wisp
4320v/5440 tris, 91 removed → 5349. Original RCW1 bytes are unchanged.
All prior 16 manifest records unchanged, including 6 CC0 material source
maps and independent Gothic, Maw and Oracle material/geometry counts.
Original selective b016 slice: 18 meshes, 175798 vertices, 108850 tris, 52 bindings. In this combined Cathedral/Observer/Ritual source candidate, the registered main roster is 20 meshes / 58 bindings; separate Observer pack is 3 meshes / 6 bindings.

Portable validation: full and staged Node checks, independent Python pack
preflight and corruption cases, 7-enemy rules/pressure checks, audio/ORM/log
regressions. Native UE5.9 build and smoke, import widths/heights/weak point
alignment, actual line-of-sight and target warning readability, damage,
pause/retry, appearance and FPS are **not verified by portable tests**.
Use a fresh import of all 18 meshes and 21 sounds: source version
metadata intentionally rejects stale prior imports. Native marker required
by development and packaged smoke, plus existing baseline gates. Test
real 210/300 s progression, kill credit, death last-attacker name, no
mesh/collision exploit and visible silhouettes. Benchmark 22/48 retains
original fixed three render types for comparable baseline, not a measure
of new enemy costs; manual combat performance is still required.

The combined candidate preserves both Cathedral decor meshes and the separate Observer importer/preflight plus optional Ritual mode/gates. Native QA requires all existing markers and the new enemy marker; no prior evidence carry-forward across changed gameplay/art.
