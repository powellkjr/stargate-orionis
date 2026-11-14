import {readFileSync} from 'node:fs';
import {resolve} from 'node:path';
import {fileURLToPath, pathToFileURL} from 'node:url';
import {compileMission, directions} from '../../demos/shared/offworld/mission.mjs';

const root = fileURLToPath(new URL('../../', import.meta.url));
const read = path => JSON.parse(readFileSync(resolve(root, path), 'utf8'));
const schema = read('demos/shared/data/mission-map-presentation.schema.json');
const catalog = () => ({...read('demos/shared/data/offworld/archetypes.json'), itemDefinitions: read('demos/shared/data/item.json')});
const inside = (room, x, y) => room?.cells?.some(c => c.x === Math.floor(x) && c.y === Math.floor(y));

// This metadata's schema uses only these JSON Schema keywords. Fail closed on
// schema changes so the authoring gate cannot silently ignore a new constraint.
export function validateShape(value, rule = schema, path = 'mapPresentation') {
  const allowed = new Set(['$schema', '$id', '$defs', '$ref', 'title', 'description', 'type', 'additionalProperties', 'required', 'properties', 'items', 'const', 'enum', 'minLength', 'pattern', 'minimum', 'exclusiveMinimum', 'exclusiveMaximum']);
  for (const key of Object.keys(rule)) if (!allowed.has(key)) throw Error(`Unsupported presentation schema keyword ${key}`);
  if (rule.$ref) return validateShape(value, schema.$defs[rule.$ref.split('/').at(-1)], path);
  const fail = message => {throw Error(`${path}: ${message}`);};
  if (rule.type) {
    const valid = rule.type === 'object' ? value !== null && typeof value === 'object' && !Array.isArray(value)
      : rule.type === 'array' ? Array.isArray(value) : rule.type === 'integer' ? Number.isInteger(value)
      : rule.type === 'number' ? Number.isFinite(value) : typeof value === rule.type;
    if (!valid) fail(`expected ${rule.type}`);
  }
  if ('const' in rule && value !== rule.const || rule.enum && !rule.enum.includes(value)) fail('unsupported value');
  if (typeof value === 'string' && (value.length < (rule.minLength ?? 0) || rule.pattern && !new RegExp(rule.pattern).test(value))) fail('invalid text');
  if (typeof value === 'number' && (!Number.isFinite(value) || value < (rule.minimum ?? -Infinity) || value <= (rule.exclusiveMinimum ?? -Infinity) || value >= (rule.exclusiveMaximum ?? Infinity))) fail('number outside permitted range');
  if (rule.type === 'object') {
    for (const key of rule.required ?? []) if (!Object.hasOwn(value, key)) fail(`missing ${key}`);
    for (const [key, child] of Object.entries(value)) {
      if (rule.properties?.[key]) validateShape(child, rule.properties[key], path + '.' + key);
      else if (rule.additionalProperties === false) fail(`unknown field ${key}`);
    }
  }
  if (rule.type === 'array') value.forEach((child, index) => validateShape(child, rule.items, `${path}[${index}]`));
}
export function markerFits(room, marker, type) {
  const minX = Math.min(...room.cells.map(c => c.x)), minY = Math.min(...room.cells.map(c => c.y));
  const maxX = Math.max(...room.cells.map(c => c.x)) + 1, maxY = Math.max(...room.cells.map(c => c.y)) + 1;
  const x = minX + marker.x, y = minY + marker.y, w = type.width / 2, d = type.depth / 2;
  const c = Math.cos(marker.facing * Math.PI / 180), s = Math.sin(marker.facing * Math.PI / 180), epsilon = 1e-6;
  const ex = Math.abs(c) * w + Math.abs(s) * d, ey = Math.abs(s) * w + Math.abs(c) * d;
  if (x - ex < minX - epsilon || y - ey < minY - epsilon || x + ex > maxX + epsilon || y + ey > maxY + epsilon) return false;
  for (let yy = minY; yy < maxY; yy++) for (let xx = minX; xx < maxX; xx++) {
    if (inside(room, xx, yy)) continue;
    const dx = xx + .5 - x, dy = yy + .5 - y;
    if (Math.abs(dx) < ex + .5 - epsilon && Math.abs(dy) < ey + .5 - epsilon &&
      Math.abs(dx * c + dy * s) < w + .5 * (Math.abs(c) + Math.abs(s)) - epsilon &&
      Math.abs(-dx * s + dy * c) < d + .5 * (Math.abs(c) + Math.abs(s)) - epsilon) return false;
  }
  return true;
}
export function validatePresentation(raw) {
  if (!Object.hasOwn(raw, 'mapPresentation')) return;
  const p = raw.mapPresentation; validateShape(p);
  const unique = (rows, key) => {const seen = new Set(); for (const row of rows) {if (seen.has(row[key])) throw Error(`Duplicate ${key}: ${row[key]}`); seen.add(row[key]);}};
  unique(p.markerTypes, 'id'); unique(p.markers, 'id'); unique(p.doorAnchors, 'transitionId');
  for (const marker of p.markers) {
    const type = p.markerTypes.find(t => t.id === marker.typeId), room = raw.stages.find(r => r.stageId === marker.stageId);
    if (!room || !type) throw Error(`${marker.id}: missing room or marker type`);
    if (marker.instanceId && !raw.instances.some(i => i.instanceId === marker.instanceId && i.stageId === marker.stageId)) throw Error(`${marker.id}: bound instance must belong to its room`);
    if (marker.furnitureMarkerId) {
      const target = p.markers.find(m => m.id === marker.furnitureMarkerId), targetType = p.markerTypes.find(t => t.id === target?.typeId);
      if (type.kind !== 'ACTOR_DESTINATION' || target?.stageId !== marker.stageId || targetType?.kind !== 'FURNITURE') throw Error(`${marker.id}: furniture target must be a same-room FURNITURE marker on an actor destination`);
    }
    if (!markerFits(room, marker, type)) throw Error(`${marker.id}: rotated footprint extends outside its room`);
  }
  for (const anchor of p.doorAnchors) {
    const door = raw.transitions.find(d => d.transitionId === anchor.transitionId);
    const from = raw.stages.find(r => r.stageId === door?.fromStageId), to = raw.stages.find(r => r.stageId === door?.toStageId);
    const delta = directions[door?.directionFrom];
    if (!door || !delta || !inside(from, anchor.fromCell.x, anchor.fromCell.y) || !inside(to, anchor.toCell.x, anchor.toCell.y) ||
      anchor.toCell.x !== anchor.fromCell.x + delta[0] || anchor.toCell.y !== anchor.fromCell.y + delta[1]) throw Error(`${anchor.transitionId}: invalid door boundary anchor`);
  }
}
export function validateMissionMap(raw) {
  compileMission(raw, catalog()); validatePresentation(raw);
  return {missionId: raw.mission.missionId, rooms: raw.stages.length, doors: raw.transitions.length, markers: raw.mapPresentation?.markers.length ?? 0};
}
if (process.argv[1] && pathToFileURL(resolve(process.argv[1])).href === import.meta.url) {
  try {
    if (process.argv[2] !== 'validate' || !process.argv[3]) throw Error('Usage: node unity/tools/mission-map-editor.mjs validate <mission.json>');
    console.log(JSON.stringify({success: true, ...validateMissionMap(JSON.parse(readFileSync(resolve(process.argv[3]), 'utf8')))}));
  } catch (error) {console.error(error.message); process.exitCode = 1;}
}
