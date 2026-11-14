"""Separate reviewed connected-component groups without changing source geometry."""
import bpy, json, hashlib
import numpy as np
from pathlib import Path
BATCH = Path(__file__).resolve().parents[1]
bpy.ops.wm.open_mainfile(filepath=str(BATCH/'Source-Inspection.blend'))
source_scene=bpy.context.scene;source_scene.name='Meshy Science Source Inspection'
source=next(o for o in source_scene.objects if o.type=='MESH');mesh=source.data
a=np.load(BATCH/'component-analysis.npz');vertices=a['vertices'];labels=a['labels']
groups={int(k):v for k,v in json.loads((BATCH/'grouping.json').read_text()).items()}
vertex_groups=np.array([groups[int(r)] for r in labels])
face_groups=np.array([groups[int(labels[p.vertices[0]])] for p in mesh.polygons])
uvs=np.empty((len(mesh.loops),2),np.float32);mesh.uv_layers.active.data.foreach_get('uv',uvs.ravel())
normals=np.empty((len(mesh.loops),3),np.float32);mesh.corner_normals.foreach_get('vector',normals.ravel())
names=['research-console','analysis-table','scientific-workstation','experimental-apparatus','specimen-analyzer','scanning-chamber','materials-tester','portable-sensor','sample-preparation-bench','chemical-analysis-station','specimen-storage-cabinet','instrument-rack','artifact-examination-pedestal','data-processing-terminal','energy-research-apparatus','scientific-equipment-cabinet']
heights=[1.65,1.05,1.85,2.0,1.6,2.3,1.65,1.65,1.65,1.8,2.0,2.0,1.75,1.75,2.0,2.1]
scene=bpy.data.scenes.new('Meshy Science Masters');bpy.context.window.scene=scene;scene.unit_settings.system='METRIC'
manifest=dict(source='source/'+next((BATCH/'source').glob('*.glb')).name,source_sha256=hashlib.sha256(next((BATCH/'source').glob('*.glb')).read_bytes()).hexdigest(),source_triangles=len(mesh.polygons),source_vertices=len(vertices),source_components=len(groups),original_removed_triangles=int(np.sum(face_groups==-1)),exclusions=[dict(reason='Extra rear cabinet generated behind the intended equipment cabinet; preserved separately and in unchanged source', component_roots=[r for r,g in groups.items() if g==-1], triangles=int(np.sum(face_groups==-1)),vertices=int(np.sum(vertex_groups==-1)))],expected_asset_count=16,missing_assets=[],appearance='Original embedded PBR images, UVs and full-quality source normals retained.',forward='Native source orientation retained; Blender -Y becomes Unity +Z.',scale_basis='Provisional art-only height per equipment function; uniform scaling, bottom-center placement pivots. Source scene unchanged.',assets=[])
for group,name in enumerate(names):
    identifier=name+'__science';indices=np.flatnonzero(vertex_groups==group);polys=[p for p,g in zip(mesh.polygons,face_groups) if g==group]
    assert len(indices) and len(polys)
    remap=np.full(len(vertices),-1,np.int32);remap[indices]=np.arange(len(indices))
    points=vertices[indices].copy();lo=points.min(0);hi=points.max(0);origin=np.array([(lo[0]+hi[0])/2,(lo[1]+hi[1])/2,lo[2]])
    factor=heights[group]/(hi[2]-lo[2]);points=(points-origin)*factor
    geometry=bpy.data.meshes.new(identifier+'__mesh');geometry.from_pydata(points.tolist(),[],[remap[list(p.vertices)].tolist() for p in polys]);geometry.update()
    for mat in mesh.materials:geometry.materials.append(mat)
    for new,old in zip(geometry.polygons,polys):new.material_index=old.material_index;new.use_smooth=old.use_smooth
    loops=np.array([i for p in polys for i in p.loop_indices]);uv=geometry.uv_layers.new(name='UVMap');uv.data.foreach_set('uv',uvs[loops].ravel());geometry.update();geometry.normals_split_custom_set(normals[loops].tolist())
    col=bpy.data.collections.new(identifier);scene.collection.children.link(col);obj=bpy.data.objects.new(identifier,geometry);col.objects.link(obj);obj.location=((group%4-1.5)*4.5,-(group//4)*4.5,0)
    dims=np.ptp(points,0)
    manifest['assets'].append(dict(id=identifier,category=name,family='science',collection=identifier,vertices=len(indices),triangles=len(polys),components=sum(g==group for g in groups.values()),component_roots=[r for r,g in groups.items() if g==group],source_origin=origin.tolist(),scale_factor=float(factor),dimensions_blender=dims.tolist(),dimensions_unity=[float(dims[0]),float(dims[2]),float(dims[1])],glb='exports/'+identifier+'.glb',unity_prefab='Assets/RoomArtLab/Art/MeshyScience/Prefabs/'+identifier+'.prefab',validation_status='Separated; review pending'))
assert sum(x['triangles'] for x in manifest['assets'])+manifest['original_removed_triangles']==len(mesh.polygons)
assert sum(x['vertices'] for x in manifest['assets'])+int(np.sum(vertex_groups==-1))==len(vertices)
(BATCH/'manifest.json').write_text(json.dumps(manifest,indent=2))
bpy.ops.wm.save_as_mainfile(filepath=str(BATCH/'Meshy-Science-Masters.blend'))
print('Prepared sixteen props; additional rear cabinet preserved in unchanged source.')
