import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {projectCharacterCombat} from './character-combat-projection.mjs';
const read=p=>JSON.parse(fs.readFileSync(new URL('../../demos/shared/data/'+p,import.meta.url),'utf8'));
const proposal=read('character-loadout-balance.proposal.json'),policy=read('character-combat-policy.json');
test('approved projection keeps all professions and scoped NPCs while excluding cosmetic body fields',()=>{
 const result=projectCharacterCombat(proposal,policy);assert.equal(Object.keys(result.npcs).length,21);assert.equal(Object.keys(result.roles).length,13);
 assert.equal(result.roles.DIPLOMAT.primary.id,'weapon_handgun');
 for(const role of Object.values(result.roles)){assert(!Object.hasOwn(role,'body'));assert.equal(role.health,100);}
 assert.deepEqual(Object.values(result.armorHp),[0,15,25,50,75]);
});
test('civilian profiles remain unarmed and NPC threat damage is authored independently of party weapon power',()=>{
 const result=projectCharacterCombat(proposal,policy);
 assert.equal(result.roles.SOLDIER.primary.damage,24);assert.equal(result.npcs['missing-operative-001/guard-yard-01'].primary.damage,8);
 assert.equal(result.npcs['missing-operative-001/reynolds-01'].primary.damage,10);assert.equal(result.npcs['missing-operative-001/mcguffin-01'].primary.damage,9);
 for(const [key,npc] of Object.entries(proposal.npcs))if(proposal.roles[npc.role].civilian){assert.equal(result.npcs[key].primary,null);assert.equal(result.npcs[key].secondary,null);assert.equal(result.npcs[key].armorMax,0);}
});
test('unapproved or malformed combat policy cannot reach runtime projection',()=>{
 for(const edit of [p=>p.contentStatus='DRAFT',p=>p.npcDamageByRole.GUARD=1.5,p=>p.npcDamageByRole.CAPTAIN=-1,p=>delete p.npcDamageByRole.OVERSEER]){
 const bad=structuredClone(policy);edit(bad);assert.throws(()=>projectCharacterCombat(proposal,bad));}
});
