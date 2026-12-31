# Original gothic threat models, Blender 4.3.2

An independent PC/Unreal art upgrade of the prior Threats159 meshes. They remain
archived byte-for-byte, with the original 1.59 provenance. The two new models are
authored by UnrealPrototype/Tools/author-threats-detail.py, deriving the closed
mesh-building, UV and export helpers from our earlier author-organic-threats.py.
No external art, no AI/physics/collision changes, no change to enemy IDs 3/4.

* Bell Priest: fluted hollow cast bronze bell, ivory ribs and bands, curved crown,
  three trailing textile pendants and physical clapper. 7,580 exported vertices,
  12,884 triangles, 27 closed components.
* Shatterling: six pairs of tapering curved volcanic shards, fossil bone spurs,
  central fossil core and copper inclusions. 4,605 vertices / 7,400 triangles,
  23 closed components. Both retain identical previous world bounding boxes,
  mesh origin and metre-to-centimetre glTF import convention.

Original UV atlas colour 1024 JPG, tangent normal 512 PNG and packed RGBA8
512 PNG (metal R, AO G, smoothness A); exporter converts the latter to glTF
linear ORM. Each model is one opaque material and one mesh. No emissive map.
Even 48 Bell Priests total only 618,432 triangles (below existing Oracle's
750,528 maximum theoretical), before effects. This is a geometry budget, not
an FPS measurement. No runtime LOD/Nanite behavior or collision is changed.

The studio preview is actual Blender Cycles, not an Unreal gameplay screenshot.
Native import/render frame-time and silhouette/hit-zone inspection are pending.
