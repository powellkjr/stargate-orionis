"""Stage FBX export sets and URP metallic/smoothness maps without altering sources."""
import hashlib,json,shutil,sys
from pathlib import Path
from PIL import Image
source=Path('C:/Users/Powel/Documents/projects/git/herosaver_v2/exports')
root=Path(__file__).resolve().parents[1]/'StargateOrionis/Assets/ImportTests/HeroSaver/Exports'
if '--check' in sys.argv:
 manifest=json.loads((root/'manifest.json').read_text());count=0
 for package in manifest['sets']:
  for entry in package['files']:
   assert hashlib.sha256(Path(entry['source']).read_bytes()).hexdigest()==entry['sha256']
   assert hashlib.sha256((root/entry['target']).read_bytes()).hexdigest()==entry['sha256']
   count+=1
 print(f'Verified {count} source/staged file hashes across {len(manifest["sets"])} sets.')
 raise SystemExit
sets=[]
for package in sorted(source.iterdir()):
 if not (package/'chest.fbx').exists(): continue
 dest=root/package.name
 for name in ['Source','Textures','Materials','Meshes','Prefabs']: (dest/name).mkdir(parents=True,exist_ok=True)
 files=[];parts=[]
 def copy(src,target):
  shutil.copy2(src,target);files.append({'source':str(src),'target':target.relative_to(root).as_posix(),'sha256':hashlib.sha256(src.read_bytes()).hexdigest()})
 for asset in json.loads((package/'assets.json').read_text()):
  kind=asset['name'];file=kind+('-character-space' if kind.startswith('item') else '')+'.fbx'
  copy(package/file,dest/'Source'/file)
  textures={}
  for channel in ['colorAtlasMap','emissiveAtlasMap','metallic','roughness']:
   name=f'{kind}-{channel}.png';copy(package/'textures'/name,dest/'Textures'/name)
   textures[channel]='Assets/ImportTests/HeroSaver/Exports/'+package.name+'/Textures/'+name
  m=Image.open(dest/'Textures'/f'{kind}-metallic.png').convert('L');r=Image.open(dest/'Textures'/f'{kind}-roughness.png').convert('L');empty=Image.new('L',r.size)
  packed=f'{kind}-metallic-smoothness.png';Image.merge('RGBA',(m,empty,empty,r.point(lambda x:255-x))).save(dest/'Textures'/packed)
  textures['packed']='Assets/ImportTests/HeroSaver/Exports/'+package.name+'/Textures/'+packed
  parts.append({'name':kind,'textures':textures,'file':file,'socket':asset['socket'],'vertices':len(asset['part']['pos'])//3})
 for name in ['compatibility.json','blender-validation.json']:
  if (package/name).exists():copy(package/name,dest/'Source'/name)
 sets.append({'name':package.name,'parts':parts,'files':files})
(root/'manifest.json').write_text(json.dumps({'sets':sets},indent=2)+'\n')
print(f'Staged {len(sets)} export sets, {sum(len(s["parts"]) for s in sets)} parts and packed maps.')
