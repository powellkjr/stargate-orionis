import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
import {root} from './character-appearance-data.mjs';
export function importSourceColors(data,presentation){
 const result=structuredClone(data),changes=[];
 for(const [id,look] of Object.entries(result.units)){
  const source=presentation.units[id]?.portrait?.appearance;if(!source)throw Error('Missing original portrait colors for '+id);
  for(const field of ['skinColor','uniformColor'])if(!/^#[0-9a-f]{6}$/i.test(source[field]))throw Error('Invalid original '+field+' for '+id);
  changes.push({id,skinColor:source.skinColor,bodyTint:source.uniformColor,previousSkinColor:look.skinColor??'',previousBodyTint:look.bodyTint});
  look.skinColor=source.skinColor;look.bodyTint=source.uniformColor;
 }
 if(changes.some(c=>c.skinColor!==c.previousSkinColor||c.bodyTint!==c.previousBodyTint))result.revision++;
 return {data:result,report:{personnel:changes.length,skinSource:'personnel-presentation.json#/units/{id}/portrait/appearance/skinColor',bodyTintSource:'personnel-presentation.json#/units/{id}/portrait/appearance/uniformColor',npcsPreserved:true,changes}};
}
if(process.argv[1]&&path.resolve(process.argv[1])===fileURLToPath(import.meta.url)){
 const file=path.join(root,'demos/shared/data/character-appearances.json'),source=path.join(root,'demos/shared/data/personnel-presentation.json'),folder=path.join(root,'artwork/personnel-configuration/skin-color-pass');
 const lease=fs.openSync(file+'.lock','wx');
 try {
 const result=importSourceColors(JSON.parse(fs.readFileSync(file)),JSON.parse(fs.readFileSync(source)));fs.mkdirSync(folder,{recursive:true});
 const before=path.join(folder,'before-character-appearances.json');if(!fs.existsSync(before))fs.copyFileSync(file,before);
 const temporary=file+'.tmp';fs.writeFileSync(temporary,JSON.stringify(result.data,null,2)+'\n');fs.renameSync(temporary,file);fs.writeFileSync(path.join(folder,'source-color-import.json'),JSON.stringify(result.report,null,2)+'\n');console.log(JSON.stringify({personnel:result.report.personnel,sourceColorsImported:true,npcsPreserved:true}));
 } finally {fs.closeSync(lease);fs.unlinkSync(file+'.lock');}
}
