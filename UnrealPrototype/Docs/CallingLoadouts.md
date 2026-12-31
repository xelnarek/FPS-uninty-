# Distinct calling signatures
Source candidate; UE compilation and native fixture pending.

All four starting loadouts use existing authored meshes. Q (Survival) and X (Ritual) still cycle all three base focuses; the Ritual Q Bell and Joanna E hound remain unchanged. No save changes. Player class is fixed by the accepted calling, and every retry resets back to its signature focus.

| Calling | Starting focus | Distinct real signature | Baseline tradeoff |
|---|---|---|---|
| Strażnik Dzwonu | Lanca | one slow heavier piercing bolt, damage 2.4 × current Power, delay factor 2.25, +50% actual impact push; 37m range | 125 HP, deliberate single target / line control |
| Widząca | Kula | damage 1.10 × current Power and delay factor 1.10; explosion radius 2.8m instead of 2.2m, no primary double hit; 37m range | 80 HP, innate +40% power, grouped targets |
| Powracający | Gwiazda | seven actual spread projectiles, .49 × current Power each, 27° total cone, 19m range; delay factor 2.4 | shorter dodge and +1.5 HP per kill, move closer |
| Joanna z rodu Dark | Kusza/Orb | existing crossbow modes and Hound, all spell numbers unchanged | existing 95 HP and hunt |
Off-signature focuses keep original base rules. Full-contact same-form potential DPS stays within ±2% of old at baseline; actual hit rate differs by range/aim/group size. The Revenant signature has a .27s interval floor only at extreme Haste to preserve shared bolt-pool headroom; initial .528s unchanged. HUD and Haste preview use the actual interval rather than a generic weapon approximation. Trial damage/perks/HP/abilities unchanged.

Portable test simulates per-frame Pulse before TickBolts with worst-case projectile expiry impact and full .16s slot life, six Haste ranks and seven timing patterns including .17s hitches, six focus-switch patterns, 24 existing slots, with exact off-focus/Joanna parity. Native smoke EMBER NATIVE CALLING LOADOUT PASS tests all four accepted menu selections, actual mesh, actual spawned bolt count/range/power/cadence, Q cycling and retry reset. Existing Bell/Mind cast checks now use actual calling signatures. Native test not executed by source preparation.
