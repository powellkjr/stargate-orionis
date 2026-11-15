# Orionis Room Art Lab

Independent Unity **6000.5.2f1** project for room presentation. Open this directory
in Unity Hub, then **Orionis > Art > Room Art Lab**. No Play mode is needed.
The game and character Art Lab can remain open in their own Editors.

## Offworld map generator M1

Open **Orionis > Art > Offworld Map Generator**, or use **Offworld Map Generator**
in Room Art Lab. Pick Missing Operative or Last Transmission as a source for
Stage IDs and minimum content rectangles. Set a seed and select **HALLWAY**,
**ADJACENT** or **OPEN**, then click **Generate nominal map**.

The Stage map shows colored room footprints, Stage IDs and a reachability list.
HALLWAY uses blue main-hall cells, teal branches, white junction dots, dotted
gold hidden passages and red blocked doors; ordinary doors are mint. **3D preview** shows the same layout with door
openings or a continuous floor for OPEN. Change yaw, pitch or zoom there.
**Validate 100 seeds per pattern** checks 300 maps. Existing accepted output
survives window reload through its serialized preview snapshot.

Nominal generation produces geometry previews with all input Stages treated as
required major Stages. It carries no NPCs, loot, Recipes or executable objectives.
The separate content-review workflow below binds existing authored content. Minimum
content dimensions come from each authored footprint's bounding rectangle.
ADJACENT and OPEN allocate rectangular regions at the largest required slot
size. HALLWAY preserves each requested rectangle, places rooms on both sides
of a seeded bending main hall, and joins them through branches and junctions.
Ordinary corridor geometry belongs to the entry Stage footprint; hidden routes
extend their source Stage footprint, retaining authored identities without
inventing transit archetypes. Actual transitions and cardinal anchors remain
explicit. With enough rooms, separate outer-side passages provide a shortcut
and hidden-only access to a room whose ordinary door is blocked. Hidden paths
never intersect ordinary corridors or unrelated rooms. Small layouts omit
features they cannot support rather than blocking their only route.

Blocked/hidden state exists only in `trace.hallways` of this nonplayable preview,
not as canonical locks or discovery rules on mission data. Validation closes
blocked edges, checks all required rooms remain reachable and proves blocked
rooms are unreachable without their hidden route. Physical paths and door
endpoints are validated too. The 3D preview renders blocked edges as solid walls;
the Stage map is the debug view for hidden routes. Rerun Generate for older
serialized previews to get algorithm version2 and its route metadata.
Pinned directions, fixed placements and exact-shape constraints are deferred.
Unsupported request fields fail validation.

The generator shares Mission Author's canonical named random streams and uses
the existing Stage cells, cardinal transition fields and door-anchor metadata.
Its versioned generation envelope holds trace/provenance outside those records.
The review and integration boundaries are in
[the generator review](../../docs/offworld-map-generator-review-2026-11-14.md).


### M2 authored optional geography

The room lab **reuses the existing Mission Author**, not a Unity port of its
browser UI. `demos/shared/mission-author/` continues to own semantic admission,
Act/catalog policy, authority references and named random selection. The browser
Mission Author remains available. This lab supplies geometry, content placement,
clearance and review around those shared contracts; a semantic Draft is still
not an executable mission by itself.

Select **Missing Operative**, enable **Authored optional geography**, and click
**Generate nominal map**. Optional recess cells are green in the Stage map and
part of the same isolated 3D floorplan. The generated registry lists admitted
source environments and actual access/recovery Recipe IDs. Pick a **Realization
reference** and regenerate, or leave it seeded. For example, the existing
`hack-door-processing-to-lab` and `enter-code-door-processing-to-lab` methods
reference the same physical geography while retaining different Tool, Profession,
charge and knowledge/state requirements. Selecting either never executes it,
opens a door, grants Knowledge or chooses a party.

The initial optional geography is connected floor recesses within existing
Stages, not newly invented semantic rooms. It preserves every original floor
cell, Stage ID, nominal edge, anchor, content rectangle and hidden route. It
never duplicates a subject or physical payload, or silently moves existing loot
into new geography. Additions avoid other Stages and protected hidden-route
clearance. The prototype budget is up to two recesses, one per Stage, up to two
cells wide/deep; these are preview tuning values, not game rules.

