import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
import {root,records,validate} from './character-appearance-data.mjs';
export const hairModels=JSON.parse(fs.readFileSync(path.join(root,'demos/shared/data/character-model-bindings.json'))).hairStyles;
export function importSourceHair(data,presentation){
 const result=structuredClone(data),changes=[];
 for(const [id,look] of Object.entries(result.units)){
  const source=presentation.units[id]?.portrait?.appearance;if(!source)throw Error('Missing original portrait recipe for '+id);
  if(!Object.hasOwn(hairModels,source.hairStyle))throw Error('No matching hairstyle for '+id+': '+source.hairStyle);
  if(!/^#[0-9a-f]{6}$/i.test(source.hairColor))throw Error('Invalid original hair color for '+id);
  changes.push({id,sourceStyle:source.hairStyle,hair:hairModels[source.hairStyle],hairColor:source.hairColor,previousHair:look.hair??'',previousColor:look.hairColor??''});
  look.hair=hairModels[source.hairStyle];look.hairColor=source.hairColor;
 }
 if(changes.some(c=>c.hair!==c.previousHair||c.hairColor!==c.previousColor))result.revision++;
 return {data:result,report:{personnel:changes.length,npcsPreserved:true,source:'personnel-presentation.json#/units/{id}/portrait/appearance',approximation:'receding uses the supplied close-cropped variant; no distinct receding mesh exists',changes}};
}
if(process.argv[1]&&path.resolve(process.argv[1])===fileURLToPath(import.meta.url)){
 const file=path.join(root,'demos/shared/data/character-appearances.json'),folder=path.join(root,'artwork/head-accessory-art-lab/source-hair');fs.mkdirSync(folder,{recursive:true});
 const lease=fs.openSync(file+'.lock','wx');
 try{
  const text=fs.readFileSync(file,'utf8'),source=JSON.parse(fs.readFileSync(path.join(root,'demos/shared/data/personnel-presentation.json'))),result=importSourceHair(JSON.parse(text),source);
  const catalog=JSON.parse(fs.readFileSync(path.join(root,'artwork/personnel-configuration/dependencies.json'))),schema=JSON.parse(fs.readFileSync(path.join(root,'demos/shared/data/character-appearances.schema.json')));validate(result.data,records(),catalog.parts,schema,catalog.accessories??[]);
  const before=path.join(folder,'before-character-appearances.json');if(!fs.existsSync(before))fs.writeFileSync(before,text);
  fs.writeFileSync(file+'.tmp',JSON.stringify(result.data,null,2)+'\n');fs.renameSync(file+'.tmp',file);fs.writeFileSync(path.join(folder,'import-report.json'),JSON.stringify(result.report,null,2)+'\n');console.log(JSON.stringify({personnel:result.report.personnel,sourceHairImported:true,npcsPreserved:true}));
 }finally{fs.closeSync(lease);fs.unlinkSync(file+'.lock');}
}
