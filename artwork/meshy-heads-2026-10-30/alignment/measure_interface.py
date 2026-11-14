import bpy,bmesh,json,numpy as np
from pathlib import Path
B=Path(__file__).resolve().parents[1];m=json.loads((B/'manifest.json').read_text())
with bpy.data.libraries.load(str(B/'Sixteen-Head-Masters.blend'),link=False) as (src,dst):dst.scenes=['Purchased shared skeleton reference']+[a['scene'] for a in m['assets']]
bpy.context.window.scene=dst.scenes[0];bpy.context.view_layer.update()
ref=next(o for o in dst.scenes[0].objects if o.type=='MESH' and o.name.startswith('TS_Head_00_unequipped'))
def boundary(obj):
 bm=bmesh.new();bm.from_mesh(obj.data);bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=1e-5);layer=bm.verts.layers.deform.active
 out=[(np.array(obj.matrix_world@v.co),{obj.vertex_groups[i].name:w for i,w in v[layer].items()}) for v in bm.verts if any(len(e.link_faces)==1 for e in v.link_edges)];bm.free();return out
ring=boundary(ref);r=np.array([p for p,w in ring]);center=r[:,:2].mean(0);r=r[np.argsort(np.arctan2(r[:,1]-center[1],r[:,0]-center[0]))]
head_weight=float(np.mean([w.get('Bip001 Head',0) for p,w in ring]));spine_weight=float(np.mean([w.get('Bip001 Spine',0) for p,w in ring]));checks=[]
for entry in m['assets']:
 scene=next(s for s in dst.scenes if s.name==entry['scene']);bpy.context.window.scene=scene;bpy.context.view_layer.update();obj=next(o for o in scene.objects if o.type=='MESH');rows=boundary(obj);distances=[];errors=[]
 for p,w in rows:
  error=[]
  for a,b in zip(r,np.roll(r,-1,axis=0)):
   t=np.clip(np.dot(p-a,b-a)/np.dot(b-a,b-a),0,1);error.append(np.linalg.norm(p-a-t*(b-a)))
  distances.append(min(error));errors.append(max(abs(w.get('Bip001 Head',0)-head_weight),abs(w.get('Bip001 Spine',0)-spine_weight)))

 assert max(distances)<1e-5,(entry['name'],max(distances));assert max(errors)<1e-4,(entry['name'],max(errors))
 checks.append(dict(head=entry['name'],boundaryPoints=len(rows),maxRingErrorMM=float(max(distances)*1000),maxWeightError=float(max(errors))))
report=dict(passed=True,heads=16,nativeHeadWeight=head_weight,nativeSpineWeight=spine_weight,checks=checks)
(B/'alignment/interface-validation.json').write_text(json.dumps(report,indent=2));print(json.dumps(report))
