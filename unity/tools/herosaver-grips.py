"""Recover held finger shapes and undo the exporter's body-patch prop unpose.

Reads the original capture ZIPs only. Does not change the exporter or source FBXs.
"""
import io,json,struct,zipfile
from pathlib import Path
import numpy as np

project=Path(__file__).resolve().parents[1]/'OrionisArtLab'
folder=project/'Assets/ImportTests/HeroSaver/Batch20261114'
manifest=json.loads((folder/'manifest.json').read_text())
C=np.diag([-1.,1.,1.,1.]) # glTF -> Unity FBX character coordinates
def mat(a):return np.array(a,dtype=float).reshape(4,4,order='F')
def points(p,m):return (np.c_[p,np.ones(len(p))]@m.T)[:,:3]
def horn(a,b,w):
 """Same shifted 100-step Horn solver as HeroSaver's local body unpose."""
 ca=np.average(a,axis=0,weights=w);cb=np.average(b,axis=0,weights=w)
 S=(a-ca).T@((b-cb)*w[:,None]);xx,xy,xz,yx,yy,yz,zx,zy,zz=S.flatten()
 N=np.array([[xx+yy+zz,yz-zy,zx-xz,xy-yx],[yz-zy,xx-yy-zz,xy+yx,zx+xz],[zx-xz,xy+yx,-xx+yy-zz,yz+zy],[xy-yx,zx+xz,yz+zy,-xx-yy+zz]])
 N+=np.eye(4)*(np.max(np.sum(np.abs(N),axis=1))+1);q=np.array([1.,0,0,0])
 for _ in range(100):
  nq=N@q;nq/=np.linalg.norm(nq);diff=np.linalg.norm(nq-q);q=nq
  if diff<1e-12:break
 w,x,y,z=q;R=np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
 M=np.eye(4);M[:3,:3]=R;M[:3,3]=cb-R@ca;return M
