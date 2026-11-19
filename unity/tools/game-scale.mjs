// The JSON is authoritative. All three Unity projects consume identical projections.
import {readFileSync,writeFileSync,mkdirSync,existsSync} from 'node:fs';
import {resolve,dirname} from 'node:path';
import {fileURLToPath,pathToFileURL} from 'node:url';
export const root=fileURLToPath(new URL('../../',import.meta.url));
export const source=resolve(root,'demos/shared/data/game-scale.json');
export const gameScale=JSON.parse(readFileSync(source,'utf8'));
const groups={rooms:['cellSize','wallHeight','wallDepth','junctionSize','floorThickness'],actors:['toonModelScale','referenceHeight'],props:['furnitureScale','gateAutoPlacementScale']};
if(gameScale.version!==1||gameScale.unityUnitsPerMetre!==1)throw Error('Unsupported game scale convention.');
for(const [group,keys] of Object.entries(groups)){
 if(!gameScale[group]||Object.keys(gameScale[group]).some(k=>!keys.includes(k)))throw Error('Unknown scale group/key: '+group);
 for(const key of keys)if(!Number.isFinite(gameScale[group][key])||gameScale[group][key]<=0)throw Error('Invalid scale: '+group+'.'+key);
}
if(gameScale.rooms.junctionSize>=gameScale.rooms.cellSize||gameScale.rooms.wallDepth>=gameScale.rooms.cellSize)throw Error('Wall dimensions must fit inside a cell.');
const fields=Object.values(groups).flatMap(keys=>keys).map(key=>{
 const group=Object.keys(groups).find(g=>groups[g].includes(key));return `  public const float ${key[0].toUpperCase()+key.slice(1)}=${gameScale[group][key]}f;`;
});
export const code=`// Generated from demos/shared/data/game-scale.json. Do not edit this projection.\nnamespace Orionis.Scale\n{\n public static class GameScale\n {\n  public const float UnityUnitsPerMetre=1f;\n${fields.join('\n')}\n }\n}\n`;
const assembly=JSON.stringify({name:'Orionis.Scale',autoReferenced:true},null,2)+'\n';
const editorAssembly=JSON.stringify({name:'Orionis.Scale.Editor',includePlatforms:['Editor']},null,2)+'\n';
const sync=readFileSync(resolve(root,'unity/shared/scale/GameScaleSourceSync.cs'),'utf8');
const reference=readFileSync(resolve(root,'unity/shared/scale/GameScaleReference.cs'),'utf8');
export function stageScale(check=false){
 let changed=0;
 for(const project of ['StargateOrionis','OrionisArtLab','OrionisRoomArtLab']){
  const folder=resolve(root,'unity',project,'Assets/SharedScale');
  for(const [name,text] of [['GameScale.cs',code],['GameScaleReference.cs',reference],['Orionis.Scale.asmdef',assembly],['Editor/GameScaleSourceSync.cs',sync],['Editor/Orionis.Scale.Editor.asmdef',editorAssembly]]){
   const target=resolve(folder,name);if(existsSync(target)&&readFileSync(target,'utf8')===text)continue;
   if(check)throw Error('Stale game scale projection: '+project+'/'+name);
   mkdirSync(dirname(target),{recursive:true});writeFileSync(target,text);changed++;
  }
 }
 return changed;
}
if(process.argv[1]&&pathToFileURL(resolve(process.argv[1])).href===import.meta.url)console.log(JSON.stringify({projects:3,changed:stageScale(process.argv.includes('--check'))}));
