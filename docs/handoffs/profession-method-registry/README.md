# Profession method registry authoring handoff

Give this handoff, the schema and the example to the other chat. The ZIP includes
all referenced authority documents and useful current fixtures, with repository
relative paths retained. Start here; do not load every fixture indiscriminately.

## Copy/paste request for the authoring chat

Create `profession-method-registry.proposal.json` matching
`demos/shared/data/profession-method-registry.schema.json`, plus
`profession-registry-authoring-notes.md` describing unresolved requirements,
conflicts and coverage. Use the included example as a shape/reference example,
not as completed content. Fill the six professions from the supplied authority
texts and reuse actual executable Recipes where available. Do not force a method
quota or fabricate content to make the registry look complete.

This is AUTHORING_PROPOSAL data for review and a future adapter. It is not an
executable import, new canonical Theory pack, replacement Recipe system, or a
Unity port of Mission Author. Do not change game code or canonical fixtures.

Read first:

1. `docs/theory/professions/profession-context-handoff.md`
2. `docs/theory/professions/profession-boundaries.md`
3. The schema and example.
4. Each profession's relevant summary under `docs/theory/professions/`.
5. Only relevant specialization or architecture details when needed.

Authoring rules:

- Keep exactly six base profession records. Use the supplied lower-case base IDs,
  uppercase runtime names and TE/SC/ME/ST/SO/DI codes. The schema checks mappings.
  Keep tiers I, II and III within the documented profession boundaries.
- Base Tier III is ordinary senior competency, not specialization capability.
  Specialization references must cite the supplied authoritative definition.
  A source citation does not grant a branch, tier, Tool or mentor eligibility.
  Record unresolved executable specialization IDs/requirements explicitly.
- Profession competency is trained method. Subject Theory, current Knowledge,
  physical state, Tool Service, Room Service and availability remain separate.
  Never infer missing science from high profession tier or possession of an item.
- Preserve Science/Analysis/Research boundaries: observation and bounded findings
  do not create institutional Theory. Technician implements known principles;
  Medic care does not automatically resolve environmental causes. Scout does not
  reveal hidden truth; Diplomat does not read minds or enforce commitments.
- Each bubble has at most one actor requirement, one Tool Service and one Room
  Service. Use multiple dependent bubbles for multiple actors or independent
  capabilities. Do not invent a combined Service to bypass that rule.
- The bubble fields are authoring annotations, not executable Recipe definitions.
  Existing Recipe effects, state predicates, durations, costs and physical
  outputs are referenced through source citations rather than duplicated in a
  new effects language. Runtime must resolve references and validate them later.
- `REFERENCED` means the method points at a real existing executable mission
  Recipe; `recipeRef` is required and the method has no unresolved requirements.
  Its summary must exactly agree with that compiled Recipe, including inherited
  archetype defaults. It is still part of an authoring-proposal file, not approved
  curriculum certification. A mission-specific example is not a universal rule.
- `PROPOSED` is a documented candidate without an executable implementation;
  `UNRESOLVED` means a required contract/source is missing or conflicted. Both
  use `recipeRef: null`. UNRESOLVED requires at least one explicit gap. An
  unspecified method may use `bubbles: []`; do not invent a graph to fill a slot.
- `methodId` and `bubbleId` identify proposal records only. They do not create
  canonical Recipe, Theory, Pattern, tag, Service or specialization IDs.
- Theory, Service and known-fact IDs must already exist in the supplied fixtures
  and be cited. Unknown requirements belong in `unresolved` with explanatory
  text, not as plausible invented IDs. An empty subject-Theory list means the
  referenced method adds no such requirement; it does not waive missing science.
- `toolServiceId` / `roomServiceId: null` means no required Service is established
  in that slot. If it is unknown rather than unnecessary, add a corresponding
  unresolved entry and do not mark the method REFERENCED.
- `stateRequirementSources` and `outcomeSources` cite the existing condition /
  effects contract. Use proposal notes for unimplemented ideas; do not supply
  free-form executable predicates or effects.
- Use only existing environment-role IDs. Leave the list empty and report an
  ENVIRONMENT_BINDING gap if no authored binding is justified.
- `curriculumTheoryIds` references actual imported curriculum Theories. None are
  present in the current executable fixture: keep these lists empty and retain
  the curriculum gap until genuinely authored definitions exist. Existing
  `fieldGuidance` fields are also empty; do not treat prose as installed guidance.
- If legacy executable data conflicts with the current profession boundaries,
  cite both, mark UNRESOLVED and describe the reconciliation needed. Do not
  silently rewrite an existing Recipe or approve the conflict.
- Cite sources per profession and per method. DOCUMENT_SECTION locators are
  headings; JSON_ID locators identify actual record IDs; JSON_POINTER locators
  use ordinary JSON Pointer syntax. Retain repository relative paths.

Validate JSON shape against the schema. Also check unique method/bubble IDs,
acyclic dependencies, source existence, exact referenced Recipe requirements,
Theory/Service/Knowledge ID existence, profession ownership and unresolved gaps.
JSON Schema alone does not prove these semantic checks. Report what was checked;
do not claim a runtime import or playable verification.

## Current code context

The existing `demos/shared/mission-author/` owns semantic composition and named
RNG/admission. Room Lab's `demos/shared/map/enrichment.mjs` currently derives a
reference registry from existing authored Stage/environment bindings and compiled
mission Recipes. The requested profession registry fills a future authoring/
adapter gap; it is not consumed by that code today. Do not create a separate
Mission Author engine or bypass its source-reference validation.

Current supported field examples include Technician I door hacking with
`TECH_SERVICE_I`, and separate untrained code entry requiring learned codes.
The source-backed example indexes only the Technician method. It does not promote
untrained code entry into a trained Technician capability. Bridges, ropes, lifts
and many proposed field methods currently lack executable authored Recipes.
Document those gaps rather than marking an attractive idea implemented.

## Deliverables and review

Return the proposal JSON and authoring notes. Keep original source fixtures
unchanged. Proposed new curricula/Recipes or missing scientific/service content
must be separately reviewed before canonical integration. Runtime schema/adapters,
mission qualification, persistence and Unity execution are subsequent work.

The supplied schema/example were checked with JSON Schema Draft 2020-12. Eight
invalid cases were rejected (including duplicate/mismatched professions, multiple
actors/Tools/Room Services, missing Recipe reference and executable status).
An unresolved method with no invented bubbles also validated. The example's
Profession, minimum tier and Tool match the compiled source Recipe.
