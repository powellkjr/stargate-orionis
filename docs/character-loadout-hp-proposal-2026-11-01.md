# Weapon, body and HP proposal — November 1, 2026

**Review only.** User requested a proposal and tested rules before playable integration. This covers all six professions, all 21 authored NPCs in both current mission files, all 18 body options and all 19 hand-prop models. Existing physical rifle profiles are also included. It does not issue equipment, edit appearances, arm civilians, change encounters or write campaign saves. Last Transmission stays paused.

## Recommended profession loadouts

Each actor has primary and secondary weapon slots, separate from the two existing Profession Tool slots. Defaults are recommendations, not profession restrictions or free inventory. The diplomat uses a pistol as the primary weapon. A knife is a close backup, not another ranged weapon.

| Profession | Primary | Secondary | Recommended body | Armor | Full HP |
| --- | --- | --- | --- | --- | --- |
| Soldier | Assault rifle A | Pistol | `TS_Body_01_infantry` | Standard tactical armor | 150 |
| Scout | Sniper rifle | Pistol | `TS_Body_03_scout` | Light field armor | 125 |
| Technician | Shotgun | Pistol | `Generated_Body_02_Standard_Field_Engineer` | Standard tactical armor | 150 |
| Scientist | Pistol | Knife | `Generated_Body_04_Field_Research_Scientist` | Light field armor | 125 |
| Medic | Submachine gun | Pistol | `TS_Body_06_medic` | Light field armor | 125 |
| Diplomat | Pistol | Knife | `Generated_Body_07_Field_Liaison` | Concealed vest | 115 |

- **Soldier:** Rifle for routine field combat, pistol backup. Heavy weapons are alternatives, not every soldier's default.
- **Scout:** Long-range primary with a compact close backup; crossbow is an alternate candidate.
- **Technician:** Compact close-defense role around equipment. Welder/wrench remain work Tools, not these two weapon slots.
- **Scientist:** Defensive pistol with close backup; scanner/sample work remains separate. Lab-coat alternative uses no armor unless issued.
- **Medic:** Compact defensive primary plus pistol. Medigun/needle gun remain support props; no healing or harmful injection rule invented.
- **Diplomat:** User-requested pistol primary. Discreet backup, not a second conspicuous long gun.

## NPC decisions

Guards keep rifles with pistol backups; commanders use SMG/pistol except Reynolds, whose authored rifle is retained. McGuffin is proposed as pistol/knife. Workers, patients, the epidemiologist and injured/recovered operatives have two empty weapon slots. Rescue or identification does not restore confiscated gear. NPC health below is full design capacity, not a reset of current health, illness, DOWN, surrender or captivity.