The registry is derived from the authored Mission Author environment/purpose
bindings and compiled mission Recipes. There is no second editable canonical
registry. Unavailable Act policy, absent methods or missing destination context
produce diagnostics. Last Transmission currently has no Mission Author
environment bindings: its M2 result is UNRESOLVED and cannot export as enriched.
Disable the enrichment toggle to use its ordinary M1b handoff. No bridges, ropes,
lifts or other absent methods are fabricated from names or art.

M2 fingerprints its authority files; enriched export rechecks those as well as
the source mission. If a compatible enriched binding exists, static clearance
also walks to its optional recess destinations. Gameplay execution, dynamic
party traffic, site persistence and transition expiry remain separate work.

Git Bash examples, from the repository root:

```bash
node unity/tools/offworld-map-generator.mjs --seed m2 --pattern HALLWAY --enrich authored --out .testing/m2-preview.json
node unity/tools/offworld-map-generator.mjs --seed m2 --pattern HALLWAY --enrich authored --realization hack-door-processing-to-lab --out .testing/m2-hack.json
node --test unity/tools/offworld-enrichment.test.mjs
```

`--enrich authored` needs a single source-backed preview; it cannot silently
ignore batch or custom-request constraints. The reference registry and optional
additions live in `trace.enrichment`, outside the authored mission schema.

### M1b content and clearance review

**Review content on selected pattern** relocates the source instances and keyed
markers into generated content rectangles, preserving local offsets, facing,
instance IDs, physical payloads, furniture/activity references and all gameplay
contracts. White dots are people, purple dots are objects; authored furniture
and activity footprints are outlined, with IDs available on hover.
Missing instance positions use the existing browser presentation resolver and
are labeled accordingly. No new semantic content is authored.

A handoff keeps only the source's authored transitions and their IDs/state;
extra nominal edges are walled. All required source door pairs must have a
physical boundary. Preview-only hidden/blocked states have no executable
bindings yet, so those HALLWAY layouts report incompatibility instead of
silently replacing mission access rules.

For a supported example, select **Last Transmission**, enter seed **m1b**, and
click **Find compatible authored layout**. This searches at most4096 deterministic
ADJACENT candidates without relaxing source door dependencies. The actual seed
is shown (the example accepts `m1b:369`); direction/anchors follow the new
geometry. Failure returns UNSATISFIED, leaving the source untouched. Arbitrary
pinned/exact geometry constraints remain unsupported, not silently approximated.

Compatible candidates pass the shared mission compiler, presentation validator
and existing package projection, then the lab's `FurnitureNavigation` checks
actor/wall clearance, NPC separation, door approaches and routes to keyed work
positions. Other parked NPCs are obstacles. Counts and failures are shown.
This is static clearance, not a certification of dynamic four-person traffic.
Last Transmission currently has no authored furniture footprints: that gap is
reported explicitly and unspecified game furnishing is not certified. Add
footprints to a separate authored map copy to validate those obstacles.

**Export reviewed mission copy…** requires passing compatibility and native
clearance, checks the source fingerprint again, and validates a temporary file
before producing a new mission JSON plus `.review.json` with seed, algorithm,
source fingerprint, content provenance and clearance results. Existing files
and source missions cannot be overwritten. The copy is never installed into the
game or treated as a persisted generated site. The package projector now honors
validated explicit door anchors rather than choosing another touching cell.

Offline binding review, from the repository root in Git Bash:

```bash
node unity/tools/offworld-map-generator.mjs --source demos/shared/data/offworld/last-transmission-001.finalized.json --seed m1b --content compatible --out .testing/m1b-content-review.json
node --test unity/tools/offworld-content-binding.test.mjs
```

CLI output remains pending native clearance; it is a review envelope rather
than an installed or certified playable mission. `--content review` binds the
selected pattern and reports incompatibilities. Binding cannot be combined with
`--count` or `--request`, so it cannot silently drop a constraint.

From the repository root in Git Bash:

```bash
node --test unity/tools/offworld-map-generator.test.mjs
node unity/tools/offworld-map-generator.mjs --seed 104729 --pattern HALLWAY --count 100
node unity/tools/offworld-map-generator.mjs --source demos/shared/data/offworld/last-transmission-001.finalized.json --seed 104729 --pattern OPEN --out .testing/relay-map-preview.json
```

