# Current Task: Unity vertical slice and shared cargo reconciliation

**Status: In Progress.** Reviewed October 30, 2026. The current documentation
cleanup is tracked below; remaining game work is not marked complete.

This is the existing task, condensed to current acceptance criteria and gaps.
Completed milestones, test evidence and old session checkpoints are in the
[dated task archive](docs/task-history-2026-10-30.md). Historical “next” entries
and campaign backups do not establish current work order or live Editor state.
Use [REPO_MAP.md](REPO_MAP.md) for navigation and test commands.

## Current implementation scope

- [ ] Communications and Haven opportunities (Deferred, November 27). Recorded
  the [design](docs/communications-design.md) and linked the simulator, world map,
  and Ready Room docs. The proposed starting milestone is five persistent Haven
  fixtures with named NPCs, followed by one opportunity-selection sweep. Wait
  for user authorization before starting authoring or implementation.

- [x] Act 2 Haven simulator handoff (November 30, documentation only). Added the
  [supplied design](docs/world-map/act2-haven-simulator-slice-handoff.md) and linked
  it from the World Map, Communications and repository navigation. The first
  proposed step is reconciling the five-Haven schema with existing catalogs.
  Simulator implementation remains deferred.

- [x] Standalone prop checkpoint. A focused checkpoint captures the 65 standalone HeroSaver props and their
  Recoloring and Room Lab support. Two-channel masks are available for eight
  props. Next checkpoint the remaining character work after Base Review.

- [x] Character Art Lab checkpoint commit (Complete, November19). Captured
  HeroSaver imports/fitting, completed lab ownership and required scale/appearance
  dependencies with curated review evidence. Scoped checks passed and unrelated
  active mission implementation remains outside this checkpoint.


- [x] Recolor pilot coverage follow-up (Complete). Added shared ear and
  lower-body masks for both ears, legs and the lower-body overlay. Closed
  the exposed base skin at the Arcane Machinist waistband. Unity confirmed
  both ear and both lower meshes were masked and the front waist had no cyan
  in the reported area. Left the sample open with Masks enabled.


- [x] Modular skin and hair recolor pilot (Complete). Added three scripted
  masks and live skin/hair color controls for the male face, exposed upper
  body in the Arcane Machinist outfit, and the half ponytail with trim excluded.
  Mask view shows cyan skin and magenta hair. Unity confirmed three active
  masks, excluded hair pixels and unchanged shirt material. Left the sample
  open in mask view. Reviewed personnel/NPC save flow and kept this pilot
  preview-only. Future handoff needs stable HeroSaver part IDs, per-person
  assignment and the existing portrait/game publishing workflow.


- [x] HeroSaver representative alignment (Complete, November17). Verified
  Sherwani clothing, Short Cut hair, shotgun and toolbox on both fixed bases
  in Rest/Walk/Crouch. Installed missing Unity grip links for all14 new hand
  options, applied/reset wrist poses in Rest and immediately hid deferred source
  copies. Earlier broad clothing/hair offsets were stale rendering while the
  background player loop was suspended. Six pose/base checks passed with zero
  invalid vertices/foreign bones and maximum nearest hand/prop gap1.15mm. Four
  Rest wrists reset; no temporary source props visible. Used isolated copies
  because the recolor pilot was concurrently changing the live male. Removed
  copies/restored background setting and preserved the newer live preview.
  Evidence: artwork/herosaver-imports/alignment/summary.json and review.png.
  Remaining: equipment-specific crouch overlap and review of other designs.


- [x] Modular belt attachments (Complete). Reapplied captured hip transforms
  and helper filtering to the catalog. Runtime forces both belt slots through
  rigid hip attachment and opposite-side reflection. Audited 51 visible parts
  with zero missing hip bindings or wrong-side native placements. Alien
  crossbow passed both sides on both bases and stayed fixed to the hips
  through crouch. Restored prior outfit. Unity bridge reachable, Blender MCP
  add-on unreachable during this check.


- [x] Modular Builder preview size and camera repair (Complete).
  Apply the shared height using the scene's recorded calibration and restore
  original scales on disable. Extend close zoom and use the default renderer
  for the main, backdrop and thumbnail cameras. Live render verified both
  models at maximum zoom and all four camera settings. Restored prior view.


- [x] New HeroSaver capture import (Complete, November17). Seven new captures
  installed in General with37 presets/454 IDs/313 canonical appearances and141
  exact duplicate aliases. All361 previous IDs retained. All21 slots now show
  each style once, with captured variants retained; clothing variant swap works
  on both bases. General compiled; four new assemblies/eight actors passed
  geometry/material/bone checks. Current outfit, pose, camera and paused state
  restored. Checklist and batch README updated. Visual review still shows new
  clothing/hair proportions/alignment and some held-prop placement problems;
  fitting/art approval remains before production character replacement. Evidence
  in artwork/herosaver-imports/completion-validation.json. Prior1172 source-file
  hash checks passed. Next is fitting the representative new assemblies.


- [x] Shared presentation scale (Complete). Authored scale in
  demos/shared/data/game-scale.json and projected it into all three Unity
  projects. Room shells, game/mission actors, Modular Builder reference height
  and default furniture placement use the shared values. Animation and fitting
  close-ups keep their established framing. Interior measurements account for
  the shared furniture scale, and warehouse fitting applies it once. Saved
  layouts, appearance data and authored size overrides remain intact.
  Verified schema/projection freshness, compilation in all three projects,
  and the existing Content Lab actor preview test (1 passed). General Art Lab
  preview was compile-checked only.


- [x] HeroSaver transition coverage checklist (Complete, November15). Audited
  General catalog/scene binding and30 captures,361 option IDs/233 appearances.
  All470 referenced source models exist. Compared all24 requested hair styles,
  outfit candidates and16 priority props, distinguishing exact captures from
  alternatives. Recorded full HeroSaver replacement direction and outstanding
  coloring, saved appearance, portrait, runtime and animation work. See
  docs/herosaver-transition-checklist-2026-11-15.md. Source/link and whitespace
  checks passed. Next is capture prioritization and representative art approval.


- [x] General Art Lab / Game Content Lab split (Complete).
  General owns reusable characters, animations/rigs, accessory fitting, all25
  prepared prop recolors and comparisons; HeroSaver moved out of the game with
  original Unity metadata. Content owns personnel/NPC authoring, rooms/maps,
  generation and mission movement. Added separate named Home screens, Editor
  titles and Bash launchers; current tools, Maintenance and Legacy Experiments
  are separated. Open no longer starts playback; Start Preview is explicit.
  Capture import runs the existing parser and append/grip/alias workflow.
  Existing project folders and authored/saved-data paths remain stable.
  Personnel consumes the prepared General library with built-in shader support;
  Content's room renderer remains unchanged. Publication paths/IDs retained.
  Checks: all3 projects compile; main tools open;75 appearances/58 parts resolve;
  150 animation entries,25 unique props and361 modular IDs/30 captures retained.
  One crouch and modular/furniture/personnel renders pass with0 shader errors
  or pink pixels. Original outfit/view restored. Authored data, saved layouts
  and moved metadata hashes unchanged (only generated dependency report updated).
  No broad suite, Test Runner, mission reset or desktop capture. Both labs open.
  See lab READMEs, REPO_MAP and updated organization guide; compact evidence:
  .testing/lab-split/validation.json. Next: use the two Home screens.


- [x] Art-lab organization proposal (Complete; approved two-lab split implemented above).
  Inventoried menu commands across the game, Character Art Lab and Room Art Lab.
  Found HeroSaver's current modular viewer in the game project, older character
  previews in Art Lab, mixed maintenance/legacy commands and inconsistent Open
  behavior. Proposed shared Labs & Tools hub, task-based destinations, explicit
  Open/Start Preview/Import/Rebuild/Check meanings and separate maintenance/
  legacy access. Menu cleanup comes before any project/asset migration.
  See docs/art-lab-organization-plan-2026-11-15.md. Read-only source inspection;
  no builds/tests, asset moves, menu changes or live Editor operations.


- [x] Character working-file cleanup (Complete).
  Removed7343 redundant working files, freeing2,380,168,561 bytes: extracted
  parser sources/deliveries, loose exports/Blender copies, generated scripts,
  logs, scratch commands/snapshots and Python caches from this character work.
  Retained all21 processed ZIPs after matching recorded hashes, original raw
  Downloads captures, imported models/materials, reusable tools, manifests and
  validation reports. Concurrent scratch files and the active Unity log/review
  were left intact. Neutral-hand staging reuses existing lookup data after
  intermediate cleanup. Archive/model/report existence checks passed; no game
  tests needed. See artwork/herosaver-downloads-2026-11-14/cleanup-report.json.


- [x] Gear/reflected-prop duplicate cleanup (Complete).
  Binding.cs now groups gear by named style across compatible left/right
  sources. ModulePanel.cs uses the existing1/N variant button for captured
  appearance/grip/attachment differences. Main arrows show each style once;
  current variants remain selected and native-side sources are preferred for
  new choices. Source files, catalog IDs and genuine variants are unchanged.
  Necessary checks passed: compilation, unique names in all5 gear lists,
  coverage of all retained variants and one normal/reflected orb variant swap
  on both bases. Hand lists28->19 styles each; belt lists28->18 each;
  Back remains6. Saved outfit/view restored. Evidence: Batch20261114/
  gear-list-validation.json. No asset reimport, broad tests or desktop capture.


- [x] Modular character repair and review UI (Complete; garment edges provisional).
  Added always-visible Head/Body/Gear/Currently equipped groups along the
  bottom, copy/save output and an automatic Library/HeroSaverReview/
  current-equipment.json report with exact source, slot, attachment and pose.
  Matched module thigh/shin weights to the corrected base knees. The sampled
  boot's incorrect average thigh weight0.398 now becomes shin weight0.402,
  with thigh weight0; source geometry and rest placement are preserved.
  Made belt props rigid hip attachments (including source-derived soccerball
  and flashlight placement), and transferred-weight back props rigid at chest.
  Nonvisual connect pegs are omitted. Hand and belt lists allow reflected
  opposite-side choices; geometry, winding, placement, wrist and finger grip
  are reflected together. No new left/right captures are required; asymmetric
  markings mirror, and genuinely different grips still need suitable pose data.
  Lowered review gloss to0.22 with a slider via temporary property blocks.
  Hidden14 confirmed duplicate choices and one duplicate preset, retaining111
  choices and8 presets, original sources and old option-index redirects.
  Captures contain full skin geometry and no separate authored hide mask.
  Garment replacement coverage is therefore inferred by projecting skin onto
  selected garment geometry, preserving uncovered areas. This assumption is
  explicit; unusual garment edges/loose layers may need authored refinement.
  Focused native checks: boots/crouch, covered torso/legs, rigid soccerball and
  flashlight (zero local drift), opposite-hand cane parented to hand.L; zero
  invalid vertices, foreign bones and missing/pink materials. Native UI check
  verified grouped lists/readout and 14 duplicate redirects; no broad suite or
  Test Runner. Stop cleanup restored OneBone and zero temporary hand/body mesh
  references. Whitespace check passed after source line-ending cleanup.
  Restored the user's current outfit, pose and view. Main viewport now centers
  animated head/feet above the bottom controls. Validation is in
  Batch20261114/modular-repair-validation.json; duplicate-review.json records
  aliases. Both computer-use runtimes were reset at user request; remaining
  work used Unity's local API without desktop capture. Automatic approval
  usage-limit failure was resolved on continuation; no blocker remains.
  Next: user reviews the current lab and uses the equipped report to identify
  remaining individual garment/attachment fit issues.


- [x] Map-generator/registry commit and push (Complete). User authorized
  local commits and remote push of this chat's work. Commit ec5a22e contains
  hallway/M1b/M2, the profession schema/example and handoff documentation.
  Pushed codex/verified-checkpoint-2026-11-14 to origin; ls-remote confirmed
  exact local/remote equality. Focused53 Node tests passed; schema/example
  validation passed and8 invalid cases were rejected. Prior native12/12 lab
  checks remain valid; no subsequent native-code change. Scoped20 source/doc
  paths with no deletions. Unrelated concurrent character imports and36
  inaccessible historical sprite paths remain local. Game Editor and mission
  untouched. Next: review/merge the pushed branch when desired.

- [x] Profession method registry authoring handoff (Complete). Added strict
  profession-method-registry.schema.json and a six-profession example under
  shared data; docs/handoffs/profession-method-registry/README.md supplies the
  authoring prompt, source rules and semantic review checklist. Bundle includes
  current profession/specialization authority docs and relevant fixtures.
  Schema is explicitly AUTHORING_PROPOSAL, not a runtime import or new Theory/
  Recipe definition. Exactly six mapped professions, tier summaries, source
  references, referenced/proposed/unresolved methods and single Actor/Tool/
  Room Service bubble slots are enforced. Missing curricula/guidance remain
  explicit gaps; no canonical IDs are invented. Draft2020-12 schema/example
  validation passed;8 negative cases rejected; unresolved empty-graph case
  passed. Source paths and example's compiled Profession/tier/Tool checked.
  ZIP integrity passed. No runtime, Unity or live mission changes.
  Next: other chat authors the proposal JSON and gap notes, then review/adapter
  work resolves source IDs, dependency graphs and runtime qualification.

- [x] Offworld generator M2 supported optional geography/registry (Complete;
  lab-only). Added enrichment.mjs and CLI/lab controls reusing the existing
  Mission Author authority registry, catalog/context eligibility and named RNG;
  its browser UI and semantic engine are not duplicated or ported to Unity.
  Derived registry references admitted source environments and exact compiled
  Recipes. Optional connected recesses extend existing Stages without changing
  nominal cells/IDs/doors/anchors, content rectangles, subjects or hidden paths.
  Two Processing-to-Lab realizations (code entry/hack) preserve all authored
  knowledge, Tool, Profession and effect requirements; selecting is not execution.
  Lab shows green optional cells and method requirements. Authority fingerprints
  join source freshness checks; compatible bindings check optional destinations.
  Missing Last Transmission environment context stays UNRESOLVED and blocks
  enriched export. No missing bridge/rope/lift method or new content is invented.
  Tests34 Node/12 native EditMode passed, including150 enriched seed layouts,
  isolated rendering/clearance for both methods and negative registry/graph
  checks; CLI smoke tests passed. Lab compilation passed and tests cleaned up.
  No game Editor operation, reset, source rewrite, desktop capture or concurrent
  character changes. Next: review supported Missing Operative lab enrichment;
  M3 still needs generated-site persistence and transition-expiry contracts.
  See the lab README and docs/offworld-map-generator-review-2026-11-14.md.

