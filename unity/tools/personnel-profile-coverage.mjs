import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
import {records, root, stage} from './character-appearance-data.mjs';
export function coverage(base=root){
 const index=records(base),data=JSON.parse(fs.readFileSync(path.join(base,'demos/shared/data/character-appearances.json'),'utf8'));
 const rows=[...index.units,...index.npcs].map(person=>{
  const look=data[person.kind]?.[person.key],image=look?.portraitImage;
  const source=image&&path.join(base,'artwork/personnel-configuration/portraits',image+'.png');
  const resource=image&&path.join(base,'unity/StargateOrionis/Assets/Orionis/Resources/CharacterAppearances/Portraits',image+'.png');
  const sourceExists=!!source&&fs.existsSync(source),resourceExists=!!resource&&fs.existsSync(resource);
  const bytes=sourceExists?fs.readFileSync(source):null;
  const sourceValid=!!bytes&&bytes.length>1000&&bytes.subarray(0,8).equals(Buffer.from([137,80,78,71,13,10,26,10]));
  const resourceMatches=sourceValid&&resourceExists&&bytes.equals(fs.readFileSync(resource));
  return {kind:person.kind,key:person.key,label:person.label,configured:!!look,head:look?.head??'',body:look?.body??'',portraitImage:image??'',sourceExists,sourceValid,resourceExists,resourceMatches};
 });
 return {personnel:index.units.length,npcs:index.npcs.length,total:rows.length,configured:rows.filter(r=>r.configured).length,modelPortraits:rows.filter(r=>r.sourceValid).length,resources:rows.filter(r=>r.resourceMatches).length,missing:rows.filter(r=>!r.configured||!r.sourceValid||!r.resourceMatches),rows};
}
async function render(){
 const project=path.join(root,'unity/OrionisRoomArtLab');
 const descriptor=JSON.parse(fs.readFileSync(path.join(project,'Library/Pipeline/.unity-pipeline-port'),'utf8'));
 const normalize=p=>path.resolve(p).replaceAll('\\','/').toLowerCase();
 if(normalize(descriptor.projectPath)!==normalize(project))throw Error('Wrong character lab descriptor');
 let totalRendered=0;
 for(let batch=0;batch<30;batch++){
  const response=await fetch(`http://127.0.0.1:${descriptor.port}/api/exec`,{method:'POST',headers:{Authorization:`Bearer ${descriptor.evalToken}`,'Content-Type':'application/json'},body:JSON.stringify({command:'eval',parameters:{code:'return Orionis.Editor.PersonnelAppearanceWindow.FillMissingModelPortraits(8);',timeout:60000}}),signal:AbortSignal.timeout(65000)});
  const result=await response.json();
  if(!response.ok||result.success===false||result.result?.success===false)throw Error(JSON.stringify(result));
  const report=result.result?.result;if(!report?.passed)throw Error(JSON.stringify(result));
  totalRendered+=report.rendered;console.log(JSON.stringify({...report,totalRendered}));
  if(!report.remaining)return;
  if(!report.rendered)throw Error('No progress rendering missing portraits');
 }
 throw Error('Portrait batch limit exceeded');
}
if(process.argv[1]&&path.resolve(process.argv[1])===fileURLToPath(import.meta.url)){
 const command=process.argv[2]??'audit';
 if(!['audit','check','render','stage'].includes(command))throw Error('Use audit, check, render or stage');
 if(command==='render')await render();
 else if(command==='stage')console.log(JSON.stringify(stage()));
 else {
  const report=coverage(),folder=path.join(root,'artwork/personnel-configuration/profile-coverage');fs.mkdirSync(folder,{recursive:true});
  fs.writeFileSync(path.join(folder,'coverage.json'),JSON.stringify(report,null,2)+'\n');
  console.log(JSON.stringify({...report,rows:undefined,missing:report.missing.map(r=>({key:r.key,configured:r.configured,sourceExists:r.sourceExists,resourceExists:r.resourceExists}))}));
  if(command==='check'&&report.missing.length)process.exitCode=1;
 }
}
