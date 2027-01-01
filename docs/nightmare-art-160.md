# 1.60 – Nightmare detail and threat feedback
Based on cffc87b / original Unity project. Existing 22 enemy types, combat and hitboxes preserved.
- 22 individually designed anatomical detail meshes (keratin, bone, chitin, bruised tissue), attached to pooled animated bodies and bestiary. Nine centipede segments get a small shared detail mesh each.
- Shared authored 512×512 PBR atlas (sRGB albedo, linear normal, metallic/AO/smoothness), normal relief strengthened on existing imported shells. No per-actor material clones, added colliders, or added lights.
- Six ranged caster-specific UEM1 hostile projectile forms, pooled immutable until return, hostile red/orange colour family, optional reduced-motion-safe tapered trail, existing locked lane warning and collision radius unchanged.
- Confirmed body damage emits bounded bone/rust/ichor fragments, with pool reserve and rate limit. Organic deaths use darker blood debris. Purely cosmetic, no movement, AI, damage, loot or save changes.
- Source: `Art/Blender/NightmareDetails160.blend`, deterministic export and paint scripts. Independent resource test `python Art/Blender/verify_nightmare_detail.py`.
- Native smoke includes all 22 prewarmed species and two real caster checks. The new build requires native visual performance confirmation; geometry export is not game footage.

## Art polish pass
- Surface audit uses the exact shipped 17 body assemblies and two actual skull meshes; egg and Echo use matched authored ellipsoids, moth uses the checked-in thorax profile. Reprojected protrusion roots; all exported anchor centres within 2.5 mm signed outside of the sampled surface. Shell attachment follows actual animated mesh (including skull tilt, bell swing, mantle breath).
- Three new closed Blender fragment shapes (bone splinter, fractured plate, ichor clot) replace reused spell geometry on confirmed hits and deaths; enemy bolts retain a compact warm nucleus. No new lights or gameplay collision.
- Blender source includes the real packed PBR maps for editable lookdev. Native gameplay images are still the required release check.

Static weak-core audit (15 centers): all added anatomy stays outside conservative visible-core envelopes with ≥2 cm extra clearance. Shatterling crest relocated to the rear after its initial overlap was detected. Reproduce with `blender -b --python Art/Blender/verify_nightmare_weakpoints.py`.
