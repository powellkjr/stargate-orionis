import {canonical, namedRandom, compare} from '../mission-author/determinism.mjs';
import {validateCatalogs} from '../mission-author/catalogs.mjs';
import {validateContext} from '../mission-author/adapters.mjs';
import {catalogCandidates, selectCandidate} from '../mission-author/selection.mjs';
import {validateGeneratedMap} from './generator.mjs';

export const ENRICHMENT_ALGORITHM = 'orionis-authored-enrichment-1';
const key = c => c.x + ',' + c.y;
const steps = [[1,0],[-1,0],[0,1],[0,-1]];

// Derived references, not a second canonical environment/Recipe definition.
// Mission Author owns eligibility; the runtime owns actual Recipe execution.
export function buildEnrichmentRegistry({pack: rawPack, context: rawContext, authority, seed}) {
  const pack=validateCatalogs(rawPack,authority), context=validateContext(rawContext,authority);
  const destination=context.destinations.find(d=>d.id===authority.destinationId);
  if (!destination?.stageBindings?.length) return {status:'UNRESOLVED',entries:[],diagnostics:['No authored Stage/environment bindings for this mission.']};
  const request={actId:context.actId,allowRestricted:[]}, inputs={request,context,destination,registry:authority,pack};
  const identity={algorithm:ENRICHMENT_ALGORITHM,seed,missionId:authority.missionId,packId:pack.id,packVersion:pack.version,context};
  const entries=[], diagnostics=[];
  for (const binding of [...destination.stageBindings].sort((a,b)=>compare(a.stageId,b.stageId))) {
    if (!binding.purposeIds.includes('OPTIONAL_RECOVERY')) continue;
    const purpose=catalogCandidates(pack,'STAGE_PURPOSE_CATALOG',inputs,binding.purposeIds).find(r=>r.id==='OPTIONAL_RECOVERY');
    if (!purpose || purpose.reasons.length) { diagnostics.push(binding.stageId+': optional purpose is unavailable.'); continue; }
    const stage=authority.tables.missionStage[binding.stageId];
    const candidates=catalogCandidates(pack,'ENVIRONMENT_ROLE_CATALOG',inputs,binding.environmentIds).map(c=>{
      const row=pack.indexes.ENVIRONMENT_ROLE_CATALOG[c.id];
      return {...c,reasons:[...c.reasons,...(!row.refs.some(r=>r.kind==='stageArchetype'&&r.id===stage.archetypeId)||!row.links.STAGE_PURPOSE_CATALOG?.includes('OPTIONAL_RECOVERY')?['INCOMPATIBLE_STAGE_ENVIRONMENT']:[])]};
    });
    const environment=selectCandidate(candidates,namedRandom(identity,'optional opportunities',binding.stageId+':environment'));
    if (!environment) { diagnostics.push(binding.stageId+': no admitted authored environment.'); continue; }
    const methods=Object.values(authority.tables.missionRecipe).filter(r=>r.implemented && r.effects.some(e=>['OPEN_TARGET_TRANSITION','CARRY_TARGET'].includes(e.type)) &&
      authority.tables.missionTarget[r.targetId]?.stageId===binding.stageId).sort((a,b)=>compare(a.recipeInstanceId,b.recipeInstanceId));
    for (const targetId of [...new Set(methods.map(r=>r.targetId))].sort(compare)) {
      const target=authority.tables.missionTarget[targetId];
      if (target.transitionId && !authority.tables.missionTransition[target.transitionId]) throw Error('Missing authored transition '+target.transitionId);
      entries.push({id:targetId,stageId:binding.stageId,environmentId:environment.id,environmentVersion:environment.version,
        purposeId:'OPTIONAL_RECOVERY',targetId,transitionId:target.transitionId??null,instanceId:target.instanceId??null,
        realizations:methods.filter(r=>r.targetId===targetId).map(recipe=>({recipeInstanceId:recipe.recipeInstanceId,actionType:recipe.actionType,recipe:structuredClone(recipe)}))});
    }
    if (!methods.length) diagnostics.push(binding.stageId+': no implemented authored access/recovery Recipe to reference.');
  }
  return {status:entries.length?'SUPPORTED':'UNRESOLVED',entries,diagnostics,missionId:authority.missionId,
    provider:{engine:'demos/shared/mission-author',catalogId:pack.id,catalogVersion:pack.version,contextVersion:context.version,actId:context.actId}};
}

