import {readFileSync,existsSync,readdirSync,mkdirSync,copyFileSync} from 'node:fs';
import {resolve,dirname} from 'node:path';
import {projectScience} from './science-art-projection.mjs';
const root=resolve(import.meta.dirname,'../..'),game=resolve(root,'unity/StargateOrionis/Assets'),lab=resolve(root,'unity/OrionisRoomArtLab/Assets/RoomArtLab/Art');
function files(dir){return readdirSync(dir,{withFileTypes:true}).flatMap(e=>e.isDirectory()?files(resolve(dir,e.name)):[resolve(dir,e.name)]);}
const guids=new Map();for(const f of files(game).filter(f=>f.endsWith('.meta'))){const id=/guid: (\w+)/.exec(readFileSync(f,'utf8'))?.[1];if(id)guids.set(id,f);}
let copied=0;
const check=process.argv.includes('--check');
for(const pack of ['MeshyGates','MeshyFurniture','MeshyWarehouse','MeshyScience'])for(const folder of ['Models','Materials','Textures','Prefabs','Data']){
 const source=resolve(lab,pack,folder);if(!existsSync(source))continue;
 for(const f of files(source)){
  if(!/\.(fbx|mat|jpg|png|prefab|json|meta)$/i.test(f))continue;
  if(folder==='Materials'&&!['MeshyFurniture.mat','MeshyWarehouse.mat','MeshyScience.mat','NeutralSourcePreview.mat'].includes(f.split(/[\\/]/).at(-1).replace(/\.meta$/,'')))continue;
  const target=resolve(game,'Orionis/Art',pack,folder,f.slice(source.length+1));
  if(f.endsWith('.meta')){const id=/guid: (\w+)/.exec(readFileSync(f,'utf8'))?.[1];if(id&&guids.has(id)&&guids.get(id)!==target)throw Error('GUID collision: '+target+' / '+guids.get(id));}
  // Repeated staging preserves converted game materials and deliberate edits.
  if(!existsSync(target)){if(check)throw Error('Missing Meshy dependency: '+target);mkdirSync(dirname(target),{recursive:true});copyFileSync(f,target);copied++;}
 }
}
const science=projectScience(root,{check});
console.log(JSON.stringify({check,copied,science,labOriginalsPreserved:true}));
