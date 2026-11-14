# Game actor avoidance and prefab cleanup — October 31, 2026

Implemented in the existing game presentation. Campaign actions, access, custody,
Recipes and saved mission progress remain authoritative and unchanged.

## Movement and markers

`Presentation/Navigation/ActorAvoidance.cs` projects the reviewed Room Art Lab
algorithm into the game namespace. `OffworldCharacterPool` steps visible actors
once per frame on a shared clock, including stationary blockers. Render queries
only read motion. Swept separation prevents swapping/tunnelling; walkers detour
on clear room floor or yield. Idle fleets skip prediction work. Prediction copies
share immutable routes instead of copying each route repeatedly.

Resolved room transfers retain the actual keyed doorway corridor, including
queued route tails. Corridor walkers yield instead of detouring through another
wall. The established room-transfer pace remains 4 cells/second; local approaches
retain the reviewed lab pace of .4 cells/second and blended facing. An occupied
interaction point uses a nearby reachable, unoccupied approach facing the subject.
Formation spawn candidates also avoid overlap after furniture clearance nudges.
These are disposable presentation positions, not new campaign movement rules.

The normal art projection is current: 56 saved markers, including 30 actor
or interaction destinations. Guards, Reynolds, workers, patients, operative,
overseer and equipment/work approaches consume those positions and facings.
Saved layouts continue replacing the fallback layout, including deletions.

## Performance changes

- `Domain/MissionCombat.cs`: weak cache per immutable CampaignState avoids
  replaying combat history for every health/target/pose query. New campaign
  states are independently validated; candidate combat commits still replay.
- `Presentation/KeyedMissionLocations.cs`: reuse furniture navigation per
  presentation document/map identity and room; invalidate on replacement.
- `Infrastructure/CampaignDebugTrace.cs`: compare state identity and the small
  mutable session/UI projections before serializing/parsing/hashing a full save.
  UI/reference/portrait changes still produce linked diagnostic records. Cache
  metadata is updated only after a successful capture or an identical payload.
- `OffworldCharacterPool`: the shared 3D surface no longer allocates an unused
  portrait camera and render texture for each newly created rig. The legacy
  portrait path creates them lazily when required.
- `Presentation/ActorPrefabOptimization.cs`: prune unused modular mesh leaves
  on rebuild and after applying runtime appearances. Preserve referenced bones,
  proxies, equipment, enabled meshes, LOD renderers and component-bearing branches.
  No mesh decimation, Avatar optimization or vendor-art modification is performed.

## Repeatable prefab routine

From the repository root in Git Bash:

```bash
node unity/tools/optimize-actor-prefabs.mjs
node unity/tools/optimize-actor-prefabs.mjs --check
```

Only project-owned generated prefabs under `Resources/OffworldCharacters` are
eligible. The offline routine removes empty, known body/head leaf GameObjects
and their Transform documents/parent links only when nothing else references
those leaves. Retained file IDs, GUIDs, skeletons and components are preserved.
`OffworldCharacterImporter.CreateProfile` applies the equivalent conservative
native cleanup before saving future generated profiles. Runtime cleanup also
removes disabled obsolete modular mesh leaves after a configured appearance
replaces them, while retaining all protected bones and LOD renderer references.

Applied cleanup: **9 prefabs; 198 empty branches removed; 477 -> 279 explicitly
serialized Transforms; 187,484 bytes saved**. A repeat pass made zero changes.
Imported/nested FBX skeleton transforms are separate from that serialized count.

## Evidence and limits

One read-only live diagnostic before implementation found four actor rigs with
643 descendant Transforms, eight enabled active skins and four unused portrait
cameras. Editor-wide allocated memory was approximately 1,399 MB. The sampled
frame was approximately 411 ms; a single eval-time sample is not a sustained
frame-rate measurement and does not attribute all memory to these actors.

An isolated managed benchmark used the actual Domain code and 10,000 repeated
queries of a one-round active battle. Direct replay took 302.6901 ms and allocated
92,560,120 bytes; cached inspection took .3195 ms and allocated zero bytes after
warmup. This measures that hot path, not rendering or overall game FPS.

Validation:

- Presentation/importer/native test source compilation: passed, zero errors;
  existing MSBuild intermediate-path and unused RoomMapView field warnings remain.
- 17 offline movement checks: passed (10 existing lab avoidance scenarios projected
  into game, four keyed route/facing checks, shared-clock read purity, doorway
  corridor stepping and cache invalidation).
- 13 focused combat/captive/loot checks: passed, including immutable-state cache
  invalidation, combat replay/save outcomes and secure/return custody branches.
- Four diagnostic capture checks: passed with workspace-local temporary storage;
  the first sandbox run denied temporary file moves outside that directory.
- 45 Node checks: passed (prefab optimizer safety/idempotence, art projection,
  marker editor, bootstrap and Missing Operative interactions).
- Bootstrap, game art projection and all 472 appearance dependency checks: passed;
  54 personnel and 21 NPC profiles retained.

No Editor restore, mission reset, Play transition, campaign save write or screen
capture was performed. Initial live inspection was read-only. Native visual and
sustained FPS verification remain a follow-up after Unity naturally imports and
recreates the affected views. No canonical architecture ambiguity was encountered;
nearby approach spots and doorway yielding are explicitly presentation-only.

## Requested live gameplay verification attempt

Read-only inspection of the user's current scene confirmed that Unity is playing,
not paused or compiling. The one active `PrototypeBootstrap` in Bootstrap has a
null `Session`; the existing character pool has zero rigs and no world surface.
Base UI text remains visible. The new avoidance type is loaded in the assembly,
but there are no live actors to exercise. The sampled idle frame was 5.32 ms;
that is not evidence of normal simulation/render performance or avoidance.
A script reload losing nonserialized runtime state is a possible explanation,
not a verified cause. No state reconstruction, load, restore, reset, Play-mode
transition, campaign mutation or screen capture was attempted. Live verification
remains blocked until the user resumes a working mission/map view.
