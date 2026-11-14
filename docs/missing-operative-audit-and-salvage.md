# Missing Operative audit, mission manifest and Workshop salvage

Implementation batch: October31,2026. No live Editor/API commands, mission reset,
restore, real-save writes, screenshots or PlayMode test run were used. Verification
uses offline domain/application commands, temporary in-memory saves, shared Node
checks and compilation of runtime/presentation plus existing UI walkthroughs.

## Branch and loot audit

The shared fixture has10 stages,10 doors,59 Recipes,9 dialogue scenes,35 nodes
and61 responses. The projection audit accounts for every Recipe and every dialogue
node/response. Existing Office graph traversal, checkpoint, purge, medical/Gate-pass
and resource walkthroughs cover the relevant branches and their save boundaries.
Six additional restraint Recipes were authored in the
[October31 follow-up](secure-captives-base-followup-2026-10-31.md), using the
existing restraint archetype for the remaining combatants.

Two added end-to-end command walkthroughs cover all ten physical cache/content
instances across valid mutually exclusive paths:

| Route | Recovery checked | Constraint checked |
| --- | --- | --- |
| Quiet terminal / return | Original crate/rifle, hidden-store crate/rifle, detached lab rifle, mining component and intact archive:7 physical instances | Terminal code resolves alternate access. Avoid office gunfire and hidden-safe intrusion to return with the still-local archive. |
| Destructive terminal / hidden safe | Original/store crates and rifles, lab rifle, mining component, safe intel/loot and terminal wreckage:9 physical instances | Office combat starts the existing purge; marked archive is destroyed and cannot be recovered. Hidden-safe intrusion/combat and Overseer restraint are exercised. |

Both routes perform lab search/characterization/detachment, medical care/sample/
containment, Overseer reporting, party Gate-pass delivery, operative evacuation,
extraction and Save/Load. Recovery preserves each payload/instance once; repeated
recovery is rejected. The separate resource-cache walkthrough covers field
inspection, extraction and once-only processing; full-store retry is also tested.

Marking a cache does not move it into party storage. This matters for the archive:
Security/Office gunfire can destroy it before extraction even after it was marked.
The audit preserves that authored rule. It does not promise every object can be
recovered in one sortie. Lab reports and Gate passes have their separate portable
record custody and handover receipts.

Generated caches now carry explicit authored `revealedWhen` predicates into the
runtime adapter. The manifest/action projection respects those predicates. The
mining component's `availableAfterState` instead controls recovery preparation:
it may be discovered before isolation, but recovery remains blocked until the
power feed is isolated. Availability is not silently reinterpreted as visibility.

## Captives & Loot

The existing Mission header button opens a real read-only panel. People and
Loot & records tabs show known entries, current location/status and selected
entry details in scrollable panes. Selection and scroll survive tick refreshes.
Opening/closing this view does not advance the mission.

- People: located operative evacuation state and captured NPCs. The later
  [Holding integration](captives-keyed-movement-2026-10-31.md) adds the newly
  requested captive return, capacity checks and persistent Holding custody.
- Loot: discovered caches, marked/recovered objects, current knowledge-based
  names, custody, fallback storage and resource processing. Unknown contents do
  not acquire advanced identity from their hidden Reality.
- Records: carried/handed-over lab reports and Gate passes, plus recorded field
  findings. These do not grant institutional Theory or manufacturing Patterns.
- A marked source that no longer meets recovery conditions reports the blocker.

The panel is scoped to the current/retained mission state, not a new global
campaign captive economy. Last Transmission remains paused. Its playable work
was not resumed by this audit.

## Warehouse -> Workshop -> Material

From Warehouse inventory, select the identified Mining component. Staff the
Workshop with a qualifying Technician I and an equipped TET1 (or an existing
configured Group Tool providing that Service), then use **Send to Workshop /
Salvage**. The action displays duration, output and whole-object consumption.

The shared provisional Recipe is `SALVAGE_MINING_COMPONENT_PROTOTYPE`:

- One complete, single-place mining component becomes10 M1 Material.
- Technician I, at most one TET1 Tool Service, no additional Room Service,
  two ticks, no Tool charge consumption.
- Output amount/family are user-authorized provisional tuning for the small
  component; this is not a general size-to-yield formula or a technology grant.

Room limits are projected from the current shared room schema: two physical item
places per Workshop, one active project per Room Group. They are not separate
Recipe tuning. Local/Group/Local Response staffing and personal-before-Group
Tool resolution reuse BaseWork. Actor identity sticks once work begins.

The same cargo instance moves in custody; its Warehouse allocation remains
reserved. Paused/blocked work keeps progress. Manual queue doctrine can require
Start from Operations. Finish-step staff transfers wait for the personal work to
finish, including across Save/Load; immediate moves leave partial work with the
original Actor.

If Material storage is full, completed work stays at2/2 without credit or
consumption. Expanding the Material store permits a later tick to commit exactly
10 M1, release the object's storage/custody and retain a consumed-instance receipt.
The original physical payload remains provenance; the consumed relationship is
explicit and the object leaves live inventory. Output credits balance against
persistent salvage receipts. Repeated ticks/reloads do not credit it again.
Salvage cannot be debug-rewound into a second physical input; other object resets
retain their existing behavior.

## Data, saves and files

Shared definitions: `demos/shared/data/workshop-salvage-prototype.json` and its
schema; mining component salvage capability in `item.json`; shared validation in
`demos/shared/js/workshop-salvage.mjs`. The snapshot exporter projects existing
room limits, explicit cache reveal predicates and the authored Recipe.

Domain: `WorkshopSalvage.cs`, `MissionManifest.cs`; persistent order copies in
`RecoveredCargo.cs`, staffing/tick integration, stock conservation, queue intent
and Operations history. Workshop work retains an optional persisted order on
Save36 and an exact authored Workshop fingerprint; old saves with no such work
remain valid. The exact pre-change cargo projection is pinned as
`unity/tools/fixtures/cargo-before-workshop-salvage.json`. Physical payloads and
mission fingerprints are not rewritten to manufacture progress or knowledge.

Readers/save codec validate timing, typed integer state, recipe fingerprint,
worker/custody relationships and once-only credits. Room upgrades and mission
selection preserve the shared salvage catalog.

Presentation: `MissionManifestPanel.cs` and header navigation; `CargoPanel.cs`
provides Workshop send/pause/progress/status beneath object details;
`BaseOperationsPanel.cs` supports queued/pause/resume work. Existing actual-control
UI walkthrough source was extended for manifest navigation without a capture.

Tests: new `MissingOperativeAuditTests.cs`, `WorkshopSalvageTests.cs` and shared
`unity/tools/missing-operative-audit.test.mjs`; existing Office, rescue, resource,
queue, save and staff-transfer cases were reused in the offline harness.

## Verification and remaining acceptance

Full focused regression45/45 passed before the final visibility/canonical-room
projection refinements. Final follow-ups pass5/5 branch/salvage and7/7
salvage/staff-transfer checks. These cover the refinements, Workshop
fingerprint/tick tamper rejection, manual queues, blocked-output retry through a
real Material-store upgrade and old-save migration. Shared source/projection/
branch checks pass30/30, and snapshot freshness passes. Runtime compilation has
zero warnings/errors; presentation and UI walkthrough source compile with zero
errors and two existing warnings (harness intermediate path, unused RoomMapView
field). The user's recorded inventory debug state also round-trips in memory
with9 cargo and the original file bytes unchanged.

The new screen/control source compiles, but visual and actual-control execution
remain for the user's own playtest or a separately authorized isolated run. No
live-state restore, reset or campaign replay is required by the delivered work.
