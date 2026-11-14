# Offworld room area and crowding corrections — November 7, 2026

The user approved doubling the tile count of every offworld room, retaining
character scale and allowing more furniture along the walls in a following pass.
The earlier yard/Processing/lab screenshots also exposed blocked approaches and
walking animations on actors whose movement had yielded.

## Implemented result

Every tile becomes two adjacent tiles along X. This doubles floor area exactly,
with unchanged tile size, room height and character/furniture scale. Both authored
offworld maps are updated: Missing Operative has 90 tiles across ten stages
(previously 45); Last Transmission has 48 across six (previously 24). Stage IDs,
transition IDs, mission actions, objectives, conversation graphs and equipment
rules are preserved. All doors remain valid shared boundaries. Gate/yard width
expectations now reflect the enlarged geometry.

The Missing Operative presentation sidecar and normal game projection were
updated together. Furniture near a side wall retains its wall offset; linked
interaction approaches retain their offset from that furniture. Other positions
spread with the wider floor. Native-saved scene actor fallback coordinates match
the authored instance coordinates. No extra furniture is introduced in this pass;
the additional wall space is available for the requested furnishing follow-up.

ActorRoomLayout makes reservations stable across redraws. Authored NPC keys
reserve first, then four party parking places, then NPCs using fallback positions.
Parking avoids doorways and leaves passing gaps where actors stand. An interaction
uses a reachable nearby place with body clearance when an NPC occupies the key;
it does not require the wider gap used for party parking. Actors yield inside a
resolved doorway corridor, then regain room detours when they enter the destination.
The Walk animation requires actual movement, so a yielding actor idles.

## Files

- Authored maps: demos/shared/data/offworld/missing-operative-001.finalized.json
  and last-transmission-001.finalized.json.
- Saved presentation: demos/shared/data/map-presentation/missing-operative-001.json.
- Reusable geometry edit and tests: unity/tools/expand-mission-rooms.mjs and
  expand-mission-rooms.test.mjs; updated bootstrap-snapshot.test.mjs geometry checks.
- Game presentation: Presentation/Navigation/ActorRoomLayout.cs (+ Unity metadata)
  and Presentation/OffworldCharacterPool.cs under Assets/Orionis.
- Regression coverage: Tests/PlayMode/KeyedMovementTests.cs.
- Normal generated outputs: Data/Generated/bootstrap.json,
  Resources/GameMapArt/mission-locations.json and
  Resources/OffworldCharacters/catalog.asset.

The expansion helper is a transformation function, not an idempotent cleanup
command. It has already been applied once to these maps; running it on the result
would enlarge them again.

## Validation

22 offline C# checks pass using actual presentation/domain sources and Unity math
assemblies. They include all-room NPC/four-party reservations, repeat reservations,
occupied NPC approach/arrival, four crowded Holding interactions, idle-on-yield,
doorway-to-room handoff, furniture clearance and the existing avoidance cases.
A save made against reconstructed earlier map geometry loads into the new geometry
without changing expedition start tick, current tick, stage or party. This uses
in-memory data only and does not write or load the user's campaign.

44 Node map/projection/mission checks pass. They cover exact doubled area, no room
overlap, connected boundaries, retained IDs/rules and fixed furniture/work offsets.
C# compilation passes with the existing intermediate-path and unused field warnings.
Bootstrap freshness, game art freshness and scoped whitespace checks pass.
The isolated compiler also references the concurrent PropArt assembly as a separate
assembly, matching the game's assembly boundary; its source was not modified.

## Live evidence and remaining acceptance

Before editing the geometry, a read-only sample of the running Holding Area
collected 1,771 unique game frames over ten seconds: mean 5.6502 ms, median
5.5770 ms, p95 6.5459 ms, 89 draw calls (roughly 177 FPS by mean frame time).
This measures that sampled view, not the enlarged rooms or every combat scene.
The temporary Editor sampling callback removed itself at completion.

Read-only actor inspection reproduced conflicting destinations only .075 tiles
apart, below the .22-tile avoidance separation. Several Moving actors were yielding
with zero speed. New reservations and animation selection address those findings.
At the last live check, Unity had not loaded ActorRoomLayout into the current Play
assembly. Post-change native visual/gameplay acceptance therefore remains pending
Unity's normal reload; no forced import/reload, Editor restore, Play transition,
mission reset, campaign save write or screen capture was performed.

No canonical gameplay rule was invented. The provisional presentation choice is
to widen rooms along X; the user approved doubling area, not a particular aspect
ratio. Next: review native traffic after normal reload, then furnish the expanded
wall space while retaining clear doorway, circulation and work approaches.
