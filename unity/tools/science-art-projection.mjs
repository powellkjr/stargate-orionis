import {readFileSync,writeFileSync,readdirSync,existsSync} from 'node:fs';
import {resolve,basename} from 'node:path';
import {createHash} from 'node:crypto';
import {validatePresentation} from './mission-map-editor.mjs';
export const pack='MeshyScience';
const read=p=>readFileSync(p,'utf8');
export const guid=p=>/\bguid: ([a-f0-9]{32})/.exec(read(p+'.meta'))?.[1];
export const missionLayout=(mission,fallback)=>structuredClone(mission.mapPresentation??fallback);
export function prefabRoot(text,name){
 for(const m of text.matchAll(/^--- !u!1 &(\d+)\r?\nGameObject:\r?\n([\s\S]*?)(?=^---|$(?![\s\S]))/gm))
  if(new RegExp('^  m_Name: '+name+'\\r?$','m').test(m[2]))return m[1];
 throw Error('Missing prefab root '+name);
}
export function placements(text,field){
 const block=new RegExp('^  '+field+':(?: \\[\\])?\\r?\\n([\\s\\S]*?)(?=^  [a-zA-Z]|$(?![\\s\\S]))','m').exec(text)?.[1]??'';
 return [...block.matchAll(/^  - target: (.+)\r?\n    id: (.+)\r?\n    mission: ([01])/gm)].map(m=>({target:m[1],id:m[2],mission:m[3]==='1'}));
}
export function chooseScience(assignments,previous,defaults){
 return (previous??defaults).filter(p=>assignments.some(a=>a.roomId===(p.mission?'mission:missing-operative-001:':'base:')+p.target&&basename(a.assetId)===p.id+'.prefab'));
}
export function convertedMaterial(template,warehouseGuids,scienceGuids){
 let value=template.replace('m_Name: MeshyWarehouse','m_Name: MeshyScience');
 for(let n=0;n<warehouseGuids.length;n++)value=value.replaceAll(warehouseGuids[n],scienceGuids[n]);
 return value;
}
export function projectScience(root,{check=false}={}){
 const game=resolve(root,'unity/StargateOrionis/Assets'),lab=resolve(root,'unity/OrionisRoomArtLab/Assets/RoomArtLab/Art',pack),dest=resolve(game,'Orionis/Art',pack);
 const put=(p,value)=>{if(existsSync(p)&&read(p).replaceAll('\r\n','\n')===value.replaceAll('\r\n','\n'))return;if(check)throw Error('Science projection stale: '+p);writeFileSync(p,value);};
 const manifest=JSON.parse(read(resolve(lab,'Data/manifest.json'))),spec=JSON.parse(read(resolve(root,'demos/shared/data/map-presentation/science-prop-selections.json')));
 if(manifest.assets.length!==16)throw Error('Expected the reviewed sixteen science props');
 // Only this pack's built-in lab material may be converted automatically.
 // Later native/game-side material edits are preserved.
 const material=resolve(dest,'Materials/MeshyScience.mat'),urp=resolve(game,'Orionis/Art/MeshyWarehouse/Materials/MeshyWarehouse.mat');
 if(!existsSync(material))throw Error('Run the Meshy dependency stager first');
 if(/guid: ce670dc2956546c4994f973cd46c3c25/.test(read(material))){
  if(check)throw Error('Science material still uses the lab shader');
  const textures=['base-color.jpg','normal.jpg','metallic-smoothness.png'];
  put(material,convertedMaterial(read(urp),textures.map(n=>guid(resolve(game,'Orionis/Art/MeshyWarehouse/Textures',n))),textures.map(n=>guid(resolve(dest,'Textures',n)))));
 }
 if(!read(material).includes('guid: 933532a4fcc9baf4fa0491de14d08ed7'))throw Error('Science material must use the installed URP/Lit shader');
 for(const folder of ['Models','Textures','Prefabs','Data'])for(const name of readdirSync(resolve(lab,folder))){
  const source=resolve(lab,folder,name),target=resolve(dest,folder,name);
  if(!existsSync(target)||!readFileSync(source).equals(readFileSync(target)))throw Error('Differing/missing prepared science dependency: '+target);
 }
 const path=resolve(game,'Orionis/Resources/GameMapArt/catalog.asset');let catalog=read(path);
 const assignments=JSON.parse(read(resolve(root,'unity/OrionisRoomArtLab/ProjectSettings/RoomArtAssignments.json'))).assignments;
 const selected=chooseScience(assignments,/^  science:/m.test(catalog)?placements(catalog,'science'):null,spec.placements).map(p=>({target:p.target,mission:p.mission,id:p.id}));
 const ids=manifest.assets.map(a=>a.id);
 if(new Set(ids).size!==16||[...selected,...spec.objects].some(p=>!ids.includes(p.id)))throw Error('Invalid science selection');
 // Preserve every pre-existing reference/choice; append only missing alternatives.
 for(const id of ids.sort())if(!catalog.includes('  - id: '+id+'\n')&&!catalog.includes('  - id: '+id+'\r\n')){
  const p=resolve(dest,'Prefabs',id+'.prefab'),entry='  - id: '+id+'\n    prefab: {fileID: '+prefabRoot(read(p),id)+', guid: '+guid(p)+', type: 3}\n';
  catalog=catalog.replace(/^  yardGrass:/m,entry+'  yardGrass:');
 }
 const replace=(name,value)=>{const pattern=new RegExp('^  '+name+':[^\\n]*\\n(?:  -[^\\n]*\\n|    [^\\n]*\\n)*','m');catalog=pattern.test(catalog)?catalog.replace(pattern,value):catalog.replace(/\s*$/,'\n')+value;};
 const selectionText=rows=>rows.length?'\n'+rows.map(p=>'  - target: '+p.target+'\n    id: '+p.id+'\n    mission: '+(p.mission?1:0)+'\n').join(''):' []\n';
 replace('science','  science:'+selectionText(selected));
 const objects=spec.objects.filter(p=>ids.includes(p.id));
 replace('objects','  objects:\n'+objects.map(p=>'  - subject: '+p.subject+'\n    id: '+p.id+'\n').join(''));
 put(path,catalog);
 put(resolve(dest,'Data/game-placements.json'),JSON.stringify({placements:selected,objects},null,2)+'\n');
 const mission=JSON.parse(read(resolve(root,'demos/shared/data/offworld/missing-operative-001.finalized.json'))),sidecar=JSON.parse(read(resolve(root,'demos/shared/data/map-presentation/missing-operative-001.json')));
 const layout=missionLayout(mission,sidecar);
 validatePresentation({...mission,mapPresentation:layout});
 put(resolve(game,'Orionis/Resources/GameMapArt/mission-locations.json'),JSON.stringify({missions:{[mission.mission.missionId]:layout}},null,2)+'\n');
 const meta=resolve(dest,'Data/game-placements.json.meta');if(!existsSync(meta))put(meta,'fileFormatVersion: 2\nguid: '+createHash('sha256').update('Orionis/MeshyScience/game-placements').digest('hex').slice(0,32)+'\nTextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n');
 return {models:ids.length,placements:selected.length,objectModels:objects.length};
}