- [x] Offworld generator M1b supported content/clearance handoff (Complete).
  Added content-binding.mjs and lab review/search/export controls. Relocation
  preserves local positions, instance IDs/payloads, keyed furniture/activity
  relations and authored gameplay contracts. Only existing source transitions
  survive; incompatible hallway topology/hidden preview states block handoff.
  Bounded ADJACENT search finds Last Transmission m1b:369 without relaxing
  door dependencies. Existing compiler/marker validator/package projection
  gates the candidate; package projection now preserves explicit door anchors.
  GeneratedContentClearance reuses FurnitureNavigation and ActorAvoidance
  separation for doors, parked NPCs, furniture and keyed routes. Reviewed copy
  export checks fresh source SHA256 and native clearance, validates temporary
  JSON and writes new mission/review files without overwrite or installation.
  Tests:34 focused Node checks and9 native Unity EditMode checks passed;
  compilation passed. Source has no Last Transmission furniture footprints,
  explicitly reported rather than certified. Dynamic party traffic, exact/
  pinned shape constraints and executable new hidden/blocked bindings remain
  unsupported. No game Editor, source mission or concurrent character changes.
  Next: M2 optional geography using actual authored environment/Recipe data;
  retain the later persistence, OPEN-crossing and installation boundaries.
  See docs/offworld-map-generator-review-2026-11-14.md and the lab README.

- [x] Hallway and hidden-passage lab generation (Complete, November14).
  HALLWAY version2 arranges required rooms around a seeded bending main hall,
  branches and junctions. Separate hidden routes provide shortcuts and the
  only access to a room with a blocked ordinary door; small maps omit features
  they cannot support. Validation rejects hall/hidden intersections, broken
  paths/anchors and blocked rooms without reachable hidden-only access.
  Preserved input Stage identities: ordinary corridors extend the entry Stage,
  hidden routes extend their source Stage. Preview states live in trace.hallways,
  outside authored mission schemas; gameplay discovery/locks remain deferred.
  Lab Stage view distinguishes main hall/branches, junctions, hidden routes and
  blocked doors; 3D closes blocked edges with solid walls. Node tests9/9 pass,
  including200 cell-level access walks; CLI batch600/600 across both missions
  and all patterns; native lab EditMode6/6, including blocked-wall geometry and
  isolated preview restoration. Lab compilation passed. No desktop screenshots,
  game Editor operations, mission resets or runtime integration. Next: review
  a newly generated HALLWAY layout in the lab, then continue M1b content binding.
  Older accepted previews require Generate to adopt version2 route metadata.


- [x] Verified local checkpoint commits (Complete, November14). User
  authorized verification and local commits and will handle the push. Created
  codex/verified-checkpoint-2026-11-14 and grouped exclusions/LFS, gameplay/art,
  furnished movement labs, and generator M1 with review/task documentation.
  Node verification passed421/421; offline C# build passed with zero errors
  and two existing warnings; regenerated26 flow PNGs. Git connectivity and
  Git LFS object/pointer checks passed. Large authored assets use522 explicit
  LFS rules (approximately2.55 GiB); caches and temporary outputs stay local.
  Preserved committed versions of36 inaccessible historical sprite paths;
  their apparent working-tree deletions are deliberately excluded. No live
  Editor or mission changes. See docs/local-checkpoint-2026-11-14.md.
  Next: user pushes this checkpoint branch; repair local sprite access later.

- [x] Commit preparation review (Complete, November14). Inspected the current
  branch and dirty tree before recommending commit boundaries. Status reports
  631 entries, including172 modified tracked files,415 untracked entries and44
  apparent deletions in inaccessible historical sprite-rig directories. Those
  deletions need verification before staging. Index is empty. Recommended a
  safety branch and grouped local commits for gameplay/shared data, art tooling,
  Room Art Lab, and generator M1, followed by a restore/dependency check.

- [x] Offworld generator handoff review (Complete, November14). Audit the
  supplied handoff against shared/browser/Unity code and older simulators.
  Record reusable parts, missing contracts and a compatible milestone plan.
  Review only, with no generator implementation or live mission changes.
  Review recorded in docs/offworld-map-generator-review-2026-11-14.md.
  Existing review suites passed101/101 and runtime/projection checks37/37.
  Found reusable Mission Author graph/RNG/trace and strategic World Map
  BFS/batch patterns. Geometry generation, open crossings and persistent site
  storage remain separate gaps. User subsequently authorized lab-only M1.

- [x] Offworld generator M1a in Room Art Lab (Complete, November14).
  Reuse shared seed conventions and Stage/cardinal geometry representations.
  Build three layout patterns, a visual seed/debug viewer and multi-seed
  topology validation. Preserve playable mission and runtime authority gates.
  Added demos/shared/map/generator.mjs, the Node CLI and lab debug/3D viewer.
  Reused Mission Author's RNG directly and cardinal Stage/anchor representations.
  Both existing source sets passed100 seeds per pattern,600 total layouts.
  Six Node regressions and six native Unity EditMode integrations passed.
  The viewer preserves accepted output over reload and displays source hashes,
  actual seed/pattern, coordinates, Stage IDs and explicit nominal connections.
  M1 uses minimum content rectangles; arbitrary fixed geometry and exact shape
  constraints remain unsupported and are rejected. Output is explicitly a
  nonplayable geometry preview, with no mission subjects or gameplay methods.
  Next is M1b clearance/content binding and supported mission handoff as recorded
  in docs/offworld-map-generator-review-2026-11-14.md. Game Editor and live
  mission were not operated.

- [x] Original captured hands and prop grips (Complete; art fit provisional).
  Recovered18 original grip profiles from the full2250-bone source captures:
  wrist rotation relative to forearm, static finger/palm shape and actual
  wrist-relative prop placement. Compact export had collapsed finger weights
  into22 bones and unposed props with a local body-fit estimate. The new
  herosaver-grips.py reconstructs/removes that estimate; source archives,
  FBXs, arm clips and animation timing are unchanged. Captured grips overlay
  animated wrists and temporary body/glove meshes; empty slots restore base
  hand shape and clip wrist motion. No animated finger rig is claimed.
  Necessary checks: pistol, cane/scanner and long props with gloves; empty
  right hand restores mesh exactly, and clip wrist rotation returns (about
  74.9-degree difference from captured grip). Captured wrist-relative rotation
  stays constant between crouch phases while the forearm moves. Props retain
  correct hand parents and zero local-transform drift; no nonfinite vertices
  or foreign bones. Bounds check after rendering: zero outside vertices.
  An immediate post-sample check read prior-frame bounds; documented this
  distinction rather than adding an unnecessary bounds workaround.
  Stop cleanup restored OneBone and left zero captured-grip mesh references
  in Edit mode. Restored the user's selected parts, phase and camera. No broad
  suite/Test Runner. Evidence: Batch20261114/Grips/focused-validation.json and
  captured-wrist-comparison.png. Nearest-surface transfer still requires art
  review for unusually bulky/differently proportioned gloves. Re-run the grip
  installer after rebuilding ModuleCatalog.asset. Earlier approval-review
  usage failure was resolved on retry; no blocker remains. Next: user visual
  comparison in the live lab; garment/body fitting remains separate work.

- [x] November14 equipment batch integration (Complete; fitting provisional).
  Inspect the nine supplied captures, preserve each package's namespaced
  textures/sources, import Generic assembled references, and add modular
  equipment, hair and face details to the existing fixed male/female review.
  Preserve approved-base sources and repair candidates. Reuse URP packing,
  provide per-slot swaps and capture outfit presets, account for repaired
  head alignment, and run only focused import/remap/crouch checks. Colors
  are imported appearance only; editable recoloring stays deferred. Shared
  bone names do not certify clothing fit; report source deformation flags.
  Staged259 parts across nine timestamp namespaces, retained source provenance
  and packed URP maps. Verified all nine embedded capture hashes against the
  batch index; source color data is populated. Added catalog, runtime swaps
  and assembled-reference importer. Installed nine Generic references and125
  grouped choices; representative outfits2/5/7 load with populated colors.
  Focused crouch check: no invalid vertices, missing materials, foreign bones
  or vertices outside renderer bounds. Slot removal and checker/weight/paint
  switching work. Garment/body clipping remains a fitting concern. User says
  this looks good so far, and has steered the task to captured hand grips.
  Corrected main-view male/female placement to match labels in the saved
  scene. User selections and view restored after captured-grip integration.

- [x] Fixed-base neck and shoulder/hip repair (Complete; art review pending).
  Preserved captured originals and separate repair assets. User rejected the
  initial face-edge stretch; replaced it with a rigid fit of all seven head
  parts to the matching body opening (male11.14/female11.59 degrees). Head
  shape and weights remain intact; only the body-side neck band absorbs the
  residual fit and blends to the head influence. Kept the scoped FourBones
  preview override and continuous shoulder/hip normals. Discarded temporary
  avatar-mapping experiments; saved avatars and source motion are unchanged.
  Necessary checks only: rest/crouch/half-walk on both bases, six checks with
  zero measured seam gap and invalid vertices; rigid-transform check passed
  for all seven head parts per base. Visually reviewed all three poses. No
  broad suite or Test Runner. Current evidence: Repairs/rigid-head-*.png and
  focused-validation.json. The HeroForge reference is not the exact game
  animation frame, so no exact pose-match claim. Left the lab paused in gray
  candidate crouch. Next: user review of the revised silhouette before these
  are approved as modular fitting masters. Future head modules must receive
  the same recorded rigid alignment. Task-created comparison clone removed;
  the broad cleanup approach rejected by auto-review was safely narrowed to
  that exact verified temporary object; nothing remains blocked.

- [x] Base review inspection controls and deformation diagnosis (Complete).
  Add linked drag orbit/tilt, fixed left/right/front/back/top/three-quarter
  controls beside each model, retain zoom bar, and add checker/selected-bone
  weight views. Compare the aggressive knee with source motion and inspect
  neck, rear-shoulder and hip creases. Preserve original assets and report
  source animation versus rig/weight defects with focused visual checks.
  Implemented linked body-centered drag yaw/tilt, zoom bar, six live fixed
  thumbnails per model with jump navigation, gray/checker/selected-bone
  weight modes and actual knee-flexion readouts. Native UI checks verified
  drag, fixed-view clicks, checker, weight palette and bone selection.
  Runtime copies preserve mesh/material/layer assets; thumbnail cameras
  refresh10Hz. Added cleanup null guards for scene unload. Compared original
  Toon crouch at two phases: right-knee flexion about126 degrees versus141
  on source bases and117 on the candidate (foot IK enabled). Neck join is
  already open; delivered face is fully head-weighted while upper body uses
  blended neck/torso influences. Rear shoulder/hip creases persist without
  paint and remain repair work, not claimed fixed by the viewer. Reports:
  knee-animation-comparison.json and crease-weight-observations.json.
  Completed stop/restart cleanup verification: twelve live render targets
  created; zero temporary cameras or diagnostic mesh references remained
  in Edit mode; main camera rect restored. Final compile/log and whitespace
  checks passed. No broad suite or Test Runner run. Left the gray candidate
  crouch paused in three-quarter view. Next: repair neck join/blending and
  shoulder/hip deformation using the diagnostic views; those defects remain
  unresolved and no source geometry/weight repair is claimed in this task.

- [x] Fixed male/female base Unity review (Complete; masters not approved).
  Import both approved base handoffs into an isolated comparison, preserve
  earlier candidates, inspect complete body surfaces and compare Idle,
  Walk and Crouch using the existing animation assets. Report body holes,
  rig/weight defects and the retargeting assumptions before equipment work.
  Use only focused import and visual checks; recoloring remains deferred.
  Added BaseReview scene, synchronized male-left/female-right controls,
  rest/Idle/Walk/Crouch, source/candidate toggle, view rotation and neutral
  geometry inspection. Saved three reusable prefabs per base and retained
  earlier scenes. All20 parts/materials import; all four Humanoid avatars
  are valid. One common preview scale preserves relative body proportions.
  Candidate rest error is2.09e-6 units;113 staged source hashes verified.
  Twelve paired pose checks had zero nonfinite vertices/bad materials; no
  broad suite or Test Runner used. Visually inspected rest front/back/side,
  source/candidate motions and rear-neck close-ups. Fixed motion preview
  facing. Both bases show a rear-neck opening even without textures; source
  crouch collapses lower legs below the floor. Optional knee/weight candidate
  improves crouch but remains provisional. Patchy texture/material appearance
  is separate from body completeness and remains unresolved. No large
  clothing-shaped missing panels seen in the selected views; not a watertight
  topology certification. Next: repair neck joins and approve leg deformation
  before fitting equipment. Old failed-color captures remain references,
  not blockers for this two-base workflow; recoloring is deferred by request.

- [x] Male-base handoff archive review (Complete; archive checks only).
  Supplied original HeroSaver-male-base.zip and processed character-male-base
  delivery have ten parts, usable color data with no atlas failures, all
  listed FBXs, fifty PNGs, Character.blend and validation reports. Both base
  deliveries match the same canonical22 bind frame exactly. Checked male
  and female capture identities/geometry separately rather than assuming
  matching part counts establish distinct body shapes. No Unity import or
  deformation checks performed in this handoff review.

- [x] Female-base handoff archive review (Complete; archive checks only).
  User supplied original Downloads/HeroSaver-female-base.zip plus processed
  exports/character-female-base/HeroSaver-Modular.zip. Confirmed raw capture
  v1.1.5 includes ten meshes, embedded materials, parts/rig metadata and no
  reported texture failures; color atlas contains substantial nonblack data.
  Delivery includes Character.fbx, Character.blend, all ten listed modular
  FBXs, fifty PNG maps, manifests and Blender validation reports. Canonical
  inverse-bind difference is zero. No chest or hand equipment was required.
  This confirms the handoff format, not anatomical completeness or Unity
  deformation. Next: corresponding male base, then validate both complete
  body surfaces and rig behavior before adding fitted modular equipment.

- [x] HeroSaver modular capture contract review (Complete; code review only).
  Reframe around one fixed male and female base, interchangeable parts,
  skin/hair tint and primary/secondary/accent material channels. Inspect the
  current external HeroSaver.user.js and package.py plus delegated stages;
  identify required changes before another capture. This is a read-only
  assessment of the exporter/parser, not authorization to edit that repo.
  Reviewed current userscript1.1.5, package.py and delegated prepare.py /
  validate_blender.py. Current exporter rejects nearly empty color atlases,
  embeds materials and captures part names/keys. Current prepare stage now
  iterates all meshes and produces an assembled character plus modular FBXs.
  Remaining contract gaps: no semantic recolor masks/channels, no explicit
  male/female base identity or part/body-fit/body-hide declarations, fixed
  legacy22-bone inverse-bind acceptance, and no parser-side pixel validation
  for older bundles. No exporter/parser files modified or capture tests run.
  Next: add a versioned modular/recolor output contract before collecting
  the two fixed bases; freshly validate one small capture end to end first.

