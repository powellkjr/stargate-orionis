import {hallwayLayout, validateHallways} from './hallways.mjs';
import {canonical, compare, namedRandom, ALGORITHM} from '../mission-author/determinism.mjs';

export const MAP_ALGORITHM = 'orionis-local-layout-2';
export const PATTERNS = Object.freeze(['HALLWAY', 'ADJACENT', 'OPEN']);
const directions = [[0, -1, 'NORTH', 'SOUTH'], [1, 0, 'EAST', 'WEST'], [0, 1, 'SOUTH', 'NORTH'], [-1, 0, 'WEST', 'EAST']];
const key = (x, y) => x + ',' + y;
const rectangle = (x, y, width, height) => Array.from({length: height}, (_, row) =>
  Array.from({length: width}, (_, col) => ({x: x + col, y: y + row}))).flat();
const rejectUnknown = (object, fields, label) => {
  for (const field of Object.keys(object)) if (!fields.includes(field)) throw Error(label + ': unsupported constraint ' + field);
};

export function validateRequest(input) {
  if (!input || typeof input !== 'object' || Array.isArray(input)) throw Error('A generation request is required.');
  rejectUnknown(input, ['seed', 'pattern', 'entryStageId', 'stages', 'maxWidth', 'maxHeight'], 'request');
  if (!(typeof input.seed === 'string' && input.seed.length || Number.isSafeInteger(input.seed))) throw Error('Seed must be a nonempty string or safe integer.');
  if (!PATTERNS.includes(input.pattern)) throw Error('Unsupported layout pattern.');
  if (!Array.isArray(input.stages) || !input.stages.length || input.stages.length > 32) throw Error('M1 supports 1–32 required Stages.');
  const ids = new Set();
  for (const stage of input.stages) {
    rejectUnknown(stage, ['stageId', 'archetypeId', 'width', 'height', 'label'], 'stage');
    if (typeof stage.stageId !== 'string' || !stage.stageId.trim() || ids.has(stage.stageId)) throw Error('Stage IDs must be nonempty and unique.');
    if (typeof stage.archetypeId !== 'string' || !stage.archetypeId.trim()) throw Error('An authored Stage archetype is required.');
    if (![stage.width, stage.height].every(n => Number.isInteger(n) && n > 0 && n <= 32)) throw Error('Stage minimum dimensions must be integers from 1 to 32.');
    ids.add(stage.stageId);
  }
  if (!ids.has(input.entryStageId)) throw Error('The entry Stage must be required.');
  const request = structuredClone({...input, maxWidth: input.maxWidth ?? 128, maxHeight: input.maxHeight ?? 128});
  if (![request.maxWidth, request.maxHeight].every(n => Number.isInteger(n) && n > 0 && n <= 128)) throw Error('Map bounds must be integers from 1 to 128.');
  request.stages.sort((a, b) => compare(a.stageId, b.stageId));
  return request;
}

