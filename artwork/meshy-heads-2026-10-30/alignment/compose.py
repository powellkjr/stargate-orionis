from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
B=Path(__file__).resolve().parent;font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',18)
for phase in ['before','after']:
 for view in ['side','front']:
  out=Image.new('RGB',(1200,1280),(25,29,35));d=ImageDraw.Draw(out)
  for h in range(1,5):
   for c,(body,pose) in enumerate([(1,'rest'),(1,'bent'),(2,'rest'),(2,'bent')]):
    im=Image.open(B/f'{phase}/head-{h:02}-body-{body}-{pose}-{view}.png');im.thumbnail((300,300));out.paste(im,(c*300,(h-1)*320+20));d.text((c*300+3,(h-1)*320),f'{h} / {"native" if body==1 else "generated"} / {pose}',font=font,fill='white')
  out.save(B/f'{phase}-{view}.png')
out=Image.new('RGB',(1200,1280),(25,29,35));d=ImageDraw.Draw(out)
for h in range(1,5):
 for c,(phase,body) in enumerate([('before',1),('after',1),('before',2),('after',2)]):
  im=Image.open(B/f'{phase}/head-{h:02}-body-{body}-rest-side.png');im.thumbnail((300,300));out.paste(im,(c*300,(h-1)*320+20));d.text((c*300+4,(h-1)*320),f'{phase} / {"native" if body==1 else "generated"}',font=font,fill='white')
out.save(B/'alignment-comparison.png')
