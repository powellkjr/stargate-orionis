// Independent check: every original position/normal/UV record occurs exactly once.
import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
import {createHash} from 'node:crypto';
import assert from 'node:assert/strict';
const batch=fileURLToPath(new URL('../',import.meta.url));
const manifest=JSON.parse(fs.readFileSync(path.join(batch,'manifest.json')));
const hash=b=>createHash('sha256').update(b).digest('hex');
function read(file){
 const data=fs.readFileSync(file),size=data.readUInt32LE(12),json=JSON.parse(data.subarray(20,20+size)),binary=data.subarray(20+size+8);
 assert.equal(data.readUInt32LE(0),0x46546c67);return {data,json,binary};
}
function rows(g){
 const primitive=g.json.meshes[0].primitives[0];
 const attributes=['POSITION','NORMAL','TEXCOORD_0'].map(name=>{
  const a=g.json.accessors[primitive.attributes[name]],v=g.json.bufferViews[a.bufferView];assert.equal(a.componentType,5126);const width=a.type==='VEC3'?12:8;assert(!v.byteStride);return {count:a.count,width,offset:(v.byteOffset??0)+(a.byteOffset??0)};
 });
 return Array.from({length:attributes[0].count},(_,i)=>Buffer.concat(attributes.map(a=>g.binary.subarray(a.offset+i*a.width,a.offset+(i+1)*a.width))).toString('base64'));
}
function imageHashes(g){return g.json.images.map(i=>{const v=g.json.bufferViews[i.bufferView];return hash(g.binary.subarray(v.byteOffset??0,(v.byteOffset??0)+v.byteLength));}).sort();}
const source=read(path.join(batch,manifest.source_file));assert.equal(hash(source.data),manifest.source_sha256);
const sourceRows=rows(source),proof=[];
for(const field of ['glb','fit_glb']){
 const counts=new Map();for(const row of sourceRows)counts.set(row,(counts.get(row)??0)+1);
 for(const entry of manifest.assets){
  const g=read(path.join(batch,entry[field])),r=rows(g);assert.equal(r.length,entry.vertices);
  for(const row of r){assert((counts.get(row)??0)>0,'Attribute missing from source or assigned twice: '+entry.id);counts.set(row,counts.get(row)-1);}
  assert.deepEqual(g.json.materials,source.json.materials);assert.deepEqual(imageHashes(g),imageHashes(source));
  const index=g.json.accessors[g.json.meshes[0].primitives[0].indices];assert.equal(index.count,entry.triangles*3);
  assert(!g.json.skins&&!g.json.animations);proof.push({id:entry.id,format:field,vertices:r.length,attributeBytesExact:true,materialJsonExact:true,textureBytesExact:true});
 }
 assert([...counts.values()].every(x=>x===0),'Unassigned original attributes');
}
const report={passed:true,exports:proof.length,sourceVertices:sourceRows.length,sourceTriangles:manifest.source_triangles,allSourceAttributesAssignedExactlyOnce:true,results:proof};
fs.writeFileSync(path.join(batch,'source-buffer-validation.json'),JSON.stringify(report,null,2)+'\n');console.log(JSON.stringify({...report,results:undefined}));
