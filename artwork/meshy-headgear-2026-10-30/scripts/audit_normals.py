import bpy,json,struct
import numpy as np
from pathlib import Path
BATCH=Path(__file__).resolve().parents[1]
bpy.ops.wm.open_mainfile(filepath=str(BATCH/'Modular-Head-Accessory-Masters.blend'))
manifest=json.loads((BATCH/'manifest.json').read_text());results=[]
for entry in manifest['assets']:
    mesh=bpy.data.objects[entry['native_object']].data
    p=np.array([v.co for v in mesh.vertices]);t=np.array([list(face.vertices) for face in mesh.polygons]);area=np.linalg.norm(np.cross(p[t[:,1]]-p[t[:,0]],p[t[:,2]]-p[t[:,0]]),axis=1)/2
    n=np.array([v.vector for v in mesh.corner_normals]);zero=np.linalg.norm(n,axis=1)<.1
    results.append(dict(id=entry['id'],zero_length_corner_normals=int(zero.sum()),zero_area_triangles=int((area<1e-14).sum()),very_small_triangles=int((area<1e-10).sum()),minimum_triangle_area=float(area.min())))
data=(BATCH/manifest['source_file']).read_bytes();js=struct.unpack_from('<I',data,12)[0];g=json.loads(data[20:20+js]);access=g['accessors'][g['meshes'][0]['primitives'][0]['attributes']['NORMAL']];view=g['bufferViews'][access['bufferView']];offset=20+js+8+view.get('byteOffset',0)+access.get('byteOffset',0);normals=np.frombuffer(data,dtype='<f4',count=access['count']*3,offset=offset).reshape((-1,3))
report=dict(source_zero_length_vertex_normals=int((np.linalg.norm(normals,axis=1)<.1).sum()),results=results,geometry_modified=False)
(BATCH/'normal-audit.json').write_text(json.dumps(report,indent=2));print(json.dumps(report,indent=2))
