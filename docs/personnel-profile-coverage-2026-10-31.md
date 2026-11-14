# Complete model-profile coverage — October31,2026

All54 personnel and all21 authored mission NPCs now have configured3D looks and
model-rendered profile pictures, including all9 current-mission WORKER-profile
identities. This includes presentation records from both authored missions; no
mission execution, content progression or campaign state was changed.

The audit originally found64 configured looks but only6 assigned model pictures.
The other personnel used47 old sprite references and one empty picture choice;
NPC looks had no saved model pictures, and11 NPCs depended on implicit tool
look defaults. The completion pass rendered69 missing portraits and retained
all6 existing pictures exactly. Missing looks use the personnel tool's existing
DefaultLook resolution, bindings and profession presets. No NPC simulator recipe
or canonical profession was invented. Existing look fields, head/body choices,
equipment state, hair/accessories, skin and uniform colors are unchanged.

Pictures use the existing character-lab512px portrait preset, rendered heads and
assigned hair with helmets off. When an equipped head includes a helmet, its
authored bare-head counterpart is used for the picture only. Actual saved
helmet/equipment choices are preserved. PNGs are content-addressed, so visually
identical default looks can share one file. There are66 unique image files
referenced by75 complete profiles. This is intentional file deduplication.

## Files

- Shared looks and picture assignments: `demos/shared/data/character-appearances.json`.
- PNG sources: `artwork/personnel-configuration/portraits/`.
- Game resources: `unity/StargateOrionis/Assets/Orionis/Resources/CharacterAppearances/`.
- Exact pre-pass data: `artwork/personnel-configuration/profile-coverage/before-character-appearances.json`.
- Capture provenance/saved versus portrait looks: `profile-coverage/captures.json`.
- Coverage and image/appearance integrity: `profile-coverage/coverage.json`, `integrity.json`.
- Four-image visual sample: `profile-coverage/four-profile-review.png`.

## Verification and repeatable tools

From Git Bash at the repository root:

```bash
node unity/tools/personnel-profile-coverage.mjs check
node unity/tools/character-appearance-data.mjs check
node --test unity/tools/character-appearance-data.test.mjs
```

Coverage passes75/75 with no missing look, source PNG or exact game-resource copy.
All75 source PNGs decode successfully. Existing non-picture look fields and6
prior images are preserved. Seven focused Node checks pass, including an
all-authored-person/worker coverage regression. Staging is current and repeat
check writes no files. Four representative personnel/worker pictures were viewed.

To fill newly missing records later, open the independent OrionisArtLab, then run
`node unity/tools/personnel-profile-coverage.mjs render` and
`node unity/tools/personnel-profile-coverage.mjs stage`. Capture uses disposable
preview scenes and never opens or saves the user's personnel-tool draft.
The renderer skips existing images, validates model choices, rejects blank
captures and uses concurrency-checked per-record writes. The command verifies
the character-lab descriptor; it never targets the game Editor.

The lab startup found scene backups from an earlier interrupted session. They
were copied into the lab's `Assets/_Recovery/` before startup continued. No scene
was restored over an original and no game Editor/Play/campaign operation was
performed. Game resource import/UI refresh will pick up the new portrait choices;
live game-screen visual acceptance was not claimed.
