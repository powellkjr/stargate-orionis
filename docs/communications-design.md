# Stargate Orionis: Communications Design Handoff

**Status:** Design recorded November 27. Implementation is deferred.
**Recorded:** November 27, 2026

**Repository context checked:** `powellkjr/stargate-orionis`, branch `codex/verified-checkpoint-2026-11-14`.

## Purpose

Communications is the SGC's single listening and opportunity-selection room. The world, particularly persistent Haven states and events, creates legitimate needs. Those needs can support trade offers, recruitment, diplomatic activity, bounties, and Offworld missions. Communications chooses which eligible leads to surface according to installed monitoring Cores. It does **not** manufacture Haven problems simply to fill an interface.

The key player choice is **which frequencies and opportunity types to listen to with limited slots**. More monitoring channels broaden coverage, but overlapping channels do not create duplicate opportunities.

## 1. Approved room architecture

- **Exactly one Communications room per base (1/1).** It belongs to Command.
- **One Focus slot:** contains a Transceiver. Transceiver power/capability controls communications reach and the sources that can be contacted. A stronger Transceiver was originally important for obtaining more/better trade options; preserve that behavior.
- **Support slots:** **four initially**, expanded via **vertical progression**, with **six as the planned upper configuration** discussed in this design. Specific progression steps, prerequisites, and install rules still need confirmation from the room/Core architecture.
- **Construction Tier is distinct from vertical progression.** An earlier description suggested CT would increase range; later clarification emphasized **Transceiver power** as the operative range control. Do not implement an independent CT range bonus without reconciliation. Construction Tier may gate which Transceiver can be installed, but the exact gating is unresolved.
- Support slots receive **listening / filtering Cores**, not separate trade, mission, bounty, diplomatic, or recruiting rooms.
- Communications is intentionally a finite, shared communications capability. The goal is to **choose priorities, not receive everything at once**.
- **Equal channel allocation.** Each installed channel gets an equal chance to monitor its eligible network/source during a communications sweep; this does not guarantee equal counts of leads.
- Installing two overlapping Cores, including two trade-focused Cores, does **not** double the number of underlying trade offers or mission opportunities. All opportunities have persistent identities and are deduplicated.

### Core concepts

The **Focus Transceiver** governs overall receiving capability/range. The **Support Core** determines which frequency/network and which *kinds of eligible offers* receive attention.

Examples discussed:
- `Routine Trade` favors ordinary trade offers.
- `Routine Missions` favors lower-demand assignments for junior SG teams.
- `Recruitment` monitors personnel opportunities.
- `Bounty Hunting` monitors appropriate bounty/security contracts.
- A **Faction Core** listens to that faction's network and may surface **trade, bounty, recruitment, diplomacy and missions** from the same network. It is not restricted to one mission category.

The exact canonical Core list, tier numbers, compatibility, Recipe IDs and catalog IDs have **not** been established by this discussion. Prior discussions referenced Open, Supply Trade, Material Trade, Diplomatic, Faction, Encryption/Decryption and a Focus Transceiver; reconcile original authoring sources before converting these concepts into item/Core definitions.

**Design change:** Do **not** implement a separate Distribution Core to weight all channels. The player expresses preferences through the Support Core itself (e.g., Routine Trade or Routine Missions). This supersedes the short-lived proposal for Routine/Balanced/Challenging distribution components inside a Transceiver.

## 2. Haven state is the source of opportunities

Approved conceptual pipeline:

1. **Persistent Haven / campaign Reality:** Haven identity, faction affiliation, goals, residents/NPCs, population, resources, threats, relationships, projects and events.
2. **Haven needs:** actual conditions and active goals create actionable needs. The need persists separately from a UI lead.
3. **Opportunities:** legitimate responses to needs, tagged by activity, difficulty/suitability, origin, faction/channel and other relevant criteria. A need can produce several different opportunities; not all opportunities must be missions.
4. **Communications:** evaluates reachability, eligibility and installed channel filters; ranks and selects the most interesting valid leads rather than blindly surfacing every candidate.
5. **Player-facing carousels:** show selected leads. Accepted mission opportunities go to assignment/preparation and Mission Author, while trade and recruiting opportunities remain owned by their respective fulfillment systems.
6. **Result propagation:** accepted/completed/expired opportunities update their own state; validated campaign results can change the underlying Haven conditions and future needs.

**Reality first:** A Haven's existing state and goals must justify an opportunity. The processor may improve presentation, choose sensible variety, and prioritize relevant options, but must not alter hidden Reality to make an exciting lead. A mission's requester and destination can be **different Havens** (e.g., one Haven requests retrieval of stolen goods from a hostile Haven).

**Coherence requirement:** Grouping the backlog by Haven should show leads consistent with that Haven's history, current goals and circumstances. Resolve one underlying need or event through persistent IDs, even if multiple Cores or Havens refer to it; do not duplicate it every sweep.

