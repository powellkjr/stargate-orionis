# Offworld map generator review

Reviewed November 14, 2026 against the supplied
`orionis_unity_offworld_map_generator_handoff.md`.

## Conclusion

The two-pass design fits the existing authority boundaries. M1 should run in
the independent Room Art Lab and prove geometry first. Generated geography,
executable mission content, and saved site identity need separate acceptance.

## Existing systems and useful predecessors

| System | Implemented | Reuse and limitation |
| --- | --- | --- |
| `demos/shared/mission-author/graph.mjs` | Seeded required-node route selection and optional connected Stage selection | Reuse graph diagnostics and deterministic selection conventions. It selects existing authored adjacency and creates no new floorplan. |
| `mission-author/determinism.mjs`, `trace.mjs` | Canonical inputs, named random streams, weighted selection and decision traces | Prefer this contract for M1 seed replay. The existing strategic simulator has a different seed implementation. |
| `demos/world-map-simulator/model.mjs`, `batch.mjs` | Seeded geometry, BFS, components, failures and seed batches | Reuse validation and batch-testing ideas. Its six-neighbor hex galaxy and Gate routing do not describe cardinal local Stages. |
| `demos/shared/offworld/mission.mjs` | Compiles authored missions, connected footprints, non-overlap, cardinal touching, references and supported effects | Reuse as the final playable-JSON gate. It does not prove a required-Stage traversal network or objective solvability. |
| `demos/offworld-sandbox/map-layout.mjs` | Places tokens on existing Stage cells with clearance | Useful placement reference. It does not generate Stage topology. |
| `unity/tools/mission-map-editor.mjs` and Room Lab `MissionMapDocument` | Shared JSON editing, presentation schema validation and explicit door anchors | Reuse formats and validation. Keep generator output as disposable lab data until reviewed. |
| Unity `MissionMapDefinition`, `MissionMapReader` | Footprints and explicit cardinal transition anchors | Existing map reader checks bounds, overlap, matching IDs and anchors, but does not independently prove connected Stage footprints or required graph reachability. |
| Unity `MissionField`, `MissionTravel` | Actor/Tool-qualified work, transition opening, observations, dialogue, objectives, extraction | Existing execution owners. The generator should reference them through authored data. |
| `unity/tools/offworld-package.mjs` | A reusable projection used by Last Transmission, including field effects and map anchors | Extend this supported subset when needed. It is not a full arbitrary-mission importer and does not project every browser event/condition contract. |
| `bootstrap-snapshot.mjs` | Existing benchmark-specific projection plus installed mission packages | Missing Operative still has substantial specific bindings. Avoid making its projection the new generator API. |
| Unity `CampaignSaveCodec` | Persistent work, subjects and mission state against selected definition fingerprints | Current geometry comes from the supplied fixture. A generated-site definition, algorithm version and immutable provenance need storage or a stable registry before return visits can be promised. |

The older useful simulators found in this checkout are Mission Author and World
Map. Neither contains the requested local three-pattern floorplan generator.

## Changes needed in the implementation plan

1. **M1 accepts explicit major-Stage requirements.** Read IDs and footprint needs
   from authored data. A semantic Mission Author Draft still needs objective
   and dependency bindings before it can become a playable mission.
2. **Topology and embedding must validate separately.** Arbitrary graphs and
   pinned directions may be impossible to embed. Use bounded deterministic
   retries or an unsatisfied-request diagnostic. Never silently remove a
   required Stage or relax an explicit constraint.
3. **Specify corridor ownership.** A corridor is either an authored transit
   Stage or part of a Stage footprint. It must not become an implicit link
   merely because two rooms touch. M1 can show transit geometry within existing
   Stage footprints and retain explicit Stage transitions.
4. **OPEN has two milestones.** Wall-free Stage geometry is possible now.
   Automatic boundary crossing with detection/event activation requires new
   presentation/navigation integration. Current travel uses explicit actions
   even outside, and Unity advances one simulation tick for committed travel.
