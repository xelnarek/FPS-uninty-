# Campaign C42 / 1.46 dormant profile (base b4550c5)

Original independently authored Blender map geometry and profile. No gameplay
call sites, scene changes, default settings, global radius or old map edits.
Do **not** make active by merely replacing `ArenaRules.Radius`: legacy code
assumes a flat 24 m disk.

## Data contract
`Assets/Resources/CampaignC42/CampaignC42.json` is the canonical map manifest,
schema ember.campaign-map.c42.v1. Unity metres (Y up). C42M blobs are in the same
directory; loader must strictly validate each header (4-byte C42M, LE int32
vertex/index counts, vertex records x,y,z,nx,ny,nz,u,v float32, uint16 LE
indices), limits, exact length, finite vertices, index bounds and normals.
UVs are repeat coordinates in world metres; intentionally not restricted 0..1.
Winding and unit normals validated in Blender exports. Use `RecalculateTangents`
on imported render meshes. Map UVs expect repeat and canonical WetBasalt/PatinatedBronze
PBR textures **already in the repository**. No external material assets included.
Use one MeshRenderer per zone/material/active LOD, not one object per primitive.
Total high 5,908 triangles / 11,129 vertices; low 2,124 triangles / 3,433 vertices.
10 chunks per LOD, swap all material pairs coherently/LOD crossfade optional.
Actual draw call and GPU/frame-time budgets need Unity/device measurement.

Physical disk is generated separately from profile floorCollision (radius42,
160 segments, plane y0). Use nonconvex static MeshCollider for disk. Static
box colliders in manifest cover solid cores, terrace platforms, plinth/collar.
Wedge collider geometry uses center and yaw: local X [-width/2,width/2],
local Z [-length/2,length/2], bottom=-.08, top linear from 0 to rise for
highAtPositiveZ=true, else reverse. Use closed 8 vertices with 12 triangles
and outward face winding, static collider. Mesh is visual only, never attach
collision to artistic detail; all 8 ramps are 11.195° with exact terrace join.
Totems have nested base/collar/core separate conservative shapes. Colliders
max radius31.918, entire outer spawn corridor remains clear.

## Integration gates (must all be implemented before enabling)
1. Select profile only for designated new campaign run, not survival, daily,
   or existing expedition. Profile id/version separate persisted save/replay
   key. Atomically replace scene's floor mesh & collider, rim, guard visual,
   obstacle and navigation roots, then restore on mode exit/restart. Keep
   physics always guarded regardless visibility.
2. Route all existing PlayerController.Clamp/Recover/body push/dash calls to
   the run's active profile. Radius42, safe40.9. Invalid state returns clear
   hub at (0,.12,0); no naive warp onto platform. Legacy constants retain
   radius24 and guard22.9. Existing hero capsule 1.75h/.34r, stepOffset.32.
3. SpawnDirector.Position hardcodes radii 17–22.3 and returns final attempt
   even if near player. Use CampaignC42Rules.TrySpawn (bounded 48 anchors,
   r36.8, min12m player distance, footprint clearance up to2.2), reject
   occupied anchors, queue retry rather than illegal fallback. Large bosses
   need explicit footprint and spawn formations. Do not silently clamp enemy
   spawn into obstacles.
4. EnemyBase.NudgeBody clamps 23.88; Centipede clamps23; most enemies move
   transform without scene collision. Introduce profile-aware ground/nav
   routing and obstacle sweeps, including large and flying enemy logic.
   Conservative 0.5m flood grid proves *geometric bypass* for 0.8m clearance,
   not existing AI navigation. Can start with height-aware local route grid,
   reject blocked positions for all enemies, then opt into climbing ramps.
5. ObjectPool projectile SphereCast accepts only game.Arena or EnemyHitbox;
   cover otherwise does not block attacks. Extend with explicit campaign
   solid terrain registry excluding decorative meshes and gameplay triggers;
   first-hit arbitration must stop projectile at terrain before later enemy.
   Do same swept blocker check for hostile bolts and targeted/mobile aim
   visibility checks, preserving intercept order and original projectile
   pooling. Hostile bolt lifetime currently radial27m; use profile/world
   range. No need to modify fictional weapon tuning.
6. GemPickup ground y=.18 and enemy contact shadow y=.047 are flat-floor
   assumptions. Sample actual navigable floor top/ramps and avoid trapped
   drops. Shift warning circles, altar placement, portals, enemy grounding,
   event volumes, and VFX floor markers to valid sampled ground. Revalidate
   world-space skyline outside 42, original Watcher radius46 may be too
   close near arena edge: do not blindly reuse old geometry.
7. Native QA: cardinal and diagonal dashes/edge guard, recover, 48 spawn
   anchors, player capsule through both ramp directions and cover collision,
   enemy/boss no trapping, projectile and hostile bolt blocked by cover,
   pickup on ramp/terrace, all mode transitions restore stable old collider.
   Test PC Ultra/Android Low and actual GPU/FPS, no screenshot claims from
   Blender preview. Old save, score and replay should remain compatible.

## Validation
`python Art/Blender/validate_campaign_c42.py` independent binary/mathematical
tests PASS. All 17,213 traversable .5m grid cells connected with .8m clearance
treating even platforms as blocked. All anchors connect; minimum collider
distance 4.9367m, edge margin1.091904m. 1,800 player-position spawn cases
with at least one valid anchor. The first grid test discovered a narrow
passage; adjusted cover separation from 6.6 to 7.6m and reran.
`dotnet run --project Tests/CampaignC42/CampaignC42Tests.csproj` pure C# tests
ready but not executed here (no dotnet in isolated Blender cloud).
No Unity-native build, nav/physics testing or active deployment performed.

## Source and previews
`Art/Blender/build_campaign_c42.py` and `CampaignC42.blend` editable original
source. Source Blender references canonical PBR textures relative to repository,
the isolated renderer used that authorized material library via C42_MATERIAL_ROOT.
Two genuine Blender renders and a separate technical plan generated from
manifest. They are asset previews, NOT screenshots of running game. The existing
WetBasalt macro texture repeats visibly at this large scale; recommend texture
macro variation/tiling review during visual integration rather than claiming
the map has final production detail.