**Separation:**
- Haven Need = simulated condition or goal-driven demand.
- Opportunity = candidate trade, recruitment, mission, etc., linked to the need.
- Communications Lead = surfaced, player-visible view of the opportunity.
- Playable Mission = Mission Author's executable content built from a selected mission opportunity and existing world truths.

Do not construct a complete Offworld map for every unaccepted lead unless a later implementation requires it. The pre-acceptance opportunity must nevertheless be truthful and informative enough to present.

## 3. Hourly communications processing

- **Sweep approximately once per campaign hour** (game-time clock, not wall time).
- Conceptually SGC contacts / listens to Havens on its **known and reachable** communications network, respecting actual endpoint/connectivity/knowledge constraints.
- **An hourly sweep is an evaluation, not a guaranteed mission drop.** If there are no new or legitimately updated opportunities, the carousel does not gain a lead.
- Fewer reachable/known Havens will generally produce fewer eligible leads. Avoid synthetic mission generation merely to fill slots.
- Installed Support Cores filter opportunity tags and networks. Multiple channels can see the same opportunity, but it remains **one persistent record**.
- Rank eligible leads for interest, urgency, variety, Core match and reasonable team suitability, without hiding legitimate campaign developments or claiming unsupported knowledge.
- Existing leads must not be rerolled, cloned or have expiration reset by an hourly check.
- Major authored story communications should not be accidentally suppressed by an irrelevant Core configuration. The exact baseline/story delivery policy remains to be formally authored.

**Unresolved:** concrete number of new leads per hour, per-channel carousel capacity, processing cost, Transceiver range calculation, and whether channel selection draws from a shared per-hour budget or independent candidate review. None should be inferred from the older room placeholder or the earlier mistaken 4/5/6 *leads-per-channel* proposal.

## 4. Communications interface

- A **top-bar Communications icon** indicates that new leads are ready for the player's attention. Selecting it opens the Communications interface.
- Clicking the **Communications room** opens the same interface. They share one data source, not separate inboxes.
- Mission opportunities are presented in **Fallout Shelter-like mission carousels**, **one carousel per installed Support Channel**.
- Lead cards use the previously discussed source/color, activity icon and tier/border visual cues where appropriate. Details must not reveal hidden information the SGC has not earned.
- A mission detail shows, as supported by known information: **Situation, Available Intelligence, Assignment, and available actions**.
- **Accept:** move a mission opportunity into accepted assignments, managed through Mission Control in the Ready Room interface. Acceptance must not automatically complete or deploy it.
- **Defer:** move an opportunity to a **Backlog** tab; this is not rejection. The backlog may be viewed across channels and **grouped/sorted by Haven**.
- Moving a lead to Backlog frees its Available-carousel position. It **does not** reset or pause the expiration deadline.
- Leads from overlapping channels must not have separate acceptance, defer, expiration or completion identities.
- Appropriate UI status counts should distinguish new, available, deferred and accepted leads; exact notification semantics remain to be designed.

### Expiration

- Generated / routine opportunities **may expire** based on their original authored conditions, whether Available or Deferred.
- **Story missions normally do not expire**, allowing long-term deferral; explicitly time-sensitive story situations can have authored deadlines.
- Deadlines advance with the **campaign clock**, not real-world time.
- Do not silently delete the underlying Haven's problem when a lead expires. Expiration marks the opportunity no longer actionable and applies **only authored** consequences or transitions.
- Accepted missions should not automatically freeze a world deadline; exact deadlines may apply to acceptance, deployment, arrival or completion depending on authored semantics. The final deadline contract remains open.
- Persist status, identity, origin, creation time and expiration, and preserve these through save/load.

## 5. Ready Rooms and assignment interface

**No separate physical Logistics or Mission Control room is needed.** A room with no staff, Cores, progression or other meaningful function is not useful.

Clicking any SG Team Ready Room opens a shared, three-tab interface:

1. **This Team:** defaults to the permanent SG team housed in the clicked room. Manage members, inspect readiness, equipment and condition.
2. **All Teams:** inspect all permanent SG teams, their home Ready Rooms and deployment/availability.
3. **Mission Control:** shared/global assignment board for **accepted** missions, SG-team selection and deployment preparation.

Mission Control is an **interface over campaign records**, not an independent room or a record owned by the selected Ready Room. It joins accepted mission opportunities with existing persistent SG teams. Accepting a mission does not immediately require a team assignment.

Support multiple SG teams pursuing different assignments. Whether unattended/offscreen teams can automatically execute missions is **not yet agreed**, and should not be presumed.

Gate Operations remains responsible for dialing/deployment mechanics rather than Communications or Mission Control impersonating the Stargate system.

## 6. Distinguish activity types without multiplying rooms

The same Communications infrastructure can surface **trade offers, recruitment, diplomatic opportunities, bounty contracts and Offworld missions**. This is one listening system, but **not** a single transaction engine.

- Trade system owns offers, quantities, prices, fulfillment and trade consequences.
- Recruitment system owns candidate/personnel records and onboarding results.
- Mission system owns accepted assignments, finalization, objective execution and verified outcomes.
- Communications owns monitoring/filtering, presentation and the lead/backlog lifecycle.
- Haven/campaign simulation owns the changing world circumstances that justify all of them.

