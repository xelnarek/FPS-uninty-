# 1.60 – Nightmare detail and threat feedback
Based on cffc87b / original Unity project. Existing 22 enemy types, combat and hitboxes preserved.
- 22 individually designed anatomical detail meshes (keratin, bone, chitin, bruised tissue), attached to pooled animated bodies and bestiary. Nine centipede segments get a small shared detail mesh each.
- Shared authored 512×512 PBR atlas (sRGB albedo, linear normal, metallic/AO/smoothness), normal relief strengthened on existing imported shells. No per-actor material clones, added colliders, or added lights.
- Six ranged caster-specific UEM1 hostile projectile forms, pooled immutable until return, hostile red/orange colour family, optional reduced-motion-safe tapered trail, existing locked lane warning and collision radius unchanged.
- Confirmed body damage emits bounded bone/rust/ichor fragments, with pool reserve and rate limit. Organic deaths use darker blood debris. Purely cosmetic, no movement, AI, damage, loot or save changes.
- Source: `Art/Blender/NightmareDetails160.blend`, deterministic export and paint scripts. Independent resource test `python Art/Blender/verify_nightmare_detail.py`.
- Native smoke includes all 22 prewarmed species and two real caster checks. The new build requires native visual performance confirmation; geometry export is not game footage.
