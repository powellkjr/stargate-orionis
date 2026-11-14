"""Keep chin vertices outside neck fitting and give jaws head-bone weights."""
import bpy,json
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1];PROJECT=ROOT.parents[1]
with bpy.data.libraries.load(str(ROOT/'heads/Meshy-Heads-Candidate-Masters.blend'),link=False) as (available,target):
    target.scenes=['Meshy Character Heads Envelope Study']
bpy.context.window.scene=target.scenes[0];bpy.context.view_layer.update()
scene=bpy.data.scenes.new('Original Toon anatomy references');bpy.context.window.scene=scene
bpy.ops.import_scene.fbx(filepath=str(PROJECT/'unity/OrionisArtLab/Assets/Toon_Soldiers/ToonSoldiers_2/models/ToonSoldiers_customizable.FBX'),use_anim=False)
rig=next(o for o in scene.objects if o.type=='ARMATURE');rig.name='ToonSoldiers_BodyReferenceRig'
next(o for o in scene.objects if o.type=='MESH' and o.name.startswith('TS_Head_00_unequipped')).name='TS_Head_00_unequipped_REFERENCE'
next(o for o in scene.objects if o.type=='MESH' and o.name.startswith('TS_Body_07_unequipped')).name='TS_Body_07_unequipped_REFERENCE'
for i in range(1,10):
    previous=bpy.data.scenes['Fitted Modular head-'+f'{i:02d}'];previous.name='Head neck fit archive '+f'{i:02d}'
    for obj in previous.objects:obj.name+='__neck_fit_archive'
manifest_path=ROOT/'rigged-modular/manifest.json';manifest=json.loads(manifest_path.read_text());manifest['assets']=[e for e in manifest['assets'] if e['kind']!='head'];manifest_path.write_text(json.dumps(manifest,indent=2))
script=ROOT/'scripts/rig_modular_batch.py'
exec(compile(script.read_text(),str(script),'exec'),{'__file__':str(script),'__name__':'__main__'})
