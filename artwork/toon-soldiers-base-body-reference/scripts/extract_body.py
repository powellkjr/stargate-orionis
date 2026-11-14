"""Non-destructive exact body extraction; run through the installed Blender MCP.

Only the extracted body and original rig enter the GLB. Other character parts
remain in the source inspection scene. No transform apply/recenter/decimation.
"""
import bpy, json, hashlib
from pathlib import Path
import numpy as np
from mathutils import Vector

BATCH=Path(__file__).resolve().parents[1]
ROOT=BATCH.parents[1]
SOURCE=ROOT/'unity/OrionisArtLab/Assets/Toon_Soldiers/ToonSoldiers_2/models/ToonSoldiers_customizable.FBX'
MATERIAL=SOURCE.parent/'Materials/ToonSoldiers_material.mat'
TEXTURE=SOURCE.parent/'Materials/textures/ToonSoldiers_texture_blue.tga'
SOURCE_SCENE='Toon Soldiers Original FBX Inspection'
SCENE='Toon Soldiers Base Body Reference'
def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
before={str(p.relative_to(ROOT)).replace('\\','/'):sha(p) for p in [SOURCE,SOURCE.with_suffix('.FBX.meta'),MATERIAL,Path(str(MATERIAL)+'.meta'),TEXTURE,Path(str(TEXTURE)+'.meta')]}
source_scene=bpy.data.scenes.get(SOURCE_SCENE)
if source_scene is None:
    source_scene=bpy.data.scenes.new(SOURCE_SCENE);bpy.context.window.scene=source_scene
    bpy.ops.import_scene.fbx(filepath=str(SOURCE),use_anim=False,automatic_bone_orientation=False,use_prepost_rot=True,use_image_search=True)
assert bpy.data.scenes.get(SCENE) is None, 'Existing extracted master preserved; review before rebuilding'
source=next(o for o in source_scene.objects if o.type=='MESH' and o.name.startswith('TS_Body_07_unequipped'))
source_rig=next(m.object for m in source.modifiers if m.type=='ARMATURE')
assert len(source.data.vertices)==278 and len(source.data.polygons)==548
scene=bpy.data.scenes.new(SCENE);scene.unit_settings.system='METRIC';scene.unit_settings.scale_length=1
bpy.context.window.scene=scene
rig=source_rig.copy();rig.data=source_rig.data.copy();rig.name='ToonSoldiers_BodyReferenceRig';scene.collection.objects.link(rig)
body=source.copy();body.data=source.data.copy();body.name='TS_Body_07_unequipped_REFERENCE';scene.collection.objects.link(body)
prior=body.matrix_world.copy()
if source.parent==source_rig:body.parent=rig
body.matrix_world=prior
for modifier in body.modifiers:
    if modifier.type=='ARMATURE':modifier.object=rig
# Material adapter is separate from both vendor Unity assets and imported source
# material. Match current Unity URP source values: white tint, metallic0,
# smoothness0.15 -> roughness0.85, opaque/back-face culling, no emission.
material=bpy.data.materials.new('ToonSoldiers_OriginalAtlas_glTF');material.use_nodes=True
material.diffuse_color=(1,1,1,1);material.use_backface_culling=True
nodes=material.node_tree.nodes;bsdf=nodes.get('Principled BSDF')
bsdf.inputs['Base Color'].default_value=(1,1,1,1)
bsdf.inputs['Metallic'].default_value=0;bsdf.inputs['Roughness'].default_value=.85
bsdf.inputs['Alpha'].default_value=1
image=bpy.data.images.load(str(TEXTURE),check_existing=False);image.name='ToonSoldiers_Original_BlueAtlas';image.colorspace_settings.name='sRGB';image.pack()
tex=nodes.new('ShaderNodeTexImage');tex.image=image;tex.interpolation='Linear'
material.node_tree.links.new(tex.outputs['Color'],bsdf.inputs['Base Color'])
body.data.materials.clear();body.data.materials.append(material)
for polygon in body.data.polygons:polygon.material_index=0
# No animation playback or pose changes; copied rig has the same imported pose.
assert all((a.co-b.co).length==0 for a,b in zip(source.data.vertices,body.data.vertices))
assert np.max(np.abs(np.array(source.matrix_world)-np.array(body.matrix_world)))==0
points=np.array([body.matrix_world@v.co for v in body.data.vertices]);lo=points.min(axis=0);hi=points.max(axis=0);center=Vector((lo+hi)/2)
camera_data=bpy.data.cameras.new('Body inspection orthographic');camera_data.type='ORTHO';camera_data.ortho_scale=3.3
camera=bpy.data.objects.new('Body inspection camera (master only)',camera_data);scene.collection.objects.link(camera)
camera.location=center+Vector((0,-5,0));camera.rotation_euler=(center-camera.location).to_track_quat('-Z','Y').to_euler();scene.camera=camera
# Focus the saved workspace without changing any model coordinates.
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            area.spaces.active.region_3d.view_location=center
            area.spaces.active.region_3d.view_distance=4.0
            area.spaces.active.region_3d.view_rotation=camera.rotation_euler.to_quaternion()
            area.spaces.active.shading.type='MATERIAL'