// A generated nominal graph and its embedding are resolved together. Corridors
// belong to their endpoint Stage footprints, so no unauthored transit Stage is created.
function candidate(request, attempt) {
  const identity = {algorithm: MAP_ALGORITHM, request};
  const random = namedRandom(identity, 'graph', 'placement:' + attempt);
  const ordered = [request.stages.find(s => s.stageId === request.entryStageId)];
  const remaining = request.stages.filter(s => s.stageId !== request.entryStageId);
  while (remaining.length) ordered.push(remaining.splice(Math.floor(random() * remaining.length), 1)[0]);
  if (request.pattern === 'HALLWAY') return hallwayLayout(request, ordered, random);
  const sites = [{stage: ordered[0], x: 0, y: 0}], occupied = new Set(['0,0']), edges = [];
  for (const stage of ordered.slice(1)) {
    const frontier = sites.flatMap((site, index) => directions.map(([dx, dy, from, to]) =>
      ({x: site.x + dx, y: site.y + dy, parent: index, from, to}))).filter(p => !occupied.has(key(p.x, p.y)));
    frontier.sort((a, b) => a.y - b.y || a.x - b.x || a.parent - b.parent);
    const chosen = frontier[Math.floor(random() * frontier.length)];
    edges.push({a: chosen.parent, b: sites.length, from: chosen.from, to: chosen.to});
    sites.push({stage, x: chosen.x, y: chosen.y});
    occupied.add(key(chosen.x, chosen.y));
  }
  // Preserve useful cycles where the planar arrangement offers an extra border.
  for (let a = 0; a < sites.length; a++) for (let b = a + 1; b < sites.length; b++) {
    const direction = directions.find(([dx, dy]) => sites[b].x - sites[a].x === dx && sites[b].y - sites[a].y === dy);
    if (direction && !edges.some(e => e.a === a && e.b === b || e.a === b && e.b === a))
      edges.push({a, b, from: direction[2], to: direction[3]});
  }
  const gap = request.pattern === 'HALLWAY' ? 4 : 0;
  const width = Math.max(...ordered.map(s => s.width)) + gap;
  const height = Math.max(...ordered.map(s => s.height)) + gap;
  const minX = Math.min(...sites.map(s => s.x)), minY = Math.min(...sites.map(s => s.y));
  const map = {width: (Math.max(...sites.map(s => s.x)) - minX + 1) * width,
    height: (Math.max(...sites.map(s => s.y)) - minY + 1) * height};
  if (map.width > request.maxWidth || map.height > request.maxHeight) return null;
  const cells = sites.map(site => {
    site.x = (site.x - minX) * width;
    site.y = (site.y - minY) * height;
    const w = gap ? site.stage.width : width, h = gap ? site.stage.height : height;
    const x = site.x + Math.floor((width - w) / 2), y = site.y + Math.floor((height - h) / 2);
    site.room = {x, y, width: w, height: h};
    return new Map(rectangle(x, y, w, h).map(c => [key(c.x, c.y), c]));
  });
  const transitions = [], anchors = [];
  for (const edge of edges) {
    const a = sites[edge.a], b = sites[edge.b], [dx, dy] = directions.find(d => d[2] === edge.from);
    const fromCell = {x: a.x + Math.floor(width / 2), y: a.y + Math.floor(height / 2)};
    if (dx) fromCell.x = a.x + (dx > 0 ? width - 1 : 0);
    else fromCell.y = a.y + (dy > 0 ? height - 1 : 0);
    const toCell = {x: fromCell.x + dx, y: fromCell.y + dy};
    if (gap) for (const [index, site, end] of [[edge.a, a, fromCell], [edge.b, b, toCell]]) {
      let x = site.room.x + Math.floor(site.room.width / 2), y = site.room.y + Math.floor(site.room.height / 2);
      const add = () => cells[index].set(key(x, y), {x, y});
      add();
      while (x !== end.x) { x += Math.sign(end.x - x); add(); }
      while (y !== end.y) { y += Math.sign(end.y - y); add(); }
    }
    const id = 'generated-link-' + (transitions.length + 1);
    transitions.push({transitionId: id, fromStageId: a.stage.stageId, toStageId: b.stage.stageId,
      directionFrom: edge.from, directionTo: edge.to});
    anchors.push({transitionId: id, fromCell, toCell});
  }
  return {map, stages: sites.map((site, index) => ({stageId: site.stage.stageId, archetypeId: site.stage.archetypeId,
    playerLabel: site.stage.label ?? site.stage.stageId, cells: [...cells[index].values()].sort((a, b) => a.y - b.y || a.x - b.x)})),
    transitions, anchors, placements: sites.map(site => ({stageId: site.stage.stageId, room: site.room}))};
}

