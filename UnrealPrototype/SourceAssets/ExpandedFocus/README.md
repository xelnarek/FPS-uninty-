# Original expanded magical focus art (source only)

Original Blender 4.3.2 models and procedural PBR textures. No downloaded,
licensed or generated third-party asset. Everything is static occult game art,
not a real or functioning weapon. Runtime use is a separate armory change.
- EmberCenser: pierced octagonal iron cage with visibly hollow arches, fire-cracked
  coal core, rubbed bronze collars and a four-link chain/grip.
- VoidGrimoire: closed heavy leather codex, beveled independent covers, aged
  page signatures, large brass/bone corner guards and clasps, matching raised seals on both covers and
  restrained violet inlay.
Both share one texture atlas, one material each, 1024² sRGB albedo/emission,
linear normal and Metal/AO/Smoothness packed channels. The existing exporter
converts Metal/AO/Smoothness into glTF RGB ORM. Only the coal cracks and small
seal region emit; no full-model glow. Signed original metres/pivot, finite
normals, closed edged components, nondegenerate UVs. Existing view-model
sphere fit should be used, with core orb hidden for these variants. Neither
mesh replaces any old model.

Author:
`blender -b -t 6 --python-exit-code 1 --python UnrealPrototype/Tools/author-expanded-focus.py -- --root .`
Use existing main-pack export/validator; capture actual UE runtime after
armory integration, not inferred from studio image. Full pack 25 mesh IDs /
75 bindings, existing 23 manifest rows byte-for-byte unchanged.