- [ ] HeroSaver exports modular library (In Progress; appearance coverage reopened).
  User review found missing hair/face accessories and skin colors. Inspect
  complete capture/archive contents beyond the five generated FBX parts;
  add available appearance modules and preserve their authored colors.
  Confirmed the prior import read only five generated FBX modules and kept
  the old head. Full captures contain 50 additional head/ear/eye/teeth/hair/
  eyebrow/beard pieces. Also found invalid bundle color data: my-character2,
  3 and4 color atlases each have only one nonblack pixel and record readPixels
  error1282. my-character has a second usable color atlas; female/combined
  also has usable color. Stage recovered colors for those two only; mark
  the other sets as neutral previews until refreshed captures are supplied.
  Added 50 head-bound modules to both rigs, three independent appearance
  slots, set-linked appearance selection, and reusable head/hair/facial-
  accessory prefabs. Helmets hide when selecting an export set so hair is
  visible. Recovered my-character's second valid atlas for its face/body/
  equipment and retained female capture colors. Neutral previews explicitly
  identify absent source color rather than inventing skin tones. Compiled,
  inspected five close-up renders, verified 135 preserved source hashes,
  saved/reloaded library prefabs and selected the colored my-character set.
  No broad suite run. Remaining blocker: intended colors for sets2/3/4 are
  absent in the supplied bundles; fix the source atlas readback and recapture
  before importing their colors. Source userscript/bundles were not modified.
  Stage the supplied exports packages into the isolated HeroSaver preview,
  remap materials and compatible skins to both review rigs, expose modular
  choices while preserving existing parts and the knee-aligned candidate.
  Check source package differences before importing duplicates; perform only
  focused import, attachment and visual checks.
  Added five FBX sets (female-modular, my-character through my-character4),
  each with chest, partial upper/lower references and two hand items.
  Combined-smoke geometry/textures match female-modular and are not duplicated.
  Installed URP materials, linear packed metallic/smoothness, both rig bone
  mappings, per-item grips and set/individual selection controls. Retained
  the knee-aligned avatar and extended leg correction to the new lower bodies.
  Saved two library rig prefabs plus ten hand attachment prefabs. Reopened
  the saved diagnostic with my-character2 selected and crouch paused.
  Checks: 135 source/staged hashes match; all 25 parts on both rigs retain
  rest geometry within 1.1e-6 units; zero missing/non-URP export materials;
  inspected five crouch renders and both animation rig switches. Unity
  compilation and diff whitespace check passed. No broad test suite run.
  Partial body gaps, mixed clothing fit and provisional long-axis grip
  alignment remain review limits; game equipment and saved appearances
  are unchanged. Next: review the export-set buttons and individual slots.

- [x] HeroSaver crouch leg and grip correction (Revised isolated candidate).
  User review exposed a remaining collapsed right boot/knee in crouch.
  Isolate that side's skin influences and pivot alignment; the prior
  finite-vertex checks did not establish acceptable deformation.
  Follow-up: a bounded boot blend alone did not solve the collapse. Source
  thigh/shin length ratio is about 2.4:1; the retargeted right knee was
  below its ankle. Added a separate knee-aligned Humanoid reference with
  knees halfway between hip and ankle (provisional art assumption), ankles
  preserved and all skin bindposes adjusted. Previous-Humanoid.prefab and
  the Generic source remain available. The new crouch puts right knee at
  y0.263 versus ankle y0.140, rather than knee y0.009 below ankle y0.140.
  Original standing geometry comparison: 54,237 vertices, maximum world
  error 9.93e-7. Inspected crouch from right/front/rear and a walk phase;
  four focused motion samples had zero invalid vertices. Removed temporary
  source references before saving; corrected meshes are separate per rig.
  Next: user review of the paused right-side crouch; precise armor clearance
  and authored knee placement remain art fitting decisions, not game rules.
  Diagnose the reported upper-leg/shin separation in the exact crouch pose,
  check joint pivots against the armor geometry, and correct the preview's
  leg deformation and weapon grip transforms. Preserve original candidates
  and verify the crouch visually before completing this follow-up.
  Confirmed that the lower trousers and body below the knee also carry
  mostly thigh influence. The earlier boot-only transfer left adjacent
  layers on different joints. Added whole-leg comparison meshes and
  per-item palm pivots with captured/forward grip calibration. Saved both
  modular rig prefabs and four per-item default rotations. Original meshes
  and captured grip placement remain selectable. Enabled optional Humanoid
  foot IK. Inspected closer front/side crouch renders after reopening the
  saved scene; six leg surfaces use the correction and four grip pivots
  persist. Four focused Walk/Crouch samples had zero invalid vertices;
  Unity compiled successfully. No broad test suite or Test Runner used.
  Boot-top clearance and extreme-pose seam fitting remain art limitations;
  long-axis weapon alignment is provisional, without two-hand/finger IK.
  Next: user review of the paused crouch and per-hand calibration controls
  before promoting any candidate to gameplay. External sources unchanged.

- [x] HeroSaver game animation and modular preview (Complete).
  Add representative existing game motion to the isolated HeroSaver preview,
  inspect shin/ankle behavior, and stage the supplied modular chest/body
  references and hand attachments with controls for comparison. Preserve
  earlier import assets and keep body-shape fit limits explicit.
  Added Idle, Walk, Crouch and LowReach to a separate Humanoid preview,
  retaining the Generic joint diagnostic. The initial captured reference
  pose retargeted badly despite a valid avatar. Applied Unity's Enforce
  T-Pose correction, reducing reference alignment error from 218.39 to 0,
  and aligned the motion preview with the original front camera.
  Checked two phases of each motion for finite geometry and inspected
  renders. Installed nine modular controls, remapped the female chest/body
  references by bone name with rest error below 0.001 units, and saved
  captured-offset hand attachment prefabs. Partial female body gaps and
  original-body clothing fit limits are explicit in the UI and README.
  Diagnosed upper boot vertices averaging 90% thigh influence. Added an
  optional calf candidate that transfers this channel to shin while
  retaining the foot/ankle blend. Original weights remain selectable.
  Deep-bend ankle seam artifacts remain for art fitting. Verified 29
  modular source/staged hashes, five packed maps and the preserved
  Humanoid FBX copy. Left Walk playing with calf candidate and empty
  hands selected. Next: review ankle fit and modular outfit clearances
  in the motion selector before any gameplay promotion.

- [x] HeroSaver colored character Unity handoff (Complete).
  Import the supplied 22-bone, 24-part FBX into an isolated test folder in
  StargateOrionis. Preserve source files, remap URP materials with correct
  texture color spaces and packed smoothness, save a reusable Generic
  prefab and diagnostic preview. Inspect all parts and joint-test motion,
  bounds, attachments, scale/orientation and game lighting. Record any
  material or deformation limitations and the retargeting decision.
  Imported into `Assets/ImportTests/HeroSaver/` in StargateOrionis.
  Saved the Generic prefab, controller, diagnostic scene, 24 URP materials
  and per-part/joint renders. All 24 parts retain UVs and triangle counts.
  All 221 source frames produced finite skin geometry with all 21 non-root
  joints moving. Corrected FBX scale handling in the bounds measurements,
  forced four influences, and removed competing diagnostic controllers.
  Live elbow pose measured 45 degrees with zero vertices outside renderer
  bounds. Rigid attachment sample drift stayed below 2e-8 bone-local units.
  Verified 100 original/staged file hashes and 24 metallic/smoothness packs.
  Used cutout at 0.5 for the eyes and alpha-bearing body overlay. The
  isolated preview normalizes body height to 1.8m and reproduces Bootstrap
  ambient plus map directional lighting. The reusable prefab retains source
  units. Humanoid is deferred because this preview uses its own Generic clip.
  Lower-leg armor seams open under bending and face/eyes render darker than
  the Blender studio image. Custom HeroForge shading remains approximate.
  Left Unity's diagnostic scene paused on the right-elbow test. Next art
  review: clothing seam fit and shading before retargeting or gameplay use.

- [x] Room Art Lab work reach and base room population (Complete, November14).
  Shorten Receiving work approaches while preserving six-worker clearance.
  Furnish the remaining base room types in the lab with distinct equipment
  and reachable activity positions, leaving saved layouts and the game alone.
  Shared measured furniture geometry now places actors 0.125 cells from the
  prop front edge (0.5 world units), reducing Receiving's previous 0.21-cell
  gap. Added furnished previews for all23 base room types. Every standard 1×1
  preset has eight stations and six rotating preview workers; larger canonical
  Gate/Cultural footprints retain central features, and Hallway keeps an open
  circulation layout with a wall light. Added a furnished-room selector and
  preserved existing manual placements. Adjusted Cultural station spacing after
  the route check found interference. Unity EditMode suites passed50/50, including
  routes from both entrances, separated work positions and six-worker rotations
  in all22 workstation rooms. Next: review prop choices and hand reach in the lab.
  Prop choices are provisional presentation and grant no room capabilities.

- [x] Receiving fractional layout, six-worker rotation, and posture (Complete).
  Trial a 2.5×2.5 interior with eight workstations on one base tile, verify
  six workers can rotate among them, and check rendered idle and walk poses.
  Projected a 10×10-world-unit interior with matching fractional navigation
  bounds and retained eight usable perimeter positions. Six workers reserve
  stations, pause and work, and use two vacant positions to rotate. All six
  reached three distinct work positions in 33.5 simulated seconds. The focused
  render exposed stale skinned meshes despite moving bones and a deep crouch in
  the original Gathering work clip. Forced skinning refresh per render and
  layered the work gestures over standing Idle. Follow-up offscreen pixel
  sampling showed changing leg silhouettes and the work hips stayed at idle
  height. Unity EditMode suites passed 27/27. Next: review the updated visual
  motion and proportions in the Room Art Lab before any game integration.

- [x] Room Art Lab Receiving perimeter and gait (Complete). Add at least
  six usable perimeter furniture stations to the 3×3 preview and diagnose
  sliding using the game's actual clips and visual rig.
  Added six furnishings and linked eight work positions. Confirmed paths from
  both doors to each station and kept the center lane clear for opposing actors.
  Sampled the game Walk state and foot trajectory on the preview rig. Matched
  cadence to actual travel speed and separated the walking heading from the
  saved arrival heading to avoid sideways or backward walking near a station.
  Focused EditMode checks passed 26/26. Next: review the gait visually in the
  lab before adopting this layout or gait handling in the game.

- [x] Room Art Lab Receiving scale and animation parity (Complete).
  Expand the lab preset to 3×3 while preserving its 1×1 base footprint.
  Use the game actor scale and animation controller in the lab and rerun
  the receiving traffic check.
  Staged the soldier's game controller and clips and read the 0.6× character
  scale from the game presentation constant. Applied that scale to animated
  actors and static references. The occupied inspection bench plays Work.
  Kept the furniture by the south wall and aligned opposing doors across the
  middle row. Room Art Lab EditMode checks passed 26/26, including bone motion,
  prefab scale, and the furnished Receiving passing route. Next: review room
  proportions in the lab before promoting the layout to the game.

- [x] Room Art Lab Receiving interior (Complete). Keep the canonical 1×1
  footprint and preview a 2×2 walkable interior with wall storage, an
  inspection workbench, and a two-actor passing check in the isolated lab.
  Added the Receiving preset to the existing Destination Movement Test.
  It uses model bounds for both furniture obstacles, two opposing doorway
  destinations, and an occupied workbench. Unity EditMode checks passed 11/11
  in the Room Art Lab. The Node lab suite passed 6/7. Its freshness check
  flagged existing generated source metadata and asset-browser drift.
  Receiving's canonical row matches the generated source. Next: review the
  preset in the Room Art Lab before deciding whether to adopt it in the game.

- [x] Manual accessory fitting lab (Complete, November9). Add a dedicated
  character-lab editor with head/accessory selection, position/rotation/scale
  controls, native gizmos, orthographic view presets, orbit/zoom and persistent
  per-accessory/shared-head overrides. Reuse the normal attachment path so saved
  fits appear in Personnel and GameActions. Preserve unsaved personnel edits,
  support reset/undo/reload and stale-write checks, and retain manual work when
  automatic fit data is regenerated. Verify a small representative set.
  Opened Accessory Fit Lab with gizmos, numeric transforms, head/accessory and
  save-scope selectors, raw/automatic baseline, view presets, wireframe and undo.
  Added direct Personnel entry. Manual records are separate from generated fits,
  with atomic saves and per-record stale checks. Four representative designs pass
  persistence, scope precedence, preview transform and raw-mode checks. User
  confirmed the controls work. Active manual draft survived script reload and
  remains in the open fitting window. Personnel draft restored separately.
  See artwork/head-accessory-art-lab/manual-lab/ and README.md.

- [x] Primary/secondary clothing channels and general skin bleed (Complete,
  November9). Added independent saved primary/secondary clothing colors across
  all18 bodies and27 owned material slots. Primary covers main uniform/panels,
  secondary contrasting armor/trim. Restricted native skin masks to authored skin
  atlas regions, excluding the general's gold trim. Exposed skin and black gloves
  remain separate from both clothing channels. Optional color fields preserve
  legacy bodyTint behavior. Four representative render checks passed channel,
  skin/glove isolation and palette consistency. C# save roundtrip and focused
  Node validation passed. Restored the open personnel draft and refreshed source
  dependency hashes. Review artwork/personnel-configuration/clothing-channels/.

- [x] Offworld equipment anchors and Overseer doorway follow-through (Complete).
  Clear the Processing doorway footprint, align field markers and furnishings,
  send grouped lab searchers to their authored stations and check Holding props.
  Verify the physical route and activity binding without resetting the mission.
  Moved the isolation panel away from the doorway and bound visible furniture
  and reference hexes to the same mission anchors. Added the Holding bedside,
  nursing table, revealed crate and transmitter positions. Group search now uses
  the closest available approach at each assigned bench and waits for the party
  to finish approaching on confirmation. Isolated Unity walkthrough passed the
  four continuous walks, Processing cache, Lab station 3 and all four search
  positions. Map and art checks passed 13/13. Managed movement checks passed
  25/25. The existing lab save/load and party-control regressions also passed
  in the separate project. Updated their confirmation checks to wait for actor
  movement and set manual cargo routing explicitly in the lab reload fixture.
  Next: review Holding prop placement during ordinary play.


