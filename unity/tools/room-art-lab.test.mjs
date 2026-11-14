import test from 'node:test';
import assert from 'node:assert/strict';
import { assetBrowserCatalog, stagedFiles, project } from './room-art-lab.mjs';
import { buildSnapshot } from './bootstrap-snapshot.mjs';
import { starterAssignments } from './room-art-starter-assets.mjs';
import { existsSync, readFileSync } from 'node:fs';
import { resolve } from 'node:path';

test('isolated lab stages every canonical room and exact authored geometry/join/tier values', () => {
  const files = stagedFiles();
  const catalog = JSON.parse(files.get('Assets/RoomArtLab/Editor/Generated/room-catalog.json'));
  const snapshot = buildSnapshot();
  assert.deepEqual(catalog.rooms.map(r => r.id), snapshot.roomDefinitions.map(r => r.id));
  for (const room of catalog.rooms) {
    const plan = snapshot.roomPlanning.rooms.find(p => p.id === room.id);
    assert.deepEqual(room.joinLayouts, plan.joinLayouts);
    assert.equal(room.joinGroup, plan.joinGroup);
    assert.deepEqual(room.tiers, plan.tiers.map(t => t.tier));
    const definition = snapshot.roomDefinitions.find(d => d.id === room.id);
    assert.equal(room.width, definition.width); assert.equal(room.height, definition.height);
  }
  for (const [relative, content] of files) assert.equal(readFileSync(resolve(project, relative), 'utf8'), content, 'staging is current: ' + relative);
});

test('starter art populates every base and mission room with valid non-disabled candidates and exact mission cells', () => {
  const catalog = assetBrowserCatalog();
  const starters = starterAssignments(catalog);
  for (const target of catalog.targets) assert(starters.assignments.some(a => a.roomId === target.id), target.id);
  for (const entry of starters.assignments) assert(catalog.assets.some(a => a.id === entry.assetId && !a.disabled), entry.assetId);
  assert.equal(new Set(starters.assignments.map(a => a.roomId + '|' + a.assetId)).size, starters.assignments.length);
  const inventory = JSON.parse(readFileSync(new URL('../../docs/room-asset-inventory.json', import.meta.url)));
  for (const mission of inventory.missions) {
    const source = JSON.parse(readFileSync(new URL('../../' + mission.source, import.meta.url)));
    for (const stage of source.stages) {
      const target = catalog.targets.find(t => t.id.endsWith(':' + stage.stageId));
      const minX = Math.min(...stage.cells.map(c => c.x)), minY = Math.min(...stage.cells.map(c => c.y));
      assert.deepEqual(target.cells, stage.cells.map(c => ({ x: c.x - minX, y: c.y - minY })));
    }
  }
});

test('asset browser preserves audited source identities, disabled sprite status and every base/mission assignment target', () => {
  const inventory = JSON.parse(readFileSync(new URL('../../docs/room-asset-inventory.json', import.meta.url)));
  const browser = assetBrowserCatalog();
  const furniture = browser.assets.filter(a => a.pack === 'Meshy Furniture');
  assert.equal(furniture.length, 9);
  const gates = browser.assets.filter(a => a.pack === 'Meshy Gates');
  assert.equal(gates.length, 9);
  const warehouse = browser.assets.filter(a => a.pack === 'Meshy Warehouse');
  assert.equal(warehouse.length, 9);
  const science = browser.assets.filter(a => a.pack === 'Meshy Science');
  assert.equal(science.length, 16);
  const scaleReferences = browser.assets.filter(a => a.pack === 'Scale reference');
  assert.equal(browser.assets.length, inventory.assets.reduce((count, group) => count + group.sources.length, 0) + inventory.sprites.length + furniture.length + gates.length + warehouse.length + science.length + scaleReferences.length);
  assert.equal(new Set(browser.assets.map(a => a.id)).size, browser.assets.length);
  for (const asset of browser.assets) assert(existsSync(new URL('../../' + asset.path, import.meta.url)), asset.path);
  for (const sprite of inventory.sprites) {
    const projected = browser.assets.find(a => a.id === 'sprite:' + sprite.key);
    assert.equal(projected.disabled, sprite.disabled); assert.equal(projected.path, sprite.path);
  }
  for (const room of inventory.baseRooms) assert(browser.targets.some(t => t.id === 'base:' + room.id));
  assert.equal(browser.targets.filter(t => t.id.startsWith('mission:')).length, 16);
  for (const mission of inventory.missions) for (const stage of mission.stages)
    assert(browser.targets.some(t => t.id.endsWith(':' + stage.stageId)), stage.stageId);
  assert.equal(new Set(browser.targets.map(t => t.id)).size, browser.targets.length);
});

