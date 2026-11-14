import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import os from 'node:os';
import {createHash} from 'node:crypto';
import {preloadHelmetState} from './preload-helmet-state.mjs';
import {records,validate,stage,root} from './character-appearance-data.mjs';
import {coverage} from './personnel-profile-coverage.mjs';
const read=p=>JSON.parse(fs.readFileSync(path.join(root,p),'utf8'));
const index=records(),schema=read('demos/shared/data/character-appearances.schema.json');
const partsCatalog=read('artwork/toon-soldiers-proof/parts-catalog.json');
const parts=['heads','bodies'].flatMap(kind=>partsCatalog[kind].map(id=>({id,kind:kind==='heads'?'head':'body',paletteCompatible:id.startsWith('TS_')})));
const look=()=>({head:'TS_Head_00_unequipped',body:'TS_Body_07_unequipped',headPalette:'blue',bodyPalette:'red',headTint:'#FFFFFFFF',bodyTint:'#ADBBD0FF',portraitId:'unit-1',portraitImage:''});
const document=()=>({version:1,revision:0,units:{'unit-1':look()},npcs:{[index.npcs[0].key]:look()}});

test('four accessories from each pack roundtrip on personnel and NPCs with slot/color validation',()=>{
 const samples=[['hair','accessory-01-short-crop-hair'],['hair','accessory-07-ponytail-hair'],['eyewear','accessory-09-rectangular-glasses'],['facialHair','accessory-14-goatee'],['headgear','headgear-01-combat-helmet'],['comms','headgear-05-single-ear-headset'],['headgear','headgear-09-engineering-hard-hat'],['faceGear','headgear-14-military-respirator']];
 const catalog=samples.map(([field,id])=>({field,id}));
 for(const [field,id] of samples){
  const data=document();data.units['unit-1'][field]=id;data.units['unit-1'].hairColor='#E2BC70';data.npcs[index.npcs[0].key]={...data.units['unit-1']};
  const saved=JSON.parse(JSON.stringify(validate(data,index,parts,schema,catalog)));assert.equal(saved.units['unit-1'][field],id);assert.equal(saved.npcs[index.npcs[0].key][field],id);
  saved.units['unit-1'][field]='';assert.doesNotThrow(()=>validate(saved,index,parts,schema,catalog));
 }
 const bad=document();bad.units['unit-1'].hair=samples[2][1];assert.throws(()=>validate(bad,index,parts,schema,catalog),/accessory/);
 bad.units['unit-1'].hair='unknown';assert.throws(()=>validate(bad,index,parts,schema,catalog),/accessory/);
 bad.units['unit-1'].hair='';bad.units['unit-1'].hairColor='brown';assert.throws(()=>validate(bad,index,parts,schema,catalog),/hairColor/);
 assert.doesNotThrow(()=>validate(document(),index,parts,schema,catalog));
});
test('shared roster and all finalized mission NPCs have stable, scoped authoring identities',()=>{
 assert.equal(index.units.length,54);assert(index.npcs.length>=16);assert.equal(new Set(index.npcs.map(p=>p.key)).size,index.npcs.length);
 assert(index.npcs.every(p=>p.key===p.mission+'/'+p.id));assert(new Set(index.npcs.map(p=>p.mission)).size>=2);
 assert.equal(validate(document(),index,parts,schema).units['unit-1'].bodyPalette,'red');
});
test('Tabitha and all personnel portraits retain exact original JSON without inventing NPC recipes',()=>{
 const original=read('demos/shared/data/personnel-presentation.json'),tabitha=index.units.find(p=>p.label==='Tabitha Godfrey');
 assert.equal(tabitha.id,'unit-30');assert.equal(tabitha.source.pointer,'/units/unit-30');assert(tabitha.source.hasRecipe);
 assert.deepEqual(JSON.parse(tabitha.source.json),original.units['unit-30']);
 assert.equal(JSON.parse(tabitha.source.normalizedJson).hairStyle,'tied');
 assert.equal(JSON.parse(tabitha.source.normalizedJson).skinColor,'#8d5b3c');
 for(const person of index.units)assert.deepEqual(JSON.parse(person.source.json),original.units[person.id]);
 assert(index.npcs.every(p=>!p.source.hasRecipe&&JSON.parse(p.source.json).instanceId===p.id));
});
test('appearance validation rejects unrelated gameplay fields, bad parts/colors and unscoped NPC writes',()=>{
 const edits=[d=>d.units['unit-1'].tier=3,d=>d.units['unit-1'].head='missing',d=>d.units['unit-1'].headTint='red',d=>d.units['unit-1'].bodyPalette='cyan',d=>d.npcs.unknown=look(),d=>d.units.missing=look(),d=>d.units['unit-1'].portraitImage='../escape',d=>d.units['unit-1'].portraitId='unknown'];
 for(const edit of edits){const data=document();edit(data);assert.throws(()=>validate(data,index,parts,schema));}
 const generated=document();generated.units['unit-1'].head='Generated_Head_01_Female';assert.throws(()=>validate(generated,index,parts,schema));generated.units['unit-1'].headPalette='';assert.doesNotThrow(()=>validate(generated,index,parts,schema));
 const channels=document();channels.units['unit-1'].bodyPrimaryColor='#EF641D';channels.units['unit-1'].bodySecondaryColor='#227AD8FF';
 assert.doesNotThrow(()=>validate(channels,index,parts,schema));
 assert.equal(JSON.parse(JSON.stringify(channels)).units['unit-1'].bodySecondaryColor,'#227AD8FF');
 channels.units['unit-1'].bodySecondaryColor='blue';assert.throws(()=>validate(channels,index,parts,schema));
});
test('game staging preserves different existing dependencies and detects stale projections',()=>{
 const temp=fs.mkdtempSync(path.join(os.tmpdir(),'orionis-appearance-'));
 try{
  const copy=p=>{const target=path.join(temp,p);fs.mkdirSync(path.dirname(target),{recursive:true});fs.copyFileSync(path.join(root,p),target);};
  for(const p of ['base-classes.json','personnel-names.json','personnel-presentation.json','personnel-loadouts.json','offworld/party-presets.json','offworld/archetypes.json','character-appearances.schema.json','character-appearances.json',...fs.readdirSync(path.join(root,'demos/shared/data/offworld')).filter(f=>f.endsWith('.finalized.json')).map(f=>'offworld/'+f)])copy('demos/shared/data/'+p);
  const appearances=read('demos/shared/data/character-appearances.json');
  for(const image of new Set([...Object.values(appearances.units),...Object.values(appearances.npcs)].map(p=>p.portraitImage).filter(Boolean)))copy('artwork/personnel-configuration/portraits/'+image+'.png');
  const dependency='Assets/Vendor/untouched.bin',source=path.join(temp,'unity/OrionisArtLab',dependency),target=path.join(temp,'unity/StargateOrionis',dependency);
  fs.mkdirSync(path.dirname(source),{recursive:true});fs.writeFileSync(source,'source');
  const manifest={parts,accessories:read('artwork/personnel-configuration/dependencies.json').accessories,files:[{path:dependency,sha256:createHash('sha256').update('source').digest('hex')}]};
  const folder=path.join(temp,'artwork/personnel-configuration');fs.mkdirSync(folder,{recursive:true});fs.writeFileSync(path.join(folder,'dependencies.json'),JSON.stringify(manifest));
  assert.throws(()=>stage(temp,{check:true}),/stale/);assert(stage(temp).passed);assert(stage(temp,{check:true}).passed);
  fs.writeFileSync(target,'local change');assert.throws(()=>stage(temp),/Preserving differing/);assert.equal(fs.readFileSync(target,'utf8'),'local change');
 }finally{assert.equal(path.dirname(path.resolve(temp)),path.resolve(os.tmpdir()));assert(path.basename(temp).startsWith('orionis-appearance-'));fs.rmSync(temp,{recursive:true,force:true});}
});

