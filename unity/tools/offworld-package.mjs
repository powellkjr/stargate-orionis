// Projection of authored mission contracts. No runtime science/content generation.
export const scalar=value=>typeof value==='string'?value:JSON.stringify(value);
export function condition(c){
 if(!c)return null;
 const kind=c.type??'INSTANCE_STATE';
 if(!['ALL','ANY','KNOWLEDGE_PRESENT','TRANSITION_STATE','ASSET_CUSTODY','INCIDENT_STATE','INSTANCE_STATE','ITEM_STATE','STAGE_STATE'].includes(kind))throw Error('Unsupported authored predicate '+kind);
 return {Kind:kind,InstanceId:c.instanceId??c.transitionId??c.assetInstanceId??c.factId??c.stageId??c.incidentId??null,Field:c.field??null,Value:c.equals===undefined?null:scalar(c.equals),Conditions:(c.conditions??[]).map(condition)};
}
export function dialogueEffect(e){
 if(!['ADD_KNOWLEDGE','CHANGE_NPC_SUSPICION','CHANGE_NPC_HOSTILITY','SET_NPC_DISPOSITION','SET_DETECTION_STATE','SET_EVAC_STATE','ACTIVATE_OBJECTIVE','START_HOSTILE_INCIDENT','SET_INSTANCE_STATE'].includes(e.type))throw Error('Unsupported authored effect '+e.type);
 return {type:e.type,instanceId:e.instanceId??null,knowledgeId:e.knowledgeId??e.factId??null,value:e.value===undefined?e.objectiveId??e.incidentId??null:scalar(e.value),delta:e.delta??0,...(e.when?{when:e.when}:{}),...(e.type==='SET_INSTANCE_STATE'?{when:{instanceId:e.instanceId,field:e.field,equals:scalar(e.value)}}:{})};
}
export function action(m,r){
 const target=m.indexes.interactionTargets[r.targetId],instance=m.indexes.instances[target.instanceId];
 const effects=[],socialEffects=[];
 for(const e of r.effects){
  if(['ADD_KNOWLEDGE','CHANGE_NPC_SUSPICION'].includes(e.type)){const {when,...effect}=dialogueEffect(e);socialEffects.push({...effect,...(when?{conditionInstanceId:when.instanceId,conditionField:when.field,conditionEquals:when.equals}:{})});continue;}
  if(['SET_TARGET_STATE','SET_ITEM_STATE','SET_INSTANCE_STATE'].includes(e.type))effects.push({type:'SET_ITEM_STATE',instanceId:e.instanceId??target.instanceId,field:e.field,stateValue:scalar(e.value),...(e.when?{when:condition(e.when)}:{})});
  else if(e.type==='OPEN_TARGET_TRANSITION')effects.push({type:'OPEN_TRANSITION',instanceId:target.transitionId});
  else if(e.type==='SEND_TARGET_TO_GATE')effects.push({type:'SEND_TO_GATE',instanceId:target.instanceId});
  else if(e.type==='CARRY_TARGET')effects.push({type:e.type,instanceId:target.instanceId});
  else if(e.type==='ADD_INSTANCE_FINDING')effects.push({type:e.type,instanceId:e.instanceId,stateValue:e.findingId});
  else throw Error('Unsupported authored Recipe effect '+e.type);
 }
 return {id:r.recipeInstanceId,stageId:target.stageId,label:r.actionType.toLowerCase().replaceAll('_',' ')+': '+(instance?.playerLabel??'doorway'),profession:r.profession,minimumTier:r.minimumTier,minimumPerception:r.minimumPerception??0,service:r.requiredToolService||null,chargeCost:r.chargeCost,ticks:Math.ceil(r.durationMinutes/3),effects,socialEffects,condition:condition(r.requiresState),requiresKnowledge:r.requiresKnowledge??[],hiddenUntilKnowledge:r.hiddenUntilKnowledge??[],requiresGateRoute:r.requiresGateRoute??false,requiresLocated:r.requiresLocated??false,subjectId:target.instanceId??null,outcomeText:r.outcomeText??null,combatAction:['NEGOTIATE','INTIMIDATE','SECURE','QUESTION'].includes(r.actionType)};
}
export function cache(m,r,items){
 const target=m.indexes.interactionTargets[r.targetId],i=m.indexes.instances[target.instanceId],payload=structuredClone(i.initialState.physicalItem);
 if(!payload)throw Error('Recovery lacks authored physical instance: '+i.instanceId);
 // Only deterministic, authored preparation transitions affect this payload.
 for(const predecessor of m.recipes.filter(p=>m.indexes.interactionTargets[p.targetId]?.instanceId===i.instanceId&&!p.effects.some(e=>e.type==='CARRY_TARGET')))for(const e of predecessor.effects){
  if(e.type==='SET_ITEM_STATE')payload.state[e.field]=e.value;
  if(e.type==='SET_TARGET_STATE'&&e.field==='condition')payload.state.condition=e.value;
  if(e.type==='ADD_INSTANCE_FINDING')payload.knowledge.instanceFindings.push(e.findingId);
 }
 const incoming=structuredClone(payload);incoming.processes={...incoming.processes,receiving:{state:'NOT_STARTED'}};incoming.processingTags??=['RECEIVING_REQUIRED'];
 const projection=action(m,r);projection.effects=projection.effects.filter(e=>e.type!=='CARRY_TARGET');
 return {containerId:i.instanceId,label:i.playerLabel,collection:projection,items:[{instance:incoming,item:items[payload.itemId],physicalPayload:payload}]};
}
export function projectPackage(m,personnel,items){
 const field={subjects:m.instances.filter(i=>i.instanceId!==m.gate.instanceId).map(i=>({id:i.instanceId,stageId:i.stageId,label:i.playerLabel,detection:'HIDDEN',evacuation:null,combat:i.initialState.combatState??null})),doorRecipes:[],observations:m.observations.map(o=>({id:o.observationId,stageId:o.stageId,subjectId:o.subjectInstanceId??null,text:o.text,profession:o.profession,minimumTier:o.minimumTier,minimumPerception:o.minimumPerception,requiresKnowledge:o.requiresKnowledge,revealsFacts:o.revealsFacts,detection:'LOCATED'})),objectives:m.objectives.map(o=>({id:o.objectiveId,initialState:o.initialState,text:o.playerText,detectionSubjectId:o.completionCondition.type==='INSTANCE_DETECTION_STATE'?o.completionCondition.instanceId:null,activateOnComplete:o.onComplete?.find(e=>e.type==='ACTIVATE_OBJECTIVE')?.objectiveId??null,condition:o.completionCondition.type==='INSTANCE_DETECTION_STATE'?null:condition(o.completionCondition),effects:(o.onComplete??[]).filter(e=>e.type!=='ACTIVATE_OBJECTIVE').map(e=>({type:e.type,instanceId:e.instanceId,value:scalar(e.value),conditionField:e.field}))})),actions:m.recipes.map(r=>action(m,r)),workflows:{initialStates:Object.fromEntries(m.instances.map(i=>[i.instanceId,Object.fromEntries(Object.entries({...i.initialState.physicalItem?.state,...i.initialState}).filter(([,v])=>['string','boolean','number'].includes(typeof v)).map(([k,v])=>[k,scalar(v)]))]))}};
 const conversations=m.dialogueScenes.map(s=>({id:s.dialogueSceneId,stageId:m.indexes.instances[s.participants.right].stageId,npcId:s.participants.right,startNodeId:s.startNodeId,firstVisit:s.startWhen?.stageVisitCount?.equals??0,dispositions:[],rules:{Repeat:!s.startWhen},onStartEffects:(s.onStartEffects??[]).map(dialogueEffect),nodes:s.nodes.map(n=>({id:n.nodeId,text:n.text,end:n.endConversation??false,effects:(n.effects??[]).map(dialogueEffect),responses:(n.responses??[]).map(r=>({id:r.responseId,text:r.text,source:r.source,profession:r.requirements?.profession??null,minimumTier:r.requirements?.minimumTier??0,nextNodeId:r.nextNodeId??null,end:r.endConversation??false,effects:(r.effects??[]).map(dialogueEffect),requirements:{Knowledge:[...r.requirements?.knowledgeAll??[],...r.requirements?.knowledge?[r.requirements.knowledge]:[]]}}))}))}));
 const steps={NORTH:[0,-1],SOUTH:[0,1],WEST:[-1,0],EAST:[1,0]};
 const doors=m.transitions.map(t=>{const a=m.indexes.stages[t.fromStageId],b=m.indexes.stages[t.toStageId],step=steps[t.directionFrom],matches=a.cells.flatMap(fromCell=>b.cells.filter(c=>c.x-fromCell.x===step[0]&&c.y-fromCell.y===step[1]).map(toCell=>({fromCell,toCell})));if(!matches.length)throw Error('Missing authored door edge');const explicit=(m.mapPresentation?.doorAnchors??[]).filter(a=>a.transitionId===t.transitionId);if(explicit.length>1)throw Error('Duplicate authored door anchor');const anchor=explicit[0];if(anchor&&!matches.some(a=>a.fromCell.x===anchor.fromCell.x&&a.fromCell.y===anchor.fromCell.y&&a.toCell.x===anchor.toCell.x&&a.toCell.y===anchor.toCell.y))throw Error('Invalid authored door anchor');const selected=anchor?{fromCell:anchor.fromCell,toCell:anchor.toCell}:matches[0];return {id:t.transitionId,from:t.fromStageId,to:t.toStageId,fromDirection:t.directionFrom,toDirection:t.directionTo,...selected,provisional:!anchor&&matches.length>1};});
 return {mission:{id:m.mission.missionId,title:m.mission.title,briefing:m.mission.briefing.playerText,gateStageId:m.gate.stageId,maxPartySize:4,redialTicks:m.simulatorArtifact.redialSeconds/180,personnel,travel:{stages:m.stages.map(s=>({id:s.stageId,name:s.playerLabel??s.stageId.replaceAll('-',' '),known:!!s.knownShapeAtStart})),transitions:m.transitions.map(t=>({id:t.transitionId,from:t.fromStageId,to:t.toStageId,initialState:t.initialState})),npcs:m.instances.filter(i=>i.npcState).map(i=>({id:i.instanceId,stageId:i.stageId,label:i.playerLabel,...i.npcState})),startingKnowledge:m.startingKnowledge,conversations,field}},missionMap:{width:m.map.width,height:m.map.height,stages:m.stages.map(s=>({id:s.stageId,cells:s.cells})),doors},missionCombat:{partyHealth:m.simulatorArtifact.combat.partyHealth,partyDamage:m.simulatorArtifact.combat.partyWeapon.damage,encounters:m.incidents.filter(i=>i.kind==='COMBAT').map(i=>({id:i.incidentId,stageId:i.stageId,hostileHealth:i.hostileHealth,hostileDamage:i.hostileDamage,participants:i.participantIds.map(id=>({id,label:m.indexes.instances[id].playerLabel}))}))},caches:m.recipes.filter(r=>r.effects.some(e=>e.type==='CARRY_TARGET')).map(r=>cache(m,r,items)),resultBindings:m.resultBindings};
}
