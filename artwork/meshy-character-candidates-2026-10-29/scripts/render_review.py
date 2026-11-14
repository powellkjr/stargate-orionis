"""Render source-grid candidates and a clearly provisional envelope comparison."""
import bpy,json,math
from pathlib import Path
from mathutils import Vector,Matrix
BATCH=Path(__file__).resolve().parents[1]
def setup(name,width=1600,height=1600):
    scene=bpy.data.scenes.get(name)
    assert scene is None, 'Existing review preserved; inspect before rebuilding'
    scene=bpy.data.scenes.new(name);bpy.context.window.scene=scene
    engines={e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items}
    scene.render.engine='BLENDER_EEVEE' if 'BLENDER_EEVEE' in engines else 'BLENDER_EEVEE_NEXT'
    scene.render.resolution_x=width;scene.render.resolution_y=height;scene.render.resolution_percentage=100
    scene.render.image_settings.file_format='PNG';scene.render.image_settings.color_mode='RGB';scene.render.film_transparent=False
    scene.view_settings.view_transform='Standard'
    world=bpy.data.worlds.new(name+' neutral world');world.use_nodes=True;scene.world=world
    world.node_tree.nodes['Background'].inputs['Color'].default_value=(.14,.14,.14,1)
    world.node_tree.nodes['Background'].inputs['Strength'].default_value=.35
    for label,rotation,energy in [('key',(35,-25,-25),1.5),('fill',(25,140,20),.5)]:
        data=bpy.data.lights.new(name+' '+label,'SUN');data.energy=energy;data.use_shadow=False
        light=bpy.data.objects.new(data.name,data);scene.collection.objects.link(light);light.rotation_euler=tuple(math.radians(a) for a in rotation)
    data=bpy.data.cameras.new(name+' orthographic');data.type='ORTHO';camera=bpy.data.objects.new(data.name,data);scene.collection.objects.link(camera);scene.camera=camera
    return scene,camera
def label(scene,text,location,size):
    curve=bpy.data.curves.new(text,'FONT');curve.body=text;curve.align_x='CENTER';curve.size=size
    obj=bpy.data.objects.new(text,curve);scene.collection.objects.link(obj);obj.location=location;obj.rotation_euler=(math.pi/2,0,0)
    mat=bpy.data.materials.get('Candidate review white label')
    if mat is None:
        mat=bpy.data.materials.new('Candidate review white label');mat.use_nodes=True
        bsdf=mat.node_tree.nodes.get('Principled BSDF');bsdf.inputs['Base Color'].default_value=(1,1,1,1);bsdf.inputs['Emission Color'].default_value=(1,1,1,1);bsdf.inputs['Emission Strength'].default_value=1
    curve.materials.append(mat)
def render(scene,camera,target,direction,size,path):
    direction=Vector(direction).normalized();camera.location=Vector(target)+direction*10;camera.rotation_euler=(Vector(target)-camera.location).to_track_quat('-Z','Y').to_euler();camera.data.ortho_scale=size
    scene.render.filepath=str(path);bpy.ops.render.render(write_still=True)
for batch in ['heads','outfits']:
    folder=BATCH/batch;manifest=json.loads((folder/'manifest.json').read_text())
    scene,camera=setup('Meshy '+batch.title()+' Contact Review')
    for entry in manifest['assets']:
        source=bpy.data.objects[entry['native_object']];copy=source.copy();copy.name=entry['id']+'__review';scene.collection.objects.link(copy);copy.hide_set(False)
        lo=entry['native_bounds']['minimum'];hi=entry['native_bounds']['maximum']
        label(scene,entry['id'],((lo[0]+hi[0])/2,lo[1]-.03,lo[2]-.045),.027)
    (folder/'review').mkdir(exist_ok=True)
    render(scene,camera,(0,0,0),(0,-1,0),2.3,folder/'review/front.png')
    render(scene,camera,(0,0,0),(1,-2,.65),2.5,folder/'review/three-quarter.png')
    manifest['review_scene']=scene.name;(folder/'manifest.json').write_text(json.dumps(manifest,indent=2))
    study=bpy.data.scenes[manifest['study_scene']];bpy.context.window.scene=study
    for i,entry in enumerate(manifest['assets']):bpy.data.objects[entry['study_object']].hide_set(i!=0)
    first=bpy.data.objects[manifest['assets'][0]['study_object']]
    center=sum((first.matrix_world@Vector(c) for c in first.bound_box),Vector())/8
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type=='VIEW_3D':area.spaces.active.region_3d.view_location=center;area.spaces.active.region_3d.view_distance=1.3 if batch=='heads' else 4
    bpy.data.libraries.write(str(folder/('Meshy-'+batch.title()+'-Candidate-Masters.blend')),{bpy.data.scenes[manifest['native_scene']],study,bpy.data.scenes[manifest['source_scene']],scene},path_remap='RELATIVE',fake_user=True,compress=True)
    print(batch+': rendered contact reviews and saved native/study masters')
scene,camera=setup('Meshy Character Envelope Comparison',2400,1200)
for name in ['TS_Body_07_unequipped_REFERENCE','TS_Head_00_unequipped_REFERENCE']:
    source=bpy.data.objects[name];obj=source.copy();obj.modifiers.clear();scene.collection.objects.link(obj);obj.matrix_world=Matrix.Translation(Vector((-3.5,0,0)))@source.matrix_world;obj.hide_set(False)
for index,offset in [(1,0),(5,3.5)]:
    for prefix in ['generated-head','generated-outfit']:
        source=bpy.data.objects[prefix+f'-{index:02d}'];obj=source.copy();scene.collection.objects.link(obj);obj.hide_set(False);obj.matrix_world=Matrix.Translation(Vector((offset,0,0)))@source.matrix_world
for x,text in [(-3.5,'Toon Soldiers baseline'),(0,'Candidates01\nEnvelope only / unrigged'),(3.5,'Candidates05\nEnvelope only / unrigged')]:label(scene,text,(x,-.6,-.25),.14)
render(scene,camera,(0,0,1.2),(0,-1,0),10.5,BATCH/'envelope-comparison.png')
bpy.data.libraries.write(str(BATCH/'Character-Envelope-Comparison.blend'),{scene},path_remap='RELATIVE',fake_user=True,compress=True)
print('Rendered baseline comparison; uniform object transforms only, no geometric fit/rigging implied')