- [x] Personnel accessory fit and Toon Soldiers glove separation (Complete,
  November9). Calibrate Female Head01 hair and eyewear, sensor-helmet alignment
  and medical/science headbands in the Personnel viewer. Propagate shared fits
  after a limited representative review. Separate native glove regions from skin
  and uniform tint across Toon Soldiers bodies. Preserve pending personnel edits
  while refreshing lab assets. Verify source-compatible defaults and focused
  fit/color samples through the personnel preview.
  Added six shared slot transforms after the head adapter and before individual
  accessory fits. Sensor helmet calibrates the18-degree yaw correction for
  helmets and headbands. Hair group pitch/depth and eyewear centering were revised
  on Female Head01. Reviewed the four reported hairstyles, rectangular glasses,
  sensor helmet and two headbands in front/side/opposite/top views. Other pieces
  inherit group corrections without individual rendering. All nine native body
  meshes have a hand-region vertex gate. Tightened the shared hand-atlas skin mask
  to exclude warm-lit black glove fabric. Tan finger/knuckle patches remain skin.
  Shader protects black glove fabric from uniform tint. Four native-body render
  checks pass with maximum protected glove difference1/255. Three existing
  appearance/save/helmet checks pass. Source manifest hashes472/472 agree.
  Unsaved personnel draft restored after reload. A newer draft was detected and
  retained during the refresh. Fixed the screenshot's false color-picker error by
  allowing Unity ExitGUIException to propagate. Final assembly inspection confirms
  that handler and draft restoration. The endpoint briefly disconnected during
  domain reload. An attempted duplicate lab launch exited and the original process
  was reconnected. Lab compile/render checks pass. Evidence is in
  artwork/head-accessory-art-lab/personnel-fit-2026-11-09/. Next: review the limited
  comparison sheets and the updated Personnel preview. Meshy hair asymmetry and
  undercut/cap silhouette still vary by design.

- [x] Character Art Lab Toon Soldiers weight matching (Complete review, November9).
  Compare fitted Meshy skins with native Toon Soldiers weights in Blender.
  Produce a reviewable reweighted revision, preserving fitted geometry, UVs,
  materials and the original rig. Check representative bent poses and document
  the result and next art review step.
  Ran Blender 5.2 in background after the live add-on failed to connect.
  Reweighted all nine fitted bodies from outfit-matched native surfaces,
  with plain-body hands/boots, side constraints and reduced transfer on
  sensitive garment layers. Mean sampled weight difference fell from
  0.278 to 0.168. All nine retain normalized weights with at most four
  influences and identical fitted vertex positions. Worst bent-arm edge
  stretch improved on all nine. Some crouch edges still stretch more.
  Saved `rigged-modular/toon-weight-review/Toon-Meshy-Weight-Review.blend`,
  its two-pose comparison PNG and metrics, plus the Blender script
  `scripts/match_toon_weights.py`. Heads retain their fitted neck weights.
  November 9 import follow-up (Complete). Exported all nine revised bodies
  from Blender into the Character Art Lab's `RiggedModular/Reweighted/` folder
  and installed them immediately below their original Meshy choices in
  the Body tab. They reuse the native skeleton, original outfit materials
  and existing animation player. Original meshes and saved appearances are
  preserved. Unity's import checks passed for all nine. In the live lab,
  the Toon Engineer and both Meshy Engineer versions skinned successfully
  on the same frame of `Crouch · ready` at 45%. Left the revised Engineer
  paused there with the Body picker open. Next art review: switch bodies
  in that pose and inspect the crouch deformation.

  Animation Lab view follow-up (Complete). The user flagged arm deformation.
  Maximized the Game tab at 1× display scale and used camera zoom to frame
  the reweighted Engineer's arms in the paused `Crouch · ready` pose.
  Verified the live view visually. Next art review: compare the elbow and
  wrist bends with the original Meshy and Toon Engineer bodies.

  Light Field Technician arm follow-up (Comparison complete). Sampled the
  original and reweighted Technician against Toon Infantry on the same
  `Crouch · ready` frame. Mean arm-to-reference surface distance fell about
  2% after reweighting. Sampling the Infantry's own weights on the fitted
  Meshy geometry only brought it about 2% closer again. Rest arm surfaces
  already differ by about as much as the posed surfaces. Opened and visually
  verified `toon-weight-review/Toon-Meshy-Forearm-Weights.blend` with the
  two bodies and their forearm influences on one color scale. Next art
  review: inspect the longer Meshy forearm transition and the fitted elbow
  and glove shapes together before choosing a revision.

  Technician forearm revision (Complete). Matched the rigid forearm bands
  and elbow/wrist transitions to the Toon Infantry's vertex rings. The
  Technician's average core forearm influence rose from 0.87 to 1.00 on
  each side. Preserved the fitted geometry and older versions. Opened
  `toon-weight-review/Toon-Meshy-Forearm-Revision.blend` and verified both
  heatmaps visually. Replaying the recorded `Crouch · ready` bone transforms
  gave nearly the same arm surface gap, with lower peak edge stretch on
  both arms and a higher 99th percentile on the left. The revision is a
  Blender review copy. Next art review: compare the elbow fold and glove
  contact in motion before promoting the weights to Unity.

  Technician joint-band correction (Blender review complete). Centered
  narrower falloffs on the rig's elbow and wrist planes at 75% forearm
  influence. Verified the rigid forearm core, the rigid hand beyond the
  wrist band, and zero upper-arm influence past the elbow band. Opened and
  visually checked `toon-weight-review/Toon-Meshy-Tight-Joint-Bands.blend`
  alongside the Infantry reference. On the recorded crouch frame the tighter
  bands increased peak edge stretch on both arms. The earlier files are
  preserved. Next art review: inspect the bend at both elbows before any
  Unity import.

- [x] Follow-up doorway stalls, work approaches and actor facing (Source and
  offline checks complete). F0DCB98A.0071, .0113 and .0158 identify mining readings,
  Main Hall Holding-door code and medical sample work. All three advance from the
  recorded state in memory. OffworldCharacterPool now plans around stationary
  companions, derives door work positions from authored anchors, and replans inside
  the destination room when a conservative blocker path fails. ActorRoomLayout
  finds clear floor for a bounded recovery after sustained no-progress or excess
  travel time. The fallback can visibly snap the model within the committed room.
  Soldier, Guard and Worker prefab bind poses align with Unity +Z (dot .998).
  DestinationActorMotion limits early turns and finishes wider turns at arrival.
  The 3D rig parent owns heading outside Animator evaluation and settled party
  members face their conversation partner. The portrait camera stays fixed.
  Compilation, scoped diff and25 C# movement checks pass, including occupied-goal
  recovery and a 180-degree arrival. Latest read-only live probe found Play active
  in Gate Yard at tick20542 with the new recovery method not loaded. Live visual
  validation awaits normal Unity script loading. No Editor restore, mission reset,
  Play transition, campaign write or screen capture. Next action is a normal live
  doorway and work-approach check on the updated assembly.

- [x] Character Art Lab accessory alignment and viewer controls (Complete,
  November7). Correct reported hair, eyewear and headwear centering across native
  and generated heads. Add drag rotation/tilt and wheel zoom restricted to the
  viewer. Expose selective prop recoloring in the existing Colors tab. Reuse
  shared fit data and color materials. Review four representative accessories,
  compile and verify viewer input/panel separation in the independent lab.
  Reviewed five designs on native plain head and Generated_Head_19_Variant
  (sunglasses, bob, bun, single-ear headset and combat helmet), then propagated
  calibrated slot offsets to related items through fit-head-accessories.mjs.
  Both lab catalogs contain the same32 item and175 head/slot records. The rest
  of the accessory library received these group corrections without individual
  visual review, per user direction. Viewer supports drag orbit/tilt, wheel zoom,
  Focus head and Reset view. Existing Colors tab exposes active masked equipment/
  headwear with presets, editable hex channels, original colors and the saved
  color window. Session paint overrides survive animation and profession restore
  clears them. Lab compile and four focused runtime checks pass. Native UI
  confirmed color presets, focus, wheel zoom and panel scrolling separation.
  Drag automation timed out after changing both orbit axes, so the final gesture
  path has partial native verification. Source fit limits remain in asymmetrical
  Meshy fringe/temple geometry. Evidence is in
  artwork/head-accessory-art-lab/viewer-pass/after.png and checks.json. Character
  lab remains in Play with a representative head/hair/glasses combination.

- [x] Door movement and Play runtime recovery (Source implementation and offline
  regression complete). Replayed the four visible positions from22B407D9.0060
  through Outer Yard, Main Hall and Security Hall. OffworldCharacterPool keeps
  unfinished door legs and drops obsolete parking legs when retargeting. Corridor
  followers yield on swept steps, room paths plan around parked NPCs and narrow
  halls park at the wall. Security sidecar moves the west guard clear of the entry
  and Reynolds toward the wall to leave a lane past the counter. The confirmed
  reply waits for the speaker and continues through normal action validation.
  PrototypeBootstrap.Reload.cs checkpoints the campaign, view, clock settings and
  pending confirmation in Editor session memory, then rebuilds runtime UI/rigs
  from it after a script reload. CampaignSession.Capture/Restore reuse save
  validation without writing the campaign slot. Rebuilt visuals start in the
  committed room and replan the pending approach. This is a presentation choice.
  All23 offline C# movement checks and22 Node map/mission checks pass. Actual
  debug record round-tripped identically in memory at tick19876 and the original
  actor completed reynolds-routine. Compilation, art freshness and scoped diff
  checks pass. The final live API probe timed out. Native reload acceptance and
  recovery of the already-frozen instance remain unverified. No Editor restore,
  Play transition, mission reset, campaign write or capture performed.

- [x] Current live wrong-room/door blockage diagnosis (Complete read-only inspection;
  November7). Visible code22B407D9.0060 / tick19876 records Security Hall and
  Reynolds start, pending response-reynolds-routine by unit-12. Matching immutable
  debug snapshot has no battles and four starting-health100 party members; yard/Main
  Hall/Security doors are open. Native actor transforms and map origin confirm all
  four party models remain in Outer Yard (x9.45-9.74,y5.66-6.17), while Security NPCs
  are in the hall. West guard is about.81 tiles from its doorway midpoint. Unity
  is playing, but PrototypeBootstrap.Session=null and actor pool RigCount=0 despite
  residual models/UI: movement registry is lost, so the pending approach cannot
  finish. A script/domain reload is a plausible cause, not proven by this snapshot.
  No actor movement, scene load, reset/restore, save write or capture performed.
  Next: use22B407D9.0060 to fix queued door traffic and runtime reload persistence
  separately; retain this user's live scene until explicitly authorized to recover.

- [x] Playable profession/NPC loadouts and armor HP (Complete; November7).
  Implement approved primary/secondary defaults and explicit armor HP buffers,
  retaining empty civilian/captive slots and saved appearances. Rebalance NPC
  attacks against existing encounters; preserve current mission progress, wounds,
  inventory identity/custody and old combat/save history. Verify offline save
  compatibility, attack selection, persistent armor depletion and encounter
  outcomes. No mission reset/restore, appearance overwrite or live save writes.
  Implemented approved loadout projection and role-based threat values8/10/9,
  battle snapshots and weapon selection, separate health/armor, physical armor
  wear on return, default kit wear across sorties, and schema37 migration.
  Existing battles retain legacy rules. Staged five original weapon models and
  added combat/briefing UI; saved head/body settings were not edited. Offline
  yard and legacy replay pass; 27 Node checks and 75 appearance profiles verify.
  At user's request, stopped broad test reruns. Final offline compile passed
  (one pre-existing unused-field warning); three essential checks passed:
  schema36 active fight preservation, new save/weapon/armor round-trip, and the
  three-opponent security encounter. Earlier return/redeploy check retained wear.
  No mission JSON, live Editor, campaign save or appearance record was changed.
  Assumptions: existing implicit mission gear becomes the approved default kit;
  issued physical weapons replace its primary, issued armor uses standard HP.
  No inventory grant or armor repair rule was added. Body options stay cosmetic.
  Changed shared policy/schema, bootstrap projection, combat/equipment/personnel
  domain and save codec, loadout displays/weapon props, tests and documentation.
  See docs/playable-character-combat-2026-11-07.md. Next: play a fresh encounter
  in the existing campaign when ready; current fights finish under prior rules.

  Equipment and melee source audit (Complete). Equipment Storage can
  issue and return one cleared physical weapon and one armor item per
  Unit at base. Physical weapons override the default primary; the
  secondary remains the authored kit weapon. Issued armor uses the
  standard HP buffer; the current authored content supplies default kit
  armor and no identified physical armor pickup was found. The knife
  applies 8 damage through the ordinary attack round. The bootstrap
  projection omits its melee range, and combat has no close-range check,
  approach, melee animation or unarmed attack. Source check only. A
  separate melee feature would need authored range and attack behavior.

- [x] Profession/NPC loadouts, bodies and HP balance (Complete proposal; November7).
  Audit current profession/NPC roles, weapon props/equipment and body options;
  choose two primary/secondary slots with diplomat pistol preference, then define
  provisional armor HP bonuses and weapon HP damage. Preserve authored civilian
  state, physical inventory, existing appearances/saves and profession Tool slots.
  User confirmed proposal/tested rules first and civilian weapon slots empty by
  default. Review-only data/schema, HP harness, report generator and report are
  written. Resumed November7 to verify current source coverage and finish the
  review deliverable. Focus only on loadouts, bodies and HP/damage.
  Delivered docs/character-loadout-hp-proposal-2026-11-01.md covering all6
  professions,21 scoped NPCs,18 body options and19 hand-prop models plus2 existing
  physical rifle profiles. Diplomat primary is pistol; all armed roles have two
  distinct weapons. Civilians/captives retain empty slots and individual bodies.
  Shared character-loadout-balance.proposal.json/schema hold provisional values;
  demos/shared/js/character-loadout-balance.mjs tests100 base HP with a separate
  armor buffer of0/15/25/50/75, armor-first damage overflow, selected-weapon attacks,
  persistent damaged armor and DOWN at zero health. Cosmetics/rank grant no stats.
  unity/tools/character-loadout-balance.mjs checks coverage/regenerates report;
  character-loadout-balance.test.mjs covers rules and85 weapon/armor combinations.
  REPO_MAP links the review. November7 checks:12 proposal plus2 existing model
  binding tests pass (14 total,0 failures), JSON schema and coverage check pass.
  Scope ambiguity resolved by user: review only, no playable integration. Weapon
  props are not yet physical inventory definitions; existing live armor reduction
  differs from the proposed HP buffer, and guard damage5 -> proposed rifle24
  needs encounter balancing before integration. No Editors, missions, appearances,
  inventory or campaign saves changed by this work. No blockers to proposal review.
  Approved November7; playable integration is recorded above.

- [x] Actor parking, occupied approaches and doubled offworld rooms (Implementation
  complete; November7). User approved doubling every room's tile count while keeping
  character/furniture scale. Both maps expanded (Missing Operative45 ->90 tiles;
  Last Transmission24 ->48); keyed wall/work offsets, door boundaries, actor fallback
  coordinates and normal projections match. Stable NPC/party parking, separate
  occupied approaches, idle-on-yield and doorway-to-room avoidance handoff added.
  All22 offline C# checks and44 Node checks pass; compilation, projection freshness
  and scoped whitespace pass. Earlier-geometry save compatibility verified in memory.
  Current mission/Editor not reset/restored; no Play transition, save write or capture.
  Native post-change acceptance remains below. More wall furniture is explicitly a
  follow-up, with circulation/door/work clearance retained.
  [Files and evidence](docs/offworld-room-expansion-2026-11-07.md).


