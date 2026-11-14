"""Clean-scene roundtrip of every GLB and FBX; no export-only success claims."""
import bpy
import json
from pathlib import Path
import numpy as np
from mathutils import Vector

BATCH=Path(__file__).resolve().parents[1];ROOT=BATCH.parents[1]
manifest=json.loads((BATCH/'manifest.json').read_text())
original_scene=bpy.context.window.scene
reports=[]
for entry in manifest['assets']:
    asset_report=dict(id=entry['id'],formats=[])
    for kind,path,triangles in [('glb',BATCH/entry['glb'],entry['triangles']),
                                ('fbx_LOD0',ROOT/entry['fbx']['LOD0'],entry['triangles']),
                                ('fbx_LOD1',ROOT/entry['fbx']['LOD1'],entry['lod1']['triangles'])]:
        before={name:set(getattr(bpy.data,name)) for name in ['objects','meshes','materials','images','collections']}
        scene=bpy.data.scenes.new('Temporary Furniture Roundtrip');bpy.context.window.scene=scene
        try:
            if kind=='glb':bpy.ops.import_scene.gltf(filepath=str(path))
            else:bpy.ops.import_scene.fbx(filepath=str(path),use_anim=False)
            objects=[o for o in scene.objects if o.type=='MESH']
            assert len(objects)==1, f'{entry["id"]} {kind}: neighbor/unrelated meshes present'
            assert all(o.type=='MESH' for o in scene.objects), 'Unexpected exported cameras/lights'
            obj=objects[0];mesh=obj.data;mesh.calc_loop_triangles()
            assert len(mesh.loop_triangles)==triangles, f'Triangle conservation failed in {kind}'
            assert len(mesh.uv_layers)==1 and all(len(p.vertices)==3 for p in mesh.polygons)
            points=np.array([obj.matrix_world@v.co for v in mesh.vertices]);minimum=points.min(axis=0);maximum=points.max(axis=0)
            expected=np.array(entry['dimensions_blender'])
            tolerance=.00002 if kind!='fbx_LOD1' else .03
            assert np.max(abs(maximum-minimum-expected))<tolerance, f'{kind} dimensions/orientation changed'
            assert abs(minimum[2])<tolerance and abs((minimum[0]+maximum[0])/2)<tolerance and abs((minimum[1]+maximum[1])/2)<tolerance, 'Bottom-center origin changed'
            assert np.isfinite(points).all() and len(mesh.materials)>=1
            images={n.image for m in mesh.materials if m and m.use_nodes for n in m.node_tree.nodes if n.type=='TEX_IMAGE' and n.image}
            if kind=='glb':
                assert len(images)==3, 'GLB texture loss'
                assert all(tuple(i.size)==(2048,2048) and i.packed_file for i in images)
            uv=np.empty(len(mesh.uv_layers.active.data)*2,np.float32);mesh.uv_layers.active.data.foreach_get('uv',uv)
            assert np.isfinite(uv).all()
            asset_report['formats'].append(dict(format=kind,triangles=triangles,meshes=1,dimensions_blender=(maximum-minimum).tolist(),minimum=minimum.tolist(),uv_layers=1,texture_count=len(images),status='passed'))
        finally:
            bpy.context.window.scene=original_scene
            for obj in list(set(bpy.data.objects)-before['objects']):bpy.data.objects.remove(obj,do_unlink=True)
            bpy.data.scenes.remove(scene)
            for name in ['meshes','materials','images','collections']:
                for data in list(set(getattr(bpy.data,name))-before[name]):
                    if data.users==0:getattr(bpy.data,name).remove(data)
    entry['validation_status']='Blender clean GLB/FBX roundtrip passed; Unity validation pending'
    reports.append(asset_report)
report=dict(assets=reports,checks_passed=len(reports)*3,failures=0)
(BATCH/'blender-validation.json').write_text(json.dumps(report,indent=2))
(BATCH/'manifest.json').write_text(json.dumps(manifest,indent=2))
(ROOT/'unity/OrionisRoomArtLab/Assets/RoomArtLab/Art/MeshyFurniture/Data/manifest.json').write_text(json.dumps(manifest,indent=2))
print(f'Clean-scene validation passed: {len(reports)} GLBs and {len(reports)*2} FBXs; exact triangle conservation and bottom-center pivots.')
