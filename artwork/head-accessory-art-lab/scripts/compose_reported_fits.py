"""Compose the ten screenshot-directed diagnostics; no model/data changes."""
from PIL import Image,ImageDraw
from pathlib import Path
p=Path(__file__).resolve().parents[1]
labels=['Ponytail / female06','Bun / female06','Swept / female02','Braid / female03','Bob / native00','Close crop / native00','Rectangular glasses','Round glasses','Short beard','Full beard']
for name,rows in [('hair',range(1,7)),('face',range(7,11))]:
 out=Image.new('RGB',(1200,len(rows)*320),(35,35,35));d=ImageDraw.Draw(out)
 for r,i in enumerate(rows):
  for c,v in enumerate(['front','side','opposite','top']):
   im=Image.open(p/f'reported-fit-{i:02}-{v}.png');im.thumbnail((300,300));out.paste(im,(c*300,r*320+20));d.text((c*300,r*320),f'{labels[i-1]} / {v}',fill='white')
 out.save(p/f'reported-after-{name}.png')