- [x] Native doorway, reply and facing verification (Complete; November9).
  Added QueuedDoorsDeliverAllFourActorsAndCompleteTheReynoldsReply to
  OffworldFollowthroughTests. An isolated Unity Play Mode batch run used the
  normal Load, Outer Yard/Main Hall/Security Hall door controls and Reynolds
  reply on an in-memory campaign. All four actors settled inside Security Hall,
  the reply advanced and each animated rig faced its map heading. Native result
  1/1 pass in16.96s, exit0. Independent C# compilation and scoped diff passed.
  Initial sandbox licensing and first-import compiler failures cleared on retry.
  Results are under unity/.validation-door-followthrough/results.xml. The batch
  process exited and no Unity process remained. No live Editor restore, mission
  reset, user save write or screenshot. This checks arrival through the real UI;
  the existing offline movement regression checks each physical doorway leg.

- [ ] Live post-change performance and reload acceptance (Pending a running
  mission). November9 live endpoint refused connection and no Unity process was
  running. Prior Holding baseline was5.65ms mean and6.55ms p95 over1771 frames
  before doubled geometry. The isolated Play Mode pass is not a live FPS or
  script reload measurement. Next check is normal gameplay frame timing and
  checkpoint continuity after the user's next Editor launch.

- [x] High-priority prop recoloring and open gate visual (Complete;
  October31). Implement the4 pilot plus21 high-priority audited candidates,
  with selective masks, reusable paint/accent controls and persistent art choices.
  Protect source/vendor maps, lenses, emblems, metal and existing appearance data.
  Add a clear visible open-gate surface driven by the existing gate-open state;
  do not change gate gameplay/timing or campaign state. Verify representative
  recolors, all25 coverage and open/closed behavior; preserve live Editors/drafts.
  Finished November7: all25 masked paint/accent materials and persistent controls,
  nine measured gate event horizons, and explicitly approved game integration.
  Save stages shared settings to both labs and game; room placement overrides
  remain lab-local. Fixed serialized catalog script links for restart safety.
  Four Node checks pass including staged GUID/settings coverage; prior25 recolor,
  four protected-region and nine gate renders pass. Final runtime/presentation
  offline compilation has zero errors; existing character check472 files/75 people
  passes with zero writes. Lab endpoints are closed, so final cache changes were
  compiled offline; fresh live/in-game visual acceptance is unverified. No game
  Editor, campaign/save operations or gameplay changes. Next: review the controls
  and gate visual on the user's next normal Editor session. See
  docs/prop-colors-wave1-2026-11-07.md.


- [x] Room Art Lab hex gathering (Complete; October31). Replace square/
  actor-count bearings with six hexagonal candidate spokes, selecting up to four
  reservations including an optional primary. Skip furniture-blocked directions,
  preserve speed/turns, stable assignments and the unsaved map draft. Verify a
  primary against the middle of wide furniture, capacity/refill and existing
  gathering/movement checks; update the demo and documentation. Lab only.
  SharedMarkerGathering now searches six fixed spokes at60-degree intervals,
  retaining radius expansion and skipping blocked directions. Assignment still
  reserves at most four actors including primary; refill is capacity-gated even
  when unused hex candidates remain. Existing reservations keep their positions.
  Updated DestinationMovementWindow's help and primary demo to a2.4-cell-wide
  machine, gathering regressions, README and REPO_MAP. All10 gathering and15
  movement checks pass (25 total); includes primary already working/travelling
  against wide furniture, exact hex bearings, overflow capacity and narrow/edge
  waiting. Compile/helper syntax/scoped whitespace checks pass. Live wide-machine
  demo reaches all four spots with primary at exact work position and companions
  on the three clear rear spokes. Pipeline idle, no tests active, Play stopped;
  unsaved map draft preserved. No mission/campaign writes or game Editor actions.
  Hex orientation follows marker facing; party capacity remains four. No new
  architectural ambiguity. Next: user replays Primary + party demo to review.

- [x] Game actor avoidance, rough actor markers and performance/prefab cleanup
  (Complete implementation; October31). Shared visible-actor avoidance clock,
  idle blockers, occupied approach offsets, safe formation slots and keyed doorway
  corridors are in game; saved56 markers/30 destinations and facings are current.
  Added repeatable generated-prefab optimizer and native/runtime cleanup preserving
  bones/attachments/LODs; removed198 empty leaves across9 prefabs (187,484 bytes;
  serialized Transforms477 ->279), repeat pass unchanged. Cached immutable combat
  inspection, room navigation and unchanged debug captures; omitted unused 3D
  portrait cameras/targets. Offline10,000-query combat benchmark:302.69ms/92.56MB
  replay ->.32ms/0B cached.17 movement,13 combat/captive/loot,4 diagnostic and45 Node
  checks passed; C# compilation and bootstrap/art/472-file appearance checks passed.
  Read-only initial live counts only; no mutating Editor/API operation, Play
  transition, mission reset/restore, save write or capture. Native visual/sustained
  FPS acceptance remains separate: next step is profiling normal gameplay after
  affected views naturally recreate, without resetting the user's mission.
  Evidence/files/routine: [October31 report](docs/game-actor-avoidance-performance-2026-10-31.md).

- [x] Room Art Lab shared marker gathering (Complete; October31). Reserve
  four distinct actor spots around a shared marker, facing inward, with optional
  primary actor at the exact work position retaining authored facing. Keep
  reservations stable, furniture/wall clearance, existing speed/blended turns
  and the unsaved map draft. Release reservations on individual commands/removal,
  handle limited space/overflow explicitly and add gathering/primary demos.
  Verify assignment, traffic, facing, repeat commands, cleanup and solo timing.
  Lab presentation only; no mission/campaign writes or game Editor operations.
  Added SharedMarkerGathering.cs with stable four-place reservations, route-length
  assignment and furniture/wall-aware nearby slots. With no primary all four
  face inward; with a primary, that actor keeps the exact marker/work facing and
  three companions gather around them. Queued overflow refills released companion
  spots once clear; primary replacement requires a new gathering command. Invalid
  plans preserve old commands. Individual move/Stop/place/reset/removal releases
  reservations; placement/spawn also respect other actors' reserved endpoints.
  DestinationMovementWindow adds primary selection, Gather/Cancel, reserved-spot
  overlays and two replayable demos. Added AcceptCommand to DestinationActorMotion,
  helper gathering-demo/primary-demo/test-gathering, SharedMarkerGatheringTests,
  Unity metadata, README instructions and REPO_MAP navigation.
  Verification:10 gathering,15 movement,10 actor avoidance and7 furniture checks
  pass (42 total). Includes already-working/travelling primary, machine clearance,
  inward facing, stable repeat commands, constrained space, overflow/refill,
  command release and demo snapshot preservation. Compile clean; helper syntax
  and scoped whitespace checks pass. Live review: both demos reach Arrived at all
  four reservations; primary stays at(2,1.5), facing0 with zero error. Pipeline idle,
  no active tests, Edit mode. Mission Map Editor retains its unsaved draft; no
  mission/campaign data or other Editor was operated. No architectural ambiguity.
  Provisional presentation choices: four places include the optional primary;
  companions search0.45–0.85 cells from the fixed marker. These are lab controls,
  not authored gameplay rules or a moving-target follow system.
  Next: user replays Gathering demo / Primary + party demo or gathers at a draft
  marker using Primary actor and Gather party at marker (4 places).

- [x] Recolorable prop candidate audit (Complete; October31). Audited39
  equipment models,32 modular accessories and43 prepared room alternatives.
  Captured fresh equipment/accessory previews and material/atlas metadata in
  disposable character-lab scenes. Ranked114 items:4 pilot,21 high,49 medium,
  29 low,11 already-supported hair/beard accessories. First pilot: Medigun and
  Needle Gun green reservoirs, medic backpack reservoir, welder painted housing.
  Recorded exact sources, protected regions, effort estimates, shared-atlas/UV
  caveats and existing support. All source paths resolve. No production asset,
  shader, tint or gameplay changes. See docs/recolor-candidate-audit-2026-10-31.md
  and artwork/recolor-candidate-audit/candidate-list.json; implementation awaits
  the user's next instruction.

- [x] Room Art Lab actor avoidance (Complete; October31). Coordinate preview
  actors so moving, idle and arriving actors never pass through one another.
  Keep the selected movement speed and blended turns; detour at full speed or
  yield only for traffic/occupied destinations. Preserve furniture clearance,
  exact marker position/facing and the unsaved map draft. Guard actor placement/
  reset against overlap and add a passing demo. Verify head-on/crossing traffic,
  stationary blockers, shared destinations/resume, constrained passages and
  unchanged solo timing. Lab only; no game/character Editor or campaign writes.
  Added ActorAvoidance.cs: shared short time steps, swept circle checks, stable
  traffic priority, furniture-safe sidesteps and yielding without speed scaling.
  Motion copies resolve before commit; exact destination/facing and blended
  turns remain intact. Window placement/reset rejects other actors; held actors
  display Yielding and fade to Idle. Actor avoidance demo replays head-on passing.
  Changed DestinationActorMotion, DestinationActorVisual, DestinationMovementWindow,
  lab helper/README and REPO_MAP; added ActorAvoidanceTests and Unity metadata.
  All10 avoidance,15 existing movement and7 furniture tests pass (32 total).
  Includes crossing/head-on/overtaking, three actors around rotated furniture,
  large updates, occupied destinations/resume and narrow-passage yielding;
  unobstructed positions/headings match solo motion frame by frame. Compile clean,
  helper syntax/scoped whitespace checks pass; no active tests and Play stopped.
  Live preview confirmed separated passing with steering during travel; the
  user's selected0.11 cells/s was preserved. Map editor still has its unsaved
  draft. No mission/campaign data writes or architectural ambiguity encountered.
  Preview assumption: use0.22-cell circle separation from existing clearance;
  local detours may wait when no passing space exists, requiring the blocker to
  move. Next: user tries Actor avoidance demo or multiple draft destinations.

- [x] Hidden-room/Engage blocker, captive Holding transfer and keyed movement
  (Implementation complete; October31; native visual/control acceptance pending).
  Diagnose supplied0F6C161C.0204 state offline; correct
  hidden-open-door/Engage controls, return captured people into capacity-valid
  base Holding, and consume the existing keyed furniture/destination locations
  in game art and actor movement. Preserve identity, custody/Knowledge, existing
  saves and authoritative action execution. No live Editor commands, mission
  reset/restore or new capture. Verify relevant existing/new walkthroughs and
  document any missing authored transfer/placement rules rather than inventing
  gameplay capabilities.
  Delivered: exact-state offline reproduction identified combat publication
  overwriting the secured Holding guard's CAPTURED Field state with DOWN. Shared
  resolution now preserves committed states; both screenshot commands start the
  office encounter correctly. Intrusion still starts the authored fight before
  hidden-safe entry. Added persistent captive identities/custody, existing
  four-place physical Holding admission, extraction route/capacity review,
  Holding cells, legacy returned-sortie admission and source-model removal.
  Captives survive ticks/save/reset and do not respawn as attackers on redeploy.
  Domain copy paths and save codec retain/validate them; no cargo/staff mixing.
  Game art staging projects saved marker layouts (or the56-marker fallback)
  without overwriting deliberate deletions. Keyed furniture, NPC positions,
  references, speech, approaches/facing and door geometry/corridors now share
  locations. Static-furniture-safe local motion uses the lab's blended turns and
  original pace; work/talk confirmation can wait for approach, Engage is immediate,
  and Abort stops local movement. Multi-actor traffic remains lab-only.
  Verification: offline domain/save52/52 passed; final resident-replay/capacity/
  purge follow-up3/3 and complete loot routes2/2 passed. Production movement4/4,
  shared source/art/map41/41, snapshot/art freshness and scoped whitespace pass.
  Runtime/presentation compile with zero errors/two existing presentation warnings.
  No native render test, Editor/API operation, reset/restore, real-save write or
  screenshot. See [integration record](docs/captives-keyed-movement-2026-10-31.md)
  for changed areas, provenance, assumptions and limits. Next: user's ordinary
  load/playtest of office intrusion, capture return and saved room layouts.

- [x] Complete personnel/worker3D profile coverage (Complete; October31).
  Audited54 personnel and21 authored NPCs, including all9 current-mission worker
  profiles. Rendered69 missing model portraits, preserved6 existing pictures,
  and filled11 missing NPC look records using the tool's existing defaults.
  Helmet-off portraits retain assigned hair and colors without changing saved
  equipment, heads/bodies or other existing appearance fields. Coverage75/75,
  source PNG decoding and exact game resource copies pass; seven focused Node
  checks pass. Source data/portraits are staged and appearance dependency check
  is current with zero writes. Added a repeatable missing-profile audit/render
  command, per-record concurrency checks, capture provenance and an all-record
  coverage regression. Four sample personnel/worker images visually reviewed.
  Independent character lab only; earlier scene backups copied to its Recovery
  folder without restoring scenes. No game Editor/Play/campaign operations.
  See docs/personnel-profile-coverage-2026-10-31.md for files and verification.

- [x] Restore Room Art Lab travel timing (Complete; October31). User prefers
  the previous movement duration. Remove the blended patch's steering/braking
  speed penalties and arrival creep while retaining look-ahead steering, facing
  blending, gait fades and furniture-safe routes. Travel uses the selected speed;
  unusually low turn rates may finish alignment at the destination. Verify timing,
  normal blended arrival and collision; preserve the unsaved map draft and all
  mission/campaign data.
  Removed steering-error speed scaling, approach braking and heading-dependent
  arrival creep from DestinationActorMotion. Retained look-ahead orientation,
  saved-facing interpolation and gait fades. Very low turn rates now finish at
  the destination without stretching travel. Updated movement regressions and
  README/map/task. All15 movement and7 furniture cases pass (22 total), including
  constant displacement and the original five-second two-cell trip at0.4 cells/s.
  Compilation is clean; pipeline has no active tests. Preview is ready on the
  current room and the map editor still has its unsaved draft. No mission,
  marker or campaign data was written. Scoped whitespace checks pass.
  Next: user tries the restored pace with blended steering.

- [x] Room Art Lab blended move/turn patch (Complete; October31). Blend
  steering along the collision-safe route and anticipate saved arrival facing
  before the actor stops, with smooth walk/idle transitions. Preserve exact
  destination position/facing, furniture clearance and the user's map draft.
  Verify turning during travel/corners/final approach, low turn rates and
  existing movement/collision checks; operate only Room Art Lab.
  Progress: confirmed the old mover steered toward path legs but deferred saved
  facing until a separate stationary turn. Added look-ahead heading, distance/
  turn-rate-aware arrival blending and braking, with short motion substeps and
  speed-based Walk/Idle fades. Fourteen movement checks pass, including three
  regressions for simultaneous move/turn before arrival, corner anticipation
  with clearance, slow turning and frame-size consistency. All seven furniture
  regression checks also pass (21 total focused Unity cases), with clean
  compilation. Live Processing Room review confirms motion and facing change
  together on the cache approach: still Moving at(1.417,0.832), already within
  5.4 degrees of the target0-degree heading, then continuing to align during
  travel. Map editor still reports its unsaved draft; no mission/marker or
  campaign files were written. Lab remains in Edit mode; completed test state
  is cleared. Changed DestinationActorMotion/Visual, movement regressions,
  README/map/task. Provisional lab tuning: look-ahead steering, smooth final
  facing/braking,0.02-second motion substeps and0.15-second gait-weight fade;
  collision-checked translation segments and exact arrival remain authoritative.
  Scoped whitespace checks pass. Next: user tries the blended preview using
  existing destinations and speed/turn-rate controls.

