"""Assign intact components to nine visually reviewed gate concepts; never cut faces."""
import bpy, json, hashlib
import numpy as np
from pathlib import Path

BATCH=Path(__file__).resolve().parents[1]
source_scene=bpy.data.scenes['Meshy Concept Source Inspection']
source=next(o for o in source_scene.objects if o.type=='MESH'); mesh=source.data
analysis=np.load(BATCH/'component-analysis.npz'); points=analysis['vertices']; labels=analysis['labels']
report=json.loads((BATCH/'inspection.json').read_text())
large=sorted([c for c in report['components'] if c['vertices']>10000],key=lambda c:(-round(c['center'][2],1),c['center'][0]))
assert len(large)==9
# Use dominant component's vertical/column position, not intersecting bounding boxes.
large=sorted(large,key=lambda c:(0 if c['center'][2]>.4 else 1 if c['center'][2]>-.3 else 2,c['center'][0]))
groups={c['root']:i for i,c in enumerate(large)}
for c in report['components']:
    if c['root'] in groups: continue
    center=np.array(c['center'])
    # Detached details lie within their parent's bounds. Surface distance resolves
    # nearby concepts and keeps the middle-right stretched skirt with its owner.
    distances=[np.min(np.sum((points[labels==owner['root']]-center)**2,axis=1)) for owner in large]
    groups[c['root']]=int(np.argmin(distances))
vertex_groups=np.array([groups[int(root)] for root in labels]); faces=list(mesh.polygons)
assert all(len(set(vertex_groups[list(p.vertices)]))==1 for p in faces)
scene=bpy.data.scenes.new('Meshy Gates Masters');bpy.context.window.scene=scene
scene.unit_settings.system='METRIC'
material=bpy.data.materials.new('Meshy Gates Neutral Preview');material.diffuse_color=(.5,.5,.5,1)
material.use_nodes=True; material.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=(.5,.5,.5,1)
normals=np.empty((len(mesh.loops),3),np.float32);mesh.corner_normals.foreach_get('vector',normals.ravel())
manifest=dict(source='source/Meshy_AI_Create_a_3×3_concept_1028023811_generate.glb',source_sha256=hashlib.sha256(next((BATCH/'source').glob('*.glb')).read_bytes()).hexdigest(),source_triangles=len(faces),source_vertices=len(points),source_components=len(groups),original_removed_triangles=0,missing_assets=[],expected_asset_count=9,appearance='Source has no materials, textures, UVs or vertex colors. Neutral gray preview material is explicitly provisional.',assets=[])
for index,main in enumerate(large):
    identifier=f'stargate-platform__concept-{index+1:02d}'
    chosen=np.flatnonzero(vertex_groups==index); selected=[p for p in faces if vertex_groups[p.vertices[0]]==index]
    remap=np.full(len(points),-1,np.int32);remap[chosen]=np.arange(len(chosen))
    verts=points[chosen].copy();lo=verts.min(axis=0);hi=verts.max(axis=0)
    origin=np.array([(lo[0]+hi[0])/2,(lo[1]+hi[1])/2,lo[2]]);scale=6/(hi[0]-lo[0]);verts=(verts-origin)*scale
    geometry=bpy.data.meshes.new(identifier);geometry.from_pydata(verts.tolist(),[],[remap[list(p.vertices)].tolist() for p in selected]);geometry.update()
    loops=np.array([i for p in selected for i in p.loop_indices]);geometry.normals_split_custom_set(normals[loops].tolist())
    geometry.materials.append(material)
    for p in geometry.polygons:p.use_smooth=True
    collection=bpy.data.collections.new(identifier);scene.collection.children.link(collection)
    obj=bpy.data.objects.new(identifier,geometry);collection.objects.link(obj);obj.location=((index%3-1)*9,-(index//3)*10,0)
    manifest['assets'].append(dict(id=identifier,category='stargate-platform',family=f'concept-{index+1:02d}',collection=identifier,triangles=len(selected),vertices=len(verts),components=sum(v==index for v in groups.values()),component_roots=[k for k,v in groups.items() if v==index],scale_factor=float(scale),source_origin=origin.tolist(),dimensions_blender=np.ptp(verts,axis=0).tolist(),dimensions_unity=[float(np.ptp(verts[:,0])),float(np.ptp(verts[:,2])),float(np.ptp(verts[:,1]))],glb='exports/'+identifier+'.glb',unity_prefab='Assets/RoomArtLab/Art/MeshyGates/Prefabs/'+identifier+'.prefab',warning='Stretched hanging source geometry retained; cleanup candidate' if index==5 else '',validation_status='separated'))
assert sum(a['triangles'] for a in manifest['assets'])==len(faces)
assert sum(a['vertices'] for a in manifest['assets'])==len(points)
(BATCH/'manifest.json').write_text(json.dumps(manifest,indent=2))
bpy.data.libraries.write(str(BATCH/'Meshy-Gates-Masters.blend'),{scene,source_scene},fake_user=True,compress=True)
print(json.dumps(manifest,indent=2))
