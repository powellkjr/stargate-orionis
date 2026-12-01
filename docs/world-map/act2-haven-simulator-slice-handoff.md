# Stargate Orionis: Act 2 Haven Simulation Slice

**Status:** Implementation handoff for Codex. Consolidates decisions from the design conversation.  
**Scope:** Five authored Haven start states, deterministic campaign placement, two competing faction presences per Haven, NPC-coordinated minor activities, authored event outcomes, and persistent changes to shared world state.  
**Authority:** Existing repository Theory, profession curricula, Rooms/Cores/Recipes, cargo, World Map geometry/population/trade rules, and mission objective contracts take precedence over illustrative examples here. This document does **not** declare unverified sample facilities, quantities, faction names, or game mechanics to be canon.

## 1. Target slice and non-goals

Build a **standalone, deterministic Haven-state simulation slice set during Act 2**. The main deliverables are:

1. A reusable **Haven start-state authoring schema** and validated fixture set for five Havens.
2. Global initialization assigning those authored states to compatible Stargate/Haven positions from the existing seeded World Map, yielding stable persistent IDs and references.
3. A single **Haven simulation** for faction presence, NPC scheduling, projects, needs, incidents, opportunities, resolutions, and persistent state changes.
4. Observable deterministic traces/tests demonstrating competing faction progress across campaign hours without generating a mission every hour.
5. A **logical Haven-base/infrastructure schema** referencing actual Room/Core/Recipe catalogs; it must preserve facility progress and faction physical footprints for future Unity rendering.
6. A small communications-facing **opportunity feed**. Full Communications room UI and Unity Haven rendering are outside this slice.

**Explicitly out of scope:** Central Threat assets/logic; Act-boundary goal-selection/major transition implementation; detailed full-scale economy; simulating every inhabitant; procedural 3D Haven rendering; full Mission Generator; any new generic combat strength score; replacing existing World Map and construction catalogs. Treat Act 2 as a fixture setting, not proof Act 1 is implemented.

## 2. Existing repository systems to reuse

Review the authoritative files in the active branch **before implementation**. The following were previously inspected at `codex/verified-checkpoint-2026-11-14`; reconcile with newer repo state rather than assuming the checkpoint remains current.

- `docs/world-map/world-map-simulator-v1.md`: geometry seed vs campaign seed; approximately 100 seeded Havens, knowledge separation, faction placement.
- `docs/world-map/havens-population-resources-trade.md`: population support scales P1/P4/P16, cohorts and ration demand, Food/Supply/Material resource states, Material quality, trade limits, infrastructure/defense constraints.
- `demos/world-map-simulator/model.mjs`, `havens.mjs`, `README.md`: implemented seeded Haven placement, population and economic metadata, potential trade matching, SGC Knowledge gating. This is **not** a running hourly economy or Haven AI.
- `docs/theory/professions/specializations-and-haven-context-handoff.md`: existing faction history/governance/cultural/naming context; NPC/Haven relationships.
- `docs/theory/professions/specialization-haven-assignment-supplement.md`: fixed origins of 18 specialization stories, but most named Haven/NPC identities remain to be authored. Do not silently override these.
- Relevant existing Room, Core, construction, installation, cargo, mission-authoring and Reality/Knowledge definitions, located from repository index and current code.

**Important existing constraints:**
- Major factions: **Scions, CLP, Concord**. **Moy'na** is a species, not another faction, although historical World Map identifiers may still say Moy'na.
- Starting world distribution targets about 40 Scion, 25 CLP, 15 Concord, 20 Independent Havens. Authored fixtures must occupy compatible slots without adding five extra Havens or corrupting these counts. Primary map affiliation is separate from *every faction present*.
- P1/P4/P16 describe ration-support **capacity**, not actual population or individual building size.
- Food, Supply, Material are established resource types. Preserve existing cargo movement/receiving and trade rules: **at most one trade per Haven per hour**, not a mandate to trade hourly; no instant faction-wide resource pooling.
- Havens use the same underlying Rooms, Cores, platforms, construction tiers, installation Recipes and capacity rules as the player. Existing facilities are real records, not arbitrary goal counters.
- Player Knowledge is separate from campaign Reality. The simulator may know a Haven or hidden faction actor whom SGC does not.
- No generic strategic `MilitaryStrength` substitute for installed defensive infrastructure.

