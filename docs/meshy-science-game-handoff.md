# Stargate Orionis — Science Equipment Unity Handoff

Prepared October 31, 2026. Game promotion is now implemented; see
[game integration and verification](art-lab-game-promotion-2026-10-31.md).
The historical handoff below retains its source/review details.

## Ready assets

- 16 independent textured GLBs and 16 Unity prefabs, with bottom-center placement pivots.
- Full-quality LOD0 meshes retain source UVs and original PBR maps. Derived cabinet cleanup and corrected console-detail grouping are recorded in the manifest; unchanged masters are retained.
- Each Unity prefab has a static LODGroup, two mesh children, one BoxCollider and nine named floor-level anchors; no rig or animation.
- One shared 2048px texture set/material; glTF metallic B / roughness G are converted to Unity metallic R / smoothness A.
- 64 saved art-candidate assignments across existing base and mission room groups. Assignments grant no gameplay services and do not automatically place props.

## Exact locations

Repository root: `C:/Users/Powel/Documents/projects/git/stargate-orionis`

- Unity lab asset root: `unity/OrionisRoomArtLab/Assets/RoomArtLab/Art/MeshyScience/`
- Unity-relative prefab folder: `Assets/RoomArtLab/Art/MeshyScience/Prefabs/`
- Source, masters, exports and evidence: `artwork/meshy-science-2026-10-30/`
- Unchanged source: `source/Meshy_AI_Futuristic_Laboratory_1030225412_texture.glb`
- Editable working master: `Meshy-Science-Masters.blend`; unchanged imported geometry: `Source-Inspection.blend`.
- Individually embedded GLBs: `exports/<id>.glb`.
- FBXs: `Models/<id>__LOD0.fbx` and `Models/<id>__LOD1.fbx` under the Unity asset root.
- Comparison scene: `Assets/RoomArtLab/Art/MeshyScience/Scenes/ScienceComparison.unity`.
- Preview: `artwork/meshy-science-2026-10-30/review/contact-sheet.png`.

## Models and placement candidates

Every prefab below is under `Assets/RoomArtLab/Art/MeshyScience/Prefabs/`. Dimensions are provisional Unity meters, width × height × depth. All scaling is uniform; per-item scale factors and native origins are in `Data/manifest.json`. Meshy did not supply production dimensions.

| # | Prefab filename | Dimensions | Art-candidate rooms |
|---|---|---|---|
| 1 | `research-console__science.prefab` | 2.40 × 1.65 × 1.28 | Base / Research; Base / Analysis; Base / Data Storage; Mission / missing operative 001 / analysis lab; Mission / last transmission 001 / Control room |
| 2 | `analysis-table__science.prefab` | 2.31 × 1.05 × 1.51 | Base / Research; Base / Analysis; Base / Tech Platform; Mission / missing operative 001 / analysis lab |
| 3 | `scientific-workstation__science.prefab` | 2.02 × 1.85 × 1.54 | Base / Research; Base / Analysis; Base / Infirmary; Mission / missing operative 001 / analysis lab |
| 4 | `experimental-apparatus__science.prefab` | 2.31 × 2.00 × 2.07 | Base / Analysis; Base / Tech Platform; Mission / missing operative 001 / analysis lab |
| 5 | `specimen-analyzer__science.prefab` | 2.24 × 1.60 × 1.81 | Base / Analysis; Base / Infirmary; Base / Receiving; Mission / missing operative 001 / analysis lab |
| 6 | `scanning-chamber__science.prefab` | 2.59 × 2.30 × 2.49 | Base / Analysis; Base / Infirmary; Base / Receiving; Mission / missing operative 001 / analysis lab |
| 7 | `materials-tester__science.prefab` | 2.02 × 1.65 × 1.32 | Base / Analysis; Base / Workshop; Base / Tech Platform; Mission / missing operative 001 / processing |
| 8 | `portable-sensor__science.prefab` | 1.59 × 1.65 × 1.12 | Base / Analysis; Base / Research; Base / Tech Platform; Mission / last transmission 001 / Relay courtyard |
| 9 | `sample-preparation-bench__science.prefab` | 2.16 × 1.65 × 1.58 | Base / Analysis; Base / Infirmary; Mission / missing operative 001 / analysis lab |
| 10 | `chemical-analysis-station__science.prefab` | 1.86 × 1.80 × 1.38 | Base / Analysis; Mission / missing operative 001 / analysis lab |
| 11 | `specimen-storage-cabinet__science.prefab` | 1.95 × 2.00 × 0.96 | Base / Analysis; Base / Containment; Mission / missing operative 001 / analysis lab |
| 12 | `instrument-rack__science.prefab` | 1.71 × 2.00 × 0.89 | Base / Analysis; Base / Research; Base / Maintenance; Base / Tech Platform; Mission / missing operative 001 / analysis lab; Mission / last transmission 001 / Control room |
| 13 | `artifact-examination-pedestal__science.prefab` | 1.98 × 1.75 × 1.76 | Base / Analysis; Base / Tech Platform; Mission / missing operative 001 / analysis lab |
| 14 | `data-processing-terminal__science.prefab` | 2.19 × 1.75 × 0.87 | Base / Research; Base / Analysis; Base / Data Storage; Base / Communications; Mission / missing operative 001 / analysis lab; Mission / last transmission 001 / Control room |
| 15 | `energy-research-apparatus__science.prefab` | 2.08 × 2.00 × 2.25 | Base / Tech Platform; Base / Generator; Mission / last transmission 001 / Generator room |
| 16 | `scientific-equipment-cabinet__science.prefab` | 1.67 × 2.10 × 0.69 | Base / Analysis; Base / Research; Base / Maintenance; Base / Tech Platform; Mission / missing operative 001 / analysis lab; Mission / last transmission 001 / Maintenance shelter |

