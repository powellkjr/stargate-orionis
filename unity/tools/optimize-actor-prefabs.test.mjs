import test from 'node:test';import assert from 'node:assert/strict';import {optimizePrefab} from './optimize-actor-prefabs.mjs';
const fixture=(name='TS_Head_unused',extra='')=>`%YAML 1.1
--- !u!1 &1
GameObject:
  m_Component:
  - component: {fileID: 2}
  m_Name: ${name}
--- !u!4 &2
Transform:
  m_GameObject: {fileID: 1}
  m_Children: []
  m_Father: {fileID: 3}
--- !u!4 &3
Transform:
  m_Children:
  - {fileID: 2}
  m_Father: {fileID: 0}
${extra}`;
test('removes only empty modular leaves and parent references, idempotently',()=>{const result=optimizePrefab(fixture());assert.equal(result.branches,1);assert.equal(result.transformsBefore,2);assert.equal(result.transformsAfter,1);assert.doesNotMatch(result.text,/fileID: [12]\}/);assert.equal(optimizePrefab(result.text).text,result.text);});
test('keeps skeleton/attachment leaves',()=>{for(const name of ['B-spine','B-spineProxy','weapon_assault_rifle_A'])assert.equal(optimizePrefab(fixture(name)).text,fixture(name));});
test('retains referenced bone, script and LOD leaves',()=>{const source=fixture('TS_Head_unused','--- !u!137 &4\nSkinnedMeshRenderer:\n  m_Bones:\n  - {fileID: 2}\n');assert.equal(optimizePrefab(source).text,source);});
test('retains selected renderers and nonleaf modular branches',()=>{const source=fixture().replace('  m_Name:', '  - component: {fileID: 5}\n  m_Name:');assert.equal(optimizePrefab(source).text,source);const branch=fixture().replace('m_Children: []','m_Children:\n  - {fileID: 7}');assert.equal(optimizePrefab(branch).text,branch);});
