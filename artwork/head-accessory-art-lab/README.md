# Recolorable hair and head accessories in OrionisArtLab

Open the existing **GameActions** scene and press Play. In **Try character parts /
colors**, use **Head** for accessory slots, then **Colors** for hair/beard color.
No new top-level tabs were added.

## Manual Accessory Fit Lab

Open **Orionis → Art → Accessory Fit Lab**, or use **Open accessory fitting lab**
under Head accessories in the Personnel window. Select a reference head and an
accessory. Use the move, rotate and scale gizmos or the numeric fields. Position
uses meters, rotation uses degrees, and the move buttons use the selected step
in millimeters. **Uniform size** changes all scale axes together.

Right-drag or Alt-drag orbits, middle-drag pans, and the wheel zooms. Front, back,
left, right, top and three-quarter presets provide consistent orthographic views.
W, E and R select move, rotate and scale. Ctrl+Z restores previous adjustments.
Show head/body and wireframe controls help inspect contact surfaces.

**Use automatic starting fit** begins with the current fitted placement. Clear
it to position the raw accessory yourself. **Reset adjustment** clears the manual
offset, rotation and scale. **Reload saved** reloads the selected saved fit.

Choose **This head + accessory** for a head-specific fit, or **Accessory on all
heads** for a shared default. A head-specific fit takes precedence. **Save fit**
updates both character-lab catalogs and refreshes Personnel and GameActions.
The window warns before switching away from unsaved changes.

Manual records live in `manual-fits.json`, separate from generated
`fit-adjustments.json`. The normal catalog builders combine both sources, so
regenerating automatic fits retains manual work. Saves use atomic replacement,
per-record stale-write checks and a file lock. The existing Personnel Save flow
can stage the reviewed catalogs/runtime into the game.

Four focused checks in `manual-lab/checks.json` cover saving/reloading, per-head
precedence, stale-write rejection, preview transform agreement and raw mode.

## November 7 viewer and shared fit pass

Drag inside the character viewer to rotate and tilt. Scroll there to zoom.
**Focus head** centers a close inspection on the selected animated head.
**Reset view** restores the full-character framing. Side panels retain their
own scrolling and sliders.

The existing **Colors** tab now includes **Equipment and headwear paint** for
active props with region masks. Choose a prop and use Orange, Blue, Green or
White, or type a custom hex value. Accent trim is available for supported items.
**Original prop colors** clears the local replacement. These preview choices
last for the session. **Open saved prop colors** opens the existing persistent
color tool. Restore profession appearance clears the local choices.

The limited fit review covers sunglasses, bob hair, bun hair, single-ear headset
and combat helmet on a native plain head and Generated Head 19. Common slot
corrections then propagate to related accessories through
`unity/tools/fit-head-accessories.mjs`. Both character lab catalogs use the same
32 item fits and 175 generated-head slot adapters. The remaining items received
the corrections without individual visual inspection. Meshy's asymmetrical
fringes and temple shapes still affect the result on some faces.

The comparison images and four focused runtime checks are in `viewer-pass/`.

## November 9 Personnel calibration

The Personnel preview now composes head adaptation, a shared slot transform and
the individual accessory transform. The sensor helmet calibrates an18-degree yaw
correction for helmets and headbands. Hair pitch/depth and eyewear centering use
their own slot corrections. The source fit data contains32 item records,175 head
adapters and six slot records.

The limited review uses Female Head01 with bun, bob, ponytail, close crop,
rectangular glasses, sensor helmet, medical headlamp and scientific sensor
headset. Related pieces inherit these corrections. Images are in
`personnel-fit-2026-11-09/after-0.png` and `after-1.png`. Meshy fringe asymmetry and
cap/undercut shapes remain part of the individual designs.