- [x] Promote prepared Art Lab models into the game (Implementation complete;
  October31; native visual acceptance remains separate).
  Inventory the new room and character models and current handoffs. Integrate
  reviewed assets through existing staging/catalog/runtime paths, preserve
  anchors, scales, current art choices and campaign/gameplay authority. Preserve
  lab/source assets and live game Editor/mission state; no restore/reset. Verify
  copied dependency references, URP materials, catalog/placement coverage and
  existing character-library freshness, then document exact promoted totals.
  Delivered all16 science prefabs with32 LOD FBXs, preserved9 anchors each and
  source pivots/textures/scales, URP material and source metadata. Catalog now
  has43 room alternatives;18 provisional selections cover11 base room types and
  two current mission rooms, with7 distinct existing mission-object models.
  Art-only selections respect current lab assignments and existing/empty game
  choices. Science-room decorations occupy distinct real floor cells and fit
  uniformly; small rooms prioritize selected science props. Existing character
  runtime/library verified current:40 heads,18 bodies,32 accessories,472 files,
  64 configured appearances; no person/equipment/picture assignments changed.
  Promotion checks6/6 and combined art/character checks14/14 pass. Corrected a
  test-only temporary fixture missing newly authored portrait PNGs; production
  portraits untouched. Repeat staging writes0 dependencies; check mode is
  read-only. Runtime, native builder and updated test sources compile with zero
  errors/two existing warnings. Native render/fit tests are compiled only.
  No Editor API operations, Play transitions, restore/reset, game-save changes
  or screenshots. Last Transmission remains paused. See
  [promotion record](docs/art-lab-game-promotion-2026-10-31.md) for files, counts,
  reproducible commands and limitations. Next: user reviews new furnishings and
  object models on ordinary resource reload; native visual acceptance is pending.

- [x] Room Art Lab furniture avoidance and room rough-ins (Complete;
  October31). Treat placed FURNITURE marker footprints as oriented obstacles
  with preview actor clearance; route around them and preserve exact destination
  position/facing. Reject blocked starts/destinations and unreachable routes
  without replacing valid movement. Rough in furniture footprints and nearby,
  appropriately facing interaction destinations for the existing Missing
  Operative rooms from authored objects. Keep sketches editable and provisional,
  preserve user markers and gameplay/identity/Knowledge, and leave paused
  next-mission work and other Editors/campaigns untouched. Verify collision,
  rotated/thin obstacles, clearance, routes/facings, rough-in reachability and
  non-destructive authoring/preview cleanup.
  Progress: added conservative rotated-footprint collision with 0.1-cell actor
  clearance, continuous swept-segment checks and fine-grid detours. Seven focused
  furniture/rough-in checks pass, covering thin/rotated blockers, narrow gaps,
  rejected-command preservation and every authored approach's reachability/facing.
  Added56 editable markers across all10 Missing Operative rooms in a schema-backed
  sidecar; fixed lab sketch positions to honor its actual L-shaped footprint.
  Linked furniture/approach targets are validated and editable. Merges preserve
  existing user markers and all gameplay fields; source mission remains unchanged.
  Full lab regression passes76/76 and Node checks pass13/13. Regenerated the lab
  catalog's stale source provenance after concurrent shared authoring, with room
  definitions confirmed unchanged. Native visual review shows the soldier
  detouring around the rotated demo table and arriving at (2.25,0.65), facing90
  with zero error. Reviewed the Processing Room's equipment/cache/panel/tray
  footprints and nearby work positions. Added sketches to the current map draft
  without saving its mission file; Processing Room preview is open for the user.
  Compiler is clean, lab remains in Edit mode and test pipeline reports no active
  tests. Documentation links, JSON/JS syntax and scoped whitespace checks pass.
  Changed furniture navigation/motion, rough-in loader and sidecar, map/movement
  controls, optional furniture links in shared marker schema/validation, focused
  tests/metas, helper, README and map. Gameplay fields, physical instance
  positions, other Editors and campaigns were not changed by this task.
  Provisional choices: conservative rotated rectangles expanded by0.1-cell actor
  clearance and bounded0.125-cell navigation sampling; sizes/layouts are art
  sketches. Actor-to-actor collision and inter-room/game navigation remain
  separate. Next: user edits furniture/approach markers and refreshes Test actor
  destinations; Save/Save As explicitly persists the reviewed mission layout.

- [x] Science-prop cleanup and room snapping (Complete; October31). Reviewed
  all16 props from front/rear. Trimmed/capped the cabinet's hanging lower edge,
  restored its centered floor pivot and nominal height, and returned a floating
  pedestal detail to the terminal. Preserved source and pre-cleanup masters.
  All16 science prefabs now have nine named center/edge/corner anchors. Generic
  room controls provide Free/Grid/Room Center/Room Edge/Room Corner, explicit or
  automatic object anchors, visible anchor dots and Apply-to-selected. Rotation,
  scale, joined-cell seams and independent comparison groups are respected;
  old placements remain unchanged until moved/applied. Four focused snapping
  checks pass, including saved fields, all16 prefab anchors and actual room-fit
  on four models. All16 prefab validations and four GLB roundtrips pass. Updated
  lab README and science game handoff with controls, preserved anchors and
  footprint limitations. No game/character Editor or campaign changes.

- [x] Downed-NPC Secure actions and first base slice (Complete; October31).
  Supplied AB308FDA.0166 screenshot shows two downed Outer Yard people with no
  Secure actions. Add capture through existing authored combat/work contracts,
  persistent state and Captives & Loot; explain Hidden Store Inspect. User
  confirms Loot screen works via supplied AB308FDA.0185 image (selected details
  correspond). Next-wave scope resolved below.
  Preserve live mission/Editor state; no restore/reset or new screen captures.
  User steering: finish current offworld work, then base; Last Transmission stays
  paused. First base slice addresses clipped shared resource totals, missing
  blocked-queue visibility for finished salvage with full output storage, and
  stale Follow to Incoming prompts after an item is consumed by salvage.
  Delivered six additional authored restraint instances using the existing
  Soldier I/SOT1/one-charge/three-minute archetype. Secure appears for DOWN or
  SURRENDERED, records CAPTURED at the source and disappears after completion.
  Exact pre-restraint mission pin preserves old saves. Hidden Store Inspect
  records the concealed weapon/unlocks its Overseer reply; extraction/Analysis
  stay separate. Base fixes listed above are implemented. Focused C#11/11 and
  shared31/31 pass; snapshot freshness and runtime/presentation compilation pass
  (two existing presentation warnings). Exact AB308FDA.0166 debug-state save
  round-trips offline at tick19877; original bytes unchanged. Added actual-control
  Secure/navigation walkthrough source, compiled only. No live Editor/API work,
  resets/restores, campaign writes or screenshots. User visual playtest remains.
  Files/contracts/evidence: [October31 follow-up](docs/secure-captives-base-followup-2026-10-31.md).
  Next: base processing work; remaining special cache outcomes/fixed Rock
  Formation acceptance still requires missing authored graphs/parameters, not
  invented runtime rules. Last Transmission remains paused.

- [x] Captives & Loot selected-details visual acceptance (October31; user-supplied
  AB308FDA.0185 image confirms the loot screen works; selected Unknown object
  matches its right-side source, location and marked status. New Secure controls
  have separate visual acceptance above). Historical capture attempts: one authorized native
  capture completed; target not visible). Initial read-only UI query timed out;
  Editor status reported playing/not compiling. Exactly one capture_game_view
  source=screen capture succeeded,1440x900:
  unity/StargateOrionis/Assets/Screenshots/captives-loot-focused-20261031.png.
  It shows Base / Living Quarters, DBG45ED0F1F.8870, not Captives & Loot, so
  target visual acceptance remains unverified. No second capture, UI input,
  Editor restore, mission reset, load or real-save writes. Control returned.
  Next: user opens Mission > Captives & Loot and authorizes a new single capture.
  Follow-up after explicit ready confirmation: one newly authorized native
  capture succeeded at1440x900, saved as
  unity/StargateOrionis/Assets/Screenshots/captives-loot-focused-20261031-review.png.
  The returned game buffer again shows Base, now Maintenance/Personnel,
  DBGAB308FDA.0074 / tick74. Captives & Loot is absent, so its visual test still
  cannot pass. No extra captures or UI/game-state mutations; control returned.
  Superseded by the user's supplied image and explicit success report; no new
  capture needed to validate that existing loot list/details view.

- [x] Room Art Lab destination movement test (Complete; October31). Add a
  lab-only actor preview using the map editor's saved destination markers. Let
  the user place/reset preview actors, choose destinations, watch movement and
  confirm saved facing on arrival. Preserve mission authoring and marker data;
  no game/character Editor, campaign or runtime movement-rule changes. Verify
  coordinates, movement/arrival orientation, cancellation and preview cleanup.
  Progress: added disposable 3D movement window, room-local route/motion model,
  independent actor selection/start/stop/reset/pause controls and arrival-facing
  turns. Existing soldier/Idle plus unchanged staged Walk clip drive manual
  preview Playables. Map editor passes its current draft without saving; a
  disposable four-direction demo makes the test immediately usable. Added
  focused coordinate/arrival/concave-room/multiple-actor/animation/window checks.
  Reopened only this lab after its endpoint stopped. Eleven focused movement
  checks now pass, including real bone animation, exact final position/facing,
  shortest turns, reset/stop, concave-room routing and independent actors.
  Found/fixed the helper's old malformed built-in shader GUID in the staged
  character material only; source/purchased assets remain unchanged. Full Unity
  lab regression passes65/65. Node checks found stale generated source hashes
  from newer shared salvage authoring; refreshed the lab projection through its
  existing stager, with room definitions verified unchanged. All12 focused Node
  checks pass. Final focused Unity recheck11/11 passes after the command-label
  refinement; compilation has no errors. Native visual review confirms the
  soldier at East marker (2.25,0.65), Arrived/Idle, actual/target90 degrees and
  zero facing error. Test state is cleared; lab is stopped/not compiling and
  Destination Movement Test is open on the disposable demo for the user.
  Updated movement/model/visual source, map/room window launch controls, staging
  and lab helper, animation-module dependency, tests/metas, README and map.
  Scoped whitespace, package JSON, JS syntax and documentation-link checks pass.
  No shared mission/campaign data, purchased assets or other Editors changed.
  Presentation choices: north=+Z, four world units per map cell, default speed
  0.4 cells/s and180 degrees/s turning, lab-only cell routing. Furniture/actor
  collision and inter-room/campaign navigation remain outside this preview;
  no new canonical movement or gameplay rules were introduced.
  Next: choose destinations and press Move selected actor to destination; use
  the map editor's Test actor destinations to test your own unsaved markers.

- [x] Room Art Lab mission map editor (Complete; October31). User chose a
  tool within Room Art Lab: add/remove and move/resize rooms, edit doors and
  connections, place named actor destination markers with facing and configurable
  furniture footprint markers with width/depth/facing. Support editable named
  marker types and Load/Save of authored mission JSON, preserving unrelated
  gameplay fields and stable IDs. Marker data directs future actor integration;
  do not invent movement/gameplay rules. Keep game/character Editors and campaigns
  untouched. Verify round-trip preservation, invalid geometry/references, marker
  persistence and isolated lab UI; document the workflow and limitations.
  Progress: implemented original-JSON-tree editing, top-down room/door/marker
  controls, configurable named types, room-local facing/footprints, undo/redo and
  a shared presentation schema. Save invokes the existing mission compiler,
  validates metadata, checks stale writes and retains the previous file as a
  backup. Seven Node checks pass (five new, two existing mission-authoring checks).
  Full Room Art Lab regression passes54/54, including eight new map-editor checks
  and a native canvas placement/drag/room-move/undo/redo walkthrough. Compilation
  is clean. Visual review led to optional instance labels and clipped room labels
  to avoid overlap. Fixed native test-window teardown; focused8/8 recheck passes,
  pipeline has no tests in progress, lab is stopped/not compiling, and only the
  saved Mission Map Editor document remains (no unsaved edits/test documents).
  Missing Operative is loaded for user review. Updated README, lab guidance,
  repository map, explicit existing Newtonsoft dependency and tooling. Scoped
  whitespace, local documentation links and JSON/JS syntax checks pass.
  No authored mission/campaign files were saved by this task; game/character
  Editors were not operated. Presentation choices: cell-based sizes, quarter-cell
  marker snap, room-local coordinates, clockwise facing from north and schema
  version1. Runtime actor movement/prop placement/exact door-anchor consumers
  remain a separate integration; no gameplay rules or capabilities were invented.
  Next: user edits a mission copy via Orionis > Art > Mission Map Editor; future
  movement integration can reference the saved stable marker IDs.

- [x] Room Art Lab science/research pack (Complete; October31). Separated the
  supplied4x4 GLB into16 full-quality textured props, individual GLBs, LOD FBXs,
  prefabs/colliders and a comparison scene. Preserved the extra rear cabinet
  separately; unchanged source triangles are fully accounted for. The right-side
  browser has16 new entries and64 base/mission candidate assignments. One-time
  migration preserves existing choices and subsequent unassignments. All16 Unity
  structural checks and four detailed GLB geometry/UV/material/orientation
  roundtrips pass; five focused catalog checks and saved-toggle verification pass.
  Detailed front/rear review: console, scanner, rack, energy apparatus. Equipment
  cabinet keeps full detail atLOD1 because reductions exceeded measured limits;
  source cabinet foot-edge polish remains an explicitly documented close-up
  limitation. No game/character Editor operations or game promotion. Opened the
  Room Art Lab on Analysis / Meshy Science / Assigned. See
  docs/meshy-science-game-handoff.md for exact paths, scales, evidence and the next
  optional step: game-chat promotion through its existing art workflow.