function additions(result, stageId, depth) {
  const room=result.trace.placements.find(p=>p.stageId===stageId)?.room;
  if (!room) return [];
  const occupied=new Set(result.document.stages.flatMap(s=>s.cells.map(key)));
  const reserved=new Set((result.trace.hallways?.hiddenPassages??[]).flatMap(p=>p.cells.flatMap(c=>[key(c),...steps.map(([x,y])=>key({x:c.x+x,y:c.y+y}))])));
  const choices=[];
  // Connected floor recesses inside the same semantic Stage: no implicit door,
  // new subject, loot clone or invented transit Stage is introduced.
  for (const [dx,dy] of steps) {
    const span=dx?room.height:room.width, width=Math.min(2,span);
    for (let offset=0;offset<=span-width;offset++) {
      const cells=[];
      for(let n=1;n<=depth;n++) for(let v=0;v<width;v++) cells.push({
        x:dx?room.x+(dx>0?room.width-1+n:-n):room.x+offset+v,
        y:dy?room.y+(dy>0?room.height-1+n:-n):room.y+offset+v});
      if (cells.some(c=>c.x<0||c.y<0||c.x>=result.request.maxWidth||c.y>=result.request.maxHeight||occupied.has(key(c))||reserved.has(key(c)))) continue;
      // Avoid incidental contact with another Stage (including ordinary halls).
      const foreign=new Set(result.document.stages.filter(s=>s.stageId!==stageId).flatMap(s=>s.cells.map(key)));
      if(cells.some(c=>steps.some(([x,y])=>foreign.has(key({x:c.x+x,y:c.y+y}))))) continue;
      choices.push(cells);
    }
  }
  return choices.sort((a,b)=>compare(canonical(a),canonical(b)));
}

export function enrichMap(preview, registry, {seed=preview.request?.seed, recipeInstanceId=null, count=2}={}) {
  if (!Number.isInteger(count)||count<1||count>8) throw Error('Enrichment count must be from 1 to 8.');
  const baseErrors=preview.status==='VALID'?validateGeneratedMap(preview,preview.request):['No valid nominal map.'];
  if (baseErrors.length) throw Error(baseErrors.join('; '));
  const result=structuredClone(preview), diagnostics=[...(registry.diagnostics??[])];
  const nominal={map:structuredClone(preview.document.map),stages:preview.document.stages.map(s=>({stageId:s.stageId,cells:structuredClone(s.cells)})),transitions:structuredClone(preview.document.transitions),anchors:structuredClone(preview.document.mapPresentation.doorAnchors)};
  const plan={algorithm:ENRICHMENT_ALGORITHM,status:'UNRESOLVED',registry:structuredClone(registry),nominal,additions:[],diagnostics,
    execution:'REFERENCE_ONLY',notes:['Optional recesses extend existing Stage footprints; existing subjects and physical payloads are never cloned.','Recipe requirements and effects remain authored; selection does not execute a method or grant Knowledge.']};
  result.trace.enrichment=plan;
  if(registry.status!=='SUPPORTED') return result;
  if(registry.missionId!==result.provenance?.sourceMissionId && result.provenance?.sourceMissionId) throw Error('Enrichment registry belongs to another mission.');
  let candidates=[...registry.entries].sort((a,b)=>compare(a.id,b.id));
  if(recipeInstanceId) candidates=candidates.filter(e=>e.realizations.some(r=>r.recipeInstanceId===recipeInstanceId));
  if(!candidates.length) { diagnostics.push('No authored realization matches the requested Recipe.'); return result; }
  const identity={algorithm:ENRICHMENT_ALGORITHM,seed,nominal,registry};
  const random=namedRandom(identity,'optional opportunities','geography');
  while(candidates.length && plan.additions.length<count) {
    const index=Math.floor(random()*candidates.length), entry=candidates.splice(index,1)[0];
    // One addition per Stage prevents stacking empty space around the same work.
    candidates=candidates.filter(e=>e.stageId!==entry.stageId);
    const depth=1+Math.floor(random()*2), choices=additions(result,entry.stageId,depth);
    if(!choices.length) { diagnostics.push(entry.stageId+': no optional recess fits without crossing existing routes or rooms.'); continue; }
    const cells=choices[Math.floor(random()*choices.length)];
    const realization=recipeInstanceId?entry.realizations.find(r=>r.recipeInstanceId===recipeInstanceId):entry.realizations[Math.floor(namedRandom(identity,'optional opportunities',entry.id+':method')()*entry.realizations.length)];
    result.document.stages.find(s=>s.stageId===entry.stageId).cells.push(...cells);
    result.document.map.width=Math.max(result.document.map.width,...cells.map(c=>c.x+1));
    result.document.map.height=Math.max(result.document.map.height,...cells.map(c=>c.y+1));
    plan.additions.push({stageId:entry.stageId,environmentId:entry.environmentId,registryId:entry.id,cells,realization:structuredClone(realization)});
  }
  plan.status=plan.additions.length?'ENRICHED':'UNRESOLVED';
  const errors=validateEnrichment(result);
  if(errors.length) throw Error('Invalid optional geography: '+errors.join('; '));
  return result;
}

