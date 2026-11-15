import {generateMap, sourceRequirements, validateGeneratedMap} from './generator.mjs';

const bounds = stage => ({x: Math.min(...stage.cells.map(c => c.x)), y: Math.min(...stage.cells.map(c => c.y))});
const inside = (stage, p) => stage?.cells.some(c => c.x === Math.floor(p.x) && c.y === Math.floor(p.y));

// Bind presentation geometry only. Every gameplay contract and identity remains
// authored; a generated nominal edge never becomes an executable mission door.
export function bindMissionContent(source, preview, fallbackPositions = {}) {
  const diagnostics = preview.status === 'VALID' ? validateGeneratedMap(preview, preview.request) : ['No valid geometry to bind.'];
  if (diagnostics.length) return {status:'BLOCKED', diagnostics};
  const mission = structuredClone(source), placements = new Map(preview.trace.placements.map(p => [p.stageId, p.room]));
  const shifts = new Map(), instances = [], markers = [];
  for (const stage of mission.stages) {
    const generated = preview.document.stages.find(s => s.stageId === stage.stageId), room = placements.get(stage.stageId);
    if (!generated || !room) { diagnostics.push('Missing authored Stage ' + stage.stageId); continue; }
    const old = bounds(stage); shifts.set(stage.stageId, {x:room.x-old.x, y:room.y-old.y, localX:room.x, localY:room.y});
    stage.cells = structuredClone(generated.cells);
  }
  if (diagnostics.length) return {status:'BLOCKED', diagnostics};
  for (const instance of mission.instances) {
    const original = source.instances.find(i => i.instanceId === instance.instanceId);
    const point = original.mapPosition ?? fallbackPositions[instance.instanceId];
    if (!point) { diagnostics.push('No authored or existing presentation position for ' + instance.instanceId); continue; }
    const delta=shifts.get(instance.stageId);
    instance.mapPosition = {x:point.x+delta.x, y:point.y+delta.y};
    if (!inside(mission.stages.find(s=>s.stageId===instance.stageId),instance.mapPosition)) diagnostics.push('Instance outside generated room: ' + instance.instanceId);
    instances.push({instanceId:instance.instanceId, stageId:instance.stageId, position:instance.mapPosition, positionSource:original.mapPosition?'AUTHORED':'EXISTING_PRESENTATION'});
  }
  const presentation = structuredClone(source.mapPresentation ?? {version:1, markerTypes:[], markers:[], doorAnchors:[]});
  for (const marker of presentation.markers) {
    const delta=shifts.get(marker.stageId), origin=bounds(mission.stages.find(s=>s.stageId===marker.stageId));
    // Markers are relative to the footprint minimum, which can differ from the
    // content rectangle when a Stage owns a corridor extending to its left/top.
    marker.x += delta.localX-origin.x; marker.y += delta.localY-origin.y;
    markers.push(structuredClone(marker));
  }
  presentation.doorAnchors = [];
  for (const edge of mission.transitions) {
    const geometry=preview.document.transitions.find(e=>e.fromStageId===edge.fromStageId&&e.toStageId===edge.toStageId || e.toStageId===edge.fromStageId&&e.fromStageId===edge.toStageId);
    if (!geometry) { diagnostics.push('Authored door has no generated boundary: ' + edge.transitionId); continue; }
    const anchor=preview.document.mapPresentation.doorAnchors.find(a=>a.transitionId===geometry.transitionId), forward=geometry.fromStageId===edge.fromStageId;
    edge.directionFrom=geometry[forward?'directionFrom':'directionTo']; edge.directionTo=geometry[forward?'directionTo':'directionFrom'];
    presentation.doorAnchors.push({transitionId:edge.transitionId, fromCell:structuredClone(anchor[forward?'fromCell':'toCell']), toCell:structuredClone(anchor[forward?'toCell':'fromCell'])});
  }
  if (preview.trace.hallways?.blockedDoorIds.length || preview.trace.hallways?.hiddenPassages.length)
    diagnostics.push('Preview hidden/blocked states require authored access bindings; they cannot replace mission door rules.');
  mission.map=structuredClone(preview.document.map); mission.mapPresentation=presentation;
  return {status:diagnostics.length?'BLOCKED':'GEOMETRY_BOUND', diagnostics, mission, instances, markers,
    notes:['Only authored transitions are retained; extra nominal edges stay walled.', 'Relocated coordinates preserve local offsets, payloads and activity relationships.'],
    clearance:{status:'PENDING',diagnostics:['Run the lab FurnitureNavigation clearance check before export.']}};
}

export function findCompatibleMap(source, seed, fallbackPositions = {}, limit = 4096) {
  for (let attempt=0;attempt<limit;attempt++) {
    const preview=generateMap({...sourceRequirements(source), seed:String(seed)+':'+attempt, pattern:'ADJACENT'});
    if (preview.status!=='VALID' || !source.transitions.every(e=>preview.document.transitions.some(g=>
      g.fromStageId===e.fromStageId&&g.toStageId===e.toStageId || g.fromStageId===e.toStageId&&g.toStageId===e.fromStageId))) continue;
    const binding=bindMissionContent(source,preview,fallbackPositions);
    if (binding.status==='GEOMETRY_BOUND') return {...preview, binding,
      trace:{...preview.trace,contentSearch:{requestedSeed:seed,attempt,limit}}};
  }
  return {status:'UNSATISFIED',playable:false,trace:{diagnostics:['No content-compatible ADJACENT layout found in '+limit+' deterministic candidates. Authored door dependencies were not relaxed.']}};
}
