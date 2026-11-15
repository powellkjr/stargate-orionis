import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {loadFixtures} from '../../demos/mission-authoring-simulator/fixtures.mjs';
import {buildEnrichmentRegistry,enrichMap,validateEnrichment} from '../../demos/shared/map/enrichment.mjs';
import {generateMap,sourceRequirements,PATTERNS} from '../../demos/shared/map/generator.mjs';
import {compileMission} from '../../demos/shared/offworld/mission.mjs';
import {action} from './offworld-package.mjs';
const read=name=>JSON.parse(readFileSync(new URL('../../demos/shared/data/'+name+'.json',import.meta.url)));
const data=await loadFixtures(read), source=read('offworld/missing-operative-001.finalized');
const compiled=compileMission(source,{...read('offworld/archetypes'),itemDefinitions:read('item')});
const registry=(seed='m2',pack=data.pack,context=data.context)=>buildEnrichmentRegistry({pack,context,authority:data.registry,seed});
const preview=(seed='m2',pattern='HALLWAY')=>({...generateMap({...sourceRequirements(source),seed,pattern}),provenance:{sourceMissionId:source.mission.missionId}});

test('registry reuses Mission Author eligibility and exact executable Recipe definitions',()=>{
  const result=registry();assert.equal(result.status,'SUPPORTED');assert.equal(result.provider.engine,'demos/shared/mission-author');
  const pair=result.entries.find(e=>e.transitionId==='door-processing-to-lab');
  assert.equal(pair.environmentId,'INDUSTRIAL');
  for(const id of ['hack-door-processing-to-lab','enter-code-door-processing-to-lab']) {
    const method=pair.realizations.find(r=>r.recipeInstanceId===id);
    assert.deepEqual(method.recipe,compiled.indexes.recipes[id]);
    const projection=action(compiled,method.recipe);
    assert(projection.effects.some(e=>e.type==='OPEN_TRANSITION'&&e.instanceId===pair.transitionId));
    assert.equal(projection.service,method.recipe.requiredToolService||null);
    assert.equal(projection.minimumTier,method.recipe.minimumTier);
    assert(projection.condition);
  }
  const code=pair.realizations.find(r=>r.actionType==='ENTER_DOOR_CODE').recipe;
  assert(code.requiresState.conditions.some(c=>c.type==='KNOWLEDGE_PRESENT'&&c.factId==='facility-room-codes-known'));
  assert.equal(pair.realizations.find(r=>r.actionType==='HACK').recipe.requiredToolService,'TECH_SERVICE_I');
});

test('two authored realizations share physical geometry without granting Knowledge or changing access rules',()=>{
  const base=preview(), reg=registry(), before=structuredClone(base);
  const hack=enrichMap(base,reg,{recipeInstanceId:'hack-door-processing-to-lab'});
  const code=enrichMap(base,reg,{recipeInstanceId:'enter-code-door-processing-to-lab'});
  assert.equal(hack.trace.enrichment.status,'ENRICHED');assert.equal(code.trace.enrichment.status,'ENRICHED');
  assert.deepEqual(hack.document,code.document);
  assert.notEqual(hack.trace.enrichment.additions[0].realization.recipeInstanceId,code.trace.enrichment.additions[0].realization.recipeInstanceId);
  assert.deepEqual(hack.document.transitions,base.document.transitions);assert.deepEqual(base,before);
  assert.equal(hack.playable,false);assert.equal(hack.trace.enrichment.execution,'REFERENCE_ONLY');assert.deepEqual(hack.document.instances,[]);
});

test('optional floor preserves nominal graphs, hidden paths and content rectangles across 150 seeded layouts',()=>{
  for(const pattern of PATTERNS) for(let seed=0;seed<50;seed++) {
    const base=preview(seed,pattern), result=enrichMap(base,registry(seed));
    assert.deepEqual(validateEnrichment(result),[]);
    assert.deepEqual(result.document.transitions,base.document.transitions);
    assert.deepEqual(result.document.mapPresentation.doorAnchors,base.document.mapPresentation.doorAnchors);
    assert.deepEqual(result.trace.placements,base.trace.placements);
    assert.deepEqual(result.trace.hallways,base.trace.hallways);
    assert(result.trace.enrichment.additions.length<=2);
    assert.deepEqual(enrichMap(base,registry(seed)),result);
  }
});

test('forbidden environments and missing methods remain unresolved instead of creating a convenient rule',()=>{
  const pack=structuredClone(data.pack);pack.catalogs.ENVIRONMENT_ROLE_CATALOG.rows.find(r=>r.id==='INDUSTRIAL').actAvailability['*']='FORBIDDEN';
  const reg=registry('m2',pack);
  assert(!reg.entries.some(e=>e.environmentId==='INDUSTRIAL'));
  const base=preview(), result=enrichMap(base,reg,{recipeInstanceId:'hack-door-processing-to-lab'});
  assert.equal(result.trace.enrichment.status,'UNRESOLVED');assert.deepEqual(result.document,base.document);
  const unknown=enrichMap(base,registry(),{recipeInstanceId:'unavailable-method'});
  assert.equal(unknown.trace.enrichment.status,'UNRESOLVED');assert.deepEqual(unknown.document,base.document);
});

test('unknown source context and registry mismatch cannot infer environments or cross mission identity',()=>{
  const base=preview();
  const result=enrichMap(base,{status:'UNRESOLVED',entries:[],diagnostics:['No authored context.']});
  assert.deepEqual(result.document,base.document);assert.equal(result.trace.enrichment.status,'UNRESOLVED');
  const reg=registry();reg.missionId='other';assert.throws(()=>enrichMap(base,reg),/another mission/);
});

test('validation rejects nominal-edge changes, forged methods, removed floor and untracked additions',()=>{
  const valid=enrichMap(preview(),registry(),{recipeInstanceId:'hack-door-processing-to-lab'});
  let broken=structuredClone(valid);broken.document.transitions.pop();
  assert(validateEnrichment(broken).some(e=>e.includes('nominal transitions')));
  broken=structuredClone(valid);broken.trace.enrichment.additions[0].realization.recipe.minimumTier=0;
  assert(validateEnrichment(broken).some(e=>e.includes('authored realization')));
  broken=structuredClone(valid);broken.document.stages[0].cells.shift();
  assert(validateEnrichment(broken).some(e=>e.includes('removed nominal')));
  broken=structuredClone(valid);broken.trace.enrichment.additions=[];
  assert(validateEnrichment(broken).some(e=>e.includes('Untracked')));
});

test('catalog and source row ordering do not affect the derived registry',()=>{
  const pack=structuredClone(data.pack),context=structuredClone(data.context);
  for(const c of Object.values(pack.catalogs))c.rows.reverse();context.destinations[0].stageBindings.reverse();
  assert.deepEqual(registry('m2',pack,context),registry());
});
