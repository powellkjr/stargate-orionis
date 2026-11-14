// Review-only balance harness. Playable combat does not import this module.
const fail = message => { throw new Error(message); };
const integer = (value, min, max, label) => Number.isSafeInteger(value) && value >= min && value <= max || fail(`Invalid ${label}`);
const known = (table, id, label) => Object.hasOwn(table, id) ? table[id] : fail(`Unknown ${label}: ${id}`);
const same = (actual, expected, label) => [...actual].sort().join('\n') === [...expected].sort().join('\n') || fail(`Incomplete ${label}`);

export function validateProposal(data, sources = {}) {
  if (data.format !== 'orionis-character-loadout-balance-proposal-1' || data.status !== 'REVIEW_ONLY') fail('Proposal must remain review-only');
  const rules = data.rules;
  integer(rules.baseHp, 1, 1000, 'base HP');
  if (JSON.stringify(rules.weaponSlots) !== '["primary","secondary"]' || rules.armorSlots !== 1 || rules.armorModel !== 'SEPARATE_DEPLETING_HP_BUFFER' ||
      rules.armorFirst !== true || rules.attacksPerAction !== 1 || rules.zeroHealth !== 'DOWN') fail('Unsupported proposal rules');
  for (const armor of Object.values(data.armor)) integer(armor.bonusHp, 0, 1000, 'armor HP');
  for (const weapon of Object.values(data.weapons)) {
    if (!['WEAPON', 'WORK_TOOL', 'SUPPORT_TOOL'].includes(weapon.kind)) fail('Unknown weapon/tool kind');
    integer(weapon.damage, weapon.kind === 'WEAPON' ? 1 : 0, 1000, 'weapon damage');
    if (weapon.kind === 'WEAPON' ? !['MELEE', 'RANGED'].includes(weapon.range) : weapon.damage !== 0 || weapon.range !== 'NONE') fail('Invalid weapon/tool damage or range');
    if (sources.parts && !sources.parts.handProps.includes(weapon.modelId)) fail('Unknown hand-prop model');
  }
  const slot = id => { if (id !== null && known(data.weapons, id, 'weapon').kind !== 'WEAPON') fail('Work/support tools cannot occupy weapon slots'); };
  const loadout = (row, civilian) => {
    slot(row.primary); slot(row.secondary); known(data.armor, row.armor, 'armor'); known(data.bodies, row.body, 'body');
    if (row.primary !== null && row.primary === row.secondary) fail('Primary and secondary must be distinct');
    if (civilian && (row.primary !== null || row.secondary !== null)) fail('Civilian defaults must remain unarmed');
  };
  for (const body of Object.values(data.bodies)) known(data.armor, body.suggestedArmor, 'body armor suggestion');
  for (const role of Object.values(data.roles)) {
    if (typeof role.civilian !== 'boolean') fail('Role needs explicit civilian status');
    loadout(role, role.civilian);
    for (const body of role.bodyAlternatives) known(data.bodies, body, 'alternative body');
  }
  for (const npc of Object.values(data.npcs)) loadout(npc, known(data.roles, npc.role, 'NPC role').civilian);
  if (sources.parts) {
    same(Object.keys(data.bodies), sources.parts.bodies, 'body coverage');
    same(Object.values(data.weapons).map(w => w.modelId).filter((id, i, all) => all.indexOf(id) === i), sources.parts.handProps, 'hand-prop coverage');
  }
  if (sources.professions) for (const id of sources.professions) known(data.roles, id, 'profession');
  if (sources.npcKeys) same(Object.keys(data.npcs), sources.npcKeys, 'mission NPC coverage');
  return data;
}

export function createArmor(data, { profileId, instanceId, remainingHp }) {
  const maxHp = known(data.armor, profileId, 'armor').bonusHp;
  if (typeof instanceId !== 'string' || !instanceId.trim()) fail('Armor needs a persistent test instance ID');
  const hp = remainingHp ?? maxHp; integer(hp, 0, maxHp, 'remaining armor HP');
  return { instanceId, profileId, hp, maxHp };
}

export function createCombatant(data, { id, primary = null, secondary = null, armor = null, health = data.rules.baseHp }) {
  if (typeof id !== 'string' || !id.trim()) fail('Combatant needs an ID');
  integer(health, 0, data.rules.baseHp, 'health');
  for (const weapon of [primary, secondary]) if (weapon !== null && known(data.weapons, weapon, 'weapon').kind !== 'WEAPON') fail('Cannot equip a work/support tool as a weapon');
  if (primary !== null && primary === secondary) fail('Weapon slots must be distinct');
  if (armor) {
    const expected = createArmor(data, { profileId: armor.profileId, instanceId: armor.instanceId, remainingHp: armor.hp });
    if (expected.maxHp !== armor.maxHp) fail('Armor max HP must match its profile');
  }
  return { id, health, primary, secondary, armor: armor ? { ...armor } : null };
}

export function hitPoints(data, actor) {
  createCombatant(data, actor);
  return { current: actor.health === 0 ? 0 : actor.health + (actor.armor?.hp ?? 0), maximum: data.rules.baseHp + (actor.armor?.maxHp ?? 0), condition: actor.health === 0 ? 'DOWN' : 'ACTIVE' };
}

export function resolveAttack(data, attacker, target, slot = 'primary') {
  createCombatant(data, attacker); createCombatant(data, target);
  if (!data.rules.weaponSlots.includes(slot)) fail('Choose primary or secondary');
  if (attacker.id === target.id || attacker.health === 0) fail('A downed actor or self-target cannot attack');
  const weaponId = attacker[slot];
  if (weaponId === null) fail('Selected weapon slot is empty');
  const weapon = known(data.weapons, weaponId, 'weapon');
  const actor = createCombatant(data, target);
  const attemptedDamage = target.health === 0 ? 0 : weapon.damage;
  const armorDamage = Math.min(actor.armor?.hp ?? 0, attemptedDamage);
  if (actor.armor) actor.armor.hp -= armorDamage;
  const healthDamage = Math.min(actor.health, attemptedDamage - armorDamage);
  actor.health -= healthDamage;
  return { actor, weaponId, attemptedDamage, armorDamage, healthDamage, overkill: attemptedDamage - armorDamage - healthDamage,
    condition: actor.health === 0 ? 'DOWN' : 'ACTIVE' };
}