The optional `--request` file accepts `entryStageId`, `stages` and map bounds.
Each Stage requires `stageId`, an existing `archetypeId`, and integer minimum
`width`/`height`. Optional `label` is presentation text. CLI seed and pattern
override request values. Run `node unity/tools/room-art-lab.mjs test-map-generator`
against an open lab for the six Unity source/pattern integration checks.

For the Receiving layout trial, select **Receiving** and click **Preview Receiving
2.5×2.5 interior**. The base footprint remains one tile. Eight perimeter stations
surround a clear aisle. Six workers pause, work for a few seconds, and reserve
another station before leaving. Use **Restart six-worker rotation** to replay it
or **Replay doorway passing test** to isolate crossing traffic. A manual move
stops the rotation and lets you choose a **Use** destination.

Select any other base room and click **Preview furnished interior** for its
equipment layout. The full-size room presets each offer eight work positions
and the same six-worker rotation. The Gate Room includes a central gate and
the Cultural Platform has a central display. Hallway previews keep circulation
space and wall lighting. Work positions use the measured furniture bounds and
a half-world-unit clearance from their front edge.

## Mission Map Editor

### Test actors moving to markers

Open **Orionis > Art > Destination Movement Test**, or **Test actor destination
movement** in Room Art Lab. The **Demo room** has four disposable destinations
with north/east/south/west facings, so you can try it immediately without editing
or saving a mission. Select a destination and press **Move selected actor to
destination**. The rendered soldier faces its movement while walking, then
turns to the saved heading after stopping. The staged game controller
transitions between Walk and Idle and adjusts step cadence to travel speed.
**Arrived** means the motion model has reached the position and saved facing;
a command issued at the destination turns in place. The cyan arrow is the
marker's required facing; the actor's
yellow arrow shows its actual facing. Facing error should settle at 0°.

The motion model preserves the collision-checked route segments and the selected
travel pace. The preview uses the actual displacement for the rig's walking
heading and cadence. At workstations the preview layers the game's work gestures
over standing Idle, with leg and hip posture retained.
These are lab presentation controls, not campaign rules.

For your own markers, open a mission in Mission Map Editor, select a room or
destination marker and click **Test actor destinations** in its toolbar. This
passes the current draft, including unsaved marker edits, as a read-only snapshot.
After changing the draft, click the button again to refresh the test. The test
window's **Load mission** also reads saved mission JSON directly.

- **Add preview actor** creates another independent actor; choose which actor to
  command with **Selected actor**. Different actors can move to different markers.
- Set start X/Y/facing and **Place / reset selected actor**, or enable **Click
  floor to set actor start**. **Reset to start** cancels the destination and
  restores that actor's start; **Stop** leaves it where it is. **Pause** freezes
  the preview. Speed and turning-rate sliders affect only this lab.
- Drag the 3D view to orbit, scroll to zoom, or use the camera sliders. No Play
  mode is needed. North is +Z in the 3D preview, while map-local Y grows south.
  Map positions use the existing four-world-unit cell size; characters retain
  the game's map scale.

Movement stays within the selected room and avoids every **FURNITURE** marker's
rotated footprint with 0.1-cell clearance (0.4 world units). Continuous segment
checks catch thin/rotated furniture; a 0.125-cell search grid finds detours and
clear segments simplify the result. The blue line shows the selected actor's
planned route. Amber filled outlines are furniture blockers. Blocked starts,
destinations and unreachable commands report an error and preserve the previous
valid command. **Furniture demo** gives an immediate obstacle-avoidance test.
Actors also avoid each other with 0.22-cell separation (0.88 world units).
They take furniture-safe sidesteps at the selected speed or show **Yielding**
and fade to Idle when traffic blocks them. An occupied destination waits until
the other actor leaves, then resumes with the original saved facing. Placement
and reset reject overlap. **Actor avoidance demo** starts two actors passing
head-on; click it again to replay. Detours and necessary waits can add journey
time; unobstructed travel keeps the existing speed and blended turns.
Inter-room door access and campaign navigation remain separate. Bound instance IDs label authored references;
preview actors do not move or change those physical instances. Test actors,
routes, animation graphs and their isolated PreviewScene are discarded on close;
the window has no mission Save operation.

