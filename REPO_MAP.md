# Repository Map — start here

Two separate Unity labs (project folders stay stable for saved references):

- **General Art Lab** — `unity/OrionisArtLab`: reusable modular characters,
  animations/rig diagnostics, accessory fitting, prop comparisons and recoloring.
  Owns `Assets/ImportTests/HeroSaver/` (moved out of the game with Unity GUIDs).
- **Game Content Lab** — `unity/OrionisRoomArtLab`: personnel/NPC appearance
  authoring, room assignments, missions/maps, generation and movement sandbox.
  Personnel editor/store now live in `Assets/ContentTools/Editor/`; prepared
  `CharacterAppearances` assets are consumed from General without changing
  shared `demos/shared/data/character-appearances.json` or mission/save paths.
- **Playable game** stays in `unity/StargateOrionis`, separate from both labs.

Launch from the repo root with `bash "unity/General Art Lab.sh"` or
`bash "unity/Game Content Lab.sh"`. Each Editor has its named **Orionis > … >
Home** menu. **Open** does not rebuild or start Play; **Start Preview** is
explicit. `unity/tools/labs.mjs` targets and checks the correct project;
legacy launcher filenames remain compatible. The current two-lab guide is
[the organization guide](docs/art-lab-organization-plan-2026-11-15.md).

General's capture import window invokes `herosaver-captures.py`, the existing
external HeroSaver parser, then append/neutral-hand/grip/placement staging and
Unity installers in order. Canonical module IDs and bases are preserved.
`character-appearance-data.mjs stage-content` refreshes Content's prepared
appearance assets; normal `stage` still publishes the game projection and
refreshes Content. The content Editor retains its built-in room renderer;
reusable character shaders include an equivalent built-in color-channel pass.

Shared physical presentation scale is authored in
`demos/shared/data/game-scale.json` (metres, room shell, actor reference, and
default furniture/gate scale). `node unity/tools/game-scale.mjs` updates the
Unity projections for all three projects, and `--check` verifies freshness.
Existing mission footprints and room placement overrides retain their own sizes.

HeroSaver isolated character import lives in
`unity/OrionisArtLab/Assets/ImportTests/HeroSaver/`. Its README describes the
Generic prefab, diagnostic scene, URP texture packing and evidence renders.
`unity/tools/herosaver-import.py` stages the supplied handoff and checks source
hashes with `--check`; `herosaver-inspect-blender.py` samples source UV alpha.
Use **Orionis → General Art Lab → Home** for current character tools;
Maintenance and Legacy Experiments contain generated-asset and historical tools.
The diagnostic also has Idle/Walk/Crouch/LowReach and modular slots.
`HeroSaverMotionImport.cs` configures a separate Humanoid reference with
Unity's T-pose correction. `herosaver-modular.py` stages the modular chest,
partial body references and character-space weapon assets. Its `--check`
verifies source hashes and packed maps. The `Modular/` subfolder contains
attachment prefabs, reference/motion reports and whole-leg comparison meshes.
`HeroSaverDeformationImport.cs` upgrades thigh/shin weights across clothing
layers and installs per-item palm pivots with grip calibration controls.
`HeroSaverKneeImport.cs` supplies a separate knee-aligned Humanoid avatar,
rest-preserving bindposes and a previous-preview prefab for comparison.
These are isolated review candidates.
The `Exports/` library adds five supplied modular sets to both preview rigs.
`unity/tools/herosaver-exports.py` stages/checks inputs;
`HeroSaverExportImport.cs` installs slot choices, outfit buttons and hand
attachment prefabs. The HeroSaver README describes the review controls.
`herosaver-appearance.py` scans full captures for head/hair/face parts and
usable color atlases; its Blender companion exports head-bound modules.
`HeroSaverAppearanceImport.cs` installs them and flags missing source colors.
`Exports/appearance-manifest.json` records capture failures and pixel coverage.
Fixed male/female bases are reviewed separately in `HeroSaver/BaseReview/`.
`unity/tools/herosaver-bases.py` stages/checks the two approved deliveries;
`HeroSaverBaseImport.cs` builds the isolated side-by-side scene and preserves
source and knee-correction rig variants. Its README records body-surface and
animation findings, including the rear-neck seam and source crouch defect.
Its runtime viewer supports linked drag orbit/tilt, twelve live fixed views,
UV checker and selected-bone weight colors. `HeroSaverBaseReview.Inspection.cs`
and `BaseInspection.shader` own those temporary diagnostics;
`HeroSaverBaseDiagnostics.cs` compares knee flexion with the original Toon rig.
`HeroSaverSurfaceRepair.cs` plus `herosaver-surface-repair.py` create separate
neck-joined, normal-continuous surface copies. The viewer temporarily enables
four-influence skinning and restores the previous budget on exit. `Repairs/`
contains the focused rest/crouch/walk seam checks and before/after evidence.

HeroSaver replacement coverage is tracked in
[the November15 checklist](docs/herosaver-transition-checklist-2026-11-15.md),
including requested hair/outfits/props, exact captures, alternatives and remaining
personnel/NPC migration work. Current General catalog has37 captures,454 stable IDs
and313 canonical appearances. All slots group repeated style names with captured
variants retained. Representative clothing/hair/prop alignment and six
pose/base checks are in `artwork/herosaver-imports/alignment/`. New hand choices
have Unity grip references; Rest applies captured wrists and resets empty slots. November17 completion evidence is in `artwork/herosaver-imports/`.

November14 modular equipment batch lives in `HeroSaver/Batch20261114/`.
`unity/tools/herosaver-batch.py` stages nine timestamp-scoped captures and URP
maps; `HeroSaverBatchImport.cs` builds Generic assembled references and
`ModuleCatalog.asset`. `HeroSaverBaseReview.Modules.cs` supplies outfit presets
and per-slot swaps on the existing fixed male/female review. Source body variants
remain references, not replacement masters; clothing fit stays provisional.
`herosaver-grips.py` recovers original finger shapes and wrist-relative props;
`HeroSaverCapturedGripImport.cs` links these to hand choices. The viewer applies
static captured grips using temporary hand/glove meshes, retaining existing
arm animation. Re-run the grip installer after regenerating the catalog.
`HeroSaverBaseReview.Binding.cs` repairs module knee weights, rigid hip/back
attachments, reflected props/grips and geometric body coverage. `.ModulePanel.cs`
provides always-visible bottom groups and current-equipment JSON export.
`HeroSaverModuleRepairImport.cs` configures confirmed duplicate redirects and
rigid placement data from `herosaver-hip-placements.py`. Apply that repair after
rebuilding the catalog/grips; source variants and color differences are retained.
`herosaver-downloads.py` runs the existing external HeroSaver `package.py` parser
on the latest Downloads inventory before any Unity staging. `herosaver-append.py`
adds its deliveries to the manifest without reordering earlier captures;
`herosaver-neutral-grips.py` supplies neutral module-hand lookup data for the
lab's per-prop grips. `HeroSaverAppendImport.cs` appends choices while preserving
existing option IDs and keeps the parser's assembled references unchanged.

Playable weapon/armor HP integration: `docs/playable-character-combat-2026-11-07.md`.
`character-combat-policy.json` promotes the approved proposal through
`character-combat-projection.mjs` into bootstrap. `CharacterLoadouts` and
`MissionCombat` use one selected primary/secondary weapon and a separate armor
buffer; guards/commanders/Overseer use8/10/9 damage. Civilians remain unarmed.
Save schema37 preserves old battle rules and stores wear/weapon selections for
new battles. `CharacterCombatTests` covers replay and persistence. Run
`node unity/tools/combat-weapon-art.mjs` to stage the five local weapon models.

Historical weapon/body/HP review: `docs/character-loadout-hp-proposal-2026-11-01.md`.
`character-loadout-balance.proposal.json` and its schema under `demos/shared/data/`
cover six professions,21 scoped NPCs,18 bodies and19 hand-prop models plus the
two existing physical rifle profiles. Civilians have two empty weapon slots;
the diplomat's primary is a pistol. `demos/shared/js/character-loadout-balance.mjs`
is the offline proposal harness. Cosmetics never grant stats. Run
`node unity/tools/character-loadout-balance.mjs check|write-report`
and `node --test --test-reporter=dot unity/tools/character-loadout-balance.test.mjs`.

Game keyed locations, captive return and hidden-room fix:
[October31 integration](docs/captives-keyed-movement-2026-10-31.md).
`Domain/CaptiveRecovery.cs` stores people separately from cargo/staff, reserves
four authored places per physical Holding and preserves custody through saves/
replay. Holding UI and extraction use these records. Combat publication preserves
secured Field subjects when starting another encounter. `KeyedMissionLocations`
and `Presentation/Navigation/` consume saved markers, furniture and approach/facing
keys; source maps stage through `game-meshy-art.mjs` into
`Resources/GameMapArt/mission-locations.json`. Saved layouts replace fallback
sketches, including deletions. New offline checks: `CaptiveRecoveryTests`,
extended `MissingOperativeAuditTests` and `KeyedMovementTests`; native visual
acceptance remains separate. Game traffic now uses the shared avoidance clock and stable ActorRoomLayout
reservations. Both offworld maps have doubled floor area with retained character
scale. See [room expansion and crowding fixes](docs/offworld-room-expansion-2026-11-07.md)
for files, checks, save compatibility and remaining native acceptance. Additional
wall furniture is the next layout pass.
Queued door movement and runtime checkpoint recovery live in
`Presentation/OffworldCharacterPool.cs`, `Presentation/Navigation/` and
`Presentation/PrototypeBootstrap.Reload.cs`. `KeyedMovementTests` replays the
Outer Yard to Main Hall to Security Hall route with a Reynolds reply. The
checkpoint uses Editor session memory and the existing campaign codec. `OffworldFollowthroughTests`
contains a native Play Mode walkthrough for both doors, all four actor arrivals,
the Reynolds reply and animated facing on an in-memory campaign.

Selective prop recoloring audit: `docs/recolor-candidate-audit-2026-10-31.md`
and `artwork/recolor-candidate-audit/candidate-list.json` rank114 current models.
The first four candidates are Medigun/Needle Gun/medic-pack reservoirs and welder
housing. Material inventories and source views are read-only audit evidence;
The approved25-asset implementation and nine open-gate surfaces are documented in
`docs/prop-colors-wave1-2026-11-07.md`. General Art Lab exposes **Orionis > General Art Lab > Props > Open
Recoloring** for all prepared prop catalogs; saved cosmetic choices still stage
to Content and the game. Run
`node --test unity/tools/prop-colors.test.mjs`. Original audit evidence remains
unchanged.

Personnel3D profile coverage: `docs/personnel-profile-coverage-2026-10-31.md`.
All54 personnel and21 authored NPCs (including every worker) have saved looks
and model portraits. `personnel-profile-coverage.mjs audit|check|render|stage`
finds/fills missing profiles with existing defaults and helmet-off renders,
preserves custom images and stages exact game resources. The character lab's
`PersonnelProfileCoverage.cs` uses disposable previews and checked per-person
writes. The existing appearance-data test file enforces complete coverage.

