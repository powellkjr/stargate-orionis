# Exact Toon Soldiers plain-body GLB reference

Prepared October29,2026. Matching body reference for the
[previous plain-head reference](../toon-soldiers-base-head-reference/README.md).

**Upload:** [toon-soldiers-base-body-reference.glb](toon-soldiers-base-body-reference.glb)
(approximately1.33MB).

Source object: **`TS_Body_07_unequipped`** in the character lab's
`Assets/Toon_Soldiers/ToonSoldiers_2/models/ToonSoldiers_customizable.FBX`.

## Contents

- Exactly one body mesh, with no head, other body variants or separate equipment
  meshes. Existing clothing, gloves, boots, belt/pouch geometry belonging to this
  source body remains intact.
-548 original triangles, original shape/proportions, UV mapping and imported
  character-space position/scale. No recentering, ground alignment, reshaping,
  simplification, smoothing operation or transform application.
- Original blue character atlas embedded as a lossless1024×1024 PNG; decoded
  pixels match the source TGA exactly.
- Original body skinning and complete23-bone reference rig. No animations or
  Unity Humanoid Avatar/controller metadata; this is a reference, not a production
  prefab or replacement rig.

## Master and inspection

[Toon-Soldiers-Base-Body-Reference.blend](Toon-Soldiers-Base-Body-Reference.blend)
contains the original FBX inspection scene and a separate **Toon Soldiers Base
Body Reference** scene. The extracted body and rig retain their imported
transforms. A master-only camera/viewport frames the body for inspection without
moving it; rig display is hidden but skinning is retained. The GLB contains no
inspection camera or lights. Meshy's own viewer controls its framing.

Approximate external glTF Y-up skinned bounds:

```text
minimum: (-1.376763, 0.001375, -0.368095)
maximum: ( 1.376763, 2.140002,  0.391398)
size:    ( 2.753526, 2.138627,  0.759493)
```

Width includes the source rest pose's extended arms. Do not rescale the body
independently of the head or replace the original character-space interface.

## Exchange-format differences

The source body has278 vertices; the GLB has439 vertices because glTF attribute
indexing splits UV/normal seams. All548 triangles remain equivalent. Maximum
triangle-corner position difference after Blender roundtrip is6.32e-6m; UV
difference2.98e-8, normal vector component difference1.14e-4, skin-weight
difference5.96e-8 and rest-pose skinned point difference2.57e-6m. These are small
interchange/reconstruction precision differences, not intentional geometry edits.
The body split-normal validation limit is2e-4 per component; all original source
mesh data in the master is unchanged.

TGA becomes embedded lossless PNG. A separate glTF PBR material adapter preserves
the original atlas and Unity material parameters: white tint, metallic0,
smoothness0.15 mapped to roughness0.85, opaque/single-sided rendering, no emission.
Unity URP shader code itself cannot travel in GLB; viewer lighting can differ.
No purchased material or texture was edited.

All23 imported bone names and parent relationships remain, including unused head
and attachment bones; body weights and rest transforms are preserved within
export precision. The armature wrapper is named `ToonSoldiers_BodyReferenceRig`,
distinguishing it from the head reference without changing bone names. Blender
Z-up converts to glTF Y-up; Blender-Y faces glTF+Z. Unity Avatar configuration,
controllers, importer metadata and clips are not included.

Blender may create an Icosphere bone-display helper when importing a skin. It is
an importer helper, not an additional mesh contained in the GLB.

## Validation and reuse

- [Manifest](manifest.json): source hashes, original transforms, bounds, weights
  and file contents.
- [Blender roundtrip validation](validation.json): geometry, UVs, normals,
  skeleton, skinning, atlas and source preservation.
- [Independent glTF validation](gltf-structure-validation.json): actual file mesh/
  triangle counts and external Y-up bounds using joint/inverse-bind transforms.
- Front, side and three-quarter reimport appearance was visually reviewed.
- Source FBX/material/texture files and their metadata remain unchanged. The
  prior PNG package's18-source hash checker also passes.

Reusable Blender MCP scripts: `scripts/extract_body.py`, then
`scripts/validate_body.py`. Extraction refuses to overwrite an existing body
reference scene blindly. They use temporary copies and keep all production and
purchased assets unchanged.

Independent check from the repository root in Git Bash:

```bash
node artwork/toon-soldiers-base-body-reference/scripts/check_glb.mjs
node unity/tools/head-reference-check.mjs
```

The first refreshes the generated glTF validation report. No Meshy upload,
generation, game Editor operation or production asset import was performed.
