# Art Lab game promotion — October31

Follow-up: [keyed locations, movement and captive return](captives-keyed-movement-2026-10-31.md)
now connects saved mission markers to the promoted models and actor approaches.

Promoted all16 reviewed MeshyScience room props through the existing game Meshy
pipeline. The game now has43 room-model alternatives:9 gates,9 furniture,
9 warehouse props and16 science props. No source/lab assets were edited.

The existing character projection was also checked:40 heads,18 bodies and32
accessories, with472 current dependencies and64 configured appearances. These
parts were already staged and used by the shared appearance runtime; this batch
does not replace saved appearances, profile pictures or equipment selections.
Unreviewed source headgear/candidate studies were not silently assigned to people.

## Game changes

- Science assets live under `unity/StargateOrionis/Assets/Orionis/Art/MeshyScience/`:
  16 prefabs,32 LOD FBXs, shared URP material/textures, source manifest and metadata.
  Source pivots, native scale, colliders, two LODs and all nine Placement anchors
  per prefab are retained. The excluded extra source cabinet is not imported.
- The copied science material uses the existing URP/Lit configuration, original
  base-color/normal/metallic-smoothness maps, linear packed data and normal import.
  There is no second roughness inversion. Lab shaders/materials stay unchanged.
- `Resources/GameMapArt/catalog.asset` contains the new alternatives,18 provisional
  room selections and7 mission-object bindings. All16 models are represented by
  the selections, which cover11 base room types and two current mission rooms.
  Some room types must be constructed before they can be seen in a campaign.
- Selected laboratory/science furnishings appear in Analysis, Research, Tech
  Platform, Infirmary, Receiving, Workshop, Containment, Maintenance, Data Storage,
  Communications and Generator, plus Missing Operative Analysis/Processing.
- Lab benches/log cabinets/parts shelves/sample racks/report terminal, the office
  security terminal and the medical sample source use distinct promoted props.
  Hidden-source visibility remains controlled by recognized mission state; the
  concealed mounted weapon keeps its existing discovery/identity presentation.
- Existing gate/furniture/warehouse choices remain stored. Rooms with science
  selections prioritize them over older generic decorations, use distinct real
  floor cells, retain uniform scale where possible and shrink uniformly only to
  fit72% of a floor cell. Small rooms show only the number of decorations they
  can fit. No extra capabilities, inventory, collision/navigation rules or hidden
  Knowledge are granted by these cosmetic selections.

`demos/shared/data/map-presentation/science-prop-selections.json` records the
provisional art choices. Current lab assignments gate room selections. First
promotion seeds these choices; later promotion preserves existing selections,
including an intentionally empty list, and respects lab unassignments. Native
catalog rebuilds read the generated `MeshyScience/Data/game-placements.json`.
Existing deliberate game material changes are preserved on repeat staging.

## Reproduction and files

From repository root in Git Bash:

```bash
node unity/tools/game-meshy-art.mjs
node unity/tools/game-meshy-art.mjs --check
node --test unity/tools/game-meshy-art.test.mjs
node unity/tools/character-appearance-data.mjs check
```

Staging now handles four prepared packs. `science-art-projection.mjs` creates the
science-only URP projection and serialized catalog references without requiring
an Editor stop/restart. It preserves pre-existing catalog references and checks
exact copied science dependencies; differing prepared dependencies are reported
for reconciliation rather than silently overwritten.

Runtime updates: `Presentation/GameMapArt.cs`, `MapWorldSurface.cs` and
`MissionMapView.cs`. Native rebuild: `Editor/GameMapArtBuilder.cs` handles all43
alternatives. `MissionPartyDockTests` adds science prefab/anchor/material and
irregular-floor placement checks. Existing native art assertions now expect43
alternatives. No renderer/project/package/gameplay configuration changed.

## Verification and limits

Six offline Node checks pass:43 exact prefab-root/GUID references;16 complete
science dependency sets and anchor/LOD/collider structures; URP PBR maps/import
settings; assignment/selection preservation; valid existing object targets; and
read-only idempotent freshness checks. Staging copied108 missing dependency files;
repeat staging writes none. The generated selection JSON and its metadata are
additional projection outputs. Character appearance and model-binding freshness
checks pass with no files rewritten.
Combined promotion/character regression passes14/14. One pre-existing temporary
staging fixture omitted the newly authored portrait PNGs; the test now copies
its referenced portraits too. Production portrait files/selections are unchanged.

Runtime, Editor builder and updated native walkthrough source compile with zero
errors and two existing warnings (validation harness intermediate path and unused
RoomMapView field). Native render/layout tests were compiled, not executed, so
this batch does not claim a new in-game visual acceptance pass. LOD/source cleanup
limits remain documented in `meshy-science-game-handoff.md`.

No game/Art Lab Editor API operations, Play transitions, restore/reset, campaign
loads/writes or screenshots were used. The asset/catalog integration is ready for
the game's next ordinary resource load. Last Transmission remains paused; no
new selections or mission work were added there.
