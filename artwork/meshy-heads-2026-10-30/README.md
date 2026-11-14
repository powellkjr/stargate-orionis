# Sixteen modular bald heads — October30,2026

Processed the supplied4×4 GLB into16 individually fitted and skinned heads.
They are selectable in the existing **Head** tab and the separate **Personnel &
NPCs** tool. The lab now contains40 heads and18 bodies. No new tab, body, rig,
profession, gender assignment, roster appearance or profile-picture assignment
was introduced.

[Four representative model previews](review/personnel-contact.png) ·
[Front/both-side/top accessory fits](review/fit-contact.png)

## Source and masters

- `source/Meshy_AI_Stylized_Character_He_1030193826_texture.glb` — byte-identical
  source; SHA256 `7a7e1cb2e35b723ac651df8f39702a7cad427c7580325b1d4ef6478a7574134d`.
- `source/16 Stylized Bald Character Heads.png` — supplied concept reference.
- `Source-Inspection.blend` — original single source mesh.
- `Sixteen-Head-Masters.blend` — untouched separated native grid and16 fitted
  scenes using copied purchased reference skeletons. Original grid coordinates,
  material maps and UVs remain in native masters.
- `exports/native/head-01.glb` through `head-16.glb` — native isolated geometry.
- `exports/rigged/head-01.glb|fbx` through `head-16.glb|fbx` — fitted shared-rig
  copies. FBXs are the Unity import sources. No animations or facial blend shapes.

The source contains88630 vertices and162192 triangles, distributed among212
UV/topology components. Empty X/Z bands separate exactly16 cells without any
source exclusions. Native triangle-corner geometry/UV roundtrips are exact for
the four checked cells. All source triangles remain in native masters/exports.

## Fitting and appearance

Each working copy receives a recorded uniform scale and translation. The initial
crown envelope starts at2.544743m; the alignment pass then calibrates individual
jaw height and nose depth to the native reference, preserving facial proportions.
The crowns move by the recorded small anatomical offsets. The lower neck is cut
open and blended to the existing six-point sloping native neck boundary. The first cut was
found to leave some closed caps; the final cut and boundary audit confirm an
actual open lower boundary on every head. Fitted topology changes are confined
to that neck opening/sleeve. This is not a claim that fitted exports retain the
original neck topology. Source/native geometry is unchanged.

The copied source skeleton retains its23 names/rest transforms. Unity discards
the imported stand-alone rig and rebinds the head mesh to the existing actor's
bones. Face/chin/skull vertices remain rigid to `Bip001 Head`; lower neck weights
blend with `Bip001 Spine`, matching the existing modular pipeline. Normalized
weights have at most2 influences. No new Animator, Avatar or gameplay rig is used.

Original textures stay under `textures/`. `base-color-matched.png` is an owned,
restrained warm-skin/highlight adjustment (maximum8-bit channel change15/255).
Fitted materials use metallic0, Unity smoothness0.15/glTF roughness0.85 and normal
strength0.35. UV features are retained. Personnel skin recoloring uses a separate
mask for each source atlas; new heads do not reuse the earlier female atlas.
Warm shaded neck pixels are eligible for skin tint, while eyes/low-saturation
details remain outside the skin region. Source textures and colors in JSON are
not overwritten.

Existing modular hair/beard/eyewear uses the shared fitting helper. Added112
head/slot adapters for these16 heads; totals are32 item corrections plus175
head/slot adapters for25 generated heads. The four review cases deliberately mix
old/new bodies, skin tones, hair, glasses and a beard. Accessory shell asymmetry
and per-face clipping still require judgment; these checks do not certify every
possible accessory combination. The earlier female-head neck patches remain a
separate pre-existing close-up issue; the four old portrait samples were rerendered
without changing their assignments.

## Focused head/body alignment follow-up

[Before/after side comparison](alignment/alignment-comparison.png) shows the same
four heads on the uncapped native body and generated Technician body. Front,
side and three-quarter views are stored under alignment/before and alignment/after
for rest and25-degree downward pitch. The untouched native head supplies the
baseline. Bodies, authored appearances, skin colors and profile pictures stay
unchanged.

Per-head height/depth corrections use the original jaw/nose landmarks:11–25mm
forward, with vertical changes from17mm lower to3mm higher. The throat now follows
the native neck surface rather than a straight extrusion of its bottom opening.
At the four sampled neck heights, mean front-surface discrepancy fell from
23–25mm to1.0–1.4mm (maximum after3.1mm across checked heads). This is a defined
cross-section measurement, not a claim of zero collision everywhere.

The actual purchased bottom ring is100% `Bip001 Spine`,0% Head. The earlier30%
Head assumption described intermediate neck vertices, not the opening. The new
heads now read the actual native boundary weights during preparation. All16
openings match the native ring within0.001mm and its weights exactly; the upper
neck blends continuously into the rigid face. Reference joint transforms remain
unchanged. Accessory adapters include crown-height shifts, so hair/headgear follow
these corrections. Original/native masters and a before-fit Blender archive are
preserved. The older female pack's separate neck artifacts are not declared fixed.

