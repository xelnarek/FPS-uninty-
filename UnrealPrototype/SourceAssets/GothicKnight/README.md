# Gothic Knight – Hollow Penitent

Original Ember Abyss enemy, Blender 4.3.2 procedural sculpt, no external
assets or copyrighted game meshes. Replaces the overly rounded Knight with a
closed angular iron silhouette, asymmetrical horned skull, dark visor with
small bone fangs, exposed rib frame, articulated-looking hooked gauntlets,
sharpened greaves and fractured spine. No primitive ellipsoid/sphere body or
large decorative glowing eye/disc. Retains the exact signed source envelope,
original pivot, existing static mesh ID `SM_Knight` and ordinary collision/AI.
The model is rigid, not a skeletal rig.

The 14,958-triangle prior model is now 12,344 triangles / 8,632 export vertices
(73 individually closed manifold components, 18,516 welded edges, nondegenerate
UVs and outward winding). Albedo remains original 1024², tangent-space normal
and linear packed metal/AO/smoothness remain original 512²; the dark iron/bone
albedo is regraded, no emissive texture. `GothicKnight.blend` retains the source
model and packed materials. Original Unity source assets untouched.

Runtime Knight-only presentation: the weakpoint's existing query sphere and
positions are unchanged, but its independently tinted marker scales to at
most ~15.8 cm wide / 5 cm tall at the existing 18 cm collision radius. Pursuit
idle decorative spheres are hidden only for Knight; all attack tell, strike,
hit and death marks use the original style and timing. No hit, collision,
movement, archetype, health, warning radius or AI stats changed.

Reproduction/verification:
```
blender -b -t 6 --python UnrealPrototype/Tools/author-gothic-knight.py -- --root . --preview Knight.png
node UnrealPrototype/Tools/export-assets.mjs .
node UnrealPrototype/Tools/validate-assets.mjs .
node UnrealPrototype/Tools/test-orm.mjs
node UnrealPrototype/Tools/validate-assets.mjs --staged
```
Use clean generated import for Unreal; regenerate content assets and perform
native playtest. New actual spawned-actor smoke assertion checks separate
marker/readback and unchanged query zone; still requires a native UE run.
At 48 all-Knight instances worst-case geometry drops from 717,984 to 592,512
triangles before culling; real in-game performance is not claimed by this
Blender/source stage.
