# Original segmented centipede and Nightmare Colossus (Unreal PC)

Original sculpted procedural Blender 4.3.2 models and texture atlas, no downloaded meshes/textures, no protected game art. Source generators and packed .blend included. New meshes add source/import availability only; gameplay activation is a separate patch and requires successful native import and tests.

**Signed metric contract**, Blender author coordinates X=lateral, -Y=forward, Z=up, same convention as original organic threat pipeline. RCW1 float32 source rather than UEM1 signed 16-bit permits full 4m height without quantization overflow. The project's UE conversion aligns authored forward to actor +X.

| Registered ID | UE X,Y,Z (cm) bounds | Actual max horizontal radius | Vertex / triangle / components |
|--|--|--|--|
| SM_CentipedeHead | ±40, ±40, ±32 | 40.692 cm | 3408 / 5392 / 21 |
| SM_CentipedeSegment | ±38, ±35, ±26 | 42.618 cm | 1505 / 2384 / 9 |
| SM_NightmareColossus | ±94, ±94, 0..400 | 94.030 cm | 14793 / 23976 / 71 |

Head and body are local-center pivots; colossus feet at local Z=0, root offset -200cm from 4m capsule center. Straight 82cm segment spacing leaves head/body gap ≥4cm and body/body gap 6cm. Existing simulation radius/height is not modified. Body scutes broadened at articulations to avoid disconnected pebble impression without violating bounds. Curved chain proof uses exactly eight actual linked mesh instances separated by 82cm. One head uses five thousand triangles; eight segment instances use 19,072 total shared-mesh triangles; full chain 24,464, maximum two chains 48,928, one giant 23,976. No claim measured RTX2060 performance, actual UE instancing or animated limbs in this source-only stage.

Three model identities share one 2048px sRGB base, 1024px tangent normal and 1024px packed linear source map R=metallic/G=AO/A=smoothness, existing glTF converter maps to ORM. Single material per mesh, no glow, no auxiliary lights or Nanite on dynamic models. Native importer persists ISM material usage for all imports; no game code edited here.

Reproducible: `blender -b -t 6 --python-exit-code 1 --python UnrealPrototype/Tools/author-segmented-nightmares.py -- --root .`, then exporter and full/staged validators. Independent tests ensure exact asset hashes, actual radius, positive volume, welded closed components, loop UVs, no degeneracy, signed pivot and bounds, full material roles. Actual Blender studio proof from .blend uses `Tools/preview-segmented-nightmares.py`; it is not UE gameplay evidence.

Native runtime worker must verify actual asset paths/scale and source binding, capsule grounding, chain tracking and no segment overlap across tight turns. Runtime requires explicit authored meshes to load; no fallback activation.
