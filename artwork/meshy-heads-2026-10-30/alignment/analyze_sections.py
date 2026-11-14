import json,sys,numpy as np
from pathlib import Path
B=Path(__file__).resolve().parent;phase=sys.argv[1] if len(sys.argv)>1 else 'before';parts={p['id']:p for p in json.loads((B/phase/'source-geometry.json').read_text())['parts']}
def section(p,y):
 v=np.array(p['vertices']);indices=p['skinTriangles'] if p['kind']=='body' else p['triangles'];t=v[np.array(indices).reshape(-1,3)];result=[]
 for a,b in [(0,1),(1,2),(2,0)]:
  m=(t[:,a,1]-y)*(t[:,b,1]-y)<0;tri=t[m];f=(y-tri[:,a,1])/(tri[:,b,1]-tri[:,a,1]);q=tri[:,a]+(tri[:,b]-tri[:,a])*f[:,None];result.extend(q[(abs(q[:,0])<.2)&(q[:,2]>-.25)&(q[:,2]<.35)])
 return np.array(result)
report={}
for id in ['TS_Head_00_unequipped','Generated_Head_10_Variant','Generated_Head_13_Variant','Generated_Head_18_Variant','Generated_Head_25_Variant','TS_Body_07_unequipped','Generated_Body_01_Light_Field_Technician']:
 rows=[]
 for y in [2.04,2.06,2.08,2.10,2.12]:
  q=section(parts[id],y)
  if len(q):rows.append(dict(y=y,min=q.min(0).round(5).tolist(),max=q.max(0).round(5).tolist(),center=((q.min(0)+q.max(0))/2).round(5).tolist()))
 report[id]=rows;print(id,json.dumps(rows))
(B/(phase+'-sections.json')).write_text(json.dumps(report,indent=2))
