# Ordinary threat behavior V2 — actual archetypes, no art substitutions
This is an isolated source gameplay pass on the frozen rework. Existing IDs 0–6, assets, physical collision, attack reservation, max 48 active ordinary threats, scoring, and all Ritual gate variants remain intact.

| Ordinary enemy | New play pattern | Counter |
| --- | --- | --- |
| Maw | Visible early flank, original .45 s tell and exact 221 cm committed rush; then a short bounded backward/side regroup. | Read fixed direction, dodge across the rush and punish recovery. |
| Oracle | Holds longer distance band; the existing locked warning circle stays dangerous for .55 s after the 1.05 s tell, one hit maximum. | Exit the fixed warned area, do not immediately step back in. |
| BellPriest | Searches at most 48 actors every .42 s for one wounded eligible nearby ally. Approaches/holds within the existing bell ring, including when player is out of trigger range; releases a single capped heal (max 30% of max HP and max 1.6 HP). Same warning/cue and attack reservation, no new spawn, no healing gates, dead allies, other priests or self-destructing units. | Interrupt/kill the priest before bell release; pull enemies outside the ring. |
| AshWisp | Maintains a separate ranged distance band, stronger lateral orbit, bounded early recovery slip and reverses orbit side each completed attack. | Anticipate its alternate reposition; punish the readable fixed area tell. |

No new untelegraphed hits. Existing Oracle marks are fixed at WarningCenter throughout Tell/Strike; actual damage only uses ImpactRadius, vertical boundary and ConsumeImpact. Priest's cached ally is revalidated at release against the existing fixed 330 cm ring (max one ally, no resurrection or credit). Recovery displacement uses only the first .46/.82/.68 seconds of the existing recovery and is swept/clamped to the original arena. All gate variants use prior Get() and old movement/instant-release path.

Native acceptance remains required: actual Maw side approach, 221 cm committed path and bounded retreat; Oracle probe leaves radius before release, enters within .55 s and takes exactly one hit while an outside probe remains unharmed; Bell priest and wounded ordinary ally with known HP inside the existing ring, no heal before release or after death, one measured capped heal, no boss heal, and late 48-enemy pressure smoke. Wisp must reverse lateral movement after recovery and not teleport through bodies. No native marker claimed; optional real smoke emits EMBER NATIVE PRIEST SUPPORT only when HP actually increases.
