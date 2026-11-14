# Secure captives and first base follow-up

The supplied yard screenshot AB308FDA.0166 exposed an authoring gap: only the
Overseer had a restraint Recipe. Six additional explicit instances of the existing
`recipe_restrain_prisoner` now cover both yard guards, both Security guards,
Reynolds and the Holding guard. No runtime-generated Recipes or new professions,
Services, combat states or yields were introduced.

Secure appears only for DOWN or SURRENDERED targets and uses the existing Soldier
I / SOT1 / one charge / three-minute contract. Each person gets their own numbered
target and Secure hex. Completion sets CAPTURED once, removes that action and
shows the person in Captives & Loot at the source location. This batch does not
add prisoner hauling, SGC admission or recruitment. The exact prior mission
projection is pinned so existing mission saves retain damage, dialogue, loot,
clock and completed work while gaining the newly authored actions.

Hidden Store Inspect already records the concealed weapon and grants
`hidden-store-item-identified`, enabling the Overseer reply about his hidden stock.
The authored outcome warns that mentioning it can raise suspicion. Inspection
does not collect the crate or identify its advanced technology; Mark for extraction
and base Analysis remain separate. This rule was preserved.

The user's supplied AB308FDA.0185 image confirms the loot list, highlighted row
and corresponding selected-object details render correctly. This supersedes the
earlier capture attempts that returned unrelated Base views. No new image was
captured for this batch.

At the user's direction, Last Transmission remains paused and the next wave moves
to base work. Its first slice fixes three existing usability gaps:

- The shared stock header stretches to its available width and fits each label,
  instead of clipping Rations behind a fixed 610-pixel scrolling content area.
- Finished salvage awaiting output capacity reports Waiting, so Operations counts
  it and includes it in Blocked. Completed work and physical input remain retained.
- Consumed salvage cannot offer a stale Follow to Incoming action. Other routed
  cargo keeps its existing follow behavior.

## Files and verification

Authoring/projection: `demos/shared/data/offworld/missing-operative-001.finalized.json`,
`unity/tools/bootstrap-snapshot.mjs`, the new
`unity/tools/fixtures/mission-before-general-restraint.json`, generated bootstrap
and authored-flow diagrams. Readers/save compatibility: `BootstrapReader.cs`,
`CampaignSaveCodec.cs`. Presentation: `MissionRoomActions.cs`,
`MissionPartyDock.cs`, `ResourceHeader.cs`, `CargoPanel.cs`. Workshop status:
`Domain/WorkshopSalvage.cs`.

Focused offline C# checks pass11/11: two new restraint checks, both complete loot
routes, three salvage cases, Security context, both checkpoint variants and purge.
Shared checks pass31/31, including new DOWN/SURRENDERED coverage for every combatant.
Runtime compilation and snapshot freshness pass. The exact yard debug-state save
round-trips in memory at tick19877 with its original bytes unchanged. Presentation
and extended actual-control walkthrough source compile; they are not executed in
the live Editor. The new walkthrough source checks two separate Secure hexes,
target identity, one capture and selected captive details without taking a picture.

Remaining acceptance: user plays the updated actions and responsive base header.
No Editor restore/reset, live commands, real-save writes or screenshots occurred.
The wider base wave remains open: remaining special cache outcomes and the fixed
Rock Formation scenario still need their missing authored graphs/parameters;
ordinary resource recovery and this UI slice do not satisfy those contracts.
