import bpy,json,math
from pathlib import Path
from mathutils import Vector
BATCH=Path(__file__).resolve().parents[1]
bpy.ops.wm.open_mainfile(filepath=str(BATCH/'Meshy-Science-Masters.blend'))
masters=bpy.data.scenes['Meshy Science Masters'];entries=json.loads((BATCH/'manifest.json').read_text())['assets']
scene=bpy.data.scenes.new('Isolated review');bpy.context.window.scene=scene
scene.render.engine='CYCLES';scene.cycles.samples=8;scene.render.resolution_x=384;scene.render.resolution_y=384;scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new('Neutral');scene.world.use_nodes=True
next(n for n in scene.world.node_tree.nodes if n.type=='BACKGROUND').inputs['Color'].default_value=(.5,.5,.5,1)
scene.view_settings.view_transform='Standard';scene.render.image_settings.file_format='PNG'
light=bpy.data.lights.new('Softbox','AREA');light.energy=700;light.shape='DISK';light.size=5
lamp=bpy.data.objects.new('Softbox',light);scene.collection.objects.link(lamp);lamp.location=(1,-4,6)
camdata=bpy.data.cameras.new('Review');cam=bpy.data.objects.new('Review',camdata);scene.collection.objects.link(cam);scene.camera=cam;camdata.type='ORTHO'
for i in [10,12,13]:
    e=entries[i]
    master=bpy.data.objects[e['id']];obj=master.copy();scene.collection.objects.link(obj);obj.location=(0,0,0)
    dims=Vector(e['dimensions_blender']);center=Vector((0,0,dims.z/2));camdata.ortho_scale=max(dims)*1.7
    for view,direction in [('front',(3,-6,3)),('rear',(3,6,2))]:
        cam.location=center+Vector(direction);cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler()
        suffix='' if view=='front' else '-rear'
        scene.render.filepath=str(BATCH/'review'/f'{i+1:02d}{suffix}.png');bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(obj,do_unlink=True)