All nine native Toon Soldiers body meshes now identify hand regions separately.
The native hand-atlas mask excludes warm-lit glove fabric and selects tan
exposed fingers/knuckles. The shader preserves original black glove fabric when
skin and clothing colors change. Four representative body checks compare original
colors against cyan skin and magenta clothing; protected glove pixels differ by
at most1/255. See `personnel-fit-2026-11-09/glove-review.png` and `glove-checks.json`.

## Refined positioning and original hair recipes

All32 accessories now have authored position/scale adjustments, with separate
scalp, eye and jaw pivots. Twenty-five generated heads have175 additional slot-specific
envelope adjustments. The shared fitting helper is used by the session viewer,
personnel preview and staged game presentation. Original mesh vertices, UVs,
textures and rigs are unchanged; the fits are nested transforms on instances.
Data: `fit-adjustments.json`; reproducible preparation:
`node unity/tools/fit-head-accessories.mjs` after `export-accessory-fit`.

All54 personnel preload hair style and shared hair/beard color from the original
`personnel-presentation.json` recipes. `character-model-bindings.json#/hairStyles`
is the shared style-to-model mapping. **Use original hairstyle and hair color**
resets those two fields for the selected person; Restore default uses them too.
`source-hair/` archives before-data, mappings and preservation checks. Other
appearance fields and10 NPC overrides remain unchanged. NPCs have no authored
hair recipe in the current data. Receding maps to the supplied close-cropped
variant; Meshy did not produce a distinct receding hairline.

Saved previews also recolor painted native scalp hair/sideburns to match the
chosen tone, using a derived mask on owned materials. Source atlases stay intact.

The requested eight-item review is [here](fit-review-contact.png). Remaining
shell/strap geometry defects and the detached microphone are not repaired by
position changes. Original head variants can contain fixed hats/glasses that
overlap added hair; **Use plain native head** is an explicit UI option, not an
automatic reassignment or exclusion rule.

## Screenshot-directed fit pass (October30)

The ten reported pieces have individual position/rotation/scale refinements:
ponytail and bun centering; swept, braid, bob and close-crop scalp/ear placement;
rectangular and round nose bridges; short/full beard cheek and chin contact.
Both catalogs use the same authored transforms. The other22 item fits and all63
head/slot adapters remain unchanged. No source/purchased mesh, UV, material,
texture, rig, saved appearance choice, source hair recipe or profile picture is
modified by this pass.

[Hair review](reported-after-hair.png) and [eyewear/beard review](reported-after-face.png)
show exactly those ten screenshot cases, from front, both sides and top, with a
neutral gray diagnostic hair/beard color. This diagnostic color is not saved.
The native head's painted scalp/sideburns are visible in that color as well.
`reported-fit-review.json` records the selected parts/heads and verifies that
canonical appearance data remains unchanged during rendering. Regenerate with
`node unity/tools/art-lab.mjs review-reported-fits`, then
`python artwork/head-accessory-art-lab/scripts/compose_reported_fits.py`.
The before contact sheets retain the initial front/side/top views.

These are fitted instance transforms, not shell topology repairs. Meshy's uneven
hair boundaries and beard openings still impose limits across different faces.
The following portrait sample pass uses these refreshed fits; bulk replacement remains pending.

## Model-based portrait previews

[Four current saved-look portrait samples](portrait-review-contact.png) use the
refreshed accessory fits and the personnel tool's **Capture standard portrait**
preset: fixed25-degree level view, charcoal background, neutral preview lights
and head/shoulder framing with bun/headgear clearance. The four PNG checks pass;
complete saved-look snapshots and camera settings are in `portrait-review.json`.
Existing assigned, captured and imported pictures are not replaced. Portraits
now force helm off on a copy, using the configured bare-head counterpart for
bundled native equipment. Brett's cap/bob overlap is removed in the samples;
stored equipment is retained. Female neck tint-mask patches still need cleanup
before bulk assignment. See the personnel guide for helmetState/bareHead.

Generate review-only portraits with
`node unity/tools/art-lab.mjs portrait-accessory-review`. This renders current
saved appearances and never updates profile-picture assignments.

