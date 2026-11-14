# Screenshot debug state

With Debug on, the top-left strip shows a code such as `DBG A1B2C3D4.0012`,
the Base/Mission screen, tick, mission, current Stage/conversation/work and last
spoken response. The other debug/save/load/reset controls occupy the same top row.

Each code identifies an immutable JSON record in the game's
`Application.persistentDataPath/debug-states/` directory. Click the strip to copy
the exact record path. Share the visible code with a screenshot so the matching
local record can be inspected. Debug off disables this strip and its recording.

The record includes the complete campaign save projection: physical equipment,
cargo, NPC state, visits, Knowledge, conversation receipts, completed/ongoing work,
combat and mission results. Its presentation section records the screen/subpanel,
selection, team-details state, pause/speed, resolution, assembly identity, camera
settings, pending action/Actor/Stage and selected response. The saved mission
reference ledger retains what the numbered map targets referred to.

Changed snapshots link to their preceding code; unchanged state reuses its code.
Records are sampled while Debug is visible, including between gameplay commands.
They are diagnostic files separate from the regular campaign save and never load,
reset, advance or alter the campaign. Loading a campaign is recorded as a new
snapshot in the current diagnostic chain; historical receipts stay as recorded.

`CampaignDebugTraceTests` covers deduplication, immutable linked records,
recovering dialogue/route/pending work and isolation from the campaign save file.

The common status row places stocks on the left, screen-specific commands in the
middle and the Base/Mission toggle plus time/Gate controls on the right. Operations
and Doctrine are Base commands; Team & equipment is a Mission command. Captives &
Loot opens the known mission people/cargo/record manifest, including custody and
handover status. Party Tool labels show `T<tier> <charges>/9`.
