"""Review-only portrait sheet and PNG checks; never changes game data."""
from pathlib import Path
import json
from PIL import Image,ImageDraw,ImageFont
p=Path(__file__).resolve().parents[1]
report=json.loads((p/'portrait-review.json').read_text(encoding='utf-8-sig'))
font=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',24)
small=ImageFont.truetype('C:/Windows/Fonts/arial.ttf',19)
out=Image.new('RGB',(1280,1440),(23,27,33));d=ImageDraw.Draw(out)
checks=[]
for i,row in enumerate(report['portraits']):
 im=Image.open(p/row['image']).convert('RGB')
 assert im.size==(640,640),row['id']
 colors=len(im.getcolors(640*640) or [])
 assert colors>100,(row['id'],'blank image')
 x=(i%2)*640;y=(i//2)*720
 out.paste(im,(x,y));d.text((x+18,y+644),row['label'],font=font,fill='white')
 note='Helm off / configured head and hair'
 d.text((x+18,y+678),note,font=small,fill='#C4CDD5')
 checks.append(dict(id=row['id'],dimensions=list(im.size),distinctColors=colors))
out.save(p/'portrait-review-contact.png')
(p/'portrait-review-image-checks.json').write_text(json.dumps(dict(samples=checks,passed=len(checks),failures=0),indent=2)+'\n',encoding='utf-8')
print(json.dumps(dict(samples=len(checks),failures=0,assignedPicturesChanged=False)))