| Mission / NPC | Name / role | Primary | Secondary | Armor | Full HP |
| --- | --- | --- | --- | --- | --- |
| `last-transmission-001/relay-rhel-01` | Commander Rhel | Submachine gun | Pistol | Concealed vest | 115 |
| `last-transmission-001/relay-salvager-01` | Armed salvager | Assault rifle A | Pistol | Standard tactical armor | 150 |
| `last-transmission-001/relay-salvager-02` | Armed salvager | Assault rifle A | Pistol | Standard tactical armor | 150 |
| `last-transmission-001/relay-taren-01` | Taren | Empty | Empty | Clothing / no armor | 100 |
| `last-transmission-001/relay-vessa-01` | Vessa | Empty | Empty | Clothing / no armor | 100 |
| `missing-operative-001/worker-yard-01` | Worker | Empty | Empty | Clothing / no armor | 100 |
| `missing-operative-001/worker-yard-02` | Worker | Empty | Empty | Clothing / no armor | 100 |
| `missing-operative-001/operative-01` | Injured person | Empty | Empty | Clothing / no armor | 100 |
| `missing-operative-001/patient-01` | patient outbreak | Empty | Empty | Clothing / no armor | 100 |
| `missing-operative-001/patient-02` | patient outbreak | Empty | Empty | Clothing / no armor | 100 |
| `missing-operative-001/patient-03` | patient outbreak | Empty | Empty | Clothing / no armor | 100 |
| `missing-operative-001/epidemiologist-01` | Medical worker | Empty | Empty | Clothing / no armor | 100 |
| `missing-operative-001/guard-holding-01` | npc guard poorly trained | Assault rifle A | Pistol | Standard tactical armor | 150 |
| `missing-operative-001/guard-security-01` | npc guard poorly trained | Assault rifle A | Pistol | Standard tactical armor | 150 |
| `missing-operative-001/guard-security-02` | npc guard poorly trained | Assault rifle A | Pistol | Standard tactical armor | 150 |
| `missing-operative-001/reynolds-01` | Reynolds | Assault rifle A | Pistol | Standard tactical armor | 150 |
| `missing-operative-001/mcguffin-01` | McGuffin | Pistol | Knife | Concealed vest | 115 |
| `missing-operative-001/worker-holding-01` | Worker | Empty | Empty | Clothing / no armor | 100 |
| `missing-operative-001/worker-processing-01` | Worker | Empty | Empty | Clothing / no armor | 100 |
| `missing-operative-001/guard-yard-01` | npc guard poorly trained | Assault rifle A | Pistol | Standard tactical armor | 150 |
| `missing-operative-001/guard-yard-02` | npc guard poorly trained | Assault rifle A | Pistol | Standard tactical armor | 150 |

NPC recommendations preserve each existing saved body. In particular, patient-02 currently wears a Scout body but remains unarmed and unarmored. Appearance does not prove that the person owns protective equipment. The five Last Transmission rows are planning coverage only.

## Body options

The nine generated bodies provide technician, scientist and diplomat alternatives; the nine Toon bodies cover infantry, support, recon, engineering, medic, civilian and officer roles. I recommend the generated field engineer, field researcher and liaison for the three corresponding profession defaults. Preserve individual saved outfits until choices are approved. Formal outfits, higher rank and profession tier do not automatically add HP.

These armor pairings are explicit outfit/loadout recommendations, not a runtime lookup from cosmetic body to stats. The same body can still be worn without armor. A concealed vest must actually be equipped. No separate helmet bonus or stacked armor bonuses in this pass.

| Body option | Suggested armor | Armor HP | Reason / role |
| --- | --- | --- | --- |
| `Generated_Body_01_Light_Field_Technician` | Light field armor | +25 | Light work vest and knee protection; field technician option. |
| `Generated_Body_02_Standard_Field_Engineer` | Standard tactical armor | +50 | Work vest and equipment coverage; standard engineer option. |
| `Generated_Body_03_Heavy_Maintenance_Technician` | Heavy protective armor | +75 | Heavier work harness/torso protection; maintenance option. |
| `Generated_Body_04_Field_Research_Scientist` | Light field armor | +25 | Field vest; field scientist default. |
| `Generated_Body_05_Laboratory_Scientist` | Clothing / no armor | +0 | Laboratory coat; no automatic armor. |
| `Generated_Body_06_Advanced_Research_Specialist` | Standard tactical armor | +50 | Additional field torso/knee coverage; not stronger because of academic seniority. |
| `Generated_Body_07_Field_Liaison` | Concealed vest | +15 | Field liaison outfit; concealed vest only if explicitly issued. |
| `Generated_Body_08_Diplomatic_Officer` | Concealed vest | +15 | Formal diplomatic coat; same protection as other concealed-vest options. |
| `Generated_Body_09_Senior_Diplomatic_Envoy` | Concealed vest | +15 | Ceremonial envoy outfit; no rank-based HP increase. |
| `TS_Body_01_infantry` | Standard tactical armor | +50 | General field infantry armor; soldier/guard default. |
| `TS_Body_02_gunner` | Heavy protective armor | +75 | Heavier support silhouette; soldier alternative. |
| `TS_Body_03_scout` | Light field armor | +25 | Light reconnaissance outfit; scout default. |
| `TS_Body_04_sniper` | Light field armor | +25 | Precision/recon silhouette; sniper alternative. |
| `TS_Body_05_engineer` | Standard tactical armor | +50 | Engineering field outfit; technician alternative. |
| `TS_Body_06_medic` | Light field armor | +25 | Medic field outfit; keep hands free for treatment tools. |
| `TS_Body_07_unequipped` | Clothing / no armor | +0 | Plain civilian/worker/patient clothing. |
| `TS_Body_08_trench` | Light field armor | +25 | Field coat; scientist alternative with explicitly issued light protection. |
| `TS_Body_09_general` | Concealed vest | +15 | Officer coat; captain/overseer option with explicitly issued concealed vest. |

