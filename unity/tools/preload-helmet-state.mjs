import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
import {root,records,validate} from './character-appearance-data.mjs';

export function preloadHelmetState(data,bindings){
 const result=structuredClone(data),changes=[];
 for(const bucket of ['units','npcs'])for(const [id,look] of Object.entries(result[bucket])){
  const before=JSON.stringify(look);
  look.helmetState??='on';
  if(!Object.hasOwn(look,'bareHead')&&bindings.heads[look.head]?.bareHead)look.bareHead=bindings.heads[look.head].bareHead;
  if(JSON.stringify(look)!==before)changes.push({bucket,id,head:look.head,bareHead:look.bareHead??'',helmetState:look.helmetState});
 }
 if(changes.length)result.revision++;
 return {data:result,changes};
}
if(process.argv[1]&&path.resolve(process.argv[1])===fileURLToPath(import.meta.url)){
 const file=path.join(root,'demos/shared/data/character-appearances.json'),folder=path.join(root,'artwork/personnel-configuration/helmet-state');fs.mkdirSync(folder,{recursive:true});
 const lease=fs.openSync(file+'.lock','wx');
 try{
  const text=fs.readFileSync(file,'utf8'),bindings=JSON.parse(fs.readFileSync(path.join(root,'demos/shared/data/character-model-bindings.json')));
  const result=preloadHelmetState(JSON.parse(text),bindings),catalog=JSON.parse(fs.readFileSync(path.join(root,'artwork/personnel-configuration/dependencies.json'))),schema=JSON.parse(fs.readFileSync(path.join(root,'demos/shared/data/character-appearances.schema.json')));
  validate(result.data,records(),catalog.parts,schema,catalog.accessories??[]);
  const before=path.join(folder,'before-character-appearances.json');if(!fs.existsSync(before))fs.writeFileSync(before,text);
  if(result.changes.length){fs.writeFileSync(file+'.tmp',JSON.stringify(result.data,null,2)+'\n');fs.renameSync(file+'.tmp',file);}
  fs.writeFileSync(path.join(folder,'preload-report.json'),JSON.stringify({changes:result.changes,notes:'Legacy bundled headgear uses the configurable purchased bare base head; equipped head and all existing choices remain stored.'},null,2)+'\n');
  console.log(JSON.stringify({changed:result.changes.length,bareCounterparts:result.changes.filter(c=>c.bareHead).length}));
 }finally{fs.closeSync(lease);fs.unlinkSync(file+'.lock');}
}