## 3. Core model

```text
Fixed Geometry + Campaign Seed + Authored Haven Starts
  -> deterministic assignment to compatible World Map Haven/Gate slots
  -> persistent Haven Instances with shared Reality
  -> 2 Faction Presences per Haven (Act 2 fixture)
       -> named NPCs (activity tags, visual reference, capabilities)
       -> faction Act goal (verifiable end-state conditions)
       -> persistent projects and construction/acquisition milestones
       -> NPC-coordinated activities
       -> state-backed needs
       -> authored opportunities and events
  -> manual SG / auto SG / independent-world resolution
  -> one validated application of world effects
  -> reevaluation of projects, needs, actors, assets and contacts
  -> Communications reads eligible opportunities
```

Every Haven is a shared stage on which **two factions act independently and may compete, negotiate, coexist or both succeed**. No mandatory positive/negative alignment. Any pairing: Order/Order, Order/Chaos or Chaos/Chaos. Central Threat is deliberately omitted for this slice; do not hardwire a two-presence maximum as a permanent game rule.

**Faction identity vs faction presence:** global faction/org identity defines broader character and conventions; local presence defines *this Haven's* NPCs, goals, projects, holdings and activities. Pirates and raiders may have larger regional networks or be purely local organizations. Local hooligans need not report to galaxy-wide leadership.

**Faction archetypes** (identities and concrete catalogs need checking against canon):
- Order: Scions, CLP, Concord; Independent local organizations can govern Havens.
- Chaos proposed niches: pirates primarily target **Supply**, raiders **Material**, zealots **personnel**, research thieves **actual research records, equipment, specimens or staff** (not an invented Science resource), and possible poachers of organisms/biological assets. These are proposals, not a requirement to implement all five chaos types in this slice.
- Central Threat would eventually use the common actor/project model but is deferred.

## 4. Initial authoring data contract

Use separate schemas/tables with **stable IDs and references**, not a giant nested bespoke Haven script. JSON Schema or equivalent validation is desirable. Field examples below are logical suggestions; adapt naming to existing repository conventions.

### 4.1 Haven identity / start

```yaml
havenStartId: clp_education_start  # authoring identity, not Gate ID
identityRef: clp_education_identity # name, history, culture, naming profile
primaryMapFaction: CLP             # compatible World Map slot
placementConstraintsRef: clp_education_placement
startingAct: 2
populationProfileRef: clp_education_population
resourceProfileRef: clp_education_resources
spatialDevelopmentRef: clp_education_zones
startingPresenceRefs: [clp_local, zealot_local]  # exactly 2 for this fixture
initialAssetRefs: []                # logical structures/facilities and inventories
initialIncidentRefs: []             # optional, must be supported by actual Reality
```

Global init must assign authored starts **once** to appropriate existing Haven/Gate slots. Do not assign a fixed Gate address inside an immutable Haven identity. Resolve references and verify no slot collisions, faction-compatibility violations or invalid resource/population combinations. Preserve the unaffected World Map placements. Persist assignment and post-init world state. Loading saves must never rerun generation.

### 4.2 Faction presence / local organization

```yaml
presenceId: clp_local
havenInstanceRef: <assigned at init>
factionRef: CLP
organizationRef: clp_local_education_coalition
actGoalRef: expand_industrial_education
npcRefs: [mara, tomas, sera]
projectRefs: [build_schools, recruit_teachers]
assetRefs: []
relationshipRefs: []
```

