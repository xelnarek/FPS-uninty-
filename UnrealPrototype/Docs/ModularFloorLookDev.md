# Modular abyss floor (Part 3, source-only opt-in)

**Baseline audited:** commit `63f44984b7e3b308f4e2f2a5df45ee2fb2a1b94a`; `Tools/export-assets.mjs` emits 128 triangles around a *36-metre radius* (72 m diameter), with glTF Y-up, +Y normals, UV span 19.44. `EmberArena.cpp` creates a separate cylinder at world Z=-26cm, with scale (72,72,.5) and unchanged collision and safety r=34.9m; visual floor at (0,0,+1cm), no collision. The optional `-EmberWetFloor` material is independent. The prior centre-floor fill had no demonstrated causal correction. This asset is a proposed visual-only alternative, not a diagnosis or claim of corrected dark pixels.

## What the Blender source changes (no runtime edit)

A single opaque continuous substrate occupies the exact 128-segment original radius. All tessellated pavers, fractures and inset bronze/rivet surfaces stay at or below local Z=0m (world Z<=+1cm). Grout gaps reveal the recessed opaque substrate; they never become walkable holes. Different-sized staggered wedges, subdivided fracture pavers and four copper bands with solid dark inset marks make the floor easier to read spatially. A single packed 2K atlas supplies original dark/cool basalt with high-pass grain from the existing CC0 photographic stone, wet basalt, oxidised bronze and matte grout; no new external assets; no emissive or translucent floor plane, no extra lights. The three baked PBR textures are BaseColor (sRGB), ORM (linear R AO/G roughness/B metal), and normal OpenGL (+Y). Normal strength .75. Blender source authored in metres; glTF standard metres and +Y up, UE scale 100cm/m. Do not flip the green channel twice.

## Reproduction

Run `blender -b --python Tools/author-modular-floor.py -- <isolated-output-dir>`. The generator emits original GLB, packed .blend, textures, validation JSON and three representative studio renders. Art output is supplied separately; the generated binary files do not need to enter Git until native import is verified. Existing catalogue/import files are untouched.

## First native lookdev in *separate* development copy

1. Import the GLB to `/Game/Ember/LookDev/ModularFloor/`, not the original `/Game/Ember` asset path. Use Interchange static mesh glTF, no generated collision, import as static mesh. Inspect actual LOD0 section material, BaseColor sRGB, normal as TC_NORMALMAP/non-sRGB, ORM linear TC_MASKS; verify all three roles. Verify 7200cm outer diameter; bounds XY approximately +/-3600cm, highest Z=0 local. Never replace the separate gameplay collision cylinder, safety radius, foundation, or navigation. Confirm material is opaque and single-sided. Initial Nanite off and then an isolated Nanite-on A/B, rather than assuming either path works. Preserve source GLB and original imported material.
2. In an isolated test map or temporary development-only lookdev hook, hide (do not delete) the original visual floor only; position new static mesh at (0,0,+1cm), scale1 and identity rotation; disable collision and overlaps. Do not put both visible at the same Z. Keep original floor and wet floor available as independent fallback. Do not apply `-EmberWetFloor` to this different atlas UV layout or combine optional centre floor fill first.
3. Compare original and candidate at identical camera, exposure, fog, quality and calm sanity. Actual Lit, Base Color, World Normal, Scene Depth; Nanite on/off. If BaseColor has no floor, inspect winding/material/geometry or render path, not lights; if normals wrong inspect tangent conversion. If depth shows no floor inspect bounds/culling/import. If GBuffer correct but Lit black, diagnose actual lighting/exposure. The source preview is *Blender studio*, not Unreal validation.
4. Capture matching central and peripheral ROI, silhouette readability, low/high presets, same horde and frame time. Reject on missing floor, visible edge holes, shimmer, clipping, distracting bright rings, or unacceptable CPU/GPU regression. Only after passing native QA add an explicit flag and packaged variant, preserving default original until separately approved.

## Implemented opt-in source path (not yet run in native UE)

