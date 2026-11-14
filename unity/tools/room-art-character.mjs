import {readFileSync,writeFileSync,readdirSync,existsSync,mkdirSync,copyFileSync} from 'node:fs';
import {resolve,dirname,relative,extname} from 'node:path';
const root=resolve(import.meta.dirname,'../..');
const game=resolve(root,'unity/StargateOrionis/Assets');
const destination=resolve(root,'unity/OrionisRoomArtLab/Assets/RoomArtLab/Art/ScaleCharacter/Source');
const character=resolve(game,'Orionis/Resources/OffworldCharacters/SOLDIER.prefab');
const gameArt=readFileSync(resolve(game,'Orionis/Presentation/GameMapArt.cs'),'utf8');
const scale=Number(/\bCharacterScale\s*=\s*(\d*\.?\d+)f\b/.exec(gameArt)?.[1]);
if (!Number.isFinite(scale) || scale <= 0) throw Error('Could not read the game map character scale.');
const scalePath=resolve(destination,'game-character-scale.txt');
const builtInShaderGuid='0'.repeat(16)+'f'+'0'.repeat(15);
const walk=dir=>readdirSync(dir,{withFileTypes:true}).flatMap(e=>e.isDirectory()?walk(resolve(dir,e.name)):[resolve(dir,e.name)]);
const guids=new Map(walk(game).filter(p=>p.endsWith('.meta')).map(p=>[/guid: (\w+)/.exec(readFileSync(p,'utf8'))?.[1],p.slice(0,-5)]));
const pending=[character],seen=new Set();
let copied=0;
while(pending.length){
 const source=pending.pop();if(seen.has(source))continue;seen.add(source);
 const extension=extname(source).toLowerCase();
 if(!['.prefab','.fbx','.mat','.png','.jpg','.tga','.anim','.controller'].includes(extension))continue;
 const target=resolve(destination,relative(game,source));mkdirSync(dirname(target),{recursive:true});
 if(['.prefab','.mat'].includes(extension)){
  const blocks=readFileSync(source,'utf8').split(/(?=^--- !u!)/m);
  const removed=blocks.filter(b=>b.startsWith('--- !u!114')).map(b=>/^--- !u!114 &(\d+)/.exec(b)[1]);
  let text=blocks.filter(b=>!b.startsWith('--- !u!114')).join('');
  for(const id of removed)text=text.replace(new RegExp('^  - component: \\{fileID: '+id+'\\}\\r?\\n','m'),'');
  if(source!==character)text=text.replace(/m_Controller: \{[^}]*\}/g,'m_Controller: {fileID: 0}');
  if(extension==='.mat')text=text.replace(/m_Shader: \{[^}]*\}/,`m_Shader: {fileID: 46, guid: ${builtInShaderGuid}, type: 0}`);
  if(!existsSync(target)||source===character&&readFileSync(target,'utf8')!==text){writeFileSync(target,text);copied++;}
  else if(extension==='.mat'){
   // Repair only the exact malformed built-in GUID emitted by this helper's
   // first version. Preserve every other existing staged material setting.
   const prior=readFileSync(target,'utf8');
   const repaired=prior.replace('m_Shader: {fileID: 46, guid: 0000000000000000f0000000000000000, type: 0}',`m_Shader: {fileID: 46, guid: ${builtInShaderGuid}, type: 0}`);
   if(repaired!==prior){writeFileSync(target,repaired);copied++;}
  }
  for(const [,guid] of text.matchAll(/guid: ([a-f0-9]{32})/g))if(guids.has(guid))pending.push(guids.get(guid));
 }else if(extension==='.controller'||extension==='.anim'){
  const content=readFileSync(source);
  if(!existsSync(target)||!content.equals(readFileSync(target))){copyFileSync(source,target);copied++;}
  for(const [,guid] of content.toString('utf8').matchAll(/guid: ([a-f0-9]{32})/g))if(guids.has(guid))pending.push(guids.get(guid));
 }else if(!existsSync(target)){copyFileSync(source,target);copied++;}
 if(!existsSync(target+'.meta'))copyFileSync(source+'.meta',target+'.meta');
}
if(!existsSync(scalePath)||readFileSync(scalePath,'utf8')!==scale+'\n')writeFileSync(scalePath,scale+'\n');
console.log(`Staged ${copied} character dependencies in the Room Art Lab with the game controller and ${scale}× map scale.`);
if(process.argv[2]==='show'){
 const project=resolve(root,'unity/OrionisRoomArtLab');const descriptor=JSON.parse(readFileSync(resolve(project,'Library/Pipeline/.unity-pipeline-port'),'utf8'));
 if(resolve(descriptor.projectPath).toLowerCase()!==project.toLowerCase())throw Error('Wrong Room Art Lab Editor');
 const code=`Orionis.RoomArtLab.RoomArtLabWindow.Open(); var w=UnityEditor.EditorWindow.GetWindow<Orionis.RoomArtLab.RoomArtLabWindow>(); w.AddCharacter(); w.Focus(); w.Repaint(); var f=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic; var preview=(Orionis.RoomArtLab.RoomArtPreview)w.GetType().GetField("preview",f).GetValue(w); if(!string.IsNullOrEmpty(preview.PlacementErrors))throw new System.Exception(preview.PlacementErrors); var asset=Orionis.RoomArtLab.RoomArtAssetCatalog.Load().assets.Single(a=>a.pack=="Scale reference"); var scene=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene(); var parent=new UnityEngine.GameObject("Character verification"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(parent,scene); try{using(var library=new Orionis.RoomArtLab.RoomArtPropLibrary()){var model=library.Build(asset,parent.transform); var bounds=Orionis.RoomArtLab.RoomArtPropLibrary.Bounds(model); if(bounds.size.y<=0||model.GetComponentsInChildren<UnityEngine.MeshRenderer>().Length==0)throw new System.Exception("Character has no visible geometry"); return new{height=bounds.size.y,scale=model.transform.localScale,meshes=model.GetComponentsInChildren<UnityEngine.MeshRenderer>().Length,placed=preview.PlacedCount,errors=preview.PlacementErrors};}}finally{UnityEngine.Object.DestroyImmediate(parent);UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);}`;
 const result=await(await fetch(`http://127.0.0.1:${descriptor.port}/api/exec`,{method:'POST',headers:{Authorization:`Bearer ${descriptor.evalToken}`,'Content-Type':'application/json'},body:JSON.stringify({command:'eval',parameters:{code,timeout:30000}}),signal:AbortSignal.timeout(35000)})).json();
 console.log(JSON.stringify(result));if(result.success===false||result.result?.success===false)process.exitCode=1;
}