The32 processed accessories are available in seven independent slots: Hair,
Eyewear, Facial hair, Headgear, Comms, Face gear and Headband. Each has **None**;
**Remove all head accessories** clears all slots. Choices survive head/body,
action and equipment changes. **Restore profession appearance** or selecting a
profession removes the accessories and restores original hair colors. Choices
are session experiments, not saved personnel/profile assignments.

**Personnel/NPC saving is now available in the separate Configure personnel and
NPCs window.** Its Appearance panel saves the same seven slots and hair/beard
color through the existing Save flow. This GameActions panel remains session-only.
See [the personnel guide](../personnel-configuration/README.md). No existing
profile is automatically assigned an accessory; provisional fit labels remain.

**Colors → Hair and facial-hair color** offers Black, Brown, Auburn, Blond,
Silver and White plus RGB sliders and an original-texture reset. Hair and facial
hair share this control. A separate atlas mask protects bands/ties; the shader
replaces brown chroma while retaining painted shading. Eyewear, headgear, skin
and clothing retain their own materials/colors. Renderer property blocks avoid
editing the catalog or shared source materials.

Attachments follow the real `Bip001 Head` transform. Their rest offset is derived
from the purchased prefab's actual Unity transforms, including its unit scale;
Blender bone matrices are not copied directly. Geometry, UVs, purchased files and
source textures remain unchanged. The imported meshes retain their provisional
fits: crown/ear/strap/nose/jaw intersections and opaque lenses still need fitting.
The diplomatic microphone remains detached. Select a plain head to compare fits;
the tool permits combinations and does not invent helmet/hair exclusion rules.

Implementation:

```text
Assets/Runtime/HeadAccessoryCatalog.cs
Assets/Runtime/HeadAccessoryPreview.cs
Assets/Runtime/CharacterAppearance/AccessoryHair.shader
Assets/Runtime/CharacterAppearance/CharacterAccessoryFit.cs
Assets/Editor/HeadAccessoryArtLabBuilder.cs
Assets/Editor/HeadAccessoryArtLabChecks.cs
Assets/Orionis/Art/HeadAccessoryIntegration/Resources/ArtLabHeadAccessories.asset
Assets/Orionis/Art/HeadAccessoryIntegration/hair-only-mask.png
Assets/Orionis/Art/HeadAccessoryIntegration/Recolorable-Hair.mat
```

Paths above are relative to `unity/OrionisArtLab/`. Existing CharacterPartsPanel,
GameActionPreview and CharacterPartsBuilder connect the controls and preserve
them when rebuilding GameActions. `GameActions-before-accessories.unity` archives
the scene before installation. The catalog references the two existing candidate
packs; the original static prefabs/materials stay unchanged.

Validation was limited to **four items from each pack**, as requested:
short crop, ponytail, rectangular glasses, goatee; combat helmet, single-ear
headset, engineering hard hat, respirator. Checks cover attachment during motion,
head/body/action changes, removal/reset, recoloring and eyewear isolation. The
ponytail render detects1372 non-hair pixels; maximum change is1/255 while hair
changes visibly. No broad head/body/clip combination suites were run.

- [Eight-item result](validation.json)
- [Blond ponytail](ponytail-blond.png)
- [Black ponytail](ponytail-black.png)
- [Hair/tie mask](ponytail-mask.png)

From Git Bash, with only the Art Lab Editor targeted:

```bash
node unity/tools/art-lab.mjs build-head-accessory-preview
node unity/tools/art-lab.mjs play
node unity/tools/art-lab.mjs verify-head-accessory-preview
node unity/tools/art-lab.mjs stop
```

Installation requires Play stopped and updates only the lab catalog, mask,
material and GameActions scene. The check runs the same eight representative
items. The game Editor, campaign, authored profiles, personnel tool Save schema
are unchanged by this session-only installer. The separate personnel build/Save
flow now stages the shared accessory runtime/catalog and selected saved fields.
Fit cleanup and reviewed production character prefabs remain separate work.
