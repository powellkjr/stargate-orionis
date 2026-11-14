import test from 'node:test';
import assert from 'node:assert/strict';
import {importSourceColors} from './preload-personnel-colors.mjs';
test('original skin/uniform colors preload independently and preserve models, portraits and NPC edits',()=>{
 const data={version:1,revision:4,units:{'unit-1':{head:'keep-head',body:'keep-body',headTint:'#FFFFFF',bodyTint:'#123456',portraitImage:'keep-image'}},npcs:{'mission/npc':{bodyTint:'#ABCDEF',head:'keep-npc'}}};
 const original={units:{'unit-1':{portrait:{appearance:{skinColor:'#8d5b3c',uniformColor:'#3b4c57'}}}}};
 const before=structuredClone(data),result=importSourceColors(data,original);
 assert.equal(result.data.units['unit-1'].skinColor,'#8d5b3c');assert.equal(result.data.units['unit-1'].bodyTint,'#3b4c57');assert.equal(result.data.units['unit-1'].headTint,'#FFFFFF');
 assert.equal(result.data.units['unit-1'].head,'keep-head');assert.equal(result.data.units['unit-1'].body,'keep-body');assert.equal(result.data.units['unit-1'].portraitImage,'keep-image');
 assert.deepEqual(result.data.npcs,before.npcs);assert.deepEqual(data,before);assert.equal(result.data.revision,5);
 assert.equal(importSourceColors(result.data,original).data.revision,5);
 assert.throws(()=>importSourceColors(data,{units:{}}),/Missing original/);
});
