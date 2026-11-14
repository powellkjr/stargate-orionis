# Captives, hidden-room entry and keyed game movement

## Hidden-room/Engage failure

The supplied0F6C161C.0204 debug state was loaded offline. It has an open hidden-
safe doorway, no conversation/field work/pending selection, and four able party
members. Both Move and Engage failed with `Invalid subject location or evacuation
evidence.`

Combat publication rebuilt the previously secured Holding guard's parallel Field
record from hit points alone, replacing CAPTURED with DOWN. Field validation then
rejected the new office encounter. Publication now resolves the same committed
combat-state effects as normal queries. Starting another battle preserves capture
and surrender receipts. In the exact screenshot state, Engage now starts the
office encounter; attempting the hidden safe starts the authored intrusion
encounter before entry. After resolving it, entry can proceed normally.

## Captive return and Holding

`CaptiveRecord` is persistent person custody, separate from cargo and staff.
Records retain mission/subject identity, label, source stage, sortie start, return
tick and a physical Holding room ID. All production CampaignState copy paths now
preserve them. Validation rejects duplicate identities, non-Holding destinations,
invalid source identities/timing and capacity overflow. Save36 has an optional
captives array; older returned sorties recover eligible secured people from their
retained source receipts when loaded. Original save files are never rewritten by
this migration check.

Extraction admits secured people with known secure Gate routes into free Holding
slots. Capacity comes from the shared room's existing occupant-place projection:
four per physical Holding room, independent of staffing or Group identity. New
captives never replace existing residents. Debrief reports who will enter Holding,
who lacks a safe route and who remains at source because Holding is full. The
retained returned sortie can admit remaining eligible people when capacity becomes
available, using the existing abstract debrief-recovery convention; no new hauling
duration, Tool charge or transport cost was authored.

Holding cells now display these people instead of looking in generic Cargo.
Cell details show persistent identity/source/return time. Captives & Loot shows
their Holding location; transferred people disappear from the offworld render.
Residents persist through ticks, saves and debug mission resets. A redeployed
mission does not respawn them as attackers or duplicate their capture.

## Keyed location and movement integration

`game-meshy-art.mjs` also stages the current mission's presentation into
`Resources/GameMapArt/mission-locations.json`. A saved mission `mapPresentation`
is authoritative, including deliberate deletions. If none exists, the existing
56-marker Missing Operative sidecar is the fallback. Unsaved Art Lab drafts are
not read or saved by the game.

`KeyedMissionLocations` resolves stable instance/furniture/approach keys and
room-local coordinates using the real Stage origin. It drives object positions,
NPC work positions/facing, target hexes and speaker bubbles. Furniture keeps its
authored facing/footprint and fits the promoted model uniformly; no gameplay
equipment, Services, inventory or Knowledge are created by the decoration.
Linked interaction markers are also found through their furniture key.

The game's presentation Navigation namespace adapts the existing Art Lab
`DestinationActorMotion` and `FurnitureNavigation`, removing Editor dependencies.
Local approaches avoid rotated furniture and walls, turn during travel and keep
the selected0.4-cell/second pace. Confirming work/talk can wait for its approach
and saved facing without extra campaign ticks; Engage stays an immediate combat
action. Abort stops the local approach. Goals are scoped to the sortie and room.
Door references and wall openings consume the same keyed door anchors; inter-room
visual routes use the actual door corridor and furniture-safe room legs.

Stage transitions remain domain commands. Cosmetic routing never grants doorway
access or exposes unknown rooms. If an absent/blocked visual route cannot connect
already committed Stage changes, the existing safe visual repositioning fallback
prevents a model from being stranded. This batch does not port the Art Lab's later
multi-actor traffic/yield coordinator; it routes against static furniture. Base
rooms have no equivalent authored destination sidecar in this batch.

## Changed areas and evidence

- Domain: `CaptiveRecovery.cs`, CampaignState and its production copy sites;
  `MissionCombat.cs`, `MissionField.cs`, `MissionTravel.cs`, `Expedition.cs` and
  `MissionManifest.cs`. Application extraction/admission and save codec.
- Presentation: Holding cells, extraction manifest, scene-actor presence,
  `KeyedMissionLocations.cs`, Navigation motion/furniture paths,
  `OffworldCharacterPool`, map references/speech/furnishings and structure doors.
- Art staging: `science-art-projection.mjs`, generated mission-locations resource,
  deliberate-deletion regression and new Unity metadata. Lab originals unchanged.
- Tests: extended `MissingOperativeAuditTests`, new `CaptiveRecoveryTests` and
  `KeyedMovementTests`; actual-control helper waits for keyed approaches.

The focused offline domain/save regression passes52/52. Final follow-ups cover
prior-resident replay, full Holding, duplicate/wrong-room/fractional-tick saves,
both complete loot routes and the original screenshot commands. Four production
movement checks run offline: all keyed approach points, rotated-furniture detours
and blended arrival, the original five-second trip, keyed anchors and real door
corridor traversal. Shared source/art/map checks pass41/41. Snapshot and art
projection freshness pass. Runtime/presentation compile; two existing presentation
warnings remain (validation harness path and unused RoomMapView field).

Native visual/actual-control tests were not run. No live Editor/API commands,
restore/reset, user save writes or screenshots occurred. The original screenshot
receipt remains unchanged. Next acceptance is the user's own ordinary game load
and playtest of hidden entry/combat, captive return and the keyed room layouts.
