# Exact Toon Soldiers base-head GLB reference

Prepared October29,2026 for uploading an existing head shape to Meshy as a
reference for original female replacement variants. No new model was generated
or uploaded to Meshy, and nothing was promoted to production assets.

**Upload this file:** [toon-soldiers-base-head-reference.glb](toon-soldiers-base-head-reference.glb)
(approximately1.31MB).

## Contents and preservation

- Exactly one renderable mesh: `TS_Head_00_unequipped_REFERENCE`, extracted from
  `TS_Head_00_unequipped` in the supplied customizable FBX.
-114 triangles, original UV mapping, original head shape/proportions and original
  character-space placement/scale. No recentering, reshaping, simplification,
  smoothing operation, transform application or geometry deletion.
- One embedded1024×1024 PNG derived losslessly from the original blue character
  atlas. Decoded texture pixels match the original TGA exactly.
- Head skin weights and the complete imported reference rig:23 bones, including
  `Bip001 Head`, `Bip001 Spine` and the existing equipment socket bones. Bone
  names/hierarchy are retained; there are no animations, other heads, bodies,
  equipment meshes, lights or cameras in the GLB.

Source:

```text
Unity project: unity/OrionisArtLab
Assets/Toon_Soldiers/ToonSoldiers_2/models/ToonSoldiers_customizable.FBX
Assets/Toon_Soldiers/ToonSoldiers_2/models/Materials/ToonSoldiers_material.mat
Assets/Toon_Soldiers/ToonSoldiers_2/models/Materials/textures/ToonSoldiers_texture_blue.tga
```

Original FBX/material/texture files and their metadata remain unchanged; their
SHA256 values are recorded in [manifest.json](manifest.json). The previously
exported Unity reference-image package also passes its18-source preservation
check after this extraction. This work did not operate or alter the game Editor.

## Blender master and inspection

[Toon-Soldiers-Base-Head-Reference.blend](Toon-Soldiers-Base-Head-Reference.blend)
contains two scenes:

1. **Toon Soldiers Original FBX Inspection:** the complete, separately imported
   source character system, retained for inspection.
2. **Toon Soldiers Base Head Reference:** only the extracted head, original rig
   copy and a head-focused inspection camera. Rig/camera viewport visibility is
   hidden for a clean head view; the rig and skinning remain present.

The master retains the source geometry's local coordinates and imported object/
armature transforms, including the FBX unit conversion. The head is not moved to
the origin. In glTF Y-up coordinates, the skinned head bounds are approximately:

```text
minimum: (-0.161850, 2.003188, -0.151343)
maximum: ( 0.161850, 2.544743,  0.273823)
size:    ( 0.323699, 0.541556,  0.425166)
```

Blender uses Z-up; the corresponding head center is near Blender Z=2.274.
The saved viewport/camera focuses on that head position without changing the
model. Inspection camera is master-only. Meshy's own viewer controls its framing;
use its focus/frame control if needed. No Meshy upload or viewer behavior is
claimed as tested. Do not normalize or recenter this master for later neck fit.

## Changes required by the exchange format

1. **Vertex seams:** source FBX head has61 mesh vertices. glTF stores69 vertices
   because position/UV/normal attributes must share an index; attribute seams
   require splits. The114 triangles, triangle-corner positions and UVs remain
   equivalent. No new surface detail or simplified topology was introduced.
2. **Texture encoding:** TGA is converted to an embedded lossless PNG because
   standard glTF textures do not use TGA. No atlas crop, recolor or texture
   regeneration occurred. Source-painted short hair/facial shading remain intact.
3. **Material representation:** Unity's URP shader cannot be embedded as executable
   Unity shader code in glTF. A separate Blender/glTF material adapter uses the
   same source atlas, white tint, metallic0, smoothness0.15 mapped to roughness0.85,
   opaque/single-sided rendering and no emission. Viewer lighting/BRDF differences
   can affect appearance; the texture content is identical. Purchased materials
   and imported source-inspection material were not edited.
4. **Axes and precision:** Blender Z-up becomes glTF Y-up, with Blender-Y facing
   glTF+Z. Float32 interchange causes tiny numeric differences; measured maximum
   triangle-corner coordinate error is about0.00000024m.
5. **Skin and skeleton:** the head is **not flattened to an unrigged static mesh**.
   Its `Bip001 Head`/`Bip001 Spine` weights match exactly after reimport. All23
   imported bones retain names, parent relationships and rest-world transforms
   within export precision. The armature wrapper is named
   `ToonSoldiers_ReferenceRig`; the imported source wrapper was `Bip001`. This
   cosmetic object-name change is recorded and does not change bone names or
   geometry. Unity Humanoid Avatar mappings/controllers/importer metadata and
   animation clips are not portable GLB contents and are not included. This is a
   reference asset, not a production prefab or a replacement Unity Avatar.
6. **Blender display helpers:** Blender's glTF importer creates an `Icosphere`
   bone-display helper. It is not geometry stored in this GLB. The file itself
   contains exactly one mesh; validation distinguishes importer display helpers
   from the head.

## Validation performed

[validation.json](validation.json) records a clean temporary-scene Blender
reimport, compared against the extracted master:

| Check | Result |
| --- | --- |
| Actual head mesh / triangle count |1 mesh /114 triangles |
| Other character meshes |0 |
| Maximum character-space triangle-corner error |2.3842e-7m |
| Maximum triangle-corner UV error |0 |
| Maximum normal vector component difference |6.1408e-5 |
| Maximum skin-weight difference |0 |
| Maximum rest-pose skinned point difference |2.9127e-7m |
| Original bone names/hierarchy |23 preserved |
| Maximum bone rest-world matrix component difference |9.2089e-6 |
| Original atlas decoded pixel difference |0 |
| Original source files / metadata |Unchanged |

The reimport was visually reviewed from front, side and three-quarter views.
An independent glTF-level check resolves joint world transforms and inverse-bind
matrices to verify the external Y-up bounds and orientation, rather than relying
only on Blender's inverse axis conversion. Its results are in
[gltf-structure-validation.json](gltf-structure-validation.json).

## Reusable workflow

Blender MCP scripts, run in a separate working context:

1. `scripts/extract_head.py`: import the source into its inspection scene if
   needed; copy only the head and rig; create a separate material adapter; export
   selection only; save a separate master. Refuses to overwrite an existing
   extracted scene blindly.
2. `scripts/validate_head.py`: clean GLB reimport and geometry/UV/normal/skin/
   skeleton/atlas validation, then remove temporary validation data.

Independent structural check, from the repository root in Git Bash:

```bash
node artwork/toon-soldiers-base-head-reference/scripts/check_glb.mjs
node unity/tools/head-reference-check.mjs
```

The first command refreshes only the generated GLB validation report; the second
checks the existing PNG package and its source hashes. Do not overwrite purchased
assets or substitute this reference export for the original rigged source.
