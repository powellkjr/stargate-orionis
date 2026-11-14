import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { validateProposal, createArmor, createCombatant, hitPoints, resolveAttack } from '../../demos/shared/js/character-loadout-balance.mjs';
import { records } from './character-appearance-data.mjs';
import { professions } from '../../demos/shared/offworld/equipment.mjs';

const read = path => JSON.parse(fs.readFileSync(new URL('../../' + path, import.meta.url), 'utf8'));
const data = read('demos/shared/data/character-loadout-balance.proposal.json');
const parts = read('artwork/toon-soldiers-proof/parts-catalog.json');
const index = records();
const sources = { parts, professions, npcKeys: index.npcs.map(n => n.key) };
const copy = () => structuredClone(data);
const person = (id, armorId = 'UNARMORED', primary = 'weapon_assault_rifle_A', secondary = 'weapon_handgun') =>
  createCombatant(data, { id, primary, secondary, armor: createArmor(data, { profileId: armorId, instanceId: id + '-armor' }) });

test('proposal covers all six professions, 21 scoped NPCs, 18 bodies and 19 existing hand-prop models', () => {
  assert.equal(validateProposal(data, sources), data);
  assert.equal(index.npcs.length, 21); assert.equal(parts.bodies.length, 18); assert.equal(parts.handProps.length, 19);
  const schema = read('demos/shared/data/character-loadout-balance.proposal.schema.json');
  assert.equal(schema.properties.status.const, 'REVIEW_ONLY');
  assert.deepEqual(schema.required.sort(), Object.keys(data).sort());
});

test('diplomat carries pistol primary; all armed profession proposals have two distinct combat weapons', () => {
  assert.equal(data.roles.DIPLOMAT.primary, 'weapon_handgun');
  for (const id of professions) {
    const role = data.roles[id]; assert(role.primary && role.secondary); assert.notEqual(role.primary, role.secondary);
    assert.equal(data.weapons[role.primary].kind, 'WEAPON'); assert.equal(data.weapons[role.secondary].kind, 'WEAPON');
  }
});

test('civilian workers, patients, experts and recovered captives retain empty weapon slots regardless of current outfit', () => {
  const looks = read('demos/shared/data/character-appearances.json');
  for (const [key, npc] of Object.entries(data.npcs)) {
    assert.equal(npc.body, looks.npcs[key].body);
    if (data.roles[npc.role].civilian) { assert.equal(npc.primary, null); assert.equal(npc.secondary, null); assert.equal(npc.armor, 'UNARMORED'); }
  }
  const patient = data.npcs['missing-operative-001/patient-02'];
  assert.equal(patient.body, 'TS_Body_03_scout'); assert.equal(patient.armor, 'UNARMORED');
});

test('HP adds exactly one explicit armor buffer; appearance, rank, head and profession do not multiply it', () => {
  for (const [id, profile] of Object.entries(data.armor)) {
    const actor = person('a', id); assert.deepEqual(hitPoints(data, actor), { current: 100 + profile.bonusHp, maximum: 100 + profile.bonusHp, condition: 'ACTIVE' });
  }
  const unarmored = createCombatant(data, { id: 'plain', body: 'TS_Body_02_gunner', tier: 3, headgear: 'helmet' });
  assert.equal(hitPoints(data, unarmored).maximum, 100);
});

test('one attack depletes armor first, spills into health once and never changes either input', () => {
  const attacker = person('a'), target = person('b', 'LIGHT');
  const original = structuredClone(target), first = resolveAttack(data, attacker, target);
  assert.equal(first.armorDamage, 24); assert.equal(first.healthDamage, 0); assert.equal(first.actor.armor.hp, 1); assert.equal(first.actor.health, 100);
  const second = resolveAttack(data, attacker, first.actor);
  assert.equal(second.armorDamage, 1); assert.equal(second.healthDamage, 23); assert.equal(second.actor.health, 77);
  assert.equal(second.actor.armor.hp, 0); assert.equal(second.actor.armor.instanceId, target.armor.instanceId);
  assert.deepEqual(target, original); assert.equal(attacker.health, 100);
});

test('selecting secondary uses only pistol damage, not primary plus secondary', () => {
  const attacker = person('a'), target = person('b');
  assert.equal(resolveAttack(data, attacker, target, 'primary').healthDamage, 24);
  assert.equal(resolveAttack(data, attacker, target, 'secondary').healthDamage, 18);
  assert.throws(() => resolveAttack(data, attacker, target, 'both'), /primary or secondary/);
});

