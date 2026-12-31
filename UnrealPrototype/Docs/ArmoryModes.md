# Armory: next source candidate

LMB: primary spell (existing class signatures preserved). RMB: alternate held spell.
Middle button: special spell, with an independent global 8–9.5 s recharge and 1 s cast recovery.
Wheel rotation: available relics. Q/X/E retain their existing context.
All casts share a short recovery gate and the fixed 24-slot pool; admission failure consumes no cooldown.
Both additional meshes must be present before the two additional relics can appear. Joanna retains the existing crossbow forms.

| Relic | Primary | Alternate | Special | Rank 1 / Rank 2 |
|---|---|---|---|---|
| Orb | splash | paired bursts | radial impact | bigger alternate / larger special radius |
| Lance | piercing | double piercing | long force pulse | third target / stronger wide special |
| Star | spread | focused shots | broad nine-shot fan | five focused shots / longer, tighter special |
| Censer | short-range triple ember splash | heavy area orb | five ember projectiles | larger alternate / larger special splash |
| Grimoire | long triple-hit spell | quick narrow shot | three piercing lanes | additional alternate target / third special target |

Accepting an actual Haste or Talon draft grants one upgrade to the currently equipped relic,
at most two per relic per run. It does not duplicate or replace existing gift benefits.
Already emitted spells retain their original recipe; switching or upgrading cannot transform a projectile in flight.
No save migration or persistent profile changes are introduced.

Portable tests exercise legacy signatures, availability, per-slot upgrades, actual recipe limits, cooldown and conservative pooled lifetime.
Optional native smoke requires actual imported Censer and Grimoire meshes:
`-EmberSmoke -EmberArmorySmoke` must produce `EMBER NATIVE ARMORY PASS`.
Native compilation and art appearance remain pending, and this source-only stage is not a downloadable release.