poses=[];reports=[]
for entry in manifest['sets']:
 with zipfile.ZipFile(entry['archive']) as package:
  raw=next(n for n in package.namelist() if n.startswith('source/') and n.endswith('.zip'))
  with zipfile.ZipFile(io.BytesIO(package.read(raw))) as capture:
   rig=json.loads(capture.read('rig-capture.json'));glb=capture.read('character.glb');explicit=json.loads(capture.read('grip-pose.json')) if 'grip-pose.json' in capture.namelist() else None
 n=struct.unpack_from('<I',glb,12)[0];doc=json.loads(glb[20:20+n]);binary=glb[28+n:]
 def access(i):
  a=doc['accessors'][i];v=doc['bufferViews'][a['bufferView']];width={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']]
  return np.frombuffer(binary,dtype={5126:'<f4',5125:'<u4',5123:'<u2',5121:'u1'}[a['componentType']],count=a['count']*width,offset=v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,width).copy()
 meshes={m['name']:m for m in doc['meshes']};records={m['sourceName']:m for m in rig['meshes'] if m['sourceName']}
 F=mat(rig['frame']);Fi=np.linalg.inv(F);bones=rig['bones'];W=[mat(b['currentWorldMatrix']) for b in bones];IB=[mat(b['originalInverseBindMatrix']) for b in bones]
 def geometry(rec):return access(meshes[rec['name']]['primitives'][0]['attributes']['POSITION']).astype(float)
 def native(rec):
  p=geometry(rec);raw=points(p,Fi);out=np.zeros_like(p)
  for i,row in enumerate(rec['weights']):
   row=[(j,w) for j,w in row if w>1e-4];total=sum(w for j,w in row)
   for j,w in row:out[i]+=points(raw[i:i+1],W[j]@IB[j])[0]*(w/total)
  return points(out,mat(rec['matrixWorld']))
 poolA=[];poolB=[]
 for name in ['bodyLower','bodyUpper','chest','chestOuter','legs','feetL','feetR']:
  rec=records.get(name)
  if rec is None or rec['weights'] is None:continue
  # These seven exporter paths use raw rest skinning, including baked morphs.
  # compatible compares against *unmorphed* attributes, so is not a rejection here.
  p=geometry(rec);valid=np.max(np.abs(p),axis=1)>1e-9;poolA.append(native(rec)[valid]);poolB.append(p[valid])
 A=np.concatenate(poolA);B=np.concatenate(poolB)
 body=records['bodyUpper'];P=geometry(body);raw=points(P,Fi);posed=native(body)
 for side in ['R','L']:
  item=records.get('item'+side)
  if item is None:continue
  hand=next(i for i,b in enumerate(bones) if b['name'].startswith('main_hand'+side+'_01_') and '_cup_' not in b['name'] and '_offset_' not in b['name'])
  bind=F@np.linalg.inv(IB[hand]);normalize=bind@np.linalg.inv(F@W[hand])
  forearm=next(i for i,b in enumerate(bones) if b['name'].startswith('main_arm'+side+'_02_'))
  wrist=C@F@np.linalg.inv(IB[forearm])@np.linalg.inv(W[forearm])@W[hand]@IB[hand]@Fi@C
  def under(j):
   seen=set()
   while j>=0 and j not in seen:
    if j==hand:return True
    seen.add(j);j=bones[j]['parentIndex']
   return False
  belongs=np.array([under(j) for j in range(len(bones))]);cloud=[];delta=[];rotations=[]
  for i,row in enumerate(body['weights']):
   weight=sum(w for j,w in row if belongs[j])
   if weight<.02 or np.max(np.abs(P[i]))<1e-9:continue
   cloud.append(points(P[i:i+1],C)[0]);delta.append(points(posed[i:i+1],C@normalize)[0]-cloud[-1])
   J=sum(w*(W[j]@IB[j]) for j,w in row);J=(C@normalize@F@J@Fi@C)[:3,:3];u,s,vt=np.linalg.svd(J);rot=u@vt
   if np.linalg.det(rot)<0:u[:,-1]*=-1;rot=u@vt
   rotations.append(rot.tolist())
  totals={}
  for row in item['weights']:
   for j,w in row:
    if w>1e-4:totals[j]=totals.get(j,0)+w
  joint=max(totals,key=totals.get);grip=(mat(item['matrixWorld'])@W[joint]@IB[joint])[:3,3]
  d=np.sum((A-grip)**2,axis=1);ids=np.argsort(d,kind='stable')[:64];fit=horn(A[ids],B[ids],1/(d[ids]+1e-8))
  correction=np.eye(4) if explicit else C@normalize@np.linalg.inv(fit)@C
  if explicit:
   # The current parser already exports props in their actual wrist-local frame.
   sample=next((m for m in explicit['meshes'] if m['name']==body['name'] and m['hand']=='hand.'+side),None)
   if sample:
    ids=[v['index'] for v in sample['vertices']];cloud=points(P[ids],C).tolist();delta=(points(np.array([v['position'] for v in sample['vertices']]),C@bind)-np.array(cloud)).tolist();rotations=[]
    for i in ids:
     J=sum(w*(W[j]@IB[j]) for j,w in body['weights'][i]);J=(C@normalize@F@J@Fi@C)[:3,:3];u,_,vt=np.linalg.svd(J);rot=u@vt
     if np.linalg.det(rot)<0:u[:,-1]*=-1;rot=u@vt
     rotations.append(rot.tolist())
  if not np.all(np.isfinite(correction)):raise ValueError('Invalid grip transform')
  def contact(prop):
   hand=np.array(cloud)+np.array(delta);best=float('inf')
   for k in range(0,len(prop),128):best=min(best,float(np.sqrt(np.min(np.sum((prop[k:k+128,None,:]-hand[None,:,:])**2,axis=2)))))
   return best
  beforeContact=contact(points(geometry(item),C));afterContact=contact(points(geometry(item),correction@C))
  poses.append({'capture':entry['id'],'socket':'hand.'+side,'sourceHandBone':bones[hand]['name'],'points':np.array(cloud).tolist(),'deltas':np.array(delta).tolist(),'rotations':rotations,'propCorrection':correction.tolist(),'handBind':(C@bind@C).tolist(),'wristDeformation':wrist.tolist()})
  reports.append({'capture':entry['id'],'socket':'hand.'+side,'referenceVertices':len(cloud),'maxFingerDelta':float(np.linalg.norm(delta,axis=1).max()),'propCorrectionDegrees':float(np.degrees(np.arccos(np.clip((np.trace(correction[:3,:3])-1)/2,-1,1)))),'propHandDistanceBefore':beforeContact,'propHandDistanceAfter':afterContact,'fitRms':float(np.sqrt(np.mean(np.sum((points(A[ids],fit)-B[ids])**2,axis=1))))})
out=folder/'Grips';out.mkdir(exist_ok=True)
(out/'captured-grips.json').write_text(json.dumps({'poses':poses},separators=(',',':')))
(out/'source-grip-report.json').write_text(json.dumps(reports,indent=2))
print('Recovered',len(poses),'captured hand/prop grips. Finger deltas and attachment transforms preserved; no invented curls.')
for row in reports:print(row['capture'][11:19],row['socket'],row['referenceVertices'],'points; prop correction',round(row['propCorrectionDegrees'],1),'degrees')
