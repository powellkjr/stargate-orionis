import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
import {createHash} from 'node:crypto';
const root=fileURLToPath(new URL('../../',import.meta.url));
const packs={hair:['meshy-head-accessories-2026-10-30','GeneratedHeadAccessories'],headgear:['meshy-headgear-2026-10-30','GeneratedHeadgear']};
const pack=process.argv[3]??'hair';if(!Object.hasOwn(packs,pack))throw Error('Use hair or headgear');
const batch=path.join(root,'artwork',packs[pack][0]);
const target=path.join(root,'unity/OrionisArtLab/Assets/Orionis/Art',packs[pack][1]);
const manifest=JSON.parse(fs.readFileSync(path.join(batch,'manifest.json')));
if(manifest.assets.length!==16||new Set(manifest.assets.map(x=>x.id)).size!==16)throw Error('Expected16 distinct accessories');
const files=manifest.assets.map(a=>[a.fit_fbx,'Models/'+a.id+'.fbx']);
for(const texture of Object.values(manifest.textures))files.push([texture.file,'Textures/'+path.basename(texture.file)]);
files.push(['manifest.json','manifest.json']);
const hash=p=>createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const mode=process.argv[2]??'check';if(!['stage','check'].includes(mode))throw Error('Use stage or check');
let written=0;
for(const [source,destination] of files){
 const from=path.join(batch,source),to=path.join(target,destination);
 if(mode==='stage'&&(!fs.existsSync(to)||hash(from)!==hash(to))){fs.mkdirSync(path.dirname(to),{recursive:true});fs.copyFileSync(from,to);written++;}
 if(!fs.existsSync(to)||hash(from)!==hash(to))throw Error('Missing/stale Art Lab accessory: '+destination);
}
console.log(JSON.stringify({passed:true,accessories:16,files:files.length,written,gameAssetsChanged:false,productionReady:false}));