test('helm visibility and bare counterpart persist without erasing equipment, hair or portraits',()=>{
 const input=document();input.units['unit-1'].head='TS_Head_09_general';
 input.npcs[index.npcs[0].key].helmetState='off';input.npcs[index.npcs[0].key].bareHead='TS_Head_10_glasses';
 const binding={heads:{TS_Head_09_general:{bareHead:'TS_Head_00_unequipped'}}};
 const result=preloadHelmetState(input,binding).data;
 assert.equal(result.units['unit-1'].helmetState,'on');assert.equal(result.units['unit-1'].bareHead,'TS_Head_00_unequipped');
 assert.equal(result.npcs[index.npcs[0].key].helmetState,'off');assert.equal(result.npcs[index.npcs[0].key].bareHead,'TS_Head_10_glasses');
 for(const bucket of ['units','npcs'])for(const [id,look] of Object.entries(input[bucket]))for(const [key,value] of Object.entries(look))assert.deepEqual(result[bucket][id][key],value);
 assert.deepEqual(preloadHelmetState(result,binding).data,result);
 assert.doesNotThrow(()=>validate(result,index,parts,schema));
 result.units['unit-1'].helmetState='sometimes';assert.throws(()=>validate(result,index,parts,schema),/helmetState/);
 result.units['unit-1'].helmetState='off';result.units['unit-1'].bareHead='TS_Body_01_infantry';assert.throws(()=>validate(result,index,parts,schema),/bareHead/);
});

test('every authored person and worker has a saved model profile and exact staged PNG resource',()=>{
 const report=coverage();assert.equal(report.total,index.units.length+index.npcs.length);
 assert.equal(report.configured,report.total);assert.equal(report.modelPortraits,report.total);
 assert.equal(report.resources,report.total);assert.deepEqual(report.missing,[]);
 for(const worker of index.npcs.filter(person=>person.profile==='WORKER'))assert(report.rows.find(row=>row.key===worker.key)?.resourceMatches,worker.key);
});
