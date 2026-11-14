"""Separate nine complete candidates per source using verified empty bands.

Native masters retain source vertex coordinates, transforms, UVs and normals.
Study copies use only recorded uniform scale/translation to compare with the
existing Toon Soldiers head/body envelope. This is not neck fitting or rigging.
No files are staged inside Unity Assets and no working character is replaced.
"""
import bpy, json, hashlib
import numpy as np
from pathlib import Path
from mathutils import Matrix, Vector
ROOT=Path(__file__).resolve().parents[3]
BATCH=Path(__file__).resolve().parents[1]
CONFIGS=[dict(batch='heads',source_scene='Meshy Generated Heads Source Inspection',prefix='generated-head',
    columns=[(-.5068389773368835-.1910959929227829)/2,(.1872210055589676+.5029640197753906)/2],
    rows=[(-.3608990013599396-.2811650037765503)/2,(.29017800092697144+.38723599910736084)/2],
    reference='toon-soldiers-base-head-reference'),
    dict(batch='outfits',source_scene='Meshy Generated Outfits Source Inspection',prefix='generated-outfit',
    columns=[(-.3921099901199341-.29573899507522583)/2,(.29197001457214355+.3878900110721588)/2],
    rows=[(-.29778599739074707-.27832698822021484)/2,(.2774380147457123+.2938680052757263)/2],
    reference='toon-soldiers-base-body-reference')]
