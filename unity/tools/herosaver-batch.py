"""Stage the supplied nine-capture modular batch without modifying its archives."""
import hashlib,io,json,zipfile
from pathlib import Path
from PIL import Image
source=Path('C:/Users/Powel/Documents/projects/git/herosaver_v2/exports/new-captures-2026-11-14')
root=Path(__file__).resolve().parents[1]/'StargateOrionis/Assets/ImportTests/HeroSaver/Batch20261114'
root.mkdir(parents=True,exist_ok=True)
sets=[]
for record in json.loads((source/'batch-index.json').read_text()):
 if record['status']!='ready':continue
 archive=source/record['package'].replace('\\','/');identity=archive.parent.name;dest=root/identity
 for folder in ['Source','Textures','Materials','Prefabs']:(dest/folder).mkdir(parents=True,exist_ok=True)
 files=[]
 with zipfile.ZipFile(archive) as z:
  raw=[n for n in z.namelist() if n.startswith('source/') and n.endswith('.zip')]
  assert len(raw)==1 and hashlib.sha256(z.read(raw[0])).hexdigest()==record['sha256'], 'Capture checksum mismatch'
  manifest=json.loads(z.read('assets-manifest.json'))
  for name in z.namelist():
   if '/' not in name and name.endswith(('.fbx','.json','.md')) or name.startswith('textures/') and name.endswith('.png'):
    target=dest/('Textures' if name.startswith('textures/') else 'Source')/Path(name).name;data=z.read(name);target.write_bytes(data);files.append({'entry':name,'sha256':hashlib.sha256(data).hexdigest()})
  parts=[]
  for part in manifest['assets']:
   name=part['name'];prefix='Assets/ImportTests/HeroSaver/Batch20261114/'+identity+'/Textures/'
   textures={k:prefix+name+'-'+k+'.png' for k in ['colorAtlasMap','emissiveAtlasMap','roughness','metallic']}
   m=Image.open(dest/'Textures'/f'{name}-metallic.png').convert('L');r=Image.open(dest/'Textures'/f'{name}-roughness.png').convert('L');zero=Image.new('L',r.size)
   Image.merge('RGBA',(m,zero,zero,r.point(lambda v:255-v))).save(dest/'Textures'/f'{name}-packed.png');textures['packed']=prefix+name+'-packed.png'
   color=Image.open(dest/'Textures'/f'{name}-colorAtlasMap.png').convert('RGBA');alpha=color.getchannel('A').getextrema();gray=color.convert('RGB').convert('L');hist=gray.histogram()
   parts.append(dict(part,textures=textures,cutout=alpha[0]<255,nonBlackFraction=sum(hist[5:])/sum(hist)))
  for part in parts:
   if part['socket']:part['file']=part['name']+'-character-space.fbx'
   assert (dest/'Source'/part['file']).exists(),part
  sets.append({'id':identity,'capture':record['capture'],'sourceCaptureSha256':record['sha256'],'archive':str(archive),'archiveSha256':hashlib.sha256(archive.read_bytes()).hexdigest(),'outlierJoints':record['deformationOutlierJoints'],'parts':parts,'files':files})
for name in ['batch-index.json','UNITY-HANDOFF.md']:(root/name).write_bytes((source/name).read_bytes())
(root/'manifest.json').write_text(json.dumps({'sets':sets},indent=2)+'\n')
print('Staged',len(sets),'captures;',sum(len(s['parts']) for s in sets),'parts; packed URP maps; colors retained per capture.')
