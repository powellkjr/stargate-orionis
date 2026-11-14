import bpy,json
from pathlib import Path
B=Path(__file__).resolve().parent;R=B.parents[1]
bpy.ops.wm.open_mainfile(filepath=str(R/'artwork/meshy-concept-2026-10-28/Meshy-Gates-Masters.blend'))
m=json.loads((R/'artwork/meshy-concept-2026-10-28/manifest.json').read_text());result={}
for e in m['assets']:
 o=bpy.data.objects[e['id']];result[e['id']]={'vertices':[v.co[:] for v in o.data.vertices],'faces':[p.vertices[:] for p in o.data.polygons]}
(B/'gate-meshes.json').write_text(json.dumps(result))