Visual review: [generated body sheet](../artwork/meshy-character-candidates-2026-10-29/outfits/review/front.png), [original infantry study](../artwork/toon-soldiers-proof/parts-ui.png), and [current parts inventory](../artwork/toon-soldiers-proof/parts-catalog.json). Generated outfit numbering follows the existing body-intent mapping; the body sheet is an outfit review, not ballistic certification.

## HP rules

Start with **100 base health** and one explicit armor HP buffer. Full effective HP = base health + armor HP. A successful attack spends armor HP first; only the remainder damages health. Armor does not also reduce every incoming hit. At zero base health the actor is DOWN, using the existing non-death outcome.

| Armor profile | Armor HP | Full effective HP |
| --- | --- | --- |
| Clothing / no armor | +0 | 100 |
| Concealed vest | +15 | 115 |
| Light field armor | +25 | 125 |
| Standard tactical armor | +50 | 150 |
| Heavy protective armor | +75 | 175 |

Example: a rifle hit deals 24 into 25 armor HP, leaving 1 armor HP and 100 health. A second hit spends that last armor HP and deals 23 to health, leaving 77 health. Primary/secondary select one weapon for one attack; their damage is never added together. Players and NPCs use the same arithmetic.

Current armor HP belongs to its persistent physical instance. Removing/re-equipping a damaged vest must preserve that remaining HP and must not heal the wearer. The harness roundtrips these values. Actual issuance, storage reservations, repair, medical recovery and equipment switching remain existing systems and need explicit integration later.

## Weapon damage

Values are HP per successful resolved attack at the existing abstract combat cadence, not per animation frame, pellet or bullet. They are provisional comparison values. Range/accuracy, firing rate, ammunition, splash, burning, suppression and specialist costs are not implemented here. Heavy weapons remain reserve options because their cost/access tradeoffs are not yet balanced.

| Weapon / prop | HP damage | Use | Notes |
| --- | --- | --- | --- |
| Assault rifle A | 24 | RANGED | Standard field rifle. |
| Assault rifle B | 26 | RANGED | Heavier rifle alternative; not a tier multiplier. |
| Crossbow | 24 | RANGED | Scout alternative; silence/ammunition rules are not assumed. |
| Flamethrower | 24 | RANGED | Specialist reserve; no invented burning or area damage. |
| Grenade launcher | 42 | RANGED | Specialist reserve; single-target test damage only. |
| Pistol | 18 | RANGED | Diplomat primary and common backup. |
| Heavy machine gun | 34 | RANGED | Emplaced/support reserve; not a routine carried default. |
| Knife | 8 | MELEE | Close defensive backup; no ranged attack. |
| Light machine gun | 28 | RANGED | Soldier support alternative. |
| Minigun | 36 | RANGED | Heavy support reserve; sustained-fire costs unresolved. |
| Revolver | 22 | RANGED | Sidearm alternative. |
| Rocket launcher | 60 | RANGED | Specialist reserve; blast, ammunition and vehicle rules deferred. |
| Shotgun | 30 | RANGED | Technician close defense; no pellet/range multiplier assumed. |
| Sniper rifle | 36 | RANGED | Scout precision primary; no automatic headshot bonus. |
| Submachine gun | 20 | RANGED | Compact medic/command weapon. |
| Medigun | 0 | SUPPORT_TOOL | Existing work/support prop, not an authorized attack or healing rule. Keep separate from weapon slots. |
| Needle gun | 0 | SUPPORT_TOOL | Existing work/support prop, not an authorized attack or healing rule. Keep separate from weapon slots. |
| Welder | 0 | WORK_TOOL | Existing work/support prop, not an authorized attack or healing rule. Keep separate from weapon slots. |
| Wrench | 0 | WORK_TOOL | Existing work/support prop, not an authorized attack or healing rule. Keep separate from weapon slots. |
| Recovered Asgard EM rifle | 30 | RANGED | Existing physical definition; preserve current provisional damage. Model is an existing placeholder, not an unlock or manufacturing grant. |
| Human advanced coil rifle | 24 | RANGED | Existing physical definition; preserve current provisional damage. Model is an existing placeholder, not an unlock or manufacturing grant. |

