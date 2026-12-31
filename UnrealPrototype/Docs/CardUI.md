# Card and menu UI refresh
Base: UI blob 99526e6e522a3f7188e3016d6b09673cadcb1001 from the validated
video settings candidate ea2cd465 and remote 2aff6a6. No input, save or
gameplay changes. No change to menu hit geometry, video settings/confirm.

* Bone/blood/patina palette, blood selection edge, patina action hints.
* Main menu labels plus short secondary explanations, open view of live world.
* Four calling cards display real fresh-trial health, damage power, dodge
  cooldown, healing and identity. Six gifts have unique glyphs, actual read-only
  trial-copy before and after values, owned rank and next rank. No fake cost:
  choosing one means other two offers disappear; no permanent unlock implied.
* Compact HUD with reserved panel area below 20% (15.27% worst case) and
  weapon count, real current per-projectile power and firing interval.
  Transient damage cue remains, with less opaque red screen flash.
* Uses localized FText keys for new descriptions and fixed labels, not a new
  string-table asset or a full retrofit of all pre-existing UI labels.
* Existing keyboard/mouse actions, settings, AA/HDR, video mode, countdown
  and confirmation placement retained.

Native visual acceptance: capture Main, Calling all four cards, Draft with
all six possible offerings, Talents, Pause, Results, Settings, VideoConfirm;
test 1280x720, 1920x1080 and 2560x1080, verify that every selected state is
obvious via mouse and keyboard, all Polish glyphs are readable, no label
clipping or overlap, and combat HUD does not occlude focus or incoming enemies.
No UE native build from this source-only candidate.

## Gameplay HUD & gift draft (source-only refinement)
The running HUD now draws shadowed, height/width-fitted labels directly over the
live scene. No large opaque gameplay boxes. Only the two narrow life/experience
meter tracks are filled (0.193% of the 960×540 logical viewport). The reserved
whole-label footprint is bounded at 12.46% for ordinary play and 16.31% with
all optional Ritual/forecast states, including the actual key hints. The
directional attack cue, hit marker, mind, Bell, ritual, weapon and hound state
remain. Damage flash is a separate transient full-screen effect, not counted
as HUD background. Weapon stats reflect the actual current projectile damage
with Ritual cast multiplier and actual form-dependent firing interval.

Gift draft is separate from unchanged class selection. Six distinct glyphs and
category accents, two labeled columns with the current/after actual gameplay
values, rank before/after, effect description, concrete side information and
a focused acceptance action. One of three free draft choices; the other two
are forfeited. No unsupported currency or invented tradeoff. The Talon metric
reflects the current form, combo/riposte and Ritual cast modifier, not a
permanent stat; Haste shows actual current weapon delay. Pure tests cover
every real draft hitbox at four viewports, all label/meter regions, and 360
actual form/class/rank/gift previews. Native review still required for Polish
font shaping/contrast under bright and dark scenes.
