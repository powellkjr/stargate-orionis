import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
import {records,root} from './character-appearance-data.mjs';
const read=p=>JSON.parse(fs.readFileSync(path.join(root,p),'utf8'));
export function buildFirstPass(input){
 const {rows,policy}=input,{names,presentation,bindings,overrides}=structuredClone(input);
 const changes=[],retainedOverrides=[];let female=0,male=0,facialHairCorrections=0;
 for(const [profession,additions] of Object.entries(policy.additionalGivenNames))for(const name of additions)if(!names.pools[profession].first.includes(name))names.pools[profession].first.push(name);
 for(const row of rows){
  const entry=presentation.units[row.id],a=entry.portrait.appearance;
  entry.presentation=policy.femaleFaceStyles.includes(a.faceStyle)||policy.femaleHairStyles.includes(a.hairStyle)?'FEMALE':'MALE';
  if(entry.presentation==='FEMALE'){female++;if(a.facialHairStyle!==policy.femaleFacialHairStyle){a.facialHairStyle=policy.femaleFacialHairStyle;facialHairCorrections++;}}else male++;
 }
 for(const [profession,group] of Object.entries(Object.groupBy(rows,r=>r.profile.toLowerCase()))){
  const pool=names.pools[profession],tags=policy.givenNames[profession],used=new Set(),assigned=new Map();pool.assignments??={};
  const firstOf=row=>row.label.split(' ')[0];
  const allowed=(row,first)=>tags[presentation.units[row.id].presentation].includes(first)||tags.UNISEX.includes(first);
  // Preserve every already-compatible name before filling mismatches.
  for(const row of group){const first=firstOf(row);if(allowed(row,first)&&!used.has(first)){assigned.set(row.id,first);used.add(first);}}
  for(const row of group)if(!assigned.has(row.id)){
   const preferred=tags[presentation.units[row.id].presentation];
   const candidates=[...group.map(firstOf).filter(n=>preferred.includes(n)),...pool.first.filter(n=>preferred.includes(n)),...tags.UNISEX];const first=candidates.find(n=>!used.has(n)&&allowed(row,n));
   if(!first)throw Error('No unused compatible given name for '+row.id);assigned.set(row.id,first);used.add(first);
  }
  for(const row of group){pool.assignments[row.id]=assigned.get(row.id);const oldFirst=firstOf(row),name=assigned.get(row.id)+row.label.slice(oldFirst.length);changes.push({id:row.id,fromName:row.label,toName:name,presentation:presentation.units[row.id].presentation});}
 }
 const femaleHeads=Object.entries(bindings.heads).filter(([,h])=>h.presentation==='FEMALE').map(([id])=>id);
 for(const row of rows){
  const binding=bindings.units[row.id],sex=presentation.units[row.id].presentation;
  if(bindings.heads[binding.head]?.presentation!==sex){const heads=sex==='FEMALE'?femaleHeads:policy.maleHeadChoices;binding.head=heads[(Number(row.id.slice(5))-1)%heads.length];}
  binding.presentation=sex;
  if(overrides.units[row.id]){retainedOverrides.push(row.id);continue;}
  const outfit=bindings.outfits[binding.profile];
  overrides.units[row.id]={head:binding.head,body:outfit.body,headPalette:binding.head.startsWith('TS_')?outfit.palette:'',bodyPalette:outfit.palette,headTint:'#FFFFFFFF',bodyTint:'#FFFFFFFF',portraitId:row.id,portraitImage:''};
 }
 overrides.revision++;
 presentation.assignmentPolicy='personnel-profile-policy.json';
 names.profileAssignmentProvenance={date:'2026-10-29',method:'Explicit per-Unit first-name assignments aligned to user-authored portrait presentation conventions; surnames and persistent IDs retained.',additionalGivenNames:policy.additionalGivenNames};
 return {names,presentation,bindings,overrides,report:{female,male,facialHairCorrections,renamed:changes.filter(c=>c.fromName!==c.toName),assignments:changes,retainedOverrides,skinSeparation:'Assessment only; no mesh, material, texture or skin-tint implementation.'}};
}
export function preload(){
 const data='demos/shared/data/',folder=path.join(root,'artwork/personnel-configuration/first-pass');fs.mkdirSync(folder,{recursive:true});
 const files={names:'personnel-names.json',presentation:'personnel-presentation.json',bindings:'character-model-bindings.json',overrides:'character-appearances.json'};
 const input={rows:records().units,policy:read(data+'personnel-profile-policy.json')};
 for(const [key,file] of Object.entries(files)){input[key]=read(data+file);const backup=path.join(folder,'before-'+file);if(!fs.existsSync(backup))fs.copyFileSync(path.join(root,data+file),backup);}
 const pin=path.join(root,'unity/tools/fixtures/personnel-before-profile-preload.json');
 if(!fs.existsSync(pin)){
  const snapshot=read('unity/StargateOrionis/Assets/Orionis/Data/Generated/bootstrap.json');
  fs.writeFileSync(pin,JSON.stringify({baseName:snapshot.baseName,roomDefinitions:snapshot.roomDefinitions,rooms:snapshot.rooms,units:snapshot.units},null,2)+'\n');
  fs.copyFileSync(path.join(root,'unity/StargateOrionis/Assets/Orionis/Data/Generated/bootstrap.json'),path.join(folder,'before-bootstrap.json'));
 }
 const result=buildFirstPass(input);
 for(const [key,file] of Object.entries(files))fs.writeFileSync(path.join(root,data+file),JSON.stringify(result[key],null,2)+'\n');
 fs.writeFileSync(path.join(folder,'report.json'),JSON.stringify(result.report,null,2)+'\n');return result.report;
}
if(process.argv[1]&&path.resolve(process.argv[1])===fileURLToPath(import.meta.url))console.log(JSON.stringify(preload()));