A Faction Core can cover several activity types within one faction network. A Routine Trade Core can search eligible trading networks for routine opportunities. Cross-channel matches point to the same underlying opportunity.

## 7. First content milestone proposed after Communications discussion

The [Act 2 Haven simulator slice handoff](world-map/act2-haven-simulator-slice-handoff.md)
describes the proposed standalone simulation and the opportunity feed it would
provide to Communications.

Before final implementation of the Haven-to-Communications-to-Mission pipeline, author **five persistent, active Havens**, each with identity, several named NPCs and backstories, goals, relationships, starting conditions and needs:

1. One **Scion** Haven.
2. One **CLP** Haven.
3. One **Concord** Haven.
4. One **Independent** Haven.
5. One **hostile/bandit/fence** Haven, suitable for stolen-goods recovery, rescues, sabotage, destroy/capture/leadership-target scenarios when justified by its state.

The hostile Haven should be a real persistent settlement with leadership, resources, residents and consequences, **not** a generic combat-spawning location. The five Havens should be interconnected so, for example, the CLP Haven's stolen cargo creates a need that points to a physical object at the hostile Haven. This prevents inventing a thriving crime ring at every peaceful Haven merely to produce combat missions.

These are proposed starting roles; specific Haven names, NPCs, factions' internal politics, backstories, state transitions, and exact needs remain to be authored. The first five establish an **offline authoring schema** that can scale to more Havens without manufacturing arbitrary crises during play.

## 8. Repository alignment and known gaps

Checked on `codex/verified-checkpoint-2026-11-14`:

- `demos/shared/data/rooms.json` and `demos/shared/data/rooms_schema.json` include a **provisional** Communications room with **two generic Core places**, staff progression 2/3/4 and **no implemented mission-acquisition Core definitions**. Treat the two-slot count as superseded **for this design**; do not silently rewrite existing save data or runtime without a migration plan.
- `docs/simulator-decisions.md` explicitly says Communications acquisition Cores, input/output Recipes, selection and timing had not been authored there. The decisions in this handoff describe intended behavior, **not executable content**.
- `demos/world-map-simulator/havens.mjs` currently uses representative strategic resource balances. It explicitly says it is **not** a live hourly economy or production simulation.
- `docs/world-map/havens-population-resources-trade.md` establishes existing population, capacity and trade context. Respect its authority.
- `docs/theory/professions/specializations-and-haven-decisions.md` lists Haven identity, leaders, relationships, factions and governance as still needing authoring. Reuse established faction canon: Scions, CLP, Concord; Moy'na is a species, not a fourth faction.
- Mission Author currently distinguishes semantic drafts from executable finalized missions. The Communications handoff does not authorize Communications to finalize unsupported mission content or invent undiscovered facts.

## 9. Decisions to settle later

1. Exact **4-to-6 Support Channel** progression path and construction/installation prerequisites.
2. The original Focus Transceiver / Support Core catalog, Core tiers, Recipe bindings and power demands.
3. The precise Transceiver power/range relationship and how Construction Tier permits higher-power equipment, if at all.
4. Opportunity tagging schema, need lifecycle, faction-network access and identity/deduplication rules.
5. Definition of a communications sweep's actual capacity, opportunity ranking and refresh policy when no relevant Haven changes.
6. Carousel limits, card status/notification semantics and how trade/recruitment leads appear alongside mission leads.
7. Expiration-trigger conditions and authored consequences, including deadlines on accepted assignments.
8. Exact implementation of global Mission Control tab, multi-team assignment and any parallel/offscreen execution.
9. Five-Haven state schema, persistent NPC identity, inter-Haven relationships, and first batch of valid needs/opportunities.

## Non-goals and rejected approaches

- Do **not** create separate physical trade, mission, recruiting, diplomacy, bounty and Mission Control rooms solely to organize menus.
- Do **not** generate arbitrary missions inside Communications or guarantee a mission every sweep.
- Do **not** double an opportunity when overlapping channels both detect it.
- Do **not** treat construction-tier 4/5/6 as guaranteed leads per channel; that was corrected in discussion.
- Do **not** install a separate Routine/Balanced/Challenging distribution module globally; focus directly through the selected Support Cores.
- Do **not** let the Communications presentation change the underlying Haven Reality or expose private world facts.
- Do **not** treat the provisional two-Core room schema as authoritative over this newly agreed design without explicitly resolving implementation and migration impacts.

---

**Proposed first milestone once implementation is authorized:** Author the five Haven fixtures and their named NPCs, define how Haven needs produce tagged opportunities, then demonstrate one Communications sweep selecting leads from those needs.

Related design and implementation records:

- [Simulator decisions](simulator-decisions.md#communications-and-strategic-map--deferred-implementation)
- [Haven population, resources, and trade](world-map/havens-population-resources-trade.md)
- [Haven and faction authoring checklist](theory/professions/specializations-and-haven-decisions.md)
- [Current Ready Room implementation](unity-ready-room-plan.md)
