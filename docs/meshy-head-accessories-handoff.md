# Stargate Orionis — modular head accessory pack

Processed October30,2026 from the supplied4×4 Meshy batch. This pack contains
**16 separated static accessories**, not replacement heads or characters.
Extraction and Art Lab import are complete. **Final fitting and character-tool
integration are still required.** Do not assign these candidates to personnel yet.

Update: both packs are now selectable in the Art Lab's existing **Head** tab,
with masked hair/beard recoloring in **Colors**. These remain session experiments
with provisional fits. The separate personnel/NPC tool now saves accessory IDs
and hair/beard color through its existing Save/projection flow, with no automatic
assignments. See `artwork/personnel-configuration/README.md` for saved controls.

## Files

Repository root: `C:/Users/Powel/Documents/projects/git/stargate-orionis`

```text
artwork/meshy-head-accessories-2026-10-30/
  source/Meshy_AI_Low_Poly_Hair_and_Eye_1029233933_texture.glb
  source/Low-Poly Modular Hair and Facial Accessories Grid.png
  Source-Inspection.blend
  Modular-Head-Accessory-Masters.blend
  exports/individual/       #16 GLBs +16 FBXs, centered inspection copies
  exports/fit-studies/      #16 GLBs +16 FBXs, provisional character-space placement
  textures/                #original2048px base-color/normal/metallic-roughness JPEGs
  manifest.json
  validation.json
  lossless-glb-export.json
  source-buffer-validation.json
  normal-audit.json
  unity-validation.json
  fit-screening.json
  review/source-front.png
  review/source-back.png
  review/source-angled.png
  review/head-fit-front.png
  review/head-fit-three-quarter.png
  review/head-fit-side.png
```

Art Lab Unity assets, relative to `unity/OrionisArtLab/`:

```text
Assets/Orionis/Art/GeneratedHeadAccessories/Models/{id}.fbx
Assets/Orionis/Art/GeneratedHeadAccessories/Prefabs/{id}.prefab
Assets/Orionis/Art/GeneratedHeadAccessories/Textures/
Assets/Orionis/Art/GeneratedHeadAccessories/Accessory-Matte-Candidate.mat
Assets/Orionis/Art/GeneratedHeadAccessories/manifest.json
Assets/Editor/HeadAccessoryCandidateBuilder.cs
```

Each filename uses the ID below, for example
`accessory-06-bun-hair.glb` or `accessory-06-bun-hair.prefab`.

| Cell | ID | Triangles |
|---|---|---:|
|1,1|accessory-01-short-crop-hair|12,342|
|1,2|accessory-02-swept-hair|28,204|
|1,3|accessory-03-bob-hair|29,986|
|1,4|accessory-04-braid-hair|22,372|
|2,1|accessory-05-curly-hair|28,094|
|2,2|accessory-06-bun-hair|13,744|
|2,3|accessory-07-ponytail-hair|19,754|
|2,4|accessory-08-close-cropped-hair|7,220|
|3,1|accessory-09-rectangular-glasses|7,044|
|3,2|accessory-10-round-glasses|7,640|
|3,3|accessory-11-sunglasses|8,306|
|3,4|accessory-12-tactical-goggles|14,998|
|4,1|accessory-13-lab-safety-visor|10,732|
|4,2|accessory-14-goatee|4,930|
|4,3|accessory-15-short-beard|9,420|
|4,4|accessory-16-full-beard|9,856|

## Preservation and validation

All132,337 source vertices and234,642 triangles were assigned exactly once.
No geometry was deleted, welded, simplified, reshaped or regenerated. The
goatee's mustache and chin piece remain together as one accessory.475 topology
islands become17 physical groups when coincident seam positions are joined
**for analysis only**. No actual vertices were welded.

The native-grid scene retains the original geometry coordinates. Individual
inspection copies use translation only. Fit studies use recorded uniform scale
and translation only. All transforms, bounds and per-item counts are in the
manifest. GLBs use standard glTF Y-up; Blender masters use Z-up. FBXs import into
Unity at the recorded meter-scale bounds with importer Global Scale1.

The final GLBs are written from the original attribute buffers, preserving the
exact original position, normal and UV bytes, original material definitions and
all three embedded JPEGs. They contain no heads, skeletons, animation, cameras or
lights.64 clean GLB/FBX reimports check geometry, UVs, dimensions and orientation;
GLB embedded texture hashes match the source. Unity separately validates all16
static prefabs, triangle totals and dimensions.

