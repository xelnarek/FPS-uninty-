# C42 Unity loader / dormant 1.46 preview

Requires previous Campaign C42 map-data package, including CampaignC42Rules.cs and
Assets/Resources/CampaignC42. Does not replace or activate any existing arena,
does not alter GameLoopManager, PlayerController, SpawnDirector or old modes.

## Explicit use
Pass actual existing PBR material references, e.g. OpenBasaltAnchor material
built by ArenaBuild for basalt and explicit canonical bronze material supplied
by the caller. The source branch had no dedicated runtime bronze anchor yet:
no claim that one exists and no silent substitution in the loader. Different,
supported shared materials can be passed for geometry-only smoke.

    bool ok = CampaignC42Preview.RunSmoke(stoneMaterial, bronzeMaterial, out string error);

The smoke runs synchronously off-map at (512,0,512), validates the complete
manifest and 20 visual blobs, creates an inactive root, builds both visual LODs
with 10 renderers per LOD sharing the two supplied materials, and builds a
separate floor physics disk (160 tris) plus 32 box/wedge colliders.
Switches both LODs and tests actual raycasts:
- flat disk at hub
- all 8 ramps, two sample positions each, y interpolation and angle
- 4 terrace top heights
- 8 cover side rays
- no visual Collider, no Renderer on collision root, constant terrain
- no physics hit on disabled root

The root becomes active only during that explicit smoke. Finally it is
disabled immediately, Physics.SyncTransforms is called, and owned meshes and
root are destroyed. In play mode destruction itself is deferred by Unity
until end of frame, but collision/render state is already off. No asset
material is modified or destroyed. Failed/partial creation also disposes.

For manual isolated preview, use TryBuildInactive(stone,bronze,lod,out preview,
out error), optionally change SetVisualLod(0/1) while inactive; use
DisposeInactive() when finished. Do not activate in survival/campaign yet.
Actual mode integration still requires previous C42 contract (profile-aware
movement, spawn, nav, terrain blockers and ground sampling).

## Validation
Console:
`dotnet run --project Tests/CampaignC42Loader/CampaignC42LoaderTests.csproj`
includes pure manifest/C42M code and attempts valid decode of all 20 real blobs,
then rejects wrong header, truncated bytes, wrong counts, NaN vertices, index
overflow, degenerate/wrong winding, and unsafe manifests. Python validation of
same authentic asset data also provided in prior transfer. The cloud executor
has no dotnet/Unity runtime, so native physics/Unity compile must be run during
integration. No build or gameplay verification is asserted.

Risk notes: JsonUtility does not support jagged arrays, so this manifest subset
intentionally omits fixedAnchors/bounds (independent validation verifies binary
bounds, derives fixed anchors via C42Rules). No arbitrary resource paths:
exact chunk names/zone/material/LOD combinations and budgets are enforced.
Mesh collider generation is separate from uploaded non-readable visual mesh.
Native shader and correct materials remain caller responsibility.
