import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync,readdirSync} from 'node:fs';
import {resolve,basename} from 'node:path';
import {createHash} from 'node:crypto';
import {guid,prefabRoot,chooseScience,projectScience,missionLayout} from './science-art-projection.mjs';
const root=resolve(import.meta.dirname,'../..'),game=resolve(root,'unity/StargateOrionis/Assets'),lab=resolve(root,'unity/OrionisRoomArtLab/Assets/RoomArtLab/Art/MeshyScience'),dest=resolve(game,'Orionis/Art/MeshyScience');
const read=p=>readFileSync(p,'utf8'),hash=p=>createHash('sha256').update(readFileSync(p)).digest('hex');
const files=p=>readdirSync(p,{withFileTypes:true}).flatMap(e=>e.isDirectory()?files(resolve(p,e.name)):[resolve(p,e.name)]);
const spec=JSON.parse(read(resolve(root,'demos/shared/data/map-presentation/science-prop-selections.json')));
test('saved keyed layouts replace sketches and retain deliberate marker deletion',()=>{
 const sketch={version:1,markerTypes:[{id:'type'}],markers:[{id:'kept'},{id:'deleted'}],doorAnchors:[]};const authored={...structuredClone(sketch),markers:[{id:'kept',facing:90}]};assert.deepEqual(missionLayout({mapPresentation:authored},sketch),authored);assert.deepEqual(missionLayout({},sketch),sketch);assert.notEqual(missionLayout({},sketch),sketch);
});
test('all forty-three catalog alternatives resolve to their exact game prefab roots',()=>{
 const map=new Map(files(resolve(game,'Orionis/Art')).filter(p=>p.endsWith('.prefab')).map(p=>[guid(p),p]));
 const catalog=read(resolve(game,'Orionis/Resources/GameMapArt/catalog.asset'));
 const entries=[...catalog.matchAll(/^  - id: (.+)\r?\n    prefab: \{fileID: (\d+), guid: ([a-f0-9]{32}), type: 3\}/gm)];
 assert.equal(entries.length,43);assert.equal(new Set(entries.map(m=>m[1])).size,43);
 for(const m of entries){const path=map.get(m[3]);assert(path,m[1]);assert.equal(prefabRoot(read(path),m[1]),m[2]);}
});
test('all sixteen props preserve exact lab meshes, prefab anchors, LODs and source metadata',()=>{
 const prefabs=files(resolve(dest,'Prefabs')).filter(p=>p.endsWith('.prefab'));assert.equal(prefabs.length,16);
 for(const folder of ['Models','Prefabs','Textures','Data'])for(const path of files(resolve(lab,folder)))assert.equal(hash(resolve(dest,folder,path.slice(resolve(lab,folder).length+1))),hash(path),path);
 for(const p of prefabs){const text=read(p);for(const anchor of ['Placement anchors','Center','Front','Back','Left','Right','FrontLeft','FrontRight','BackLeft','BackRight'])assert.match(text,new RegExp('m_Name: '+anchor+'\\r?\\n'));assert.match(text,/!u!205 /);assert.match(text,/!u!65 /);}
 const index=new Map(files(dest).filter(p=>p.endsWith('.meta')).map(p=>[/guid: (\w+)/.exec(read(p))?.[1],p]));
 for(const p of prefabs)for(const ref of read(p).matchAll(/guid: ([a-f0-9]{32})/g))assert(index.has(ref[1]),p+' unresolved dependency '+ref[1]);
});
test('copied science material has URP PBR bindings and correct texture import modes',()=>{
 const material=read(resolve(dest,'Materials/MeshyScience.mat'));assert.match(material,/guid: 933532a4fcc9baf4fa0491de14d08ed7/);assert.match(material,/_NORMALMAP/);assert.match(material,/_METALLICSPECGLOSSMAP/);assert.match(material,/_Cull: 0/);
 for(const [name,property,srgb] of [['base-color.jpg','_BaseMap',1],['normal.jpg','_BumpMap',0],['metallic-smoothness.png','_MetallicGlossMap',0]]){
  const texture=resolve(dest,'Textures',name);assert.match(material,new RegExp(property+':[\\s\\S]*?guid: '+guid(texture)));assert.match(read(texture+'.meta'),new RegExp('sRGBTexture: '+srgb));
 }
 assert.match(read(resolve(dest,'Textures/normal.jpg.meta')),/textureType: 1/);
});
test('science defaults respect lab assignments, existing selections and explicit empty selections',()=>{
 const assignments=JSON.parse(read(resolve(root,'unity/OrionisRoomArtLab/ProjectSettings/RoomArtAssignments.json'))).assignments;
 assert.equal(chooseScience(assignments,null,spec.placements).length,18);
 assert.equal(new Set(spec.placements.map(p=>p.id)).size,16);
 const previous=[spec.placements[0]];assert.deepEqual(chooseScience(assignments,previous,spec.placements),previous);assert.deepEqual(chooseScience(assignments,[],spec.placements),[]);
 assert.deepEqual(chooseScience(assignments.filter(a=>basename(a.assetId)!==previous[0].id+'.prefab'),previous,spec.placements),[]);
});
test('mission object bindings point to existing visible-source actors without altering visibility data',()=>{
 const source=read(resolve(game,'Orionis/Resources/OffworldCharacters/catalog.asset'));
 const ids=JSON.parse(read(resolve(dest,'Data/manifest.json'))).assets.map(a=>a.id);assert.equal(spec.objects.length,7);
 for(const p of spec.objects){assert.match(source,new RegExp('  - id: '+p.subject+'\\r?\\n'));assert(ids.includes(p.id));}
 assert.equal(spec.objects.some(p=>p.subject==='lab-mounted-rifle-01'),false,'The concealed mounted weapon keeps its discovery/identity presentation');
});
test('promotion freshness check is read-only and idempotent',()=>{
 const tracked=[resolve(game,'Orionis/Resources/GameMapArt/catalog.asset'),...files(dest)];const before=tracked.map(hash);
 assert.deepEqual(projectScience(root,{check:true}),{models:16,placements:18,objectModels:7});assert.deepEqual(tracked.map(hash),before);
});
