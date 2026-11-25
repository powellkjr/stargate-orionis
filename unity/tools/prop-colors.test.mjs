import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import {validatePropColors} from './prop-colors-data.mjs';
const root=path.resolve(import.meta.dirname,'../..'),read=p=>JSON.parse(fs.readFileSync(path.join(root,p),'utf8'));
const folder='artwork/prop-colors-wave1/',targets=read(folder+'targets.json'),masks=read(folder+'mask-manifest.json');
test('all four pilot and twenty-one high-priority assets have owned nonempty UV masks and exact sources',()=>{
 const audited=read('artwork/recolor-candidate-audit/candidate-list.json').assets.filter(a=>['first','high'].includes(a.priority));
 assert.equal(targets.length,25);assert.deepEqual(new Set(masks.map(m=>m.id)),new Set(audited.map(a=>a.id)));
 for(const row of masks){assert(row.paintPixels>0,row.id);assert(fs.existsSync(path.join(root,'unity',row.project,row.source)),row.source);const png=fs.readFileSync(path.join(root,folder,row.mask));assert(png.subarray(0,8).equals(Buffer.from([137,80,78,71,13,10,26,10])));}
 assert(masks.find(m=>m.id==='headgear-09-engineering-hard-hat').accentPixels>0);
 // Verify the staged Unity resources, including the ScriptableObject script link.
 const game=path.join(root,'unity/StargateOrionis/Assets');
 const walk=dir=>fs.readdirSync(dir,{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(path.join(dir,e.name)):[path.join(dir,e.name)]);
 const guids=new Map();for(const f of walk(game).filter(f=>f.endsWith('.meta'))){const id=/^guid: (\w+)/m.exec(fs.readFileSync(f,'utf8'))?.[1];if(id){const existing=guids.get(id)??[];existing.push(f);guids.set(id,existing);}}
 const resources=path.join(game,'PropArt/Resources/PropColors');let count=0;
 for(const f of walk(resources).filter(f=>/\.(asset|mat)$/.test(f))){const text=fs.readFileSync(f,'utf8');for(const [,id] of text.matchAll(/guid: ([a-f0-9]{32})/g)){assert.equal(guids.get(id)?.length,1,`${f}: unresolved or duplicate GUID ${id}`);}if(f.endsWith('.asset')){assert.match(text,/m_Script: \{fileID: 11500000, guid: d447f58bc209e2a458f586a54a8a2efa/);count+=(text.match(/  - id:/g)??[]).length;}}
 assert.equal(count,25);
 for(const project of ['OrionisArtLab','OrionisRoomArtLab','StargateOrionis'])assert.deepEqual(read(`unity/${project}/Assets/PropArt/Resources/PropColors/settings.json`),read('demos/shared/data/prop-colors.json'));
});
test('saved prop colors allow custom hex and original colors but reject gameplay fields or unknown identities',()=>{
 const pilot=read('artwork/herosaver-imports/standalone-props-pilot.json');
 const ids=[...targets,...pilot].map(t=>t.id),data=read('demos/shared/data/prop-colors.json');assert.doesNotThrow(()=>validatePropColors(data,ids));
 const changed=structuredClone(data);changed.assets.weapon_medigun={paint:'#F25C14',accent:''};assert.doesNotThrow(()=>validatePropColors(changed,ids));
 changed.assets.weapon_medigun.damage=20;assert.throws(()=>validatePropColors(changed,ids),/Unknown color/);delete changed.assets.weapon_medigun.damage;
 changed.assets.weapon_medigun.paint='orange';assert.throws(()=>validatePropColors(changed,ids),/Invalid prop color/);
});
test('four representative rendered color replacements preserve unmasked pixels',()=>{
 const reports=['OrionisArtLab','OrionisRoomArtLab'].flatMap(project=>read(folder+'checks/render-validation-'+project+'.json'));
 assert.equal(reports.length,4);for(const report of reports){assert(report.passed);assert(report.changedPixels>20);assert(report.protectedPixels>=50);assert(report.maxProtectedDifferenceByte<=3,report.id);}
});
test('all nine measured gate apertures have visible open and closed render validation',()=>{
 const apertures=read(folder+'gate-openings.json').entries,results=read(folder+'review/gate-validation-OrionisRoomArtLab.json');
 assert.equal(apertures.length,9);assert.equal(results.length,9);
 for(const opening of apertures){assert(opening.measuredHolePixels>500);assert(opening.radius.every(r=>r>0));assert(results.find(r=>r.id===opening.id)?.passed);assert(results.find(r=>r.id===opening.id).changedPixels>100);}
});
