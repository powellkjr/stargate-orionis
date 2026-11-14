from pathlib import Path
import json,struct,hashlib
import numpy as np
from PIL import Image
B=Path(__file__).resolve().parents[1];raw=next((B/'source').glob('*.glb')).read_bytes();length=struct.unpack_from('<I',raw,12)[0];doc=json.loads(raw[20:20+length]);start=20+length+8
for name,image in zip(['base-color','metallic-roughness','normal'],doc['images']):
 view=doc['bufferViews'][image['bufferView']];ext='png' if image['mimeType']=='image/png' else 'jpg';(B/'textures'/f'{name}.{ext}').write_bytes(raw[start+view.get('byteOffset',0):start+view.get('byteOffset',0)+view['byteLength']])
src=next((B/'textures').glob('base-color.*'));im=Image.open(src).convert('RGB');a=np.array(im,dtype=float)/255
smooth=lambda t:np.clip(t,0,1)**2*(3-2*np.clip(t,0,1))
r,g,b=a[:,:,0],a[:,:,1],a[:,:,2];skin=smooth((r-g-.02)/.08)*smooth((g-b-.02)/.07)*smooth((r-.12)/.13);highlight=smooth((a@np.array([.2126,.7152,.0722])-.65)/.25)
correct=np.stack([(r+.012)*(1-.035*highlight),g*.98*(1-.035*highlight),b*.96*(1-.035*highlight)],axis=-1);out=np.uint8(np.round(np.clip(a+(correct-a)*skin[:,:,None],0,1)*255));Image.fromarray(out).save(B/'textures/base-color-matched.png')
report=dict(dimensions=list(im.size),maxChannelDelta=float(np.max(np.abs(out/255-a))),originalSHA256=hashlib.sha256(src.read_bytes()).hexdigest(),notes='Restrained warm-skin/highlight correction; original atlas retained. UV locations unchanged; metallic disabled in fitted material.')
(B/'texture-preparation.json').write_text(json.dumps(report,indent=2));print(json.dumps(report))
