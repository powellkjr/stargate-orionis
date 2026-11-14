# Game 3D maps and Meshy art

October 28, 2026. `MapWorldSurface` renders native meshes through a game URP
camera into each Canvas map. Walls, door leaves, CT lamps, floors, furniture and
mission characters share that camera/depth buffer. Numbered targets and room
labels remain UI; their positions come from that camera's world projection.
Dragging changes camera yaw/pitch; both maps now use the reversed vertical input.
Approved October29 scale comparison: character models use0.6 and the selected
gate uses1.05 relative to their imported prefab scales. Gate scale bypasses
automatic footprint shrinking so it matches the Room Art Lab comparison.
The base map's room labels remain at their physical room centers during orbit,
zoom and minimap pan. The construction planning editor remains a 2D editor.

`GameMapArt` in `Resources/GameMapArt/catalog.asset` contains all forty-three
prepared alternatives and editable selections. Initial selections are gate
concept01 and military furniture. One selected alternative is rendered per
mapped category/location; the existing Art preference controls furnishings.
The isolated Room Art Lab and its assignment/placement studies are unchanged.
The [October31 science promotion](art-lab-game-promotion-2026-10-31.md) adds16
science alternatives,18 selected room decorations and7 mission-object bindings.
Science rooms use separate floor-cell anchors with uniform fit; small rooms
prioritize selected science props while retaining other catalog choices.

Reproducible dependency promotion:

```bash
node unity/tools/game-meshy-art.mjs
```

The helper checks destination GUID collisions and copies missing prepared
FBX/prefab/material/texture/data dependencies, preserving existing game edits.
In the game Editor, **Orionis > Art > Build game Meshy materials and catalog**
converts only these copied materials to URP/Lit and validates forty-three prefab
references. Furniture, Warehouse and Science use original base/normal/metallic-smoothness maps; gates
use neutral gray because their source has no textures. The cleaned concept06
FBXs are retained. No renderer/package settings or original lab assets change.
The stager also projects the science material/catalog offline without requiring
an Editor restart; `--check` verifies copied dependencies and projection freshness.

Presentation uses four world units per original map square, with the base's
half-cell structural horizontal coordinates converted consistently. Walls keep
their authored module height. Props use source scale where they fit and uniform
downscaling inside the mapped footprint; these provisional placements establish
no storage, Services, pathfinding obstacles or new gameplay dimensions. Art
colliders are disabled, and UI controls retain interaction authority.
Single props use measured rear clearance so centered room captions do not hide
the only bed/table; caption backing remains translucent. Warehouse props use
small edge anchors, disabled colliders, and current lab candidate assignments.
One selected alternative is used at each of fifteen provisional targets; static
rack contents and scanner art provide no inventory or execution capability.

Mappings cover base Gate Room/Infirmary/Receiving/Analysis/Workshop/Maintenance/
Tech Platform, Missing Operative Gate Yard/Holding/Analysis/Processing, and the
Last Transmission Gate Clearing/Maintenance Shelter. Last Transmission runtime
is unfinished WIP and was stopped at the user's request on October29; its three
domain routes passed, but actual-control/visual acceptance remains deferred. Mission
furniture appears only in recognized, visited rooms. Missing mission CT remains
unauthored and is not inferred.

Office/security dialogue now includes authored entry/return variants, Knowledge
and report-custody requirements, suspicion/hostility branches and existing combat
references. Report handoff and dialogue event emission retain history receipts;
event delays use their saved tick and do not restart on Load. The existing
evidence-purge event bindings are evaluated from those receipts. This is the
dialogue event bridge. Gunfire receipts now come from persisted combat rounds;
guard escape and broader campaign event systems remain outside this batch.

The shared container benchmark is now called **Material cache** after Receiving,
as requested. It and its rifle remain separate physical instances; no extra
weapon or material conversion yield is invented. Completed Analysis identifies
the coil rifle from its authored inherent identity evidence. Ancillary technology
bindings are not additional identity requirements; missing instance evidence
still blocks identification. No institutional Theory/Pattern is granted.

Save36 adds timestamped dialogue receipts. Exact pre-Office mission and old cargo
label projections are pinned for bounded compatibility with saves through35.
Older receipts retain their historical shape. Preview/capture and automated
walkthroughs use temporary saves; the user's campaign slot is not rewritten.
The exact historical single-cache label projection is also retained through
schema31, including the user's schema30 slot; unrelated cargo edits still fail.

Review evidence and validation results: [game captures](../artwork/game-3d-proof/README.md)
and the active entry in [CURRENT_TASK.md](../CURRENT_TASK.md).