Primary map affiliation, facility **origin**, asset **ownership**, practical **control**, custody and access rights are distinct facts. Don't use a single arbitrary `influence: 75` or `controlsGate: true` as a replacement for the actual records. Shared facilities and negotiated access must be representable. Faction presence can persist after loss of political control.

### 4.3 NPC definition and state

```yaml
npcDefinition:
  id: mara
  originHavenStartRef: clp_education_start
  name: <authored or seeded from naming profile>
  backgroundRef: <reference>
  visualRef: <persistent NPC visual definition>
  initialActivityTags: [GOVERNANCE, DIPLOMACY]
  capabilityRef: <profession/stat block reference if relevant>

npcState:
  npcId: mara
  currentHavenInstanceRef: <persistent reference>
  presenceRef: clp_local
  condition: available
  activityTags: [GOVERNANCE, DIPLOMACY]
  currentActivityRef: null
  relationshipRefs: []
  historyRefs: []
```

Core **proposed** activity tags: `GOVERNANCE`, `LOGISTICS`, `DEVELOPMENT`, `SECURITY`, `POPULATION`, `DIPLOMACY`. A functioning starting Haven should have **coverage across its NPC roster**, not all six on every faction presence. Tags can be spread across one, three or twelve NPCs; **each available named NPC coordinates at most one active activity** for first slice. NPC tags express coordination responsibilities, **not Profession skills or Recipe competency**.

Named NPCs should be meaningful, player-recognizable contacts. Each has a persistent `visualRef` resolving model/portrait/appearance. Rendering and spawn position are **not** responsibilities of the Haven scheduler; initial visual placement input to Unity is unresolved.

**Naming requirement:** derive faction and Haven-specific naming profiles from existing repository naming/culture references. NPC names should normally reflect **cultural origin**, not automatically current faction membership. Make seeded names deterministic and collision-checked. Give hostile NPCs equivalent NPC definitions, stat blocks/capability references, visuals, tags, goals, projects and persistent state.

**Availability and succession:** capture/death/departure immediately removes operational coverage but does not erase an NPC's tags or history. A vacancy can produce a need. Do not spawn replacement immediately to trivialize rescue; when justified, generate/promote a persistent new named character from Haven population or another supported source, seeded by stable event ID. Ensure a one-NPC Haven cannot permanently deadlock. Permanent tag gain/loss and strategic reshuffling belong at **Act boundary** (not implemented yet). Temporary availability changes occur hourly/as events resolve.

### 4.4 Act goals, projects, milestones

An Act goal defines **required verifiable world conditions**, not an arbitrary percentage and not an automatically assigned pass/fail on a supposedly good objective. Each presence has its own Act 2 goal; both may succeed or fail independently.

Illustrative target A: **two operational CT1 Cultural Platforms, each with an installed School Core**. Illustrative target B: **one operational Supply Storage facility containing 1,000 Supply available to the faction**. **Validate these exact platform/core/storage items against existing catalogs**; if unavailable, represent as schema/test placeholders and flag, do not invent functional production assets silently.

Projects describe concrete construction, installation, staffing, trade, acquisition, negotiation or disruption work. Milestones are satisfied by actual **built facility, installed core, cargo, accessible stock, valid personnel, control and access state**. Preserve partial progress (e.g., one platform complete; second core pending). A destroyed building can cease satisfying the current end-state goal, while its past construction remains in history.

There can be multiple methods toward a goal: **build, trade, negotiate, share, recover, steal, seize, sabotage** when permitted by authored rules and actual capabilities. Objectives define *what must be true*, projects and activities *how actors try to get there*. A completed project does not require that SGC intervened.

### 4.5 Infrastructure / spatial-development contract

For this slice keep **logical asset records and zoning intent**, not full Unity Room geometry:

