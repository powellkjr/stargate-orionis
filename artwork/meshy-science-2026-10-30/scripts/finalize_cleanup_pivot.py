import bpy,json
import numpy as np
from pathlib import Path
from mathutils import Vector
B=Path(__file__).resolve().parents[1]
bpy.ops.wm.open_mainfile(filepath=str(B/'Meshy-Science-Masters.blend'))
m=json.loads((B/'manifest.json').read_text());e=m['assets'][10];obj=bpy.data.objects[e['id']]
points=np.array([v.co[:] for v in obj.data.vertices]);lo=points.min(0);hi=points.max(0);shift=np.array([(lo[0]+hi[0])/2,(lo[1]+hi[1])/2,lo[2]])
for name in [e['id'],e['id']+'__LOD1']:
 for v in bpy.data.objects[name].data.vertices:v.co-=Vector(shift)
 bpy.data.objects[name].data.update()
e['source_origin']=(np.array(e['source_origin'])+shift/e['scale_factor']).tolist();e['cleanup']['final_pivot_translation_m']=shift.tolist()
(B/'manifest.json').write_text(json.dumps(m,indent=2));bpy.ops.wm.save_as_mainfile(filepath=str(B/'Meshy-Science-Masters.blend'))
file=B/'scripts/export_science.py';exec(compile(file.read_text(),str(file),'exec'),{'__file__':str(file),'ASSET_IDS':[e['id']]})
print('Final bottom-center pivot correction',shift)
