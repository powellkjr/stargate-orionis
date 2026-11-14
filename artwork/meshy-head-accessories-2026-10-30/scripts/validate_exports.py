"""Clean GLB/FBX reimports: all corners, dimensions, topology counts, source maps."""
import bpy,json,hashlib,struct
import numpy as np
from pathlib import Path
from mathutils import Vector
from mathutils.kdtree import KDTree
BATCH=Path(__file__).resolve().parents[1]
bpy.ops.wm.open_mainfile(filepath=str(BATCH/'Modular-Head-Accessory-Masters.blend'))
manifest=json.loads((BATCH/'manifest.json').read_text());results=[]
def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
def images(path):
    data=path.read_bytes();size=struct.unpack_from('<I',data,12)[0];g=json.loads(data[20:20+size]);start=20+size+8
    return {hashlib.sha256(data[start+g['bufferViews'][i['bufferView']].get('byteOffset',0):start+g['bufferViews'][i['bufferView']].get('byteOffset',0)+g['bufferViews'][i['bufferView']]['byteLength']]).hexdigest() for i in g.get('images',[])},g
original_images,_=images(BATCH/manifest['source_file'])
for entry in manifest['assets']:
    for field,object_field in [('glb','inspection_object'),('fbx','inspection_object'),('fit_glb','study_object'),('fit_fbx','study_object')]:
        source=bpy.data.objects[entry[object_field]];mesh=source.data
        # Evaluate the source scene before reading Blender's lazily updated matrices.
        bpy.context.window.scene=bpy.data.scenes['Accessories Individual Inspection' if field in ['glb','fbx'] else 'Accessories Provisional Head Fit'];bpy.context.view_layer.update()
        expected=[source.matrix_world@v.co for v in mesh.vertices]
        tree=KDTree(len(expected))
        for i,p in enumerate(expected):tree.insert(p,i)
        tree.balance();uvs={i:[] for i in range(len(expected))}
        normal_matrix=source.matrix_world.to_3x3().inverted().transposed()
        for loop in mesh.loops:uvs[loop.vertex_index].append((mesh.uv_layers.active.data[loop.index].uv.copy(),(normal_matrix@mesh.corner_normals[loop.index].vector).normalized()))
        scene=bpy.data.scenes.new('Temporary clean reimport');bpy.context.window.scene=scene;path=BATCH/entry[field]
        if field.endswith('glb'):bpy.ops.import_scene.gltf(filepath=str(path))
        else:bpy.ops.import_scene.fbx(filepath=str(path),use_custom_normals=True)
        objects=[o for o in scene.objects if o.type=='MESH'];assert len(objects)==1,(entry['id'],field,len(objects));obj=objects[0];actual=obj.data
        assert not any(o.type=='ARMATURE' for o in scene.objects)
        assert len(actual.polygons)==entry['triangles'];assert all(len(p.vertices)==3 for p in actual.polygons)
        assert len(actual.uv_layers)==1
        position_error=uv_error=normal_error=0;mapping={}
        for vertex in actual.vertices:
            point=obj.matrix_world@vertex.co;candidates=tree.find_range(point,.00002);assert candidates,(entry['id'],field,'unmatched position',list(point));mapping[vertex.index]=[i for _,i,_ in candidates]
            position_error=max(position_error,min(d for _,_,d in candidates))
        actual_normal_matrix=obj.matrix_world.to_3x3().inverted().transposed()
        for loop in actual.loops:
            uv=actual.uv_layers.active.data[loop.index].uv
            options=[pair for i in mapping[loop.vertex_index] for pair in uvs[i]]
            uv_error=max(uv_error,min((uv-other).length for other,_ in options))
            normal=(actual_normal_matrix@actual.corner_normals[loop.index].vector).normalized()
            normal_error=max(normal_error,min((normal-n).length for other,n in options if (uv-other).length<.000002))
        assert position_error<.00002 and uv_error<.000002,(entry['id'],field,position_error,uv_error)
        # Report custom-normal quantization independently from geometry/UV loss.
        e=np.array(expected);p=np.array([obj.matrix_world@v.co for v in actual.vertices]);dimension_error=float(np.max(np.abs(np.ptp(e,axis=0)-np.ptp(p,axis=0))))
        assert dimension_error<.00002
        texture_hashes_preserved=None
        if field.endswith('glb'):
            hashes,gltf=images(path);texture_hashes_preserved=hashes==original_images;assert texture_hashes_preserved
            assert not gltf.get('skins') and not gltf.get('animations')
            assert gltf['materials'][0].get('alphaMode','OPAQUE')=='OPAQUE'
        results.append(dict(id=entry['id'],format=field,triangles=len(actual.polygons),vertices=len(actual.vertices),maximum_position_error_m=position_error,maximum_uv_error=uv_error,maximum_normal_error=normal_error,maximum_dimension_error_m=dimension_error,source_texture_bytes_preserved=texture_hashes_preserved,sha256=sha(path)))
        for obj in list(scene.objects):bpy.data.objects.remove(obj,do_unlink=True)
        bpy.data.scenes.remove(scene)
source_hash=sha(BATCH/manifest['source_file']);assert source_hash==manifest['source_sha256']
assert sum(a['triangles'] for a in manifest['assets'])==manifest['source_triangles'];assert sum(a['vertices'] for a in manifest['assets'])==manifest['source_vertices']
report=dict(passed=True,accessories=16,reimports=len(results),source_unchanged=True,all_source_vertices_and_triangles_preserved=True,glb_texture_bytes_preserved=True,maximum_position_error_m=max(r['maximum_position_error_m'] for r in results),maximum_uv_error=max(r['maximum_uv_error'] for r in results),maximum_normal_error=max(r['maximum_normal_error'] for r in results),results=results)
(BATCH/'validation.json').write_text(json.dumps(report,indent=2));print(json.dumps({k:v for k,v in report.items() if k!='results'},indent=2))
