"""Clean-scene roundtrip: geometry, UVs, normals, skin, rig, atlas and orientation."""
import bpy, json, hashlib, struct, itertools
from pathlib import Path
import numpy as np
from mathutils import Vector
from mathutils.kdtree import KDTree
BATCH=Path(__file__).resolve().parents[1];ROOT=BATCH.parents[1]
manifest=json.loads((BATCH/'manifest.json').read_text())
master_scene=bpy.data.scenes[manifest['master_scene']]
master=bpy.data.objects[manifest['master_body']];master_rig=bpy.data.objects[manifest['master_rig']]
blob=(BATCH/manifest['glb']).read_bytes();length=struct.unpack_from('<I',blob,12)[0];gltf=json.loads(blob[20:20+length])
assert len(gltf['meshes'])==1 and len(gltf['meshes'][0]['primitives'])==1
assert len(gltf.get('skins',[]))==1 and not gltf.get('animations') and not gltf.get('cameras')
assert len(gltf['images'])==1 and gltf['images'][0]['mimeType']=='image/png' and 'bufferView' in gltf['images'][0]
assert gltf['materials'][0].get('alphaMode','OPAQUE')=='OPAQUE'
assert gltf['materials'][0].get('doubleSided',False)==False
assert gltf['materials'][0]['pbrMetallicRoughness']['metallicFactor']==0
assert abs(gltf['materials'][0]['pbrMetallicRoughness']['roughnessFactor']-.85)<1e-6
prior=bpy.context.window.scene
before={n:set(getattr(bpy.data,n)) for n in ['objects','meshes','materials','images','collections','armatures']}
scene=bpy.data.scenes.new('Temporary Toon Body GLB Validation');bpy.context.window.scene=scene
def corners(obj):
    mesh=obj.data;mesh.calc_loop_triangles();normal_matrix=obj.matrix_world.to_3x3().inverted().transposed()
    uv=mesh.uv_layers.active
    return [dict(points=np.array([obj.matrix_world@mesh.vertices[i].co for i in tri.vertices]),
                 uv=np.array([uv.data[i].uv[:] for i in tri.loops]),
                 normals=np.array([(normal_matrix@mesh.corner_normals[i].vector).normalized() for i in tri.loops]),
                 vertex_indices=list(tri.vertices)) for tri in mesh.loop_triangles]
def evaluated_points(obj):
    evaluated=obj.evaluated_get(bpy.context.evaluated_depsgraph_get());mesh=evaluated.to_mesh()
    try:return np.array([evaluated.matrix_world@v.co for v in mesh.vertices])
    finally:evaluated.to_mesh_clear()
