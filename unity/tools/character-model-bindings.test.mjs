import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {validateBindings} from './character-model-bindings.mjs';
const read=p=>JSON.parse(readFileSync(new URL('../../'+p,import.meta.url),'utf8'));
const bindings=read('demos/shared/data/character-model-bindings.json'),roster=read('unity/StargateOrionis/Assets/Orionis/Data/Generated/bootstrap.json').units,parts=read('artwork/toon-soldiers-proof/parts-catalog.json'),mission=read('demos/shared/data/offworld/missing-operative-001.finalized.json');
test('authored character bindings cover every Unit and mission NPC with explicit heads and equipment sources',()=>{assert.deepEqual(validateBindings(bindings,roster,parts,mission),{units:54,npcs:16,heads:24});assert(new Set(Object.values(bindings.units).map(u=>u.presentation)).size===2);});
test('binding validation rejects implicit equipment grants, missing identities and incompatible head presentation',()=>{for(const mutate of [b=>b.units['unit-1'].weaponModel='weapon_assault_rifle_A',b=>delete b.npcs['mcguffin-01'],b=>b.units['unit-1'].presentation='MALE',b=>b.units['unit-1'].head='unknown']){const b=structuredClone(bindings);mutate(b);assert.throws(()=>validateBindings(b,roster,parts,mission));}});
