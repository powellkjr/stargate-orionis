import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {generateMap, sourceRequirements, validateGeneratedMap, PATTERNS, replayKey} from '../../demos/shared/map/generator.mjs';
const source = JSON.parse(readFileSync(new URL('../../demos/shared/data/offworld/missing-operative-001.finalized.json', import.meta.url)));
const input = {...sourceRequirements(source), seed: 'm1-review', pattern: 'HALLWAY'};

test('all three patterns replay across 100 seeds without changing required identities or source content', () => {
  const before = structuredClone(source);
  for (const pattern of PATTERNS) for (let seed = 0; seed < 100; seed++) {
    const request = {...input, pattern, seed};
    const result = generateMap(request);
    assert.equal(result.status, 'VALID');
    assert.deepEqual(validateGeneratedMap(result, request), []);
    assert.deepEqual(generateMap(request), result);
    assert.equal(result.playable, false);
    assert.deepEqual(result.document.stages.map(s => s.stageId).sort(), input.stages.map(s => s.stageId).sort());
  }
  assert.deepEqual(source, before);
});
test('canonical stage input order and named seed streams are stable', () => {
  const reordered = {...input, stages: [...input.stages].reverse()};
  assert.equal(replayKey(reordered), replayKey(input));
  assert.deepEqual(generateMap(input), generateMap(reordered));
  assert.notDeepEqual(generateMap({...input, seed: 'another'}).document, generateMap(input).document);
});
test('hallways preserve content rectangles and have narrow extensions while open and adjacent use direct borders', () => {
  const halls = generateMap(input);
  assert(halls.document.stages.some(s => s.cells.length > input.stages.find(r => r.stageId === s.stageId).width * input.stages.find(r => r.stageId === s.stageId).height));
  for (const pattern of ['ADJACENT', 'OPEN']) {
    const result = generateMap({...input, pattern});
    for (const stage of result.document.stages) {
      const xs = stage.cells.map(c => c.x), ys = stage.cells.map(c => c.y);
      assert.equal(stage.cells.length, (Math.max(...xs) - Math.min(...xs) + 1) * (Math.max(...ys) - Math.min(...ys) + 1));
    }
  }
});
test('impossible bounds and unsupported constraints return diagnostics without silently relaxing requirements', () => {
  const result = generateMap({...input, maxWidth: 1, maxHeight: 1});
  assert.equal(result.status, 'UNSATISFIED');
  assert.equal(result.document, undefined);
  assert.throws(() => generateMap({...input, party: []}), /unsupported constraint/);
  assert.throws(() => generateMap({...input, stages: [...input.stages, input.stages[0]]}), /unique/);
  assert.throws(() => generateMap({...input, entryStageId: 'absent'}), /entry Stage/);
});
test('independent validation detects disconnected graphs, overlaps, invalid anchors and missing content space', () => {
  const valid = generateMap(input);
  let result = structuredClone(valid);
  result.document.transitions = [];
  result.document.mapPresentation.doorAnchors = [];
  assert(validateGeneratedMap(result, input).some(e => e.includes('unreachable')));
  result = structuredClone(valid);
  result.document.stages[1].cells.push(result.document.stages[0].cells[0]);
  assert(validateGeneratedMap(result, input).some(e => e.includes('overlapping')));
  result = structuredClone(valid);
  result.document.mapPresentation.doorAnchors[0].toCell.x += 3;
  assert(validateGeneratedMap(result, input).some(e => e.includes('anchor')));
  result = structuredClone(valid);
  result.trace.placements[0].room.width = 0;
  assert(validateGeneratedMap(result, input).some(e => e.includes('content rectangle')));
});
test('single-stage requests are valid and unusual identifiers stay stable', () => {
  const request = {seed: 'é 北', pattern: 'OPEN', entryStageId: '__proto__',
    stages: [{stageId: '__proto__', archetypeId: 'stage_room_basic', width: 1, height: 1}]};
  const result = generateMap(request);
  assert.equal(result.status, 'VALID');
  assert.deepEqual(validateGeneratedMap(result, request), []);
});

