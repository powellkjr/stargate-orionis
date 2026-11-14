// Creates an exact reviewable patch. --apply is reserved for separately approved game integration.
import fs from 'node:fs';
import path from 'node:path';
import {createHash} from 'node:crypto';
const root=path.resolve(import.meta.dirname,'../..'),folder=path.join(root,'artwork/prop-colors-wave1');
const hash=text=>createHash('sha256').update(text).digest('hex');
const plan=[];
function change(relative,edit){const file=path.join(root,relative),before=fs.readFileSync(file,'utf8'),after=edit(before);if(after===before)throw Error('No matching integration anchor: '+relative);plan.push({path:relative,beforeSha256:hash(before),after});}
change('unity/StargateOrionis/Assets/Orionis/Presentation/MapWorldSurface.cs',text=>{
 text=text.replace('var prop=Instantiate(prefab,World,false);prop.name="Mission object art "+art;', 'var prop=Instantiate(prefab,World,false);Orionis.PropArt.PropPaint.Apply(prop,art);GameGateVisualBinding.Bind(prop,art,state);prop.name="Mission object art "+art;');
 text=text.replace('var instance=Instantiate(prefab,World,false);instance.name="Map art "+choices[i];', 'var instance=Instantiate(prefab,World,false);Orionis.PropArt.PropPaint.Apply(instance,choices[i]);GameGateVisualBinding.Bind(instance,choices[i],state);instance.name="Map art "+choices[i];');
 text=text.replace('var prop=Instantiate(prefab,World,false);prop.name="Map art "+id;', 'var prop=Instantiate(prefab,World,false);Orionis.PropArt.PropPaint.Apply(prop,id);prop.name="Map art "+id;');
 return text;
});
change('unity/StargateOrionis/Assets/Orionis/Presentation/RoomMapView.cs',text=>text.replace('worldSurface.Furnish(room.Definition.Id,false,occupied);','worldSurface.Furnish(room.Definition.Id,false,occupied,session.State);'));
change('unity/StargateOrionis/Assets/Orionis/Presentation/OffworldCharacterPool.cs',text=>text.replace('if(appearance!=null)CharacterAppearanceLibrary.Load()?.Apply(rig.Model,appearance);','if(appearance!=null)CharacterAppearanceLibrary.Load()?.Apply(rig.Model,appearance);\n                Orionis.PropArt.PropPaint.Apply(rig.Model);'));
change('unity/StargateOrionis/Assets/Orionis/Presentation/Orionis.Presentation.asmdef',text=>{const data=JSON.parse(text);data.references=[...new Set([...data.references,'Orionis.PropArt'])];return JSON.stringify(data,null,2)+'\n';});
const binding='unity/StargateOrionis/Assets/Orionis/Presentation/GameGateVisualBinding.cs';
if(fs.existsSync(path.join(root,binding)))throw Error('Preserve existing binding; review manually.');
plan.push({path:binding,beforeSha256:null,after:fs.readFileSync(path.join(folder,'GameGateVisualBinding.cs.txt'),'utf8')});
fs.writeFileSync(path.join(folder,'game-integration-plan.json'),JSON.stringify({status:'Prepared, not applied. Requires user approval after automatic review rejected game staging.',files:plan},null,2)+'\n');
if(process.argv.includes('--apply')){
 for(const item of plan){const file=path.join(root,item.path);if(item.beforeSha256===null?fs.existsSync(file):hash(fs.readFileSync(file,'utf8'))!==item.beforeSha256)throw Error('Source changed before integration: '+item.path);}
 for(const item of plan)fs.writeFileSync(path.join(root,item.path),item.after);
 console.log('Approved game integration source patch applied.');
}else console.log(JSON.stringify({prepared:true,files:plan.length,gameFilesWritten:0}));
