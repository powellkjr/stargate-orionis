# Playable character loadouts and armor HP — November 7, 2026

The Unity prototype uses the approved [loadout and body proposal](character-loadout-hp-proposal-2026-11-01.md) for new encounters. Personnel cards and briefing list the primary weapon, secondary weapon and armor. The combat panel shows health and remaining armor separately and lets each party member choose the weapon for their next attack. An attack uses one selected weapon.

The diplomat carries pistol/knife. Armed NPCs use their scoped loadouts; workers, patients, civilian experts and injured captives have two empty weapon slots. Existing heads, bodies, portraits and palettes are preserved. Only weapon props follow the equipped slot. The current firing poses are reused.

Base health remains 100. Equipped armor provides a depleting buffer of 0, 15, 25, 50 or 75 HP; incoming damage spends the buffer first and spills into health. Zero health still means DOWN. The default mission kit extends the previous implicit field weapon without granting recoverable cargo or Profession Tool Services. Existing issued weapons replace the kit's primary weapon. Issued physical armor uses the standard buffer; its remaining HP stays with that instance when returned or issued to another Unit. The kit's own armor wear persists across sorties. Medical recovery heals health and does not repair armor.

NPC attacks use authored threat values: guards **8**, commanders **10**, Overseer **9**. These preserve pressure without applying a player's full rifle damage to each opponent. A four-member team in the representative yard run won in four rounds, losing 40 armor HP and no base health. Multiple fights can exhaust the same buffer; retreat does not refill it.

Save schema 37 persists the new battle snapshots, weapon choices and armor wear. A battle started under the old rules keeps those rules, including if the party retreats and re-engages that incident. New encounters use the approved loadouts. Previous battle outcomes, wounds, mission progress, custody and saved appearance records are preserved; no user save file is rewritten until an ordinary in-game save. No mission reset, restore or live Editor operation was used for this change.

Authoring lives in `demos/shared/data/character-combat-policy.json` and its schema. `character-combat-projection.mjs` projects the approved proposal into the normal bootstrap without modifying mission JSON or old combat definitions. `CharacterLoadouts`, `MissionCombat`, the save codec and personnel/cargo state handle the runtime. `combat-weapon-art.mjs` stages five original models from the local Art Lab pack into isolated weapon sockets. No body assets are regenerated.

For a workspace that needs the local weapon assets, run from the repository root in Git Bash:

```bash
node unity/tools/combat-weapon-art.mjs
```

`CharacterCombatTests` covers weapon choice, armor overflow and persistence, old/new save compatibility and encounter pacing. Verification was offline so the active game session did not need to be restarted.