`node unity/tools/room-art-character.mjs` stages the game prefab's controller,
its dependent clips, and the game map character scale into the lab.
If a fresh checkout lacks the rig/clips, stage them and refresh only Room Art Lab.
Focused checks: `node unity/tools/room-art-lab.mjs test-movement`.
Actor traffic checks: `node unity/tools/room-art-lab.mjs test-actor-avoidance`.
Open the passing demo: `node unity/tools/room-art-lab.mjs actor-demo`.
For shared destinations, choose **Primary actor** (or **None**) and press
**Gather party at marker (4 places)**. With no primary, four actors reserve
nearby spots and face the marker. With a primary, that actor takes the exact
marker and its saved work facing; three companions gather facing toward them.
An actor already working there stays in place. The machine footprint still
blocks companion spots/routes, so gathering does not put actors inside it.

Green rings label each actor's reserved destination; magenta marks the primary.
Assignments minimise total route length and remain stable on repeated commands.
Six candidate spokes form a hexagon, spaced 60 degrees apart and oriented by
the marker's facing. Each spoke can extend from 0.45 to 0.85 cells; blocked
directions are skipped. Up to four
places are reserved; extra actors or actors without a usable spot wait. A freed
companion spot is offered to a waiting actor once clear. Replacing a primary
requires a new gathering command. If there is no usable spot the
command reports an error without replacing current commands. Individual move,
Stop, placement/reset and removal release that actor's reservation; **Cancel
gathering** stops the group. These are disposable lab controls, not new mission
data or gameplay interaction rules.

**Gathering demo** shows four inward-facing actors; **Primary + party demo**
shows a worker at the middle of a wide machine with three companions using the
clear rear hex directions. Click either again to replay.
Native helper commands: `gathering-demo`, `primary-demo`, `test-gathering`.
Open the verified lab window: `node unity/tools/room-art-lab.mjs movement-test`.
An optional marker ID sends the selected actor to that marker, for example
`node unity/tools/room-art-lab.mjs movement-test lab-east` in the demo room.
Movement-batch verification: 65 Unity lab checks (11 focused movement cases)
and 12 Node projection/mission checks pass. Live East arrival was reviewed at
position (2.25, 0.65), facing 90° with 0° error. No PlayMode test or campaign
operation was used. Staging also repairs the exact malformed built-in shader
reference from the first character-copy helper, without changing source assets.

### Rough room layouts and interaction positions

**Rough in rooms** in Mission Map Editor merges a provisional Missing Operative
layout into the current draft. **Room rough-ins** in the movement window merges
it into that window's read-only snapshot. Existing marker/type IDs and user edits
are retained. Neither button saves the source mission; use the map editor's
explicit Save/Save As when you want to keep your edited layout in mission JSON.
Click **Test actor destinations** after editing to refresh furniture and routes.

The [editable sketch data](../../demos/shared/data/map-presentation/missing-operative-001.json)
uses the existing marker schema: 56 furniture and actor-position markers across
all 10 current rooms. Gate platform, yard stacks/checkpoint, hall console,
patient beds/sample rack, mining equipment/cache, security counter, office
desk/terminal/archive, storage/safe cabinets and lab benches/mount/report console
have nearby approach positions. The Analysis Lab follows its actual L-shaped
footprint. These are dimensional/layout studies, not new objects or capabilities.
No Last Transmission sketch is authored while its game work is paused.

Actor destinations can reference a same-room **Furniture target**. **Face linked
furniture** computes the heading from the edited approach point; **Apply marker**
commits it to the draft. Linked furniture cannot be removed until its approaches
are unlinked/reassigned. Instance references identify the related authored subject;
the sketch does not move that subject's game `mapPosition` or change any Recipe,
Knowledge, custody, mission objective or save. Edit furniture dimensions/rotation
and approach offsets freely before promoting a layout into game presentation.

The movement window chooses clear actor starts automatically. Narrow gaps smaller
than actor clearance are blocked; the bounded search may also reject routes below
its sampling resolution. Obstacles are conservative expanded rectangles, not
mesh colliders. Furniture edits take effect when the snapshot is refreshed.
Checks: `node unity/tools/room-art-lab.mjs test-furniture` and
`node --test unity/tools/mission-map-editor.test.mjs`.
`node unity/tools/room-art-lab.mjs room-rough-ins` adds the sketches to the
currently loaded map draft (or loads Missing Operative if no draft exists) and
opens its Processing Room preview; it does not save the mission.
Furniture-batch checks: 76 Unity lab tests and 13 Node tests pass, including
reachability and linked facing for every sketched approach. Live review confirmed
the detour around a rotated table and arrival at 90° with zero facing error.

