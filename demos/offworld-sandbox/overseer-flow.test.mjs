import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {compileMission} from '../shared/offworld/mission.mjs';
import {createRuntime,chooseGate,visibility,advanceTime,returnRoute,extract} from '../shared/offworld/runtime.mjs';
import {startWork,recipeEligibility} from '../shared/offworld/field.mjs';
import {startDialogue,respondDialogue,continueDialogue} from '../shared/offworld/dialogue.mjs';
import {createTool} from '../shared/offworld/equipment.mjs';
import {debriefOptions} from '../shared/offworld/recovery.mjs';
import {lootHtml} from './recovery-ui.mjs';
const read=n=>JSON.parse(readFileSync(new URL(`../shared/data/${n}.json`,import.meta.url)));
const catalog={...read('offworld/archetypes'),itemDefinitions:read('item')};
const m=compileMission(read('offworld/missing-operative-001.finalized'),catalog);
function fresh(){
  const party=read('offworld/party-presets').units.filter(u=>['TECHNICIAN','SCIENTIST','DIPLOMAT','SOLDIER'].includes(u.profession));
  for(const u of party){u.tier=2;u.tools=[createTool(u,0,{TECHNICIAN:'TET2',SCIENTIST:'SCT2',DIPLOMAT:'DIT2',SOLDIER:'SOT2'}[u.profession],10,catalog)];}
  const s=createRuntime(m,party,'2026-10-05T12:00Z');chooseGate(m,s,true);return s;
}
function place(s,id){s.currentStageId=id;for(const u of s.units)u.currentStageId=id;s.stageStates[id].explored=true;s.stageStates[id].visitCount=1;visibility(m,s);}
test('returning Security and Overseer contacts recognize the assigned checks',()=>{
 const s=fresh();place(s,'stage-overseer-office');s.previousStageId='stage-security-hall';startDialogue(m,s,'dialogue-mcguffin-cover',null,true);respondDialogue(m,s,'mcguffin-mercenary-yes');continueDialogue(m,s);
 place(s,'stage-security-hall');s.previousStageId='stage-mainhall';startDialogue(m,s,'dialogue-reynolds',null,true);assert.match(s.dialogue.history[0].text,/overseer’s checks/);respondDialogue(m,s,'reynolds-task-reporting');
 place(s,'stage-overseer-office');s.previousStageId='stage-security-hall';startDialogue(m,s,'dialogue-mcguffin-cover',null,true);assert.match(s.dialogue.history[0].text,/You’re back/);respondDialogue(m,s,'mcguffin-task-working');assert.equal(s.dialogue,null);
});
function complete(s,id){const w=startWork(m,s,id);advanceTime(m,s,w.durationSeconds);assert.equal(w.status,'COMPLETED',w.failure);return w;}
test('each combatant can be secured only when downed or surrendered',()=>{
 const participants=[...new Set(m.incidents.filter(i=>i.kind==='COMBAT').flatMap(i=>i.participantIds))];
 for(const id of participants)for(const state of ['DOWN','SURRENDERED']){
  const s=fresh();place(s,m.indexes.instances[id].stageId);const r=m.recipes.find(r=>r.archetypeId==='recipe_restrain_prisoner'&&m.indexes.interactionTargets[r.targetId].instanceId===id);assert(r,id);
  assert.equal(recipeEligibility(m,s,r).status,'BLOCKED',id+' must not be captured while neutral');s.instanceStates[id].combatState=state;
  const work=complete(s,r.recipeInstanceId);assert.equal(work.outcome.chargesSpent,1);assert.equal(s.instanceStates[id].combatState,'CAPTURED',id);assert.equal(recipeEligibility(m,s,r).status,'COMPLETED');
 }
});
test('three room locks accept hacking or overseer codes without spending charges for codes',()=>{
  for(const id of ['door-mainhall-to-processing','door-processing-to-lab','door-mainhall-to-holding']){
    const s=fresh(),t=m.indexes.transitions[id];place(s,t.fromStageId);assert.equal(s.transitionStates[id].state,'LOCKED');
    assert.equal(recipeEligibility(m,s,m.indexes.recipes['enter-code-'+id]).status,'BLOCKED');
    const w=complete(s,'hack-'+id);assert.equal(w.outcome.chargesSpent,1);assert.equal(s.transitionStates[id].state,'OPEN');
    const coded=fresh();place(coded,'stage-overseer-office');coded.previousStageId='stage-security-hall';startDialogue(m,coded,'dialogue-mcguffin-cover',null,true);
    assert.match(coded.dialogue.history[0].text,/mercenary crew/);respondDialogue(m,coded,'mcguffin-mercenary-yes');continueDialogue(m,coded);
    assert(coded.knowledgeState.gained.includes('facility-room-codes-known'));place(coded,t.fromStageId);
    assert.equal(complete(coded,'enter-code-'+id).outcome.chargesSpent,0);
  }
});
test('Scientist creates persistent party report; handing it over removes it and raises suspicion with a reason',()=>{
  const s=fresh();place(s,'stage-analysis-lab');assert.equal(recipeEligibility(m,s,m.indexes.recipes['create-lab-report']).blocker,'REQUIRED_KNOWLEDGE_MISSING');
  s.knowledgeState.gained.push('lab-device-characterized');complete(s,'create-lab-report');assert.deepEqual(s.partyStorage,['lab-report-01']);
  const report=s.instanceStates['lab-report-01'];place(s,'stage-overseer-office');s.previousStageId='stage-processing';startDialogue(m,s,'dialogue-mcguffin-cover',null,true);
  assert.match(s.dialogue.history[0].text,/how did you get access/);const opening=s.instanceStates['mcguffin-01'].npcState.suspicion;assert(opening>=30);
  respondDialogue(m,s,'mcguffin-entry-diplomat');respondDialogue(m,s,'mcguffin-containment-play-dumb');respondDialogue(m,s,'mcguffin-processing-vague');
  const before=s.instanceStates['mcguffin-01'].npcState.suspicion;respondDialogue(m,s,'mcguffin-hand-report');
  assert.equal(s.instanceStates['mcguffin-01'].npcState.suspicion,Math.min(100,before+45));assert.match(s.dialogue.history.at(-1).text,/too detailed/);
  assert.equal(s.instanceStates['lab-report-01'].custody,'HELD_BY_NPC');assert.equal(s.partyStorage.length,0);assert.equal(s.instanceStates['lab-report-01'].holderId,'mcguffin-01');assert.equal(report.instanceId,s.instanceStates['lab-report-01'].instanceId);
});
test('office work applies authored suspicion and processing worker gives a closing explanation',()=>{
  const s=fresh();place(s,'stage-overseer-office');s.stageStates[s.currentStageId].visitCount=0;
  const before=s.instanceStates['mcguffin-01'].npcState.suspicion;complete(s,'question-mcguffin');assert.equal(s.instanceStates['mcguffin-01'].npcState.suspicion,before+35);
  place(s,'stage-processing');startDialogue(m,s,'dialogue-processing-worker');respondDialogue(m,s,'processing-worker-diplomat');assert.match(s.dialogue.history.at(-1).text,/overseer/);assert(s.dialogue);continueDialogue(m,s);assert.equal(s.dialogue,null);
});
test('potential yard enemies block evacuation but never block party withdrawal or already delivered objects',()=>{
  const s=fresh();for(const st of Object.values(s.stageStates))Object.assign(st,{knownShape:true,explored:true});for(const t of Object.values(s.transitionStates))Object.assign(t,{known:true,state:'OPEN'});
  place(s,'stage-holding-area');s.incidentStates['incident-holding-medical'].state='RESOLVED';s.instanceStates['guard-holding-01'].combatState='SURRENDERED';s.instanceStates['operative-01'].detectionState='LOCATED';s.knowledgeState.gained.push('operative-contacted');s.instanceStates['radiation-source-01'].active=false;s.incidentStates['incident-processing-radiation'].state='RESOLVED';
  assert(returnRoute(m,s));assert.equal(returnRoute(m,s,{secure:true}),null);assert.equal(recipeEligibility(m,s,m.indexes.recipes['extract-operative']).blocker,'NO_SECURE_GATE_ROUTE');
  for(const id of ['guard-yard-01','guard-yard-02'])s.instanceStates[id].combatState='SURRENDERED';assert(returnRoute(m,s,{secure:true}));
  const w=startWork(m,s,'extract-operative');s.instanceStates['guard-yard-01'].combatState='NEUTRAL';advanceTime(m,s,w.durationSeconds);assert.equal(w.status,'FAILED');assert.equal(s.instanceStates['operative-01'].custody,'LOCAL');
  place(s,m.gate.stageId);extract(m,s);assert.equal(s.status,'EXTRACTED');assert.equal(debriefOptions(m,s).loot.find(x=>x.instanceId==='supply-cache-01').eligible,false);
  s.instanceStates['supply-cache-01'].custody='RECOVERED_TO_SGC';assert.equal(debriefOptions(m,s).loot.find(x=>x.instanceId==='supply-cache-01').eligible,true);
  assert.doesNotMatch(lootHtml(m,s),/\d+\/\d+ secured/);
});

