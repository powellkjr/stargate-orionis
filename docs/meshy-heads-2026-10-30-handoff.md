# Unity handoff:16 additional modular bald heads

The new batch is processed and integrated into OrionisArtLab and the shared
personnel/NPC appearance library. Use the existing character system. No new
character rig, top-level tab, profession, identity or random-generation rule is
needed. Current capacity:40 heads and18 bodies.

## Select these parts

Head IDs are `Generated_Head_10_Variant` through `Generated_Head_25_Variant`.
They correspond to source cells1–16 in row-major order of the supplied4×4 sheet.
Full mapping, processing evidence and export paths:
`artwork/meshy-heads-2026-10-30/README.md` and `manifest.json`.

Example appearance fields (retain the person's actual existing body/colors/style):

```json
{
  "head": "Generated_Head_10_Variant",
  "headPalette": "",
  "headTint": "#FFFFFFFF",
  "bareHead": "",
  "helmetState": "off"
}
```

These are fragments to apply through the existing appearance tool/Save flow,
not replacements for a complete appearance record. Keep skinColor from the
original skin recipe, clothing tint from uniformColor, hairColor from the original
hair recipe, and hairstyle from the shared hairStyles bindings. Do not assign
Variant heads automatically by interpreting their face or the person's name.
Saved profile pictures are unchanged.

## Existing runtime integration

Use `Orionis.CharacterArt.CharacterAppearanceLibrary` and its existing Apply
method. Meshes rebind to the actor's existing Toon Soldiers bones and Avatar;
never instantiate an exported stand-alone skeleton beside the existing actor.
There are23 unchanged source bone names; only Head/Spine influences are needed
for these modular parts. Faces/chins remain rigid to `Bip001 Head`; lower necks
blend into the shared native sleeve. No facial animation/blend shapes were added.

The selected material/UV atlas belongs to this pack, separate from the earlier
nine generated heads. Owned atlas-specific skin masks support recoloring.
Shared nested accessory-fit transforms provide all16 heads with hair/eyewear/
beard adapters. Existing accessory-shell shape limitations remain; do not infer
that every helmet, hair and visor combination has received individual approval.

Portrait capture always uses helm off on a copy. Preserve equipped headgear IDs
and helmetState separately. These new heads are already bare, so bareHead may
remain empty. Independent glasses and facial hair retain their saved choices.

## Exact assets

Paths relative to `unity/OrionisArtLab/`:

- Source imports: `Assets/Orionis/Art/GeneratedHeads20261030/Models/head-01.fbx`
  through `head-16.fbx`.
- Working meshes: `Assets/Orionis/Art/GeneratedHeads20261030/Generated_Head_10_Variant.mesh`
  through `Generated_Head_25_Variant.mesh`.
- Pack material: `Assets/Orionis/Art/GeneratedHeads20261030/Skin.mat`.
- Textures: `Assets/Orionis/Art/GeneratedHeads20261030/Textures/`.
- Shared meshes: `Assets/Orionis/Resources/CharacterAppearances/Parts/`.
- Shared owned materials/masks: `Assets/Orionis/Resources/CharacterAppearances/ColorRegions/`.
- Shared library: `Assets/Orionis/Resources/CharacterAppearances/library.asset`.

The Save projection stages these presentation dependencies into matching paths
in `unity/StargateOrionis/`. The472-file freshness check passes. No game Editor,
bootstrap/player build, campaign or mission-save operation was performed here.
The separately controlled game prefab rebuild remains the game chat's work.

Independent export files: `artwork/meshy-heads-2026-10-30/exports/rigged/head-01.glb`
through `head-16.glb`, plus their FBXs. Native grid-coordinate exports, source GLB,
original textures and Blender masters are preserved alongside them.

## Updated head/body alignment

Use the current exports/library; the follow-up refines all16 necks and individual
head placements. Native jaw/nose landmarks calibrate depth/height, and lower
throats follow the original neck surface. The native bottom opening is entirely
Spine weighted; the new parts now match that actual ring exactly while preserving
rigid faces above. Hair/accessories follow the corrected crown heights.

Detailed before/after review covers four heads on native/generated bodies at rest
and25° head pitch. The defined front-neck cross-section error improves from about
23–25mm to1–1.4mm. All16 bottom rings match native geometry within0.001mm and
weights exactly. Body geometry, stored appearance choices and pictures remain
unchanged. Evidence: `artwork/meshy-heads-2026-10-30/alignment/README.md` and
`alignment-comparison.png`. Do not add independent per-body offsets to compensate
for the earlier fit; the corrected parts use the existing shared interface.

## Validation and scope

All16 models passed Unity triangle-count/rest-scale/normalized-weight checks;
all16 have actual open neck boundaries and unchanged purchased/source hashes.
Source/native geometry preserves all88630 vertices/162192 triangles. Fitted
copies contain80828 vertices/145906 triangles after lower-neck cutting; recorded
uniform scaling and neck-only edits leave source masters intact.

Detailed checks were limited to cells1,4,9,16 (head IDs10,13,18,25): native/rigged
GLB reimport and UV checks; bounded head turns; Unity walk/rifle-ready/conversation
on mixed original/generated bodies; personnel/NPC temporary save/reload; skin
colors and modular accessories. All pass. Four rendered PNGs are reviewed;
eight focused data/model-binding tests pass,0 failures.

Preview: `artwork/meshy-heads-2026-10-30/review/personnel-contact.png`.
Fit angles: `artwork/meshy-heads-2026-10-30/review/fit-contact.png`.
The earlier female-head neck tint/overlap artifacts remain a separate issue;
existing/custom portraits were not replaced during this batch.
