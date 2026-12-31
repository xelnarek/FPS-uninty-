# Optional grimdark color target (native visual A/B pending)
Source baseline: 2a33d69, no gameplay or renderer migration. Pass
`-EmberGrimLook` at process startup to select the candidate; without it the
existing grade and light colours are unchanged. This is a lookdev comparison,
not a new settings menu preset or a measured performance upgrade.

* Exposure bias +0.12 → +0.04 EV, bloom 0.30 → 0.18, threshold 1.25 → 1.65.
  Selective shadow violet, patinated midtones, ivory/ember highlights; higher
  global saturation without turning the shadows or specular highlights neon.
  No black clipping (0), restrained film curve and no postprocessing toggles.
* Existing warm/cold practicals and shafts recolored; cold hues favor muted
  patina and the unshadowed backfill a subdued purple. Existing luminaires'
  intensities, ranges, positions, shadows, fog density and volume are
  **unchanged**, particularly the six RitualMind light-ratio sources.
* Existing black-sun Fresnel material receives one runtime material instance
  with copper rim parameter (6.5, 1.65, .38 instead of 19, 3.1, .45);
  no material asset overwrite. World ash radiance peak red capped at 4.8
  instead of 10.1. No projectile/enemy telegraph colors are modified.
* Weather's original snapshot/reset and Vignette stress/reset logic remain
  intact. High/Ultra rendering choices, AA/HDR, player settings, light
  count and actor behavior are unchanged. The separate `-EmberFloorFill`
  experimental spotlight is neither enabled nor modified.

Native acceptance: repeat the same menu, fixed horizontal view, downward angle,
enemy encounter and visible red/blue attack telegraphs at identical 1920×1080
High and Ultra with the same weather seed; compare with/without this flag in
separate processes. Do not combine with the floor spotlight experiment. Confirm
cold/warm separation, material midtone readability, no clipped broad whites,
no color-cue confusion, and that weather/reset/quality preserve chosen grade.
If the horizontal floor remains black, investigate material/winding/lighting
before claiming this pass fixed it; an artistic colour grade cannot recover
missing floor pixels. Real gameplay screenshots and GPU timings are pending.

Portable LightingTests checks finite bounds, luma-proximity for all existing
light spectra, clamped ash for invalid/extreme inputs, fixed baseline light
lumens and density, no global overexposure, and a bounded eclipse rim.
Official engine color/grading fields:
https://dev.epicgames.com/documentation/unreal-engine/color-grading-and-the-filmic-tonemapper-in-unreal-engine
