# Local checkpoint, November 14, 2026

The checkpoint branch is `codex/verified-checkpoint-2026-11-14`.
The user will push it.

## Contents and verification

The checkpoint groups shared gameplay and authored data, custom art sources,
Unity integration, the character/room labs, and Offworld generator M1.
Incomplete work retains its existing status in CURRENT_TASK.md.

The broad Node run passed421/421 tests. It covers Mission Author, Offworld,
portraits, room layout/staffing, strategic world maps, Unity projection tools,
map generation and flow export. The first run exposed Windows sandbox failures,
three stale test assumptions and stale generated lab metadata. The final run
used ordinary local networking/temp-file permissions. The discovery test now
isolates office intrusion combat, the recovery test reads the current item's
shared handling cost, and the preload test preserves later portrait edits.
Lab catalog projection was refreshed through its existing staging command.

The offline C# verification build passed with zero errors and two existing
warnings. The source workspace's game Editor and live mission were not operated.
All26 authored flow PNGs were regenerated from their PlantUML sources.
Earlier focused Unity generator and room-lab results remain in CURRENT_TASK.md.

## Assets and local files

Large authored art files are tracked by explicit Git LFS filename rules.
The reviewed set contains522 files totaling approximately2.55 GiB.
Git LFS is installed locally and its repository hooks are enabled.
Git connectivity and Git LFS object/pointer integrity checks passed.
Future clones need Git LFS and the corresponding LFS objects.

Editable Blender masters, custom mesh/texture exports, source delivery
metadata and import scripts are included. Compiler caches, temporary scripts,
Unity recovery scenes, logs and Blender automatic backups stay local.
Locally acquired vendor packs retain the repository's existing ignore policy.
Their installation/staging instructions remain in the art and Unity READMEs.
An ordinary Git checkout alone does not supply those licensed dependencies.

Four historical technician sprite-rig directories remain inaccessible to both
sandboxed and ordinary filesystem reads. Their36 apparent deletions are excluded
from staging. The checkpoint retains the previous committed blobs. Git may still
report those paths as deleted until their local filesystem access is repaired.
No access-control changes or deletion of those directories were performed.

The credential-pattern scan found no private-key, GitHub-token, OpenAI-project-key
or AWS-access-key patterns in the reviewed readable source candidates.
