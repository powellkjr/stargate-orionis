import { validateProposal } from '../../demos/shared/js/character-loadout-balance.mjs';
export function projectCharacterCombat(proposal, policy) {
  validateProposal(proposal);
  if (policy.format !== 'orionis-character-combat-policy-1' || policy.contentStatus !== 'APPROVED_PROVISIONAL' || policy.defaults !== 'character-loadout-balance.proposal.json' || policy.baseHp !== proposal.rules.baseHp)
    throw Error('Invalid approved combat policy');
  if(Object.keys(policy.npcDamageByRole).sort().join()!=='CAPTAIN,GUARD,OVERSEER'||Object.values(policy.npcDamageByRole).some(n=>!Number.isInteger(n)||n<1||n>1000))throw Error('Invalid NPC threat damage');
  const weapon = (id, damage) => id === null ? null : { id, label: proposal.weapons[id].label, model: proposal.weapons[id].modelId, damage: damage ?? proposal.weapons[id].damage };
  const kit = (id, role, row) => {
    const civilian = proposal.roles[role].civilian;
    const damage = civilian ? null : policy.npcDamageByRole[role];
    if (!civilian && !['SOLDIER','SCOUT','TECHNICIAN','SCIENTIST','MEDIC','DIPLOMAT'].includes(role) && (!Number.isInteger(damage) || damage < 1)) throw Error('Missing NPC threat damage');
    const armor = proposal.armor[row.armor].bonusHp;
    return { actorId: id, primary: civilian ? null : weapon(row.primary, damage), secondary: civilian ? null : weapon(row.secondary, damage),
      armorId: row.armor, armorInstanceId: 'mission-kit/' + id + '/armor', armorMax: armor, armorHp: armor, health: policy.baseHp };
  };
  return { format: 'orionis-playable-character-loadouts-1',
    armorHp: Object.fromEntries(Object.entries(proposal.armor).map(([id,a])=>[id,a.bonusHp])),
    weapons: Object.fromEntries(Object.keys(proposal.weapons).filter(id=>proposal.weapons[id].kind==='WEAPON').map(id=>[id,weapon(id)])),
    roles: Object.fromEntries(Object.entries(proposal.roles).map(([id,row])=>[id,kit(id,id,row)])),
    npcs: Object.fromEntries(Object.entries(proposal.npcs).map(([id,row])=>[id,kit(id,row.role,row)])) };
}
