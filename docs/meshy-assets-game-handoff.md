# Game chat handoff: Meshy gates and room furniture

New warehouse batch follow-up: [warehouse equipment handoff](meshy-warehouse-game-handoff.md)
adds nine textured containers/racks/scanners with cleaned duplicate geometry and
base/mission mappings. This new pack remains in the lab pending game promotion.

Game integration follow-through: [native3D game presentation](game-3d-presentation.md)
and [review captures](../artwork/game-3d-proof/README.md) describe the promoted
game copies and current limitations. The text below preserves the original
source handoff; Last Transmission is art-preview verified pending its runtime.

Prepared October 28, 2026. The user wants the game chat to use the newly
processed assets. Primary addition: nine Stargate/platform concepts, including
the cleaned sixth concept. The previous nine textured furniture assets are also
ready for room presentation. All eighteen currently live in the independent
Room Art Lab; this handoff has not imported them into the game.

## Copyable request

> Continue the current game task and read `REPO_MAP.md`, `CURRENT_TASK.md` and
> `docs/meshy-assets-game-handoff.md`. Use the prepared Meshy gate/platform
> prefabs in the base Gate Room and the two mission gate locations, and the
> prepared furniture in the mapped base/mission rooms below. Promote their
> required model/texture/prefab dependencies from the independent Room Art Lab
> into the game and convert copied materials to the game's existing URP renderer.
> Use the cleaned concept06 exports, not the original combined GLB. Start with
> concept01 for gates and military-family furniture as explicit provisional art
> choices; preserve existing deliberate choices and expose alternatives through
> the existing presentation configuration where practical. Render one selected
> alternative at each intended location, not the entire candidate list.
> Integrate the visuals with existing room/mission presentation and retain the
> walls, sliding doors and CT lights already being integrated. Keep mission
> visibility, travel, gate interactions, movement, party action hexes, room
> identity and all authored gameplay rules unchanged. Art assignments are
> candidate lists, not physical inventory or Services. Do not import the lab UI,
> Editor code, comparison scenes, comparison-board positions or all Synty art.
> Verify actual in-game rendering, references, room fit and interaction behavior,
> run the relevant existing walkthroughs, and update the current task. Record
> provisional art placements and any missing spatial mapping rather than adding
> canonical data to make the art fit. Keep the Room Art Lab independent.

This is a follow-up to [the wall/door/CT handoff](room-structure-game-handoff.md).
Its earlier “structure only / no furnishings” scope described that earlier task;
this new request adds these assets without replacing the structural scheme.

## Exact sources

All paths below are relative to the repository root. The lab is
`unity/OrionisRoomArtLab`; the game is `unity/StargateOrionis`.

| Pack | Source directory in the lab | Contents |
| --- | --- | --- |
| Gates | `Assets/RoomArtLab/Art/MeshyGates/` | `Prefabs/` nine gate prefabs, `Models/` eighteen FBXs, `Materials/NeutralSourcePreview.mat`, `Data/manifest.json` |
| Furniture | `Assets/RoomArtLab/Art/MeshyFurniture/` | `Prefabs/` nine furniture prefabs, `Models/` eighteen FBXs, `Textures/`, `Materials/MeshyFurniture.mat`, `Data/manifest.json` |

Exact source root for gates:
`unity/OrionisRoomArtLab/Assets/RoomArtLab/Art/MeshyGates/`.
Exact source root for furniture:
`unity/OrionisRoomArtLab/Assets/RoomArtLab/Art/MeshyFurniture/`.

Each `Prefabs/<id>.prefab` references `Models/<id>__LOD0.fbx` and
`Models/<id>__LOD1.fbx`. Each root has a bottom-center pivot, two-quality
`LODGroup` and one simple `BoxCollider`; no Rigidbody or MeshCollider.

Suggested game destinations are `Assets/Orionis/Art/MeshyGates/` and
`Assets/Orionis/Art/MeshyFurniture/`. These are proposed destinations, not assets
already installed in the game. Check for existing imports before copying.
Preserve matching `.meta` files and dependency GUIDs when moving the batch
across projects, after checking for GUID collisions in the destination. If GUIDs
must change, rebuild/remap prefab references explicitly and validate them.
Do not duplicate a GUID within the same Unity project. Source lab assets stay intact.

