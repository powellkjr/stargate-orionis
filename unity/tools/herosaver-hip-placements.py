"""Recover rigid hip placement from original capture transforms and its unpose fit."""
import io,json,struct,zipfile
from pathlib import Path
import numpy as np
project=Path(__file__).resolve().parents[1]/'OrionisArtLab'
folder=project/'Assets/ImportTests/HeroSaver/Batch20261114'
C=np.diag([-1.,1.,1.,1.])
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

results=[]
for entry in json.loads((folder/'manifest.json').read_text())['sets']:
 with zipfile.ZipFile(entry['archive']) as package:
  raw=next(n for n in package.namelist() if n.startswith('source/') and n.endswith('.zip'))
  with zipfile.ZipFile(io.BytesIO(package.read(raw))) as capture:
   rig=json.loads(capture.read('rig-capture.json'));glb=capture.read('character.glb')
 n=struct.unpack_from('<I',glb,12)[0];doc=json.loads(glb[20:20+n]);binary=glb[28+n:];F=mat(rig['frame']);Fi=np.linalg.inv(F)
 meshes={m['name']:m for m in doc['meshes']};records={m['sourceName']:m for m in rig['meshes'] if m['sourceName']};bones=rig['bones']
 def geometry(rec):
  i=meshes[rec['name']]['primitives'][0]['attributes']['POSITION'];a=doc['accessors'][i];v=doc['bufferViews'][a['bufferView']]
  return np.frombuffer(binary,dtype='<f4',count=a['count']*3,offset=v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,3).astype(float)
 def posed(rec):
  raw=points(geometry(rec),Fi);out=np.zeros_like(raw)
  for i,row in enumerate(rec['weights']):
   rows=[(j,w) for j,w in row if w>1e-4];total=sum(w for j,w in rows)
   for j,w in rows:out[i]+=points(raw[i:i+1],mat(bones[j]['currentWorldMatrix'])@mat(bones[j]['originalInverseBindMatrix']))[0]*(w/total)
  return out
 aa=[];bb=[]
 for name in ['bodyLower','legs','legsOuter']:
  rec=records.get(name)
  if rec is None or rec['weights'] is None:continue
  rest=geometry(rec);valid=np.max(np.abs(rest),axis=1)>1e-9;aa.append(posed(rec)[valid]);bb.append(rest[valid])
 A=np.concatenate(aa);B=np.concatenate(bb)
 hip=next(b for b in bones if b['name']=='main_hips_0004_bind_jnt')
 normalize=F@np.linalg.inv(mat(hip['originalInverseBindMatrix']))@np.linalg.inv(mat(hip['currentWorldMatrix']))
 for side in ['R','L']:
  rec=records.get('sideItem'+side)
  if rec is None:continue
  anchorRec=records.get('sideItemBindR',rec) if side=='R' else rec
  anchor=mat(anchorRec['matrixWorld'])[:3,3];p=geometry(rec);iterations=0;error=0
  for k in range(12 if side=='L' else 1):
   d=np.sum((A-anchor)**2,axis=1);ids=np.argsort(d,kind='stable')[:192];fit=horn(A[ids],B[ids],1/(d[ids]+1e-8))
   if side=='R':break
   current=points(p,np.linalg.inv(fit));center=(current.min(0)+current.max(0))/2;error=float(np.linalg.norm(center-anchor));iterations=k+1
   if error<1e-6:break
   if np.linalg.norm(center-mat(rec['matrixWorld'])[:3,3])>.6:break
   anchor=center
  correction=C@normalize@np.linalg.inv(fit)@C
  results.append({'capture':entry['id'],'name':'sideItem'+side,'matrix':correction.tolist(),'sourceHip':hip['name'],'anchorIterations':iterations,'anchorResidual':error,'method':'Original hip-relative rigid placement; local unpose fit reconstructed from source, left center solved from exported geometry.'})
(folder/'hip-placements.json').write_text(json.dumps(results,indent=2)+'\n')
print('Recovered',len(results),'rigid hip placements, including soccerball and flashlight.')
