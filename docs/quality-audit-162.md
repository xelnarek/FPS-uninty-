# Quality batch 1.62 – reward pacing and weapon cache readability
Base: Main 8222b11 (tree tested as a47fdeb, 1.61 native Windows/Android/smoke 3/3).

Observed from runtime source: first gift arrives at 10 gems or wave 2 (30 s); early survival kills can be unrewarding if their gems are not recovered. Advance **the existing wave-2 gift**, rather than add another source of permanent power: six accepted kills during wave 1, only if no gift has been chosen or offered. Keep all other modes, gem-tier drafts and wave-4+ cadence unchanged. Use the existing seeded perk draft and normal pause/selection lifecycle, check on the next gameplay tick rather than within a projectile/death iteration. No account PD bonus added. The original 30 s fallback remains for players who do not reach six kills.

The 1.61 cache selection's repeat-prevention maps two of three RNG results to the same alternative. Select uniformly between the two eligible variants, maintaining a fixed RNG call count and never repeating. Display the actual announced cache on the existing tactical map using one distinct fixed icon. Never expose enemy coordinates or create another camera. Hide icon when pickup expires, is consumed or cleared. Native fixture must verify visible/hidden state from the real cache lifecycle. Preserve map placement, existing portal goal counts, previous layouts and disabled-map preference.

No new balance/level-up changes outside this focused batch. Next priorities remain measured enemy pressure, terrain diversity and physical Android performance/signature continuity.