export function validateEnrichment(result) {
  const plan=result.trace?.enrichment;
  if(!plan) return ['Missing enrichment trace.'];
  const errors=validateGeneratedMap(result,result.request);
  if(canonical(plan.nominal.transitions)!==canonical(result.document.transitions)||canonical(plan.nominal.anchors)!==canonical(result.document.mapPresentation.doorAnchors)) errors.push('Enrichment changed nominal transitions or door anchors.');
  if(canonical(plan.nominal.stages.map(s=>s.stageId).sort(compare))!==canonical(result.document.stages.map(s=>s.stageId).sort(compare))) errors.push('Enrichment changed nominal Stage identities.');
  const original=new Set(plan.nominal.stages.flatMap(s=>s.cells.map(key))), added=new Set();
  for(const stage of plan.nominal.stages) {
    const current=new Set(result.document.stages.find(s=>s.stageId===stage.stageId)?.cells.map(key)??[]);
    if(stage.cells.some(c=>!current.has(key(c)))) errors.push('Enrichment removed nominal floor cells.');
  }
  for(const addition of plan.additions) {
    const entry=plan.registry.entries.find(e=>e.id===addition.registryId&&e.stageId===addition.stageId&&e.environmentId===addition.environmentId);
    if(!entry?.realizations.some(r=>canonical(r)===canonical(addition.realization))) errors.push('Enrichment has no matching authored realization.');
    const floor=new Set(result.document.stages.find(s=>s.stageId===addition.stageId)?.cells.map(key)??[]);
    const foreign=new Set(plan.nominal.stages.filter(s=>s.stageId!==addition.stageId).flatMap(s=>s.cells.map(key)));
    const hidden=new Set((result.trace.hallways?.hiddenPassages??[]).flatMap(p=>p.cells.flatMap(c=>[key(c),...steps.map(([x,y])=>key({x:c.x+x,y:c.y+y}))])));
    for(const c of addition.cells) {
      if(original.has(key(c))||added.has(key(c))||!floor.has(key(c))) errors.push('Invalid optional floor cell.');
      if(hidden.has(key(c)) || steps.some(([x,y])=>foreign.has(key({x:c.x+x,y:c.y+y})))) errors.push('Optional geography crosses or touches a protected route/Stage.');
      added.add(key(c));
    }
  }
  const actual=result.document.stages.flatMap(s=>s.cells).filter(c=>!original.has(key(c)));
  if(actual.length!==added.size||actual.some(c=>!added.has(key(c)))) errors.push('Untracked optional geography.');
  return [...new Set(errors)];
}
