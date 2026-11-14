# Mission party action dock — October27

Actual Bootstrap Play captures of the implemented UI:

- [Hover](hover.png): numbered map subjects, room0, room-name-first legend,
  actor-colored party actions and description/requirements below the party.
- [Confirm/Abort](confirm-abort.png): Analyze is replaced in place by the check
  and X. Selecting the action reserves the existing sticky Actor/Tool and spends
  no time; confirmation completes the existing work transaction.

The lab was reached from normal Load and Reset mission using the saved SG team.
No campaign-position backup or persistent save write was used. Final cleanup
reopened Bootstrap in Edit mode, verified ordinary Play/Stop/restart and left
ordinary Play at the briefing after normal Load/Reset, with zero test controllers.

Validation:9 PlayMode checks passed (party interactions2, spatial/cargo5, full
rescue1, lab-device route1), plus5 resource-processing EditMode checks. Coverage
includes raycasts/hover, shared references, actor colors, blocked actions,
scrolled confirmation position, abort without expenditure, pending Save/Load,
dialogue/movement, aim/Down, extraction, same-instance custody, selected-Actor
cache inspection and resource deposit continuity. Snapshot freshness and focused
whitespace checks passed.

These captures use existing game assets and authored actions. Room0 currently
exposes the authored parallel search where present; the mockup's illustrative
Scout inspection does not introduce a new Recipe. Reference numbers identify
visible subjects within the room and do not replace persistent instance IDs.
