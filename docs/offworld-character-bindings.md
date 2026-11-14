# Offworld character binding wave — October 29, 2026

The first two steps are authored appearance/equipment bindings and the game
import/runtime adapter. Prefab rebuilding and visual fit review are still pending.
The user's live Editor was not operated or restored for this work.

## Authored source

`demos/shared/data/character-model-bindings.json` explicitly lists all 54 Units
and the 16 visible person instances in Missing Operative. It references the
existing profession/NPC outfits, 15 native heads and nine fitted female heads.
Initial MALE/FEMALE head assignments are provisional appearance choices. They
were not inferred from names, do not establish character identity or gameplay
rules, and do not change body proportions. Existing outfit bodies remain in use.
The existing 2D portrait artwork has not been regenerated from the 3D heads;
portrait/model resemblance remains a later visual matching step.

Unit equipment always comes from the persistent physical equipment snapshotted
on deployment. `itemModels` explicitly maps the two existing rifle definitions
to the current generic rifle mesh; this is an art proxy, not new weapon stats.
Unequipped Units do not receive a weapon model or a physical item from a role.
NPC rifle props are explicitly authored visual encounter equipment. Profession
Tools, weapon custody, combat requirements and institutional Knowledge retain
their existing domain ownership.

## Projection and prefab preparation

```bash
node unity/tools/character-model-bindings.mjs --stage-heads
node unity/tools/character-model-bindings.mjs --check
node --test unity/tools/character-model-bindings.test.mjs
```

Projection writes the generated Resources JSON. Staging copies the nine fitted
head FBXs and their corrected color atlas into the game's
`Assets/Orionis/Art/CharacterHeads/`, recording source hashes in `sources.json`.
It preserves the independent Character Lab and its materials/models.

When the user is ready in Edit mode, **Orionis > Art > Rebuild offworld characters
and motions** builds the nine role fallbacks plus the 70 identity-specific
prefabs. The importer binds generated head weights to the same named native
bones, rebuilds bind poses in actor space, and retains one selected body/head.
`OffworldCharacterModels` selects an identity-specific prefab when present and
resolves visible weapons from the authored mapping and deployed physical gear.
Until rebuilt, existing role prefabs remain the fallback; new head selection is
not claimed to render yet.

## Validation and next step

The Node checks cover identity coverage, installed part references, explicit
head presentation, missing actors and prevention of implicit Unit equipment.
The importer and runtime/UI compile against the installed Unity assemblies in
an offline build. That build does not run AssetDatabase or evaluate a skinned
mesh, so it cannot prove the generated prefabs' rendered fit.

Next: rebuild the game prefabs when Editor operation is authorized, inspect a
focused male/female/equipment comparison, and verify the native skeleton and
attachment positions through existing animation checks. The user allows at most
one focused screenshot per update; ask before any additional capture. Do not
restore or replay the user's campaign for this check.