Latest Art Lab game promotion: [October31 integration](docs/art-lab-game-promotion-2026-10-31.md).
`node unity/tools/game-meshy-art.mjs` stages all four prepared room packs and
projects Science URP/catalog references without operating an Editor; `--check`
verifies freshness. There are43 game room alternatives, including all16 new
MeshyScience props with retained LODs and nine anchors each. Shared provisional
choices are `demos/shared/data/map-presentation/science-prop-selections.json`;
current lab assignments gate18 selected decorations and7 current-mission object
models. `science-art-projection.mjs` preserves existing choices; native
`GameMapArtBuilder` supports the same43-model catalog. Run
`node --test unity/tools/game-meshy-art.test.mjs`. Character dependency freshness
is checked separately with `node unity/tools/character-appearance-data.mjs check`
(40 heads,18 bodies,32 accessories); existing appearance choices remain intact.
New native science rendering/fit checks are in `MissionPartyDockTests`, compiled
but not executed during this promotion. Last Transmission remains paused.

Missing Operative branch/loot audit and Warehouse -> Workshop salvage:
[implementation and verification](docs/missing-operative-audit-and-salvage.md).
`demos/shared/data/workshop-salvage-prototype.json` is the provisional authored
mining-component Recipe (10 M1, two ticks); its schema and
`demos/shared/js/workshop-salvage.mjs` validate the source. Workshop item/project
limits project from `rooms_schema.json`, preserving physical room/Group identity.
`Domain/WorkshopSalvage.cs`, `Infrastructure/WorkshopSalvageReader.cs` and
`Tests/EditMode/WorkshopSalvageTests.cs` cover persistent same-instance custody,
reserved storage, sticky/manual work and capacity-blocked once-only outputs.
`Tests/EditMode/MissingOperativeAuditTests.cs` checks quiet archive and combat
safe/wreckage recovery routes. Run the shared projection audit with
`node --test unity/tools/missing-operative-audit.test.mjs`; normal snapshot
generation/check includes the new source and the exact prior cargo compatibility
pin. Actual-control manifest navigation is in `OffworldFollowthroughTests`;
compilation alone does not establish visual acceptance.

Downed/surrendered NPC Secure actions and the first base follow-up:
[October31 implementation record](docs/secure-captives-base-followup-2026-10-31.md).
All Missing Operative combatants have explicit restraint Recipes; the exact
pre-restraint mission is pinned for Save36 compatibility. Existing `CombatAction`
state gating hides Secure until relevant. `MissingOperativeAuditTests` covers
older-save yard captures and source-local captive status. Base follow-up fixes
resource-header clipping, capacity-blocked salvage visibility in Operations and
consumed-item follow prompts; Last Transmission stays paused.

Authored-flow review: [generated diagram index](docs/generated/flows/README.md).
`node tools/export-flows.mjs` exports all authored dialogue/mission processing
and shared base processing graphs; `--render` uses local Java/PlantUML, `--check`
verifies freshness, `--mission`/`--out` select another source/output directory.
`node --test tools/export-flows.test.mjs` checks coverage, references and escaping.
Snapshot generation/check includes these diagrams. `Editor/AuthoredFlowBuild.cs`
regenerates them before every Unity player build and renders PNGs when the local
PlantUML jar exists (`PLANTUML_JAR` or ~/Downloads/plantuml-1.2024.6.jar). Missing
Java/render failures with an available jar fail the build with diagnostics;
without a jar the required .puml export still runs. Authored source diagrams
include unported Unity content and never imply automatic physical item routing.

Independent room presentation work: `unity/OrionisRoomArtLab/README.md`.
Offworld generator M1 lives in `demos/shared/map/generator.mjs` and the lab's
`OffworldMapGeneratorWindow.cs`. The Node CLI is
`unity/tools/offworld-map-generator.mjs`; `--count 100` validates 100 seeds
for each layout pattern. Open **Orionis > Art > Offworld Map Generator** in
the lab, or use `node unity/tools/room-art-lab.mjs map-generator` with its
Editor open. `test-map-generator` checks both authored missions in all three
patterns. Generation output is a topology preview with a trace envelope. HALLWAY
geometry is in `demos/shared/map/hallways.mjs`: seeded main halls/branches,
noncrossing hidden routes and blocked-door reachability are lab-only trace
metadata, shown in the generator's Stage map. The 3D preview closes blocked
edges; no runtime mission lock/discovery behavior is inferred.
M1b binding lives in `demos/shared/map/content-binding.mjs`; `--content compatible`
searches ADJACENT layouts preserving all authored door pairs, and `--content review`
reports incompatibility on the selected pattern. `GeneratedContentClearance.cs`
reuses FurnitureNavigation before the lab can export a separate mission and
review sidecar. `offworld-content-binding.test.mjs` covers identity/dependency
preservation and package anchor handling. Source furniture gaps are explicit;
no generator operation installs a mission or certifies site persistence.
M2 optional recesses and the derived reference registry are in
`demos/shared/map/enrichment.mjs`. The CLI's `--enrich authored` reuses existing
Mission Author authority/catalog/context admission; `--realization` selects an
actual Recipe reference. `offworld-enrichment.test.mjs` checks nominal-graph
preservation and two existing code/hack realizations. The lab checkbox shows
optional cells and requirements without executing methods. Unsupported source
context stays unresolved; no separate Mission Author UI/semantic engine is ported.
The review and remaining import/persistence/OPEN-crossing boundaries are in
`docs/offworld-map-generator-review-2026-11-14.md`.
Its **Orionis > Art > Mission Map Editor** window edits authored mission room
cells and door endpoints and places named actor destinations/furniture footprints.
Original JSON fields survive Load/Save; schema-backed `mapPresentation` metadata
holds room-local markers/types and exact door anchors. Save runs the existing
mission compiler, rejects stale writes and retains a backup. The game's marker
consumers are described in the keyed-location integration above; this lab tool
still performs no game Editor/campaign operations.
`node unity/tools/room-art-lab.mjs map-editor|test-map-editor|compile-status` targets
only the verified lab; `node --test unity/tools/mission-map-editor.test.mjs` checks
the source-backed validation gate. Unity checks: `MissionMapEditorTests`.
**Orionis > Art > Destination Movement Test** previews independent soldier
actors walking to map-editor draft destinations, steering ahead of corners and
blending saved facing into their final moving approach. Walk/Idle weights fade
with speed; exact position/facing and collision-safe route segments are preserved.
Travel retains the selected pace; heading blending adds no braking/arrival creep.
`ActorAvoidance` coordinates swept actor circles, furniture-safe local detours
and yielding for blocked traffic/occupied destinations. Placement/reset reject
overlap; unobstructed movement timing and saved facing remain intact.
`actor-demo` opens head-on passing; `test-actor-avoidance` checks traffic,
constrained passages, furniture clearance, destination waiting and solo timing.
`SharedMarkerGathering` reserves four stable places: four inward-facing companions
or an exact-position/marker-facing primary plus three companions. It adapts local
spots along six hex spokes (60 degrees apart), skips furniture/wall-blocked
directions, matches by route length and queues overflow; individual
commands/removal release reservations. `gathering-demo|primary-demo|test-gathering`
open/check disposable lab examples. No shared schema or game rules are added.
The lab-only motion model stays inside one room. A manually advanced Playable
uses the staged game controller. Disposable demo/actors and pause/start/reset controls
never change missions, physical instances or campaign state. Furniture footprints
now block lab movement with actor clearance and continuous segment tests;
authoritative Stage navigation remains separate. The game now reuses static
furniture/local motion math; the lab traffic coordinator remains separate. `movement-test` /
`test-movement` on the lab helper open/check it; `DestinationMovementTests` covers
arrival angles, concave footprints, independent actors, actual bone animation
and cleanup. `room-art-character.mjs` stages the prefab's controller, dependent
clips, and game map scale. Receiving trials a 2.5×2.5 interior, an occupied-bench
passing demo, and six-worker rotation among eight stations in the lab while
retaining one base tile.
All23 base room types now have **Preview furnished interior** in the Room Art
Lab and a room selector in Destination Movement Test. Standard rooms have eight
measured work approaches and six rotating preview workers. Hallway remains a
circulation preview. `BaseRoomFurnishings.cs` owns the provisional prop choices,
and `InteriorPreviewGeometry.cs` shares geometry and reach calculations with
Receiving. These disposable presets preserve saved manual art placements.
Room rough-ins: `demos/shared/data/map-presentation/missing-operative-001.json`
uses the existing marker schema for 56 editable furniture/approach markers in
all10 current mission rooms. `MissionRoomRoughIn` merges without overwriting
user markers; the map editor's **Rough in rooms** changes its draft only.
`furnitureMarkerId` links an approach to same-room furniture; **Face linked
furniture** authors its heading. `FurnitureNavigation` handles rotated blockers,
clearance and bounded fine-grid routes. `test-furniture` checks collision and
all sketch approaches; `room-rough-ins` opens the current draft's Processing
preview without saving the mission. Last Transmission remains paused.
Its **Add character for scale** button places a static soldier at game map scale
using existing prop controls. `node unity/tools/room-art-character.mjs` stages
the isolated reference dependencies; `show` adds one in the verified lab Editor.
Warehouse game promotion: `docs/meshy-warehouse-game-handoff.md`; existing
`game-meshy-art.mjs` and `GameMapArtBuilder` now include the Warehouse pack,
43 total alternatives after science promotion and15 Warehouse decorations using
current lab candidates.
`OffworldFollowthroughTests.ResourceRailAndStatusAreScrollableAndWarehousePackRendersInTheBase`
checks the processing viewport and storage art; its Warehouse processing-Stage
check covers the existing mission. Next-mission work is paused by user request.
Meshy warehouse pack: `artwork/meshy-warehouse-2026-10-28/README.md` indexes nine
textured container/rack/scanner assets, reviewed duplicate exclusions, source/
masters/exports and validation. Lab `Assets/RoomArtLab/Art/MeshyWarehouse/` holds
prefabs/maps/comparison scene. `node unity/tools/meshy-furniture.mjs
build-warehouse|validate-warehouse|show-warehouse|open-warehouse` targets only the
lab. Seventy-five initial base/mission candidates are art metadata. New game-chat
follow-up: `docs/meshy-warehouse-game-handoff.md`; the game promotion is complete.
Game3D maps: `docs/game-3d-presentation.md` describes the native mesh/camera
adapter, projected UI anchors, Meshy promotion/catalog, provisional placements,
dialogue bridge and bounded Save36 compatibility. `MapWorldSurface.cs` replaces
flat structural/Unit portraits in the base and mission maps; the lab stays
independent. `node unity/tools/game-meshy-art.mjs` stages only prepared batches;
the game Editor's GameMapArtBuilder converts/validates their URP dependencies.
Game-chat Meshy integration handoff: `docs/meshy-assets-game-handoff.md` has a
copyable request, exact18 prefab sources, base/mission candidate mappings,
cleaned gate06 details, URP conversion guidance and in-game acceptance checks.
Game copies are now promoted through the native3D adapter described above;
Last Transmission has source-backed art previews pending its playable adapter.
Meshy gate concepts: `artwork/meshy-concept-2026-10-28/README.md` indexes nine
separate gates, the preserved untextured source, user-approved hanging-skirt
cleanup, Blender masters/exports and import evidence. Lab assets are under
`Assets/RoomArtLab/Art/MeshyGates/`; `node unity/tools/meshy-furniture.mjs
build-gates|validate-gates|show-gates` targets only this lab. All nine have27
initial choices across Base/Gate Room and both mission gate locations.
Meshy furniture: `artwork/meshy-furniture-2026-10-27/README.md` indexes the
preserved source, nine-collection Blender master, nine individual GLBs, measured
LOD exports and validation reports. Lab prefabs/materials/comparison scene are
under `Assets/RoomArtLab/Art/MeshyFurniture/`; `node unity/tools/meshy-furniture.mjs
show|validate|open|build` targets only the lab. Nine items are in its right-side
browser with33 room/mission art assignments. Game copies now use the separate
GameMapArt catalog while the lab remains independent.
Separate Unity6000.5.2f1 project and Editor; **Orionis > Art > Room Art Lab**
opens an isolated Edit-mode preview. WavesA/B use primitive floor/junction/
three-segment-wall/centered-door modules and data-derived physical/joined sizes.
Joinable rooms default to `A A B / A A B / C C D` comparison; individual sizes
remain selectable. Doors have two sideways sliding leaves.
Exterior non-door wall caps show simulator-style inset CT1 amber singles,
CT2 cyan pairs and CT3 long purple lamps; visibility is independently toggleable.
Right-side Room assets browser indexes the audited art with All/Used/Assigned,
search/category filters and saved art assignments for22 base rooms/16 mission
locations (`ProjectSettings/RoomArtAssignments.json`), seeded with231 provisional
choices. Drag props/images into the preview; select/drag/rotate/scale/remove them.
`ProjectSettings/RoomArtPlacements.json` persists room/layout-specific placements.
Mission targets display authored Stage footprints. `stage-assets` copies local
Synty art unchanged into this lab only; source materials remain untouched.
Vertical orbit dragging increases pitch when dragging down.
`node unity/tools/room-art-lab.mjs stage|--check` projects the validated room
catalog and game's pure `Domain/RoomJoinGeometry.cs`; `status|refresh|open|test|cancel-tests`
targets only this lab's verified descriptor. Node projection check:
`node --test unity/tools/room-art-lab.test.mjs`; Unity tests are in this project's
`Assets/RoomArtLab/Tests/Editor/`. Structural mapping and detailed tuning follow later.
Do not operate the game or character Editor for room-art preview work.
Structure-only game handoff: `docs/room-structure-game-handoff.md` contains the
copyable game-chat request, exact wall/door/CT lamp geometry, source paths,
base/mission authority boundaries and integration acceptance checks.
Available art audit: `docs/room-asset-audit.md` maps installed/cached art to all
22 base rooms and16 mission locations, with exact candidates and missing3D
pieces. `docs/room-asset-inventory.json` records source paths and sprite status.