- [x] Missing Operative branch/loot audit, Captives & Loot and Workshop salvage
  (Implementation complete; October31; user visual/control acceptance remains
  separate below). User authorizes finishing current-mission coverage,
  enabling the mission information screen, and Warehouse -> Workshop salvage of
  the mining component into appropriately sized authored Material/Supply output.
  Audit authored interactions and recovery adapters; show only identified mission
  information. Keep fallback storage reserved during Workshop custody, persist
  work/outputs and prevent duplicate conversion. Use existing schemas/contracts;
  document provisional salvage tuning. No Editor restore/reset or live operations.
  October31 progress: enabled the Captives & Loot screen with Knowledge-safe
  people/cargo/record selection and recorded handovers. Workshop custody, sticky
  Technician/TET1 work, pause/manual queue controls, reserved fallback storage,
  full-output blocking and once-only Material deposits are implemented. A shared
  provisional Recipe consumes the small mining component into10 M1 in2 ticks;
  explicit prior cargo projection supports older saves. Runtime/presentation
  compile offline. New salvage identity/capacity checks pass; migration/manual
  check fixed a JSON-null edge case. Shared audit3/3 and extended branch checks7/7
  pass: quiet archive recovery and combat safe/wreckage paths, every Overseer
  reply graph, checkpoint variants and evidence purge. The archive stays local
  when marked and is lost to the authored gunfire-triggered purge; do not claim
  every loot object can return from the same branch. Focused offline regression
  passed45/45; final follow-ups passed5/5 branch/salvage cases and7/7 salvage/staff
  transfer cases after visibility and canonical-room-limit refinements. Full-store
  retry through an actual Material-store upgrade, finish-step transfer, exact old
  save migration and once-only deposits pass. Shared checks30/30 and snapshot
  freshness pass. Runtime builds without warnings; presentation/UI walkthrough
  source compiles with two existing warnings. The user's recorded inventory debug
  state loads/round-trips in memory (9 cargo; original file bytes unchanged).
  No live Editor/API operations, screenshots, mission reset/restore or real-save
  writes. New screen actual-control/visual execution remains for user playtest or
  separately authorized isolated verification. See
  [audit and salvage handoff](docs/missing-operative-audit-and-salvage.md).
  Next: user opens Captives & Loot and sends the identified mining component from
  Warehouse to a staffed Workshop; provisional yield10 M1 in2 ticks.



- [ ] Party-hex visual verification (October30; one authorized native capture
  attempt completed, target not visible). Took exactly1 capture_game_view image
  of the existing Game render buffer,1440x900, saved as
  unity/StargateOrionis/Assets/Screenshots/party-hex-colors-20261030.png.
  Current view is All locations/item queue, DBG5757B002.13254; no party hexes are
  visible, so colored-border/gold-center verification remains pending. No second
  capture, live-state inspection, UI input, restore, reset, load or campaign replay.
  Returned control. Next: user shows specialist replies in Mission and authorizes
  one new capture. Incidental inventory evidence: highlighted Cargo#9 Mining
  component matches right-side Cargo#9 identity, Warehouse r11 custody/storage,
  and2/2 completed Analysis; its lower detail text is in the scroll viewport.


- [x] Party hex identity and departed-speaker follow-up (Complete; October30).
  Keep Unit-colored borders with gold specialist interiors; hide post-combat
  question/negotiation/intimidation until their authored NPC-state prerequisites
  apply. Prevent talking to evacuated NPCs and safely close an already-open stale
  conversation without changing evacuation state. Explain the existing hidden-
  store inspection result. Use supplied5757B002.0038/.0206 screenshots; no live
  Editor operation, restore/reset or new capture. Verify offline and record results.
  Delivered: Unit border retained; specialist fill is gold. Combat-state follow-ups
  now follow authored context visibility while other work keeps preparation hints.
  Talk/Respond verify the speaker is still here; stale conversations expose only
  Close conversation, hide departed speech and preserve evacuation/history on exit.
  Applied matching stale-response safety to the shared dialogue runtime. Focused
  C# regression33/33 and shared Node27/27 pass. Exact immutable debug record
  5757B002.0206 confirms the stale AT_GATE/operative-contact mismatch; an offline
  close/reload test preserves subjects, evacuation, history, tick and original
  file bytes. Runtime/presentation compile, zero errors/two existing presentation
  warnings. Snapshot freshness and targeted whitespace checks pass. Added the
  predecessor mission pin to snapshot provenance inputs. Inspection already
  records the concealed weapon and unlocks the sensitive Overseer reply; it does
  not collect loot. No authored mission rules changed or ambiguity introduced.
  See docs/overseer-clearance-followup-2026-10-30.md for changed files and evidence.
  Next: user playtest; use Close conversation if the older departed contact is open.
  No live Editor commands, restore/reset, save load or screenshot.



- [x] Inventory-details visual verification (October30; observed in later native
  party-hex capture5757B002.13254: selected Mining component Cargo#9 matches
  its right-side details, custody/storage and Analysis. Earlier one native capture
  attempt completed, target verification pending). User authorized exactly one
  normal Unity Game-view capture, without restore/reset. Verified the existing
  game connection: playing, not compiling. Automatic approval review rejected a
  read-only live-inventory precheck as conflicting with the user's restriction;
  did not bypass that rejection. Used only the authorized native
  capture_game_view command, source=screen (Game render buffer, not desktop).
  Exactly1 PNG: unity/StargateOrionis/Assets/Screenshots/
  inventory-details-20261030.png,1440x900. It shows the base Warehouse selection
  and Open room inventory button, not the cargo-details screen; therefore no
  visual pass is claimed. Took no second image, sent no UI input, and did not
  restore/load/reset or operate the mission. Control returned to user. Next:
  user opens the populated inventory/details and authorizes one new capture.


- [x] Specialist replies, Overseer aftermath and selected cargo details (Complete;
  October30). Distinguish unique/specialist hexes; delay assigned
  objectives until codes are given; add missing restrictions/doctor responses,
  Holding medical task update and visible hidden-store inspection result.
  Complete-report dialogue acknowledges finished work and issues a party Gate
  pass after containment, with delivery to the operative. Fix highlighted-object
  data visibility. Default automatic admission and Analysis routing on while
  preserving explicit preferences and valid saves. No live Editor operations or
  screenshots; use supplied04A76427.0297 screenshot/context.
  Delivered: restored the missing normal-cargo detail viewport; specialist replies
  now use a gold border/badge, profession icon and profession/tier caption.
  Assigned tasks activate at the code handoff. Added restrictions/doctor replies,
  completed-check acknowledgement and persistent Gate-pass handoff, repeat-contact
  protection, a Holding medical objective and hidden-store inspection outcome.
  Both routing defaults are on; explicit saved settings remain respected. Pinned
  the exact predecessor mission for additive save migration. Shared dialogue
  checks26/26 pass; focused C# regression31/31 and final follow-up7/7 pass,
  including early-save objective timing, original specialist receipts and the
  completed-check/pass/reload/operative-extraction flow. Runtime and presentation
  compile offline, zero errors/two existing presentation warnings. Snapshot and
  targeted whitespace checks pass. No Editor operations or screenshots. Existing
  explicit false doctrine settings are preserved. Patrol dialogue is provisional;
  no payment amount or new reward rule was invented. See
  docs/overseer-clearance-followup-2026-10-30.md for files and behavior details.
  Next: user visual playtest of specialist hexes and highlighted cargo details.


- [x] Mission/task and cargo interaction follow-up (Complete; October30).
  Diagnose screenshots017EC361.0195/.0226/.0298/.0463. Make the medical inspection
  usable through authored work; correct terminal/door descriptions and resolved
  access options; trigger Overseer combat for hacking/destruction/hidden-room
  intrusion; make questioning meaningful and track three assigned status tasks.
  Sending the operative to the Gate completes that objective. Remove cargo-card
  destination radios and redundant retention/Receiving-admission buttons; route
  beneath selected-object data through existing capacity/identity checks and
  automatic admission doctrine. Keep saves compatible and preserve live Editor/
  mission; use supplied screenshots, not desktop captures.
  Delivered: manual containment work establishes the existing symptom finding
  without its passive PER6 prerequisite; three assigned status objectives and
  AT_GATE objective completion; authored office combat on terminal tampering/
  attempted hidden-safe intrusion; visible questioning outcome, terminal lock
  labels and resolved-access filtering. Cargo destinations use right-side Send
  buttons; no card radios, retention toggle or admission button. Independent
  persisted auto-admission defaults on; Analysis routing remains optional.
  Fixed clipped item names and Warehouse preference bounce-back. Exact prior
  mission/combat pinned for bounded save migration. Focused C# checks27/27 and
  shared Node checks24/24 pass. Screenshot state017EC361.0463 loads/round-trips
  at tick20201 with10 persistent cargo instances and5 objectives; original bytes
  unchanged. Runtime/presentation and updated existing UI walkthroughs compile
  offline, zero errors/two existing warnings. Snapshot regenerated; --check and
  targeted whitespace checks pass. Corrected existing personnel-panel escaping,
  catalog import and mutable HTML defects blocking the shared tests, preserving
  accessory UI work. PlayMode was not run in the live Editor. No capture,
  restore or mission reset. See docs/mission-cargo-followup-2026-10-30.md.
  Next: user playtest the revised actions and right-side storage controls.

- [x] Refresh stale Bootstrap fixture snapshot (Complete; October30).
  Regenerate with the existing repository exporter, verify freshness and source
  hashes against the Editor validator; leave Editor, saves and mission untouched.
  Ran node unity/tools/bootstrap-snapshot.mjs, then --check: snapshot matches
  authored sources. Updated generated bootstrap.json through its existing
  exporter. No Editor commands, mission changes, save loads or screenshots.

- [x] Inventory screenshot comparison (Complete using supplied images;
  October30). Supplied017EC361.0298/.0463 show the populated layout and exposed
  clipped names/redundant controls; addressed above. The latest changes remain
  for user visual playtest; no additional capture was taken. Earlier attempts:
  User corrected capture method: use normal Unity-native Game-view capture,
  never desktop/window screen capture. Preserve current Editor and mission.
  Native preflight confirms game Editor is stopped (isPlaying=false), Bootstrap
  Session=null and no live CargoPanel. Took exactly1 native Game-view buffer
  capture: artwork/game-3d-proof/inventory-native-review-20261030.png (1235x819).
  The frame is blank, so visual comparison remains blocked, not passed. Did not
  start Play, load/restore/reset, alter scene/layout or capture desktop again.
  Control remains with user; next capture needs a rendered inventory in Play
  and renewed one-capture authorization. Future captures must be Unity-native.
  Inspect the current live state, open the inventory through presentation-only
  navigation if available, and take exactly one focused screenshot against the
  approved mockup. Do not restore the Editor, load/reset the mission or replay
  campaign actions. Return control immediately after recording findings; ask
  before any additional screenshot. User explicitly authorized this check.
  Readiness check: Unity first exposed only its disabled Opening project window;
  after opening completed, the sole Unity window was OrionisArtLab / GameActions.
  No StargateOrionis game Editor or inventory window is currently available.
  Took0 screenshots and sent no app inputs. No Editor launch/restore, save load,
  mission reset or campaign replay. Pending user opening the actual game
  inventory; next step is the single authorized focused capture and comparison.
  User opened StargateOrionis / Bootstrap and authorized one capture. Captured
  exactly1 image via the returned game-window handle; the capture was obscured
  by foreground Codex windows because Unity was not activated first. Inventory
  layout could not be assessed. Brought Unity forward afterward and stopped:
  no second capture, Editor restore, load/reset or campaign input. Verification
  remains pending authorization for one replacement capture with Unity in front.

- [x] Implement approved inventory/object queue and playtest fixes (Complete;
  October30; approved October29). Full-height object cards with per-object progress, location and
  processing/blocker status; progression ordering with stored objects last;
  persistent manifest references; Warehouse/Equipment Storage choices only after
  equipment recognition, with Workshop disabled. Provenance uses Gate address,
  return tick and manifest number; Gate address is not authored, so do not invent it.
  Add automatic unknown-item doctrine with compatible reserved Containment,
  Analysis queue and identified destination routing. Preserve the separate
  Receiving-only Material-cache route. Contextual Base Reset object / Mission
  Reset mission; correct adjacent-side door code actions and precise medical/
  terminal recovery blockers without weakening authored requirements.
  Preserve saves, manual controls, identity and storage/custody transactions.
  Verify with focused existing/offline tests; no live Editor restoration or
  campaign replay. User prefers PNG mockups; ask before future demos.
  Completed October30: object-card progress/location/status, destination controls,
  contextual reset and optional persisted routing doctrine implemented through
  existing storage/Analysis admission. Door code locality and precise medical/
  wreckage blockers updated. All runtime/presentation sources and adjusted
  existing UI walkthrough compile offline with zero errors (two pre-existing
  warnings). Focused offline C# checks12/12 and shared snapshot checks10/10 pass;
  includes full Warehouse/lab/Containment, save migration, return-time manifests,
  selected resource reset/deposit preservation, reverse door receipts, PER hints
  and independent manual queue intent. Targeted diff whitespace checks pass.
  No live Editor commands or screenshots; visual PlayMode verification remains
  for the next user playtest. Earlier diagnostics suite:6/9 passed;3 file-move
  checks denied by sandbox, so these are not counted as product regressions.
  Gate address remains unauthored: source mission ID is the explicit reference
  fallback; historical objects lacking a return receipt use recovery time. New
  references stamp return tick at extraction. Existing saves default the new
  doctrine off; enable it in Doctrine. Next: user load/playtest the approved
  screen and report any visual issue under the one-focused-screenshot limit.
  Contract and verified diagnosis: [object queue design](docs/inventory-object-queue-mockup.md).

- [ ] Finish Missing Operative interaction/loot coverage and current-game fixes.
  Consolidates the October 26 presentation and October 28 follow-through entries.
  Delivered: zoom/minimap, party actions, Office/Overseer dialogue and investigation
  paths, lab parallel work, additional cargo, once-only Material unpacking,
  Human coil-rifle Equipment Storage admission and warehouse art promotion.
  Existing cargo checks passed 24/24; Overseer graph traversal covered authored
  branches and Save/Load. Later fixes have their own evidence in the archive.
  Remaining gate: confirm every authored current-mission branch/loot adapter runs
  through actual controls with correct blockers, conserved outputs and valid
  Save/Load; close remaining adapters rather than repeating completed milestones.
  Preserve hidden Knowledge, physical identity, independent labs and saves.
  The latest inventory/playtest batch above limits verification to offline checks.
  Warehouse scope/evidence: [game handoff](docs/meshy-warehouse-game-handoff.md).

## Deferred work and acceptance gates

- [ ] **Last Transmission is paused by the user (October 29).** Three domain
  routes passed (diplomacy, log evidence, combat), including door entry, evacuees,
  log recovery and cross-mission Save/Load. UI/visual/actual-control completion
  remains unfinished WIP. Do not resume next-mission work until requested.
  Eventual gate: both missions playable in one campaign with mission selection,
  independent results and persistent personnel/inventory/saves.

- [x] Captives & Loot panel: newly authorized and implemented October31. Known
  people, loot and portable records show selected details, custody/location and
  status. Captured NPCs remain at their recorded source; no new transport economy.
  Actual-control/visual user acceptance is still pending, as recorded above.

- [ ] User standalone acceptance: complete and repeat the supported route, then
  relaunch/resume using the [playtest guide](docs/unity-playtest-guide.md).
  Automated release checks do not satisfy the user's own playthrough.

