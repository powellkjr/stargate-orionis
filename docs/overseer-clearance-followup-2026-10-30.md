# Overseer clearance and cargo details — October 30, 2026

Implemented from supplied screenshots04A76427.0297 and the highlighted cargo pane.
No live Editor commands, capture, restore, save load or mission reset were used.

- Specialist response hexes have a gold border/badge, profession icon and tier
  caption; ordinary responses retain their existing style and full hover text.
- Normal cargo selection once again creates its scrollable detail viewport.
  The data, planned destination and status describe the highlighted instance.
- Automatic admission and unknown-item Analysis routing default on. Explicit
  saved false preferences remain false; the missing legacy Analysis flag now
  takes the default. Capacity and fallback-storage rules remain unchanged.
- The three assigned status objectives activate with the Overseer's actual code
  handoff. Holding reveals the existing medical task on entry; stabilization or
  verified containment completes it. Hidden-store inspection has an authored
  visible outcome instead of only updating hidden work/Knowledge.
- The guard answers who ordered restrictions. Reporting the missing doctor gets
  a spoken acknowledgement before the Processing question. After the three
  findings and the status conversation, a maintained cover leads to clearance
  and a party Gate pass, rather than another instruction to repeat the checks.
- The pass is a mission-authored portable record, granted through the existing
  party-storage concept and handed to the operative through a conversation reply.
  It authorizes social passage through Holding and the yard; active hostiles,
  patient safety and the existing secure-route checks still apply. Repeat contact
  after authorization avoids the unauthorized-contact suspicion effect. Other
  repeated unauthorized contact keeps the existing suspicion behavior.
- Completion uses the patrol-assignment option requested by the user. No payment
  amount or new economic reward was invented. Exact dialogue wording is provisional.

The shared dialogue runtime now supports authored portable-record grants,
Knowledge-qualified NPC branch cases, and suppressing opening effects after an
explicit Knowledge fact. Unity projects the same contracts; record custody is
reconstructed from real dialogue/work receipts, including handovers.

Files: authored missing-operative fixture and shared dialogue runtime; Unity
snapshot exporter/offworld condition projection; DialogueRules, MissionTravel,
MissionFieldWorkflows, BaseWork; CargoPanel/MissionPartyDock; corresponding
Infrastructure readers/save codec; existing OfficeDialogue/RecoveredCargo and
shared Overseer-flow tests. The exact previous mission is pinned in
`unity/tools/fixtures/mission-before-overseer-clearance.json`. Additive migration
preserves history, adds the new record/task, and removes early legacy assignment
activation only while the new authored reveal condition is unsatisfied. Older
specialist receipts can traverse a newly inserted pure acknowledgement without
changing the speaker's historical eligibility or admitting changed reply content.

Validation: focused C# regression31/31; shared Node26/26. Final follow-up checks7/7 pass, covering
retimed early-save objectives, latest specialist receipts and authorized repeat
contact. Runtime and presentation compile offline with zero errors; presentation
has the two existing harness/unused-field warnings. Bootstrap snapshot regenerated
and freshness verified. Existing UI walkthroughs compile; live PlayMode/visual
verification remains for the user's playtest.


## Follow-up from5757B002.0038/.0206

Specialist reply hexes now retain the Unit-colored border (red for the Soldier)
and use gold only for the inner fill. The existing specialist icon/tier/badge
remains. This corrects the earlier gold-border implementation.

Security follow-ups honor their authored combat-state context before appearing:
Question requires DOWN; Negotiate/Intimidate require their authored ACTIVE state.
This is generic presentation visibility from existing Recipe predicates; it does
not change those requirements or hide ordinary Knowledge/Tool preparation hints.

Talk and Respond now require the NPC to remain in the current room and not be
evacuated/unavailable. A conversation already open in an older save gets a Close
conversation action on room0; the departed NPC's speech and replies disappear.
Closing does not execute dialogue effects, rewind evacuation, add receipts or
spend time. Both map-card and alternative dialogue views use the same check.
Shared dialogue replies likewise reject a departed speaker and allow clean exit.

The immutable screenshot record5757B002.0206 confirms the exact failure: current
conversation=dialogue-operative/operative-contact while operative-01 is AT_GATE
in stage-gate-yard. It was inspected from the diagnostic file offline. The live
Editor/mission was never queried or changed for this follow-up.

Hidden-store Inspect already sets the target's inspected state, records
hidden-store-item-identified, displays the authored concealed-weapon finding and
unlocks the sensitive Overseer reply. It does not collect the weapon; that reply
raises his suspicion. No new canonical data, reward or inspection rule was added.

Changed files: MissionPartyDock, MissionRoomActions, MissionMapView,
MissionTravelPanel, MissionDialogueView; DialogueRules/MissionTravel and
MissionFieldWorkflows; shared dialogue.mjs; existing OfficeDialogueTests,
MissionRescueTests and overseer-flow.test.mjs. Bootstrap was regenerated for source
freshness; the authored mission projection is unchanged, so no new mission
fingerprint migration is needed.

Validation for this follow-up: focused C#33/33 and shared Node27/27 pass;
runtime/presentation compile with zero errors/two existing presentation warnings.
The exact5757B002.0206 diagnostic closes and round-trips in memory while keeping
subjects, evacuation, history, tick and original file bytes unchanged. Snapshot
freshness and targeted whitespace checks pass. The prior mission pin is now also
listed among snapshot provenance inputs. No live API calls, Editor operations,
restore/reset, save load or screenshots were performed. Visual playtest remains
with the user; an already-open departed conversation now has Close conversation.
