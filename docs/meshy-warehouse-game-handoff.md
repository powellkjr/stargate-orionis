# Game chat follow-up: warehouse equipment

Game integration update, October29: all nine cleaned alternatives are promoted
through `game-meshy-art.mjs` and the existing game URP/catalog builder (27 total
alternatives). Fifteen provisional decorative selections respect the lab's
current assignment removals. Base rendering and the unclipped processing UI
passed an actual PlayMode check; proof is in `artwork/game-3d-proof/`.
The historical preparation/request below is preserved for source details.

Prepared October28,2026. Adds nine prepared assets to the previous
[gate/furniture handoff](meshy-assets-game-handoff.md). Those earlier packs are
already promoted by the game chat; this new pack currently exists only in the
Room Art Lab. Preserve the existing native3D adapter and deliberate placements.

## Copyable request

> Continue the current game task and read `docs/meshy-warehouse-game-handoff.md`.
> Integrate the nine prepared Meshy Warehouse alternatives through the existing
> game Meshy promotion/catalog and native3D presentation, using the room mapping
> below. Extend the current staging/build/catalog support for this new pack;
> it currently handles only gates/furniture. Preserve original textures, convert
> copied materials to game URP and keep lab originals unchanged. Use the cleaned
> individual prefabs/FBXs, not the combined source with duplicate objects.
> Choose alternatives and placements as explicit provisional art; do not spawn
> all candidates or turn the scanner art into a new gameplay capability. Keep
> storage reservations, custody, inventory identity, Services, Knowledge, mission
> visibility and UI/movement rules authoritative. Verify rendering, fit and
> interactions in affected base/mission views and run relevant existing tests.
> Preserve current game saves, other work and lab independence; update the task.

## Source and import

Source root:
`unity/OrionisRoomArtLab/Assets/RoomArtLab/Art/MeshyWarehouse/`.
Suggested game destination: `unity/StargateOrionis/Assets/Orionis/Art/MeshyWarehouse/`.
The latter is proposed, not already imported by this workstream.

Each category has `__military`, `__sleek`, `__utilitarian` alternatives:

- `cargo-container`
- `storage-rack`
- `cargo-scanner`

For every ID, copy `Prefabs/<id>.prefab`, both `Models/<id>__LOD0.fbx` and
`__LOD1.fbx`, `Materials/MeshyWarehouse.mat`, `Textures/` and `Data/manifest.json`,
with matching metadata and GUID collision checks. Do not overwrite converted
game materials or deliberate edits during repeat staging. Do not import lab
Editor code, tests, scenes/rig, original GLB, Blender masters or comparison labels.

`unity/tools/game-meshy-art.mjs` currently whitelists two packs and two material
names. The game chat must add `MeshyWarehouse` and `MeshyWarehouse.mat` to its
appropriate promotion paths, then extend the existing game art builder/catalog
to recognize these nine IDs. Merely rerunning the old script does not import
them. Inspect `GameMapArtBuilder` and the current native3D art projection; do not
add a parallel presentation system. The lab builder is `MeshyWarehouseBuild`,
backed by shared `MeshyTexturedBatchBuild`; neither is a game runtime dependency.

The lab material reuses `Orionis/Art/Meshy Furniture PBR` from the earlier lab
furniture pack. Convert the game copy to existing URP/Lit rather than relying on
that built-in Surface Shader. Maps are `base-color.jpg` (sRGB), `normal.jpg`
(normal importer), `metallic-smoothness.png` (linear; metallic R/smoothness A).
The PNG already repacks source ORM B/G; do not invert it again. Source has no
authored occlusion texture. Preserve opaque/double-sided source appearance and
verify normals/back faces, as in the earlier furniture conversion.

Pivots are bottom-center; Y up, native front Unity+Z. Containers use provisional
X width1.2m. Racks/scanners use2.2m height; scanners extend roughly2.9–3m in X and
2–2.75m in Z. Preserve proportions and apply the game's cell/world scale once.
Each prefab has one coarse BoxCollider and two LODs. Treat collider/layer setup
as visual selection policy, not authored movement/cargo constraints. Source rack
contents are static decoration and must not create actual inventory items.
Conveyors/scanners have no authored motion, processing or gate behavior.

## Candidate mapping

All three families are candidates at every target in their category. Prefer
existing deliberate user choices; military is a possible provisional fallback.

| Category | Base definition IDs | Mission/Stage IDs |
| --- | --- | --- |
| `cargo-container` | `warehouse`, `material_storage`, `supply_storage`, `equipment_storage`, `ration_storage`, `receiving` | `missing-operative-001:stage-hidden-store`, `missing-operative-001:stage-outer-yard`, `last-transmission-001:relay-courtyard`, `last-transmission-001:relay-maintenance-shelter` |
| `storage-rack` | `warehouse`, `material_storage`, `supply_storage`, `equipment_storage`, `ration_storage`, `workshop`, `maintenance` | `missing-operative-001:stage-hidden-store`, `missing-operative-001:stage-processing`, `last-transmission-001:relay-maintenance-shelter` |
| `cargo-scanner` | `receiving`, `analysis`, `warehouse` | `missing-operative-001:stage-processing`, `missing-operative-001:stage-analysis-lab` |

There are75 candidate assignments, not75 physical props. Actual art metadata is
in the lab's `ProjectSettings/RoomArtAssignments.json`; current user removals take
precedence over the initial seed in `unity/tools/room-art-starter-assets.mjs`.
Lab `RoomArtPlacements.json` and comparison-board coordinates are not approved
game-world placements. Use existing game anchors/placement policy, avoiding
walls, doors, actor routes, numbered targets and current interactive cargo.
Add to/replace existing generic visual representations coherently, retaining
their IDs/actions. No duplication of physical recovered cargo or hidden targets.

## Cleanup, references and acceptance

The combined GLB contained a surplus shipping container, a second military
scanner linked by cable loops, and a rear military rack. The user requested
duplicate exclusion and removal of connecting loops. They remain in preserved
source, not in the nine deliverables. Exclusions total88,619 triangles; retained
LOD0 totals227,621 and LOD1 totals113,805. No source faces were cut. All nine
LODs pass the measured reduction limits; source irregularities and discrepancies
from the reference picture remain and should not be mistaken for import loss.

[Batch report and manifests](../artwork/meshy-warehouse-2026-10-28/README.md),
[overhead](../artwork/meshy-warehouse-2026-10-28/unity-overhead.png),
[three-quarter](../artwork/meshy-warehouse-2026-10-28/unity-three-quarter.png).
Source validation:27 clean reimports,9 prefab validations,46 lab Editor tests
and6 catalog tests pass. Game validation must be performed after promotion.

Game acceptance: nine alternatives resolve all meshes/maps/LODs in URP; selected
props appear at appropriate visible storage/Receiving/mission locations without
duplicates or removed rear models/loops; existing gates/furniture/CT walls remain
intact; storage/custody and actual-control interactions are unchanged. Run
existing focused regressions for affected routes and capture actual game views.
Follow AGENTS Play-mode/test-controller cleanup, preserve saves, and report any
missing placement anchor or unresolved material/mesh defect in the current task.
