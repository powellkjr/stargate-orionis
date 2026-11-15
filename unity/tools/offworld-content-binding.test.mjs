import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {generateMap,sourceRequirements} from '../../demos/shared/map/generator.mjs';
import {bindMissionContent,findCompatibleMap} from '../../demos/shared/map/content-binding.mjs';
import {compileMission} from '../../demos/shared/offworld/mission.mjs';
import {mapLayout} from '../../demos/offworld-sandbox/map-layout.mjs';
import {validateMissionMap} from './mission-map-editor.mjs';
import {projectPackage} from './offworld-package.mjs';
const read = p=>JSON.parse(readFileSync(new URL('../../'+p,import.meta.url)));
const source=read('demos/shared/data/offworld/last-transmission-001.finalized.json');
const catalog={...read('demos/shared/data/offworld/archetypes.json'),itemDefinitions:read('demos/shared/data/item.json')};
const positions=Object.fromEntries(Object.entries(mapLayout(compileMission(source,catalog),{units:[],activeWork:[]}).points).map(([id,p])=>[id,{x:p.x/100,y:p.y/100}]));
const geometry=()=>generateMap({...sourceRequirements(source),pattern:'ADJACENT',seed:'m1b:369'});

test('compatible handoff preserves every nongeometry authored field and projects through the existing package gate',()=>{
  const before=structuredClone(source), preview=geometry(), binding=bindMissionContent(source,preview,positions);
  assert.equal(binding.status,'GEOMETRY_BOUND');
  assert.deepEqual(binding.diagnostics,[]);
  const actual=structuredClone(binding.mission), expected=structuredClone(source);
  for(const doc of [actual,expected]) {
    delete doc.map;delete doc.mapPresentation;
    for(const s of doc.stages) delete s.cells;
    for(const i of doc.instances) delete i.mapPosition;
    for(const e of doc.transitions){delete e.directionFrom;delete e.directionTo;}
  }
  assert.deepEqual(actual,expected);
  validateMissionMap(binding.mission);
  const projected=projectPackage(compileMission(binding.mission,catalog),[],catalog.itemDefinitions);
  assert.equal(projected.mission.id,source.mission.missionId);
  for (const anchor of binding.mission.mapPresentation.doorAnchors) {
    const door=projected.missionMap.doors.find(d=>d.id===anchor.transitionId);
    assert.deepEqual(door.fromCell,anchor.fromCell);assert.deepEqual(door.toCell,anchor.toCell);assert.equal(door.provisional,false);
  }
  assert.deepEqual(source,before);
  assert.equal(binding.mission.transitions.length,source.transitions.length);
  assert(binding.mission.transitions.every(e=>source.transitions.some(s=>s.transitionId===e.transitionId)));
});

test('instance positions and keyed furniture/activity offsets survive corridor footprint origins',()=>{
  const authored=structuredClone(source), stage=authored.stages[0], old={x:Math.min(...stage.cells.map(c=>c.x)),y:Math.min(...stage.cells.map(c=>c.y))};
  authored.mapPresentation={version:1,doorAnchors:[],markerTypes:[{id:'test-furniture',label:'Test',kind:'FURNITURE',width:.3,depth:.3},{id:'test-actor',label:'Test',kind:'ACTOR_DESTINATION',width:.2,depth:.2}],markers:[
    {id:'furniture',label:'Test',typeId:'test-furniture',stageId:stage.stageId,x:.5,y:.5,facing:90},
    {id:'activity',label:'Test',typeId:'test-actor',stageId:stage.stageId,x:.9,y:.5,facing:270,furnitureMarkerId:'furniture'}]};
  const preview=generateMap({...sourceRequirements(authored),seed:'binding',pattern:'HALLWAY'});
  const binding=bindMissionContent(authored,preview,positions), room=preview.trace.placements.find(p=>p.stageId===stage.stageId).room;
  const newOrigin={x:Math.min(...preview.document.stages.find(s=>s.stageId===stage.stageId).cells.map(c=>c.x)),y:Math.min(...preview.document.stages.find(s=>s.stageId===stage.stageId).cells.map(c=>c.y))};
  const [f,a]=binding.markers;
  assert.equal(f.x+newOrigin.x,room.x+.5);assert.equal(f.y+newOrigin.y,room.y+.5);
  assert(Math.abs(a.x-f.x-.4)<1e-8);assert.equal(a.furnitureMarkerId,f.id);assert.equal(a.facing,270);
  const i=binding.instances.find(i=>i.instanceId===source.gate.instanceId), p=source.instances.find(i=>i.instanceId===source.gate.instanceId).mapPosition??positions[source.gate.instanceId];
  assert.equal(i.position.x,room.x+p.x-old.x);
});

test('incompatible hallway doors and unbound hidden preview states fail closed',()=>{
  const preview=generateMap({...sourceRequirements(source),seed:'binding',pattern:'HALLWAY'}), binding=bindMissionContent(source,preview,positions);
  assert.equal(binding.status,'BLOCKED');
  assert(binding.diagnostics.some(d=>d.includes('door has no generated boundary')));
  assert(binding.diagnostics.some(d=>d.includes('authored access bindings')));
});

test('content-compatible search is deterministic and bounded without relaxing door dependencies',()=>{
  const a=findCompatibleMap(source,'m1b',positions,400), b=findCompatibleMap(source,'m1b',positions,400);
  assert.deepEqual(a,b);assert.equal(a.binding.status,'GEOMETRY_BOUND');assert.equal(a.trace.contentSearch.attempt,369);
  assert.equal(findCompatibleMap(source,'m1b',positions,1).status,'UNSATISFIED');
});

test('missing instance positions and invalid input geometry block a handoff',()=>{
  assert.equal(bindMissionContent(source,geometry()).status,'BLOCKED');
  const broken=geometry();broken.document.mapPresentation.doorAnchors[0].toCell.x+=10;
  assert.equal(bindMissionContent(source,broken,positions).status,'BLOCKED');
});

test('package projection rejects invalid and duplicate explicit anchors',()=>{
  const binding=bindMissionContent(source,geometry(),positions), compiled=compileMission(binding.mission,catalog);
  const invalid=structuredClone(compiled);invalid.mapPresentation.doorAnchors[0].toCell.x+=10;
  assert.throws(()=>projectPackage(invalid,[],catalog.itemDefinitions),/Invalid authored door anchor/);
  const duplicate=structuredClone(compiled);duplicate.mapPresentation.doorAnchors.push(duplicate.mapPresentation.doorAnchors[0]);
  assert.throws(()=>projectPackage(duplicate,[],catalog.itemDefinitions),/Duplicate authored door anchor/);
});