```yaml
spatialDevelopment:
  layoutPattern: NORTH_SOUTH  # examples: EAST_WEST, CENTER_OUTSKIRTS
  sharedZoneRefs: [gate_complex]
  presenceZones:
    - presenceRef: clp_local
      zoneRef: south_industrial
      expansionDirection: NORTH
    - presenceRef: concord_local
      zoneRef: north_civic
      expansionDirection: SOUTH
```

Persist strategic facility/Room/Core references, CT, build/install progress, operational status, origin faction/culture, controller, owner, access, location/zone and damage. Actual construction/installation must use catalog Recipes; installation and uninstallation are inverse Recipes where applicable. Cultural platforms or faction technology can signal presence visually. A contested CLP/Concord Haven should **eventually** show mixed faction buildings, technology and expansion fronts; pirates/raiders might occupy outlying compounds or embed cultural/operational facilities. **Do not fabricate completed facilities just for scenery.** A captured facility retains its structural origin with occupant modifications. Defer physical rendering but keep the data to support it.

## 5. Minor activity scheduler

- **Hourly evaluation is not hourly generation**. A Haven may have no new opportunity for many hours. No fixed '24 events per day' cadence.
- During Act 2, faction **major goals remain fixed**. Evaluate minor projects, resource changes, incidents, actor availability and coordination; major goal transitions happen at Act boundaries and are outside this slice.
- An available named NPC coordinates **one activity** at a time, matched by required activity tags. An NPC can manage a long rescue or construction effort for hours/days. Activities have stable ID, source need/project/incident, assigned NPC, priority, status, phase/progress, `nextEvaluationHour`, and possible deadline.
- A need may exist **without** an active NPC or an available mission. Prioritize urgent incidents and critical functionality above routine projects, modulated by authored faction priorities. Interrupt/pause lower-priority activities without erasing progress. Busy NPC ≠ vacant capability tag.
- Ordinary Haven operations can run in the background; named NPC coordination limits **player-facing coordinated activities** and major initiatives, not all ambient life/economic throughput.
- Trade processing can realistically take two or more hours despite existing **one-trade-per-Haven-per-hour maximum**. Do not create instant or guaranteed trade every tick.
- An activity may resolve internally or by interaction with another Haven. SGC is only one possible participant.
- Conditional incidents must have real prerequisites and actual affected entities. A shipment theft requires an actual shipment and capable actor, not a randomly created objective. Prevent duplicated active incidents/needs/opportunities by stable IDs and deduplication keys.
- All tie-breaks and probabilistic evaluations must be deterministic for equivalent starting state, seed, elapsed campaign time and actions. Don't consume order-dependent RNG in a way that changes outcomes when a UI opens or an unrelated Haven ticks.

## 6. Opportunities, event outcomes and resolution

An event has a persistent identity, real participants/assets, **authored possible outcome contract** and a scheduled time at which world events must progress even without SGC.

```yaml
event:
  id: event_teachers_captured
  involvedEntityRefs: [clp_haven, captors, captive_npc_ids]
  outcomeSetRef: teacher_capture_outcomes
  resolutionAtHour: 48
  status: active

opportunity:
  id: rescue_teachers_request
  sourceEventRef: event_teachers_captured
  requestorPresenceRef: clp_local
  coordinatingNpcRef: mara
  sourceHavenRef: clp_haven
  targetHavenRef: raider_haven
  tags: [RESCUE, SECURITY]
  opportunityExpiresAtHour: 44
```

**Opportunity expiry is NOT automatic mission failure.** Deferring or ignoring a lead does not resolve the world event. At the scheduled resolution point, independently simulate a plausible authorized outcome based on actual Haven/actor capabilities, resources, circumstances and deterministic randomness. The Haven might succeed, fail partially, negotiate, lose assets, or transform the incident; outcomes are not universally good/bad. An already deployed SG intervention has explicit concurrency/timing rules; do not simultaneously resolve its target event independently.

