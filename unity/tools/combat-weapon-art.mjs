import fs from 'node:fs';
import {resolve,dirname} from 'node:path';
import {fileURLToPath} from 'node:url';
import {createHash} from 'node:crypto';
const root=fileURLToPath(new URL('../../',import.meta.url));
const check=process.argv.includes('--check');
const models=['weapon_handgun','weapon_knife','weapon_shotgun','weapon_sniper_rifle','weapon_submachinegun'];
const game=resolve(root,'unity/StargateOrionis'),lab=resolve(root,'unity/OrionisArtLab');
const original=fs.readFileSync(resolve(game,'Assets/Orionis/Resources/OffworldCharacters/SOLDIER.prefab'),'utf8');
const objects=[...original.matchAll(/^--- !u!1 &/gm)];
if(objects.length<2||!original.slice(0,objects[1].index).includes('m_Name: weapon_assault_rifle_A'))throw Error('Unknown reference weapon prefab layout');
const template=original.slice(0,objects[1].index);
const hash=bytes=>createHash('sha256').update(bytes).digest('hex');
const put=(path,bytes,vendor=false)=>{
 if(fs.existsSync(path)&&hash(fs.readFileSync(path))===hash(bytes))return;
 if(check)throw Error('Missing/stale combat weapon asset: '+path);
 if(vendor&&fs.existsSync(path))throw Error('Preserving differing vendor asset: '+path);
 fs.mkdirSync(dirname(path),{recursive:true});fs.writeFileSync(path,bytes);
};
for(const model of models){
 const relative='Assets/Toon_Soldiers/ToonSoldiers_2/models/weapons/'+model+'.FBX';
 const source=resolve(lab,relative),meta=fs.readFileSync(source+'.meta','utf8');
 const guid=meta.match(/^guid: ([a-f0-9]{32})$/m)?.[1];
 if(!guid||!meta.includes('43: 4300000'))throw Error('Unknown source weapon mesh identity: '+model);
 put(resolve(game,relative),fs.readFileSync(source),true);put(resolve(game,relative)+'.meta',Buffer.from(meta),true);
 const prefab=template.replace('m_Name: weapon_assault_rifle_A','m_Name: '+model).replace(/m_Father: \{fileID: \d+\}/,'m_Father: {fileID: 0}').replace(/m_Mesh: \{fileID: 4300000, guid: [a-f0-9]{32}, type: 3\}/,'m_Mesh: {fileID: 4300000, guid: '+guid+', type: 3}');
 const target=resolve(game,'Assets/Orionis/Resources/CombatWeapons/'+model+'.prefab');
 put(target,Buffer.from(prefab));put(target+'.meta',Buffer.from('fileFormatVersion: 2\nguid: '+hash(Buffer.from('orionis-combat-weapon/'+model)).slice(0,32)+'\nPrefabImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'));
}
console.log((check?'Verified ':'Staged ')+models.length+' exact vendor weapon meshes and isolated socket prefabs; saved body/head appearances untouched.');
