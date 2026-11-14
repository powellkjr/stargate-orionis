import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import {buildFirstPass} from './preload-personnel-profiles.mjs';
import {records,root} from './character-appearance-data.mjs';
import {randomAppearance} from '../../demos/portrait-simulator/model.mjs';
import {buildSnapshot} from './bootstrap-snapshot.mjs';
const read=p=>JSON.parse(fs.readFileSync(new URL('../../'+p,import.meta.url),'utf8'));
const policy=read('demos/shared/data/personnel-profile-policy.json'),current=records().units;
const old=read('artwork/personnel-configuration/first-pass/before-bootstrap.json');
const fixture=()=>({rows:old.units.map(u=>({id:u.id,label:u.name,profile:u.profession})),policy,
 names:read('artwork/personnel-configuration/first-pass/before-personnel-names.json'),presentation:read('artwork/personnel-configuration/first-pass/before-personnel-presentation.json'),
 bindings:read('artwork/personnel-configuration/first-pass/before-character-model-bindings.json'),overrides:read('artwork/personnel-configuration/first-pass/before-character-appearances.json')});
test('preloaded personnel match authored presentation/name rules and preserve IDs, surnames and NPC edits',()=>{
 const result=buildFirstPass(fixture()),actual=read('demos/shared/data/personnel-presentation.json'),names=read('demos/shared/data/personnel-names.json');
 assert.equal(result.report.female,41);assert.equal(result.report.male,13);assert.equal(result.report.facialHairCorrections,6);
 assert.deepEqual(result.names,names);
 // Later appearance edits should survive another preload with the current presentation.
 assert.deepEqual(buildFirstPass({...fixture(),presentation:actual}).presentation,actual);
 assert.deepEqual(result.overrides.npcs,fixture().overrides.npcs);
 for(const row of current){const profile=actual.units[row.id],before=old.units.find(u=>u.id===row.id),first=row.label.split(' ')[0],tags=policy.givenNames[row.profile.toLowerCase()];
  assert(tags[profile.presentation].includes(first)||tags.UNISEX.includes(first));assert.equal(row.label.slice(row.label.indexOf(' ')),before.name.slice(before.name.indexOf(' ')));
  const reserved=policy.femaleFaceStyles.includes(profile.portrait.appearance.faceStyle)||policy.femaleHairStyles.includes(profile.portrait.appearance.hairStyle);
  if(reserved)assert.equal(profile.presentation,'FEMALE');
  const override=result.overrides.units[row.id];assert.equal(override.portraitId,row.id);assert.equal(result.bindings.heads[override.head].presentation,profile.presentation);
 }
 assert.equal(current.find(u=>u.id==='unit-30').label,'Tabitha Godfrey');assert.equal(result.report.renamed.length,19);
});
test('preload preserves an explicit user appearance override instead of replacing it',()=>{
 const input=fixture(),custom={head:'TS_Head_10_glasses',body:'TS_Body_07_unequipped',portraitId:'unit-2',custom:'sentinel'};
 input.overrides.units['unit-1']=custom;const result=buildFirstPass(input);assert.deepEqual(result.overrides.units['unit-1'],custom);assert(result.report.retainedOverrides.includes('unit-1'));
});
test('seeded female/male random portraits honor reserved face and hair choices',()=>{
 for(let n=0;n<100;n++)for(const presentation of ['FEMALE','MALE']){
  const a=randomAppearance('profile-'+n,{uniformColor:'#112233'},presentation),female=presentation==='FEMALE';
  assert.equal(policy.femaleFaceStyles.includes(a.faceStyle),female);assert.equal(policy.femaleHairStyles.includes(a.hairStyle),female);assert.equal(a.uniformColor,'#112233');
  if(female)assert.equal(a.facialHairStyle,'none');
 }
});
test('game snapshot admits the exact previous name-only roster and migrates only matching Unit IDs',()=>{
 const snapshot=buildSnapshot(),pin=read('unity/tools/fixtures/personnel-before-profile-preload.json');
 const withoutNames=units=>units.map(({name,...u})=>u);assert.deepEqual(withoutNames(snapshot.units),withoutNames(pin.units));assert.deepEqual(snapshot.rooms,pin.rooms);
 assert(snapshot.saveCompatibility.some(c=>c.maxSaveVersion===36&&c.fromFingerprint!==c.toFingerprint));
 for(const previous of pin.units.filter(u=>current.find(p=>p.id===u.id).label!==u.name))assert(snapshot.nameMigrations.some(m=>m.unitId===previous.id&&m.fromName===previous.name&&m.toName===current.find(p=>p.id===previous.id).label));
});
