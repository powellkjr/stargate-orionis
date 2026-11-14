import {readFileSync,writeFileSync,mkdirSync,copyFileSync,existsSync} from 'node:fs';
import {resolve,dirname} from 'node:path';
import {fileURLToPath,pathToFileURL} from 'node:url';
import {createHash} from 'node:crypto';
const root=fileURLToPath(new URL('../../',import.meta.url));
const read=p=>JSON.parse(readFileSync(resolve(root,p),'utf8'));
export function validateBindings(bindings,roster,parts,mission){
 if(bindings.format!=='orionis-character-model-bindings-1')throw Error('Unsupported model binding format');
 const actors=mission.instances.filter(i=>i.mapPosition&&/^(npc_|patient_)/.test(i.archetypeId));
 if(Object.keys(bindings.units).sort().join()!==roster.map(u=>u.id).sort().join()||Object.keys(bindings.npcs).sort().join()!==actors.map(a=>a.instanceId).sort().join())throw Error('Character identity coverage differs from authored actors');
 for(const [id,outfit] of Object.entries(bindings.outfits)){if(!parts.bodies.includes(outfit.body)||outfit.backpack&&!parts.backpacks.includes(outfit.backpack))throw Error('Unknown outfit part '+id);}
 for(const [id,head] of Object.entries(bindings.heads))if(!parts.heads.includes(id)||!['MALE','FEMALE'].includes(head.presentation))throw Error('Unknown head/presentation '+id);
 for(const head of Object.values(bindings.heads))if(head.bareHead&&!parts.heads.includes(head.bareHead))throw Error('Unknown bare head binding');
 for(const [id,b] of [...Object.entries(bindings.units),...Object.entries(bindings.npcs)]){
  if(!bindings.outfits[b.profile]||!bindings.heads[b.head]||bindings.heads[b.head].presentation!==b.presentation)throw Error('Invalid character parts '+id);
  if(b.weaponModel&&!parts.handProps.includes(b.weaponModel))throw Error('Unknown weapon model '+id);
  if(bindings.units[id]&&(b.equipmentSource!=='DEPLOYED_PHYSICAL_EQUIPMENT'||b.weaponModel||b.profile!==roster.find(u=>u.id===id).profession))throw Error('Unit equipment must come from physical deployment '+id);
 }
 for(const model of Object.values(bindings.itemModels))if(!parts.handProps.includes(model))throw Error('Unknown physical equipment model');
 return {units:roster.length,npcs:actors.length,heads:Object.keys(bindings.heads).length};
}
export function projectBindings({check=false,stageHeads=false}={}){
 const bindings=read('demos/shared/data/character-model-bindings.json');
 const summary=validateBindings(bindings,read('unity/StargateOrionis/Assets/Orionis/Data/Generated/bootstrap.json').units,read('artwork/toon-soldiers-proof/parts-catalog.json'),read('demos/shared/data/offworld/missing-operative-001.finalized.json'));
 const target=resolve(root,'unity/StargateOrionis/Assets/Orionis/Resources/OffworldCharacters/model-bindings.json'),text=JSON.stringify(bindings,null,2)+'\n';
 if(check){if(readFileSync(target,'utf8').replaceAll('\r\n','\n')!==text)throw Error('Model bindings projection is stale');}
 else{mkdirSync(dirname(target),{recursive:true});writeFileSync(target,text);}
 if(stageHeads){
  const folder=resolve(root,'unity/StargateOrionis/Assets/Orionis/Art/CharacterHeads');mkdirSync(folder,{recursive:true});const sources=[];
  const copy=(source,name)=>{const input=resolve(root,source),output=resolve(folder,name);if(!existsSync(input))throw Error('Missing fitted head source '+source);copyFileSync(input,output);sources.push({source,output:name,sha256:createHash('sha256').update(readFileSync(input)).digest('hex')});};
  for(const head of Object.values(bindings.heads).filter(h=>h.source))copy('unity/OrionisArtLab/Assets/Orionis/Art/GeneratedCharacters/RiggedModular/'+head.source,head.source);
  copy('unity/OrionisArtLab/Assets/Orionis/Art/GeneratedCharacters/heads/Textures/base-color-matched.png','base-color-matched.png');
  writeFileSync(resolve(folder,'sources.json'),JSON.stringify({format:'orionis-fitted-head-sources-1',sources},null,2)+'\n');
 }
 return summary;
}
if(process.argv[1]&&pathToFileURL(resolve(process.argv[1])).href===import.meta.url)console.log(JSON.stringify(projectBindings({check:process.argv.includes('--check'),stageHeads:process.argv.includes('--stage-heads')})));