### Edit mission maps

Open **Orionis > Art > Mission Map Editor**, or **Open Mission Map Editor** in
Room Art Lab. This is a separate authoring window in this project, with no Play
mode or scene changes. It edits authored mission JSON, not campaign saves.

- **Load mission** opens an existing `*.finalized.json`. Both existing missions
  are supported as authoring inputs; opening Last Transmission does not resume
  its paused game integration. **Save As** is useful for working on a copy.
- Select rooms on the top-down map or by ID. Drag to move on whole grid cells;
  use X/Y/Width/Height and **Apply rectangular footprint / label** to resize.
  Moving preserves irregular footprints, explicit instance positions and local
  marker offsets. Resize may require repairing door connections or placements.
- Choose **Add room**, enter a unique ID and an existing authored archetype, then
  click empty map space. New rooms start as 2×2 hidden rooms; resize as needed.
  Remove only rooms without authored references. Deletion never cascades through
  actors, Recipes, objectives or other gameplay content.
- Use **Doors / connections** to add, select, reconnect or remove doors. Choose
  touching rooms, a cardinal direction and the shared boundary cell. Existing
  access/reveal rules stay intact; doors referenced by gameplay cannot be deleted.
- Create named marker types with **Actor destination** or **Furniture footprint**,
  width and depth in map cells. Choose **Place marker** and click inside a room.
  Select/drag markers (¼-cell snap), edit their labels, local positions and facing,
  or optionally bind an existing instance in the same room. Facing 0° is north;
  90° is east. Furniture footprints rotate with facing and show red when outside
  a room. Actor markers store destinations for future movement integration.
- Middle-drag/Alt-drag pans, the wheel zooms, **Frame map** fits the map, and
  Ctrl+Z/Ctrl+Y undo/redo. Uncommitted drags cancel with Escape.
- **Validate** and every **Save** run the existing mission compiler plus the
  [shared marker schema](../../demos/shared/data/mission-map-presentation.schema.json)
  and reference/footprint checks. Broken references, overlaps, invalid doors or
  out-of-room markers prevent Save. Node must be available to the Editor process.
  Existing destinations are backed up as `<mission>.json.map-editor.bak`.
  External edits since Load/Save are rejected; reload or Save As instead.

Markers/types and exact door boundary anchors live in optional root-level
`mapPresentation` metadata. Room cells and door connections update their existing
authored mission fields. Unrelated JSON fields and stable identities survive.
The game does not yet consume these marker destinations, furniture footprints
or exact door anchors; no runtime movement, collision, prop placement or Services
are added. Saved source edits need the normal game projection/import workflow;
the lab never operates another Editor or updates a running campaign.

Focused checks and opening the verified lab window from Git Bash:

```bash
node --test unity/tools/mission-map-editor.test.mjs
node unity/tools/mission-map-editor.mjs validate demos/shared/data/offworld/missing-operative-001.finalized.json
node unity/tools/room-art-lab.mjs test-map-editor
node unity/tools/room-art-lab.mjs map-editor
```

`map-editor <mission-path>` also loads a source file when the window has no
unsaved draft. `map-editor-state` reports only this lab's map windows and dirty
state; `compile-status` reports its compiler diagnostics. Verification for this
addition: 54 lab EditMode tests and seven focused/existing Node checks passed,
including native canvas input/undo and source-preserving mission round trips.

**Add character for scale** places the game's soldier in the current room at
its imported scale. Select it under **Placed items** to move, rotate, resize or
remove it alongside the props. It is a static idle reference, with no game
scripts or animation running. Existing object scales are retained. The same
reference is searchable under **Show all** as `Soldier scale reference`.
To stage its small dependency set on another checkout, run
`node unity/tools/room-art-character.mjs`; `show` also adds one to the current
Room Art Lab preview. Source copies stay local and original assets are preserved.

**Meshy Warehouse** adds nine textured containers, storage racks and scanner/
conveyors in military/sleek/utilitarian styles. Reviewed extra containers, rear
rack/scanner and connector loops are excluded; source originals remain intact.
Seventy-five first-pass choices populate storage/Receiving/Analysis and relevant
mission lists. Search `Meshy Warehouse` with **Assigned** selected, or run
`node unity/tools/meshy-furniture.mjs show-warehouse` from the repository root.
`build-warehouse`, `validate-warehouse`, `open-warehouse` build/check/view this
pack. [Batch report](../../artwork/meshy-warehouse-2026-10-28/README.md) and
[game-chat follow-up](../../docs/meshy-warehouse-game-handoff.md) have exact paths.
The original furniture and warehouse builders share `MeshyTexturedBatchBuild`;
all previews stay isolated from ordinary scenes.

