"""Consistent-angle head overlays and geometric clearance screening; no fitting edits."""
import bpy,json,math
import numpy as np
from pathlib import Path
from mathutils import Vector,Matrix
from mathutils.bvhtree import BVHTree
BATCH=Path(__file__).resolve().parents[1]
bpy.ops.wm.open_mainfile(filepath=str(BATCH/'Modular-Head-Accessory-Masters.blend'))
bpy.context.window.scene=bpy.data.scenes['Accessories Provisional Head Fit'];bpy.context.view_layer.update()
manifest=json.loads((BATCH/'manifest.json').read_text());head=bpy.data.objects['Toon_Soldiers_Original_Head_FIT_REFERENCE']
depsgraph=bpy.context.evaluated_depsgraph_get();evaluated=head.evaluated_get(depsgraph);headmesh=evaluated.to_mesh()
vertices=[head.matrix_world@v.co for v in headmesh.vertices];triangles=[list(p.vertices) for p in headmesh.polygons];bvh=BVHTree.FromPolygons(vertices,triangles,all_triangles=True)
results=[]
for entry in manifest['assets']:
    obj=bpy.data.objects[entry['study_object']];inside=near=0;distances=[]
    for vertex in obj.data.vertices:
        point=obj.matrix_world@vertex.co;nearest,normal,_,distance=bvh.find_nearest(point)
        distances.append(float(distance));near+=distance<.008
        inside+=2.02<point.z<2.545 and distance>.003 and (point-nearest).dot(normal)<-.003
    results.append(dict(id=entry['id'],vertices=len(obj.data.vertices),near_surface_vertices=near,approximate_interior_vertices=int(inside),minimum_distance=min(distances),maximum_distance=max(distances),production_ready=False))
evaluated.to_mesh_clear()
(BATCH/'fit-screening.json').write_text(json.dumps(dict(method='Nearest original-head triangle with signed normal; heuristic only, open base and stylized normals can misclassify. No clearance claim or automatic mesh deletion.',results=results),indent=2))
materials={}
source_matrices={head.name:head.matrix_world.copy()}
source_matrices.update({e['study_object']:bpy.data.objects[e['study_object']].matrix_world.copy() for e in manifest['assets']})
def unlit(source):
    if source.name in materials:return materials[source.name]
    mat=source.copy();mat.name=source.name+'__REVIEW_ONLY';nodes=mat.node_tree.nodes
    original=next(n for n in nodes if n.type=='BSDF_PRINCIPLED');output=next(n for n in nodes if n.type=='OUTPUT_MATERIAL');emit=nodes.new('ShaderNodeEmission')
    if original.inputs['Base Color'].is_linked:mat.node_tree.links.new(original.inputs['Base Color'].links[0].from_socket,emit.inputs['Color'])
    else:emit.inputs['Color'].default_value=original.inputs['Base Color'].default_value
    mat.node_tree.links.new(emit.outputs[0],output.inputs['Surface']);materials[source.name]=mat;return mat
for view,angle in [('front',0),('three-quarter',-35),('side',-90)]:
    scene=bpy.data.scenes.new('Accessory Fit '+view);bpy.context.window.scene=scene
    scene.render.engine='CYCLES';scene.cycles.samples=1;scene.render.resolution_x=2000;scene.render.resolution_y=2200;scene.render.resolution_percentage=100
    scene.render.image_settings.file_format='PNG';scene.view_settings.view_transform='Standard'
    world=bpy.data.worlds.new('Fit neutral '+view);world.use_nodes=True;scene.world=world;next(n for n in world.node_tree.nodes if n.type=='BACKGROUND').inputs['Color'].default_value=(.16,.16,.16,1)
    for index,entry in enumerate(manifest['assets']):
        anchor=Vector((0,0,2.35));destination=Vector(((index%4-1.5)*.8,0,(1.5-index//4)*.85))
        transform=Matrix.Translation(destination)@Matrix.Rotation(math.radians(angle),4,'Z')@Matrix.Translation(-anchor)
        for source in [head,bpy.data.objects[entry['study_object']]]:
            obj=source.copy();obj.data=source.data.copy();obj.modifiers.clear();obj.parent=None;obj.name=entry['id']+' '+('head reference' if source==head else 'fit overlay');scene.collection.objects.link(obj);obj.hide_render=False;obj.matrix_world=transform@source_matrices[source.name]
            for i,mat in enumerate(obj.data.materials):obj.data.materials[i]=unlit(mat)
    camera_data=bpy.data.cameras.new('Fit camera '+view);camera_data.type='ORTHO';camera_data.ortho_scale=3.7
    camera=bpy.data.objects.new(camera_data.name,camera_data);scene.collection.objects.link(camera);scene.camera=camera;camera.location=(0,-8,0);camera.rotation_euler=(math.pi/2,0,0)
    scene.render.filepath=str(BATCH/'review'/('head-fit-'+view+'.png'));bpy.ops.render.render(write_still=True)
print('Rendered front/three-quarter/side fits; original source and native masters unchanged.')
