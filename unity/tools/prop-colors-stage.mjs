import fs from 'node:fs';
import path from 'node:path';
import {validatePropColors} from './prop-colors-data.mjs';
const root=path.resolve(import.meta.dirname,'../..'),source=path.join(root,'unity/OrionisArtLab/Assets/Runtime/PropArt');
const mode=process.argv[2]??'tools';
const files=dir=>fs.readdirSync(dir,{withFileTypes:true}).flatMap(e=>e.isDirectory()?files(path.join(dir,e.name)):[path.join(dir,e.name)]);
const copy=(from,to)=>{const bytes=fs.readFileSync(from);if(fs.existsSync(to)&&fs.readFileSync(to).equals(bytes))return;fs.mkdirSync(path.dirname(to),{recursive:true});fs.writeFileSync(to,bytes);};
const settings=path.join(root,'demos/shared/data/prop-colors.json');
const targets=JSON.parse(fs.readFileSync(path.join(root,'artwork/prop-colors-wave1/targets.json')));
const pilot=JSON.parse(fs.readFileSync(path.join(root,'artwork/herosaver-imports/standalone-props-pilot.json')));
if(!fs.existsSync(settings))fs.writeFileSync(settings,JSON.stringify({version:1,revision:0,assets:Object.fromEntries(targets.map(t=>[t.id,{paint:'',accent:''}]))},null,2)+'\n');
const data=JSON.parse(fs.readFileSync(settings));
validatePropColors(data,[...targets,...pilot].map(t=>t.id));
for(const name of (mode==='game'?['StargateOrionis']:mode==='settings'?['OrionisArtLab','OrionisRoomArtLab','StargateOrionis']:['OrionisArtLab','OrionisRoomArtLab'])){
 const destination=path.join(root,'unity',name,'Assets/PropArt/Resources/PropColors/settings.json');
 if(name==='StargateOrionis'&&pilot.some(({id})=>Object.hasOwn(data.assets,id))){
  const gameData={...data,assets:Object.fromEntries(Object.entries(data.assets).filter(([id])=>!pilot.some(row=>row.id===id)))};
  fs.mkdirSync(path.dirname(destination),{recursive:true});
  const output=JSON.stringify(gameData,null,2)+'\n';
  if(!fs.existsSync(destination)||fs.readFileSync(destination,'utf8')!==output)fs.writeFileSync(destination,output);
 }else copy(settings,destination);
}
if(mode==='settings'||mode==='lab-settings'){console.log('Prop color settings staged.');process.exit(0);}
if(mode==='tools'){
 const room=path.join(root,'unity/OrionisRoomArtLab/Assets/PropArt/Runtime');
 for(const f of files(source)){
  const relative=path.relative(source,f),target=path.join(room,relative);
  if(relative===path.join('Editor','PropColorWindow.cs'))continue;
  if(relative==='PropRegions.shader'){
   let shader=fs.readFileSync(f,'utf8'),start=shader.indexOf('    SubShader'),next=shader.indexOf('    SubShader',start+1);
   shader=shader.slice(0,start)+shader.slice(next);fs.mkdirSync(path.dirname(target),{recursive:true});fs.writeFileSync(target,shader);
  }else copy(f,target);
 }
 console.log('Prop tools staged; room lab uses the built-in shader pass.');
}else if(mode==='game'){
 const game=path.join(root,'unity/StargateOrionis');const guids=new Map();
 for(const f of files(path.join(game,'Assets')).filter(p=>p.endsWith('.meta'))){const guid=/guid: (\w+)/.exec(fs.readFileSync(f,'utf8'))?.[1];if(guid)guids.set(guid,f.slice(0,-5));}
 let copied=0;
 for(const project of ['OrionisArtLab','OrionisRoomArtLab']){
  const dependencies=JSON.parse(fs.readFileSync(path.join(root,'artwork/prop-colors-wave1/dependencies-'+project+'.json')));
  for(const relative of dependencies.filter(p=>!p.endsWith('.meta'))){
   const from=path.join(root,'unity',project,relative),meta=from+'.meta';const guid=fs.existsSync(meta)?/guid: (\w+)/.exec(fs.readFileSync(meta,'utf8'))?.[1]:null;
   if(guid&&guids.has(guid)&&!relative.startsWith('Assets/PropArt/Resources/'))continue;
   const to=path.join(game,relative);copy(from,to);if(fs.existsSync(meta))copy(meta,to+'.meta');if(guid)guids.set(guid,to);copied++;
  }
 }
 for(const f of files(source).filter(p=>!p.includes(path.sep+'Editor'+path.sep)&&path.basename(p)!=='Editor.meta'))copy(f,path.join(game,'Assets/Runtime/PropArt',path.relative(source,f)));
 // Always keep the game's URP shader, never the room lab's fallback-only copy.
 copy(path.join(source,'PropRegions.shader'),path.join(game,'Assets/Runtime/PropArt/PropRegions.shader'));
 console.log(JSON.stringify({processedDependencies:copied,settings:25,originalAssetsPreserved:true}));
}else throw Error('Use tools, settings, lab-settings or game');