5. **Qualification is later than topology.** Existing lock/hack/code work proves
   the generic opening path. The illustrative bridge, rope and lift methods
   were not found as executable Offworld content. Pathfinder tool labels do not
   establish the proposed Pathfinder Recipes or specialization admission.
6. **Temporary frontiers need explicit closure support.** Unity travel keeps an
   opened-transition list; field work opens transitions. Browser scheduled
   events exist, but current supported campaign effects do not provide a
   general transition-closing lifecycle. A timer alone cannot satisfy this.
7. **Persistent frontiers need site persistence.** Save the accepted definition,
   generation version and instance provenance before adding revisit guarantees.
   Do not regenerate against updated authored inputs or a different party.
8. **Validate real clearance.** Connected cells alone are insufficient around
   furniture, NPCs and door approaches. Reuse the lab furniture navigation and
   crowd tests when gameplay furnishings are bound.
9. **Keep generation metadata separate.** Major/minor roles, pattern choice,
   nominal/optional edges and trace records are generator metadata until a
   schema extension is explicitly validated. Strict Unity readers reject
   unknown fields. The new room interior scale is also separate from the
   Offworld integer Stage grid.

## Revised milestones

**M1a** adds a seeded, party-independent geometry generator and debug viewer in
the Room Art Lab, using the established Stage/cell/cardinal-anchor formats.
Validate unique IDs, connected footprints, non-overlap, explicit touching
transitions and entry-to-required-Stage reachability for all three patterns.
Show seed, pattern, actual edges and diagnostics. Exercise at least 100 seeds
per pattern as a provisional smoke size.

**M1b** checks placement clearances and produces a reviewed map handoff for an
existing compatible authored mission. Preserve its content dependencies,
instance positions and keyed activity bindings. Topology success alone does not
authorize replacing the active mission.

**M2** adds optional geography and a registry referencing actual authored
environment/Recipe implementations. Preserve the nominal graph and test two
supported realizations. Report missing content rather than inventing methods.

**M3** adds pre-commit party selection and authored frontiers after site
persistence and transition-expiry contracts exist.

**M4** installs the accepted generated mission package through a supported
projection/import boundary and verifies navigation, work, optional access,
extraction, save/load and return visits.

## Review verification

The existing Mission Author, World Map and mission-map editor Node suites passed
101/101. Runtime/campaign/admission and bootstrap-projection checks passed37/37.
These tests verify existing mechanisms,
not the unimplemented generator or complete arbitrary-mission solvability.

The user authorized starting M1 after this review, keeping it in the Room Art
Lab. All numerical generation budgets remain provisional test tuning.

## M1a delivered after review

The generator now directly reuses the Mission Author named RNG in
`demos/shared/map/generator.mjs`. The CLI under `unity/tools/` supplies source
hashes and validates authored Stage archetypes. Room Art Lab's
`OffworldMapGeneratorWindow` shows the generated cells, coordinates, explicit
links, required-stage reachability, accepted seed/pattern, source hash and a
disposable 3D preview.

The input contract currently supports required Stage IDs/archetypes and minimum
content rectangle dimensions, entry Stage, seed, pattern and integer map bounds.
It rejects unknown constraints. Slot placement grows a cardinal connected graph
and adds other available neighboring edges. The bounded deterministic search
tries32 placements. HALLWAY keeps each content rectangle and uses the endpoint
Stage footprints for corridor arms. ADJACENT and OPEN use contiguous rectangular
regions at the largest requested slot dimensions. These are prototype choices.

The versioned generation envelope stores request, trace, nominal transition IDs,
source provenance and an explicit `playable: false`. Its nested geometry uses
the current map, Stage-cell, cardinal transition and door-anchor field formats.
It contains no mission subjects, Recipes, objectives or implicit door access.
It is not an Offworld playable JSON export.

