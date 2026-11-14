import fs from 'node:fs';
import path from 'node:path';
const root=path.resolve(import.meta.dirname,'../../..');
const project=path.join(root,'unity/OrionisArtLab');
const descriptor=JSON.parse(fs.readFileSync(path.join(project,'Library/Pipeline/.unity-pipeline-port')));
const normalize=p=>path.resolve(p).replaceAll('\\','/').toLowerCase();
if(normalize(project)!==normalize(descriptor.projectPath))throw Error('Wrong art lab descriptor');
const code=fs.readFileSync(process.argv[2],'utf8');
const response=await fetch(`http://127.0.0.1:${descriptor.port}/api/exec`,{
  method:'POST',headers:{Authorization:`Bearer ${descriptor.evalToken}`,'Content-Type':'application/json'},
  body:JSON.stringify({command:'eval',parameters:{code,timeout:60000}}),signal:AbortSignal.timeout(65000)
});
const result=await response.json();console.log(JSON.stringify(result));
if(!response.ok||result.success===false||result.result?.success===false)process.exitCode=1;
