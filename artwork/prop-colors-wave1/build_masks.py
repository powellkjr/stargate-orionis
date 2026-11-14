"""Author UV masks from inspected source color regions and mesh-local guards.

R=paint/reservoir, G=independent accent. Source maps are never written.
The generated overlays are review evidence; defaults leave source colors intact.
"""
import json,colorsys,sys
import numpy as np
from pathlib import Path
from PIL import Image,ImageDraw,ImageFilter
ROOT=Path(__file__).resolve().parents[2];B=Path(__file__).resolve().parent
entries=[]
for file in B.glob('geometry-*.json'):entries+=json.loads(file.read_text())
metadata=[]
for entry in entries:
    identifier=entry['id']
    if len(sys.argv)>1 and identifier not in sys.argv[1:]:continue
    source=ROOT/'unity'/entry['project']/entry['texture']
    original=Image.open(source).convert('RGB');rgb=np.array(original)/255.;hsv=np.array(original.convert('HSV'))/255.
    h,s,v=hsv[:,:,0],hsv[:,:,1],hsv[:,:,2];lum=rgb@np.array([.2126,.7152,.0722]);w,height=original.size
    green=(h>.20)&(h<.47)&(s>.38)&(v>.12);yellow=(h>.08)&(h<.22)&(s>.32)&(v>.2)
    red=((h<.07)|(h>.94))&(s>.4);blue=(h>.48)&(h<.76)&(s>.22)
    cyan=(h>.43)&(h<.61)&(s>.25)&(v>.35)
    usable=Image.new('L',(w,height));guard=Image.new('L',(w,height));draw=ImageDraw.Draw(usable);gd=ImageDraw.Draw(guard)
    allpoints=np.concatenate([np.array(m['vertices']) for m in entry['meshes']]);lo=allpoints.min(0);hi=allpoints.max(0)
    for mesh in entry['meshes']:
        points=np.array(mesh['vertices']);uv=np.array(mesh['uv']);triangles=np.array(mesh['triangles']).reshape(-1,3)
        for t in triangles:
            polygon=[(float(uv[i,0]*w),float((1-uv[i,1])*height)) for i in t];draw.polygon(polygon,fill=255)
            relative=(points[t].mean(0)-lo)/np.maximum(hi-lo,1e-5)
            protected=False
            if identifier.startswith('headgear-') and identifier not in ['headgear-04-security-beret','headgear-09-engineering-hard-hat','headgear-16-offworld-exploration-helmet']:
                protected=relative[1]<.28  # Chin straps and lower mounting hardware.
            if protected:gd.polygon(polygon,fill=255)
    use=np.array(usable)>0;protect=np.array(guard)>0
    primary=np.zeros_like(use);accent=np.zeros_like(use)
    if identifier in ['weapon_medigun','weapon_needle_gun','backpack_medic']:primary=green
    elif identifier in ['weapon_welder','backpack_engineer']:primary=yellow
    elif identifier=='item_ammo_box':primary=(h>.12)&(h<.45)&(s>.12)&(v>.06)
    elif identifier=='backpack_ammobox':primary=(h>.135)&(h<.30)&(s>.12)&(v>.06)
    elif identifier=='item_medikit':primary=(s<.2)&(lum>.42)&~red
    elif identifier in ['item_ammo_crate','backpack_standard']:primary=(s<.32)&(lum>.025)&(lum<.28)
    elif identifier=='accessory-12-tactical-goggles':primary=(h>.08)&(h<.23)&(s>.12)&(s<.7)&(v>.2)
    elif identifier=='headgear-09-engineering-hard-hat':primary=(s<.2)&(lum>.42);accent=yellow
    elif identifier=='headgear-16-offworld-exploration-helmet':primary=(s<.22)&(lum>.36)&~yellow
    elif identifier=='headgear-04-security-beret':primary=(h>.52)&(h<.79)&(s>.12)&(lum>.03)
    elif identifier.startswith('headgear-'):primary=((s<.34)&(lum>.075)&(lum<.65))|((h>.53)&(h<.79)&(s<.65)&(lum>.04))
    else:
        primary=(s<.21)&(lum>.38)&~red  # Off-white painted shells, not dark frames.
        accent=cyan
        # Preserve printed screen content and lens/window faces. Accent strips
        # are authored as thin connected regions; large cyan panels are optics.
        large=np.array(Image.fromarray(np.uint8(accent)*255).filter(ImageFilter.MinFilter(13)).filter(ImageFilter.MaxFilter(25)))>0
        accent &= ~large
    if identifier=='backpack_ammobox':
        # Color varies inside this weathered case UV island. Use face identity
        # from its central sample so wear/shadows do not turn into tint freckles.
        body=Image.new('L',(w,height));bd=ImageDraw.Draw(body)
        for mesh in entry['meshes']:
            uv=np.array(mesh['uv'])
            for triangle in np.array(mesh['triangles']).reshape(-1,3):
                center=uv[triangle].mean(0);xx=min(w-1,max(0,int(center[0]*w)));yy=min(height-1,max(0,int((1-center[1])*height)))
                if .13<h[yy,xx]<.31 and s[yy,xx]>.08 and v[yy,xx]>.04:
                    bd.polygon([(float(uv[i,0]*w),float((1-uv[i,1])*height)) for i in triangle],fill=255)
        primary=np.array(body)>0
    primary=primary&use&~protect&~red;accent=accent&use&~primary&~red
    if not np.any(primary):raise RuntimeError('Empty primary mask: '+identifier)
    # Dilate within source-color eligibility only, avoiding dark/lens bleed.
    out=np.zeros((height,w,3),np.uint8);out[:,:,0]=primary*255;out[:,:,1]=accent*255
    masks=B/'masks';masks.mkdir(exist_ok=True);Image.fromarray(out).save(masks/(identifier+'.png'))
    reference=np.median(rgb[primary],axis=0);ar=np.median(rgb[accent],axis=0) if accent.any() else np.array([.3,.7,.8])
    entry_meta=dict(id=identifier,project=entry['project'],source=entry['source'],texture=entry['texture'],mesh_names=[m['name'] for m in entry['meshes']],mask='masks/'+identifier+'.png',reference=[*map(float,reference),1],accentReference=[*map(float,ar),1],paintPixels=int(primary.sum()),accentPixels=int(accent.sum()))
    metadata.append(entry_meta)
    # Original/mask/selected-color texture preview, never a production map.
    shade=np.clip(lum/max(.01,float(reference@np.array([.2126,.7152,.0722]))),.12,1.4)
    orange=np.array([.95,.36,.08])*shade[:,:,None];preview=rgb.copy();preview[primary]=orange[primary];preview[accent]=np.array([.12,.5,.95])
    overlay=Image.fromarray(np.uint8(np.clip(preview,0,1)*255));overlay.thumbnail((384,384));overlay.save(B/(identifier+'-texture-review.png'))
if len(sys.argv)>1:
    replacements={e['id']:e for e in metadata};metadata=[replacements.get(e['id'],e) for e in json.loads((B/'mask-manifest.json').read_text())]
(B/'mask-manifest.json').write_text(json.dumps(metadata,indent=2))
print('Authored',len(metadata),'UV masks; source maps unchanged.')
