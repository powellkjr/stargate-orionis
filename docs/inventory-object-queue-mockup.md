# Inventory object queue — October 29 mockup

The initial October29 batch was design and read-only diagnosis. The user then
approved implementation; the October30 implementation follows below. Future
mockups should use PNG when sufficient; ask before building a demo.

## Proposed screen

- Inventory left; selected object data right. Allow full content height instead
  of the current short nested panels that clip list and detail content.
- Each object card owns its process bubbles, custody location and explicit
  processing, queue or blocking reason. Details retain findings and provenance.
- Sort by workflow advancement: ready to store, Analysis processing, Analysis
  queued, Receiving processing, waiting intake, then stored/completed. Within
  a phase, higher committed progress first, then stable manifest number.
- Reference: `<gate address>.<return tick>-Cargo#<manifest number>`. Allocate the
  manifest number once; do not derive it from the current list index. Keep the
  existing physical instance ID. The inspected mission has a destination ID
  but no authored Gate address, so the preview explicitly uses a placeholder.
  Return tick 19991 is verified from the expedition's extractedTick, not inferred
  from individual item recovery times. Preview contents are illustrative states.
- Recognized equipment offers Warehouse / Equipment destination radios;
  Workshop remains disabled. Unknown objects do not expose equipment routing.
- Base debug action: Reset object. Mission debug action: Reset mission.
  The preview changes sample state only.

## Proposed doctrine implementation contract

After Receiving, automatically reserve compatible Containment storage for an
unknown object if it fits, move custody there, and enqueue Analysis. Analysis
holds temporary custody while the Containment allocation remains reserved.
Containment does not perform examination. After identification, validate a
Warehouse allocation, or the selected Equipment Storage allocation for known
equipment, before releasing the previous reservation. Lack of compatible
capacity leaves the object in valid custody/storage with an explicit blocker.
Resource caches retain the existing direct Receiving unpacking path.

Do not silently add new storage categories, capabilities, recipes or automatic
roster searches. Destination choice is a future routing preference; changes to
already stored objects need an explicit transfer policy in implementation.

## Verified playtest causes and next fixes

Records are from persistent debug-states/06CEA35A.*.json.

1. **0088, Processing → Main Hall:** facility-room-codes-known is present.
   enter-code-door-mainhall-to-processing is stage-bound to stage-main-hall;
   MissionRoomActions filters actions by the current stage. Hacking is offered
   from adjacent sides, so reverse-side code entry disappears while hacking
   remains. Next: make existing door code actions reachable from either adjacent
   room, preserving their authored code and open-state requirements.
2. **0187, medical inspection / containment verification:** treatment and sample
   collection are complete. obs-holding-patient-symptoms requires MEDIC I / PER 6;
   unit-54 has Medic III cross-profession but PER 5. Cross-profession recognition
   already works. Missing shared-symptom-pattern then blocks
   verify-holding-containment. Next: show the actual PER requirement and current
   value in blocker text. Do not reduce the authored observation requirement
   without a separate content decision.
3. **0210, hacked security terminal:** hack-security-terminal is complete, but
   recover-terminal-wreckage requires wreckage. Hacking leaves hardware intact.
   The evidence archive has a separate collect-evidence-archive route; it does
   not require destroying the terminal. No intact-hardware recovery recipe is
   authored. Next: distinguish terminal wreckage from archive evidence in action
   labels and blocker descriptions; preserve authored recovery semantics.

## Verification

Preview-only browser checks cover script execution, object selection, destination
choices, sample progress and sorting, doctrine toggle, contextual reset, stable
references and responsive geometry. No Unity tests or screenshots are needed
for this design-only batch. Results are recorded in CURRENT_TASK.md.

## Approved implementation — October30

Implemented in CargoPanel, CargoRouting, QueueDoctrine/WorkforceState,
CampaignSession, the save codec and existing mission action/blocker views.
Inventory cards own their progress and show location/status. Stored/issued
objects sort last; the right column retains scrollable data and manual actions.
Known intact equipment offers Warehouse/Equipment toggles; Workshop is disabled.
The Base debug toolbar resets the selected object; select Mission to reset it.

Enable **Auto send unknown objects to Analysis** in Doctrine. Old saves default
this new routing preference off. Receiving is admitted through existing capacity
checks; resource caches keep their Receiving unpacking route. Unknown physical
objects reserve compatible Containment, queue Analysis, and move to the chosen
identified destination only when its allocation validates. Full Warehouse or
Analysis retains original custody and reservations. Existing automatic/manual
queue-start preference remains independent, with sticky Actors unchanged.
Known intact equipment may now move from Warehouse to Equipment Storage using
existing admission; unknown objects do not gain that route.

Manifest references are saved on extraction, retained through transfers/reset and
initialized for historical saves. No Gate address is authored; the source mission
ID explicitly stands in for that prefix. New references use the expedition's
return tick; historical objects without that receipt fall back to recorded
recovery time. Manifest numbers derive once from the full authored instance
catalog, never the filtered or surviving inventory list. Debug resource reset
archives already deposited outputs before clearing selected work, as mission
reset already does; resources, staff and other objects remain intact.

Door code actions now admit either adjacent side in projection, execution and
receipt validation. Medical Knowledge hints include the authored PER requirement
and the best qualified party PER. Terminal actions explicitly label wreckage and
distinguish it from the separate archive; authored gates remain unchanged.

Verification:12 focused offline C# checks and10 shared snapshot checks pass.
Runtime, infrastructure and presentation plus the adjusted existing UI test
compile offline. Live Unity UI/PlayMode behavior has not been visually verified
in this batch: no Editor actions, campaign replay or screenshots were performed.