test('hallway blocked rooms have hidden-only access and shortcuts never cross ordinary halls across both missions', () => {
  for (const name of ['missing-operative-001', 'last-transmission-001']) {
    const authored = JSON.parse(readFileSync(new URL('../../demos/shared/data/offworld/' + name + '.finalized.json', import.meta.url)));
    for (let seed = 0; seed < 100; seed++) {
      const request = {...sourceRequirements(authored), seed, pattern: 'HALLWAY'};
      const result = generateMap(request), halls = result.trace.hallways;
      assert.equal(result.status, 'VALID');
      assert.deepEqual(validateGeneratedMap(result, request), []);
      assert(halls.blockedDoorIds.length > 0);
      assert(halls.hiddenPassages.some(p => p.purpose === 'SHORTCUT'));
      assert(halls.junctions.length > 0);
      const ordinary = new Set(halls.ordinaryCells.map(c => c.x + ',' + c.y));
      for (const p of halls.hiddenPassages) for (const c of p.cells) assert(!ordinary.has(c.x + ',' + c.y));
      // Independently walk physical cell adjacency. Crossing Stage boundaries
      // is possible only at a nonblocked anchor; no nominal graph shortcut.
      const owners = new Map(result.document.stages.flatMap(s => s.cells.map(c => [c.x + ',' + c.y, s.stageId])));
      const visit = hidden => {
        const allowed = new Set();
        for (const a of result.document.mapPresentation.doorAnchors) {
          if (halls.blockedDoorIds.includes(a.transitionId) || !hidden && halls.hiddenPassages.some(p => p.transitionId === a.transitionId)) continue;
          const from = a.fromCell.x + ',' + a.fromCell.y, to = a.toCell.x + ',' + a.toCell.y;
          allowed.add(from + '>' + to); allowed.add(to + '>' + from);
        }
        const room = result.trace.placements.find(p => p.stageId === request.entryStageId).room;
        const queue = [room.x + ',' + room.y], seen = new Set(queue);
        for (const k of queue) {
          const [x,y] = k.split(',').map(Number);
          for (const [dx,dy] of [[1,0],[-1,0],[0,1],[0,-1]]) {
            const next = (x+dx) + ',' + (y+dy);
            if (!seen.has(next) && owners.has(next) && (owners.get(k) === owners.get(next) || allowed.has(k + '>' + next))) { seen.add(next); queue.push(next); }
          }
        }
        return new Set([...seen].map(k => owners.get(k)));
      };
      const all = visit(true), normal = visit(false);
      assert.equal(all.size, request.stages.length);
      for (const id of halls.blockedDoorIds) {
        const target = result.document.transitions.find(e => e.transitionId === id).toStageId;
        assert(!normal.has(target)); assert(all.has(target));
      }
    }
  }
});

test('hallway validation rejects severed, crossing and missing hidden entrances', () => {
  const valid = generateMap(input);
  let broken = structuredClone(valid);
  broken.trace.hallways.hiddenPassages[0].cells.splice(2, 1);
  assert(validateGeneratedMap(broken, input).some(e => e.includes('Disconnected hidden')));
  broken = structuredClone(valid);
  broken.trace.hallways.hiddenPassages[0].cells[1] = broken.trace.hallways.ordinaryCells[0];
  assert(validateGeneratedMap(broken, input).some(e => e.includes('crosses an ordinary')));
  broken = structuredClone(valid);
  const hiddenId = broken.trace.hallways.hiddenPassages[0].transitionId;
  broken.document.transitions = broken.document.transitions.filter(e => e.transitionId !== hiddenId);
  broken.document.mapPresentation.doorAnchors = broken.document.mapPresentation.doorAnchors.filter(a => a.transitionId !== hiddenId);
  assert(validateGeneratedMap(broken, input).some(e => e.includes('hidden-only entrance')));
});

test('small hallway requests do not invent extra rooms or block their only entrance', () => {
  for (let count = 1; count <= 4; count++) {
    const request = {...input, entryStageId: 'r0', stages: Array.from({length: count}, (_, i) => ({stageId:'r'+i, archetypeId:'stage_room_basic', width:1, height:1}))};
    const result = generateMap(request);
    assert.equal(result.status, 'VALID');
    assert.equal(result.document.stages.length, count);
    assert.deepEqual(validateGeneratedMap(result, request), []);
  }
});
