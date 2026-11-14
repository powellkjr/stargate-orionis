"""Stage the two fixed base deliveries without changing external source archives."""
import json,hashlib,zipfile,sys
from pathlib import Path
from PIL import Image
root=Path(__file__).resolve().parents[1]/'StargateOrionis/Assets/ImportTests/HeroSaver/BaseReview'
if '--check' in sys.argv:
 count=0
 for base in json.loads((root/'manifest.json').read_text())['bases']:
  archive=Path(base['archive']);assert hashlib.sha256(archive.read_bytes()).hexdigest()==base['archiveSha256']
  with zipfile.ZipFile(archive) as z:
   for row in base['files']:
    assert hashlib.sha256(z.read(row['archiveEntry'])).hexdigest()==row['sha256']
    assert hashlib.sha256((root/row['staged']).read_bytes()).hexdigest()==row['sha256'];count+=1
 print(f'Verified {count} staged files against both original base archives.')
 raise SystemExit
sets=[]
for label in ['Male','Female']:
 source=Path('C:/Users/Powel/Documents/projects/git/herosaver_v2/exports')/('character-'+label.lower()+'-base')/'HeroSaver-Modular.zip';dest=root/label
 for folder in ['Source','Textures','Materials','Meshes']: (dest/folder).mkdir(parents=True,exist_ok=True)
 files=[]
 with zipfile.ZipFile(source) as z:
  manifest=json.loads(z.read('assets-manifest.json'))
  for name in z.namelist():
   if name=='Character.fbx' or name.endswith('.json') or name=='UNITY-HANDOFF.md' or name.startswith('textures/') and name.endswith('.png'):
    path=dest/('Textures' if name.startswith('textures/') else 'Source')/Path(name).name;data=z.read(name);path.write_bytes(data);files.append({'archiveEntry':name,'staged':path.relative_to(root).as_posix(),'sha256':hashlib.sha256(data).hexdigest()})
 parts=[]
 for entry in manifest['assets']:
  name=entry['name'];prefix='Assets/ImportTests/HeroSaver/BaseReview/'+label+'/Textures/'
  textures={k:prefix+name+'-'+k+'.png' for k in ['colorAtlasMap','emissiveAtlasMap','roughness','metallic']}
  m=Image.open(dest/'Textures'/f'{name}-metallic.png').convert('L');r=Image.open(dest/'Textures'/f'{name}-roughness.png').convert('L');zero=Image.new('L',r.size)
  Image.merge('RGBA',(m,zero,zero,r.point(lambda v:255-v))).save(dest/'Textures'/f'{name}-packed.png');textures['packed']=prefix+name+'-packed.png'
  parts.append({'name':name,'textures':textures})
 sets.append({'label':label,'archive':str(source),'archiveSha256':hashlib.sha256(source.read_bytes()).hexdigest(),'parts':parts,'files':files})
(root/'manifest.json').write_text(json.dumps({'bases':sets},indent=2)+'\n');print('Staged two fixed bases, 20 parts and packed maps.')