Unity shared art: `node unity/tools/presentation-art.mjs` copies active registered
simulator PNGs into `Assets/Orionis/Resources/OrionisArt`; `--check` verifies source
hashes and catalog freshness. `PresentationArt.cs` is visual-only, with an
Art/Schematic preference and existing-card fallbacks. Regenerate while Play is
stopped, then restart Play after changing the shared art catalog.

Latest Overseer/cargo follow-up: `docs/overseer-clearance-followup-2026-10-30.md`
records specialist hex styling, selected-object detail restoration, code-handoff
quest timing, medical task, portable Gate-pass dialogue and exact save migration.
Both automatic admission and Analysis routing default on; explicit preferences
persist. Validation is offline; the live Editor/mission is preserved.

Unity Offworld follow-up: safe packages project into mission cargo from the shared
authored physical instances. `CargoProcessingReader.cs` imports all caches for
Analysis; `CargoPanel` has a cross-room cargo locator. Save33 persists new battle
target seeds while historical battles keep roster-order outcomes. Main focused
routes remain `SpatialPlanningTests.SharedHexesSelectActorsStoreLootIsReachableAndDefeatedGuardsStayDown`
and `DeploymentSceneTests.FullRescueReturnsToSgcAndResetAllowsReplayThroughActualControls`.
Mission lab work-group/device/report projection is in `MissionFieldWorkflows.cs`
and the snapshot exporter; schema34 adds sticky parallel assignments and bounded
schema33 compatibility. `MissionDialogueView.cs` provides readable response and
speaker controls. `Presentation/Structure/` generates pure wall/door/CT geometry;
MapWorldSurface renders it with selected Meshy art through URP. Base door sides
are explicit presentation choices; mission CT remains unauthored.

Mission party action dock: `Presentation/MissionRoomActions.cs` projects existing
domain actions/eligibility and visible numbered targets (0 is the current room).
`MissionPartyDock.cs` displays actor-colored number/skill hexes on party cards;
`MissionSkillGraphic.cs` draws readable canvas-native icons and unavailable locks.
`MissionMapView.cs` owns numbered map markers, clickable directional doors, room-name-first legend,
lower hover details and in-place Confirm/Abort. Field work still uses the existing
sticky reservation/save/commit APIs; party commands and dialogue responses use
presentation confirmation. `MissionPartyDockTests` covers raycasts, hover,
shared references, room0, abort, saved pending work and dialogue/movement. The
existing lab, six-item and full-rescue walkthroughs exercise the new controls.
Specialist hexes retain Unit-colored borders with gold interiors. Combat follow-ups
appear only in their authored NPC combat context. `DialogueRules.SpeakerPresent`
protects Talk/Respond and exposes a safe Close action for older conversations with
departed speakers. See the5757B002 follow-up in
`docs/overseer-clearance-followup-2026-10-30.md`.

Offworld interaction follow-up: guard speech overlays the map while all replies
remain on party cards, with full text on hover. Save35 retains the room reference
ledger across visits/loads; exhausted numbers disappear and remain reserved.
NPC portraits are allocated uniquely for the run in `PresentationArt` and saved
as optional `npcPortraits` presentation metadata; catalog `portraitId` overrides
random assignment and survives placement regeneration. `MissionSpeechAnchor`
projects portrait speech near its speaker; Continue is on every party card.
`MissionField.ActionVisible` removes resolved alternate access methods using
committed door/lock state. Worker ambient motions and loot prop art are visual
catalog projections from the existing actor archetypes. The exact pre-polish
mission projection is pinned in `unity/tools/fixtures/mission-before-ui-polish.json`.
`TravelReader` derives history-only speaker compatibility from that exact pin
when only profession/tier changed; `MissionTravel` retains the original speaker
receipt while new replies still require the current profession. Regression cases
are in `OfficeDialogueTests.HistoricalSpeakersKeepTheirReceiptsButCannotGiveNewSpecialistReplies`.
Offworld HUD now puts view controls on `MissionMiniMap`, objectives beside the
map and compact resources/Gate/time in the shared top row. Continue uses the
party's talking hex. `DialogueVariant.Knowledge` projects existing authored
Knowledge triggers for returning task greetings. The exact predecessor is pinned
in `unity/tools/fixtures/mission-before-hud-contacts.json`; overlapping Talk
scenes for one NPC collapse to the most specific current context.
Screenshot diagnostics: `docs/screenshot-debug-state.md` describes the top debug
strip and its local immutable state records. `CampaignDebugTrace.cs` records the
save projection and UI metadata separately from campaign saves; `DebugStatePanel`
shows/copies the current record code/path. Base/Mission is a real Toggle in the
right-hand clock group. Base-only Operations/Doctrine and Mission-only Team &
equipment/Captives & Loot occupy the shared command area. Captives & Loot opens
the known mission people, cargo and portable-record manifest; party Tool labels
include their actual Tool tier. `Domain/MissionManifest.cs` and
`Presentation/MissionManifestPanel.cs` implement the read-only screen.
Character binding wave: `docs/offworld-character-bindings.md` describes the shared
`character-model-bindings.json`, 54 Unit/16 NPC assignments, head staging,
identity-specific prefab builder and physical equipment art adapter. Use
`node unity/tools/character-model-bindings.mjs --stage-heads|--check` and its
`.test.mjs`. New prefab rebuild/render verification remains pending; the game
continues to use existing role prefabs until the user rebuilds the character art.
`MapOrbit.cs`, `MissionMiniMap.cs` and `BaseMiniMap.cs` provide map tilt/rotation
and minimap pan. `DoctrinePanel.cs` / `Domain/QueueDoctrine.cs` persist automatic
versus manual processing starts; waiting jobs have Start controls in Operations.
`Domain/CargoRouting.cs` adds the separate optional unknown-item routing doctrine:
Compatible Containment reservation, Analysis custody/queue, then identified
Warehouse or Equipment Storage. Analysis routing and independent automatic
Receiving admission now both default on; explicit saved settings are preserved. Right-side Send buttons own
storage destinations; object cards have no routing radios or retention switch.
`CargoPanel.cs` puts progress on object cards and sorts stored items last; stable
manifest references and destination preferences survive saves and object reset.
No Gate address is authored: references use source mission identity as the
explicit fallback. Resource caches retain Receiving-only unpacking. Focused
regressions extend `RecoveredCargoTests`, `OfficeDialogueTests`,
`ResourceProcessingTests` and the existing `OffworldFollowthroughTests` viewport
walkthrough. Shared-data check: `node --test unity/tools/bootstrap-snapshot.test.mjs`.
October30 interaction follow-up: [mission and cargo fixes](docs/mission-cargo-followup-2026-10-30.md).
The shared mission authors three Overseer status objectives and office Incident
activation on terminal tampering/attempted hidden-safe entry. Generic predicates
resolve them in Unity; the exact predecessor mission/combat are pinned in
`unity/tools/fixtures/*-before-status-tasks.json` for bounded save migration.
Base geometry retains full-room units with half-cell placement (`BaseGrid.cs`).
Shared `rooms_schema.json` authors buildable0.5×0.5 Hallway sections; no staffing,
storage, Cores or processing. They use the shared24h shell minimum and authored
1 power per section. Whole-square excavation and existing room sizes remain.
Circulation sections render continuously without merging physical Room Groups.
Planning Rotate door stores explicit cardinal sides in Save35, with half-cell
exterior anchors; ordinary adjacent rooms never create automatic passages.

Original 3D Technician proof: `artwork/technician-proof/README.md` indexes the
Blender source/rebuild script and validation evidence. Unity assets live in
`Assets/Orionis/Art/TechnicianProof/`; **Orionis > Art > Build and verify Technician
proof** regenerates the isolated overhead scene and import/animation checks.
**Open Technician proof** opens the scene for Idle/Walk Play preview. It does not
replace Bootstrap or add a build scene. Reference-only BTD6 assets are separate.

