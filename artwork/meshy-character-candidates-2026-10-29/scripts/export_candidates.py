"""Export complete static candidates; all source maps and native masters remain.

GLBs embed original maps. FBX is a geometry/material-slot fallback with explicit
extracted textures for a future URP material setup; no Unity asset import here.
"""
import bpy,json,struct
import numpy as np
from pathlib import Path
BATCH=Path(__file__).resolve().parents[1]
for batch in ['heads','outfits']:
    folder=BATCH/batch;manifest=json.loads((folder/'manifest.json').read_text());scene=bpy.data.scenes[manifest['study_scene']];bpy.context.window.scene=scene
    for directory in ['exports','textures']: (folder/directory).mkdir(exist_ok=True)
    material=bpy.data.objects[manifest['assets'][0]['study_object']].data.materials[0]
    source_scene=bpy.data.scenes[manifest['source_scene']]
    nodes=material.node_tree.nodes;images={n.name:n.image for n in nodes if n.type=='TEX_IMAGE' and n.image}
    assert len(images)==3
    mapping=[('Image Texture','base-color.jpg'),('Image Texture.001','metallic-roughness.jpg'),('Image Texture.002','normal.jpg')]
    for node,filename in mapping:
        image=images[node];assert image.packed_file;(folder/'textures'/filename).write_bytes(bytes(image.packed_file.data))
    packed=images['Image Texture.001'];pixels=np.empty(len(packed.pixels),np.float32);packed.pixels.foreach_get(pixels);pixels=pixels.reshape((-1,4))
    output=np.zeros_like(pixels);output[:,0]=pixels[:,2];output[:,3]=1-pixels[:,1]
    mask=bpy.data.images.new('Candidate metallic-smoothness temporary',width=packed.size[0],height=packed.size[1],alpha=True,is_data=True)
    try:
        mask.pixels.foreach_set(output.ravel());mask.filepath_raw=str(folder/'textures/metallic-smoothness.png');mask.file_format='PNG';mask.save()
    finally:bpy.data.images.remove(mask)
    source_bytes=(folder/manifest['source']).read_bytes();json_size=struct.unpack_from('<I',source_bytes,12)[0];source_gltf=json.loads(source_bytes[20:20+json_size])
    manifest['source_gltf_materials']=source_gltf.get('materials',[])
    manifest['textures']={filename:'textures/'+filename for _,filename in mapping};manifest['textures']['metallic-smoothness.png']='textures/metallic-smoothness.png'
    for entry in manifest['assets']:
        obj=bpy.data.objects[entry['study_object']];obj.hide_set(False);bpy.ops.object.select_all(action='DESELECT');obj.select_set(True);bpy.context.view_layer.objects.active=obj
        bpy.ops.export_scene.gltf(filepath=str(folder/entry['glb']),export_format='GLB',use_selection=True,use_active_scene=True,
            export_yup=True,export_texcoords=True,export_normals=True,export_materials='EXPORT',export_animations=False,export_skins=False)
        bpy.ops.export_scene.fbx(filepath=str(folder/entry['fbx']),use_selection=True,object_types={'MESH'},apply_unit_scale=True,
            apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,axis_forward='-Z',axis_up='Y',use_mesh_modifiers=True,
            mesh_smooth_type='OFF',add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
        entry['validation_status']='Individual GLB/FBX exported; clean reimport pending'
    (folder/'manifest.json').write_text(json.dumps(manifest,indent=2))
    print(batch+': exported nine GLBs, nine FBXs and original three maps plus derived Unity mask')
