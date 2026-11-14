import bpy,json
from pathlib import Path
from mathutils.kdtree import KDTree
folder=Path(__file__).resolve().parents[1]/'rigged-pilot'
source=bpy.data.objects['Generated_Body_01_Light_Field_Technician'];rig=bpy.data.objects['ToonSoldiers_PilotSharedRig']
source.data.calc_loop_triangles();points=[source.matrix_world@v.co for v in source.data.vertices]
def tree_for(points):
    tree=KDTree(len(points))
    for i,p in enumerate(points):tree.insert(p,i)
    tree.balance();return tree
tree=tree_for(points);expected=set(b.name for b in rig.data.bones);results=[];previous=bpy.context.window.scene
for ext in ['fbx','glb']:
    before=set(bpy.data.objects);scene=bpy.data.scenes.new('Pilot roundtrip '+ext);bpy.context.window.scene=scene
    try:
        if ext=='fbx':bpy.ops.import_scene.fbx(filepath=str(folder/('light-field-technician-shared-rig.'+ext)),use_anim=False)
        else:bpy.ops.import_scene.gltf(filepath=str(folder/('light-field-technician-shared-rig.'+ext)))
        mesh_objects=[o for o in scene.objects if o.type=='MESH'];arms=[o for o in scene.objects if o.type=='ARMATURE'];assert len(mesh_objects)==len(arms)==1
        obj=mesh_objects[0];arm=arms[0];assert set(b.name for b in arm.data.bones)==expected
        obj.data.calc_loop_triangles();assert len(obj.data.loop_triangles)==len(source.data.loop_triangles)
        imported=[obj.matrix_world@v.co for v in obj.data.vertices];matches=[tree.find(p) for p in imported];reverse=tree_for(imported)
        error=max(max(t[2] for t in matches),max(reverse.find(p)[2] for p in points));assert error<1e-5,error
        weight_error=0
        for v,(_,i,_) in zip(obj.data.vertices,matches):
            a={obj.vertex_groups[g.group].name:g.weight for g in v.groups};sv=source.data.vertices[int(i)];b={source.vertex_groups[g.group].name:g.weight for g in sv.groups}
            weight_error=max(weight_error,max(abs(a.get(n,0)-b.get(n,0)) for n in expected))
        # Imported FBX normalization/float storage and coincident seam vertices
        # can differ below one ten-thousandth of a full influence.
        assert weight_error<1e-4,weight_error
        scene.view_layers[0].update();evaluated=obj.evaluated_get(bpy.context.evaluated_depsgraph_get());baked=evaluated.to_mesh()
        try:
            rest_error=max(tree.find(evaluated.matrix_world@v.co)[2] for v in baked.vertices);assert rest_error<1e-5,rest_error
        finally:evaluated.to_mesh_clear()
        results.append({'format':ext,'passed':True,'bones':len(expected),'triangles':len(obj.data.loop_triangles),'geometry_max_error_m':error,'weights_max_error':weight_error,'skinned_rest_max_error_m':rest_error})
    finally:
        bpy.context.window.scene=previous
        for obj in list(set(bpy.data.objects)-before):bpy.data.objects.remove(obj,do_unlink=True)
        bpy.data.scenes.remove(scene)
(folder/'roundtrip-validation.json').write_text(json.dumps({'passed':True,'results':results},indent=2));print(json.dumps(results))
