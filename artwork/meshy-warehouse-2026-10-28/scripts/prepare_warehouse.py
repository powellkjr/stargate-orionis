"""Reference-reviewed component grouping; exclude user-confirmed duplicates only.

Never split faces or loose parts into separate asset entries. Preserve all
original UV/corner-normal data. Source scene and original GLB remain unchanged.
"""
import bpy, json, hashlib
from pathlib import Path
import numpy as np
BATCH=Path(__file__).resolve().parents[1]
source_scene=bpy.data.scenes['Meshy Warehouse Source Inspection']
source=next(o for o in source_scene.objects if o.type=='MESH');mesh=source.data
assert bpy.data.scenes.get('Meshy Warehouse Masters') is None, 'Existing masters preserved; review before rebuilding'
analysis=np.load(BATCH/'component-analysis.npz');vertices=analysis['vertices'];labels=analysis['labels']
inspection=json.loads((BATCH/'inspection.json').read_text())
# Source Z has two verified empty row intervals. Column/depth rules are specific
# to this inspected source; lower rows overlap in X when projected from front.
rows=[(-.39849498867988586-.2437169998884201)/2,(.4364289939403534+.625137984752655)/2]
rack_columns=[(-.33542099595069885-.23050999641418457)/2,(.22684599459171295+.3468489944934845)/2]
top_depth=[(-.2160400003194809-.12585799396038055)/2,(.12982699275016785+.21916699409484863)/2]
connector_roots={28703,65727,51351,49423,40767,57116,36335,32941,51375,47665,64999,37359,48853,39613,65478}
groups={}
for component in inspection['components']:
    root=component['root'];lo=np.array(component['minimum']);hi=np.array(component['maximum']);center=np.array(component['center'])
    band=int(np.searchsorted(rows,center[2]));assert np.searchsorted(rows,lo[2])==np.searchsorted(rows,hi[2]), 'Component crosses row gap'
    if band==2:
        depth=int(np.searchsorted(top_depth,center[1]));assert np.searchsorted(top_depth,lo[1])==np.searchsorted(top_depth,hi[1])
        group=0 if depth==2 else 1 if depth==1 else 2 if center[0]>0 else -1
    elif band==1:
        group=3+int(np.searchsorted(rack_columns,center[0]));assert np.searchsorted(rack_columns,lo[0])==np.searchsorted(rack_columns,hi[0])
        if group==3 and center[1]>0:
            assert lo[1]>.15, 'Review rack duplicate boundary'
            group=-4
    elif root in connector_roots:group=-3
    elif abs(center[0])<.2 or (lo[0]>-.4 and hi[0]<.4 and lo[1]>=-.13 and hi[1]<=.14):group=7
    elif center[0]<-.2:group=-2 if center[1]>0 else 6
    else:group=8
    groups[root]=group
vertex_groups=np.array([groups[int(root)] for root in labels]);face_groups=[groups[int(labels[p.vertices[0]])] for p in mesh.polygons]
loop_uv=np.empty((len(mesh.loops),2),np.float32);mesh.uv_layers.active.data.foreach_get('uv',loop_uv.ravel())
loop_normals=np.empty((len(mesh.loops),3),np.float32);mesh.corner_normals.foreach_get('vector',loop_normals.ravel())
scene=bpy.data.scenes.new('Meshy Warehouse Masters');scene.unit_settings.system='METRIC';bpy.context.window.scene=scene
categories=['cargo-container','storage-rack','cargo-scanner'];families=['military','sleek','utilitarian']
excluded=[]
for group,reason in [(-1,'User-confirmed duplicate shipping container'),(-2,'User-confirmed duplicate rear military scanner'),(-3,'User-confirmed connecting cable loops between duplicated scanners'),(-4,'Duplicate rear military rack; excluded consistently with user 3x3 reference and duplicate-removal preference')]:
    excluded.append(dict(reason=reason,component_roots=[r for r,g in groups.items() if g==group],vertices=int(np.sum(vertex_groups==group)),triangles=sum(g==group for g in face_groups)))
