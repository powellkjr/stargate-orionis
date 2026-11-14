"""Keep full-quality masters and build measured, conservative LOD copies."""
import bpy
import json
from pathlib import Path
import numpy as np
from mathutils.bvhtree import BVHTree

BATCH = Path(__file__).resolve().parents[1]
manifest = json.loads((BATCH/'manifest.json').read_text())
scene = bpy.data.scenes['Meshy Science Masters']; bpy.context.window.scene = scene
assert len(manifest['assets']) == 16 and not manifest['missing_assets']
for entry in manifest['assets']:
    if entry['id'] not in globals().get('ASSET_IDS',[a['id'] for a in manifest['assets']]):continue
    master = bpy.data.objects[entry['id']]
    name = entry['id']+'__LOD1'
    assert bpy.data.objects.get(name) is None, 'Preserve existing LOD before rebuilding'
    mesh = master.data
    original_vertices = [v.co.copy() for v in mesh.vertices]
    original_faces = [tuple(p.vertices) for p in mesh.polygons]
    source_bvh = BVHTree.FromPolygons(original_vertices, original_faces, all_triangles=True)
    samples = np.linspace(0, len(original_vertices)-1, min(4096,len(original_vertices)), dtype=int)
    trials = []
    for ratio in [.5, .65, .8]:
        trial = master.copy(); trial.data = mesh.copy(); scene.collection.objects.link(trial)
        modifier = trial.modifiers.new('Measured silhouette LOD', 'DECIMATE')
        modifier.decimate_type = 'COLLAPSE'; modifier.ratio = ratio; modifier.use_collapse_triangulate = True
        depsgraph = bpy.context.evaluated_depsgraph_get(); depsgraph.update()
        evaluated = trial.evaluated_get(depsgraph)
        optimized = bpy.data.meshes.new_from_object(evaluated, preserve_all_data_layers=True, depsgraph=depsgraph)
        temporary = trial.data; bpy.data.objects.remove(trial, do_unlink=True)
        if temporary.users == 0: bpy.data.meshes.remove(temporary)
        points = [v.co.copy() for v in optimized.vertices]
        faces = [tuple(p.vertices) for p in optimized.polygons]
        bvh = BVHTree.FromPolygons(points, faces, all_triangles=True)
        distances = [bvh.find_nearest(original_vertices[i])[3] for i in samples]
        reverse_indices = np.linspace(0,len(points)-1,min(2048,len(points)),dtype=int)
        distances += [source_bvh.find_nearest(points[i])[3] for i in reverse_indices]
        before = np.array(original_vertices); after = np.array(points)
        bounds_error = float(max(np.max(abs(before.min(axis=0)-after.min(axis=0))), np.max(abs(before.max(axis=0)-after.max(axis=0)))))
        optimized.calc_loop_triangles()
        metrics = dict(ratio=ratio, triangles=len(optimized.loop_triangles),
                       sampled_max_surface_error_m=float(max(distances)), sampled_p95_surface_error_m=float(np.percentile(distances,95)),
                       max_bounds_error_m=bounds_error, samples=len(distances))
        trials.append(metrics)
        if metrics['sampled_max_surface_error_m'] <= .012 and bounds_error <= .015 and len(optimized.uv_layers) > 0:
            break
        bpy.data.meshes.remove(optimized)
    else:
        optimized = mesh.copy(); metrics = dict(triangles=entry['triangles'], ratio=1, warning='No tested reduction passed geometry error limits')
    optimized.name = name+'__mesh'
    lod = bpy.data.objects.new(name, optimized); bpy.data.collections[entry['collection']].objects.link(lod)
    lod.location = master.location; lod['asset_identifier']=entry['id']; lod['quality']='LOD1 optimized copy'
    lod.hide_render=True; lod.hide_set(True)
    entry['lod1'] = dict(**metrics, trials=trials, object=name)
    entry['materials']=1; entry['textures'] = dict(base_color='Textures/base-color.jpg', metallic_roughness='Textures/metallic-roughness.jpg', normal='Textures/normal.jpg', dimensions=[2048,2048])
    entry['validation_status']='master separated; measured LOD created; export validation pending'
(BATCH/'manifest.json').write_text(json.dumps(manifest,indent=2))
bpy.data.libraries.write(str(BATCH/'Meshy-Science-Masters.blend'), {scene,bpy.data.scenes['Meshy Science Source Inspection']}, path_remap='RELATIVE',fake_user=True)
print(json.dumps([{ 'id':a['id'], 'master':a['triangles'], 'lod1':a['lod1']['triangles'], 'max_error':a['lod1'].get('sampled_max_surface_error_m')} for a in manifest['assets']],indent=2))
