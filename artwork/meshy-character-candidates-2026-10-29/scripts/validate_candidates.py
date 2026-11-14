"""Validate 36 clean candidate reimports plus original/source-master conservation."""
import bpy,json,hashlib,itertools
from pathlib import Path
import numpy as np
from mathutils import Vector
from mathutils.kdtree import KDTree
BATCH=Path(__file__).resolve().parents[1];ROOT=BATCH.parents[1]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def geometry(obj):
    mesh=obj.data;mesh.calc_loop_triangles()
    uv=mesh.uv_layers.active
    return [dict(points=np.array([obj.matrix_world@mesh.vertices[i].co for i in t.vertices]),uv=np.array([uv.data[i].uv[:] for i in t.loops])) for t in mesh.loop_triangles]
for batch in ['heads','outfits']:
    folder=BATCH/batch;manifest=json.loads((folder/'manifest.json').read_text());prior=bpy.context.window.scene;reports=[]
    for entry in manifest['assets']:
        native=bpy.data.objects[entry['native_object']];study=bpy.data.objects[entry['study_object']]
        assert native.data==study.data, 'Study must share untouched native geometry'
        original=geometry(study);tree=KDTree(len(original))
        for i,t in enumerate(original):tree.insert(Vector(t['points'].mean(axis=0)),i)
        tree.balance()
        for kind in ['glb','fbx']:
            before={n:set(getattr(bpy.data,n)) for n in ['objects','meshes','materials','images','collections']}
            scene=bpy.data.scenes.new('Temporary candidate roundtrip');bpy.context.window.scene=scene
            try:
                if kind=='glb':bpy.ops.import_scene.gltf(filepath=str(folder/entry[kind]))
                else:bpy.ops.import_scene.fbx(filepath=str(folder/entry[kind]),use_anim=False)
                objects=[o for o in scene.objects if o.type=='MESH'];assert len(objects)==1
                assert all(o.type=='MESH' for o in scene.objects), 'Unexpected rig/camera/neighbor'
                obj=objects[0];mesh=obj.data;mesh.calc_loop_triangles();assert len(mesh.loop_triangles)==entry['triangles']
                assert len(mesh.uv_layers)==1
                points=np.array([obj.matrix_world@v.co for v in mesh.vertices]);lo=points.min(axis=0);hi=points.max(axis=0)
                assert np.max(abs(lo-np.array(entry['study_minimum_blender'])))<1e-5
                assert np.max(abs(hi-np.array(entry['study_maximum_blender'])))<1e-5
                error=uv_error=0.;matched=set()
                for triangle in geometry(obj):
                    _,index,_=tree.find(Vector(triangle['points'].mean(axis=0)));matched.add(index);source=original[index]
                    order=min(itertools.permutations(range(3)),key=lambda p:np.max(abs(triangle['points']-source['points'][list(p)])))
                    error=max(error,float(np.max(abs(triangle['points']-source['points'][list(order)]))))
                    uv_error=max(uv_error,float(np.max(abs(triangle['uv']-source['uv'][list(order)]))))
                assert len(matched)==entry['triangles'], 'Missing/duplicated triangle'
                assert error<1e-5 and uv_error<1e-6, (entry['id'],kind,error,uv_error)
                images={n.image for m in mesh.materials if m and m.use_nodes for n in m.node_tree.nodes if n.type=='TEX_IMAGE' and n.image}
                if kind=='glb':assert len(images)==3 and all(tuple(i.size)==(2048,2048) and i.packed_file for i in images)
                reports.append(dict(id=entry['id'],format=kind,passed=True,triangles=entry['triangles'],max_position_error_m=error,max_triangle_corner_uv_error=uv_error,embedded_textures=len(images)))
            finally:
                bpy.context.window.scene=prior
                for obj in set(bpy.data.objects)-before['objects']:bpy.data.objects.remove(obj,do_unlink=True)
                bpy.data.scenes.remove(scene)
                for name in ['meshes','materials','images','collections']:
                    for item in set(getattr(bpy.data,name))-before[name]:
                        if item.users==0:getattr(bpy.data,name).remove(item)
        entry['validation_status']='Clean GLB/FBX reimports passed triangle geometry, UV, bounds/orientation and embedded-map checks'
    assert sum(a['triangles'] for a in manifest['assets'])==manifest['source_triangles']
    assert sum(a['vertices'] for a in manifest['assets'])==manifest['source_vertices']
    source=folder/manifest['source'];downloads=Path('C:/Users/Powel/Downloads')/source.name
    assert sha(source)==sha(downloads)==manifest['source_sha256']
    report=dict(passed=True,checks_passed=len(reports),failures=0,source_files_unchanged=True,native_vertex_triangle_conservation=True,assets=reports)
    (folder/'validation.json').write_text(json.dumps(report,indent=2));(folder/'manifest.json').write_text(json.dumps(manifest,indent=2))
    print(batch+': eighteen reimports passed; source byte-identical and all native vertices/triangles retained')
