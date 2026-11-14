import {readFileSync,writeFileSync,readdirSync} from 'node:fs';
import {resolve} from 'node:path';
import {pathToFileURL} from 'node:url';
// Project-owned generated actor prefabs only. Never rewrite imported art or rigs.
export function optimizePrefab(source){
 const documents=[...source.matchAll(/^--- !u!(\d+) &(-?\d+)([^\n]*)\r?\n[\s\S]*?(?=^--- !u!|$(?![\s\S]))/gm)].map(m=>({type:m[1],id:m[2],text:m[0]}));
 const removed=new Set();let branches=0;
 for(const go of documents.filter(d=>d.type==='1')){
  const name=/^  m_Name: (.*)$/m.exec(go.text)?.[1].trim();
  if(!/^(TS_(Head|Body)_|Generated_(Head|Body)_)/.test(name??''))continue;
  const components=[...go.text.matchAll(/component: \{fileID: (-?\d+)\}/g)].map(m=>m[1]);
  if(components.length!==1)continue;
  const transform=documents.find(d=>d.id===components[0]&&d.type==='4');
  if(!transform||!/^  m_Children: \[\]\r?$/m.test(transform.text))continue;
  // Other references (bones, attachments, proxies, LODs, script fields) veto removal.
  const parent=/^  m_Father: \{fileID: (-?\d+)\}/m.exec(transform.text)?.[1];
  const externallyReferenced=documents.some(d=>d!==go&&d!==transform&&[go.id,transform.id].some(id=>{
   const withoutParent=d.id===parent?d.text.replace(new RegExp('^  - \\{fileID: '+transform.id+'\\}\\r?\\n','m'),''):d.text;
   return new RegExp('fileID: '+id+'[},]').test(withoutParent);
  }));
  if(externallyReferenced)continue;
  removed.add(go.id);removed.add(transform.id);branches++;
 }
 let text=source.slice(0,documents[0]?.text?source.indexOf(documents[0].text):source.length);
 for(const d of documents)if(!removed.has(d.id))text+=d.text.replace(/^  - \{fileID: (-?\d+)\}\r?\n/gm,(line,id)=>removed.has(id)?'':line);
 text=text.replace(/^  m_Children:\r?\n(?=  m_)/gm,'  m_Children: []\n');
 return {text,branches,transformsBefore:documents.filter(d=>d.type==='4').length,transformsAfter:documents.filter(d=>d.type==='4'&&!removed.has(d.id)).length};
}
export function optimizeActors(root,{check=false}={}){
 const folder=resolve(root,'unity/StargateOrionis/Assets/Orionis/Resources/OffworldCharacters');
 const report={prefabs:0,branchesRemoved:0,bytesSaved:0,transformsBefore:0,transformsAfter:0};
 for(const name of readdirSync(folder).filter(n=>n.endsWith('.prefab')).sort()){
  const path=resolve(folder,name),source=readFileSync(path,'utf8'),result=optimizePrefab(source);report.prefabs++;report.branchesRemoved+=result.branches;report.bytesSaved+=Buffer.byteLength(source)-Buffer.byteLength(result.text);report.transformsBefore+=result.transformsBefore;report.transformsAfter+=result.transformsAfter;
  if(result.text!==source){if(check)throw Error('Actor prefab requires cleanup: '+name);writeFileSync(path,result.text);}
 }
 return report;
}
if(process.argv[1]&&import.meta.url===pathToFileURL(resolve(process.argv[1])).href)console.log(JSON.stringify(optimizeActors(resolve(import.meta.dirname,'../..'),{check:process.argv.includes('--check')})));