FBXs are the prepared import route; no glTF importer or new Unity package is
needed. Do not copy `.blend`, original combined GLBs, source archives, test
assemblies, generated lab catalogs or `Editor/` scripts into game runtime.
The lab builders are references for prefab setup, not game runtime dependencies:
`Editor/MeshyGatesBuild.cs` and `Editor/MeshyFurnitureBuild.cs`.

## Gate alternatives and locations

IDs: `stargate-platform__concept-01` through
`stargate-platform__concept-09`, inclusive. Numbering follows the original
front-view sheet: left to right, top to bottom. No canonical civilization,
Technology Tier or Construction Tier is assigned to these styles.

All nine are candidates for each of these locations:

| Art target ID | Game presentation location |
| --- | --- |
| `base:gate_room` | Actual physical base room instances with definition `gate_room` |
| `mission:missing-operative-001:stage-gate-yard` | Missing Operative gate-yard Stage |
| `mission:last-transmission-001:relay-gate-clearing` | Last Transmission gate-clearing Stage |

Default recommendation: concept01 at each gate location until a deliberate
style is chosen. That is a temporary visual choice, not authored game truth.
Do not spawn all nine together or interpret 27 candidate assignments as 27 gates.
Replace/align the existing visible gate representation instead of stacking a
second gameplay gate. Keep its existing target, selection and travel authority.
The new model includes the platform/ramp and ornamental details; it contains no
event horizon, opening animation, collider-based travel logic or new interaction.

Concept06 is already cleaned in `Models/` and `Prefabs/`. At the user's request,
8,060 triangles of stretched ice-like geometry were removed below its platform;
the full mesh is now 43,494 triangles. The hidden trimmed underside remains open.
Do not reimport the original combined source to undo that cleanup.

## Furniture alternatives and room mappings

Each category has three alternatives named exactly
`<category>__military`, `<category>__sleek`, `<category>__utilitarian`.
All three are available for every target listed in that row. Military is a
provisional first-pass default, not a room capability or tier mapping.

| Category | Base definition IDs | Mission and Stage IDs |
| --- | --- | --- |
| `medical-bed` | `infirmary` | `missing-operative-001:stage-holding-area`; `last-transmission-001:relay-maintenance-shelter` |
| `inspection-table` | `receiving`, `analysis` | `missing-operative-001:stage-analysis-lab` |
| `fabrication-workbench` | `workshop`, `maintenance`, `tech_platform` | `missing-operative-001:stage-processing`; `last-transmission-001:relay-maintenance-shelter` |

These are 33 art candidate assignments. A shared mission shelter has both bed
and workbench candidates; that does not authorize extra medical/workshop
Services. Place furniture through existing presentation slots/anchors where
available and preserve actual beds, staffing, custody and work-state authority.
The furniture styles do not grant Human/alien manufacturing Patterns or Knowledge.

Current editable art choices are in
`unity/OrionisRoomArtLab/ProjectSettings/RoomArtAssignments.json`.
The seeded mappings above come from `unity/tools/room-art-starter-assets.mjs`;
consult current choices if the user has since assigned/unassigned alternatives.
`RoomArtPlacements.json` is a lab study: positions are room/layout-specific,
and `comparison` records belong to an A/B/C/D board. They are not approved
game-world coordinates or placement instructions.

## Materials, scale and rendering

The lab uses the built-in renderer; the game currently declares URP17.6.0.
The lab furniture Surface Shader and gate Standard material need conversion
on the game copies. Do not change global pipeline settings or edit lab originals.

- Furniture: original base color, tangent-space normal and metallic/roughness
  maps are preserved. Use `base-color.jpg` as sRGB base color;
  `normal.jpg` as a normal map; `metallic-smoothness.png` as a linear metallic
  map, metallic from R and smoothness from A. The derived PNG already converts
  original glTF metallic B / roughness G into R / (1-G); do not invert it again.
  Configure the corresponding URP/Lit properties/keywords and normal scale.
  Preserve opaque, double-sided rendering and check back-face lighting against
  the lab reference. Source authors no occlusion map; do not treat ORM red as
  an authored occlusion input. White tint preserves the original colors.