**Same authored outcomes, three execution methods:**
1. **Manual SG**: actual player actions in the generated encounter lead to valid authorized effects.
2. **Auto SG**: SG team capabilities, tools, preparation and scenario constraints select a valid outcome procedurally.
3. **Independent world**: available Haven/faction actors, relationships, resources and circumstances select a valid outcome at the scheduled time.

The **mission author** supplies the allowed outcome conditions/effects as real world-state contracts, which Mission Generator receives. Mission Generator cannot redefine success, fabricate cargo or override Reality. Allow composable outcome dimensions where needed (e.g., cargo recovered or destroyed; captives rescued or moved), rather than one false binary success flag. Outcomes update actual entity state atomically and idempotently with validated preconditions and stable history records. Post-resolution reevaluate existing needs; **do not directly spawn a scripted follow-up mission**. Example: transferred stolen cargo creates a new custody/location fact; a continuing material shortage may later drive a new recovery/trade need.

**World-facing resolution source:** record **SGC involvement or actual non-SGC actor**, never `MANUAL_SG` versus `AUTO_SG` in world-facing Reality, relationships or NPC knowledge. Mode of execution can exist only in runtime/debug traces. Even SGC involvement is not automatically **known** by every NPC: Knowledge/evidence is separately modeled. An operation can be covert.

## 7. Initial five Haven fixtures (examples, not approved lore)

Each fixture starts Act 2 with **two meaningful competing presences**, goal-owned projects, at least one named coordinator per participating local presence as appropriate, and overall Haven core tag coverage. Make the opposing side *equally modeled*, including antagonist stat/capability data and visual references. Ensure resource/personnel/facility conflicts are **real** and can be resolved multiple ways.

| Fixture | Presence A | Presence B | Interaction to test |
|---|---|---|---|
| CLP education | CLP education expansion | Local zealot/recruitment group | Schools and instructors vs competing personnel recruitment/cultural agenda |
| Scion restoration | Scions restoring infrastructure | Material-focused raiders | Construction and relic/facility access vs material seizure |
| Order/Order | Concord | CLP | Competing developments/rights over valuable resources, joint or exclusive solutions |
| Independent trade | Independent local organization | Pirates | Local trade infrastructure vs pirate Supply operations |
| Contested chaos/chaos | Pirates | Raiders | Supply network vs Material acquisition and Gate/facility access |

Use the **same generic runtime and schemas** for all five; do not custom-code per-Haven state machines. Choose concrete names, naming profiles, NPCs, visual references, starting equipment/resources, real goal targets and two or more projects per presence during fixture authoring. If catalog assets are missing, use **explicit unresolved catalog references** or a narrowly isolated mock fixture layer, never silently introduce canonical Rooms/Cores.

Fifth Haven's primary World Map affiliation should be selected compatibly (likely Independent), while pirates/raiders are separate active local faction presences. 'Hostile' is **not** a new civilization-level affiliation or automatic faction alignment.

## 8. Suggested implementation phases

### Phase A: Repository reconciliation and schema
- Inspect current World Map, authoritative factions, Rooms/Cores/Recipes, cargo, mission objective, Theory/Reality/Knowledge, naming and visual NPC definitions.
- Deliver schema files and validator for identities, faction presences, NPC definitions/states, visuals, goals, projects, assets/spatial profiles, activities, needs, incidents, opportunities and outcomes.
- Explicitly report field/catalog conflicts and unresolved placeholders.

### Phase B: Deterministic global initialization
- Select compatible World Map Haven slots and assign the five authored starts without changing fixed geometry.
- Persist slot/Gate references, all NPC IDs, assets, names, initial state, separate SGC Knowledge and reproducible seed metadata.
- Validate six-tag Haven coverage, valid references and faction pairings; do not auto-heal invalid authored fixtures by silently adding NPCs.