- [ ] Complete the full Offworld Supply Cache handoff scenario. Ordinary cache
  recovery and progressive capacity-blocked retry are implemented; full acceptance
  still includes authored special work/critical outcomes and configured Core policy,
  same-instance inspection/extraction and a single opened container. Do not invent
  missing probabilities, magnitudes or rules. See [cargo reconciliation](docs/shared-cargo-reconciliation.md).

- [ ] Complete the separate fixed Rock Formation scenario: physical obstruction
  Instance, authored mixed-duration graph, progressive outputs and transactional
  final removal. Preserve legacy eight-bubble work and later queued graphs during
  explicit migration; ordinary cell clearing does not satisfy this scenario.

- [ ] Character game prefab rebuild and focused appearance/equipment review remain
  pending under the user's Editor control. Prepared bindings do not establish
  verified live rendering; existing role-prefab fallback remains documented in
  [character bindings](docs/offworld-character-bindings.md).

- [ ] Accessory production fit/profile integration (saved personnel/NPC choices
  complete October30; reported ten-item fit pass complete; broader review pending).
  Helm-state follow-up Complete: user chose heads plus hair for portraits.
  Added optional shared helmetState (on/off; legacy defaults on) and bareHead
  counterpart, with personnel/NPC controls, validation and shared rendering.
  Portrait capture forces off on a copy and restores the equipped preview while
  retaining a saveable picture draft. Stored headgear/hair/colors remain intact.
  Shared model bindings author13 native equipped-head aliases to the purchased
  bare base;14 saved looks preload configurable counterparts and64 default on.
  This is a presentation substitution for legacy combined meshes, not removal
  of geometry from purchased sources or a gameplay equipment/custody transition.
  Preserved all pre-existing fields; exclusive writer lease, backup and idempotent
  preload. Updated four samples reviewed; Brett's cap/bob overlap is removed.
  Eight Node tests, four focused Unity checks and four PNG checks pass,0 failures;
  corrected the staging test's stale fixture to include its accessory catalog.
  Library build and402-file stage/freshness checks pass; model binding projection
  is current. No game Editor/campaign operations. Restored the user's Art Lab
  Play state after the brief compile/rebuild. Evidence: personnel-configuration/
  helmet-state/validation.json. Remaining before batch: female neck tint-mask
  cleanup and sample review; existing profile-picture assignments are untouched.
  Head/body alignment refinement Complete (October30): refined all16 new working
  heads using the unchanged native head/joint as reference. Per-head jaw/nose
  measurements yield bounded height/depth placement corrections without changing
  facial proportions; lower throats now follow the native surface instead of a
  vertical ring extrusion. Crown-height/depth changes propagate to accessories.
  The actual source opening is0 Head/1 Spine: the earlier0.3 Head assumption was
  an intermediate-neck weight, not the opening. Corrected all16 ring weights and
  audited them against evaluated native geometry (max position error0.001mm;
  weight error0). Bone transforms and source/purchased assets remain unchanged.
  Detailed four-head review uses front/side/three-quarter views, native/generated
  bodies, rest and25° downward pitch. Mean front-neck depth discrepancy across
  four defined sections improves from23–25mm to1.0–1.4mm (max after3.1mm); this is
  not a blanket collision guarantee. Rest/bent images reviewed. Four GLB/UV/rig
  roundtrips/head turns, mixed-body walk/rifle/conversation, accessory/personnel/
  NPC roundtrips and four PNG checks pass. Final shared meshes and472-file
  presentation projection are current. Measured four body and24 other-head
  geometries remain identical; canonical appearances/colors/pictures unchanged.
  Added focused reusable neck review/export tools, before archive and comparison.
  Restored Art Lab Play with the first new head; no game Editor/campaign work.
  Remaining scope: older female-pack neck artifacts and individual collar/accessory
  surface polish remain separate. Evidence: artwork/meshy-heads-2026-10-30/
  alignment/README.md, alignment-comparison.png and validation JSONs. Updated
  batch preparation, fitted exports, personnel library, guide, map and handoff.
  New16-head Meshy batch Complete (October30): preserved original GLB/reference,
  separated16 native heads with all88630 source vertices/162192 triangles, and
  exported individual native GLBs plus fitted/skinned GLB/FBX copies and masters.
  Uniform character-space fitting plus lower-neck-only edits use the unchanged
  23-bone reference and existing native open sleeve. A boundary audit caught and
  corrected initially closed caps; all16 now have measured open boundaries,
  normalized two-influence weights and sub-micrometer rest errors. No face/chin
  neck weighting or independent live rigs. Installed IDs10–25 Variant into the
  existing Head and personnel selectors (40 heads/18 bodies); rebuilt catalog
  counts from current authored part metadata instead of fixed42-part assumptions.
  Skin masks now use each actual source atlas; warm neck shadows remain eligible
  for skin tint. Original maps preserved, mild derived albedo and matte settings.
  Added112 accessory adapters (175 total for25 generated heads). Older nine-head
  verification explicitly scopes its own manifest, so this pack cannot break its
  expected counts. Four detailed cells1/4/9/16 pass native/rigged GLB geometry/UV/
  bone roundtrips, Blender head turns, mixed old/new body animation (walk/rifle/
  conversation), temporary personnel/NPC saves and four PNG checks;8 focused Node
  tests pass,0 failures. Reviewed four profile/angle cases and refreshed the four
  previous portrait samples after shared mask changes. Canonical appearance JSON,
  source colors/styles and existing/custom profile-picture assignments unchanged.
  472-file Save projection staged/freshness pass; no game Editor/campaign work.
  Source/package and game handoff documented; Art Lab Play restored with first
  new head ready to show. Existing accessory-shell clipping and old female-neck
  patches remain separate production polish; no blanket all-combinations claim.
  Evidence: artwork/meshy-heads-2026-10-30/README.md and validation JSONs;
  game-chat instructions: docs/meshy-heads-2026-10-30-handoff.md.
  Portrait sample pass Complete (October30); bulk replacement remains pending.
  Rendered four saved looks with a fixed25-degree camera, neutral charcoal
  background, existing two-light rig and head/shoulder framing with bun clearance.
  Personnel tool now uses that same preset via Capture standard portrait; normal
  orbit controls and the existing explicit Save flow remain unchanged. Four PNG
  dimension/nonblank checks pass,0 failures; reviewed the contact sheet. Canonical
  appearance JSON and assigned/custom/imported profile pictures are unchanged.
  Art Lab compiled successfully; user-entered Play state was preserved and the
  game Editor was not used. Initial samples retained headgear (superseded by
  the helm-off portrait policy above). Initial issues: cap/bob overlap and female neck
  skin shows tint-mask patches in close-up. No head/hair selections were silently
  replaced. Next: review the four samples and resolve those two quality issues
  before roster/NPC batch assignment. Evidence: portrait-review-contact.png,
  portrait-review.json and portrait-review-image-checks.json under
  artwork/head-accessory-art-lab/.
  Previous priority: fix ponytail/bun face-to-hair centering, swept/braid/bob/
  close-crop ear/scalp placement, rectangular/round bridge clearance, and short/
  full beard jaw placement using the supplied top/side/front screenshots. Pause
  portrait generation during that fit pass and unrelated headgear changes. Check these ten reported
  accessories on the shown native/generated heads; preserve colors, authored
  hair assignments, saved choices, source meshes and current profile pictures.
  Screenshot-pass completed: individual transform refinements for the10 reported
  pieces are installed in the session and personnel catalogs. Reviewed front,
  both sides and top on the screenshot-selected heads (40 diagnostic views);
  added a reproducible, isolated review command/contact-sheet composer. Final
  review validates10 selections and confirms canonical appearance JSON unchanged.
  Art Lab catalog/personnel builds and JavaScript syntax checks pass;402-file
  presentation stage/freshness checks pass (one owned library asset updated).
  Source geometry, original colors/styles, saved choices and pictures remain
  unchanged. No game Editor/campaign operations. Meshy's asymmetric cap edges,
  beard openings and equipped-native-head conflicts still limit perfect universal
  fits; do not call this a complete production fit across every combination.
  Next: review these targeted fits in the personnel tool before broader headgear
  cleanup or portrait generation. Evidence: reported-after-hair.png and
  reported-after-face.png in artwork/head-accessory-art-lab/.
  Earlier scope requests positioning refinements across all32 items, using transform
  changes where possible, followed by model-based profile-picture review. Also
  preload original portrait hairColor into shared hair/beard color and match
  original hairStyle to existing accessory models. Preserve other choices and
  source assets; flag unsupported/missing source styles instead of inventing.
  Keep four representative verification items per pack. Generate review portraits
  after fitting; do not overwrite custom/imported profile pictures automatically.
  Progress: exported actual Unity geometry read-only; prepared32 authored
  transform adjustments plus63 per-head/slot adaptations for the9 generated
  heads. Source meshes/UVs/textures remain untouched; nested fit transforms
  preserve distinct scalp/face pivots and existing head-bone offsets. Imported
  original hairStyle/hairColor for54 personnel under an exclusive writer lease;
  all other appearance fields and10 NPC overrides are preserved. Original eight
  styles map to purchased/generated counterparts; receding uses Meshy's closest
  close-cropped model (documented approximation). Defaults/reset use the same
  shared hairStyles mapping. Completed the same8 representative checks (four per
  pack), alternating native and generated heads; save/reload, removal and source
  data preservation pass. Reviewed all8 fit frames. Native painted scalp hair/
  sideburns now receive the chosen color on owned materials; source textures stay
  intact. Headset boom angle was refined after visual review. Original mesh data
  remains unchanged. Source hair import verifies54 exact style/color matches,
  preserved other fields/10 NPCs and idempotency.402-file game presentation
  projection/freshness checks pass; staged shared runtime compiles offline.
  Generated4 model-based portrait previews using saved looks and original hair
  colors; existing profile pictures remain unchanged. Review revealed an original
  head with a built-in cap overlapping its assigned bob. User was asked whether
  portraits should use bare heads/authored hair or retain equipment; pending
  response before any bulk picture replacement. Added an explicit plain-native-
  head option without changing saved head choices automatically. Known shell/
  strap defects and detached microphone remain deeper geometry work, not small
  positional corrections. Guides/map updated; no game Editor/campaign operation.
  Both packs and the lab-only Head/Colors experiment are complete, with the
  requested eight representative checks. Scalp/eyewear/jaw/strap/visor fit, detached
  microphone repair and reviewed production fits remain outside that completion.
  Saved-choice presentation dependencies are now staged. See [hair/accessories](docs/meshy-head-accessories-handoff.md),
  [headgear](docs/meshy-headgear-handoff.md) and [lab integration](artwork/head-accessory-art-lab/README.md).
  Current continuation: add optional saved accessory slots and hair/beard color
  to the existing shared appearance schema, personnel/NPC controls, preview and
  Save/projection flow. Preserve existing records and source colors; no automatic
  assignment. Persist None/removal, validate IDs against their slots, preserve
  mission-scoped NPC identity and stale-write protection. Reuse shared runtime
  application so saved choices render after projection; keep candidate-fit labels.
  Preserve the four-representative-items-per-pack verification limit. No game
  campaign operations or game Editor use are included; stage only the presentation
  dependencies needed by the existing Save flow. Fit cleanup remains separate.
  Review found a preset-switching defect in the completed recolor controls:
  subsequent preset clicks changed the field but skipped renderer updates when
  recoloring was already enabled. Fixed the button path to call SetHairColor
  immediately; offline compilation passed. Restarted only the independent Art
  Lab and resolved its startup compile dialog through the computer-use skill.
  Delivered seven optional slot IDs plus hairColor in the shared schema/CharacterLook,
  personnel/NPC selectors, slot validation and shared rigid Head-bone application.
  Save/Reload/None/removal use the existing concurrency-safe store and projection;
  no automatic assignments or canonical-record writes during verification.
  Focused checks pass8/8 (four per pack): saved/reloaded personnel/NPC choices,
  preview renderers, hair property blocks, per-slot removal and unrelated-record
  preservation. Reviewed saved ponytail/glasses portrait; existing fit limitations
  remain. Five Node checks pass;398-file staging/freshness check passes; staged
  CharacterArt runtime compiles offline against Unity. No game Editor, campaign
  replay or broad combination suite. Moved hair shader into the shared runtime
  folder preserving its GUID. Updated map/guides; personnel tool left open in
  Edit mode. Remaining work is fit cleanup/review, not saved-choice implementation.

## Roadmap dependencies and unresolved authoring

- Wider base/technology/campaign gates remain in the [migration plan](docs/unity-migration-plan.md).
  Human Technology-II Workshop tooling acquisition/installation and a numeric
  interruption-reset window still need authored contracts. Sticky work currently
  freezes/resumes; do not discard progress using an invented reset window.
- Workshop/reverse engineering and Discovery -> Hypothesis -> Thesis -> Research
  -> Theory/Pattern -> fabrication remain future migration work. Offworld fixes
  take priority; recovering an object never grants its Theory or alien Pattern.
- Mission Author semantic Draft Finalizer, objective/effect bindings, dependency
  closure and generic Profession-method derivation remain unresolved. Exporting
  a Draft does not make it playable. See the [authoring README](demos/mission-authoring-simulator/README.md).
- Earlier 2D sprite/room-kit studies are historical, not the active Unity work
  order. Their pending visual reviews/ingestion work remain in the archive and
  linked subsystem plans; they were not silently marked complete.

## Current constraints and status corrections

- Preserve the user's live Editor/campaign control and real save files. Old
  tick-specific backup/restore instructions are historical; establish current
  state before any separately authorized live work.
- Passive recovery and automatic return-to-base Tool refill supersede the old
  proposed paid treatment/replenishment Recipes. Do not resume that rejected work.
- Repository checkpoint commit 7966de9 is recorded. Local branch and origin-tracking
  refs both point to c0a5e36, which includes that checkpoint; the old pending-push
  entry is stale. No push or network verification was performed during cleanup.

## Documentation cleanup — October 30

- [x] Cleanup (Complete): archive completed/repeated checkpoints; retain active
  criteria, deferred work and unresolved authoring; consolidate AGENTS.md without
  changing architectural boundaries. Validate links and scoped whitespace before
  marking this documentation batch complete.
- Completed: preserved the prior tracker in the dated archive with relative
  Markdown links rebased; consolidated overlapping mission tasks and removed
  obsolete live-session instructions from the current view. AGENTS.md retains
  task tracking and architectural rules while removing repeated examples,
  fixture walkthroughs and the old two-migration-steps batch quota. Updated the
  repository map's tracker navigation. No implementation, save or Editor changes.
- Validation: all local links in AGENTS.md and CURRENT_TASK.md resolve; scoped
  `git diff --check` passes. Confirmed checkpoint ancestry against local
  origin-tracking history. No runtime tests were needed for documentation edits.
- Next action: resume the approved inventory/object queue and playtest fixes,
  using offline verification; Last Transmission remains paused.
