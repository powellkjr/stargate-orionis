"""Rigidly fit complete heads and repair body-side neck joins and joint normals."""
from pathlib import Path
import json,collections,numpy as np
root=Path(__file__).resolve().parents[1]/'StargateOrionis'
data=json.loads((root/'Library/base-surface-source.json').read_text())
def topology(s):
 p=np.array(s['vertices']);_,idx,inv=np.unique(np.round(p,5),axis=0,return_index=True,return_inverse=True);edge=collections.Counter()
 for tri in np.array(s['triangles']).reshape(-1,3):
  t=inv[tri]
  if len(set(t))<3:continue
  for a,b in zip(t,np.roll(t,-1)):edge[tuple(sorted((int(a),int(b))))]+=1
 adj=collections.defaultdict(set)
 for (a,b),n in edge.items():
  if n==1:adj[a].add(b);adj[b].add(a)
 loops=[];todo=set(adj)
 while todo:
  start=next(iter(todo));order=[start];previous=None;current=start
  while True:
   options=adj[current]-({previous} if previous is not None else set())
   following=next(iter(options))
   if following==start:break
   if following in order:raise ValueError('Non-simple boundary')
   order.append(following);previous,current=current,following
  todo.difference_update(order);loops.append(np.array(order,dtype=int))
 return idx,inv,loops
def matrix(s):
 w=np.zeros((len(s['vertices']),len(s['bones'])))
 for i,row in enumerate(s['weights']):
  for j in range(4):w[i,row['boneIndex'+str(j)]]+=row['weight'+str(j)]
 return w
def smooth(a,b,x):
 t=np.clip((x-a)/(b-a),0,1);return t*t*(3-2*t)
results=[]
for base in data:
 parts={s['name']:s for s in base['parts']};face=parts['face'];body=parts['bodyUpper'];fi,fv,fl=topology(face);bi,bv,bl=topology(body)
 F=np.array(face['vertices']);B=np.array(body['vertices']);floop=fl[0];bloop=max(bl,key=lambda g:B[bi[g],1].mean())
 if len(floop)!=len(bloop):raise ValueError('Neck boundary counts differ')
 source=F[fi[floop]];target=B[bi[bloop]]
 choices=[]
 for direction in [bloop,bloop[::-1]]:
  for offset in range(len(direction)):
   order=np.roll(direction,offset);choices.append((np.sum((source-B[bi[order]])**2),order))
 mapped=min(choices,key=lambda x:x[0])[1];target=B[bi[mapped]];delta=target-source;before=np.linalg.norm(delta,axis=1)
 # Fit the entire head rigidly; do not stretch its neck edge.
 ac=source.mean(0);bc=target.mean(0);U,S,V=np.linalg.svd((source-ac).T@(target-bc));R=V.T@U.T
 if np.linalg.det(R)<0:V[-1]*=-1;R=V.T@U.T
 translation=bc-R@ac
 headParts=[s for s in base['parts'] if s['name'] not in ['bodyUpper','bodyLower'] and 'unnamed' not in s['name']]
 for s in headParts:
  s['vertices']=(np.array(s['vertices'])@R.T+translation).tolist()
  s['normals']=(np.array(s['normals'])@R.T).tolist()
  s['_neckMask']=np.zeros(len(s['vertices']))
 F=np.array(face['vertices']);aligned=F[fi[floop]];delta=aligned-target
 # The body-side neck band meets the intact head and follows the same head bone.
 a=target;b=np.roll(target,-1,axis=0);edge=b-a;D=B[:,None,:]-a;u=np.clip(np.sum(D*edge,axis=2)/np.sum(edge*edge,axis=1),0,1);q=a[None,:,:]+u[:,:,None]*edge[None,:,:];dist=np.linalg.norm(B[:,None,:]-q,axis=2);seg=dist.argmin(1);t=u[np.arange(len(B)),seg];distance=dist[np.arange(len(B)),seg]
 mix=1-smooth(0,.20,distance);offset=delta[seg]*(1-t[:,None])+delta[(seg+1)%len(delta)]*t[:,None];B+=offset*mix[:,None]
 bw=matrix(body);bw*=1-mix[:,None];bw[:,body['bones'].index('head')]+=mix
 body['vertices']=B.tolist();body['_weights']=bw;body['_neckMask']=mix
 # Only the head/body interface needs new normals on the rigid head.
 faceMask=np.zeros(len(F));faceMask[np.isin(fv,floop)]=1;face['_neckMask']=faceMask
 selected=base['parts']
 # Recompute shared geometric normals across UV splits and the torso waist.
 sums=collections.defaultdict(lambda:np.zeros(3));members=collections.defaultdict(list)
 for s in selected:
  p=np.array(s['vertices']);keys=[tuple(x) for x in np.round(p,5)];acc=np.zeros_like(p)
  for tri in np.array(s['triangles']).reshape(-1,3):
   normal=np.cross(p[tri[1]]-p[tri[0]],p[tri[2]]-p[tri[0]])
   for i in tri:acc[i]+=normal
  for i,key in enumerate(keys):sums[key]+=acc[i];members[key].append((s,i))
 for key,group in members.items():
  normal=sums[key];length=np.linalg.norm(normal)
  if length<1e-12:continue
  normal/=length;old=np.mean([np.array(s['normals'][i]) for s,i in group],axis=0)
  if np.dot(normal,old)<0:normal=-normal
  for s,i in group:
   p=np.array(s['vertices'][i]);old=np.array(s['normals'][i])
   if any(x['name']=='face' and x['_neckMask'][j]>.999 for x,j in group):mask=1.
   elif s in headParts:mask=float(s['_neckMask'][i])
   else:
    joints=np.array([s['bonePositions'][s['bones'].index(n)] for n in ['upper_arm.L','upper_arm.R','thigh.L','thigh.R'] if n in s['bones']]);d=np.min(np.linalg.norm(joints-p,axis=1));mask=max(float(1-smooth(.45,.8,d)),float(s.get('_neckMask',np.zeros(len(s['vertices'])))[i]))
   n=old*(1-mask)+normal*mask;n/=max(np.linalg.norm(n),1e-12);s['normals'][i]=n.tolist()
 output=[]
 for s in selected:
  w=s.get('_weights',matrix(s));rows=[]
  for row in w:
   ids=np.argsort(row)[-4:][::-1];total=sum(row[ids]);rows.append([[int(j),float(row[j]/total)] for j in ids if row[j]>1e-8])
  output.append({'name':s['name'],'vertices':s['vertices'],'normals':s['normals'],'weights':rows})
 # The face and body retain separate UVs/materials, but their seam is shared.
 actual=np.array(face['vertices'])[fi[floop]];after=np.linalg.norm(actual-np.array(body['vertices'])[bi[mapped]],axis=1)
 results.append({'base':base['base'],'neckVertices':len(mapped),'faceBoundaryIndices':fi[floop].tolist(),'bodyBoundaryIndices':bi[mapped].tolist(),'headFitRotationDegrees':float(np.degrees(np.arccos(np.clip((np.trace(R)-1)/2,-1,1)))),'headRigidMatrix':R.tolist(),'headRigidTranslation':translation.tolist(),'neckGapBeforeMax':float(before.max()),'neckGapAfterMax':float(after.max()),'parts':output})
folder=root/'Assets/ImportTests/HeroSaver/BaseReview/Repairs';folder.mkdir(exist_ok=True)
(folder/'surface-repairs.json').write_text(json.dumps({'bases':results},separators=(',',':')))
print([(r['base'],r['neckVertices'],round(r['neckGapBeforeMax'],5),r['neckGapAfterMax']) for r in results])