export function validateGeneratedMap(result, rawRequest) {
  const request = validateRequest(rawRequest), errors = [], {document} = result;
  if (!document?.map || !Array.isArray(document.stages) || !Array.isArray(document.transitions)) return ['Missing generated map.'];
  const stages = new Map(), occupied = new Set();
  if (document.map.width > request.maxWidth || document.map.height > request.maxHeight ||
      ![document.map.width, document.map.height].every(n => Number.isInteger(n) && n > 0)) errors.push('Map exceeds requested bounds.');
  for (const stage of document.stages) {
    if (stages.has(stage.stageId) || !request.stages.some(s => s.stageId === stage.stageId && s.archetypeId === stage.archetypeId)) errors.push('Unexpected or duplicate Stage ' + stage.stageId);
    stages.set(stage.stageId, stage);
    if (!stage.cells.length) { errors.push('Empty Stage ' + stage.stageId); continue; }
    const local = new Set();
    for (const c of stage.cells) {
      const k = key(c.x, c.y);
      if (![c.x, c.y].every(Number.isInteger) || c.x < 0 || c.y < 0 || c.x >= document.map.width || c.y >= document.map.height || occupied.has(k)) errors.push('Invalid or overlapping cell ' + k);
      occupied.add(k); local.add(k);
    }
    const reached = new Set(), queue = [stage.cells[0]];
    for (let index = 0; index < queue.length; index++) {
      const c = queue[index], k = key(c.x, c.y);
      if (reached.has(k)) continue;
      reached.add(k);
      for (const [dx, dy] of directions) if (local.has(key(c.x + dx, c.y + dy)) && !reached.has(key(c.x + dx, c.y + dy))) queue.push({x: c.x + dx, y: c.y + dy});
    }
    if (reached.size !== local.size) errors.push('Disconnected footprint ' + stage.stageId);
  }
  if (request.stages.some(s => !stages.has(s.stageId))) errors.push('A required Stage is missing.');
  const anchors = document.mapPresentation?.doorAnchors ?? [], ids = new Set();
  const adjacency = new Map([...stages.keys()].map(id => [id, []]));
  for (const edge of document.transitions) {
    const a = stages.get(edge.fromStageId), b = stages.get(edge.toStageId);
    const direction = directions.find(d => d[2] === edge.directionFrom && d[3] === edge.directionTo);
    const matches = anchors.filter(p => p.transitionId === edge.transitionId);
    if (ids.has(edge.transitionId)) errors.push('Duplicate transition ID.');
    ids.add(edge.transitionId);
    const anchor = matches[0];
    if (!a || !b || a === b || !direction || matches.length !== 1 || !anchor?.fromCell || !anchor?.toCell) { errors.push('Invalid transition ' + edge.transitionId); continue; }
    if (!a.cells.some(c => c.x === anchor.fromCell.x && c.y === anchor.fromCell.y) ||
        !b.cells.some(c => c.x === anchor.toCell.x && c.y === anchor.toCell.y) ||
        anchor.toCell.x - anchor.fromCell.x !== direction[0] || anchor.toCell.y - anchor.fromCell.y !== direction[1]) errors.push('Invalid cardinal anchor ' + edge.transitionId);
    adjacency.get(a.stageId).push(b.stageId); adjacency.get(b.stageId).push(a.stageId);
  }
  if (anchors.length !== ids.size) errors.push('Unmatched transition anchors.');
  const visited = new Set(), queue = [request.entryStageId];
  for (let i = 0; i < queue.length; i++) if (!visited.has(queue[i])) { visited.add(queue[i]); queue.push(...(adjacency.get(queue[i]) ?? []).filter(id => !visited.has(id))); }
  if (request.stages.some(s => !visited.has(s.stageId))) errors.push('Required Stage is unreachable from entry.');
  for (const requirement of request.stages) {
    const room = result.trace?.placements?.find(p => p.stageId === requirement.stageId)?.room, stage = stages.get(requirement.stageId);
    if (!room || room.width < requirement.width || room.height < requirement.height ||
        rectangle(room.x, room.y, room.width, room.height).some(cell => !stage?.cells.some(c => c.x === cell.x && c.y === cell.y))) errors.push('Required content rectangle is missing for ' + requirement.stageId);
  }
  errors.push(...validateHallways(result));
  return [...new Set(errors)];
}

export function generateMap(rawRequest) {
  const request = validateRequest(rawRequest);
  for (let attempt = 0; attempt < 32; attempt++) {
    const layout = candidate(request, attempt);
    if (!layout) continue;
    const result = {format: 'orionis-map-generation-preview-1', status: 'VALID', playable: false, request,
      document: {mission: {missionId: 'map-preview', title: 'Generated topology preview'}, map: layout.map,
        stages: layout.stages, transitions: layout.transitions, instances: [],
        mapPresentation: {version: 1, markerTypes: [], markers: [], doorAnchors: layout.anchors}},
      trace: {algorithm: MAP_ALGORITHM, randomAlgorithm: ALGORITHM, attempt, pattern: request.pattern,
        entryStageId: request.entryStageId, placements: layout.placements, ...(layout.hallways ? {hallways: layout.hallways} : {}), nominalTransitionIds: layout.transitions.map(e => e.transitionId),
        diagnostics: ['Geometry preview. Mission content, locks, qualifications, and objective feasibility require a separate binding pass.'] }};
    const errors = validateGeneratedMap(result, request);
    if (errors.length) throw Error('Generator produced invalid topology: ' + errors.join('; '));
    return result;
  }
  return {format: 'orionis-map-generation-preview-1', status: 'UNSATISFIED', playable: false, request,
    trace: {algorithm: MAP_ALGORITHM, randomAlgorithm: ALGORITHM, diagnostics: ['No layout fits the requested bounds after 32 deterministic attempts.']}};
}

export function sourceRequirements(source) {
  return {entryStageId: source.gate.stageId, stages: source.stages.map(s => ({
    stageId: s.stageId, archetypeId: s.archetypeId, label: s.playerLabel ?? s.stageId,
    width: Math.max(...s.cells.map(c => c.x)) - Math.min(...s.cells.map(c => c.x)) + 1,
    height: Math.max(...s.cells.map(c => c.y)) - Math.min(...s.cells.map(c => c.y)) + 1
  }))};
}

export const replayKey = request => canonical({algorithm: MAP_ALGORITHM, request: validateRequest(request)});
