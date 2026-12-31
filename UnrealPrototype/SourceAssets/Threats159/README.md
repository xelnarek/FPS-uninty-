# Original Ember Abyss enemy art, PC Unreal adaptation

Byte-identical original authored high meshes and matching texture atlases from Unity 1.59 art patch commit 7f4598748626b45f9367b704dbc7b76413d855ec. Blender 4.3.2 source scene Art/Blender/EnemyThreats159.blend, reproducible author script Art/Blender/build_enemy_threats159.py and verifier Art/Blender/verify_enemy_threats159.py in that art commit.

The independent UE branch has its own source snapshots and does not depend on Unity main or a private runtime asset. The 256px masks are transformed to linear glTF ORM (AO=G, roughness=255-A, metal=R), not reused as a false roughness map. Each source mesh has closed geometry, genuine UVs and tangent-normal input:
- BellPriest: 1,353 vertices, 2,560 triangles, a single hollow closed bell.
- Shatterling: 1,800 vertices, 936 triangles, six closed volcanic petals.
Both use 512px base-colour, 256px normal and 256px ORM. PC only here, dynamic meshes are not imported as static Nanite architecture.

The converter emits SM_BellPriest and SM_Shatterling into the existing import pipeline. They are data assets; gameplay spawning/behavior belongs to the separate gameplay patch. Native UE import/material appearance remains to be verified on the installed engine. No new Unity game changes.
