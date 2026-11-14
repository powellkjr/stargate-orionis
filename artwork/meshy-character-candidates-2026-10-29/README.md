# Meshy character candidates — October 29, 2026

Unpacked **nine heads and nine headless outfits** into separate textured GLBs and FBXs. **All eighteen now also have [fitted, rigged working copies](rigged-modular/README.md)** in the character lab's existing Head/Body tabs, mixed independently with original parts. Original raw exports/native masters remain unchanged. No purchased assets or Unity production assets were changed; the game Editor was not operated.

## Review and files

| Batch | Front contact sheet | Three-quarter contact sheet | Individual models | Native/study Blender master |
| --- | --- | --- | --- | --- |
| Heads | [Front](heads/review/front.png) | [Three-quarter](heads/review/three-quarter.png) | [Exports](heads/exports/) | [Blender](heads/Meshy-Heads-Candidate-Masters.blend) |
| Outfits | [Front](outfits/review/front.png) | [Three-quarter](outfits/review/three-quarter.png) | [Exports](outfits/exports/) | [Blender](outfits/Meshy-Outfits-Candidate-Masters.blend) |

IDs run left to right, then top to bottom, from01 to09 on each original sheet. Numeric IDs are provisional; no profession or gameplay assignments were made.

The user subsequently confirmed the intended3×3 layout and supplied [the body sheet](reference-sheets/Meshy_AI_male_bodies_3x3_three_quarter_view.png), [possible head sheet A](reference-sheets/Meshy_AI_b30b1ef7ffacf192f10695683df614a9152eee8b6ddee9cdd1dd9e001879592e.png) and [possible head sheet B](reference-sheets/Meshy_AI_b62876ea2394fc68f2432f9f5a2f80c506490b249137fa33f673de1d4a251a28.png). Original filenames and image bytes are preserved. The body sheet matches the outfit design sequence; details differ in the generated geometry. The exact head input is unknown: neither head sheet is asserted as the source, and no per-head identity mapping is claimed. The generated heads appear substantially more similar to one another than the varied concepts; nine separated meshes do not establish faithful reproduction of nine distinct designs. No changes to exports were needed for the confirmed item count.

[Toon Soldiers comparison image](envelope-comparison.png) and [comparison Blender scene](Character-Envelope-Comparison.blend) show the baseline alongside candidate pairs01 and05. The head/body pairing is illustrative, not an approved assembly.

## Character lab integration

Open **Try character parts / colors** in the lab's Game view and use the existing **Head** or **Body** tab. **New head** and **New body** entries are rigged. Choose either in either order; changing a head preserves its selected body, and changing a body preserves its head. Original/new combinations animate on the same skeleton. Actions and equipment preserve the combination; **Restore profession appearance** restores its authored original preset. Palette changes affect only the original Toon parts.

Fitted FBXs/meshes live under the lab's `Assets/Orionis/Art/GeneratedCharacters/RiggedModular/`. Original static prefabs/FBXs remain in `{heads,outfits}/` as source references and are not duplicate picker entries. The build verifies topology/rest bounds and binds generated parts to the native bones. [Current rigging, jaw/neck correction and validation](rigged-modular/README.md) supersede the earlier static-only integration report and first-body pilot.

Source preservation/artifact checkers remain available below. The [Light Field Technician pilot](rigged-pilot/README.md) is historical first-body work. No generated part has been promoted into the game project.

**Head appearance correction:** all nine head previews use a separate [matched albedo](heads/textures/base-color-matched.png) with restrained warmth and painted-highlight correction, nonmetallic skin at0.15 smoothness and lower normal intensity. Original textures/GLBs remain unchanged. [Settings, imagegen study and edit notes](heads/review/skin-color-study.md).

## Preservation and export transforms

Each pack's `source/` folder contains its byte-identical original download. Native master scenes retain the original grid positions, scale, geometry, UVs, normals and materials. Complete connected components were separated along empty gaps; nothing was removed, welded, simplified or reshaped. All190,673 source vertices and338,152 triangles are accounted for.

The individual `exports/` files use **separate envelope-study copies**: uniform object scale matches the corresponding Toon Soldiers reference height, and translation aligns the lower bound and horizontal/depth center. These copies are easier to compare in character space. This is bounding-box alignment, not neck-seam or joint fitting. Exact transforms and dimensions are recorded in [head manifest](heads/manifest.json) and [outfit manifest](outfits/manifest.json). Native master coordinates remain unchanged.