### Phase C: Minor simulation and competing projects
- Implement NPC availability/one-activity limit, scheduler, real milestone evaluation, shared resource/personnel contention, pause/resume and conditional incidents.
- Prove progress of actual logical assets and stockpiles, not arbitrary percentages.
- Produce no opportunities when conditions do not justify them.

### Phase D: Outcome pipeline and communications-facing feed
- Define authored outcome contract with real effect validation and independent resolution timer.
- Implement world simulation when SGC does not act and a stub boundary for manual/auto SG results (both world-facing `SGC`).
- Expose stable deduplicated tagged opportunities to the separate Communications pipeline.
- Persist event/resolution history and recompute needs from changed Reality.

### Phase E: Five-fixture validation
- Run deterministic traces across multiple hours/days for all five Haven fixtures.
- Demonstrate both factions can advance simultaneously, contest the same facility/resource, negotiate or seize alternate means, and experience setbacks.
- Report actual artifacts and screenshots/trace links as appropriate; no requirement to render final Unity Haven maps.

## 9. Acceptance tests

1. Identical seeds, authored inputs and action sequence yield identical Haven placement, NPC names, activities, events, outcomes and resulting state.
2. Changing campaign seed may change Gate assignment while preserving authored Haven identity; no collision or inappropriate primary-faction placement.
3. Loading a saved campaign never reinitializes or rerolls entities.
4. One NPC with six core tags provides at most one simultaneous coordinated activity; three NPCs may coordinate up to three if suitable and free. Both presences contribute to the Haven's core functional coverage.
5. NPC capture temporarily removes tag availability and pauses their activity; replacement/reassignment follows explicit rules, not instant respawn.
6. No forced hourly mission generation: 24 hourly ticks with one ongoing rescue do **not** yield 24 rescue leads.
7. Trade scheduling respects *at most* one trade/Haven/hour and valid physical transfers; no magically balanced deficits.
8. Two factions can independently make progress on the same Haven while competing for material, Supply, personnel, site access or facilities.
9. Concrete Room/Core/platform and storage goals update as structures are built, installed, supplied, damaged, transferred or destroyed. Alternate negotiated/seized facility access can satisfy appropriate authored goals.
10. Expired/deferred Communications opportunity does not mark an event failed; timer selects valid independent world outcome and applies real effects.
11. Manual and auto SG resolution are indistinguishable in world-facing resolution source; NPC knowledge is derived from evidence, not play mode.
12. Event effects are atomic/idempotent; no duplicate cargo, NPCs, asset ownership or repeated resolutions.
13. A continuing loss/shortage can produce later needs through state reevaluation; no obligatory scripted follow-up.
14. All faction presences use same activity/event/outcome schemas, including hostile NPCs and their projects.
15. Visibility-ready logical zoning + building-origin/controller data can explain a mixed CLP/Concord architectural footprint without having to render it now.

## 10. Decisions vs open implementation details

**Accepted design direction:** five authored starts; act-2 two-presence slice; major goal stable during Act; actual facility/inventory conditions as milestones; NPC activity tags and one coordinated activity per NPC; shared world state; delayed/event-driven opportunities rather than hourly mission output; event outcomes authored in advance; three resolution execution paths but only SGC vs other *world-facing participation*; factional spatial footprints captured logically.

**Explicitly open / do not silently decide:** final exact naming profiles and NPC identity list; exact identity/status of science thieves and poachers; whether examples `CT1 Cultural Platform`, `School Core`, and `Supply Storage` exist in current catalogs and their genuine Recipes; exact resource quantities, milestone durations, random weighting and NPC stat block shapes; whether visual definitions feed initial Unity spawn placements; detailed shared-control implementation; major Act progression, faction-wide AI, Central Threat, and full economic simulation.

**First Codex instruction:** Reconcile this handoff against the current repo and authoritative definitions; present a short mismatch/blocker list. Implement a minimum runnable schema + five-fixture state simulator with deterministic tests, not another design-only document or new parallel resource/construction rules.
