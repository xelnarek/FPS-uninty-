# Open Abyss: dark atmosphere pass

This work changes only presentation in the open arena. The existing Cathedral/menu/prologue, movement limits, guard, safety radius, danger telegraphs, player lamp, enemy/projectile materials, HDR/SDR targets and mobile quality logic are preserved.

## Why it was bright

The open floor retained 72% of the original albedo and 62% of its emission. The medium darkness mode retained 60% of the directional key and 78% of the blue directional rim. Exponential fog still transmitted about 37% of a surface at 16 metres in MGŁA; the old bright cyan transparent curtain did not solve this. The post grade also added blue directly to dark tones. A merely darker sky shader could not fix the visible floor.

## Changes

The open floor now retains the existing color/normal texture inputs but has a neutral charcoal tint, matte highlights, no emission and deeply subdued internal markings. The playable rim at the existing `MobileAssistRules.SafeRadius` retains its bright warm surface and emission. Open directional and ambient lighting decrease separately from Cathedral lighting. The open horizon uses the same scene fog color as distant opaque geometry, without a visible luminous horizon band. A single built-in `Exp2` fog mode reuses existing scene rendering and eliminates the old open-arena two-tap transparent curtain. The cinematic grade darkens low-energy pixels only in Open Abyss, leaving intense highlights intact. No additional shader pass, depth capture, texture sampler, light, mesh or runtime allocation was added.

### Analytical distance transmission (0 pressure)

| Preset | 3 m | 8 m | 12 m | 16 m | 24 m |
|---|---:|---:|---:|---:|---:|
| Brighter | 98.2% | 87.8% | 74.7% | 59.5% | 31.1% |
| MGŁA | 89.3% | 44.8% | 16.4% | 4.0% | 0.073% |
| OTCHŁAŃ | 84.5% | 30.1% | 6.7% | 0.82% | 0.002% |

These are modeled fog transmission estimates, not measured display luminance or Android FPS. Unity's built-in fog uses view-space depth. Under maximum pressure near 3m still retains over 80% in the darkest preset. The brighter preset still retains over 30% at arena radius. HDR remains independently configurable.

## Tests

- C# rules test: monotonic transmission over distance and presets, pressure bounds, NaN handling, clear-preset long range, maximum-pressure 3m/8m threat readability, independent rim and key lighting, staged shadow grade.
- Existing real arena fixture now verifies fog mode/density/color, actual directional light intensities, sky and grade uniforms, absence of the old transparent curtain, matte/non-emissive Stone material, and restored Cathedral lighting. Existing geometry/collider validation and movement tests continue unchanged.
- Native capture recommendation: same pose and camera rotation, all three darkness presets; one armed enemy at 3m and 8m, projectile and warning; same preset at the playable edge with guard visuals hidden. Capture HDR enabled and disabled, 2308×1038 mobile phone at native resolution in landscape. Compare upper background and distant-floor sample regions, excluding UI; verify no visible skyline, close-enemy silhouette and warm rim readable, no change to touch layout or frame-time stability. Existing `57–60-open-arena` captures cover four cardinal headings at current darkness preset. Menu and Cathedral captures are retained for regression.

No native Unity build or Android test was run in the isolated authoring environment; image and device performance validation is required before merge/release.
