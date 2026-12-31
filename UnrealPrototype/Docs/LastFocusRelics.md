# Lance and DarkCrossbow — original Gothic FPP art
The remaining two older visible focus meshes are replaced only in the Unreal source pipeline. Their original `SM_Lance` / `SM_DarkCrossbow` identities, signed bounds/centres and single material primitive are preserved. No changes to the first person V3 fit, camera/aim, collisions, animations or actual spell gameplay. Models are static nonfunctional fantasy props.

| Mesh | Previous triangles | Authored triangles | Export vertices | Closed components |
|--|--:|--:|--:|--:|
| Lance | 1,096 | 12,744 | 7,643 | 27 |
| DarkCrossbow | 1,616 | 12,140 | 7,276 | 25 |

The Lance is an elongated dark iron relic with ornate bronze collars, pointed ivory scrolls and a dark malachite center. The crossbow is a stylized paired-wing occult focus with decorative bone ribs and polished malachite stones. Neither has a working physical mechanism. New 1024² original malachite albedo; identical normal/ORM channels reuse the prior FocusRelics maps instead of duplicating them. Lance retains three material bindings (base/normal/ORM), DarkCrossbow retains two (base/normal) and the existing constant factors .46/.41. The main pack remains 23 meshes, 67 bindings, and all 21 unrelated mesh manifest records are exactly unchanged.

Blender source `SourceAssets/LastFocus/LastFocus.blend`, author script `Tools/author-last-focus.py`. Export RCW1 geometry as metres with identity node/pivot. Reproducible through Blender 4.3.2 and normal project exporter; shared prior source maps must be present. `preview-last-focus.py` imports the old and new exact glTF into Blender with matching framing and lighting. It is not in-game footage. Require native clean staging, actual material binding, signed facing, visible compact FPP layout and original spell smoke in UE 5.9 before release. No change to benchmark behavior.
