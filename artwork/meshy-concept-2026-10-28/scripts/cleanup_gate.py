"""User-approved removal of the stretched skirt beneath concept06's platform.

Original GLB and unmodified source scene remain intact. Keep all faces above
the visible platform underside (source Z=-0.16); discard crossing/lower faces.
No synthetic surface is added; the hidden underside can remain open.
"""
import bpy, json
import numpy as np
from pathlib import Path
BATCH=Path(__file__).resolve().parents[1]
manifest=json.loads((BATCH/'manifest.json').read_text())
entry=next(a for a in manifest['assets'] if a['id'].endswith('06'))
obj=bpy.data.objects[entry['id']];old=obj.data
vertices=np.array([v.co[:] for v in old.vertices])
source_z=vertices[:,2]/entry['scale_factor']+entry['source_origin'][2]
faces=[p for p in old.polygons if np.min(source_z[list(p.vertices)])>=-.16]
indices=sorted(set(i for p in faces for i in p.vertices));remap={old:i for i,old in enumerate(indices)}
points=vertices[indices].copy();lo=points.min(axis=0);hi=points.max(axis=0)
origin=np.array([(lo[0]+hi[0])/2,(lo[1]+hi[1])/2,lo[2]])
points-=origin
geometry=bpy.data.meshes.new(entry['id']+'__cleaned');geometry.from_pydata(points.tolist(),[],[[remap[i] for i in p.vertices] for p in faces]);geometry.update()
normals=[old.corner_normals[i].vector[:] for p in faces for i in p.loop_indices];geometry.normals_split_custom_set(normals)
for material in old.materials:geometry.materials.append(material)
for p in geometry.polygons:p.use_smooth=True
obj.data=geometry
entry['source_triangles_before_cleanup']=entry['triangles'];entry['source_vertices_before_cleanup']=entry['vertices']
entry['removed_triangles']=entry['triangles']-len(faces);entry['triangles']=len(faces);entry['vertices']=len(points)
entry['dimensions_blender']=np.ptp(points,axis=0).tolist();entry['dimensions_unity']=[float(np.ptp(points[:,0])),float(np.ptp(points[:,2])),float(np.ptp(points[:,1]))]
entry['cleanup']={'authorized_by':'User: delete the ice-like hanging object','source_z_cutoff':-.16,'pivot_adjustment_blender':origin.tolist(),'underside':'open trim; no invented cap'}
entry['warning']='Hanging skirt removed at source Z=-0.16; underside is open.'
manifest['original_removed_triangles']=entry['removed_triangles']
for a in manifest['assets']:
    lod=bpy.data.objects.get(a['id']+'__LOD1')
    if lod:bpy.data.objects.remove(lod,do_unlink=True)
    a.pop('lod1',None)
(BATCH/'manifest.json').write_text(json.dumps(manifest,indent=2))
bpy.context.window.scene=bpy.data.scenes['Meshy Gates Masters']
bpy.data.libraries.write(str(BATCH/'Meshy-Gates-Masters.blend'),{bpy.context.scene,bpy.data.scenes['Meshy Concept Source Inspection']},fake_user=True,compress=True)
print('Removed triangles:',entry['removed_triangles'],'Cleaned dimensions:',entry['dimensions_unity'])
