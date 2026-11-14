import fs from 'node:fs';
import { fileURLToPath } from 'node:url';
import { resolve } from 'node:path';
import { records } from './character-appearance-data.mjs';
import { professions } from '../../demos/shared/offworld/equipment.mjs';
import { validateProposal } from '../../demos/shared/js/character-loadout-balance.mjs';

const root = fileURLToPath(new URL('../../', import.meta.url));
const read = path => JSON.parse(fs.readFileSync(resolve(root, path), 'utf8'));
const data = read('demos/shared/data/character-loadout-balance.proposal.json');
const parts = read('artwork/toon-soldiers-proof/parts-catalog.json');
const index = records();
validateProposal(data, { parts, professions, npcKeys: index.npcs.map(n => n.key) });
const weapon = id => id === null ? 'Empty' : data.weapons[id].label;
const hp = id => data.rules.baseHp + data.armor[id].bonusHp;
const table = (headers, rows) => [headers, headers.map(() => '---'), ...rows].map(row => '| ' + row.join(' | ') + ' |').join('\n');

export function renderReport() {
  const lines = [
    '# Weapon, body and HP proposal — November 1, 2026',
    '',
    '**Review only.** User requested a proposal and tested rules before playable integration. This covers all six professions, all 21 authored NPCs in both current mission files, all 18 body options and all 19 hand-prop models. Existing physical rifle profiles are also included. It does not issue equipment, edit appearances, arm civilians, change encounters or write campaign saves. Last Transmission stays paused.',
    '',
    '## Recommended profession loadouts',
    '',
    'Each actor has primary and secondary weapon slots, separate from the two existing Profession Tool slots. Defaults are recommendations, not profession restrictions or free inventory. The diplomat uses a pistol as the primary weapon. A knife is a close backup, not another ranged weapon.',
    '',
    table(['Profession', 'Primary', 'Secondary', 'Recommended body', 'Armor', 'Full HP'], professions.map(id => {
      const r = data.roles[id]; return [r.label, weapon(r.primary), weapon(r.secondary), '`' + r.body + '`', data.armor[r.armor].label, hp(r.armor)];
    })),
    '',
    ...professions.map(id => '- **' + data.roles[id].label + ':** ' + data.roles[id].note),
    '',
    '## NPC decisions',
    '',
    'Guards keep rifles with pistol backups; commanders use SMG/pistol except Reynolds, whose authored rifle is retained. McGuffin is proposed as pistol/knife. Workers, patients, the epidemiologist and injured/recovered operatives have two empty weapon slots. Rescue or identification does not restore confiscated gear. NPC health below is full design capacity, not a reset of current health, illness, DOWN, surrender or captivity.',
    '',
    table(['Mission / NPC', 'Name / role', 'Primary', 'Secondary', 'Armor', 'Full HP'], Object.entries(data.npcs).map(([id, n]) => [
      '`' + id + '`', n.label, weapon(n.primary), weapon(n.secondary), data.armor[n.armor].label, hp(n.armor)
    ])),
    '',
    'NPC recommendations preserve each existing saved body. In particular, patient-02 currently wears a Scout body but remains unarmed and unarmored. Appearance does not prove that the person owns protective equipment. The five Last Transmission rows are planning coverage only.',
    '',
    '## Body options',
    '',
    'The nine generated bodies provide technician, scientist and diplomat alternatives; the nine Toon bodies cover infantry, support, recon, engineering, medic, civilian and officer roles. I recommend the generated field engineer, field researcher and liaison for the three corresponding profession defaults. Preserve individual saved outfits until choices are approved. Formal outfits, higher rank and profession tier do not automatically add HP.',
    '',
    'These armor pairings are explicit outfit/loadout recommendations, not a runtime lookup from cosmetic body to stats. The same body can still be worn without armor. A concealed vest must actually be equipped. No separate helmet bonus or stacked armor bonuses in this pass.',
    '',
    table(['Body option', 'Suggested armor', 'Armor HP', 'Reason / role'], Object.entries(data.bodies).map(([id, b]) => [
      '`' + id + '`', data.armor[b.suggestedArmor].label, '+' + data.armor[b.suggestedArmor].bonusHp, b.note
    ])),
    '',
    'Visual review: [generated body sheet](../artwork/meshy-character-candidates-2026-10-29/outfits/review/front.png), [original infantry study](../artwork/toon-soldiers-proof/parts-ui.png), and [current parts inventory](../artwork/toon-soldiers-proof/parts-catalog.json). Generated outfit numbering follows the existing body-intent mapping; the body sheet is an outfit review, not ballistic certification.',
    '',
    '## HP rules',
    '',
    'Start with **100 base health** and one explicit armor HP buffer. Full effective HP = base health + armor HP. A successful attack spends armor HP first; only the remainder damages health. Armor does not also reduce every incoming hit. At zero base health the actor is DOWN, using the existing non-death outcome.',
    '',
    table(['Armor profile', 'Armor HP', 'Full effective HP'], Object.entries(data.armor).map(([id, a]) => [a.label, '+' + a.bonusHp, hp(id)])),
    '',
    'Example: a rifle hit deals 24 into 25 armor HP, leaving 1 armor HP and 100 health. A second hit spends that last armor HP and deals 23 to health, leaving 77 health. Primary/secondary select one weapon for one attack; their damage is never added together. Players and NPCs use the same arithmetic.',
    '',
    'Current armor HP belongs to its persistent physical instance. Removing/re-equipping a damaged vest must preserve that remaining HP and must not heal the wearer. The harness roundtrips these values. Actual issuance, storage reservations, repair, medical recovery and equipment switching remain existing systems and need explicit integration later.',
    '',
    '## Weapon damage',
    '',
    'Values are HP per successful resolved attack at the existing abstract combat cadence, not per animation frame, pellet or bullet. They are provisional comparison values. Range/accuracy, firing rate, ammunition, splash, burning, suppression and specialist costs are not implemented here. Heavy weapons remain reserve options because their cost/access tradeoffs are not yet balanced.',
    '',
    table(['Weapon / prop', 'HP damage', 'Use', 'Notes'], Object.values(data.weapons).map(w => [w.label, w.damage, w.kind === 'WEAPON' ? w.range : w.kind, w.note])),
    '',
    'Medigun, needle gun, welder and wrench have no combat damage in this proposal. Their prop names do not authorize healing, injection attacks or fabrication Services. They remain work/support equipment pending an authored action. The two existing rifle definitions retain their live provisional values (Asgard 30, Human coil rifle 24); generic rifle art does not give them the same scientific identity.',
    '',
    '## Basic durability comparison',
    '',
    'Successful attacks to reach DOWN from full health, with no misses, healing or other effects:',
    '',
    table(['Armor', 'Pistol 18', 'Rifle 24', 'Shotgun 30', 'Sniper 36'], Object.entries(data.armor).map(([id, a]) => [a.label, ...[18, 24, 30, 36].map(d => Math.ceil(hp(id) / d))])),
    '',
    '## Difference from the playable prototype',
    '',
    'The live equipment data still has one weapon slot plus armor, ordinary issued weapon damage 24, Asgard damage 30 and armor reduction 2 per incoming hit. The mission baseline is 100 party health and 18 unequipped damage; current guard encounters use authored health/damage, including 150 HP / 5 damage. None of those values were changed. The proposed 100 + 50 standard-armor total preserves the familiar 150-HP guard durability, but using rifle damage 24 for those guards would be a substantial increase from 5 and requires encounter review before integration. One weapon plus two Profession Tools must migrate to two weapons plus the same separate Tool slots without inventing physical equipment.',
    '',
    'This is a gameplay balance proposal, not new canonical Theories, technology tiers, Recipes, Services or physical inventory. Existing NPC identity, custody, Knowledge, disposition, surrendered/downed state and saved personalized bodies remain authoritative.',
    '',
    '## Source and verification',
    '',
    '- [Review-only data](../demos/shared/data/character-loadout-balance.proposal.json) and [schema](../demos/shared/data/character-loadout-balance.proposal.schema.json).',
    '- [Pure HP/attack harness](../demos/shared/js/character-loadout-balance.mjs); no playable consumer imports it.',
    '- [Focused tests](../unity/tools/character-loadout-balance.test.mjs): 12 cases covering coverage, civilian defaults, body/stat separation, attack selection, armor overflow, persistence, DOWN, invalid data and every weapon/armor durability combination.',
    '- Existing authorities: `character-model-bindings.json`, `character-appearances.json`, `unit-equipment-prototype.json`, `personnel-loadouts.json`, `base-classes.json`, finalized mission instances, `artwork/toon-soldiers-proof/profession-picks.json` and `parts-catalog.json`.',
    '',
    'Run from the repository root in Git Bash:',
    '',
    '```bash',
    'node unity/tools/character-loadout-balance.mjs check',
    'node --test --test-reporter=dot unity/tools/character-loadout-balance.test.mjs',
    'node unity/tools/character-loadout-balance.mjs write-report',
    '```',
    '',
    'Next decision: approve or revise the profession pairings and armor/damage ladder before any playable loadout, save migration or encounter rebalance.',
    ''
  ];
  return lines.join('\n');
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const command = process.argv[2] ?? 'check';
  if (command === 'report') process.stdout.write(renderReport());
  else if (command === 'write-report') {
    const file = 'docs/character-loadout-hp-proposal-2026-11-01.md';
    fs.writeFileSync(resolve(root, file), renderReport()); console.log('Wrote ' + file);
  } else if (command === 'check') console.log(JSON.stringify({ passed: true, status: data.status, professions: professions.length, npcs: index.npcs.length, bodies: parts.bodies.length, handProps: parts.handProps.length, weaponProfiles: Object.keys(data.weapons).length, armorProfiles: Object.keys(data.armor).length }));
  else throw new Error('Use check, report or write-report.');
}