test('armor and health persist through roundtrip and re-equipping the same damaged armor is not repair or healing', () => {
  const damaged = resolveAttack(data, person('a'), person('b', 'LIGHT')).actor;
  const snapshot = JSON.parse(JSON.stringify(damaged));
  const without = createCombatant(data, { ...snapshot, armor: null, health: 63 });
  const again = createCombatant(data, { ...without, armor: snapshot.armor });
  assert.equal(again.armor.instanceId, 'b-armor'); assert.equal(again.armor.hp, 1); assert.equal(again.health, 63);
  assert.equal(hitPoints(data, again).current, 64);
});

test('overkill clamps at zero with DOWN, without death or revival; downed attackers and self-targets are rejected', () => {
  const attacker = person('a', 'UNARMORED', 'weapon_rocket_launcher');
  let target = createCombatant(data, { id: 'b', health: 9, armor: createArmor(data, { profileId: 'LIGHT', instanceId: 'b-armor', remainingHp: 2 }) });
  const result = resolveAttack(data, attacker, target); assert.equal(result.armorDamage, 2); assert.equal(result.healthDamage, 9); assert.equal(result.overkill, 49);
  assert.equal(result.actor.health, 0); assert.equal(result.condition, 'DOWN');
  assert.equal(resolveAttack(data, attacker, result.actor).attemptedDamage, 0);
  assert.throws(() => resolveAttack(data, result.actor, attacker), /downed/);
  assert.throws(() => resolveAttack(data, attacker, attacker), /self-target/);
  const downWithArmor = createCombatant(data, { id: 'down', health: 0, armor: createArmor(data, { profileId: 'HEAVY', instanceId: 'spare' }) });
  assert.equal(hitPoints(data, downWithArmor).current, 0); assert.equal(hitPoints(data, downWithArmor).condition, 'DOWN');
});

test('tools cannot attack and an empty civilian slot cannot fire', () => {
  for (const id of ['weapon_medigun', 'weapon_needle_gun', 'weapon_welder', 'weapon_wrench']) {
    assert.equal(data.weapons[id].damage, 0);
    assert.throws(() => createCombatant(data, { id: 'a', primary: id }), /tool/);
  }
  assert.throws(() => resolveAttack(data, createCombatant(data, { id: 'a' }), person('b')), /empty/);
});

test('attack counts match every weapon and armor HP total for both player and NPC combatants', () => {
  for (const [weaponId, weapon] of Object.entries(data.weapons).filter(([, w]) => w.kind === 'WEAPON')) for (const [armorId, armor] of Object.entries(data.armor)) {
    const attacker = person('attacker', 'UNARMORED', weaponId, null); let target = person('npc', armorId, null, null), hits = 0;
    while (target.health > 0) { target = resolveAttack(data, attacker, target).actor; hits++; assert(hits <= 100); }
    assert.equal(hits, Math.ceil((100 + armor.bonusHp) / weapon.damage));
  }
});

test('validation rejects stale coverage, tools in weapon slots, invalid stats and armed civilian defaults', () => {
  const edits = [d => delete d.npcs[index.npcs[0].key], d => delete d.bodies[parts.bodies[0]], d => d.roles.DIPLOMAT.primary = 'weapon_medigun',
    d => d.weapons.weapon_handgun.damage = -1, d => d.weapons.weapon_medigun.damage = 20, d => d.armor.HEAVY.bonusHp = 1.5,
    d => d.npcs['missing-operative-001/worker-yard-01'].primary = 'weapon_handgun', d => d.roles.WORKER.secondary = 'weapon_knife',
    d => d.weapons.weapon_handgun.modelId = 'missing', d => d.rules.attacksPerAction = 2, d => d.status = 'LIVE'];
  for (const edit of edits) { const changed = copy(); edit(changed); assert.throws(() => validateProposal(changed, sources)); }
  assert.throws(() => createArmor(data, { profileId: 'LIGHT', instanceId: 'a', remainingHp: 26 }), /armor HP/);
  assert.throws(() => createCombatant(data, { id: 'a', health: 101 }), /health/);
});

test('existing physical rifle damage remains explicit and no live equipment/mission/appearance data is edited', () => {
  const equipment = read('demos/shared/data/unit-equipment-prototype.json');
  assert.equal(data.weapons.ASGARD_EM_RIFLE.damage, equipment.itemDamageOverrides.ASGARD_EM_RIFLE);
  assert.equal(data.weapons.HUMAN_ADVANCED_COIL_RIFLE.damage, equipment.slots.find(s => s.id === 'weapon').damage);
  assert.equal(equipment.slots.length, 2); assert.equal(equipment.slots.find(s => s.id === 'armor').protection, 2);
  assert.equal(data.status, 'REVIEW_ONLY');
});