def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
for config in CONFIGS:
    folder=BATCH/config['batch'];analysis=np.load(folder/'component-analysis.npz');points=analysis['vertices'];labels=analysis['labels']
    source_scene=bpy.data.scenes[config['source_scene']];source=next(o for o in source_scene.objects if o.type=='MESH');mesh=source.data
    name='Meshy Character '+config['batch'].title()+' Native Masters'
    assert bpy.data.scenes.get(name) is None, 'Existing candidate masters preserved; inspect before rebuilding'
    groups=np.searchsorted(config['columns'],points[:,0])+3*(2-np.searchsorted(config['rows'],points[:,2]))
    assignments={}
    for component in np.unique(labels):
        assigned=np.unique(groups[labels==component]);assert len(assigned)==1, 'Connected component crosses proposed boundary'
        assignments[int(component)]=int(assigned[0])
    face_groups=[int(groups[p.vertices[0]]) for p in mesh.polygons]
    assert all(len(set(groups[list(p.vertices)]))==1 for p in mesh.polygons)
    uv_values=np.empty((len(mesh.loops),2),np.float32);mesh.uv_layers.active.data.foreach_get('uv',uv_values.ravel())
    normal_values=np.empty((len(mesh.loops),3),np.float32);mesh.corner_normals.foreach_get('vector',normal_values.ravel())
    native_scene=bpy.data.scenes.new(name);native_scene.unit_settings.system='METRIC'
    study_scene=bpy.data.scenes.new('Meshy Character '+config['batch'].title()+' Envelope Study');study_scene.unit_settings.system='METRIC'
    reference=json.loads((ROOT/'artwork'/config['reference']/'manifest.json').read_text())
    reference_lo=np.array(reference['minimum_blender']);reference_hi=np.array(reference['maximum_blender']);reference_size=reference_hi-reference_lo
    source_file=next((folder/'source').glob('*.glb'))
    manifest=dict(batch=config['batch'],source='source/'+source_file.name,source_sha256=sha(source_file),
        source_vertices=len(points),source_triangles=len(mesh.polygons),source_components=len(assignments),
        excluded_triangles=0,expected_asset_count=9,skins=0,animations=0,
        source_scene=source_scene.name,native_scene=native_scene.name,study_scene=study_scene.name,
        reference=reference['glb'],reference_dimensions_unity=reference['dimensions_unity'],
        export_policy='Individual GLBs/FBXs are envelope-study copies. Native master vertex coordinates remain unchanged; only recorded uniform scale and translation are applied to study object transforms. No reshape/weld/decimation/rigging.',
        compatibility='Unrigged generated candidates; not production-compatible Toon Soldiers parts. Bounding-envelope alignment is provisional and does not establish neck seams, joints, weights, palette compatibility or animation fit.',assets=[])
    for index in range(9):
        identifier=config['prefix']+f'-{index+1:02d}'
        indices=np.flatnonzero(groups==index);polygons=[p for p,g in zip(mesh.polygons,face_groups) if g==index];assert len(indices)>0
        remap=np.full(len(points),-1,np.int32);remap[indices]=np.arange(len(indices));vertices=points[indices].copy()
        geometry=bpy.data.meshes.new(identifier+'__native_mesh');geometry.from_pydata(vertices.tolist(),[],[remap[list(p.vertices)].tolist() for p in polygons]);geometry.update()
        for mat in mesh.materials:geometry.materials.append(mat)
        loops=np.array([i for p in polygons for i in p.loop_indices]);uv=geometry.uv_layers.new(name='UVMap');uv.data.foreach_set('uv',uv_values[loops].ravel());geometry.normals_split_custom_set(normal_values[loops].tolist())
        for new,old in zip(geometry.polygons,polygons):new.material_index=old.material_index;new.use_smooth=old.use_smooth
        collection=bpy.data.collections.new(identifier);native_scene.collection.children.link(collection)
        native=bpy.data.objects.new(identifier+'__NATIVE',geometry);collection.objects.link(native);native.matrix_world=source.matrix_world.copy()
        lo=vertices.min(axis=0);hi=vertices.max(axis=0);scale=float(reference_size[2]/(hi[2]-lo[2]))
        source_anchor=np.array([(lo[0]+hi[0])/2,(lo[1]+hi[1])/2,lo[2]])
        target_anchor=np.array([(reference_lo[0]+reference_hi[0])/2,(reference_lo[1]+reference_hi[1])/2,reference_lo[2]])
        translation=target_anchor-source_anchor*scale
        study=native.copy();study.name=identifier;study_scene.collection.objects.link(study)
        study.matrix_world=Matrix.Translation(Vector(translation))@Matrix.Scale(scale,4)
        transformed=vertices*scale+translation;study_size=np.ptp(transformed,axis=0);unity_size=[float(study_size[0]),float(study_size[2]),float(study_size[1])]
        roots=[r for r,g in assignments.items() if g==index]
        manifest['assets'].append(dict(id=identifier,grid_row=index//3+1,grid_column=index%3+1,native_object=native.name,study_object=study.name,
            vertices=len(indices),triangles=len(polygons),components=len(roots),component_roots=roots,
            native_bounds=dict(minimum=lo.tolist(),maximum=hi.tolist()),native_matrix_world=[list(row) for row in native.matrix_world],
            study_uniform_scale=scale,study_translation_blender=translation.tolist(),study_matrix_world=[list(row) for row in study.matrix_world],
            dimensions_blender=study_size.tolist(),dimensions_unity=unity_size,study_minimum_blender=transformed.min(axis=0).tolist(),study_maximum_blender=transformed.max(axis=0).tolist(),
            reference_width_ratio=float(study_size[0]/reference_size[0]),reference_depth_ratio=float(study_size[1]/reference_size[1]),
            glb='exports/'+identifier+'.glb',fbx='exports/'+identifier+'.fbx',rigged=False,
            validation_status='Separated; native geometry intact; export validation pending'))
    assert sum(a['triangles'] for a in manifest['assets'])==len(mesh.polygons)
    assert sum(a['vertices'] for a in manifest['assets'])==len(points)
    assert sum(a['components'] for a in manifest['assets'])==len(assignments)
    (folder/'manifest.json').write_text(json.dumps(manifest,indent=2))
    bpy.context.window.scene=native_scene
    bpy.data.libraries.write(str(folder/('Meshy-'+config['batch'].title()+'-Candidate-Masters.blend')),{native_scene,study_scene,source_scene},path_remap='RELATIVE',fake_user=True,compress=True)
    print(json.dumps(dict(batch=config['batch'],count=9,vertices=sum(a['vertices'] for a in manifest['assets']),triangles=sum(a['triangles'] for a in manifest['assets']),width_ratios=[round(a['reference_width_ratio'],3) for a in manifest['assets']],depth_ratios=[round(a['reference_depth_ratio'],3) for a in manifest['assets']]),indent=2))
