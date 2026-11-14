import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {validateRooms} from '../../demos/shared/js/rooms.js';
import {buildSnapshot} from './bootstrap-snapshot.mjs';
import {validateWorkshopSalvage} from '../../demos/shared/js/workshop-salvage.mjs';
const read=n=>JSON.parse(readFileSync(new URL('../../demos/shared/data/'+n+'.json',import.meta.url),'utf8'));
test('every authored Missing Operative Recipe and dialogue entry has a runtime adapter',()=>{
 const s=buildSnapshot(),m=read('offworld/missing-operative-001.finalized');const ids=new Set([...s.mission.travel.field.actions,...s.mission.travel.field.doorRecipes,...s.missionCare.recipes,...s.missionCargo.additionalCaches.map(c=>c.collection),s.missionCargo.reveal,s.missionRescue.requirements].map(a=>a.id));
 assert.deepEqual(m.recipes.filter(r=>!ids.has(r.recipeInstanceId)).map(r=>r.recipeInstanceId),[]);
 const component=s.missionCargo.additionalCaches.find(c=>c.containerId==='advanced-component-01');assert.equal(component.visibility,undefined);assert.deepEqual(component.collection.condition,{Kind:'INSTANCE_STATE',InstanceId:'mining-system-01',Field:'powerFeedIsolated',Value:'true',Conditions:[]});assert.equal(s.missionCargo.additionalCaches.find(c=>c.containerId==='lab-mounted-rifle-01').visibility.Kind,'KNOWLEDGE_PRESENT');
 for(const scene of m.dialogueScenes){const actual=s.mission.travel.conversations.find(c=>c.id===scene.dialogueSceneId);assert(actual,scene.dialogueSceneId);assert.deepEqual(actual.nodes.map(n=>n.id),scene.nodes.map(n=>n.nodeId));for(const n of scene.nodes)assert.deepEqual(actual.nodes.find(x=>x.id===n.nodeId).responses.map(r=>r.id),(n.responses??[]).map(r=>r.responseId));}
});
test('salvage projection uses the shared item capability and explicit conservative output',()=>{
 const s=buildSnapshot(),data=read('workshop-salvage-prototype');assert.deepEqual(s.workshopSalvage,{...data,recipes:data.recipes.map(r=>({...r,itemCapacity:2,concurrentProjects:1}))});assert.equal(read('item').SIM_MINING_COMPONENT.processCompatibility.salvage,true);assert.deepEqual(data.recipes[0].outputs,{M1:10});assert.equal(data.recipes[0].durationTicks,2);assert(s.previousSalvageCargo);
});
test('salvage contracts reject duplicate targets, unknown outputs and non-salvage subjects',()=>{
 const data=read('workshop-salvage-prototype'),context={items:read('item'),rooms:validateRooms(read('rooms_schema')),resources:Object.values(read('resource-cargo-economy').families).flat()};
 // Rooms are an authored list; the exporter validates the same canonical catalog.
 const rows=Array.isArray(context.rooms)?context.rooms:Object.values(context.rooms);context.rooms=rows;
 assert.doesNotThrow(()=>validateWorkshopSalvage(data,context));
 for(const mutate of [d=>d.recipes.push(structuredClone(d.recipes[0])),d=>d.recipes[0].outputs={X9:10},d=>d.recipes[0].outputs.M1=-1,d=>d.recipes[0].itemId='SIM_INTEL_ARCHIVE',d=>d.recipes[0].minimumTier=4]){const bad=structuredClone(data);mutate(bad);assert.throws(()=>validateWorkshopSalvage(bad,context));}
});
