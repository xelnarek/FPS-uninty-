# Arena lighting pass (67928f6)
The project already uses software Lumen, VSM, Nanite and TSR; this pass does not
claim to add these systems or hardware ray tracing.

* Existing six practicals: 5200 lm amber, 3100 lm neutral steel, radius 1780 cm.
  Previous 7400 lm saturated blue/amber pools washed out local materials.
* Existing key/fill: 3.5/0.82; key still casts shadows and has priority 1, fill
  priority 0. No extra directional light. Two new 5700 lm arch spot cones,
  3100 cm radius, 9/17-degree angles, no shadow maps, volumetric scattering .65.
* Height fog uses a lighter main layer and a denser steep second ground layer;
  near clear range 220 cm and volumetric distance 7400 cm, no full-screen haze
  overlay. Ground fog is not a custom volume or particle effect.
* Camera: ACES film controls, exposure +0.12 EV, bloom 0.30 with 1.25 threshold,
  lower saturation, neutral/cool graded shadows and softer highlight rolloff.
  Existing vignette/psychology FX still use the same camera. Output is SDR
  filmic unless the display pipeline independently enables HDR.
* Ash remains instanced and its peak emission is reduced. Texture anisotropy
  High 8x / Ultra 16x, High local VSM bias relaxed by one level; existing High
  reflection/GI/fog budgets and 100% TSR history preserved. No extra dynamic
  resolution or frame-cap changes.

Native visual acceptance (not a claim of passing):
1. At same camera, 1920x1080 and 100% rendering, capture baseline and candidate
   with High; compare grey stone texture/grout, eye and relic highlights,
   silhouette and enemy separation at 5/15/30 m, and far silhouette in fog.
   No persistent blue fog veil or blown-out weapon bloom, no lost hit cues.
2. Repeat around all directions including arches, not one promotional angle;
   confirm two actual shafts are present and shadows do not lie about geometry.
3. Force Low/High/Ultra, verify preset remains applied across retry and menu.
   Check logs for unknown CVars, no additional directional light warning.
4. Existing Development native smoke: intro, menu freeze, pause, projectile,
   retry, boundary and directional light priorities; optional renderer capture
   should confirm six point + two spot + two directional lights.
5. Native 1080p combat benchmark: compare p50/p95 frame time and VRAM against
   67928f6 on 6 GiB RTX 2060; if High regresses by >10% disable/reduce shaft
   volume contribution or revert new local layer before considering Ultra.
   Do not infer frame rate from source or compile.
