// Stage this authored sixteen-head pack into the independent character lab.
import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
const root=fileURLToPath(new URL('../../',import.meta.url));
const source=path.join(root,'artwork/meshy-heads-2026-10-30');
const target=path.join(root,'unity/OrionisArtLab/Assets/Orionis/Art/GeneratedHeads20261030');
const manifest=JSON.parse(fs.readFileSync(path.join(source,'manifest.json')));
const command=process.argv[2]??'check';if(!['stage','check'].includes(command))throw Error('Use stage or check');
if(manifest.assets.length!==16)throw Error('Expected the authored 4x4 head pack');
const files=[['manifest.json','manifest.json'],...manifest.assets.map(a=>['exports/rigged/'+a.fbx,'Models/'+a.fbx]),...['base-color-matched.png','normal.jpg'].map(f=>['textures/'+f,'Textures/'+f])];
let copied=0;
for(const [input,output] of files){
 const src=path.join(source,input),dst=path.join(target,output),data=fs.readFileSync(src);
 if(fs.existsSync(dst)&&fs.readFileSync(dst).equals(data))continue;
 if(command==='check')throw Error('Head pack staging differs: '+output);
 fs.mkdirSync(path.dirname(dst),{recursive:true});fs.writeFileSync(dst,data);copied++;
}
console.log(JSON.stringify({passed:true,heads:16,files:files.length,copied,labOnly:true}));