- Gates: source has no materials, UVs, textures or vertex colors. Use a neutral
  gray URP/Lit material initially (lab gray0.5, metallic0, smoothness0.25).
  Do not claim that source textures were lost or fabricate textured details.
- Native front is Unity+Z, height is Y, ground plane X/Z. Bed long X axis is
  provisionally2.1m; tables/workbenches2m; gate/platform X width6m. Preserve
  proportions. Gate depth varies around5.3–7.5m and height around3.9–5.6m.
  Confirm those bounds against the actual room, door clearances and camera;
  the cleaned sixth variant is approximately5.54m high.
- The lab structure cell is4 units. If the game presentation uses another
  cell scale, map positions and object scale consistently; do not multiply by
  four twice or change authored room footprints to fit a model.
- Render one LOD at a time. Furniture totals195,850 LOD0 /97,918 LOD1 triangles.
  Gates total380,032 /331,790. Gate concepts02/04/06/07/08/09 retain full-quality
  geometry in LOD1 because reduction exceeded measured error limits. LOD1 is not
  guaranteed to be smaller. Initial transition heights are0.15 and0.025; check
  overhead/orthographic readability and culling in the actual game camera.
- The root BoxCollider is a coarse selection envelope, not an authored movement
  obstacle. Keep decoration from blocking UI, character movement, doors or gate
  travel; use the existing game selection/layer policy rather than silently
  adding physics constraints. Open/generated surfaces remain in these assets.

The current game uses Canvas-based room/mission UI. Inspect
`Presentation/RoomMapView.cs`, `Presentation/RoomInteriorView.cs`,
`Presentation/MissionMapView.cs` and `Presentation/Structure/` before choosing the
existing rendering adapter or an isolated game render surface. A prefab asset
alone will not appear on a Canvas. Runtime must not depend on `UnityEditor`,
`PreviewRenderUtility` or the lab window. Preserve party/card raycasts, door
clicks, orbit/pan input and the existing indoor/outdoor distinction.

## References and acceptance

- [Clean gate comparison](../artwork/meshy-concept-2026-10-28/unity-comparison.png)
  and [gate report](../artwork/meshy-concept-2026-10-28/README.md).
- [Furniture overhead](../artwork/meshy-furniture-2026-10-27/unity-overhead.png),
  [three-quarter](../artwork/meshy-furniture-2026-10-27/unity-three-quarter.png)
  and [furniture report](../artwork/meshy-furniture-2026-10-27/README.md).
- Per-pack `Data/manifest.json` provides exact dimensions, IDs and triangle counts;
  batch `blender-validation.json` and `unity-validation.json` record source checks.

Before handoff, the lab passed44/44 Editor tests,5/5 catalog/assignment tests,
27/27 clean gate export reimports and27/27 furniture export reimports. These
checks do not establish game integration or URP compatibility after promotion.

Game completion requires:

1. All eighteen alternatives import with resolved mesh/material/texture references,
   correct pivots/scale and no missing scripts or magenta rendering in URP.
2. Actual base Gate Room and both mission gate locations show the selected gate,
   including visibility rules; concept06 has no hanging skirt. Verify mapped
   furniture in at least base Infirmary/Analysis/Workshop and relevant mission
   medical/lab/processing/shelter views. Record deliberate style/placement choices.
3. Existing wall/door/CT visuals remain coherent. Movement, visible gate targets,
   travel, party action hexes and room controls remain usable. No hidden rooms or
   targets become visible merely because an art mapping exists.
4. Existing focused base/mission walkthroughs pass, including the ordinary rescue
   route where affected. Follow AGENTS test-controller/Play-mode cleanup and
   Bootstrap restart rules. Preserve user saves, authored rules and lab assets.
5. Update `CURRENT_TASK.md`, navigation if needed, and report actual game captures,
   tested routes, unresolved spatial mappings and remaining material/mesh defects.