Both existing mission Stage sets passed100 seeds in each pattern,600 layouts
total. Six Node regression tests also cover replay, input ordering, negative
constraints, corrupted geometry and single-stage maps. Six Unity EditMode tests
load both source sets in all patterns, verify physical anchors using the lab's
existing document model, and build isolated previews. Source files and active
scene state are checked for preservation.

Remaining M1b work includes exact/pinned layout constraints, content placement,
furniture/NPC clearance and the supported executable-mission handoff. OPEN
automatic crossings, optional enrichment and generated-site persistence remain
at the later boundaries identified above.


## M1b supported content handoff delivered

Content binding now relocates source instances and keyed markers while retaining
local offsets, facing, physical identities/payloads and gameplay references.
Only authored transitions survive in a handoff. Missing physical door pairs and
unbound HALLWAY hidden/blocked states prevent export. A bounded deterministic
ADJACENT search finds a compatible layout for Last Transmission (`m1b`, accepted
candidate `m1b:369`) without changing its content or access requirements.
The existing compiler, marker validator and package projection gate the result;
the projector retains explicit reviewed door anchors and rejects invalid ones.

The lab reuses FurnitureNavigation and ActorAvoidance separation for static
furniture/wall clearance, parked NPCs, door approaches and routes to keyed work
positions. Export rechecks clearance and source SHA256, validates a temporary
mission copy, then writes new mission/review files without overwriting sources
or installing anything. The review records algorithm, actual seed, source hash,
placement provenance and clearance limitations.

Focused verification:34 Node tests and9 native Unity EditMode checks passed.
The positive export uses the existing Last Transmission source. Negative checks
cover missing/crossing route bindings, sealed furniture corridors, actor overlap,
stale fingerprints, existing destinations and invalid explicit projection anchors.
The lab remains stopped and the game Editor/live mission are untouched.

Limits are explicit: source data has no Last Transmission furniture footprints,
so its static check does not certify unspecified game furnishing. Dynamic party
traffic, arbitrary pinned/exact-shape constraints, executable bindings for new
hidden/blocked geography and source-independent mission synthesis remain gaps.
These unsupported constraints still fail closed. M2's optional enrichment must
use authored environment/Recipe implementations; site persistence, OPEN crossing
and installation remain at their previously identified milestones.


## M2 supported optional geography delivered in the lab

The existing Mission Author remains the semantic engine and browser authoring UI.
The lab reuses its authority registry, catalog/context validation, candidate
admission and named RNG; no parallel semantic definitions or Unity authoring UI
were introduced. `enrichment.mjs` derives an environment/access reference registry
from current authored Stage-purpose bindings and compiled mission Recipes.

The supported geography addition is a connected floor recess owned by an
existing Stage. It preserves original cells, nominal graph/anchors, content
rectangles and hidden passages, avoiding other Stages and protected route space.
This first slice does not create additional semantic rooms, subjects, loot,
Recipes or discovery rules. Realization references copy the existing executable
contract exactly and remain reference-only, not actor qualification or execution.
The code-entry and hacking methods for Processing-to-Lab are both supported and
produce identical geography with different authored requirements.

Verification passed34 Node tests, including150 seeded enriched layouts across
three patterns, and12 native lab EditMode checks. Both realizations render and
have actor-clearance routes into their optional recess; ordinary M1/M1b tests
still pass. CLI smoke checks confirm identical geometry and blocked export for
an unresolved enrichment request. Source/context authority fingerprints are
retained and rechecked on export. The lab is stopped; no live game operation,
mission reset, source-file rewrite or desktop capture occurred.

Current gap: Last Transmission has no authored Mission Author environment
context, so M2 reports it UNRESOLVED instead of inferring room meaning. Missing
Operative supplies the current supported context. New bridges/ropes/lifts lack
executable authored implementations and are not invented. Dynamic party traffic,
new semantic Stage content, generated-site persistence and transition-expiry
contracts remain outside this lab slice. M3 must respect those prerequisites.
