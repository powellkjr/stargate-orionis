import bpy,bmesh,json,numpy as np
from pathlib import Path
B=Path(__file__).resolve().parents[1];m=json.loads((B/'manifest.json').read_text())
with bpy.data.libraries.load(str(B/'Sixteen-Head-Masters.blend'),link=False) as (src,dst):dst.scenes=[a['scene'] for a in m['assets']]
for scene in dst.scenes:
 obj=next(o for o in scene.objects if o.type=='MESH');bm=bmesh.new();bm.from_mesh(obj.data);bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=1e-5);boundary=[v.co[:] for v in bm.verts if any(len(e.link_faces)==1 for e in v.link_edges)];v=np.array([v.co[:] for v in bm.verts]);print(obj.name,len(boundary),'min signed',np.min(v[:,2]-.3864*v[:,1]),'boundary z',np.min(np.array(boundary)[:,2]) if boundary else None,flush=True);bm.free()