GLBs embed the original base-color, metallic/roughness and normal maps. Extracted originals are in each pack's `textures/` folder. FBX preserves geometry/UVs and provides a material-slot fallback. The lab integration explicitly assigns URP Lit materials using the original base/normal maps and a derived `metallic-smoothness.png` (metallic in R and1−roughness in A). Original glTF material factors are in the manifests. Vendor materials remain unchanged.

## Original input compatibility findings (before fitting)

### Likely original prompt intent

The user supplied [the male body prompt](reference-sheets/likely-male-body-prompt.md) and [the female head prompt](reference-sheets/likely-female-head-prompt.md), then confirmed the original head prompt is authoritative: nine adult female variants in a3×3 grid. Exact concept-sheet provenance is irrelevant to this integration. The prompts are reference instructions, not new generation requests.

The intended heads are nine **adult female** variants with subtle face/jaw/cheek/nose/brow/expression changes and matching neck cut/scale. Do not reinterpret the uncertain head sheets as a request for mixed-gender variants. Actual generated geometry still requires assessment against this intent.

The body prompt gives this intended row/column mapping for the existing numeric exports. This is design provenance, not assignment to gameplay or the character builder:

| Existing export | Intended design |
| --- | --- |
| generated-outfit-01 | Technician — Light Field Technician |
| generated-outfit-02 | Technician — Standard Field Engineer |
| generated-outfit-03 | Technician — Heavy Maintenance Technician |
| generated-outfit-04 | Scientist — Field Research Scientist |
| generated-outfit-05 | Scientist — Laboratory Scientist |
| generated-outfit-06 | Scientist — Advanced Research Specialist |
| generated-outfit-07 | Diplomat — Field Liaison |
| generated-outfit-08 | Diplomat — Diplomatic Officer |
| generated-outfit-09 | Diplomat — Senior Diplomatic Envoy |

Bodies were intended as adult male neck-down parts for later fitting/skinning to the existing skeleton. Requested proportion and neck compatibility are targets, not validated properties of the generated output; the measured mismatch below still applies.

- Both source files contain one combined static mesh, zero skins and zero animations. The separated parts have no bones, bind poses or vertex weights. They cannot yet be swapped into the skinned Toon Soldiers builder.
- At matched head height, generated head width is approximately98–113% of the baseline and depth95–107%. Neck boundary shape, collar clearance and head/spine weight distribution still require inspection and fitting.
- At matched body height, outfit arm span is approximately73–80% of the baseline:20–27% narrower. Shoulder, elbow, wrist, hip and knee positions have not been fitted. Stretching the entire mesh would change proportions and is not performed.
- Each generated head is around17,000 triangles and each outfit around20,000, compared with114 triangles for the reference head and548 for the reference body. Agree a production budget before retopology or reduction; the unpacking preserves full source detail.
- Generated PBR atlases are independent of the purchased Toon Soldiers palette. Existing palette recoloring does not automatically transfer. No separate hairstyle meshes were identified; the heads include painted scalp/short-hair details.
- The nine outfit groups include their hands, boots and attached gear. They are complete headless-body candidates, not independently interchangeable armor pieces.

Next fitting work should choose candidates, inspect neck/collar interfaces against `TS_Head_00_unequipped` and `TS_Body_07_unequipped`, fit a working copy, transfer weights to the existing shared skeleton and verify animations and materials in the independent character lab. Preserve these native masters as the source of truth. No rigging, reshaping, retopology or production promotion was performed in this batch.

## Validation and reproducibility

[Heads validation](heads/validation.json) and [outfits validation](outfits/validation.json): **36/36 clean reimports passed** across18 GLBs and18 FBXs. Checks cover one isolated mesh per file, triangle geometry, corner UVs, world bounds/orientation and textures. Source/native vertex and triangle conservation and original download hashes pass. Texture embedding checks on GLB are authoritative; FBX materials require the setup described above.

Processing and validation scripts are in [scripts](scripts/); source inspection scripts are inside each pack. Scripts operate on specifically named Blender scenes; they are not a general one-click rerun and scene creation guards prevent overwriting existing work. Run the independent artifact checker from the repository root:

```bash
node artwork/meshy-character-candidates-2026-10-29/scripts/check_candidates.mjs
node unity/tools/head-reference-check.mjs
```
