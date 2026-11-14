"""Lossless separation plus explicitly provisional, rigid head-fit studies."""
import bpy,json,hashlib,math
import numpy as np
from pathlib import Path
from mathutils import Vector,Matrix
BATCH=Path(__file__).resolve().parents[1];ROOT=BATCH.parents[1]
names=['combat-helmet','heavy-tactical-helmet','recon-helmet','security-beret','single-ear-headset','dual-ear-headset','tactical-earpiece','diplomatic-headset','engineering-hard-hat','welding-visor','medical-headlamp','scientific-sensor-headset','sensor-helmet','military-respirator','tactical-face-shield','offworld-exploration-helmet']
bpy.ops.wm.open_mainfile(filepath=str(BATCH/'Source-Inspection.blend'))
source=bpy.data.objects['Accessories_SOURCE_UNCHANGED'];mesh=source.data
a=np.load(BATCH/'seam-analysis.npz');points=a['vertices'];labels=a['labels'];components=json.loads((BATCH/'seam-analysis.json').read_text())
roots={}
for c in components:
    column=int(np.searchsorted([-.48,0,.48],c['center'][0]));row=3-int(np.searchsorted([-.44,0,.5],c['center'][2]))
    roots[c['root']]=row*4+column
assert sorted(roots.values()).count(7)==2 # diplomatic headset + detached microphone
assert sorted(roots.values()).count(11)==2 # scientific headset + separate instrument
groups=np.array([roots[int(r)] for r in labels]);assert len(np.unique(groups))==16
face_groups=np.array([groups[p.vertices[0]] for p in mesh.polygons]);assert all(len(set(groups[list(p.vertices)]))==1 for p in mesh.polygons)
uvs=np.empty((len(mesh.loops),2),np.float32);mesh.uv_layers.active.data.foreach_get('uv',uvs.ravel())
normals=np.empty((len(mesh.loops),3),np.float32);mesh.corner_normals.foreach_get('vector',normals.ravel())
native=bpy.data.scenes.new('Accessories Native Grid Masters');centered=bpy.data.scenes.new('Accessories Individual Inspection');studies=bpy.data.scenes.new('Accessories Provisional Head Fit')
for s in [native,centered,studies]:s.unit_settings.system='METRIC'
for p in ['exports/individual','exports/fit-studies','textures']:(BATCH/p).mkdir(parents=True,exist_ok=True)
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
refpath=ROOT/'artwork/toon-soldiers-base-head-reference/toon-soldiers-base-head-reference.glb'
reference=json.loads((refpath.parent/'manifest.json').read_text());bpy.context.window.scene=studies
bpy.ops.import_scene.gltf(filepath=str(refpath))
head=next(o for o in studies.objects if o.type=='MESH');head.name='Toon_Soldiers_Original_Head_FIT_REFERENCE'
headbound=np.array([head.matrix_world@Vector(v) for v in head.bound_box]);lo=headbound.min(axis=0);hi=headbound.max(axis=0)
rig=next(o for o in studies.objects if o.type=='ARMATURE');bone=rig.matrix_world@rig.data.bones['Bip001 Head'].matrix_local
report=dict(source_file='source/'+json.loads((BATCH/'inspection.json').read_text())['source_file'],source_object=source.name,source_sha256=json.loads((BATCH/'inspection.json').read_text())['source_sha256'],reference=str(refpath.relative_to(ROOT)),reference_sha256=sha(refpath),reference_bounds=dict(minimum=lo.tolist(),maximum=hi.tolist()),head_bone_matrix_blender=[list(r) for r in bone],source_vertices=len(points),source_triangles=len(mesh.polygons),source_topological_components=len(json.loads((BATCH/'inspection.json').read_text())['components']),seam_analysis_components=len(components),expected_accessories=16,rigged=False,animations=0,excluded_vertices=0,excluded_triangles=0,fit_status='Provisional uniform scale/translation only; not fitted or approved for runtime use',assets=[])
# Shared source images stay byte-identical; no recoloring, de-lighting or alpha invention.
material=mesh.materials[0];principled=next(n for n in material.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
images={}
for label,socket in [('base-color','Base Color'),('metallic-roughness','Roughness'),('normal','Normal')]:
    node=principled.inputs[socket].links[0].from_node
    while node.type!='TEX_IMAGE':node=next(i.links[0].from_node for i in node.inputs if i.is_linked)
    image=node.image;assert image.packed_file
    path=BATCH/'textures'/(label+'.jpg');path.write_bytes(bytes(image.packed_file.data));images[label]=dict(file='textures/'+path.name,sha256=sha(path),size=list(image.size))
report['textures']=images
for index,name in enumerate(names):
    identifier=f'headgear-{index+1:02d}-{name}';indices=np.flatnonzero(groups==index);polygons=[p for p,g in zip(mesh.polygons,face_groups) if g==index]
    remap=np.full(len(points),-1,np.int32);remap[indices]=np.arange(len(indices));v=points[indices]
    geometry=bpy.data.meshes.new(identifier+'__native_mesh');geometry.from_pydata(v.tolist(),[],[remap[list(p.vertices)].tolist() for p in polygons]);geometry.update()
    for mat in mesh.materials:geometry.materials.append(mat)
    loops=np.array([i for p in polygons for i in p.loop_indices]);uv=geometry.uv_layers.new(name='UVMap');uv.data.foreach_set('uv',uvs[loops].ravel())
    for new,old in zip(geometry.polygons,polygons):new.material_index=old.material_index;new.use_smooth=old.use_smooth
    # Set smoothing before custom normals: changing it afterwards changes the
    # normal encoding basis and can flip normals on thin source triangles.
    geometry.update();geometry.normals_split_custom_set(normals[loops].tolist())
    obj=bpy.data.objects.new(identifier+'__NATIVE',geometry);native.collection.objects.link(obj);obj.matrix_world=source.matrix_world.copy()
    low=v.min(axis=0);high=v.max(axis=0);center=(low+high)/2;size=high-low
    inspection=obj.copy();inspection.name=identifier+'__INSPECTION';centered.collection.objects.link(inspection);inspection.matrix_world=Matrix.Translation(Vector(-center))
    study=obj.copy();study.name=identifier+'__FIT_STUDY';studies.collection.objects.link(study)
    # Recorded envelope transforms only; asymmetric ear pieces keep lateral placement.
    if index in [4,5,7]:
        scale=1.04;target=np.array([0,-.015,2.60]);anchor=np.array([[-.735,-.25,.25,.725][index%4],.07,high[2]])
    elif index==6:
        upper=v[v[:,2]>(low[2]+high[2])/2];scale=.8;target=np.array([-.17,0,2.37]);anchor=upper.mean(axis=0)
    elif index in [10,11]:
        scale=.36/size[0];target=np.array([0,-.025,2.44]);anchor=center
    elif index==13:
        scale=.33/size[0];target=np.array([0,-.31,2.36]);anchor=np.array([center[0],low[1],high[2]])
    else:
        width={0:.38,1:.40,2:.37,3:.38,8:.39,9:.38,12:.40,14:.38,15:.40}[index]
        scale=width/size[0];target=np.array([0,-.025,2.62 if index!=15 else 2.65]);anchor=np.array([center[0],center[1],high[2]])
    translation=target-anchor*scale;study.matrix_world=Matrix.Translation(Vector(translation))@Matrix.Scale(float(scale),4)
    study.hide_render=True
    entry=dict(id=identifier,label=name.replace('-',' ').title(),category=['military','communications','professional','advanced'][index//4],row=index//4+1,column=index%4+1,vertices=len(indices),triangles=len(polygons),seam_groups=sorted(set(int(x) for x in labels[indices])),native_object=obj.name,inspection_object=inspection.name,study_object=study.name,native_bounds=dict(minimum=low.tolist(),maximum=high.tolist()),native_dimensions=size.tolist(),inspection_translation_blender=(-center).tolist(),fit_uniform_scale=float(scale),fit_translation_blender=translation.tolist(),fit_matrix_blender=[list(r) for r in study.matrix_world],head_bone_local_matrix_blender=[list(r) for r in bone.inverted()@study.matrix_world],fit_dimensions_unity=[float(size[0]*scale),float(size[2]*scale),float(size[1]*scale)],glb='exports/individual/'+identifier+'.glb',fbx='exports/individual/'+identifier+'.fbx',fit_glb='exports/fit-studies/'+identifier+'.glb',fit_fbx='exports/fit-studies/'+identifier+'.fbx',rigged=False,production_ready=False)
    for scene,export_obj,fields in [(centered,inspection,('glb','fbx')),(studies,study,('fit_glb','fit_fbx'))]:
        bpy.context.window.scene=scene;bpy.ops.object.select_all(action='DESELECT');export_obj.hide_set(False);export_obj.select_set(True);bpy.context.view_layer.objects.active=export_obj
        bpy.ops.export_scene.gltf(filepath=str(BATCH/entry[fields[0]]),export_format='GLB',use_selection=True,use_active_scene=True,export_yup=True,export_texcoords=True,export_normals=True,export_materials='EXPORT',export_animations=False,export_skins=False)
        bpy.ops.export_scene.fbx(filepath=str(BATCH/entry[fields[1]]),use_selection=True,object_types={'MESH'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,axis_forward='-Z',axis_up='Y',mesh_smooth_type='OFF',add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
    report['assets'].append(entry)
assert sum(e['vertices'] for e in report['assets'])==len(points)
assert sum(e['triangles'] for e in report['assets'])==len(mesh.polygons)
(BATCH/'manifest.json').write_text(json.dumps(report,indent=2))
bpy.context.window.scene=native
bpy.ops.wm.save_as_mainfile(filepath=str(BATCH/'Modular-Head-Accessory-Masters.blend'))
print('Separated all16; no source triangles/vertices discarded; exported individual and provisional-fit GLBs/FBXs.')
