# Central floor visibility: diagnostic and bounded light A/B

Native development captures from 3fd+fix1/2/3 (same arena setup) show a
nearly black center floor even in calm play at 8.9s with 0% sanity stress.
A combat frame at 25.2s during cold fog/damage has center ROI x900..1039,
y620..729 median sRGB luma code 5.62, same as the upper sky patch; the
left peripheral strip reaches 40.7 at p90. The lit arches retain real
texture. Thus neither stress/damage overlay nor weather alone accounts for
the black floor.

Source audit: 36m disk, 128 triangles, +Y glTF normals/winding, identity
pivot and 19.44 tile UV span are unchanged across the prior visual builds.
The current genuine photographic CC0 base is not darker than the old
source. ORM is deliberately matte, not fully black: current mean AO ~232,
roughness ~236, metal=0. The optional wet-stone graph is default-off.
Source and import validation prove files/roles, not GBuffer visibility.

67928f→2aff lowered key from 4.2 to 3.5 lux, changed .75→.82 fill, grade and
introduced ground haze. The unchanged six perimeter lights are now at
radius 3290cm, height 220cm with 1780cm range: even ignoring height, no
perimeter light reaches the innermost 1510cm. Two shafts aim at r2300cm.
No skylight exists. Actual lighting/material binding remains the leading
hypothesis; don't blindly lift global exposure because that harms contrast.

## Source-only proposed correction, opt-in

Launch exact same Development build with and without `-EmberFloorFill`.
One spot at (0,0,1250cm), pointing down, 4500 lumens, neutral-cool tint,
35° inner/58° outer and 2750cm attenuation range. The 58° cone projects
about 2000cm radius onto the level floor, extending past the radial
perimeter-light gap but fading well before the safety rim. It will not
eliminate all dark sectors; penumbra, incident cosine, engine attenuation
and actual material reduce the contribution. Ideal cone average solid-angle
estimate gives ~9.75 lux at the centre before attenuation (not a measured
UE value). No CastShadows, volumetric scattering, extra particle beam,
global grade/fog/exposure change, collision, nav or light registration in
RitualPracticals. Gameplay LightRatio and Mind rules remain unchanged by
this lookdev switch. This is intentionally a *visual-only* light; if the
brighter image makes existing gameplay light-risk cues misleading, reject
or tune the look rather than silently changing the rules.

Default still has 10 lights. The flag allows 11 only if actual floor
component, project material, visibility and ~36m XY bounds are confirmed.
The `EMBER FLOOR DIAGNOSTIC` log gives mesh/material path and actual
component bounds; `metadata=READY` does **not** prove drawn fragments.
`EMBER FLOOR FILL LOOKDEV ACTIVE` confirms the new spotlight exists.
If missing or incompatible, `INACTIVE` and unchanged lighting.

## Native acceptance

Use identical camera height/orientation, resolution, quality and calm
weather; capture one baseline and one flag-on frame, then compare actual
material visibility. In UE5.9 Editor/PIE use built-in View Mode > Buffer
Visualization > Base Color and World Normal, and Lighting Only (Development
debug visualization may not be available in packaged builds). If base
colour shows no floor, diagnose import/Nanite/winding/material, not light;
if World Normal is wrong, diagnose normal transform; if both are correct
but Lit remains black, inspect direct light and exposure. Do not combine
first A/B with `-EmberWetFloor`: isolate the light.

Aim for legible photographic slab seams and subtle roughness on centre floor,
not a gray luminous plane. In a calm matched crop without HUD or enemies,
compare median and p90-p10 luma spread; near-black baseline may improve
toward 12..45 code values with nonuniform material texture. These are
look-development targets, not a passed native result. Preserve dark rim,
eclipse and enemy attack contrast. Compare same render-only benchmark and
actual horde GPU/frame times with and without flag; no new shadow maps or
fog scattering, but an extra broad direct light still costs GPU work.
Use only when native A/B and regressions meet acceptance; do not make
default-on from source tests. Omit flag to restore exact old rendering.

Official UE 5.9 references: [Spot Lights](https://dev.epicgames.com/documentation/unreal-engine/spot-lights-in-unreal-engine),
[Viewport Modes](https://dev.epicgames.com/documentation/unreal-engine/viewport-modes-in-unreal-engine),
[Lighting and Effects](https://dev.epicgames.com/documentation/unreal-engine/how-to-add-lighting-and-effects-to-a-scene).
