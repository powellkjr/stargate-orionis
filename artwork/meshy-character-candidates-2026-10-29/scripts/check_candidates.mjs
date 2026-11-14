import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
import {createHash} from 'node:crypto';
import assert from 'node:assert/strict';

const root=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'..');
let checks=0;
const check=(condition,message)=>{assert.ok(condition,message);checks++;};
const hash=data=>createHash('sha256').update(data).digest('hex');
function glb(file){
  const data=fs.readFileSync(file);
  check(data.toString('ascii',0,4)==='glTF' && data.readUInt32LE(4)===2,'GLB header');
  check(data.readUInt32LE(8)===data.length,'GLB length');
  const length=data.readUInt32LE(12);
  return {json:JSON.parse(data.toString('utf8',20,20+length)),bin:data.subarray(28+length)};
}
function png(file,width,height){
  const data=fs.readFileSync(file);
  check(data.subarray(0,8).equals(Buffer.from([137,80,78,71,13,10,26,10])),'PNG signature');
  check(data.readUInt32BE(16)===width && data.readUInt32BE(20)===height,'PNG dimensions');
}
let totalVertices=0,totalTriangles=0,roundtrips=0;
for(const pack of ['heads','outfits']){
  const folder=path.join(root,pack);
  const manifest=JSON.parse(fs.readFileSync(path.join(folder,'manifest.json')));
  const validation=JSON.parse(fs.readFileSync(path.join(folder,'validation.json')));
  check(validation.passed && validation.failures===0 && validation.checks_passed===18,'Blender validation');
  check(validation.source_files_unchanged && validation.native_vertex_triangle_conservation,'Source preservation');
  check(validation.assets.length===18 && validation.assets.every(x=>x.passed),'All roundtrips pass');
  roundtrips+=validation.checks_passed;
  const source=path.join(folder,manifest.source);
  check(hash(fs.readFileSync(source))===manifest.source_sha256,'Preserved source hash');
  const download=path.join(process.env.USERPROFILE,'Downloads',path.basename(source));
  check(hash(fs.readFileSync(download))===manifest.source_sha256,'Download unchanged');
  const sourceGlb=glb(source);
  const originalImages=sourceGlb.json.images.map(image=>{
    const view=sourceGlb.json.bufferViews[image.bufferView];
    return hash(sourceGlb.bin.subarray(view.byteOffset??0,(view.byteOffset??0)+view.byteLength));
  });
  for(const name of ['base-color.jpg','metallic-roughness.jpg','normal.jpg'])
    check(originalImages.includes(hash(fs.readFileSync(path.join(folder,'textures',name)))),'Original image bytes retained');
  check(manifest.assets.length===9,'Nine candidates');
  let vertices=0,triangles=0;
  for(const entry of manifest.assets){
    vertices+=entry.vertices;triangles+=entry.triangles;
    const {json}=glb(path.join(folder,entry.glb));
    check(json.meshes.length===1 && json.nodes.filter(x=>x.mesh!==undefined).length===1,'One mesh instance');
    check(!json.skins?.length && !json.animations?.length,'Static unrigged candidate');
    check(json.images.length===3 && json.images.every(x=>Number.isInteger(x.bufferView) && !x.uri),'Three embedded maps');
    check(json.meshes[0].primitives.reduce((n,p)=>n+json.accessors[p.indices].count/3,0)===entry.triangles,'Triangle conservation');
    check(fs.statSync(path.join(folder,entry.fbx)).size>0,'FBX exists');
  }
  check(vertices===manifest.source_vertices && triangles===manifest.source_triangles && manifest.excluded_triangles===0,'Pack geometry conservation');
  totalVertices+=vertices;totalTriangles+=triangles;
  check(fs.statSync(path.join(folder,`Meshy-${pack[0].toUpperCase()+pack.slice(1)}-Candidate-Masters.blend`)).size>0,'Master exists');
  for(const view of ['front','three-quarter'])png(path.join(folder,'review',view+'.png'),1600,1600);
}
check(totalVertices===190673 && totalTriangles===338152,'Batch conservation');
png(path.join(root,'envelope-comparison.png'),2400,1200);
check(fs.statSync(path.join(root,'Character-Envelope-Comparison.blend')).size>0,'Comparison master exists');
console.log(`PASS: ${checks} artifact checks; ${roundtrips}/36 Blender roundtrips; 18 candidates; ${totalVertices} vertices / ${totalTriangles} triangles conserved; failures=0`);
