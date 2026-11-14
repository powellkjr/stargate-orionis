"""Join coincident positions for connectivity analysis only; never edit mesh."""
import numpy as np,json
from collections import Counter
from pathlib import Path
BATCH=Path(__file__).resolve().parents[1]
a=np.load(BATCH/'component-analysis.npz');v=a['vertices'];old=a['labels'];parents={int(r):int(r) for r in np.unique(old)}
def find(x):
    while parents[x]!=x:parents[x]=parents[parents[x]];x=parents[x]
    return x
positions={}
for i,p in enumerate(v):
    key=tuple(np.round(p,5));label=int(old[i])
    if key in positions:
        ra,rb=find(label),find(positions[key])
        if ra!=rb:parents[rb]=ra
    else:positions[key]=label
labels=np.array([find(int(x)) for x in old]);components=[]
for root,count in Counter(labels.tolist()).most_common():
    p=v[labels==root];components.append(dict(root=int(root),vertices=count,minimum=p.min(axis=0).tolist(),maximum=p.max(axis=0).tolist(),center=p.mean(axis=0).tolist()))
np.savez_compressed(BATCH/'seam-analysis.npz',vertices=v,labels=labels)
(BATCH/'seam-analysis.json').write_text(json.dumps(components,indent=2));print(json.dumps(components,indent=2))