try:
    bpy.ops.import_scene.gltf(filepath=str(BATCH/manifest['glb']))
    rigs=[o for o in scene.objects if o.type=='ARMATURE']
    helpers={p.custom_shape for r in rigs for p in r.pose.bones if p.custom_shape}
    meshes=[o for o in scene.objects if o.type=='MESH' and o not in helpers]
    assert len(meshes)==1 and len(rigs)==1, 'Unexpected mesh/rig result: '+repr([(o.name,o.type) for o in scene.objects])
    imported=meshes[0];rig=rigs[0]
    a=corners(master);b=corners(imported);assert len(a)==len(b)==548
    tree=KDTree(len(b))
    for i,t in enumerate(b):tree.insert(Vector(t['points'].mean(axis=0)),i)
    tree.balance();matches=set();position_error=uv_error=normal_error=weight_error=0
    for original in a:
        _,index,distance=tree.find(Vector(original['points'].mean(axis=0)));assert index not in matches;matches.add(index)
        other=b[index]
        order=min(itertools.permutations(range(3)),key=lambda p:np.max(np.abs(original['points']-other['points'][list(p)])))
        position_error=max(position_error,float(np.max(np.abs(original['points']-other['points'][list(order)]))))
        uv_error=max(uv_error,float(np.max(np.abs(original['uv']-other['uv'][list(order)]))))
        normal_error=max(normal_error,float(np.max(np.abs(original['normals']-other['normals'][list(order)]))))
        for original_index,new_corner in enumerate(order):
            sv=master.data.vertices[original['vertex_indices'][original_index]];dv=imported.data.vertices[other['vertex_indices'][new_corner]]
            sw={master.vertex_groups[g.group].name:g.weight for g in sv.groups if g.weight>1e-7}
            dw={imported.vertex_groups[g.group].name:g.weight for g in dv.groups if g.weight>1e-7}
            assert set(sw)==set(dw), 'Body bone weight mapping changed'
            weight_error=max(weight_error,max(abs(sw[k]-dw[k]) for k in sw))
    # Blender reconstructs split normals with small numeric differences on the
    # body. Limit component error to2e-4 (well below0.03 degrees angular error).
    assert position_error<1e-5 and uv_error<1e-6 and normal_error<2e-4 and weight_error<1e-5, repr(dict(position=position_error,uv=uv_error,normal=normal_error,weight=weight_error))
    assert set(rig.data.bones.keys())==set(master_rig.data.bones.keys()), 'Skeleton bone names lost'
    bone_error=0
    for original in master_rig.data.bones:
        new=rig.data.bones[original.name]
        assert (original.parent.name if original.parent else None)==(new.parent.name if new.parent else None), 'Skeleton hierarchy changed'
        source_matrix=master_rig.matrix_world@original.matrix_local;new_matrix=rig.matrix_world@new.matrix_local
        bone_error=max(bone_error,float(np.max(np.abs(np.array(source_matrix)-np.array(new_matrix)))))
    assert bone_error<1e-4
    original_texture=next(n.image for n in master.data.materials[0].node_tree.nodes if n.type=='TEX_IMAGE')
    imported_texture=next(n.image for n in imported.data.materials[0].node_tree.nodes if n.type=='TEX_IMAGE')
    assert tuple(original_texture.size)==tuple(imported_texture.size)==(1024,1024)
    source_pixels=np.empty(len(original_texture.pixels),np.float32);original_texture.pixels.foreach_get(source_pixels)
    export_pixels=np.empty(len(imported_texture.pixels),np.float32);imported_texture.pixels.foreach_get(export_pixels)
    pixel_error=float(np.max(abs(source_pixels-export_pixels)));assert pixel_error<=1/255+1e-6
    source_points=evaluated_points(master);new_points=evaluated_points(imported)
    surface_tree=KDTree(len(new_points))
    for i,p in enumerate(new_points):surface_tree.insert(Vector(p),i)
    surface_tree.balance();skin_error=max(surface_tree.find(Vector(p))[2] for p in source_points);assert skin_error<1e-5
    lo=new_points.min(axis=0);hi=new_points.max(axis=0)
    expected=np.array(manifest['dimensions_blender']);assert np.max(abs(hi-lo-expected))<1e-5
    # Companion check_glb.mjs resolves external joint/inverse-bind transforms;
    # importer axis roundtrip alone is not enough to establish glTF orientation.
    node_mesh=next(n for n in gltf['nodes'] if 'mesh' in n)
    report=dict(passed=True,mesh_count=1,triangles=548,source_vertices=len(master.data.vertices),
        reimport_vertices=len(imported.data.vertices),uv_layers=len(imported.data.uv_layers),
        max_character_space_position_error_m=position_error,max_triangle_corner_uv_error=uv_error,
        max_triangle_corner_normal_error=normal_error,max_skin_weight_error=weight_error,
        max_rest_skin_position_error_m=float(skin_error),max_bone_world_matrix_error=bone_error,
        preserved_bone_count=len(rig.data.bones),preserved_bone_names=list(rig.data.bones.keys()),
        bones_affecting_body=sorted({master.vertex_groups[g.group].name for v in master.data.vertices for g in v.groups if g.weight>0}),
        embedded_image_count=1,image_format='PNG',image_dimensions=[1024,1024],max_decoded_texture_channel_error=pixel_error,
        material=dict(metallic=0,roughness=.85,alpha='OPAQUE',double_sided=False),
        dimensions_blender=(hi-lo).tolist(),minimum_blender=lo.tolist(),maximum_blender=hi.tolist(),
        gltf_mesh_node=node_mesh,animations=0,neighbor_meshes=0,
        blender_import_only_bone_display_helpers=[o.name for o in helpers],
        notes=['Vertex count may increase only for glTF UV/normal attribute seams; triangle corners validate shape/UV identity.',
               'Bone endpoints/roll display may differ on importer reconstruction; hierarchy, world rest matrices and deformation are validated.',
               'Imported armature wrapper uses a reference name; original23 bone names and hierarchy are retained, Unity Avatar/controller metadata is not portable.'])
    assert all(hashlib.sha256((ROOT/p).read_bytes()).hexdigest()==h for p,h in manifest['source_files'].items())
    report['source_files_unchanged']=True
    (BATCH/'validation.json').write_text(json.dumps(report,indent=2))
    manifest['validation_status']='Clean Blender GLB reimport passed geometry/UV/normals/skin/rig/texture checks'
    (BATCH/'manifest.json').write_text(json.dumps(manifest,indent=2))
    print(json.dumps({k:report[k] for k in ['passed','mesh_count','triangles','reimport_vertices','preserved_bone_count','max_character_space_position_error_m','max_triangle_corner_uv_error','max_rest_skin_position_error_m','max_decoded_texture_channel_error','source_files_unchanged']},indent=2))
finally:
    bpy.context.window.scene=prior
    for obj in set(bpy.data.objects)-before['objects']:bpy.data.objects.remove(obj,do_unlink=True)
    bpy.data.scenes.remove(scene)
    for name in ['meshes','materials','images','collections','armatures']:
        for item in set(getattr(bpy.data,name))-before[name]:
            if item.users==0:getattr(bpy.data,name).remove(item)
