"""Measure enclosed gate apertures from native working meshes; no geometry edits."""
import json
import numpy as np
from pathlib import Path
from PIL import Image,ImageDraw
from collections import deque
ROOT=Path(__file__).resolve().parents[2];B=Path(__file__).resolve().parent
meshes={}
for entry in json.loads((B/'gate-geometry-unity.json').read_text()):
 vertices=[];faces=[]
 for mesh in entry['meshes']:
  offset=len(vertices);vertices += [[v[0],v[2],v[1]] for v in mesh['vertices']]
  faces += (np.array(mesh['triangles']).reshape(-1,3)+offset).tolist()
 meshes[entry['id']]={'vertices':vertices,'faces':faces}
m=json.loads((ROOT/'artwork/meshy-concept-2026-10-28/manifest.json').read_text());result=[]
for e in m['assets']:
 obj=meshes[e['id']];points=np.array(obj['vertices']);lo=points.min(0);hi=points.max(0);width=512;height=int(512*(hi[2]-lo[2])/(hi[0]-lo[0]));image=Image.new('L',(width+4,height+4));d=ImageDraw.Draw(image)
 def project(v):return (2+(v[0]-lo[0])/(hi[0]-lo[0])*(width-1),2+(hi[2]-v[2])/(hi[2]-lo[2])*(height-1))
 for polygon in obj['faces']:d.polygon([project(points[i]) for i in polygon],fill=255)
 # White geometry, black empty background. Fill only the exterior black region.
 ImageDraw.floodfill(image,(0,0),128,thresh=0);a=np.array(image);visited=np.zeros_like(a,dtype=bool);largest=[]
 for y,x in zip(*np.nonzero(a==0)):
  if visited[y,x]:continue
  queue=deque([(y,x)]);visited[y,x]=True;component=[]
  while queue:
   yy,xx=queue.popleft();component.append((yy,xx))
   for dy,dx in [(1,0),(-1,0),(0,1),(0,-1)]:
    ny,nx=yy+dy,xx+dx
    if 0<=ny<a.shape[0] and 0<=nx<a.shape[1] and a[ny,nx]==0 and not visited[ny,nx]:visited[ny,nx]=True;queue.append((ny,nx))
  if len(component)>len(largest):largest=component
 if len(largest)<500:raise RuntimeError('No measured aperture: '+e['id'])
 ys,xs=np.array(largest).T;centerx=lo[0]+((xs.min()+xs.max())/2-2)/(width-1)*(hi[0]-lo[0]);centerz=hi[2]-((ys.min()+ys.max())/2-2)/(height-1)*(hi[2]-lo[2]);rx=(xs.max()-xs.min())/(width-1)*(hi[0]-lo[0])*.48;ry=(ys.max()-ys.min())/(height-1)*(hi[2]-lo[2])*.48
 ring=points[(abs(points[:,0]-centerx)<rx*1.3)&(points[:,2]>centerz-ry*1.2)&(points[:,2]<centerz+ry*1.2)]
 depth=float(np.median(ring[:,1]));result.append(dict(id=e['id'],center=[float(centerx),float(centerz),depth],radius=[float(rx),float(ry)],measuredHolePixels=len(largest)))
 image.save(B/(e['id']+'-aperture.png'))
(B/'gate-openings.json').write_text(json.dumps(dict(entries=result),indent=2));print('Measured',len(result),'gate apertures.')