test('code handoff delays assigned tasks; completed checks grant a persistent pass the operative accepts',()=>{
 const s=fresh();place(s,'stage-holding-area');startDialogue(m,s,'dialogue-operative');respondDialogue(m,s,'operative-ready');
 const suspicion=s.instanceStates['guard-holding-01'].npcState.suspicion;
 place(s,'stage-overseer-office');s.previousStageId='stage-security-hall';startDialogue(m,s,'dialogue-mcguffin-cover',null,true);
 for(const id of ['status-processing','status-containment','status-lab'])assert.equal(s.objectiveStates[id].state,'HIDDEN');
 respondDialogue(m,s,'mcguffin-mercenary-yes');for(const id of ['status-processing','status-containment','status-lab'])assert.equal(s.objectiveStates[id].state,'ACTIVE');continueDialogue(m,s);
 s.knowledgeState.gained.push('contamination-contained','processing-fault-known','mcguffin-answer-lab-status','doctor-missing');
 startDialogue(m,s,'dialogue-mcguffin-cover',null,true);respondDialogue(m,s,'mcguffin-task-report');
 respondDialogue(m,s,'mcguffin-containment-routine');respondDialogue(m,s,'mcguffin-processing-correct');respondDialogue(m,s,'mcguffin-lab-correct');respondDialogue(m,s,'mcguffin-neutral-no');
 assert.equal(s.dialogue.nodeId,'mcguffin-checks-complete');assert.match(s.dialogue.history.at(-1).text,/checks are complete/);assert(s.partyStorage.includes('gate-pass-01'));const pass=s.instanceStates['gate-pass-01'];continueDialogue(m,s);
 startDialogue(m,s,'dialogue-mcguffin-cover',null,true);assert.equal(s.dialogue.nodeId,'mcguffin-dismissed');continueDialogue(m,s);assert.equal(s.partyStorage.filter(id=>id==='gate-pass-01').length,1);
 place(s,'stage-holding-area');startDialogue(m,s,'dialogue-operative');assert.equal(s.instanceStates['guard-holding-01'].npcState.suspicion,suspicion);respondDialogue(m,s,'operative-give-gate-pass');
 assert.equal(s.instanceStates['gate-pass-01'].instanceId,pass.instanceId);assert.equal(s.instanceStates['gate-pass-01'].custody,'HELD_BY_NPC');assert.equal(s.instanceStates['gate-pass-01'].holderId,'operative-01');assert(!s.partyStorage.includes('gate-pass-01'));assert.equal(s.stageStates['stage-outer-yard'].socialPassage,true);
});

