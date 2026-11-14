# Mission and cargo interaction follow-up — October30

Implemented from the user's017EC361 screenshots. No live Editor operation,
mission reset, save restoration or screenshot capture was performed.

## Mission

- The passive MEDIC I / PER6 symptom observation remains authored. The existing
  MEDIC II hands-on isolation/sample verification can establish that same finding
  without requiring it first. Patient stabilization and sample collection remain
  prerequisites; this resolves the PER5 party's circular progression blocker.
- Talking to the Overseer activates three status objectives. Processing completes
  on processing-fault-known, Containment on contamination-contained, and Lab on
  mcguffin-answer-lab-status. Existing evidence can satisfy an assigned objective;
  these tasks request status, not additional invented repair or research work.
- Sending the operative to the Gate completes the extract-operative objective.
  Actual party extraction still requires the existing secure route and Gate rules.
- Number3 is a security terminal, not a door. Its action description and target
  legend identify the terminal and lock state. Resolved access alternatives hide;
  quiet code entry does not provoke combat. Questioning grants the existing
  terminal-code Knowledge and displays the authored outcome in the action panel.
- Hacking/destroying the terminal records tampering. Its authored office Incident
  activation predicate starts the existing Overseer combat. Attempted entry into
  the hidden safe triggers the same encounter before movement while its defender
  can still fight; defeating him permits entry without retriggering. Predicates
  use existing instance state and Stage visitCount; no new canonical technology
  or profession rule was added. The shared simulator follows the same rule.

## Cargo

- Removed all destination radios from inventory cards and the retention switch.
  Existing validated Send buttons below selected-object data control storage.
  Equipment admission still requires established identity and intact condition.
  Workshop remains a disabled right-side placeholder.
- Removed Receiving-admission buttons. Auto admit recovered cargo is a separate,
  persisted doctrine, defaulting on for saves without the new preference. It
  respects capacity; automatic Analysis routing remains independently optional.
- Sending known equipment to Warehouse updates its destination preference, so
  automatic routing does not immediately send it back to Equipment Storage.
- Fixed object-title insets that clipped names on the shorter cards. Progress
  remains on each object; stored objects remain at the bottom.

## Persistence and checks

The exact prior mission and combat projections are pinned in
unity/tools/fixtures/mission-before-status-tasks.json and
combat-before-status-tasks.json. Exact historical objective key sets validate
before additive migration. Current receipts and original archived results are
preserved; missing historical status-task results are not fabricated.

Focused C# checks cover27 cases, including new combat, quiet-code entry, PER5
manual work, objectives, admission separation, migration and six prior-save
catalog/version-bound checks. Shared Node checks
pass24/24. The recorded017EC361.0463 state loads and round-trips at tick20201 with
10 persistent cargo instances and5 objectives; original record bytes remain
unchanged. Consumed cargo is retained in domain history even when hidden in the
inventory. Runtime and presentation plus updated UI walkthroughs compile offline;
PlayMode walkthroughs were not run against the user's live Editor.

Existing rescue-test expectations now honor the authored Tool-refill and base
healing policy rather than assuming depleted Tools/frozen health after return.
Shared interaction tests also exposed three existing personnel-panel defects:
invalid escaping, an import of a private catalog, and appending to a const string.
Those local defects were corrected without replacing the accessory UI work.
