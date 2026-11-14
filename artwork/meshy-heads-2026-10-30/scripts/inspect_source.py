import bpy,json,hashlib
import numpy as np
from pathlib import Path
from collections import Counter
BATCH=Path(__file__).resolve().parents[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(next((BATCH/'source').glob('*.glb'))))
objects=[o for o in bpy.context.scene.objects if o.type=='MESH'];assert len(objects)==1,len(objects)
obj=objects[0];obj.name='SOURCE_UNCHANGED';mesh=obj.data
v=np.empty((len(mesh.vertices),3));mesh.vertices.foreach_get('co',v.ravel())
parents=list(range(len(v)))
def root(i):
 while parents[i]!=i:parents[i]=parents[parents[i]];i=parents[i]
 return i
for e in mesh.edges:
 a,b=map(root,e.vertices)
 if a!=b:parents[b]=a
labels=np.array([root(i) for i in range(len(v))]);components=[]
for r,count in Counter(labels.tolist()).most_common():
 p=v[labels==r];components.append(dict(root=r,vertices=count,minimum=p.min(0).tolist(),maximum=p.max(0).tolist(),center=p.mean(0).tolist()))
report=dict(vertices=len(v),triangles=len(mesh.polygons),matrix=[list(r) for r in obj.matrix_world],minimum=v.min(0).tolist(),maximum=v.max(0).tolist(),components=components)
np.savez_compressed(BATCH/'component-analysis.npz',vertices=v,labels=labels)
(BATCH/'inspection.json').write_text(json.dumps(report,indent=2))
bpy.ops.wm.save_as_mainfile(filepath=str(BATCH/'Source-Inspection.blend'))
print(json.dumps({**report,'components':components[:20]}))