Independent character/animation work: `unity/OrionisArtLab/README.md`.
Sixteen-head4x4 batch: `artwork/meshy-heads-2026-10-30/README.md` and
`docs/meshy-heads-2026-10-30-handoff.md`. New IDs Generated_Head_10_Variant through
25_Variant appear in the existing Head/personnel selectors (40 heads/18 bodies).
Source/native GLBs and Blender masters are preserved; fitted copies use open
native neck sleeves and the shared rig. `head-grid.mjs stage|check` stages only
lab assets; Art Lab `build-head-grid`, `review-head-grid`, `verify-head-grid` and
`show-head-grid` install/review the pack. Detailed review is limited to four heads.
Head/body alignment follow-up: `artwork/meshy-heads-2026-10-30/alignment/README.md`.
Individual jaw/nose placement and native-surface throats refine all16 working
heads. Actual native openings are Spine-only; bone transforms/bodies stay intact.
`export-neck-alignment`, `review-neck-reference`, `review-neck-before|after`
provide the focused four-head/two-body rest/bent diagnostics and before/after
measurements. Accessory fits track corrected crown height as well as depth.
Per-source-atlas skin masks avoid mixing this pack with the earlier female atlas;
all25 generated heads have175 slot adapters. Existing appearance/photo choices
are unchanged;472 shared presentation dependencies are staged, no game Editor.
Modular hair/eyewear/facial-hair batch: `docs/meshy-head-accessories-handoff.md`.
Sixteen separated static candidates, Blender masters/source maps and fit reviews
live in `artwork/meshy-head-accessories-2026-10-30/`; lab models/material/prefabs
are in `Assets/Orionis/Art/GeneratedHeadAccessories/`. Use
`node unity/tools/head-accessories.mjs stage|check` and Art Lab `build-accessories`.
Both packs are now selectable session experiments in the existing Art Lab Head
tab; Colors adds masked hair/beard recoloring without changing ties or eyewear.
`artwork/head-accessory-art-lab/README.md` documents the32-entry/seven-slot catalog,
native-head bone offsets and the requested four checks per pack. Use
`build-head-accessory-preview` to install and `verify-head-accessory-preview` in
lab Play. The separate personnel tool now saves seven optional accessory IDs and
hairColor through the existing appearance schema/Save/projection flow; no automatic
profile assignment. `verify-saved-accessories` checks four items per pack in Edit
mode on temporary data. Shared `CharacterAccessoryLibrary.cs` attaches selected
prefabs to the existing Head bone; its shader/runtime assets are under
`Assets/Runtime/CharacterAppearance/`. Further fit work remains before production.
Refined accessory positions use `artwork/head-accessory-art-lab/fit-adjustments.json`
and the November7 limited review in `artwork/head-accessory-art-lab/viewer-pass/`.
Manual editing uses **Orionis → Art → Accessory Fit Lab** and the inline Personnel
button. `Assets/Editor/AccessoryFitWindow.cs` provides gizmos, numeric transforms,
view presets and undo. `AccessoryFitStore.cs` saves per-item/shared-head overrides
in `artwork/head-accessory-art-lab/manual-fits.json`, independent of generated fits.
Both lab catalogs and the normal appearance save projection consume the combined
records. Four focused checks are in `artwork/head-accessory-art-lab/manual-lab/`.
Slot corrections calibrated on five designs propagate through
`unity/tools/fit-head-accessories.mjs`. The GameActions viewer supports drag
orbit/tilt, wheel zoom and Focus head. Its existing Colors tab includes active
masked equipment/headwear paint, presets, custom hex and saved-color access.
The fit data contains32 instance transforms and175 generated-head/slot adaptations.
Six shared slot transforms calibrate the Personnel viewer's female-head fits.
November9 comparisons and native glove/skin checks are in
`artwork/head-accessory-art-lab/personnel-fit-2026-11-09/`. Native body meshes encode
hand eligibility in vertex green. CharacterRegions protects black glove fabric
from uniform tint while the shared hand-atlas mask selects exposed tan skin.
`CharacterAccessoryFit.cs` applies them consistently. `fit-head-accessories.mjs`
recreates the data from read-only `export-accessory-fit` output. Original hair
preload: `preload-personnel-hair.mjs`, using shared model-bindings `hairStyles` and
original portrait hairColor;54 personnel updated, other fields/NPCs preserved.
Four saved-look portrait samples and the fit contact sheets are in the same
artwork folder. Personnel **Capture standard portrait** shares their fixed
three-quarter preset. `portrait-accessory-review` renders four without assignment;
`compose_portrait_review.py` composes/checks them. Portraits force helm off; saved `helmetState` and `bareHead` distinguish
equipment visibility from selected parts. Native aliases are in shared model
bindings; `preload-helmet-state.mjs` preserves existing overrides. Neck-tint
cleanup remains before bulk replacement; existing profile pictures are preserved.
Headgear/communications companion: `docs/meshy-headgear-handoff.md` indexes16
military/professional/advanced accessory candidates, native masters, lossless
exports and fit reviews in `artwork/meshy-headgear-2026-10-30/`. Lab prefabs are
under `Assets/Orionis/Art/GeneratedHeadgear/`. Use the same staging tool with
`stage|check headgear` and Art Lab `build-headgear`. Detached microphone/instrument,
opaque lenses and remaining head clearance work are documented; no game promotion.
Personnel/NPC appearance authoring: `artwork/personnel-configuration/README.md`.
**Orionis > Personnel > Configure personnel and NPCs** opens a separate Art Lab
window for the shared54-person roster and21 authored mission NPCs.
The window's **Original data** tab traces the simulator portrait recipe, colors,
renderer and source JSON for each Unit. `open-personnel-source unit-30` shows
Tabitha Godfrey's original recipe; NPCs expose their mission source without
inventing individual portrait recipes. The atlas remains generated from shared
`personnel-presentation.json` through `portrait-bust.mjs`.
First-pass profile/name preload: `demos/shared/data/personnel-profile-policy.json`
authors female face/hair reservations; `personnel-names.json` has per-Unit given
name assignments. All54 personnel are preloaded;41 female/13 male,19 given-name
changes, persistent IDs/surnames retained. `preload-personnel-profiles.mjs` is
the one-time authoring utility; its focused test covers assignments, overrides,
randomization and bounded save migration. Before-data/report/save proof are in
`artwork/personnel-configuration/first-pass/`. Skin/clothing regions now use
owned masks and the shared Character Color Regions shader across42 parts.
Primary/secondary clothing controls cover all18 bodies. `BodyClothingBuilder.cs`
prepares owned skin/clothing masks and canonical shading textures, with source
masks, manifest and four-design evidence in
`artwork/personnel-configuration/clothing-channels/`. Optional appearance fields
`bodyPrimaryColor` and `bodySecondaryColor` override separate uniform/panel and
armor/trim regions. Empty fields preserve legacy tint behavior.
Personnel skinColor/uniformColor preload Skin tone/Clothing tint for54 profiles;
`preload-personnel-colors.mjs` reapplies those two source colors only. Evidence
and per-part color checks: `artwork/personnel-configuration/skin-color-pass/`.
It reads existing model bindings as defaults and writes validated explicit appearance
overrides to `demos/shared/data/character-appearances.json`; head/body parts,
palettes/tints and profile selection/import/capture are independent. Saves stage
the game projection without operating the game Editor or changing campaigns.
`character-appearance-data.mjs stage|check` and Art Lab `build-personnel`,
`open-personnel`, `verify-personnel` prepare/open/check this tool. Shared runtime
assembly `Orionis.CharacterArt` supplies the library and per-actor application;
`OffworldCharacterPool`/`PresentationArt` consume model/portrait overrides.
Plain-head reference package: `artwork/toon-soldiers-generated-reference/README.md`
indexes15 rest-pose2048px orthographic PNGs, neck/collar/headwear fit views and a
source/bone/camera/hash manifest. `HeadVariantReferenceExporter.cs` creates isolated
temporary previews; `node unity/tools/art-lab.mjs export-head-references` captures
and `node unity/tools/head-reference-check.mjs` verifies output/source preservation.
Upload ZIP: `artwork/toon-soldiers-head-reference-package.zip`. No generated models.
Exact head GLB: `artwork/toon-soldiers-base-head-reference/README.md` indexes
`toon-soldiers-base-head-reference.glb`, character-space Blender master, preserved
skin/rig, original embedded atlas, clean roundtrip and independent glTF checks.
Only the plain head mesh is exported; no production assets are changed.
Matching plain body: `artwork/toon-soldiers-base-body-reference/README.md` indexes
`toon-soldiers-base-body-reference.glb` for TS_Body_07_unequipped, separate
character-space Blender master and geometry/UV/material/skin/rig validation.
New Meshy character candidates: `artwork/meshy-character-candidates-2026-10-29/README.md`
indexes nine heads and nine outfits, isolated GLB/FBX exports, native/study Blender
masters, contact sheets and compatibility findings. All9 new bodies and9 new
heads now use the native skeleton in the existing Head/Body tabs and mix with
original parts independently. Fitted FBXs/meshes live in the lab's
`Assets/Orionis/Art/GeneratedCharacters/RiggedModular/`. Batch masters, exports,
selection/pose reports and jaw/neck close-ups are indexed in
`artwork/meshy-character-candidates-2026-10-29/rigged-modular/README.md`.
Current neck-fit masters/exports are in its `neck-interface-v2/` subfolder:
working-copy lower-neck trimming, native Spine/Head overlap and matte body-neck
skin material. `node unity/tools/art-lab.mjs review-necks` captures original/new
parts from matched rest/rifle-ready side views with the backpack hidden.
`node unity/tools/art-lab.mjs verify-modular` (alias `verify-candidates`) checks
all pair selections and fitted animations; `RiggedCharacterCandidateBuilder.cs`
binds to native bones. The old `rigged-pilot/` is historical first-body work.
In the Character Art Lab Body tab, each original Meshy outfit is followed by
its `Reweighted` variant. Both use the existing animation player and native
skeleton. `node unity/tools/art-lab.mjs build-reweighted-bodies` installs the
Blender exports from `RiggedModular/Reweighted/` into the existing scene.
In Play mode, `node unity/tools/art-lab.mjs show-reweighted-crouch` opens the
Body tab with the reweighted Engineer paused in `Crouch · ready`.
Generated-head color/shine correction and prompt are recorded in the batch's
`heads/review/skin-color-study.md`; original atlases remain unchanged.
`node artwork/meshy-character-candidates-2026-10-29/scripts/check_candidates.mjs`
checks artifacts/source preservation; manifests record provisional envelope transforms.
The independent character/animation lab is a small
Unity project. It runs in its own Editor alongside the game, with separate Play mode,
compilation, URP forward renderer and automation descriptor. Use its own
`Library/Pipeline/.unity-pipeline-port`; verify projectPath before commands.
Toon Soldiers Demo evaluation and captures: `artwork/toon-soldiers-proof/`.
Do not drive the main-game Editor for further animation work.
`node unity/tools/art-lab.mjs status|verify|open|play|stop` explicitly targets
Art Lab and rejects a mismatched project descriptor; `job <id>` reads results.
The default `GameActions` scene has one modular full-pack infantry character,
view/playback sliders, six profession and three NPC (Worker/Guard/Captain)
body/head/backpack/palette presets and 150
movement/combat/work/social studies. Profession-specific candidate actions and
missing-motion/prop notes are explicit; see `profession-picks.json` and the lab
README for the current choices. Equipment
switches via per-profession `equipmentSlotMap` between None and 17 weapon types (Rifle, Hammer, Pickaxe, Fishing pole, Assault Rifle B, Grenade Launcher, Heavy Machine Gun, Mini Gun, Rocket Launcher, Shot Gun, Sub Machine Gun, Flamethrower, Welder, Wrench, Medigun, Needle Gun, Crossbow, Knife, Sniper Rifle, Handgun, Revolver). See `profession-picks.json`.
Idle/transition variants, sheathe/draw pose studies, fishing and deaths are
included; one-shot studies default to no repeat. Deaths/Interacts filters expose
all 51 death and 14 interaction clips on any preset; coverage is recorded in
`death-interact-coverage.json`. Weapon-family fit limitations are shown per clip.
`verify-viewer`
checks exact clips, motion, single body/head rendering and equipment cleanup;
`capture` checks the live render. Full-library browsing is explicitly unreviewed.
The separate **Try character parts / colors** panel explores all modular bodies,
heads, backpacks, hand props and supplied body/head palettes. `verify-parts`
checks those choices and reset/cleanup; `parts-catalog.json` records the assets.
Its **Other props** tab also exposes prior crafting/melee/soldier/archer/throwing
props and Toon loose items as reviewed hand tools or staged reference displays.
Combat and Dialogue vol.1 adds a **Dialogue** shortlist filter and full-library
source variants. `cad-use-review.json` records choices/gaps; `verify-dialogue`
checks all182 new clips. Source filename labels disambiguate `Unreal Take` clips.
The older broad study uses `build-library|open-library|verify-library` instead.

