"""Lossless grid masters, then explicit fitted/neck-open shared-rig copies."""
import bpy,bmesh,json,hashlib
import numpy as np
from pathlib import Path
from mathutils import Vector,Matrix
from mathutils.bvhtree import BVHTree
B=Path(__file__).resolve().parents[1];ROOT=B.parents[1]
bpy.ops.wm.open_mainfile(filepath=str(B/'Source-Inspection.blend'))
source=bpy.data.objects['SOURCE_UNCHANGED'];mesh=source.data
analysis=np.load(B/'component-analysis.npz');points=analysis['vertices'];labels=analysis['labels']
groups=np.searchsorted([-.47,0,.47],points[:,0])+4*(3-np.searchsorted([-.5,0,.5],points[:,2]))
assert set(groups)==set(range(16))
for label in set(labels):assert len(set(groups[labels==label]))==1
assert all(len(set(groups[list(p.vertices)]))==1 for p in mesh.polygons)
uv=np.array([loop.uv[:] for loop in mesh.uv_layers.active.data]);normals=np.array([n.vector[:] for n in mesh.corner_normals])
native=bpy.data.scenes.new('Sixteen head native grid masters');native.unit_settings.system='METRIC'
reference=bpy.data.scenes.new('Purchased shared skeleton reference');bpy.context.window.scene=reference
vendor=ROOT/'unity/OrionisArtLab/Assets/Toon_Soldiers/ToonSoldiers_2/models/ToonSoldiers_customizable.FBX'
vendor_sha=hashlib.sha256(vendor.read_bytes()).hexdigest()
bpy.ops.import_scene.fbx(filepath=str(vendor),use_anim=False)
refhead=next(o for o in reference.objects if o.type=='MESH' and o.name.startswith('TS_Head_00_unequipped'))
refrig=next(o for o in reference.objects if o.type=='ARMATURE')
bm=bmesh.new();bm.from_mesh(refhead.data);bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=1e-5)
boundary=[v for v in bm.verts if any(len(e.link_faces)==1 for e in v.link_edges)]
ring=np.array([refhead.matrix_world@v.co for v in boundary]);deform=bm.verts.layers.deform.active
native_head_index=refhead.vertex_groups['Bip001 Head'].index
native_ring_head_weight=float(np.mean([v[deform].get(native_head_index,0) for v in boundary]))
bm.free();assert len(ring)==6
center=ring[:,:2].mean(0);ring=ring[np.argsort(np.arctan2(ring[:,1]-center[1],ring[:,0]-center[0]))]
refpoints=np.array([refhead.matrix_world@v.co for v in refhead.data.vertices]);reflo=refpoints.min(0);refhi=refpoints.max(0)
refhead.data.calc_loop_triangles();refbvh=BVHTree.FromPolygons([Vector(p) for p in refpoints],[tuple(t.vertices) for t in refhead.data.loop_triangles],all_triangles=True)
reference_chin=float(refpoints[(abs(refpoints[:,0])<.08)&(refpoints[:,1]<-.16),2].min())
reference_nose=float(refpoints[(abs(refpoints[:,0])<.06)&(refpoints[:,2]>2.20),1].min())

def ring_point(p):
 direction=p[:2]-center;direction/=max(np.linalg.norm(direction),1e-8)
 for a,b in zip(ring,np.roll(ring,-1,axis=0)):
  mat=np.column_stack((direction,-(b-a)[:2]))
  if abs(np.linalg.det(mat))<1e-8:continue
  distance,fraction=np.linalg.solve(mat,a[:2]-center)
  if distance>0 and -1e-6<=fraction<=1+1e-6:return a+(b-a)*fraction
 raise RuntimeError('Missing neck-ring ray intersection')
