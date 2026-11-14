"""Export selected complete assets, preserving masters and embedded GLB maps.

Set ASSET_IDS in the exec namespace to export a subset; omitted means all nine.
FBX is the existing-package Unity fallback. Unity materials are built explicitly.
"""
import bpy
import json
from pathlib import Path
import numpy as np
from mathutils import Matrix

BATCH = Path(__file__).resolve().parents[1]
ROOT = BATCH.parents[1]
UNITY = ROOT/'unity/OrionisRoomArtLab/Assets/RoomArtLab/Art/MeshyScience'
manifest = json.loads((BATCH/'manifest.json').read_text())
scene = bpy.data.scenes['Meshy Science Masters']; bpy.context.window.scene=scene
for folder in [BATCH/'exports', UNITY/'Models', UNITY/'Textures', UNITY/'Data']:
    folder.mkdir(parents=True,exist_ok=True)
nodes=bpy.data.objects[manifest['assets'][0]['id']].data.materials[0].node_tree.nodes
principled=next(n for n in nodes if n.type=='BSDF_PRINCIPLED')
base=principled.inputs['Base Color'].links[0].from_node.image
normal_node=principled.inputs['Normal'].links[0].from_node
normal=normal_node.inputs['Color'].links[0].from_node.image
rough_node=principled.inputs['Roughness'].links[0].from_node
packed_node=next(n for n in nodes if n.type=='TEX_IMAGE' and n.image not in [base,normal])
packed=packed_node.image
source_images={'packed':packed}
for image,filename in [(base,'base-color.jpg'),(packed,'metallic-roughness.jpg'),(normal,'normal.jpg')]:
    assert image.packed_file
    for directory in [UNITY/'Textures',BATCH/'textures']: (directory/filename).write_bytes(bytes(image.packed_file.data))
# glTF G=roughness/B=metallic -> URP metallic R / smoothness A.
# Red is deliberately not used as occlusion: source authored no occlusion map.
packed=source_images['packed']; pixels=np.empty(len(packed.pixels),np.float32);packed.pixels.foreach_get(pixels)
pixels=pixels.reshape((-1,4)); output=np.zeros_like(pixels);output[:,0]=pixels[:,2];output[:,3]=1-pixels[:,1]
mask=bpy.data.images.new('Meshy_Unity_MetallicSmoothness',width=packed.size[0],height=packed.size[1],alpha=True,is_data=True)
mask.pixels.foreach_set(output.ravel());mask.filepath_raw=str(UNITY/'Textures/metallic-smoothness.png');mask.file_format='PNG';mask.save()
bpy.data.images.remove(mask)
requested=globals().get('ASSET_IDS',[a['id'] for a in manifest['assets']])
for entry in manifest['assets']:
    if entry['id'] not in requested:continue
    master=bpy.data.objects[entry['id']]
    bpy.ops.object.select_all(action='DESELECT')
    prior=master.matrix_world.copy();master.matrix_world=Matrix.Identity(4);master.hide_set(False);master.select_set(True)
    bpy.context.view_layer.objects.active=master
    try:
        path=BATCH/entry['glb']
        bpy.ops.export_scene.gltf(filepath=str(path),export_format='GLB',use_selection=True,use_active_scene=True,
            export_yup=True,export_texcoords=True,export_normals=True,export_materials='EXPORT',export_animations=False)
    finally:
        master.matrix_world=prior;master.select_set(False)
    entry['fbx']={}
    for quality,obj in [('LOD0',master),('LOD1',bpy.data.objects[entry['id']+'__LOD1'])]:
        bpy.ops.object.select_all(action='DESELECT')
        prior=obj.matrix_world.copy();hidden=obj.hide_get();render_hidden=obj.hide_render
        obj.hide_set(False);obj.hide_render=False;obj.matrix_world=Matrix.Identity(4);obj.select_set(True);bpy.context.view_layer.objects.active=obj
        destination=UNITY/'Models'/(entry['id']+'__'+quality+'.fbx')
        try:
            bpy.ops.export_scene.fbx(filepath=str(destination),use_selection=True,object_types={'MESH'},
                apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,
                axis_forward='-Z',axis_up='Y',use_mesh_modifiers=True,mesh_smooth_type='OFF',
                add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
        finally:
            obj.matrix_world=prior;obj.hide_set(hidden);obj.hide_render=render_hidden;obj.select_set(False)
        entry['fbx'][quality]=str(destination.relative_to(ROOT)).replace('\\','/')
    entry['validation_status']='GLB and FBX exported; clean reimport validation pending'
    print(entry['id'],'GLB plus LOD0/LOD1 FBX exported')
(BATCH/'manifest.json').write_text(json.dumps(manifest,indent=2))
(UNITY/'Data/manifest.json').write_text(json.dumps(manifest,indent=2))