Evidence: `alignment/surface-alignment-metrics.json`, `interface-validation.json`,
`before-review.json`, `after-review.json`, and the standard updated export,
integrity, personnel and animation reports. `alignment/README.md` describes the
focused diagnostic workflow and remaining limits.

## Unity paths

All paths below are relative to `unity/OrionisArtLab/`:

- `Assets/Orionis/Art/GeneratedHeads20261030/Models/head-01.fbx` … `head-16.fbx`
- `Assets/Orionis/Art/GeneratedHeads20261030/Generated_Head_10_Variant.mesh` …
  `Generated_Head_25_Variant.mesh`
- `Assets/Orionis/Art/GeneratedHeads20261030/Skin.mat`
- `Assets/Orionis/Art/GeneratedHeads20261030/Textures/`
- `Assets/Orionis/Resources/CharacterAppearances/Parts/` — shared fitted meshes
- `Assets/Orionis/Resources/CharacterAppearances/ColorRegions/` — owned per-part
  materials and atlas-specific skin masks
- `Assets/Editor/HeadGridBatchBuilder.cs`, `HeadGridBatchChecks.cs`

The shared presentation dependency projection is staged for the existing Save
flow; no game Editor, campaign, mission state or profile-picture replacement was
operated. New heads are available to select, not automatically assigned to people.
Neutral Variant labels avoid inferring identity/gender from a concept sheet.

## Source-cell mapping

| Row,column | Export | Unity head ID |
| --- | --- | --- |
| 1,1 | `head-01` | `Generated_Head_10_Variant` |
| 1,2 | `head-02` | `Generated_Head_11_Variant` |
| 1,3 | `head-03` | `Generated_Head_12_Variant` |
| 1,4 | `head-04` | `Generated_Head_13_Variant` |
| 2,1 | `head-05` | `Generated_Head_14_Variant` |
| 2,2 | `head-06` | `Generated_Head_15_Variant` |
| 2,3 | `head-07` | `Generated_Head_16_Variant` |
| 2,4 | `head-08` | `Generated_Head_17_Variant` |
| 3,1 | `head-09` | `Generated_Head_18_Variant` |
| 3,2 | `head-10` | `Generated_Head_19_Variant` |
| 3,3 | `head-11` | `Generated_Head_20_Variant` |
| 3,4 | `head-12` | `Generated_Head_21_Variant` |
| 4,1 | `head-13` | `Generated_Head_22_Variant` |
| 4,2 | `head-14` | `Generated_Head_23_Variant` |
| 4,3 | `head-15` | `Generated_Head_24_Variant` |
| 4,4 | `head-16` | `Generated_Head_25_Variant` |

## Rebuild and checks

Run Blender scripts with Blender5.2 Python in an isolated background process,
using a separate user-resource directory to avoid the live user's Blender state.
Order: `scripts/inspect_source.py`, Python/Pillow `scripts/prepare_textures.py`,
Blender `scripts/prepare_heads.py`, `scripts/validate_exports.py`,
`scripts/audit_pack.py`. Source/master writes are contained in this batch.

From Git Bash at the repository root:

```bash
node unity/tools/head-grid.mjs stage
node unity/tools/art-lab.mjs refresh
node unity/tools/art-lab.mjs build-head-grid
```

Wait for a build job's completion before the next dependent command. Then export
current accessory-fit geometry, run `fit-head-accessories.mjs`, install the
head/accessory catalog and build the personnel library. `review-head-grid` checks
four personnel/NPC roundtrips on a temporary data file and renders the review.
`verify-head-grid` requires lab Play and checks those same four heads with old/new
bodies, three existing actions and two poses per action. It restores the profession.
`python artwork/meshy-heads-2026-10-30/scripts/compose_review.py` composes the images.

Evidence:

- `manifest.json` — all16 counts, transforms, neck openings and measured weights.
- `integrity-validation.json` — all16 normalized-weight/open-neck/source-hash checks.
- `export-validation.json` — four native/rigged GLB geometry/UV/skeleton roundtrips
  and bounded head turns (maximum edge stretch below3).
- `personnel-validation.json` — four selected heads, both personnel/NPC temporary
  roundtrips, canonical appearance choices unchanged,40 heads/18 bodies available.
- `unity-animation-validation.json` — same four parts with walking/rifle-ready/
  conversation on the existing live skeleton; finite moving meshes and rigid faces.
- `image-validation.json` — four nonblank PNGs, no missing-shader magenta,0 failures.
- Eight existing focused appearance/model-binding Node tests pass,0 failures.

Game-chat handoff: `docs/meshy-heads-2026-10-30-handoff.md` at repository root.