smooth=lambda x:np.clip(x,0,1)**2*(3-2*np.clip(x,0,1))
material=mesh.materials[0].copy();material.name='Fitted matte skin (owned copy)'
bsdf=next(n for n in material.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
for key,value in [('Metallic',0),('Roughness',.85)]:
 for link in list(bsdf.inputs[key].links):material.node_tree.links.remove(link)
 bsdf.inputs[key].default_value=value
base_node=next(n for n in material.node_tree.nodes if n.type=='TEX_IMAGE' and n.image and n.image.colorspace_settings.name=='sRGB')
base_node.image=bpy.data.images.load(str(B/'textures/base-color-matched.png'),check_existing=True)
for n in material.node_tree.nodes:
 if n.type=='NORMAL_MAP':n.inputs['Strength'].default_value=.35
report=dict(source_vertices=len(points),source_triangles=len(mesh.polygons),expected_heads=16,excluded_vertices=0,excluded_triangles=0,native_grid_cuts_x=[-.47,0,.47],native_grid_cuts_z=[-.5,0,.5],bones=[b.name for b in refrig.data.bones],native_ring_blender=ring.tolist(),native_ring_head_weight=native_ring_head_weight,assets=[])
scenes={native,reference,bpy.context.scene}
for index in range(16):
 identifier=f'head-{index+1:02d}';name=f'Generated_Head_{index+10:02d}_Variant';ids=np.flatnonzero(groups==index);faces=[p for p in mesh.polygons if groups[p.vertices[0]]==index]
 remap=np.full(len(points),-1,np.int32);remap[ids]=np.arange(len(ids));v=points[ids]
 data=bpy.data.meshes.new(identifier+' native geometry');data.from_pydata(v.tolist(),[],[remap[list(p.vertices)].tolist() for p in faces]);data.update()
 for m in mesh.materials:data.materials.append(m)
 loops=np.array([i for p in faces for i in p.loop_indices]);layer=data.uv_layers.new(name='UVMap');layer.data.foreach_set('uv',uv[loops].ravel())
 for new,old in zip(data.polygons,faces):new.use_smooth=old.use_smooth;new.material_index=old.material_index
 data.update();data.normals_split_custom_set(normals[loops].tolist())
 obj=bpy.data.objects.new(identifier+'__NATIVE_UNCHANGED',data);native.collection.objects.link(obj);obj.matrix_world=source.matrix_world.copy()
 bpy.context.window.scene=native;bpy.ops.object.select_all(action='DESELECT');obj.select_set(True);bpy.context.view_layer.objects.active=obj
 bpy.ops.export_scene.gltf(filepath=str(B/'exports/native'/f'{identifier}.glb'),export_format='GLB',use_selection=True,use_active_scene=True,export_animations=False,export_skins=False)
 scene=bpy.data.scenes.new('Shared rig '+identifier);scene.unit_settings.system='METRIC';scenes.add(scene);bpy.context.window.scene=scene
 rig=refrig.copy();rig.data=refrig.data.copy();rig.name='SharedRig_'+identifier;scene.collection.objects.link(rig);rig.animation_data_clear()
 for bone in rig.pose.bones:bone.matrix_basis=Matrix.Identity(4)
 fitted=obj.copy();fitted.data=obj.data.copy();fitted.name=name;scene.collection.objects.link(fitted);fitted.data.materials.clear();fitted.data.materials.append(material)
 lo=v.min(0);hi=v.max(0);scale=.50/(hi[2]-lo[2]);translation=np.array([-(lo[0]+hi[0])/2*scale,(reflo[1]+refhi[1])/2-(lo[1]+hi[1])/2*scale,refhi[2]-hi[2]*scale]);fitpoints=v*scale+translation
 source_chin=float(fitpoints[(abs(fitpoints[:,0])<.08)&(fitpoints[:,1]<-.16),2].min())
 source_nose=float(fitpoints[(abs(fitpoints[:,0])<.06)&(fitpoints[:,2]>2.20),1].min())
 anatomical_offset=np.array([0,np.clip(reference_nose-source_nose,-.03,.03),np.clip(reference_chin-source_chin,-.025,.015)])
 fitpoints+=anatomical_offset
 alignment=dict(offset_blender=anatomical_offset.tolist(),reference_chin_z=reference_chin,reference_nose_y=reference_nose,chin_before=source_chin,nose_before=source_nose,crown_after=float(fitpoints[:,2].max()),neck_front_reference='Native head throat below2.10; no jaw projection')
 for vertex,p in zip(fitted.data.vertices,fitpoints):vertex.co=p
 fitted.data.update();before_triangles=len(fitted.data.polygons)
 # Only the lower neck is opened/reshaped; the uniform fitted face is retained.
 bm=bmesh.new();bm.from_mesh(fitted.data)
 bmesh.ops.bisect_plane(bm,geom=list(bm.verts)+list(bm.edges)+list(bm.faces),dist=1e-6,plane_co=Vector((0,0,2.10)),plane_no=Vector((0,-.3864,1)),clear_inner=True,clear_outer=False)
 bmesh.ops.triangulate(bm,faces=list(bm.faces));bm.to_mesh(fitted.data);bm.free();fitted.data.update()
 fitted_points=np.array([vert.co[:] for vert in fitted.data.vertices]);original_fit=fitted_points.copy()
 for i,p in enumerate(original_fit):
  height=max(0,p[2]-2.10-.3864*p[1]);strength=float((1-smooth(height/.16))*(1-smooth((-p[1]-.10)/.04)))
  if strength>0:
   target=ring_point(p);target[2]+=height;fitted_points[i]+=(target-p)*strength
 # Fit the throat to the native neck surface, not a vertical extrusion of its
 # bottom ring. Keep the shared insertion ring anchored and protect the face.
 for i,p in enumerate(fitted_points.copy()):
  if p[2]>2.20 or p[1]>-.02:continue
  base=ring_point(p);height=max(0,p[2]-base[2]);strength=float(smooth(height/.02)*(1-smooth((p[2]-2.08)/.12))*smooth((-p[1]-.02)/.06))
  if strength<=0:continue
  z=min(p[2],2.10);hit,_,_,_=refbvh.ray_cast(Vector((p[0],-1,z)),Vector((0,1,0)))
  if hit is None:continue
  target_y=hit.y-.25*max(0,p[2]-2.10)
  fitted_points[i,1]+=float(np.clip(target_y-p[1],-.035,0))*strength
 for vert,p in zip(fitted.data.vertices,fitted_points):vert.co=p
 fitted.data.update()
 neck_check=bmesh.new();neck_check.from_mesh(fitted.data);bmesh.ops.remove_doubles(neck_check,verts=list(neck_check.verts),dist=1e-5)
 neck_boundary=[vert.co[:] for vert in neck_check.verts if any(len(edge.link_faces)==1 for edge in vert.link_edges)];neck_check.free()
 assert len(neck_boundary)>0,(identifier,'Closed neck after fitting')
 # Preserve authored face normals on unchanged upper geometry; recompute neck normals.
 normal_lookup={tuple(np.round(fitpoints[remap[mesh.loops[l].vertex_index]],6)):normals[l] for l in loops}
 corner=[n.vector[:] for n in fitted.data.corner_normals]
 for poly in fitted.data.polygons:
  for l in poly.loop_indices:
   vi=fitted.data.loops[l].vertex_index
   if fitted_points[vi,2]>2.25:
    key=tuple(np.round(fitted_points[vi],6))
    if key in normal_lookup:corner[l]=normal_lookup[key]
 fitted.data.normals_split_custom_set(corner)
 bone_names=[b.name for b in rig.data.bones];fitted.vertex_groups.clear()
 z=fitted_points[:,2];y=fitted_points[:,1]
 height=np.array([max(0,p[2]-ring_point(p)[2]) if p[2]<2.30 else 1 for p in fitted_points])
 native_blend=native_ring_head_weight+(1-native_ring_head_weight)*smooth(height/.14)
 face=np.maximum(smooth((z-2.25)/.05),smooth((-y-.10)/.04))*smooth(height/.06)
 blend=native_blend+(1-native_blend)*face
 for bone,values in [('Bip001 Head',blend),('Bip001 Spine',1-blend)]:
  group=fitted.vertex_groups.new(name=bone)
  for i in np.flatnonzero(values>1e-8):group.add([int(i)],float(values[i]),'REPLACE')
 modifier=fitted.modifiers.new('Existing Toon Soldiers shared skeleton','ARMATURE');modifier.object=rig
 fitted.parent=rig;fitted.matrix_parent_inverse=rig.matrix_world.inverted();fitted.matrix_world=Matrix.Identity(4);bpy.context.view_layer.update()
 evaluated=fitted.evaluated_get(bpy.context.evaluated_depsgraph_get());evaluated_mesh=evaluated.to_mesh()
 rest=np.array([evaluated.matrix_world@vert.co for vert in evaluated_mesh.vertices]);evaluated.to_mesh_clear();rest_error=float(np.max(np.abs(rest-fitted_points)));assert rest_error<1e-5
 weight_sums=np.array([sum(g.weight for g in vert.groups) for vert in fitted.data.vertices]);unweighted=int(np.sum(weight_sums==0));max_influences=max(len(vert.groups) for vert in fitted.data.vertices);weight_error=float(np.max(np.abs(weight_sums-1)))
 assert unweighted==0 and max_influences<=2 and weight_error<1e-6
 bpy.ops.object.select_all(action='DESELECT');fitted.select_set(True);rig.select_set(True);bpy.context.view_layer.objects.active=fitted
 bpy.ops.export_scene.fbx(filepath=str(B/'exports/rigged'/f'{identifier}.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,path_mode='STRIP')
 bpy.ops.export_scene.gltf(filepath=str(B/'exports/rigged'/f'{identifier}.glb'),export_format='GLB',use_selection=True,use_active_scene=True,export_animations=False)
 fitted.data.calc_loop_triangles()
 report['assets'].append(dict(id=identifier,name=name,kind='head',row=index//4+1,column=index%4+1,source_vertices=len(ids),source_triangles=len(faces),vertices=len(fitted.data.vertices),triangles=len(fitted.data.loop_triangles),uniform_scale=scale,translation_blender=translation.tolist(),anatomical_alignment=alignment,neck_only_max_displacement=float(np.max(np.linalg.norm(fitted_points-original_fit,axis=1))),fitted_minimum_blender=fitted_points.min(0).tolist(),fitted_maximum_blender=fitted_points.max(0).tolist(),fbx=identifier+'.fbx',glb=identifier+'.glb',scene=scene.name,unweighted_vertices=unweighted,max_influences=max_influences,weight_sum_error=weight_error,rest_error=rest_error,neck_open=True,neck_boundary_vertices=len(neck_boundary),source_topology_preserved_in_native=True))
 print('PREPARED',identifier,len(fitted.data.vertices),len(fitted.data.loop_triangles),flush=True)
assert sum(a['source_vertices'] for a in report['assets'])==len(points)
assert sum(a['source_triangles'] for a in report['assets'])==len(mesh.polygons)
assert hashlib.sha256(vendor.read_bytes()).hexdigest()==vendor_sha
(B/'manifest.json').write_text(json.dumps(report,indent=2))
bpy.data.libraries.write(str(B/'Sixteen-Head-Masters.blend'),scenes,path_remap='RELATIVE',fake_user=True,compress=True)
print('COMPLETE:16 heads; native source intact; fitted copies share purchased rest skeleton.',flush=True)
