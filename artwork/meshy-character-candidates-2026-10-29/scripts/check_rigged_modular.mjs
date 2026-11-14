import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
import assert from 'node:assert/strict';
const folder=path.resolve(path.dirname(fileURLToPath(import.meta.url)),process.argv[2]??'../rigged-modular');
const manifest=JSON.parse(fs.readFileSync(path.join(folder,'manifest.json')));
let checks=0;const check=(condition,message)=>{assert.ok(condition,message);checks++;};
check(manifest.assets.length===18,'18 fitted parts');
for(const kind of ['body','head'])check(manifest.assets.filter(a=>a.kind===kind).length===9,'Nine '+kind+' variants');
const result=[];
for(const entry of manifest.assets){
  check((entry.topology_uvs_preserved||(entry.kind==='head'&&entry.uvs_preserved&&entry.neck_only_topology_edit))&&entry.unweighted_vertices===0&&entry.max_influences<=4&&entry.rest_error_m<1e-5,'Fitting invariants: '+entry.name);
  const bytes=fs.readFileSync(path.join(folder,entry.glb)),length=bytes.readUInt32LE(12);
  const json=JSON.parse(bytes.toString('utf8',20,20+length)),bin=bytes.subarray(28+length);
  check(json.meshes.length===1&&json.skins.length===1&&!json.animations?.length,'One skinned part, no animation');
  const skin=json.skins[0];check(skin.joints.length===23,'23 shared bones');
  check(skin.joints.map(i=>json.nodes[i].name).sort().join('|')===manifest.bones.toSorted().join('|'),'Exact bone names');
  const primitives=json.meshes[0].primitives;
  check(primitives.reduce((n,p)=>n+json.accessors[p.indices].count/3,0)===entry.triangles,'Triangles preserved');
  check(json.images.length===3&&json.images.every(i=>i.bufferView!==undefined),'Three embedded source maps');
  function rows(index){
    const a=json.accessors[index],v=json.bufferViews[a.bufferView],size={SCALAR:1,VEC2:2,VEC3:3,VEC4:4,MAT4:16}[a.type];
    const component={5121:1,5123:2,5125:4,5126:4}[a.componentType];
    const offset=(v.byteOffset??0)+(a.byteOffset??0),stride=v.byteStride??size*component;
    const getter={5121:'readUInt8',5123:'readUInt16LE',5125:'readUInt32LE',5126:'readFloatLE'}[a.componentType];
    return Array.from({length:a.count},(_,i)=>Array.from({length:size},(_,j)=>{
      const value=bin[getter](offset+i*stride+j*component);
      return a.normalized?value/(a.componentType===5121?255:65535):value;
    }));
  }
  let maxWeightError=0;
  for(const p of primitives){
    check(p.attributes.TEXCOORD_0!==undefined&&p.attributes.NORMAL!==undefined&&p.attributes.JOINTS_0!==undefined&&p.attributes.WEIGHTS_0!==undefined,'UV/normals/skin present');
    const weights=rows(p.attributes.WEIGHTS_0),joints=rows(p.attributes.JOINTS_0);
    check(weights.every(w=>w.every(v=>Number.isFinite(v)&&v>=0)&&w.reduce((a,b)=>a+b,0)>.999),'Normalized nonempty weights');
    check(joints.every(row=>row.every(i=>Number.isInteger(i)&&i>=0&&i<23)),'Valid joint indices');
    maxWeightError=Math.max(maxWeightError,...weights.map(w=>Math.abs(w.reduce((a,b)=>a+b,0)-1)));
  }
  check(maxWeightError<.001,'Weight sum error');
  check(fs.statSync(path.join(folder,entry.fbx)).size>0,'FBX present');
  result.push({part:entry.name,passed:true,triangles:entry.triangles,bones:23,maxWeightSumError:maxWeightError});
}
check(fs.statSync(path.join(folder,fs.existsSync(path.join(folder,'Modular-Neck-Interface-v2.blend'))?'Modular-Neck-Interface-v2.blend':'Modular-Fitted-Masters.blend')).size>0,'Combined native rigged master');
fs.writeFileSync(path.join(folder,'artifact-validation.json'),JSON.stringify({passed:true,checks,parts:result},null,2)+'\n');
console.log(`PASS: ${checks} fitted-artifact checks, 18 skinned parts, exact 23-bone skeleton, zero failures`);
