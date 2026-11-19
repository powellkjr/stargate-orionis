import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
import {createHash} from 'node:crypto';
import {deploymentRoster} from '../../demos/shared/offworld/roster.mjs';
import {normalizeAppearance} from '../../demos/shared/portraits/portrait-bust.mjs';
export const root=fileURLToPath(new URL('../../',import.meta.url));
const read=(base,p)=>JSON.parse(fs.readFileSync(path.join(base,p),'utf8'));
export function records(base=root){
 const data='demos/shared/data/';
 const presentation=read(base,data+'personnel-presentation.json');
 const portraitSource=(id)=>{
  const authored=presentation.units[id];
  return {hasRecipe:!!authored?.portrait?.appearance,status:authored?.portrait?.appearance?'Authored simulator portrait recipe':'No authored portrait recipe',file:data+'personnel-presentation.json',pointer:'/units/'+id,portraitId:id,
   renderer:authored?.portrait?.renderer??'',rendererFile:'demos/shared/portraits/portrait-bust.mjs',
   json:JSON.stringify(authored??null,null,2),normalizedJson:JSON.stringify(authored?.portrait?.appearance?normalizeAppearance(authored.portrait.appearance):null,null,2),
   fields:Object.entries(authored?.portrait?.appearance??{}).map(([key,value])=>({key,value:value===null?'null':String(value)})),
   nameSource:data+'personnel-names.json',nameBuilder:'demos/shared/js/personnel-roster.mjs',
   browserNote:'Browser-only changes under sgc-personnel-presentation-v1 are separate until the simulator saves them to shared JSON.'};
 };
 const roster=deploymentRoster(read(base,data+'base-classes.json'),read(base,data+'personnel-names.json'),read(base,data+'offworld/party-presets.json'),read(base,data+'personnel-loadouts.json')).units;
 const catalogPath=path.join(base,'unity/StargateOrionis/Assets/Orionis/Resources/OffworldCharacters/catalog.asset');
 const catalog=fs.existsSync(catalogPath)?fs.readFileSync(catalogPath,'utf8').split('  sceneActors:')[1]?.split('  profiles:')[0]??'':'';
 const profiles=new Map([...catalog.matchAll(/^  - id: (.+)\r?\n([\s\S]*?)(?=^  - id:|$(?![\s\S]))/gm)].map(m=>[m[1].trim(),m[2].match(/^    profile: *(.*)$/m)?.[1].trim()??'']));
 const archetypes=read(base,data+'offworld/archetypes.json').archetypes.instance;
 const units=roster.map(u=>({kind:'units',id:u.unitId,key:u.unitId,label:u.name,profile:u.profession,presentation:presentation.units[u.unitId]?.presentation??'',mission:'',group:u.profession,source:portraitSource(u.unitId)}));
 const npcs=fs.readdirSync(path.join(base,data,'offworld')).filter(f=>f.endsWith('.finalized.json')).flatMap(file=>{
  const m=read(base,data+'offworld/'+file),mission=m.mission.missionId;
  return m.instances.filter(i=>/^(npc_|patient_)/.test(i.archetypeId)).map(i=>({kind:'npcs',id:i.instanceId,key:mission+'/'+i.instanceId,mission,group:m.mission.title,
   label:i.overrides?.playerLabel??archetypes[i.archetypeId]?.defaults?.playerLabel??i.instanceId,profile:profiles.get(i.instanceId)??'',
   source:{hasRecipe:false,status:'Mission NPC; portrait is assigned by the game unless explicitly overridden',file:data+'offworld/'+file,pointer:'/instances/'+m.instances.indexOf(i),portraitId:'',renderer:'Game-assigned portrait',rendererFile:'unity/StargateOrionis/Assets/Orionis/Presentation/PresentationArt.cs',json:JSON.stringify(i,null,2),normalizedJson:'',fields:[],nameSource:data+'offworld/'+file,nameBuilder:'',browserNote:'No simulator portrait recipe is inferred for this NPC.'}}));
 });
 return {units,npcs};
}
export function validate(data,index,parts,schema,accessories=[]){
 if(data.version!==1||!Number.isInteger(data.revision)||data.revision<0)throw Error('Invalid appearance format/revision');
 for(const key of Object.keys(data))if(!Object.hasOwn(schema.properties,key))throw Error('Unknown document field '+key);
 const fields=schema.$defs.appearance.properties;
 for(const kind of ['units','npcs']){
  if(!data[kind]||Array.isArray(data[kind])||typeof data[kind]!=='object')throw Error('Missing '+kind);
  for(const [key,look] of Object.entries(data[kind])){
   if(!index[kind].some(r=>r.key===key))throw Error('Unknown '+kind+' identity '+key);
   for(const required of schema.$defs.appearance.required)if(typeof look[required]!=='string')throw Error('Missing '+required);
   for(const [field,value] of Object.entries(look)){
    const rule=fields[field];if(!rule||typeof value!=='string')throw Error('Invalid appearance field '+field);
    if(rule.enum&&!rule.enum.includes(value)||rule.pattern&&!new RegExp(rule.pattern).test(value))throw Error('Invalid '+field);
   }
   for(const partKind of ['head','body']){
    const part=parts.find(p=>p.id===look[partKind]&&p.kind===partKind);if(!part)throw Error('Unknown '+partKind+' '+look[partKind]);
    if(!part.paletteCompatible&&look[partKind+'Palette'])throw Error('Generated parts retain their own atlas; use tint');
   }
   if(look.portraitId&&!index.units.some(r=>r.id===look.portraitId))throw Error('Unknown portrait '+look.portraitId);
   if(look.portraitId&&look.portraitImage)throw Error('Choose one portrait source');
   if(look.bareHead&&!parts.some(p=>p.id===look.bareHead&&p.kind==='head'))throw Error('Unknown bareHead');
   for(const field of ['hair','eyewear','facialHair','headgear','comms','faceGear','headband'])if(look[field]&&!accessories.some(p=>p.id===look[field]&&p.field===field))throw Error('Unknown or incompatible accessory for '+field);
  }
 }
 return data;
}
export function stage(base=root,{check=false,content=false}={}){
 const manifest=read(base,'artwork/personnel-configuration/dependencies.json');
 const index=records(base),schema=read(base,'demos/shared/data/character-appearances.schema.json');
 const data=validate(read(base,'demos/shared/data/character-appearances.json'),index,manifest.parts,schema,manifest.accessories??[]);
 const lab=path.join(base,'unity/OrionisArtLab'),game=path.join(base,content?'unity/OrionisRoomArtLab':'unity/StargateOrionis');
 let count=0;
 const copy=(source,target,owned)=>{
  const content=fs.readFileSync(source);if(fs.existsSync(target)&&fs.readFileSync(target).equals(content))return;
  if(check)throw Error('Appearance projection stale: '+path.relative(base,target));
  if(fs.existsSync(target)&&!owned)throw Error('Preserving differing game dependency: '+path.relative(base,target));
  fs.mkdirSync(path.dirname(target),{recursive:true});fs.writeFileSync(target,content);count++;
 };
 for(const item of manifest.files){
  if(!item.path.startsWith('Assets/')||item.path.split('/').includes('..'))throw Error('Invalid dependency path');
  const source=path.join(lab,item.path),target=path.join(game,item.path);
  if(createHash('sha256').update(fs.readFileSync(source)).digest('hex')!==item.sha256)throw Error('Rebuild appearance library; dependency changed: '+item.path);
  copy(source,target,item.path.startsWith('Assets/Orionis/Resources/CharacterAppearances/')||item.path.startsWith('Assets/Runtime/CharacterAppearance/'));
 }
 copy(path.join(base,'demos/shared/data/character-appearances.json'),path.join(game,'Assets/Orionis/Resources/CharacterAppearances/settings.json'),true);
 for(const look of [...Object.values(data.units),...Object.values(data.npcs)])if(look.portraitImage){
  copy(path.join(base,'artwork/personnel-configuration/portraits',look.portraitImage+'.png'),path.join(game,'Assets/Orionis/Resources/CharacterAppearances/Portraits',look.portraitImage+'.png'),true);
 }
 return {passed:true,files:manifest.files.length,written:count,personnel:index.units.length,npcs:index.npcs.length,configured:Object.keys(data.units).length+Object.keys(data.npcs).length};
}
if(process.argv[1]&&path.resolve(process.argv[1])===fileURLToPath(import.meta.url)){
 const command=process.argv[2]??'index';
 if(command==='index'){
  const out=path.join(root,'artwork/personnel-configuration');fs.mkdirSync(out,{recursive:true});fs.writeFileSync(path.join(out,'records.json'),JSON.stringify(records(),null,2)+'\n');console.log('Shared personnel and mission NPC index refreshed.');
 }else if(command==='stage-content')console.log(JSON.stringify(stage(root,{content:true})));
 else if(command==='stage'||command==='check'){const result=stage(root,{check:command==='check'});if(command==='stage')stage(root,{content:true});console.log(JSON.stringify(result));}
 else throw Error('Use index, stage, stage-content or check');
}
