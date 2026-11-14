# Toon Soldiers plain-head variant reference package

Prepared October29,2026 from the existing Orionis character lab. This package
contains **15 original-source reference renders**, not generated replacement
models. Immediate future target: original plain bald/near-bald head variants;
no separate hairstyles, glasses, facial hair or new helmet variants yet.

## What to upload or review

- `heads/`: plain `TS_Head_00_unequipped` front, right-side and three-quarter PNGs.
- `bodies/`: `TS_Body_07_unequipped` in the same three directions.
- `assembled/`: plain head and body together in all three directions.
- `fit/`: three neck-interface close-ups, a wider collar-context image, and
  optional beret/infantry clearance context (existing supplied head variants).
- `manifest/reference-manifest.json`: source paths and SHA256 hashes, imported
  part transforms, measured bounds, bones/materials, cameras and validation.
- `modular-character-inspection.md`: the earlier detailed system inspection.
- `workflow/HeadVariantReferenceExporter.cs`: reusable Unity Editor exporter.

All PNGs are2048×2048, orthographic, with an opaque neutral gray background,
neutral white lighting, no postprocessing and no animation playback. Source
materials and the serialized prefab rest pose are preserved. The supplied plain
head has painted short brown hair and stylized facial shading; those belong to
the purchased reference and were not removed or generated. Use it as the size,
shape and attachment reference, not as a requirement to reproduce that hairstyle
or face on new original variants.

## Fixed camera conventions

Character axes: X horizontal, Y up, Z forward. Cameras look horizontally toward
their recorded target, with no pitch:

| View | Camera direction from target |
| --- | --- |
| Front | +Z |
| Right side | +X |
| Three-quarter | normalized(+X,+Z),45° yaw |

Every head image and optional headwear context uses orthographic size0.5 and one
shared head-envelope target. Every body/assembled image uses size1.65 and one
shared assembly target. Neck-interface close-ups use size0.26 and a shared neck
target; the wider collar view uses size0.62. Differences in image coverage are
camera framing only: no part was independently recentered, ground-aligned,
rescaled or posed to fill the image. Close-ups intentionally crop the rest of the
head/body to show the original mating area.

The full body views include the feet and extended arms, preserving proportions;
the collar image provides readable upper-body context. Headwear images include
the plain body but intentionally focus on the head/neck envelope, rather than
showing a complete body at a different scale.

## Source and compatibility contract

Unity project: `unity/OrionisArtLab`, version6000.5.2f1.

```text
Assets/Toon_Soldiers/ToonSoldiers_2/models/ToonSoldiers_customizable.FBX
Assets/Toon_Soldiers/ToonSoldiers_2/prefabs/ToonSoldiers_infantry.prefab
```

Main reference objects:

```text
TS_Head_00_unequipped
TS_Body_07_unequipped
```

Optional clearance references:

```text
TS_Head_08_beret
TS_Head_01_infantry
```

The plain head's measured character-space bounds are approximately
0.324×0.542×0.425 Unity units (X/Y/Z). Its mesh object's local position is zero,
local scale one, and imported rotation approximately Quaternion(-0.707107,0,0,
0.707107). Those imported transforms were retained, not normalized. The source
model's file-unit conversion is already accounted for by Unity.

Heads are **skinned to both `Bip001 Head` and `Bip001 Spine`**, with renderer root
bone `Bip001 Spine`. They are not rigid attachments parented only to the head
bone. The body uses the same skeleton. A new head must match the existing neck
boundary, character-space fit, material strategy and skinning/bind poses. Do not
generate a complete replacement character or a different skeleton. No separate
hair/accessory system is introduced by this package.

In the manifest, `characterBounds.m_Center` is the center and `m_Extent` is the
half-size; multiply extents by two for dimensions. Bone and part positions are
character-space/imported local coordinates, not screen pixels. Camera records
provide target, world position, rotation, angle and orthographic size.

The reference is sufficient to guide original concept silhouettes. Exact neck
vertex topology, weights and final deformation still require mesh-level fitting
and review before accepting any future generated replacement. Image similarity
does not prove rig compatibility.

## Reproduce the export

From the repository root in Git Bash, with the independent character Art Lab open
and its Play mode stopped:

```bash
node unity/tools/art-lab.mjs status
node unity/tools/art-lab.mjs export-head-references
node unity/tools/head-reference-check.mjs
```

Or use **Orionis > Art > Export plain head variant references** in that Editor.
The exporter verifies the project, creates a temporary PreviewScene, instantiates
the supplied prefab, disables its Animator without Rebind/clip sampling, and
enables only the specified renderers for each capture. It closes and disposes
that preview afterward. It never rebuilds GameActions, saves ordinary scenes or
overwrites source meshes, prefabs, materials, importer settings or textures.

Exporter repository path:
`unity/OrionisArtLab/Assets/Editor/HeadVariantReferenceExporter.cs`.
This package includes a matching workflow copy for review/reuse. Do not install
both copies in the same project. Rerunning replaces the generated PNGs/manifest
in this output directory; it does not generate/import Meshy models.

## Verification

The exporter checks expected rest dimensions and head bone bindings, visible
image content, missing/magenta materials, all15 expected captures, unchanged
dependency-file hashes and material serialization, and unchanged ordinary-scene
identity/dirty state/root count. The source-preservation checks passed.

Front/right-side/three-quarter directions and representative neck/collar fit
were visually reviewed. No new generation, rig modification, hairstyle system,
game asset promotion, game Editor operation or campaign/save change occurred.