Compact navigation for chats, Codex and other coding agents. Paths below are
relative to the repository root; resolve them against your checkout. This is an
index, not new game-design authority. Update pointers when moving systems.

## Minimum context / read order

1. [AGENTS.md](AGENTS.md): mandatory working rules and semantic boundaries.
2. This map: choose the subsystem relevant to the request.
3. [CURRENT_TASK.md](CURRENT_TASK.md): current work, acceptance gates and deferred
   scope. Completed milestones and superseded session checkpoints are linked in
   its dated archive; they do not set current work order or live Editor state.
   It is not a global backlog for every simulator.
4. Read the selected subsystem's README, implementation, fixture and nearest
   tests—not every document. Inspect `git status --short` before editing.

Design approval, fixture authoring and runtime implementation are separate.
[Simulator decisions](docs/simulator-decisions.md) records recent decisions,
including ones not yet implemented. Verify code/tests before claiming support.

## Run and validate

- All seven demos: `node demos/serve.mjs` from the root; open
  `http://127.0.0.1:8001/demos/`. Optional port: `node demos/serve.mjs 8000`.
- [Demo hosting/save guide](demos/README.md): local JSON writes versus static
  hosting. Static hosting does not implement the writable API.
- Plain browser JS/ES modules and Node built-in tests; no root package manifest
  or npm install/build step is required for these demos.
- All Node tests: `node --test demos/mission-authoring-simulator/*.test.mjs demos/serve.test.mjs demos/offworld-sandbox/*.test.mjs demos/portrait-simulator/*.test.mjs demos/room-sandbox/*.test.mjs demos/room-staffing-demo/*.test.mjs demos/world-map-simulator/*.test.mjs demos/sprite-viewer/*.test.mjs`
- Mission Author draft review: `node --test demos/mission-authoring-simulator/*.test.mjs`; see its [README](demos/mission-authoring-simulator/README.md). Launch `/demos/mission-authoring-simulator/` for author review/import/export.
- Mission Author playable workspace: `demos/mission-authoring-simulator/playable.mjs`
  and `playable-app.mjs`; edit/import/validate/export the existing Offworld JSON
  format. Semantic Draft finalization remains separate and unresolved.
- Ready authored mission: `demos/shared/data/offworld/last-transmission-001.finalized.json`;
  Mission Author starting-point selector → Load selected mission → Save ready
  mission JSON → Offworld Load finalized mission. Full runtime route tests in
  `demos/mission-authoring-simulator/last-transmission.test.mjs`.
- Browser checks: `node demos/offworld-sandbox/browser-smoke.mjs` and
  `node demos/portrait-simulator/browser-smoke.mjs` and
  `node demos/mission-authoring-simulator/browser-smoke.mjs`. These launch Windows Edge;
  `EDGE_PATH` overrides its executable. Read the scripts for environment details.
- Syntax/diff: `node --check <changed-js-file>` and `git diff --check`.
- Save/browser tests should use temporary files or intercepted endpoints, not
  silently change authored JSON in the real checkout.

Unity base operations: shared `base-execution.json`/schema projects Actor ordering,
Response identity and the existing Human II Workshop Group Tool mapping.
`Domain/BaseWork.cs` owns eligibility/source and configured Tool resolution;
`Domain/BaseOperations.cs` queries work and archives immutable completion snapshots
without executing Recipes. Schema31 retains completed history after routing/reset/
redeployment, with ongoing/newest-first ordering. `BaseOperationsPanel`
provides filters/navigation/pause controls; `BaseServicesView` displays configured
room/group capability. Schema30 persists Response posture. Construction Tier
never implies Technology Tier; unavailable tooling is not silently granted.

## Simulator entry points

Receiving Core first-pass authoring: [values and runtime boundary](docs/unity-receiving-cores-first-pass.md).
Core definitions/install Recipe stay in the shared theory fixture; physical
items use `item.json`; `receiving-core-prototype.json`/schema holds T0, power,
slots, starter IDs and capability preferences. Unity projects `roomCoreSetup`;
Receiving runtime ownership, installation and power now use `Domain/RoomCores.cs`,
`Infrastructure/RoomCoreReader.cs` and `Presentation/RoomCorePanel.cs`. Schema29
persists Core identities/reservations; cache recovery captures allocation at open.
Group Tools/Response/technical consumers remain Wave3. The reference cache is now
Medium (10 bubbles); started old saves retain the pinned historical graph.

Cargo conversion authoring: [cross-chat handoff](docs/cargo-conversion-authoring-handoff.md)
indexes exact shared schemas, current resource/storage categories, missing
quality/size/yield definitions, required examples and Unity migration dependencies.
Four quality/four size levels and common ranges are proposed, not numeric canon.
The newer [supplied cargo handoff](docs/orionis-cargo-shared-schema-handoff-unity-migration-wave-0.md)
locks the ranges and formulas; [implementation/reconciliation](docs/shared-cargo-reconciliation.md)
supersedes those older proposals. Shared authority is `resource-cargo-economy.json`
and its schema; pure calculations/tests are `demos/shared/js/resource-cargo.mjs`
and `resource-cargo.test.mjs`. Unity imports the same catalog. This is the
economic/schema foundation. The Processing Room route additionally uses shared
`resource-cargo-playtest.json`/schema for the provisional recovery graph, and
Unity `Domain/ResourceCargo.cs` with the shared `BubbleExecution` transaction
kernel for field findings, progressive Supply deposits and pending-output retry.
Save25 additionally persists progressive rock-clearing credits and explicit Tool
refill history; older saves migrate without duplicate payouts. Shared personnel
loadouts provide nine charges per configured Tool slot. See the
playtest guide for the cache branch; critical/special and fixed-rock scenarios
remain unfinished.

Unity personnel continuity: `Domain/PersonnelCondition.cs` stores per-Unit health,
stamina/endurance and existing Tool IDs/condition/charges between sorties.
Debrief **Prepare redeployment** starts a fresh attempt using those records and
current issued equipment. **Reset mission** remains a debug reset. Schema 20
persists the records and member starting health; versions 1–19 retain their
current expedition without invented prior sorties. See the migration plan.

Unity [Equipment Storage browser](docs/unity-equipment-storage.md): click the
Equipment Storage room footprint for tabbed physical inventory and capacity.
Weapon/armor slots, provisional stats, personal custody and deployment snapshots:
`Domain/UnitEquipment.cs`, `Infrastructure/UnitEquipmentReader.cs` and
`demos/shared/data/unit-equipment-prototype.json`. Save schema 19 preserves
validated Equipment Storage assignments while custody belongs to a Unit.

Current Unity cargo flow: [validated storage, staffed Analysis and Equipment
Storage](docs/unity-cargo-routing.md), save schema 19. Containment is storage
only. Analysis holds temporary custody and preserves reserved fallback storage;
`Domain/CargoExamination.cs` owns the bounded instance-property work.
`Presentation/CargoPanel.cs` provides Base inventory and physical-room custody
tabs; select a room -> Open room inventory. Completed Analysis remains in lab
custody until returned to storage. `MissionMapView.cs` / `MapActionHex.cs` expose
Stage action hexes using the existing detailed mission controls and commands.

