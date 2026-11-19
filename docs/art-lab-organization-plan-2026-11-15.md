# General Art Lab and Game Content Lab

The approved two-lab split keeps reusable art preparation separate from game
content authoring. Existing project folder names remain stable for Unity links.

| Lab | Project folder | Current tools |
| --- | --- | --- |
| General Art Lab | `unity/OrionisArtLab` | Modular Builder, Animation Viewer, rig/weight diagnostics, accessory fitting, all prepared prop recoloring, model comparisons, capture import |
| Game Content Lab | `unity/OrionisRoomArtLab` | Personnel/NPC appearances, room and asset assignments, mission map editor, map generator, mission movement sandbox |
| Playable game | `unity/StargateOrionis` | Game prototype and game build tools |

Launch from Git Bash at the repository root:

```bash
bash "unity/General Art Lab.sh"
bash "unity/Game Content Lab.sh"
```

Each lab has a matching **Orionis > [lab name] > Home** screen and Editor title.
The launcher targets the matching project and focuses its home when already
running. Legacy `art-lab.mjs` personnel automation routes to Game Content Lab;
older script filenames remain supported for technical workflows.

**Open** opens an existing tool or scene. **Start Preview** explicitly starts
animation playback. Neither rebuilds assets. **Import HeroSaver Captures** runs
the existing external parser, stages new source hashes, then updates the modular
library and bindings. **Maintenance** names its generated output; superseded
proof scenes and one-off repair chains are under **Legacy Experiments**.

HeroSaver's current and historical review assets moved from the game project to
General with their Unity metadata/GUIDs. Only its actual reusable motion/Toon
reference dependencies were copied. Personnel authoring/store and its portrait
helpers moved from General to Content. General's existing prepared appearance
library is projected into Content; source art and IDs are not regenerated.
Generic prop comparisons and their geometry checks belong in General; the room
placement checks remain in Content. Content retains its original renderer;
character color-channel shaders have a built-in pass while their existing URP
passes remain unchanged.

Saved personnel/NPC appearances remain in
`demos/shared/data/character-appearances.json`. Authored missions, source ZIPs,
room/map ProjectSettings data, catalog IDs and original capture archives retain
their existing storage and identity. Moving Unity projects themselves was avoided
so project-relative saved paths and external links remain valid.

See each lab README and CURRENT_TASK.md for implementation/verification status.

Verification completed: all three projects compile; the two lab Home screens and
main tools open;75 saved appearances resolve against58 prepared parts. General
retains150 animation entries,25 unique recolorable props and361 modular IDs.
The moved bases pass one crouch sample; personnel, modular and furniture preview
renders have no pink pixels or shader errors. Authored content, saved layout
files and moved metadata hashes are preserved. Only the generated prepared-art
dependency report changed. No broad gameplay suite or Test Runner was used.
