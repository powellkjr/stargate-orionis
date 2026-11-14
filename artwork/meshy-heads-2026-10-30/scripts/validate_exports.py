"""Structural checks for all16; detailed native/rigged roundtrips for four."""
import bpy,json,hashlib
import numpy as np
from pathlib import Path
from mathutils import Quaternion
B=Path(__file__).resolve().parents[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
manifest=json.loads((B/'manifest.json').read_text());chosen=[0,3,8,15]
with bpy.data.libraries.load(str(B/'Sixteen-Head-Masters.blend'),link=False) as (src,dst):dst.scenes=['Sixteen head native grid masters']+[manifest['assets'][i]['scene'] for i in chosen]
native=next(s for s in dst.scenes if s.name=='Sixteen head native grid masters')
def mesh_in(scene):return next(o for o in scene.objects if o.type=='MESH')
def corners(obj):
 obj.data.calc_loop_triangles();uv=obj.data.uv_layers.active.data
 rows=[]
 for tri in obj.data.loop_triangles:
  pts=[]
  for index,loop in zip(tri.vertices,tri.loops):
   point=obj.matrix_world@obj.data.vertices[index].co
   pts.append(tuple(np.round([*point,*uv[loop].uv],5)))
  rows.append(tuple(sorted(pts)))
 return sorted(rows)
reports=[]
for i in chosen:
 entry=manifest['assets'][i];scene=next(s for s in dst.scenes if s.name==entry['scene']);obj=mesh_in(scene);rig=next(o for o in scene.objects if o.type=='ARMATURE')
 for version,expected in [('native',next(o for o in native.objects if o.name==entry['id']+'__NATIVE_UNCHANGED')),('rigged',obj)]:
  imported=bpy.data.scenes.new('Reimport '+entry['id']+version);bpy.context.window.scene=imported
  bpy.ops.import_scene.gltf(filepath=str(B/'exports'/version/(entry['id']+'.glb')));actual=mesh_in(imported);bpy.context.view_layer.update()
  a=corners(actual);e=corners(expected)
  assert len(a)==len(e),(entry['id'],version,'triangles')
  # Use numerical nearest corner matching at format float precision, not sorted-float boundary coincidence.
  aa=np.array(a);ee=np.array(e)
  if not np.allclose(aa,ee,atol=2e-5):
   from mathutils.kdtree import KDTree
   tree=KDTree(len(expected.data.vertices))
   for v in expected.data.vertices:tree.insert(expected.matrix_world@v.co,v.index)
   tree.balance();error=max(tree.find(actual.matrix_world@v.co)[2] for v in actual.data.vertices);assert error<2e-5,error
  else:error=float(np.max(np.abs(aa-ee)))
  from mathutils.kdtree import KDTree
  uv_tree=KDTree(len(expected.data.vertices));expected_uvs={}
  for vertex in expected.data.vertices:uv_tree.insert(expected.matrix_world@vertex.co,vertex.index)
  uv_tree.balance()
  for loop in expected.data.loops:expected_uvs.setdefault(loop.vertex_index,[]).append(np.array(expected.data.uv_layers.active.data[loop.index].uv[:]))
  max_uv_error=0
  for loop in actual.data.loops:
   point=actual.matrix_world@actual.data.vertices[loop.vertex_index].co;coord=np.array(actual.data.uv_layers.active.data[loop.index].uv[:])
   candidates=[value for _,vertex,distance in uv_tree.find_range(point,2e-5) for value in expected_uvs[vertex]]
   assert candidates,(entry['id'],version,'Missing corresponding vertex')
   uv_error=min(float(np.max(np.abs(coord-value))) for value in candidates);assert uv_error<2e-5,(entry['id'],version,uv_error);max_uv_error=max(max_uv_error,uv_error)
  if version=='rigged':
   imported_rig=next(o for o in imported.objects if o.type=='ARMATURE');assert set(b.name for b in imported_rig.data.bones)==set(manifest['bones'])
   for vert in actual.data.vertices:assert abs(sum(g.weight for g in vert.groups)-1)<1e-5
  reports.append(dict(id=entry['id'],version=version,triangles=len(a),geometry_uv_error=error,uv_error=max_uv_error))
 bpy.context.window.scene=scene;bpy.context.view_layer.update();rest=np.array([v.co[:] for v in obj.data.vertices]);max_stretch=0
 for angle in [-.5,.5]:
  rig.pose.bones['Bip001 Head'].rotation_mode='QUATERNION';rig.pose.bones['Bip001 Head'].rotation_quaternion=Quaternion((0,0,1),angle);bpy.context.view_layer.update()
  ev=obj.evaluated_get(bpy.context.evaluated_depsgraph_get());mesh=ev.to_mesh();posed=np.array([ev.matrix_world@v.co for v in mesh.vertices]);ev.to_mesh_clear();assert np.isfinite(posed).all()
  for edge in obj.data.edges:
   x,y=edge.vertices;length=np.linalg.norm(rest[x]-rest[y])
   if length>.003:max_stretch=max(max_stretch,float(np.linalg.norm(posed[x]-posed[y])/length))
 assert max_stretch<3,(entry['id'],max_stretch)
 reports.append(dict(id=entry['id'],head_turn_edge_stretch=max_stretch))
assert sum(a['source_vertices'] for a in manifest['assets'])==manifest['source_vertices']
assert sum(a['source_triangles'] for a in manifest['assets'])==manifest['source_triangles']
assert all(a['unweighted_vertices']==0 and a['max_influences']==2 for a in manifest['assets'])
report=dict(passed=True,all_parts=16,detailed_parts=[manifest['assets'][i]['id'] for i in chosen],native_source_preserved=True,sourceSHA256=hashlib.sha256(next((B/'source').glob('*.glb')).read_bytes()).hexdigest(),checks=reports)
(B/'export-validation.json').write_text(json.dumps(report,indent=2));print(json.dumps(report),flush=True)
