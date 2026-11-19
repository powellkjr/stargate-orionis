// Stable lab identities; existing folder names keep Unity metadata/links intact.
import {readFile, mkdir} from 'node:fs/promises';
import {spawn} from 'node:child_process';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
const root=fileURLToPath(new URL('../../',import.meta.url));
export const labs={general:{name:'General Art Lab',folder:'OrionisArtLab'},content:{name:'Game Content Lab',folder:'OrionisRoomArtLab'},game:{name:'Playable Game',folder:'StargateOrionis'}};
const [which='help',action='open',arg]=process.argv.slice(2);
if(which==='help'){console.log('Use: node unity/tools/labs.mjs general|content open|home|status\nMaintenance: eval <code-file>, job <id>, refresh');process.exit(0);}
const lab=labs[which];if(!lab)throw Error('Choose general, content or game.');
const project=path.join(root,'unity',lab.folder);
if(action==='open'){
 // Focus the matching running lab instead of starting a second Unity instance.
 try{
  const d=JSON.parse(await readFile(path.join(project,'Library/Pipeline/.unity-pipeline-port'),'utf8'));
  if(path.resolve(d.projectPath).toLowerCase()===path.resolve(project).toLowerCase()){
   const r=await fetch('http://127.0.0.1:'+d.port+'/api/editor_status',{headers:{Authorization:'Bearer '+d.evalToken},signal:AbortSignal.timeout(1500)});
   if(r.ok){
    const code=which==='game'?'return "Game Editor is already open";':`Orionis.Labs.${which==='general'?'GeneralArtLabHome':'GameContentLabHome'}.Open();return "Opened";`;
    const opened=await fetch('http://127.0.0.1:'+d.port+'/api/exec',{method:'POST',headers:{Authorization:'Bearer '+d.evalToken,'Content-Type':'application/json'},body:JSON.stringify({command:'eval',parameters:{code,timeout:10000}}),signal:AbortSignal.timeout(15000)});
    if(opened.ok){console.log('Opened '+lab.name);process.exit(0);}
   }
  }
 }catch{}
 const version=(await readFile(path.join(project,'ProjectSettings/ProjectVersion.txt'),'utf8')).match(/m_EditorVersion: (\S+)/)[1];
 const editor=path.join(process.env.ProgramFiles??'C:/Program Files','Unity/Hub/Editor',version,'Editor/Unity.exe');
 await mkdir(path.join(project,'Library'),{recursive:true});
 const child=spawn(editor,['-projectPath',project,'-logFile',path.join(project,'Library/lab-editor.log')],{detached:true,stdio:'ignore',windowsHide:true});child.on('error',e=>{console.error(e.message);process.exitCode=1;});child.unref();console.log('Opening '+lab.name);
}else{
 const d=JSON.parse(await readFile(path.join(project,'Library/Pipeline/.unity-pipeline-port'),'utf8'));
 const normalize=p=>path.resolve(p).replaceAll('\\','/').toLowerCase();if(normalize(d.projectPath)!==normalize(project))throw Error('Wrong Editor descriptor.');
 const base='http://127.0.0.1:'+d.port;const headers={Authorization:'Bearer '+d.evalToken,'Content-Type':'application/json'};
 let endpoint,options={headers,signal:AbortSignal.timeout(65000)};
 if(action==='status')endpoint='/api/editor_status';
 else if(action==='job'){if(!/^[a-f0-9]{32}$/i.test(arg??''))throw Error('Provide job ID');endpoint='/api/job?id='+arg;}
 else{
  const code=action==='eval'?await readFile(path.resolve(arg),'utf8'):action==='refresh'?'UnityEditor.AssetDatabase.Refresh();return "Refreshed";':action==='home'?`Orionis.Labs.${which==='general'?'GeneralArtLabHome':which==='content'?'GameContentLabHome':'GameToolsHome'}.Open();return "Opened ${lab.name}";`:null;
  if(!code)throw Error('Unknown lab action');endpoint='/api/exec';options={...options,method:'POST',body:JSON.stringify({command:'eval',job:true,parameters:{code,timeout:60000}})};
 }
 let response=await fetch(base+endpoint,options);let result=await response.json();
 const job=result.result?.jobId;if(job)for(let i=0;i<80;i++){await new Promise(r=>setTimeout(r,500));result=await(await fetch(base+'/api/job?id='+job,{headers})).json();if(['completed','failed'].includes(result.state)||result.error)break;}
 console.log(JSON.stringify(result));if(!response.ok||result.result?.success===false)process.exitCode=1;
}
