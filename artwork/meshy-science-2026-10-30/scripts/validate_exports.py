"""Four representative clean GLB roundtrips; all-source triangle accounting."""
import bpy,json,hashlib
import numpy as np
from pathlib import Path
from mathutils.kdtree import KDTree
B=Path(__file__).resolve().parents[1]
bpy.ops.wm.open_mainfile(filepath=str(B/'Meshy-Science-Masters.blend'))
m=json.loads((B/'manifest.json').read_text());reports=[]
assert len(m['assets'])==16 and sum(e.get('source_triangles_before_cleanup',e['triangles']) for e in m['assets'])+m['original_removed_triangles']==m['source_triangles']
assert hashlib.sha256((B/m['source']).read_bytes()).hexdigest()==m['source_sha256']
for i in [0,5,10,15]:
    e=m['assets'][i];expected=bpy.data.objects[e['id']];scene=bpy.data.scenes.new('Roundtrip '+e['id']);bpy.context.window.scene=scene
    bpy.ops.import_scene.gltf(filepath=str(B/e['glb']));actual=next(o for o in scene.objects if o.type=='MESH');actual.data.calc_loop_triangles();bpy.context.view_layer.update()
    assert len(actual.data.loop_triangles)==e['triangles']
    tree=KDTree(len(expected.data.vertices));uvs={}
    for v in expected.data.vertices:tree.insert(v.co,v.index)
    tree.balance()
    for loop in expected.data.loops:uvs.setdefault(loop.vertex_index,[]).append(np.array(expected.data.uv_layers.active.data[loop.index].uv))
    err=max(tree.find(actual.matrix_world@v.co)[2] for v in actual.data.vertices);assert err<2e-5,err
    uv_error=0
    for loop in actual.data.loops:
        point=actual.matrix_world@actual.data.vertices[loop.vertex_index].co;uv=np.array(actual.data.uv_layers.active.data[loop.index].uv)
        candidates=[value for _,vi,dist in tree.find_range(point,2e-5) for value in uvs[vi]]
        assert candidates
        uv_error=max(uv_error,min(float(np.max(np.abs(uv-value))) for value in candidates))
    assert uv_error<2e-5
    assert len(actual.data.materials)==1
    images=[n.image for n in actual.data.materials[0].node_tree.nodes if n.type=='TEX_IMAGE']
    assert len(images)==3 and all(image.packed_file for image in images)
    points=np.array([actual.matrix_world@v.co for v in actual.data.vertices]);assert abs(points[:,2].min())<2e-5
    assert np.max(abs(np.ptp(points,0)-e['dimensions_blender']))<2e-5
    reports.append(dict(id=e['id'],passed=True,triangles=e['triangles'],max_position_error_m=err,max_uv_error=uv_error,embedded_images=len(images),dimensions_blender=np.ptp(points,0).tolist()))
(B/'roundtrip-validation.json').write_text(json.dumps(dict(passed=True,representative_count=4,assets=reports,source_triangle_accounting=True,unchanged_source_sha256=m['source_sha256']),indent=2))
print('Four clean GLB roundtrips passed: geometry, UVs, embedded materials, scale, pivot and orientation.')