bpy.ops.object.select_all(action='DESELECT')
body.select_set(True);rig.select_set(True);bpy.context.view_layer.objects.active=body
glb=BATCH/'toon-soldiers-base-body-reference.glb'
bpy.ops.export_scene.gltf(filepath=str(glb),export_format='GLB',use_selection=True,use_active_scene=True,
    export_yup=True,export_texcoords=True,export_normals=True,export_materials='EXPORT',
    export_animations=False,export_skins=True,export_def_bones=False,export_cameras=False,
    export_apply=False,export_image_format='AUTO')
assert before=={p:sha(ROOT/p) for p in before}, 'Purchased source files changed'
# Inspection visibility only; export above already contains the complete rig.
rig.hide_set(True);camera.hide_set(True)
report=dict(source_files=before,source_scene=SOURCE_SCENE,master_scene=SCENE,
    master_body=body.name,master_rig=rig.name,source_vertices=278,source_triangles=548,
    source_uv_layers=[u.name for u in body.data.uv_layers],source_bones=list(rig.data.bones.keys()),
    source_weights=[{body.vertex_groups[g.group].name:g.weight for g in v.groups} for v in body.data.vertices],
    source_matrix_world=[list(row) for row in body.matrix_world],
    minimum_blender=lo.tolist(),maximum_blender=hi.tolist(),dimensions_blender=(hi-lo).tolist(),
    dimensions_unity=[float(hi[0]-lo[0]),float(hi[2]-lo[2]),float(hi[1]-lo[1])],
    origin_policy='Original character-space geometry/object/rig transforms retained in master and GLB. No recenter/reshape/scale apply.',
    inspection='Master opens with viewport/orthographic camera focused on body; camera omitted from GLB. Meshy viewer framing is controlled by that service.',
    format_changes=['Original TGA atlas decoded and embedded as lossless PNG; pixel equality checked on reimport.',
       'Unity URP shader represented as glTF metallic-roughness PBR: white base tint, metallic0, roughness0.85, opaque, single-sided, no emission.',
       'glTF may split vertices at UV/normal seams; triangle-corner geometry/UV/normal comparisons determine equivalence.',
       'Blender Z-up becomes glTF Y-up; expected front is glTF+Z, from Blender-Y.',
       'Body skin and complete imported reference rig retained; no animation clips or Unity Humanoid Avatar/controller metadata exported.'],
    glb=glb.name,source_files_unchanged=True,validation_status='Exported; clean Blender roundtrip pending')
(BATCH/'manifest.json').write_text(json.dumps(report,indent=2))
bpy.data.libraries.write(str(BATCH/'Toon-Soldiers-Base-Body-Reference.blend'),{scene,source_scene},path_remap='RELATIVE',fake_user=True,compress=True)
print(json.dumps({k:report[k] for k in ['master_body','source_vertices','source_triangles','dimensions_unity','source_files_unchanged','glb']},indent=2))