Medigun, needle gun, welder and wrench have no combat damage in this proposal. Their prop names do not authorize healing, injection attacks or fabrication Services. They remain work/support equipment pending an authored action. The two existing rifle definitions retain their live provisional values (Asgard 30, Human coil rifle 24); generic rifle art does not give them the same scientific identity.

## Basic durability comparison

Successful attacks to reach DOWN from full health, with no misses, healing or other effects:

| Armor | Pistol 18 | Rifle 24 | Shotgun 30 | Sniper 36 |
| --- | --- | --- | --- | --- |
| Clothing / no armor | 6 | 5 | 4 | 3 |
| Concealed vest | 7 | 5 | 4 | 4 |
| Light field armor | 7 | 6 | 5 | 4 |
| Standard tactical armor | 9 | 7 | 5 | 5 |
| Heavy protective armor | 10 | 8 | 6 | 5 |

## Difference from the playable prototype

The live equipment data still has one weapon slot plus armor, ordinary issued weapon damage 24, Asgard damage 30 and armor reduction 2 per incoming hit. The mission baseline is 100 party health and 18 unequipped damage; current guard encounters use authored health/damage, including 150 HP / 5 damage. None of those values were changed. The proposed 100 + 50 standard-armor total preserves the familiar 150-HP guard durability, but using rifle damage 24 for those guards would be a substantial increase from 5 and requires encounter review before integration. One weapon plus two Profession Tools must migrate to two weapons plus the same separate Tool slots without inventing physical equipment.

This is a gameplay balance proposal, not new canonical Theories, technology tiers, Recipes, Services or physical inventory. Existing NPC identity, custody, Knowledge, disposition, surrendered/downed state and saved personalized bodies remain authoritative.

## Source and verification

- [Review-only data](../demos/shared/data/character-loadout-balance.proposal.json) and [schema](../demos/shared/data/character-loadout-balance.proposal.schema.json).
- [Pure HP/attack harness](../demos/shared/js/character-loadout-balance.mjs); no playable consumer imports it.
- [Focused tests](../unity/tools/character-loadout-balance.test.mjs): 12 cases covering coverage, civilian defaults, body/stat separation, attack selection, armor overflow, persistence, DOWN, invalid data and every weapon/armor durability combination.
- Existing authorities: `character-model-bindings.json`, `character-appearances.json`, `unit-equipment-prototype.json`, `personnel-loadouts.json`, `base-classes.json`, finalized mission instances, `artwork/toon-soldiers-proof/profession-picks.json` and `parts-catalog.json`.

Run from the repository root in Git Bash:

```bash
node unity/tools/character-loadout-balance.mjs check
node --test --test-reporter=dot unity/tools/character-loadout-balance.test.mjs
node unity/tools/character-loadout-balance.mjs write-report
```

Next decision: approve or revise the profession pairings and armor/damage ladder before any playable loadout, save migration or encounter rebalance.