test('restrictions reply answers the question and hidden-store inspection has a visible authored outcome',()=>{
 const s=fresh();place(s,'stage-holding-area');startDialogue(m,s,'dialogue-holding-guard');respondDialogue(m,s,'holding-guard-security-question');assert.equal(s.dialogue.nodeId,'holding-guard-authority');assert.match(s.dialogue.history.at(-1).text,/Overseer ordered/);continueDialogue(m,s);
 assert.match(m.indexes.recipes['inspect-hidden-store-weapon'].outcomeText,/concealed weapon/);
});

test('departed operative cannot reopen contact or accept a stale evacuation reply',()=>{
 const s=fresh();for(const st of Object.values(s.stageStates))Object.assign(st,{knownShape:true,explored:true});for(const t of Object.values(s.transitionStates))Object.assign(t,{known:true,state:'OPEN'});
 place(s,'stage-holding-area');s.incidentStates['incident-holding-medical'].state='RESOLVED';for(const id of ['guard-holding-01','guard-yard-01','guard-yard-02'])s.instanceStates[id].combatState='SURRENDERED';
 startDialogue(m,s,'dialogue-operative');const olderOpen=structuredClone(s.dialogue);respondDialogue(m,s,'operative-ready');complete(s,'extract-operative');
 const operative=structuredClone(s.instanceStates['operative-01']);assert.throws(()=>startDialogue(m,s,'dialogue-operative'),/unavailable/);
 // An older save can retain its previously opened contact panel after departure.
 s.dialogue=olderOpen;assert.throws(()=>respondDialogue(m,s,'operative-ready'),/unavailable/);continueDialogue(m,s);assert.equal(s.dialogue,null);assert.deepEqual(s.instanceStates['operative-01'],operative);
});
