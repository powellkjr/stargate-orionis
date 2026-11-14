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