The **Meshy Gates** pack adds nine separate gate/platform concepts, assigned to
Gate Room and both mission gate locations. Search `Meshy Gates` in the right
panel with **Assigned** selected, then drag a concept into the preview. Existing
move/scale/remove and assign/unassign controls apply. The source has no textures;
neutral gray and6m platform width are provisional art choices. The hanging skirt
under concept06 was removed at the user's request; original source is preserved.
See [batch report](../../artwork/meshy-concept-2026-10-28/README.md) for exports,
validation and the comparison image. From the repository root,
`node unity/tools/meshy-furniture.mjs show-gates` opens the assigned gate list;
`build-gates` rebuilds the prefabs and comparison rig, `validate-gates` checks them.

Joinable rooms now default to **Show all joins together**, arranged as
`A A B / A A B / C C D`: A is a 2×2 group, B a vertical pair, C a horizontal
pair and D a single room. Colors and labels distinguish their independent
perimeters. A small preview-only gap separates groups; it adds no gameplay
spacing rule. Only authored supported joins appear. Disable the toggle to
inspect one footprint at a time. Non-joinable/special rooms retain their own
authored footprint.

This first batch implements handoff Waves A/B with primitive modules. Select any
canonical room, an authored physical footprint or supported joined layout, and
an authored construction tier. Toggle exterior cell-edge doors; the 1×1 matrix
slider covers all sixteen combinations. Drag the preview to orbit, scroll to
zoom, or use the camera sliders. Vertical drag direction is reversed: dragging
down increases camera pitch. Select a semantic module from the dropdown to
highlight it and inspect its registration. Asset rows capture their mouse press
and start dragging before preview input, even when the first movement crosses
the divider. Orbit requires a press in empty preview space; sidebar drags cannot
start orbit underneath. Escape cancels pending asset/preview gestures.
Clear hides the preview; Regenerate
restores it; Reset restores the current room's single footprint and camera.

Doors split into two half-width leaves. **Door open amount** slides them sideways
in opposite directions into the wall; height stays fixed. At zero the leaves
meet at the center, and at one both clear the opening.

The right-side **Room assets** panel lists the audited local models, prefabs,
animations and registered sprites. Both side panels resize by dragging their
inner divider. Search matches names, packs and source paths; Category narrows
the list. Placeable Synty prefabs show textured 3D thumbnails; sprites show
their image. Animation/character/raw-model sources remain labeled references.
**Source** reveals the exact original file.
The extension distinguishes prefab and source-model entries with the same name.

**Assign to** contains all 22 base room types and 16 mission locations. Choosing
a base target also selects its room preview. Mission locations render their
actual authored Stage footprint and retain independent art choices.
**Show all** lists every candidate, **Show used** lists assets
assigned to any room, and **Show assigned** lists the selected target's choices.
Search and Category apply to each filter. **Assign / Unassign** saves immediately
to this lab's `ProjectSettings/RoomArtAssignments.json`, surviving window/Editor
reloads. A first pass of 231 assignments covers all 38 targets using the audit's
53 candidate assets. Initial choices merge once with existing assignments;
later unassignments stay removed. **Show assigned** is the default filter.
These are provisional art choices and grant no game capabilities.

Drag an entry labeled **Drag to place** onto the room floor to instantiate its
static art. Synty prefab models use their native scale and bottom-center
registration; 2D specialist sprites place as flat reference images. Click a
placed item and drag it to reposition; dragging empty space orbits the camera.
The **Placed items** selector also finds props that are obscured or outside the
camera view. Adjust Position X/Z, Rotation and Scale, or use **Rotate 90°**.
**Remove item** or Delete/Backspace removes the selected placement. Its asset
stays assigned for another attempt. Overhanging a room/group shows a fit warning;
this is a visual fit study, not gameplay placement validation.