manifest=dict(source='source/Meshy_AI_Sci_Fi_Warehouse_Equi_1029034019_texture.glb',source_sha256=hashlib.sha256(next((BATCH/'source').glob('*.glb')).read_bytes()).hexdigest(),source_triangles=len(mesh.polygons),source_vertices=len(vertices),source_components=len(groups),original_removed_triangles=sum(x['triangles'] for x in excluded),exclusions=excluded,expected_asset_count=9,missing_assets=[],appearance='Original three embedded 2048px maps and UVs preserved.',forward='Native source orientation retained; Blender -Y becomes Unity +Z.',assets=[])
for group in range(9):
    row,col=divmod(group,3);identifier=categories[row]+'__'+families[col]
    polygons=[p for p,g in zip(mesh.polygons,face_groups) if g==group];indices=np.flatnonzero(vertex_groups==group);assert len(indices)>0
    remap=np.full(len(vertices),-1,np.int32);remap[indices]=np.arange(len(indices));points=vertices[indices].copy();lo=points.min(axis=0);hi=points.max(axis=0)
    origin=np.array([(lo[0]+hi[0])/2,(lo[1]+hi[1])/2,lo[2]])
    factor=1.2/(hi[0]-lo[0]) if row==0 else 2.2/(hi[2]-lo[2]);points=(points-origin)*factor
    geometry=bpy.data.meshes.new(identifier+'__master_mesh');geometry.from_pydata(points.tolist(),[],[remap[list(p.vertices)].tolist() for p in polygons]);geometry.update()
    for mat in mesh.materials:geometry.materials.append(mat)
    loops=np.array([i for p in polygons for i in p.loop_indices]);uv=geometry.uv_layers.new(name='UVMap');uv.data.foreach_set('uv',loop_uv[loops].ravel());geometry.normals_split_custom_set(loop_normals[loops].tolist())
    for new,old in zip(geometry.polygons,polygons):new.material_index=old.material_index;new.use_smooth=old.use_smooth
    collection=bpy.data.collections.new(identifier);scene.collection.children.link(collection);obj=bpy.data.objects.new(identifier,geometry);collection.objects.link(obj);obj.location=((col-1)*4.5,-row*4.5,0)
    roots=[r for r,g in groups.items() if g==group]
    manifest['assets'].append(dict(id=identifier,category=categories[row],family=families[col],collection=identifier,vertices=len(indices),triangles=len(polygons),components=len(roots),component_roots=roots,source_origin=origin.tolist(),scale_factor=float(factor),dimensions_blender=np.ptp(points,axis=0).tolist(),dimensions_unity=[float(np.ptp(points[:,0])),float(np.ptp(points[:,2])),float(np.ptp(points[:,1]))],glb='exports/'+identifier+'.glb',unity_prefab='Assets/RoomArtLab/Art/MeshyWarehouse/Prefabs/'+identifier+'.prefab',validation_status='Separated; awaiting visual review and exports'))
assert sum(a['triangles'] for a in manifest['assets'])+manifest['original_removed_triangles']==len(mesh.polygons)
assert sum(a['vertices'] for a in manifest['assets'])+sum(a['vertices'] for a in excluded)==len(vertices)
assert sum(a['components'] for a in manifest['assets'])+sum(len(a['component_roots']) for a in excluded)==len(groups)
(BATCH/'manifest.json').write_text(json.dumps(manifest,indent=2))
bpy.data.libraries.write(str(BATCH/'Meshy-Warehouse-Masters.blend'),{scene,source_scene},path_remap='RELATIVE',fake_user=True,compress=True)
print(json.dumps(dict(assets=[{k:a[k] for k in ['id','vertices','triangles','components','dimensions_unity']} for a in manifest['assets']],exclusions=excluded),indent=2))