The separately verified final art pack is `Ember-Modular-Floor-LookDev-final.zip`
(SHA256 `8cbd418ea8acaf375ec92fa7218c26c0fe21535b51695a1c9a42486e16119d7e`).
It includes a packed .blend, exact GLB and three original atlas maps.
Only the reproducible author/validator scripts are tracked: the 21,980,236-byte
GLB already embeds the three atlas textures, so avoid adding the 62 MB ZIP,
duplicate unpacked textures or preview renders to the repo. In a separate
native worktree, after the normal Export/asset staging, copy the exact file
`ModularFloor/SM_AbyssFloor_Modular_LookDev.glb` from the pack into
`UnrealPrototype/GeneratedImport/Optional/SM_AbyssFloor_Modular_LookDev.glb`.
This directory is ignored by Git. It must have SHA256
`5279518ebd398214c51a1fc679e8ab8bb822777a550b016e0cb56395ceca2433`.
No download at import time. With the verified art pack downloaded locally from
its delivered Library attachment, in PowerShell from the UnrealPrototype root:

```powershell
$zip = 'D:\path\Ember-Modular-Floor-LookDev-final.zip' # choose actual local file
if ((Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant() -ne '8cbd418ea8acaf375ec92fa7218c26c0fe21535b51695a1c9a42486e16119d7e') { throw 'Wrong art pack' }
$unpack = Join-Path $env:TEMP ('EmberFloor-' + [guid]::NewGuid().ToString())
Expand-Archive -LiteralPath $zip -DestinationPath $unpack
New-Item -ItemType Directory -Force GeneratedImport/Optional | Out-Null
$glb = Join-Path $unpack 'ModularFloor/SM_AbyssFloor_Modular_LookDev.glb'
if ((Get-FileHash $glb -Algorithm SHA256).Hash.ToLowerInvariant() -ne '5279518ebd398214c51a1fc679e8ab8bb822777a550b016e0cb56395ceca2433') { throw 'Wrong GLB' }
Copy-Item -LiteralPath $glb -Destination GeneratedImport/Optional/
$env:EMBER_MODULAR_FLOOR='1'
```

The installer emits explicit IMPORT REQUIRED if the staged GLB is missing;
wrong byte count or SHA fails before any optional import. A reproducible Blender generation may be
compared independently, but only the exact validated binary is accepted by
this importer revision; different binary output requires re-approval.

Set `$env:EMBER_MODULAR_FLOOR='1'` only for the optional editor Import stage.
The ordinary catalogue imports and verifies first. The installer uses a
separate `/Game/Ember/LookDev/ModularFloor/Import` folder, imports one
static mesh, renames it to
`/Game/Ember/LookDev/ModularFloor/SM_ModularAbyssFloor`, verifies actual
signed local bounds and bound BC/N/ORM import roles, saves texture color
space/compression and material usage permutations using the existing
validator. Stale/partial content fails instead of deletion or replacement.
The default Nanite setting is inherited from the verified original floor;
set `$env:EMBER_MODULAR_FLOOR_NANITE='0'` for a **separate clean generated-content copy**
to test non-Nanite floor without changing other assets. A different existing
Nanite revision is rejected, not silently switched. Clear environment
variables after import. A native GBuffer Normal comparison is still mandatory.

Run the game with `-EmberModularFloor` to replace the existing single visual
floor component after validating exact asset path, signed mesh and component
bounds, actual material slot, opaque/single-sided material and no collision.
The world visual stays at Z=+1cm; missing, incompatible or failed assignment
retains dry. `-EmberWetFloor` alone still selects existing wet material;
both flags together explicitly warn and retain dry. No flags uses baseline,
even if the modular asset was imported/cooked. The original collider is
unchanged. All optional assets are already under the existing always-cook
path `/Game/Ember`; no change to default map or render settings.

NativeQA optional flag `-ModularFloorSmoke Dry|Modular|Conflict` (default
None) applies to Smoke and VerifyPackage. Modular case requires actual
imported mesh; the dry/default and conflict cases require actual dry
mesh and material. Runtime test exercises actual missing and invalid
candidate rejection on the same component, actual mesh/material assignment,
component transform/signed bounds, and real Visibility traces at center
and radius 34m that must hit the independent original collider at Z=-1cm.
Require `EMBER NATIVE MODULAR FLOOR PASS: modular actual mesh/material`
or `... dry actual mesh/material` matching the requested case. Conflict
also requires explicit warning. Generic successful smoke alone is not
evidence of modular activation. A request with missing asset logs INACTIVE
and the modular-specific smoke fails; ordinary gameplay falls back dry.
Do all three cases on uncooked and packaged Development candidate before
visual QA. The native marker is a prepared test, **not run by source QA**.

Source tests: `python -m unittest discover -s Tests -p test_modular_floor_import.py -v`,
plus C++20 `Tests/ModularFloorRulesTests.cpp`. If GLB is not staged the
exact-art case explicitly skips and cannot count as native evidence.