## Review and limitations

Detailed review and clean GLB roundtrips cover four representative props: research console, scanning chamber, cleaned specimen cabinet and equipment cabinet. The front/rear image is `review/four-reviewed.png`. All16 models received front/rear visual review; see `review/contact-sheet.png`, `review/rear-contact-sheet.png` and `cleanup-review.json`. All 16 prefabs passed Unity structural checks (mesh counts, UVs/normals, dimensions, material maps, colliders, LODs and missing scripts). Five focused catalog/assignment checks pass. Assignment/unassignment persistence passed using a separate test file.

The source has an extra rear cabinet behind the intended equipment cabinet. Its 62,132 triangles were excluded from the 16-item catalog and retained in `excluded/extra-rear-cabinet.glb`, `excluded/Extra-Rear-Cabinet.blend` and the unchanged original. All 344,468 source triangles are accounted for: 282,336 assigned to the 16 props before derived cleanup and 62,132 preserved separately. After cabinet trimming/capping, current LOD0 totals 282,182. No purchased assets were modified.

Meshy reconstruction retains its original surface softness, baked shading and occasional uneven edges. The specimen-storage cabinet's hanging lower edge has been trimmed and capped, with a corrected bottom-center pivot and its nominal height retained. A small misplaced pedestal detail was returned to the data terminal. `Pre-Cleanup-Masters.blend` preserves the earlier working meshes. The workstation stool stays with its workstation. Transparent-looking windows and screens remain source-textured surfaces, with no new hologram or emission effects.

LOD1 totals 162,599 triangles. Fifteen models accept measured reduction with maximum sampled surface error ≤12mm and bounds error ≤15mm; the 43,030-triangle equipment cabinet retains full detail at LOD1 because tested reductions did not meet the limits. This fallback is deliberate, not a claim that every LOD is optimized.

## Using the Room Art Lab

Open **Orionis > Art > Room Art Lab**. Search **Meshy Science** in the right-side asset panel. Analysis is selected and **Show assigned** is active. Use **Show all** for every prop in the pack. Drag props into the room preview, then move, rotate, scale or remove with existing controls. Assign/unassign changes persist per room; the one-time science migration preserves subsequent unassignments. Existing placements are not reseeded.

### Center, edge and corner placement

The right panel's **Placement snapping** controls offer **Free**, **Grid**, **Room Center**, **Room Edge** and **Room Corner**. Pick **Object anchor** (Automatic, Center, Front, Back, Left, Right or four corners), then drag/drop or move a prop. **Apply snapping to selected item** snaps an existing placement. Grid spacing defaults to0.25m. Existing saved positions remain untouched until moved or explicitly snapped. Anchor and snap mode are recorded on the placement; the current grid spacing is a tool setting.

**Automatic** uses center for grid/room center and the contact side for room edge/corner; rotated corner placement uses the rotated footprint to keep both sides inside the walls. Wall contacts include0.125m clearance (wall half-depth plus25mm). Explicit anchor choices let the user choose a particular local attachment point instead. Front means local+Z. Selected objects display cyan anchor points; an explicitly chosen anchor is yellow. Toggle **Show anchor points** to hide them. Cell seams inside a joined room are not wall targets; separate comparison groups stay separate. Irregular footprints use their real perimeter; when a bounding center lies outside the floor, center snapping falls back to the pointer's floor cell. Snapping aligns footprints; existing overhang warnings still flag oversized props or intentionally unsuitable explicit anchors. Rotation/scale edits can be followed by **Apply snapping** to re-seat the selected contact.

All16 prefabs expose these reusable transforms under **Placement anchors**: `Center`, `Front`, `Back`, `Left`, `Right`, `FrontLeft`, `FrontRight`, `BackLeft`, `BackRight`. They contain no renderer, collider or runtime script. Keep these transforms when promoting prefabs into the game. The room browser also derives equivalent preview anchors for other existing props without modifying purchased assets. GLB mesh exports remain ordinary self-contained meshes; the reusable attachment transforms are in the Unity prefabs.

Four focused snapping tests pass: nine-point/grid alignment and save roundtrip, open joined-cell seams and whole-room center, rotated corner clearance, and all16 prefab anchors plus actual room-fit checks on four models. Run `node unity/tools/room-art-lab.mjs test-snapping` against the independent lab if needed.

From Git Bash, at the repository root:

```bash
node unity/tools/meshy-furniture.mjs show-science
node unity/tools/meshy-furniture.mjs validate-science
node unity/tools/meshy-furniture.mjs open-science
```

Rebuild only if needed: `node unity/tools/meshy-furniture.mjs build-science`. Commands verify the Room Art Lab project descriptor. Do not redirect them to the game or character Editor.

## Request for the game chat

Integrate the prepared MeshyScience pack using the existing game art promotion/catalog workflow. Copy only the intended 16 prefabs and their LOD models, shared material and textures; exclude comparison content and the extra cabinet. Convert the lab shader to the game render pipeline as the previous furniture/warehouse packs do. Use `Data/manifest.json` and the lab starter assignments as candidate metadata, not gameplay equipment or room-service definitions. Preserve authored room footprints, construction tiers, connections and all campaign state. Preserve the nine Placement anchors transforms, bottom-center pivots and provisional scales, then review actual room clearances. Do not overwrite original source or purchased assets. No game project changes have been made by this handoff task.

## Evidence

- `unity-validation.json`: 16 prefab checks passed.
- `roundtrip-validation.json`: four geometry/UV/material/orientation roundtrips passed.
- `assignment-validation.json`: 16 catalog entries, 64 assignments, saved toggles passed.
- `manifest.json`: grouping, source hash, dimensions, scale, triangle counts and measured LOD decisions.