test('nine Meshy designs use individual lab prefabs and are assigned to matching base and mission room art lists', () => {
  const catalog = assetBrowserCatalog(), starters = starterAssignments(catalog).assignments;
  for (const asset of catalog.assets.filter(a => a.pack === 'Meshy Furniture')) {
    assert(asset.path.startsWith('unity/OrionisRoomArtLab/Assets/RoomArtLab/Art/MeshyFurniture/Prefabs/'));
    const targets = starters.filter(a => a.assetId === asset.id).map(a => a.roomId);
    assert(targets.length >= 3, asset.id);
    if (asset.path.includes('/medical-bed__')) assert(targets.includes('base:infirmary'));
    else if (asset.path.includes('/inspection-table__')) assert(targets.includes('base:analysis') && targets.includes('base:receiving'));
    else assert(targets.includes('base:workshop') && targets.includes('base:maintenance') && targets.includes('base:tech_platform'));
    assert(targets.some(t => t.startsWith('mission:')), asset.id);
  }
});

test('nine gate concepts belong to the base gate room and both mission gate locations', () => {
  const catalog = assetBrowserCatalog(), starters = starterAssignments(catalog).assignments;
  for (const asset of catalog.assets.filter(a => a.pack === 'Meshy Gates')) {
    assert(asset.path.includes('/Art/MeshyGates/Prefabs/stargate-platform__concept-'));
    assert.deepEqual(starters.filter(a => a.assetId === asset.id).map(a => a.roomId), [
      'base:gate_room', 'mission:missing-operative-001:stage-gate-yard', 'mission:last-transmission-001:relay-gate-clearing',
    ]);
  }
});

test('warehouse candidates retain the nine intended designs and match base/mission room categories', () => {
  const catalog = assetBrowserCatalog(), starters = starterAssignments(catalog).assignments;
  const assets = catalog.assets.filter(a => a.pack === 'Meshy Warehouse');
  const entries = starters.filter(a => assets.some(asset => a.assetId === asset.id));
  assert.equal(entries.length, 75);
  for (const category of ['cargo-container', 'storage-rack', 'cargo-scanner']) for (const family of ['military', 'sleek', 'utilitarian']) {
    const asset = assets.find(a => a.path.endsWith('/' + category + '__' + family + '.prefab'));
    assert(asset, category + '/' + family);
    const targets = entries.filter(a => a.assetId === asset.id).map(a => a.roomId);
    assert(targets.includes('base:warehouse'));
    assert(targets.some(t => t.startsWith('mission:')));
    if (category === 'cargo-scanner') assert(targets.includes('base:receiving') && targets.includes('base:analysis'));
    else assert(targets.includes('base:equipment_storage') && targets.includes('base:material_storage'));
  }
});

// Each prop must be discoverable in existing base and mission art groups.
test('science equipment retains sixteen independent prefabs with valid base and mission candidates', () => {
  const catalog = assetBrowserCatalog(), starters = starterAssignments(catalog).assignments;
  const assets = catalog.assets.filter(a => a.pack === 'Meshy Science');
  assert.equal(assets.length, 16);
  for (const asset of assets) {
    assert(asset.path.includes('/Art/MeshyScience/Prefabs/'));
    const targets = starters.filter(a => a.assetId === asset.id).map(a => a.roomId);
    assert(targets.some(id => id.startsWith('base:')), asset.id);
    assert(targets.some(id => id.startsWith('mission:')), asset.id);
    assert(targets.every(id => catalog.targets.some(t => t.id === id)));
  }
});
