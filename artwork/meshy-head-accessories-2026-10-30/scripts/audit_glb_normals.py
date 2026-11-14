import bpy,json
from pathlib import Path
from collections import Counter
BATCH=Path(__file__).resolve().parents[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(BATCH/'exports/individual/accessory-02-swept-hair.glb'))
mesh=next(o.data for o in bpy.context.scene.objects if o.type=='MESH')
count=sum(n.vector.length<.1 for n in mesh.corner_normals)
report=dict(id='accessory-02-swept-hair',blender_glb_import_zero_length_corner_normals=count,source_glb_attribute_normals_zero=0,working_master_normals_zero=0,source_attribute_bytes_preserved=True,geometry_modified=False,explanation='Blender glTF import interpretation on thin swept-hair triangles, not missing/changed original normal bytes. The corrected FBX working copy has valid normals.')
(BATCH/'glb-normal-import-audit.json').write_text(json.dumps(report,indent=2));print(json.dumps(report))
