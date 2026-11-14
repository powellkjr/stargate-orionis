# Game 3D presentation — October28

Actual game-render evidence from the existing Bootstrap and focused temporary-save
walkthroughs. No campaign-position backup or persistent campaign save write.

- [Base game UI](base-game.png) and [base camera](base-map.png): physical room
  centers anchor labels; selected Meshy gate, bed, tables and benches render with
  the native wall/CT scheme through a URP camera.
- [Office game UI](office-game.png) and [Office camera](office-map.png): authored
  Overseer entry dialogue, party responses, complete indoor wall mappings, native
  Unit/NPC meshes and 3D object placeholders. Actors share the map camera.
- [Mission Gate UI](mission-gate-game.png) and [Gate camera](mission-gate-map.png):
  one selected gate and four native party models at the current Stage, including
  after several committed moves between render frames.
- [Last Transmission Gate art preview](last-transmission-relay-gate-clearing-map.png)
  and [shelter art preview](last-transmission-relay-maintenance-shelter-map.png):
  game renderer and prepared prefabs against those authored Stage footprints.
  These are explicit art-adapter previews. They do not claim a playable second
  mission, reveal that shelter in an active campaign, or port its mission logic.

Default art choices are concept01 and military furniture. Provisional placement
fits use original proportions and uniform downscaling within a footprint; the
gate-yard display footprint especially requires a smaller gate than its native
6m width. This is presentation scale, not new physical/gameplay geometry. Gates
retain neutral gray because the source has no textures. The cleaned concept06
is available as an alternative; all eighteen imported references validate.

See [implementation and limitations](../../docs/game-3d-presentation.md) and
[CURRENT_TASK.md](../../CURRENT_TASK.md) for final test and cleanup results.

Final base capture includes measured furniture clearance and translucent centered
captions. The final focused alignment check passes1/1; prior105 distinct focused
checks remain passing. Ordinary Play/Stop/restart and normal Load/Reset succeed.
Game is left paused on the3D base with zero test controllers; saved bytes match
the pre-restore SHA256.