The preparation sets polygon smoothing before encoding custom normals; validation
caught and corrected the opposite order, which could flip normals on thin
triangles. Final source and working meshes have no zero-length normals or
zero-area triangles. Small custom-normal quantization differences can occur
through Blender/FBX conversion; the final separated GLBs retain the original
normal bytes exactly. Geometry/UVs are unaffected. Prefer the GLB as the
preservation reference. `source-buffer-validation.json` independently compares
all source attribute records, materials and embedded images against all32 GLBs.

One importer caveat remains: Blender's glTF importer reads five swept-hair corner
normals as zero vectors on thin triangles, despite valid unchanged normal
attributes in the GLB. This accounts for the reimport report's maximum vector
delta near1; it is not a geometry or source-buffer loss. The corrected working
master/FBX has valid normals; maximum FBX unit-normal difference is approximately
0.000964 (about0.055 degrees). See `glb-normal-import-audit.json`; inspect that
small seam if editing the GLB directly in Blender.

The Unity candidate material is a separate matte URP/Lit material with zero
metallic and low smoothness. The unchanged source maps/materials remain in the
GLBs/master. No purchased asset, ordinary scene, profile assignment, game Editor
or campaign state was changed. Nothing was promoted to the game project.

## Fit findings and constraints

Exact baseline:

```text
artwork/toon-soldiers-base-head-reference/toon-soldiers-base-head-reference.glb
TS_Head_00_unequipped_REFERENCE
Unity source: Assets/Toon_Soldiers/ToonSoldiers_2/models/ToonSoldiers_customizable.FBX
Attachment bone: Bip001 Head
```

Baseline head bounds in Blender meters:
X[-0.16185,0.16185], Y[-0.27382,0.15134], Z[2.00319,2.54474].
Head dimensions in Unity XYZ: approximately0.32370×0.54156×0.42517m.

The front/side/three-quarter overlays show an **envelope study**, not finished
fitting. Hair is broadly usable, but contact shells clip or gap at the scalp,
temples and ears; the bun extends especially far behind the head. Some interior
surfaces are closed and may need trimming on a new working copy. Glasses arms
extend past the ears; sunglasses/goggles/visor intersect the nose/face. Beards
need individual jaw/mouth placement and shaping; the goatee chin patch currently
sits too low. The nearest-surface screening is heuristic, not a collision test.

Item08 is close-cropped hair; it does not provide a convincing receding hairline.
Goggles/visor have **opaque** painted lenses in the source, not transparent glass.
The textures contain painted shading/highlight artifacts. The supplied geometry
is dense despite its low-poly appearance; optimize only on separate copies after
fitting and an agreed performance budget. No transparency, retopology, de-lighting
or material-region recoloring has been invented during extraction.

Use rigid attachments to the existing `Bip001 Head` transform for hair, eyewear
and nonanimated facial hair. No replacement skeleton or whole character model
is required. Jaw animation would need separate weights only if supported and
requested. Test the nine generated female heads as well as native heads; one
scalp/jaw envelope does not establish universal compatibility. Helmets and masks
need visibility/exclusion decisions; do not stack everything automatically.

The manifest includes Blender head-bone-local matrices for provenance. Its
reference skeleton carries a0.0254 unit scale: **do not copy those matrices
directly into Unity transforms**. After fitting, compute the accessory offset
from the actual Unity actor's rest-pose head transform, including its hierarchy,
or export properly parented attachments. Preserve the current head/body mixing,
skin/clothing colors, equipment and animation restoration behavior.

## Next integration pass

1. Duplicate fit studies; fit scalp/ears, bridge/temples and mouth/jaw surfaces
   against native and generated heads. Preserve native/source scenes.
2. Review source cap closures, opaque lenses, seams and optimization needs.
3. Build reusable head attachments with verified Unity bone-local offsets; check
   head turning, gestures, hair/eyewear combinations and remove/reset behavior.
4. Add selections to the existing character and personnel tools, using shared
   appearance data rather than parallel profile definitions. Do not add duplicate
   Head/Body tabs. Preserve current model, portrait, skin and uniform choices.
5. Promote reviewed assets to the game only as a separately authorized task.

To restage/rebuild the existing lab candidates from Git Bash:

```bash
node unity/tools/head-accessories.mjs stage
node unity/tools/art-lab.mjs refresh
node unity/tools/art-lab.mjs build-accessories
node unity/tools/head-accessories.mjs check
```

The builder operates only the independent Art Lab with Play stopped and does not
replace the ordinary scene. Outputs are fitting candidates, not selectable
personnel accessories yet.
