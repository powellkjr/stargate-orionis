from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import json
B=Path(__file__).resolve().parents[1];font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',20)
rows=json.loads((B/'personnel-validation.json').read_text())['cases'];contact=Image.new('RGB',(1280,380),(25,29,35));d=ImageDraw.Draw(contact)
angles=Image.new('RGB',(1200,1280),(25,29,35));ad=ImageDraw.Draw(angles);checks=[]
for i,row in enumerate(rows):
 im=Image.open(B/f'review/personnel-{i+1:02}.png').convert('RGB');assert im.size==(640,640)
 colors=len(im.getcolors(640*640) or []);assert colors>100
 magenta=sum(1 for r,g,b in im.getdata() if r>220 and b>220 and g<35);assert magenta<100
 im.thumbnail((320,320));contact.paste(im,(i*320,0));d.text((i*320+10,325),row['head'].replace('Generated_',''),font=font,fill='white');d.text((i*320+10,350),'Source cell '+str([1,4,9,16][i]),font=font,fill='#C4CDD5')
 for c,v in enumerate(['front','side','opposite','top']):
  image=Image.open(B/f'review/personnel-{i+1:02}-{v}.png');image.thumbnail((300,300));angles.paste(image,(c*300,i*320+20));ad.text((c*300+5,i*320),f'Cell {[1,4,9,16][i]} / {v}',font=font,fill='white')
 checks.append(dict(head=row['head'],colors=colors,magentaPixels=magenta))
contact.save(B/'review/personnel-contact.png');angles.save(B/'review/fit-contact.png');(B/'image-validation.json').write_text(json.dumps(dict(passed=True,heads=4,failures=0,checks=checks),indent=2)+'\n');print('Four head images valid;0 failures.')
