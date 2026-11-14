"""Recover head modules and valid appearance maps from complete export captures."""
import sys,json,hashlib
from pathlib import Path
import numpy as np
from PIL import Image
external=Path('C:/Users/Powel/Documents/projects/git/herosaver_v2')
sys.path.insert(0,str(external/'experiments/arm-rig'))
from analyze import read_glb,accessor
root=Path(__file__).resolve().parents[1]/'StargateOrionis/Assets/ImportTests/HeroSaver/Exports'
sets=json.loads((root/'manifest.json').read_text())['sets'];report=[]
for package in sets:
 name=package['name'];source=external/'exports'/('combined-smoke' if name=='female-modular' else name)/'source/capture'
 cap=json.loads((source/'color-capture.json').read_text());doc,binary=read_glb(source/'character.glb')
 dest=root/name/'Appearance'
 for folder in ['Source','Textures','Materials']: (dest/folder).mkdir(parents=True,exist_ok=True)
 def available(sampler):
  candidates=[a for a in cap['atlases'] if a['sampler']==sampler and a.get('file') and (source/a['file']).exists()]
  candidates=[(int(np.any(np.asarray(Image.open(source/a['file']))[:,:,:3]!=0,axis=2).sum()),a) for a in candidates]
  return max(candidates,key=lambda pair:pair[0])[1] if candidates and max(n for n,_ in candidates)>100 else None
 color=available('colorAtlasMap');physical=available('physicalAtlasMap');emissive=available('emissiveAtlasMap')
 def tile(mesh,count,sampler,atlas):
  choices=[m for m in cap['materials'] if m['mesh']==mesh and m['vertices']==count and m['uniforms'].get('uvPosScl')]
  if not choices or not atlas:return None
  v=choices[-1]['uniforms']['uvPosScl'];im=Image.open(source/atlas['file']);w,h=im.size
  return im.crop((round(v['x']*w),round((1-v['y']-v['w'])*h),round((v['x']+v['z'])*w),round((1-v['y'])*h))).transpose(Image.Transpose.FLIP_TOP_BOTTOM)
 parts=[]
 for mesh in doc['meshes']:
  label=mesh['name'].split('_',1)[1]
  if not (label.startswith(('teeth','humanEar','eye','hair','beard')) or label=='face' or 'faceAccessory' in label):continue
  prim=mesh['primitives'][0];a=prim['attributes'];pos=accessor(doc,binary,a['POSITION']);uv=accessor(doc,binary,a['TEXCOORD_0']);ix=accessor(doc,binary,prim['indices']).reshape(-1)
  kind='hair' if label.startswith(('hair','eyebrow')) else 'accessories' if label.startswith('beard') or 'faceAccessory' in label else 'skin'
  files={}
  for channel,atlas in [('colorAtlasMap',color),('physicalAtlasMap',physical),('emissiveAtlasMap',emissive)]:
   im=tile(label,len(pos),channel,atlas)
   if im is not None:im.save(dest/'Textures'/f'{label}-{channel}.png');files[channel]=f'Assets/ImportTests/HeroSaver/Exports/{name}/Appearance/Textures/{label}-{channel}.png'
  phys=tile(label,len(pos),'physicalAtlasMap',physical)
  if phys is None:phys=Image.new('RGBA',(4,4),(180,0,0,255))
  zero=Image.new('L',phys.size);Image.merge('RGBA',(phys.getchannel('G'),zero,zero,phys.getchannel('R').point(lambda x:255-x))).save(dest/'Textures'/f'{label}-packed.png')
  files['packed']=f'Assets/ImportTests/HeroSaver/Exports/{name}/Appearance/Textures/{label}-packed.png'
  parts.append({'name':label,'group':kind,'pos':pos.tolist(),'uv':uv.tolist(),'indices':ix.tolist(),'textures':files})
 # Repair existing body/chest/item color maps only where a valid capture is available.
 repaired=[]
 if color:
  for part in package['parts']:
   im=tile(part['name'],part['vertices'],'colorAtlasMap',color)
   if im is not None:im.save(root/name/'Textures'/f'{part["name"]}-recovered-color.png');repaired.append(part['name'])
 (dest/'Source/heads.json').write_text(json.dumps(parts))
 coverage=[]
 for atlas in cap['atlases']:
  if atlas['sampler']=='colorAtlasMap' and atlas.get('file'):
   pixels=np.asarray(Image.open(source/atlas['file']))
   coverage.append({'file':atlas['file'],'nonblackPixels':int(np.any(pixels[:,:,:3]!=0,axis=2).sum())})
 record={'name':name,'source':str(source),'colorAvailable':color is not None,'colorAtlas':color.get('file') if color else None,'atlasCoverage':coverage,'captureFailures':[{'sampler':a['sampler'],'error':a.get('error')} for a in cap['atlases'] if a.get('status')=='failed'],'parts':[{'name':p['name'],'group':p['group'],'textures':p['textures']} for p in parts],'repaired':repaired,'sourceGlbSha256':hashlib.sha256((source/'character.glb').read_bytes()).hexdigest()}
 (dest/'manifest.json').write_text(json.dumps(record,indent=2)+'\n');report.append(record)
(root/'appearance-manifest.json').write_text(json.dumps({'sets':report},indent=2)+'\n')
print([(r['name'],len(r['parts']),r['colorAvailable']) for r in report])
