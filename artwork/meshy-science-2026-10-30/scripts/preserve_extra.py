"""Keep the generated extra cabinet separately; never publish it as a seventeenth prop."""
import bpy,json
import numpy as np
from pathlib import Path
B=Path(__file__).resolve().parents[1]
bpy.ops.wm.open_mainfile(filepath=str(B/'Source-Inspection.blend'))
source=next(o for o in bpy.context.scene.objects if o.type=='MESH');mesh=source.data
a=np.load(B/'component-analysis.npz');groups=json.loads((B/'grouping.json').read_text());keep=np.array([groups[str(r)]==-1 for r in a['labels']])
indices=np.flatnonzero(keep);remap=np.full(len(keep),-1,np.int32);remap[indices]=np.arange(len(indices));polys=[p for p in mesh.polygons if keep[p.vertices[0]]]
geometry=bpy.data.meshes.new('Excluded extra cabinet');geometry.from_pydata(a['vertices'][indices].tolist(),[],[remap[list(p.vertices)].tolist() for p in polys]);geometry.update()
for mat in mesh.materials:geometry.materials.append(mat)
for new,old in zip(geometry.polygons,polys):new.material_index=old.material_index;new.use_smooth=old.use_smooth
loops=[i for p in polys for i in p.loop_indices];uv=geometry.uv_layers.new(name='UVMap')
for i,old in enumerate(loops):uv.data[i].uv=mesh.uv_layers.active.data[old].uv
geometry.update();geometry.normals_split_custom_set([mesh.corner_normals[i].vector[:] for i in loops])
scene=bpy.data.scenes.new('Excluded extra rear cabinet');bpy.context.window.scene=scene;obj=bpy.data.objects.new('Extra rear cabinet - excluded',geometry);scene.collection.objects.link(obj);obj.select_set(True);bpy.context.view_layer.objects.active=obj
out=B/'excluded';out.mkdir(exist_ok=True)
bpy.ops.export_scene.gltf(filepath=str(out/'extra-rear-cabinet.glb'),export_format='GLB',use_selection=True,export_animations=False)
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Extra-Rear-Cabinet.blend'))
m=json.loads((B/'manifest.json').read_text());m['exclusions'][0]['reason']='Extra rear cabinet generated behind the intended equipment cabinet; preserved separately and in unchanged source.';m['exclusions'][0]['preserved_glb']='excluded/extra-rear-cabinet.glb'
for destination in [B/'manifest.json',B.parents[1]/'unity/OrionisRoomArtLab/Assets/RoomArtLab/Art/MeshyScience/Data/manifest.json']:destination.write_text(json.dumps(m,indent=2))
print('Extra cabinet preserved separately; sixteen-item production candidate catalog unchanged.')