Placements save immediately to `ProjectSettings/RoomArtPlacements.json`,
separately per room and layout (single size, A/B/C/D comparison or mission).
Switching target or restarting the Editor restores that layout's props.
Render-only instances contain no vendor scripts or physics. Their disposable
materials map the source atlas to this lab's built-in renderer; originals stay
unchanged. Disabled sprite candidates stay labeled and cannot be placed.

Floors, square junctions, three straight segments per exterior cell edge, centered
door frames and split sliding leaves are disposable PreviewScene objects. Joined
edges have no walls or internal posts. Each cell retains its coordinate. The
layout selector explicitly distinguishes one self-large physical room from a
group of 2/4 physical rooms. No gameplay state or normal scene is saved.

The lab reads a presentation projection of the same validated snapshot builder
used by Unity. It stages the game's pure `RoomJoinGeometry` source unchanged;
the game `RoomGroups` delegates its structural check to that source. Staff,
construction state and persistent grouping remain game responsibilities.

From the repository root in Git Bash:

```bash
node unity/tools/room-art-lab.mjs stage
node unity/tools/room-art-lab.mjs stage-assets
node unity/tools/room-art-lab.mjs --check
node --test unity/tools/room-art-lab.test.mjs
```

After staging, refresh this Editor. `status`, `refresh`, `open`, `test` and
`cancel-tests` on that helper
verify this project's automation descriptor before contacting its own Editor.
Run **Window > General > Test Runner > EditMode > Orionis.RoomArtLab.Tests**
for catalog/layout, all sixteen single-cell door masks, joined/special topology,
invalid-door and active-scene/preview-cleanup checks.
`stage-assets` copies the existing Synty Models/Materials/Textures/Shaders/Prefabs
into this lab's ignored `Assets/Synty/` tree, without scenes or vendor C# scripts.
It operates only on files, not either other Editor. Refresh this lab afterward.
Run it before the placement tests on a fresh checkout.

Verified: 40 Editor checks and three Node projection checks pass. Preview evidence
is in `../../artwork/room-art-lab-proof/`.

Preview dimensions (4-unit cells, 2-unit walls) are provisional art measurements.
Construction tier lights default on; the toggle hides fixtures for structure
review. Exterior non-door wall caps carry the simulator's inset reference study:
CT1 one amber 8-unit lamp, CT2 two cyan 6-unit lamps, CT3 one purple 16-unit
lamp, centered within a neutral 24-unit channel. The simulator's 128-unit tile
maps to the lab's four-unit cell. Each lamp has a fitted dark bezel, colored
emissive lens and bright core. Neutral corners, internal joins and entire door
edges stay clear. The cap placement makes the lamps visible overhead; emissive
materials do not cast light or require bloom. Door leaves are neutral metal;
structural geometry is identical across tiers. No canonical material or scale
has been established by these placeholder measurements.

Nine Meshy furniture designs are now available under **Meshy Furniture** in the
right asset panel, with 33 choices assigned to the relevant Infirmary/medical
mission, Receiving/Analysis and Workshop/Maintenance/Tech Platform lists.
See `../../artwork/meshy-furniture-2026-10-27/README.md` for the Blender master,
individual GLBs, comparison scene, exact assignment table and optimization
report. `node unity/tools/meshy-furniture.mjs show` opens the Infirmary's Meshy
choices; `validate`, `open` and `build` verify or inspect this isolated batch.

Later waves remain: structural-module/Synty bounds registration, full geometry
and lighting tuning, debug overlays, detailed furnishing presets and authoring
validation. Asset shortlists and free prop placement already persist.
Synty source assets currently live in `../StargateOrionis/Assets/Synty/`;
unchanged copies are staged into this lab only. The lab uses the built-in
renderer with preview-only atlas materials. This does not migrate game art.

### Prop placement anchors

The right-side **Placement snapping** controls align props by center, edge or
corner. Choose Free/Grid/Room Center/Room Edge/Room Corner, an Object anchor and
optional grid spacing, then drop/move a prop or use **Apply snapping to selected
item**. Automatic chooses the contact side; rotation and scale are respected.
Selected props show anchor dots. Existing saved positions are unchanged until
explicitly moved/snapped. Meshy Science prefabs contain nine named transforms
under **Placement anchors** for later game reuse; other props receive derived
preview anchors without modifying purchased sources. See
[science handoff](../../docs/meshy-science-game-handoff.md) for limitations and
`node unity/tools/room-art-lab.mjs test-snapping` for four focused checks.
