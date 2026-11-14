import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync, mkdtempSync, writeFileSync, rmSync} from 'node:fs';
import {tmpdir} from 'node:os';
import {join} from 'node:path';
import {spawnSync} from 'node:child_process';
import {validateMissionMap, validatePresentation, markerFits} from './mission-map-editor.mjs';

const fixture = name => JSON.parse(readFileSync(new URL(`../../demos/shared/data/offworld/${name}.finalized.json`, import.meta.url)));
const withMarkers = () => {
  const raw = fixture('missing-operative-001'); const room = raw.stages[0];
  raw.mapPresentation = {version: 1, markerTypes: [{id:'stand',label:'Talk destination',kind:'ACTOR_DESTINATION',width:.5,depth:.5},
    {id:'desk',label:'Wide desk',kind:'FURNITURE',width:2,depth:1}],
  markers:[{id:'arrival',label:'Arrival',typeId:'stand',stageId:room.stageId,x:.5,y:.5,facing:90}],doorAnchors:[]};
  return raw;
};
test('both authored missions validate without acquiring marker metadata or altering gameplay', () => {
  for (const name of ['missing-operative-001','last-transmission-001']) {
    const raw = fixture(name), before = structuredClone(raw);
    assert.equal(validateMissionMap(raw).missionId, name); assert.deepEqual(raw, before);
  }
});
test('marker types, room-local destinations, rotated furniture and selected door anchors validate', () => {
  const raw = withMarkers(), door = raw.transitions[0], from = raw.stages.find(s=>s.stageId===door.fromStageId), to = raw.stages.find(s=>s.stageId===door.toStageId);
  const cell = from.cells.find(a=>to.cells.some(b=>b.x===a.x && b.y===a.y-1));
  raw.mapPresentation.doorAnchors.push({transitionId:door.transitionId,fromCell:{...cell},toCell:{x:cell.x,y:cell.y-1}});
  raw.mapPresentation.markers.push({id:'desk-1',label:'Desk',typeId:'desk',stageId:from.stageId,x:1.5,y:1.5,facing:90});
  assert.equal(validateMissionMap(raw).markers, 2);
  const copy = JSON.parse(JSON.stringify(raw)); assert.deepEqual(copy,raw); validateMissionMap(copy);
});
test('save validation rejects broken gameplay references, geometry, anchors and marker bindings', () => {
  const cases = [
    m=>m.stages[0].cells.push({...m.stages[1].cells[0]}),
    m=>m.transitions[0].toStageId='absent',
    m=>m.objectives[0].completionCondition.instanceId='absent',
    m=>m.mapPresentation.markers[0].typeId='absent',
    m=>m.mapPresentation.markers[0].instanceId='absent',
    m=>m.mapPresentation.markers[0].x=30,
    m=>m.mapPresentation.markerTypes[0].width=10,
    m=>m.mapPresentation.markers.push({...m.mapPresentation.markers[0]}),
    m=>m.mapPresentation.version=2,
    m=>m.mapPresentation.markerTypes[0].width=0,
    m=>m.mapPresentation.markerTypes[0].kind='INVENTED_SERVICE',
    m=>m.mapPresentation.extra='unowned',
    m=>m.mapPresentation.doorAnchors.push({transitionId:m.transitions[0].transitionId,fromCell:{x:0,y:0},toCell:{x:1,y:0}}),
  ];
  for (const change of cases) {const raw=withMarkers(); change(raw); assert.throws(()=>validateMissionMap(raw));}
});
test('rotated footprints cannot bridge the missing cell of a concave room', () => {
  const room={cells:[{x:0,y:0},{x:1,y:0},{x:0,y:1}]};
  assert.equal(markerFits(room,{x:.5,y:.5,facing:45},{width:.5,depth:.5}),true);
  assert.equal(markerFits(room,{x:1,y:1,facing:45},{width:1.4,depth:.2}),false);
  assert.equal(markerFits(room,{x:.5,y:.5,facing:0},{width:1,depth:1}),true);
});
test('Missing Operative room sketches reuse the marker schema and valid instance/furniture references without changing gameplay', () => {
  const raw = fixture('missing-operative-001'), before = structuredClone(raw);
  const sketch = JSON.parse(readFileSync(new URL('../../demos/shared/data/map-presentation/missing-operative-001.json', import.meta.url)));
  const draft = structuredClone(raw); draft.mapPresentation = sketch;
  assert.equal(validateMissionMap(draft).markers, 63);
  assert.equal(new Set(sketch.markers.map(m=>m.stageId)).size, raw.stages.length);
  assert.deepEqual(raw,before);
  const approach=sketch.markers.find(m=>m.furnitureMarkerId);
  approach.furnitureMarkerId='absent'; assert.throws(()=>validatePresentation(draft),/furniture target/);
});
test('CLI reports validation failures without changing the input file, including paths with spaces', () => {
  const dir=mkdtempSync(join(tmpdir(),'mission map '));
  try {
    const file=join(dir,'draft mission.json'), raw=withMarkers();
    const before=JSON.stringify(raw); writeFileSync(file,before);
    const run=()=>spawnSync(process.execPath,[new URL('./mission-map-editor.mjs',import.meta.url).pathname.replace(/^\/([A-Za-z]:)/,'$1'),'validate',file],{encoding:'utf8'});
    let result=run(); assert.equal(result.status,0,result.stderr); assert.equal(JSON.parse(result.stdout).markers,1); assert.equal(readFileSync(file,'utf8'),before);
    raw.mapPresentation.markers[0].x=100; const invalid=JSON.stringify(raw); writeFileSync(file,invalid);
    result=run(); assert.notEqual(result.status,0); assert.match(result.stderr,/outside/); assert.equal(readFileSync(file,'utf8'),invalid);
  } finally {rmSync(dir,{recursive:true,force:true});}
});