Unity migration: [active critical path](docs/unity-migration-plan.md#active-priority-complete-the-playable-mission-loop).
The technical rescue/equipment/redeployment loop is implemented. Five remaining
outcome-based waves cover repeat-sortie resources/preparation, a standalone
playable build, base expansion, technology progression and the wider campaign.
The first two complete the playable slice; the active plan supersedes old “next”
entries in [preserved migration history](docs/unity-migration-history-2026-10-20.md).
The existing demos remain behavior references; the Wave 0 audit is historical.
For base work, the [Receiving/item gap audit](docs/unity-receiving-gap-audit.md)
maps the existing rifle/vest definitions, bindings, process snapshots and Recipe
requirements to the remaining authoring and Unity integration work.

CT1 balancing: [approved capacities and construction estimates](docs/room-capacity-standardization-checklist.md).
Shared room data now uses the corrected two-staff/two-Core baseline plus explicit
exceptions. New-room quotes are 24-48h; existing saves have a capacity migration.
Ready Room rosters are 4/5/6 by CT; mission checkboxes select at most four, with
reserves retained. Mission XP awards remain pending. Construction now executes through staffed Maintenance.

Construction pricing: shared `demos/shared/data/room-construction-prototype.json`
with `room-construction.schema.json`; `demos/shared/js/room-construction.mjs`
computes per-slot work/Supply and additional-capacity upgrade estimates.
Focused check: `node --test demos/shared/js/room-construction.test.mjs unity/tools/bootstrap-snapshot.test.mjs`.
Unity imports pricing and provisional execution. `Domain/RoomConstruction.cs` owns
Supply, cleared rock cells and persistent sites. `Domain/TerrainClearing.cs`
executes eight one-tick UNTRAINED bubbles through available Maintenance staff
in parallel, awarding Supply only on completion. Save schema23 retains bubble
Actor history and reads schema21/22 construction without repeating old outputs.
Maintenance resolves eligible permanent staff automatically (no Technician
chooser), using separate Soldier security and Technician/TET1 bubbles;
`BasePlanningPanel` shows profession-colored progress and simulator categories.

Unity base expansion: `Domain/RoomPlanning.cs`,
`Infrastructure/RoomPlanningReader.cs` and `Presentation/BasePlanningPanel.cs`.
`bootstrap-snapshot.mjs` projects all shared room profiles into a separate
read-only `roomPlanning` catalog without changing campaign save fingerprints.
Base map -> **Base planning** shows tier/staff/Core envelopes and validates a
proposed footprint. Build executes Supply-funded work; previewing alone makes no
state change. Manage mode upgrades physical rooms and joins/splits ordered Groups.
`Domain/RoomGroups.cs` keeps child identity and destination-first Group staffing.
Core installation remains pending. Existing Group Tools and Response resolution
are reused by Workshop salvage; see the focused audit below.
New construction/upgrade orders use the shared `execution.generalWorkShare`
policy:80% general work,20% specialists including security. `RoomConstruction`
uses `BubbleExecution`; save28 persists sticky Actors and parallel bubble work.
Older serial orders retain their original schedule. Manage shows valid per-target
Join/Split actions only while enabled.
Global resource totals: `Presentation/ResourceHeader.cs`; reusable animated
construction/clearing cards: `ConstructionProgressView.cs`,
`TerrainClearingProgressView.cs`, and the single-mesh `RecipeProgressGraphic.cs`;
base speeds1x/4x/8x/16x.

Windows playtest: **Orionis > Build Windows Slice** (Edit mode) invokes
`Assets/Orionis/Editor/WindowsSliceBuild.cs`, which builds Bootstrap into
`unity/StargateOrionis/Builds/Windows/`. Its shared pre-build callback generates
flow diagrams, then validates snapshot freshness; stale game data still blocks
the player build while leaving newly generated diagrams available for review.
`Presentation/PlayerSaveVerification.cs` is an opt-in player
check: `--verify-session` selects a temporary save, and `--verify-phase save`
then `load` verifies two separate launches without using the normal slot.
The existing `DeploymentSceneTests.FullRescueReturnsToSgcAndResetAllowsReplayThroughActualControls`
is the supported rescue/cache/rifle/equipment/redeployment control walkthrough.
[Player guide](docs/unity-playtest-guide.md) covers the supported route and saves.
Standalone debug controls default off; its `campaign-save.json` is separate from
the Editor's `prototype-save.json`. Both retain explicit Save/Load.

Unity bootstrap: [project instructions](unity/StargateOrionis/README.md), Editor
`6000.5.2f1`, Universal 2D. Open the project in Hub, then **Orionis > Open
Bootstrap** and Play. `node unity/tools/bootstrap-snapshot.mjs` exports validated
room/roster display data; `--check` detects stale output. C# selection/import
checks use Unity Test Runner (EditMode/PlayMode). The top Save/Load controls
persist the current room/roster slice, RNG state and selection to a versioned
local prototype slot. Schema 16 persists SG teams, mission Team ID, manual Unit-to-room assignments,
Receiving inspection progress/Actor/custody references, planned staffing moves
and nullable expedition party/Tool/Gate/travel/conversation/field-work/combat state,
with explicit migrations
from earlier prototype saves. Staffing controls
use authored capacities; see `Domain/Staffing.cs` and `Presentation/StaffingPanel.cs`.
`Domain/StaffTransfers.cs` reserves destination places for after-next-tick or
finish-step moves; cancellation and invalid replacement checks preserve work.
Run/Pause, +1 tick and 1x/4x controls
exercise the three-minute clock and Receiving work. `Domain/ReceivingWork.cs`
owns the bounded tick transactions; provisional tuning lives in
`demos/shared/data/receiving-prototype.json`. Full scheduling policy, inventory
routing and later mission field work/rescue remain pending. **Mission briefing**
opens team selection; deploying 1–4 available Units shows the Gate-arrival view.
`Domain/Expedition.cs` owns deployment and Gate choice/redial; `MissionReader.cs`
imports the bounded mission projection after the JS compiler validates the full
source mission. `Domain/MissionTravel.cs` and `Presentation/MissionTravelPanel.cs`
provide the original entry route/conversation. `Domain/MissionField.cs` adds the
authored Holding door hack, passive identity and first contact/objective state;
`FieldReader.cs` and `FieldSave.cs` import/persist that bounded four-Stage route.
`TravelReader.cs` and `TravelSave.cs` validate travel/dialogue. The exporter pins
the old entry projection in `unity/tools/fixtures/bootstrap-before-holding-route.json`
for schema-7 migration. Other branches remain unimplemented. First contact cannot repeat
until its possible guard escalation is supported.
`Presentation/MissionMapView.cs` draws known authored Stage footprints, the team
marker and doors on a simple grid. Adjacent open-room clicks use the same
application move command. `MissionMapReader.cs` validates the separate
`missionMap` geometry projection, which stays outside simulation/save fingerprints.
`Domain/MissionCombat.cs` provides bounded Yard/Holding guard encounters using
authored stats and deterministic round replay. `CombatPanel.cs` presents rounds;
the entire encounter (including disengagement/defeat) commits one tick through
the shared base-work/transfer transaction. `CombatReader.cs` imports separately
fingerprinted `missionCombat` definitions. Map badges show guard clearance, not
full medical/evacuation readiness. Surrender, automatic escalation and recovery
remain pending; the supported rescue/extraction path is described below.
`Domain/MissionCare.cs` derives patient conditions/medical Incident resolution
from the shared field-work ledger and checks secure evacuation routes. The
Holding **Patients & evacuation** panel offers the three authored Medic/MET1
stabilizations and route blockers. Treatment can trigger the authored suspicion
threshold encounter; other automatic escalation is still pending.
`Infrastructure/CareReader.cs` imports separately fingerprinted `missionCare`.
`Domain/MissionRescue.cs` / `Infrastructure/RescueReader.cs` add the supported
operative departure, AT_GATE/EXTRACTED state and persistent returned-mission
debrief. The party must physically return and redial to extract. **Reset mission**
beside Save/Load clears the prototype attempt without writing the saved slot.
SG team/Ready Room integration: [contract and workflow](docs/unity-ready-room-plan.md).

Deferred Communications design: [room, Haven needs, opportunity sweeps, and Mission Control](docs/communications-design.md).
This records the intended design alongside the provisional room catalog.

`Domain/SGTeams.cs` and `Presentation/ReadyRoomPanel.cs` implement permanent,
exclusive four-slot teams, physical Ready Room r6, saved designations/member order
and team-based mission assignment. Membership locks offworld and survives return
and Reset mission. The room is 1×1/CT1 with no Cores, stacking or joining.
`unity/tools/fixtures/bootstrap-before-ready-room.json` pins migration from the
old five-room base without inferring teams or changing its active expedition.
Starting-base storage: [room definitions, limits and remaining cargo work](docs/unity-storage-rooms.md).
Material Storage r7, Supply Storage r8, Equipment Storage r9 and Containment r10
are added below the work rooms; Warehouse r11 provides provisional 20-place
temporary holding, separate from accepting equipment for SGC use. `Domain/RoomStorage.cs` and
`Infrastructure/RoomStorageReader.cs` import their read-only configured limits;
selection shows EQ/CC tabs and bulk capacity. Occupied inventory/admission and
general offworld-item custody transfers remain pending. The first bounded crate/rifle
recovery is now implemented; see [cargo playtest and limits](docs/unity-cargo-recovery.md),
`Domain/RecoveredCargo.cs`, `Infrastructure/CargoReader.cs` and `Presentation/CargoPanel.cs`.
The same source IDs move through debrief, incoming inventory, Receiving and compatible
Containment, with a separately fingerprinted cargo ledger.
[Handling review and Warehouse](docs/unity-warehouse-clearance.md) now add
`Domain/CargoHandling.cs` / `Infrastructure/HandlingReader.cs`: authored safe/intact
findings, temporary Receiving custody with primary CC reservation, Warehouse
capacity and separate retention intent. Equipment clearance/issuing remains pending. The exact previous six-room
fixture is pinned in `unity/tools/fixtures/bootstrap-before-storage-rooms.json`;
schema-12 migration retains SG teams and active mission identity.
`bootstrap-before-warehouse.json` pins the ten-room schema-13 migration.
`previousProgressionSnapshot` retains original-roster save compatibility while
fresh Unity playtests use the separate all-tier-III override.
Clock/save/session boundaries are in `Assets/Orionis/{Domain,Application,Infrastructure}`.
Roster name selection is shared in `demos/shared/js/personnel-roster.mjs`; its
deterministic shuffle uses the existing pools without repeating the first surname
for a whole Profession. Automatic `Sr.`/`V.` progression suffixes are removed;
name-only save compatibility is pinned to `unity/tools/fixtures/bootstrap-before-suffix-cleanup.json`.
The profile/name pass also pins `unity/tools/fixtures/personnel-before-profile-preload.json`.
Snapshot `saveCompatibility` preserves its exact pre-communications (through31)
and pre-Hallway (through35) catalog scopes via `definitionScope`; the decoder
resolves these before legacy snapshot fallback. This prevents a modern save from
being checked by a pre-execution loader. `CampaignSaveTests` covers those scopes,
strict Response validation and version limits; snapshot tests pin their hashes.
Checks: `node --test demos/portrait-simulator/personnel-roster.test.mjs`.

Separate character cutout study: [Character sheet preview](demos/character-sheet-preview/README.md),
now authored SCML rigs and original transparent parts workbench at `/demos/character-sheet-preview/`.
Local purchased pack is Git-ignored; import with `python demos/character-sheet-preview/import-pack.py`.
Sampler: `spriter.mjs`; browser UI: `app.mjs`. No live character registry changes.
`normal-walk.mjs` derives the default unarmed loop from purchased rig parts,
with authored bat upper-body geometry and rifle legs; source animations preserved.
Backpack-free shirt fitting uses separate vertical leg lanes with continuous strides and corrected sleeve interpolation.
Optional side-specific plain limbs: `python demos/character-sheet-preview/prepare-plain-limbs.py`
exports local native-vector cleanup, short/long sleeves, masks and a before/after sheet into the ignored purchased pack.
Preview sidebar tiles choose each left/right upper arm, forearm and leg independently; styles preserve authored rig registration.
Torso tiles compare authored backpacks with local recolorable shirt surfaces for both characters.
Six profession clothing studies per character add editable vector details via `clothing_surfaces.py`, with existing material masks.
Checks: `node --test demos/character-sheet-preview/*.test.mjs` and
`node demos/character-sheet-preview/browser-smoke.mjs`. Does not activate a rig.

| Area | Start here | Implementation / purpose |
| --- | --- | --- |
| Demo hub/server | [demos/README.md](demos/README.md) | `demos/index.html`, `demos/serve.mjs`, `demos/hosting-status.mjs`; shared writable endpoints and static assets |
| Mission Author draft review | [README](demos/mission-authoring-simulator/README.md) | `demos/shared/mission-author/`; catalog validation, read-only adapters, deterministic selection, connected Stage/objective skeletons, source-backed Fact/clue/interaction drafts, dynamic possibilities, prospective recovery/result intent composition trace, whole-draft review/repair and Finalizer readiness report; browser UI in `demos/mission-authoring-simulator/` |
| Offworld | [README](demos/offworld-sandbox/README.md) | `demos/offworld-sandbox/app.mjs`; mission UI, deployment, movement, work, combat, dialogue and extraction |
| Sprite viewer | [README](demos/sprite-viewer/README.md) | `demos/sprite-viewer/`; manifest gallery, ZIP/folder/PNG comparison; local source saving/listing (`sources-server.mjs`, `/api/sprite-sources`), persistent rejections (`/api/sprite-reviews`, `artwork/sprite-sources/sprite-review.json`) enforced by `prepare`, automatic source reload and preview controls. Sources do not install active art. Browser check: `node demos/sprite-viewer/browser-smoke.mjs` |
| Character & portrait editor | [HTML](demos/portrait-simulator/index.html) | `demos/portrait-simulator/app.mjs`, `model.mjs`, `character-stats.mjs`; appearance, stats, progression and configured Tools |
| Room layout sandbox | [README](demos/room-sandbox/README.md) | `demos/room-sandbox/room-sandbox.js`; physical layout, joins, CT and shared base saves; `sprite-presentation.mjs` reuses Offworld image/variant/fallback primitives with schematic toggle. Checks: `node --test demos/room-sandbox/*.test.mjs` and `node demos/room-sandbox/browser-smoke.mjs` |
| Room staffing/process demo | [README](demos/room-staffing-demo/README.md) | `demos/room-staffing-demo/room-staffing-demo.js`; personnel, room processes and transfers |
| World map | [README](demos/world-map-simulator/README.md) | `app.mjs` UI; `model.mjs` geometry/network; `havens.mjs` population/economy; `address-codec.mjs` glyph addresses; `worker.mjs`/`batch.mjs` generation |

Each demo's HTML/CSS live beside its entry point. Tests are adjacent `*.test.mjs`.

## Unity offworld characters and expanded mission

Save schema32: `ConstructionState.ArchivedCargoSupply` preserves deposited
resource credits when mission Reset clears cargo. `RoomConstruction.Validate`
continues balancing stock against sites, clearing outputs and live/archived
cargo credits. Focused regression: `ResourceProcessingTests.LoadThenResetKeepsDepositsAndArchivesCreditsAcrossFurtherWork`.

Mission controls now use touching, profession-colored Actor hexes and a vector
`TravelArrowGraphic`; no second Actor picker is needed for those hexes. Combat
uses start/cancel confirmation and automatic rounds (`CombatPanel`). Inactive
character rigs retain Animator state so downed NPCs stay down. Explicit Reset
mission clears that mission's physical cargo/Receiving state, preserving base
assignments; Prepare redeployment remains the normal persistent progression path.

Hidden Store's second crate/Human coil rifle use the generic `CargoCache` groups
in `RecoveredCargo` and `CargoReader`, projected from shared mission instances.
Rock variability is authored in `room-construction-prototype.json` / its schema;
`TerrainClearing.Plan` deterministically selects 8–12 mixed 1/20-tick bubbles per
seed/cell with a Technician-I requirement. Legacy CLEAR_ROCK jobs keep their
fixed graph. Preview, progress and Operations read the same graph. Carousel
category jumps live in `BasePlanningPanel`. Focused regression:
`Tests/EditMode/MissionPolishTests.cs`.


- Shared mission projection: `unity/tools/bootstrap-snapshot.mjs`; pinned previous
  mission/combat in `unity/tools/fixtures/mission-before-offworld-expansion.json`
  supports migration. Main mission now includes ten authored stages/doors,
  four encounters and two gated worker clues; second-mission adapters remain pending.
- Art Lab idle/walk staging: `node unity/tools/offworld-characters.mjs`, or
  `--check` for the 63-file dependency manifest. Original vendor assets and
  generated Resources are excluded from Git. Rebuild main-project prefabs in
  Edit mode with **Orionis > Art > Rebuild offworld characters and motions**.
- Runtime: `OffworldCharacterPool`, `OffworldMapUnit`, `OffworldRigBindings` and
  `MissionMapView` under `unity/StargateOrionis/Assets/Orionis/Presentation/`.
  Editor importer: `Editor/OffworldCharacterImporter.cs`. Six professions plus
  Worker/Guard/Captain; seven idle/walk/social/work/fire/down states. Fixed 60-degree
  orthographic character renders preserve the 2D renderer. Map navigation:
  `MissionMapNavigation` and `MissionMiniMap`; subjects: `OffworldSceneActors` and
  `MissionMapSubjectHint`. Full sidebar actions remain visible beside door hexes.
- Setup/source presets/validation: [integration notes](artwork/toon-soldiers-proof/OFFWORLD-INTEGRATION.md).
  Focused domain coverage: `Tests/EditMode/OffworldExpansionTests.cs`.

## Offworld: where to change what

All runtime modules below are in **`demos/shared/offworld/`**:

| Module | Responsibility |
| --- | --- |
| `mission.mjs` | Compile/validate authored mission and archetypes; freeze definitions and build indexes |
| `runtime.mjs` | Deployment, clock, Gate connection, movement, visibility, return route and extraction |
| `field.mjs` | Observations, Recipe admission/execution, persistent work, one-Actor group-search jobs, effects and stationing |
| `campaign.mjs` | Objectives, incidents, combat, explicit hostile escalation and campaign refresh |
| `dialogue.mjs` / `npc.mjs` | Conversation graph/triggers/eligibility/effects; NPC disposition/suspicion/hostility |
| `recovery.mjs` | Loot/debrief eligibility and selected recovery requests; inspect before changing evacuation |
| `equipment.mjs` / `party-tools.mjs` | Profession/branch qualification, personal Tools and mission-issued party Tools |
| `personnel-save.mjs` / `roster.mjs` | Loadout validation, browser fallback/shared saves and deployment roster projection |

Presentation is in **`demos/offworld-sandbox/`**:
`setup.mjs` roster/deployment; `map.mjs` map and active-party cards;
`map-layout.mjs`/`hex-layout.mjs` layout; `conversation.mjs` dialogue markup;
`npc-presentation.mjs` visible NPC details; `combat-feedback.mjs` pacing/damage;
`recovery-ui.mjs` extraction UI; `outcomes.mjs` outcome presentation.
`app.mjs` connects these to the runtime and base-save service.

On the sprite experiment branch, `sprite-renderer.mjs` supplies optional world
presentation hooks to the same map renderer; `sprite-manifest.mjs` owns lookup
and `demos/shared/sprites/offworld/` contains placeholders.
[Sprite asset contract](demos/offworld-sandbox/SPRITE_ASSETS.md) defines final-art
requirements. [Production PNG contract](demos/offworld-sandbox/SPRITE_PRODUCTION_CONTRACT.md)
supersedes provisional ingestion advice; `prepare-sprite.mjs` / `prepare-sprite.py`
provide deterministic offline preparation/validation (optional Python/Pillow);
the Python worker's `center <input.png> --out <output.png>` command handles isolated
sprite centering/sizing, with explicit solid-color background removal. Its focused
tests are `node --test demos/offworld-sandbox/center-sprite.test.mjs`.
`unpack-sprites.py` validates strict three-variant source ZIPs before extraction.
Custom project skill: `.cline/skills/split-sprite-sheet/SKILL.md`, backed by
`split-sprite-sheet.py` for Python/Pillow-only three-column extraction and source/runtime
preparation. Direct use requires explicit asset, runtime size and padding; the optional
`prepare-sprite.mjs split-sheet` wrapper supplies manifest configuration. Test with
`node --test demos/offworld-sandbox/split-sprite-sheet.test.mjs`.
The View selector retains the schematic renderer.
Outstanding artwork queue: `prepare-sprite.mjs outstanding-prompts --out <fresh-directory>`
exports missing enabled production PNGs and confirmed regeneration requests from
`demos/shared/sprites/outstanding-sprite-prompts.mjs`. Review flags are explicit,
not automatically cleared by installation. Test with
`node --test demos/offworld-sandbox/outstanding-sprite-prompts.test.mjs`.
The viewer's `install-server.mjs` / `/api/sprite-install` prepares and validates
saved selections (including registered state pairs) and atomically updates
`demos/shared/sprites/active-sprites.mjs`. The same manifest reads that registry;
production PNG versions live under `demos/shared/sprites/offworld/production/`.
Folder imports refresh saved candidates; prepared batch-folder paths keep canonical
prepared identity and deduplicate against server-loaded previews.
The registry also retains installed variant pools; `variant-selection.mjs` picks
stable per-identity art at map load/deployment/reset, keeping state pairs matched.
Review rejection updates pool eligibility. `prepare-sprite.mjs variants-refresh`
recovers legacy installations by source/runtime pixel matching (`match-installed.py`).

The viewer's `character-study.mjs` / `character-colors.mjs` provide a presentation-only
technician v01 mask/color study. Its untouched source is under
`artwork/character-studies/technician-v01/`; controls do not install art or save
personnel. Additional source masks and registered head layers are separate work.
`demos/shared/sprites/character-art-prompts.mjs` owns the material-palette prompt
text and matched portrait requests. The latest whole-sprite queue is `artwork/sprite-prompts-v5/`,
including `profiles/`; `sprite-variant-prompts.mjs` defines shape/design style briefs
and grayscale/runtime-size review, not colorways. Older queues are preserved. Portrait import
and runtime masks are not implemented by this prompt update.
Registered head-kit prompts live in `artwork/sprite-prompts-v4/head-kit/`, generated
by `prepare-sprite.mjs head-prompts` from `demos/shared/sprites/head-kit-prompts.mjs`.
Templates, head shapes, hair, beard and eyewear request matching overhead/portrait
layers; no head-layer importer or compositor is implemented yet.
Jointed character rig proof: [rig contract](demos/offworld-sandbox/CHARACTER_RIG_CONTRACT.md),
`demos/shared/sprites/character-rig.mjs` (eleven parts, shoulder/elbow/hip/knee
hierarchy, affine pose sampler), `demos/offworld-sandbox/rig-renderer.mjs` (SVG),
`prepare-character-rig.py` (full-canvas normalization) and
`artwork/sprite-prompts-v4/rig-proof-jointed/` (master + eleven part prompts).
Review artifacts: `artwork/rig-sprint/jointed-proof-v04/` (walk/joints) and
`artwork/rig-sprint/holding-proof-v05/` (offline pistol/rifle grips and bends;
rebuild with `artwork/rig-sprint/preview-holding-proof.py`); resume checkpoint:
[rig sprint status](docs/character-rig-sprint-status.md). Earlier seven-part
sources remain historical. `active-character-rigs.mjs` stays empty; no live
rig art, movement interpolation or holding gameplay is active.

Modular room-art prompts (October 13): [provisional art contract](docs/offworld-modular-room-visual-kit-contract.md),
[plan](docs/offworld-modular-room-visual-kit-plan.md) and [preserved handoff](docs/offworld-modular-room-visual-kit-handoff-v2.md).
`demos/shared/sprites/room-kit-prompts.mjs` defines six registered pieces, three
coordinated families and exact provisional geometry (128-unit cell, 32/64/32 bands,
1024-square source, 128-square runtime frame). CT2/CT3 arithmetic is corrected.
Export via `prepare-sprite.mjs room-kit-prompts --kit receiving --out <fresh-directory>`;
omit --kit for all 19 base-room types. Initial Receiving/Material Storage example:
`artwork/room-kit-prompts-v1/`. Test: `node --test demos/offworld-sandbox/room-kit-prompts.test.mjs`.
Fresh Receiving queue (October 18): `artwork/room-kit-prompts-v2-receiving/`.
Strengthened NW corner geometry gates and role-specific perimeter conveyors /
inspection stations come from `room-kit-prompts.mjs`; original v1 prompts remain historical.
Shared-architecture trial: `artwork/room-layer-prompts-v1/` has three four-piece
wall families plus separately registered Infirmary furnishings. Export with
`node demos/room-sandbox/export-room-layers.mjs --out <fresh-directory>`.
`room-layer-contract.mjs` owns masks/prompts; `room-layer-study.mjs` supplies
independent imports and labeled schematic fallbacks in Room Sandbox's modular
preview (Composition → Shared walls + Infirmary). All prompt deliveries require
the exact PNG filename and clickable download link at both beginning and end.
Legacy room-tile/outstanding overlay queues remain compatible with installed keys;
modular preparation/ingestion, Offworld archetype mappings and renderer adoption are pending.

Modular assembly preview (October 17): `/demos/room-sandbox/room-kit.html`, linked
from Room Sandbox, loads `artwork/room-kit-studies/material-storage/b001/` (18
unchanged Downloads sources). `room-kit-layout.mjs` resolves cell boundaries,
open joins and reflected SHARED pieces; `room-kit-preview.mjs` compares 1×1,
1×2/2×1 and 2×2 with family/CT/door controls and source-frame validation.
`import-room-kit.py` validates and copies complete kits to fresh study batches.
Checks: `node --test demos/room-sandbox/*.test.mjs` and
`node demos/room-sandbox/browser-smoke.mjs --kit`. This preview does not activate
art in saved bases or Offworld; production preparation/installation remains pending.
The same preview has an open/closed door toggle and separate registered-leaf
file picker (`room-kit-doors.mjs`); unprovided closed art uses a labeled schematic
placeholder. Material Storage prompts are in `artwork/room-kit-door-prompts-v1/material-storage/`.

Room art coverage: `demos/shared/sprites/room-sprite-requirements.mjs` maps the
authored room/geology IDs to this same manifest. See
[room sprite list](demos/room-sandbox/SPRITE_REQUIREMENTS.md). Its additional
placeholders/prompts are visible in the Sprite Viewer. Room Sandbox now renders
the shared installed variants by default through `sprite-presentation.mjs`,
with a schematic toggle and existing CT/selection/staff-count overlays. Installed
`floor-room-*` transparent interiors replace individual props over separate floors;
`form.renderMode: "continuous"` gives any physical room one full-footprint
surface/overlay (Gate 3×3 and Cultural Platform 2×2); default `"tiled"` retains
per-cell surfaces. Continuous rooms support explicit doors or a rotating single
door. Generated multi-cell footprints remain one physical instance. Rooms without eligible
installed interiors retain props. Single-door interiors rotate with the door.
The refreshed complete prompt queue is `artwork/sprite-prompts-v4/`.
Room-only additions: `artwork/room-sprite-prompts-v1/` (19 requests).
Export a fresh focused queue with `node demos/offworld-sandbox/prepare-sprite.mjs room-prompts --out <new-directory>`.

Active pending whole-room interior studies: `artwork/room-tile-prompts-v3/` (10 requests:
Generator, Cultural Platform, Holding, Research and six authored Offworld stage archetypes).
The 15 settled room studies are excluded from generation; acquisition history remains
in `artwork/room-tile-prompts-v2/README.md`. Generated by `prepare-sprite.mjs room-tile-prompts` using
`demos/shared/sprites/room-tile-prompts.mjs`. Each produces one transparent three-cell
furnishing sheet with bottom-center door clearance; floors come from the tile system.
Current splitter modes are unsuitable for transparent full-frame overlays (see queue README).
Historical opaque v1 and transparent v2 prompts are preserved. Cultural Platform
now has a 2×2 Tech Platform-based structural catalog entry without cultural bonuses
or new Services. Offworld additions remain presentation studies, not room catalog
definitions. These keys are now registered for viewer discovery/installation
as transparent frame-preserving overlays. Room Sandbox consumes installed base-room
interiors through `sprite-presentation.mjs`; Offworld stage overlay layering remains
pending. Uninstalled room types retain existing furnishings. Test:
`node --test demos/offworld-sandbox/room-tile-prompts.test.mjs`.

Do not implement semantic game behavior only in UI markup.

Downloaded character-sheet reference extraction: `artwork/cc0-character-study/README.md`;
64 frames/61 part cutouts with JPEG limitations, source provenance and unmeasured
pivots. Independent of the active character rig sprint and runtime registry.

## Shared systems and authored data

| Location | Contents |
| --- | --- |
| `demos/shared/js/base-configuration.mjs` | Base validation, capacity, recovery reservations, mission reset cleanup and save/revision handling |
| `demos/shared/js/personnel-roster.mjs` / `personnel-panel.mjs` | Shared personnel identity, favorites, portrait overrides and presentation |
| `demos/shared/js/item-instances.mjs` / `process-transfers.mjs` | Persistent physical items, custody/process transfers |
| `demos/shared/js/rooms.js` | Shared room helpers |
| `demos/shared/map/renderer.mjs` | Reusable map surface rendering |
| `demos/shared/portraits/` | Bust/icon/token renderers, palette and `stats-radar.mjs` expertise presentation |
| `demos/shared/data/mission-author/` | Semantic authoring proof pack, catalog/draft schemas, structural/information/dynamic/result bindings and explicit Missing Operative context; unsupported guidance remains unresolved |
| `demos/shared/data/offworld/` | `missing-operative-001.finalized.json` playable mission; `archetypes.json`, party presets and encounter data |
| `demos/shared/data/personnel-*.json` | Names, presentation and loadouts (`personnel-loadouts.json` owns stats/progression/Tool configuration) |
| `demos/shared/data/base-configuration.json` | Shared writable base room configuration and reservations |
| `demos/shared/data/rooms_schema.json`, `room.schema.json` | Active nested room catalog and authoring schema; Room Sandbox normalizes via `demos/shared/js/rooms.js` |
| `demos/shared/data/rooms.json`, `base_tiles.json`, `base-classes.json` | Legacy flat room catalog and shared tile/Profession catalogs |
| `demos/shared/data/theory/` / `items/` | Simulator Theory import and Human/Asgard rifle fixture packs |
| Other `demos/shared/data/` JSON/schema files | Recipes, processes, contracts, requirements, instances, items, discoveries and hypotheses |

Read the actual fixture/schema before changing it. Keep authored packs intact;
do not split them into production content without an explicit request.

## Design authority and reconciliation

Profession method registry authoring handoff:
`docs/handoffs/profession-method-registry/README.md`, with the review-only
`demos/shared/data/profession-method-registry.schema.json` and example JSON.
This proposal format is not a runtime curriculum/Recipe importer; current
executable curricula/fieldGuidance gaps and future semantic validation remain
explicit. Existing Mission Author and M2 reference admission stay authoritative.


- [Theory library index](docs/theory/README.md): architecture read order and
  Profession curriculum navigation.
- `docs/theory/architecture/`: Theory authoring/schema, Knowledge/evidence,
  Recipe bubbles, incidents and execution plans/requirements.
- `docs/theory/professions/`: current Profession/branch definitions and origins.
- [Theory simulator index](docs/theory/simulator/README.md): room prototype
  contracts and test-content documentation.
- [World-map index](docs/world-map/README.md): simulator specification, Haven
  population/resources/trade and glyph-address encoding. The deferred
  [Act 2 Haven simulator slice](docs/world-map/act2-haven-simulator-slice-handoff.md)
  describes persistent Haven state and its Communications-facing opportunity feed.
- [Design consistency audit](docs/design-consistency-audit.md): design/demo
  alignment and remaining discrepancies.
- [Campaign reconciliation](docs/campaign-context-reconciliation.md),
  [nine endings](docs/faction-campaign-nine-endings-reconciliation.md),
  [central threat](docs/central-threat-reconciliation.md),
  [historical checklist](docs/historical-context-reconciliation.md): accepted,
  superseded and open context. Checked does not mean implemented.
- [Simulator decisions](docs/simulator-decisions.md): recent extraction,
  bypass, expertise/Stamina, containment and Cultural Platform decisions;
  dialogue/world-map work deferred there. Do not infer missing Recipes/content.

## Historical/reference material and handoffs

`Stargate_Orionis.md`, `memory.md`, `story_notes.md`, `reference_notes.md` and
the root comparison-game documents are broader/older context, not mandatory
first reads. Prefer specific current contracts and reconciliations for conflicts.

`CURRENT_TASK.md` references external Downloads handoffs. Those files are not
portable repository dependencies and may not exist in another agent's checkout.
Ask for missing handoff content rather than invent it. The playable mission is
the repository fixture above; do not assume an external replacement is enabled.

## Keep this useful

Update this map when moving/adding major modules or changing launch/test commands.
Put progress in the task log, rules in AGENTS, design in docs, and implementation
in the relevant subsystem. Avoid duplicating large design passages or transient
test counts here. Read targeted sections and tests after using the map to navigate.

Unity base presentation/recovery (October24): `Presentation/RoomInteriorView.cs`
shows physical-room staff/Core/bed slots below `RoomMapView`'s scrollable floor
grid. `Domain/PersonnelRecovery.cs` uses shared `personnel-recovery.json`/schema;
bed capacity projects the Infirmary patient tab in `rooms_schema.json`. Save26
persists separate bed assignments and passive recovery rule provenance. No
medical/replenishment work queues or new resource costs are implied.

UI-wave completion: `InspectionProgressView` projects existing work into the
shared bubble graphic for Receiving, Analysis and resource recovery. CargoPanel
uses independent item/action/detail scroll regions scoped to the selected room;
routing keeps the source queue and offers explicit Follow. `PersonnelCardView`
is shared by searchable roster, briefing/debrief and Ready Room
permanent slots. These are presentation adapters, not new execution systems.

Personnel profiles: `unity/tools/personnel-profiles.mjs` renders the existing
shared portrait busts and profession/specialization icons into the Unity atlas;
run with `--check` to verify freshness without rendering. `PresentationArt`
uses that atlas and existing nickname pools for display-only names.
`PersonnelCardView` shows health colors and two Tool-charge rows. Bootstrap
projection supplies the existing tierIII playtest override to configured Tools;
save27 migrates older loadouts without changing Tool instance identity.

Inspection animation: `Presentation/InspectionProgressAnimation.cs` retains a
per-session timeline across rebuilt trackers. It interpolates committed fractions
using observed tick intervals without predicting or changing simulation. Receiving
start/completion times distinguish repeated journal runs.
