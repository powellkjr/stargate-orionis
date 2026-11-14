"""Separate this verified Meshy batch by empty spatial bands, preserving attributes.

Run through Blender MCP after inspect_source.py. No original mesh is edited.
The split planes are verified empty intervals, not loose-parts-as-items.
"""
import bpy
import json
import hashlib
from pathlib import Path
from collections import Counter
import numpy as np
from mathutils import Vector

BATCH = Path(__file__).resolve().parents[1]
source_scene = bpy.data.scenes['Meshy Furniture Source Inspection']
source = next(o for o in source_scene.objects if o.type == 'MESH')
assert bpy.data.scenes.get('Meshy Furniture Masters') is None, 'Existing batch masters preserved; inspect before rebuilding'
analysis = np.load(BATCH / 'component-analysis.npz')
vertices, labels = analysis['vertices'], analysis['labels']
column_splits = [(-.3501099944114685 - .315417) / 2, (.31288599967956543 + .345457) / 2]
row_splits = [(-.1785770058631897 + .001585) / 2, (.237122 + .295538) / 2]
group_for_vertex = np.searchsorted(column_splits, vertices[:, 0]) + 3 * (2 - np.searchsorted(row_splits, vertices[:, 2]))
# Meshy put the sleek inspection table behind the sleek workbench, not in
# the visually empty middle-center band. A measured empty depth interval
# separates both complete objects; never use projected grid occupancy alone.
depth_split = (-.07215099781751633 + .12723299860954285) / 2
group_for_vertex[(group_for_vertex == 7) & (vertices[:, 1] > depth_split)] = 4
component_assignments = {}
for root in np.unique(labels):
    groups = np.unique(group_for_vertex[labels == root])
    assert len(groups) == 1, f'Component {root} crosses a proposed item boundary; review required'
    component_assignments[int(root)] = int(groups[0])
mesh = source.data
loop_uv = np.empty((len(mesh.loops), 2), np.float32)
mesh.uv_layers.active.data.foreach_get('uv', loop_uv.ravel())
loop_normal = np.empty((len(mesh.loops), 3), np.float32)
mesh.corner_normals.foreach_get('vector', loop_normal.ravel())
face_groups = [int(group_for_vertex[p.vertices[0]]) for p in mesh.polygons]
assert all(len(set(group_for_vertex[list(p.vertices)])) == 1 for p in mesh.polygons), 'A face crosses an item boundary'
scene = bpy.data.scenes.new('Meshy Furniture Masters')
scene.unit_settings.system = 'METRIC'; scene.unit_settings.scale_length = 1
bpy.context.window.scene = scene
categories = ['medical-bed', 'inspection-table', 'fabrication-workbench']
families = ['military', 'sleek', 'utilitarian']
manifest = dict(source='source/Meshy_AI_Futuristic_Medical_Fu_1027225553_texture.glb',
                source_sha256=hashlib.sha256((BATCH/'source/Meshy_AI_Futuristic_Medical_Fu_1027225553_texture.glb').read_bytes()).hexdigest(),
                source_triangles=len(mesh.polygons), source_vertices=len(mesh.vertices),
                source_components=len(component_assignments), original_removed_triangles=0,
                split_axis_convention='Blender X columns, Z vertical bands; glTF Y-up converted on import',
                column_splits=column_splits, row_splits=row_splits, sleek_depth_split=depth_split,
                forward='Native source front: Blender -Y; Unity +Z. Long dimension remains X.',
                expected_asset_count=9, missing_assets=[], assets=[])
for group in range(9):
    row, col = divmod(group, 3)
    identifier = categories[row] + '__' + families[col]
    collection = bpy.data.collections.new(identifier); scene.collection.children.link(collection)
    polygons = [p for p, g in zip(mesh.polygons, face_groups) if g == group]
    old_indices = np.flatnonzero(group_for_vertex == group)
    if len(old_indices) == 0:
        collection['validation_status'] = 'MISSING IN SOURCE; no geometry invented'
        manifest['missing_assets'].append(identifier)
        continue
    index_map = np.full(len(vertices), -1, np.int32); index_map[old_indices] = np.arange(len(old_indices))
    points = vertices[old_indices].copy()
    minimum, maximum = points.min(axis=0), points.max(axis=0)
    origin = np.array([(minimum[0]+maximum[0])/2, (minimum[1]+maximum[1])/2, minimum[2]])
    target_length = 2.1 if row == 0 else 2.0
    factor = target_length / (maximum[0]-minimum[0])
    points = (points-origin)*factor
    geometry = bpy.data.meshes.new(identifier+'__master_mesh')
    geometry.from_pydata(points.tolist(), [], [index_map[list(p.vertices)].tolist() for p in polygons]); geometry.update()
    for material in mesh.materials: geometry.materials.append(material)
    selected_loops = np.array([i for p in polygons for i in p.loop_indices])
    uv = geometry.uv_layers.new(name='UVMap'); uv.data.foreach_set('uv', loop_uv[selected_loops].ravel())
    geometry.normals_split_custom_set(loop_normal[selected_loops].tolist())
    for new, original in zip(geometry.polygons, polygons):
        new.material_index = original.material_index; new.use_smooth = original.use_smooth
    obj = bpy.data.objects.new(identifier, geometry); collection.objects.link(obj)
    obj.location = (col*3.6, -row*3.2, 0)
    obj['asset_identifier'] = identifier; obj['quality'] = 'full-quality master'
    component_roots = [root for root, assigned in component_assignments.items() if assigned == group]
    manifest['assets'].append(dict(id=identifier, category=categories[row], family=families[col],
        collection=identifier, triangles=len(polygons), vertices=len(points), components=len(component_roots),
        component_roots=component_roots, original_bounds=dict(minimum=minimum.tolist(), maximum=maximum.tolist()),
        source_origin=origin.tolist(), scale_factor=float(factor),
        dimensions_blender=(points.max(axis=0)-points.min(axis=0)).tolist(),
        dimensions_unity=[float(np.ptp(points[:,0])), float(np.ptp(points[:,2])), float(np.ptp(points[:,1]))],
        glb='exports/'+identifier+'.glb', unity_prefab='Assets/RoomArtLab/Art/MeshyFurniture/Prefabs/'+identifier+'.prefab',
        validation_status='separated; awaiting export/reimport/Unity validation'))
assert sum(a['triangles'] for a in manifest['assets']) == len(mesh.polygons)
assert sum(a['vertices'] for a in manifest['assets']) == len(mesh.vertices)
assert sum(a['components'] for a in manifest['assets']) == len(component_assignments)
(BATCH/'manifest.json').write_text(json.dumps(manifest, indent=2))
bpy.data.libraries.write(str(BATCH/'Meshy-Furniture-Masters.blend'), {scene, source_scene}, path_remap='RELATIVE', fake_user=True)
print(json.dumps([{k:v for k,v in a.items() if k in {'id','triangles','vertices','components','dimensions_unity'}} for a in manifest['assets']],indent=2))
print('Preserved all source triangles/vertices/components; expected collections saved. Missing:', manifest['missing_assets'])
