"""Non-destructive first-body fitting/weight-transfer proof; run in Blender MCP.

Requires the existing native candidate/reference scenes. Leaves those untouched.
"""
import bpy,json,hashlib
import numpy as np
from pathlib import Path
from mathutils import Vector,Matrix
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree
from mathutils.geometry import barycentric_transform

ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'rigged-pilot';OUT.mkdir(exist_ok=True)
SOURCE=bpy.data.objects['generated-outfit-01']
REFERENCE=bpy.data.objects['TS_Body_07_unequipped_REFERENCE']
SOURCE_RIG=bpy.data.objects['ToonSoldiers_BodyReferenceRig']
SCENE='Meshy Light Field Technician Shared Rig Pilot'
assert SCENE not in bpy.data.scenes,'Pilot already exists; inspect before replacing.'
scene=bpy.data.scenes.new(SCENE);bpy.context.window.scene=scene
rig=SOURCE_RIG.copy();rig.data=SOURCE_RIG.data.copy();rig.name='ToonSoldiers_PilotSharedRig';scene.collection.objects.link(rig)
rig.animation_data_clear()
for bone in rig.pose.bones:bone.matrix_basis=Matrix.Identity(4)
body=SOURCE.copy();body.data=SOURCE.data.copy();body.name='Generated_Body_01_Light_Field_Technician';scene.collection.objects.link(body)
body.hide_set(False);body.animation_data_clear();body.vertex_groups.clear();body.modifiers.clear()
native_points=np.array([SOURCE.matrix_world@v.co for v in SOURCE.data.vertices],dtype=np.float64)
points=native_points.copy()
smooth=lambda x:np.clip(x,0,1)**2*(3-2*np.clip(x,0,1))
absx=np.abs(points[:,0]);arm=smooth((points[:,2]-1.45)/.25)*smooth((absx-.25)/.12)
oldx=np.array([0,.26,.36,.59,.80,absx.max()]);newx=np.array([0,.26,.373916,.775596,1.113138,1.376762])
mapped=np.interp(absx,oldx,newx)
points[:,0]+=np.sign(points[:,0])*(mapped-absx)*arm
points[:,2]+=np.interp(absx,[0,.26,.36,.59,.80,absx.max()],[0,0,.015,.025,.040,.060])*arm
arm_centers=[]
for sign in [-1,1]:
    xs=np.array([.36,.59,.80,.98]);delta=[]
    for x,target in zip(xs,[.0477,.06015,.02885,-.07]):
        subset=native_points[(native_points[:,0]*sign>x-.035)&(native_points[:,0]*sign<x+.035)&(native_points[:,2]>1.65)]
        assert len(subset)>0
        delta.append(float(target-np.median(subset[:,1])))
    mask=native_points[:,0]*sign>0
    points[mask,1]+=np.interp(absx[mask],np.r_[0,.26,xs],np.r_[0,0,delta])*arm[mask]
    arm_centers.append({'side':sign,'x':xs.tolist(),'depth_correction':delta})
# Lower-body midpoint correction retains local thickness instead of stretching torso.
lower=native_points[(native_points[:,2]>.05)&(native_points[:,2]<.3)]
center=(np.median(lower[lower[:,0]<0,0])+np.median(lower[lower[:,0]>0,0]))/2
points[:,0]-=center*(1-smooth((native_points[:,2]-1.1)/.4))
body.matrix_world=Matrix.Identity(4)
for vertex,point in zip(body.data.vertices,points):vertex.co=point
body.data.update()
# Transfer interpolated weights from nearest triangle of the purchased plain body.
REFERENCE.data.calc_loop_triangles()
ref_points=[REFERENCE.matrix_world@v.co for v in REFERENCE.data.vertices]
triangles=[tuple(t.vertices) for t in REFERENCE.data.loop_triangles]
bvh=BVHTree.FromPolygons(ref_points,triangles,all_triangles=True)
bone_names=[b.name for b in rig.data.bones]
ref_weights=np.zeros((len(ref_points),len(bone_names)))
for vertex in REFERENCE.data.vertices:
    for group in vertex.groups:
        name=REFERENCE.vertex_groups[group.group].name
        if name in bone_names:ref_weights[vertex.index,bone_names.index(name)]=group.weight
weights=np.zeros((len(points),len(bone_names)))
distances=[]
for i,point in enumerate(points):
    closest,normal,index,distance=bvh.find_nearest(Vector(point));distances.append(distance)
    triangle=triangles[index]
    bary=barycentric_transform(closest,*[ref_points[j] for j in triangle],Vector((1,0,0)),Vector((0,1,0)),Vector((0,0,1)))
    weights[i]=np.maximum(np.array(bary),0)@ref_weights[list(triangle)]
    if point[2]<1.2:
        wrong=' R ' if point[0]>0 else ' L '
        for j,name in enumerate(bone_names):
            if wrong in name and any(part in name for part in ['Thigh','Calf','Foot','Toe']):weights[i,j]=0
    if abs(point[0])>.42 and point[2]>1.5:
        wrong=' R ' if point[0]>0 else ' L '
        for j,name in enumerate(bone_names):
            if wrong in name and any(part in name for part in ['Clavicle','UpperArm','Forearm','Hand']):weights[i,j]=0
    assert weights[i].sum()>0;weights[i]/=weights[i].sum()
# Nearest-surface projection can jump across source triangle seams. Diffuse those
# discontinuities over local mesh edges and coincident seam vertices, without
# welding geometry or moving UVs. This is weight editing only.
neighbors=[set() for _ in points]
for edge in body.data.edges:
    a,b=edge.vertices;neighbors[a].add(b);neighbors[b].add(a)
tree=KDTree(len(points))
for i,p in enumerate(points):tree.insert(Vector(p),i)
tree.balance()
for i,p in enumerate(points):
    nearby=sorted(tree.find_range(Vector(p),.012),key=lambda item:item[2])[:12]
    neighbors[i].update(j for _,j,d in nearby if j!=i)
max_neighbors=max(map(len,neighbors));indices=np.zeros((len(points),max_neighbors),dtype=np.int32);mask=np.zeros(indices.shape)
for i,items in enumerate(neighbors):
    if not items:items={i}
    items=sorted(items);indices[i,:len(items)]=items;mask[i,:len(items)]=1/len(items)
for _ in range(80):weights=.55*weights+.45*np.sum(weights[indices]*mask[:,:,None],axis=1)
# Coincident vertices belong to separate UV/topology islands. Give them identical
# weights so seams cannot open while leaving the vertices and UV islands intact.
parents=np.arange(len(points))
def root(i):
    while parents[i]!=i:parents[i]=parents[parents[i]];i=parents[i]
    return i
for i,p in enumerate(points):
    for _,j,d in tree.find_range(Vector(p),1e-5):
        a,b=root(i),root(j)
        if a!=b:parents[b]=a
seam_groups={}
for i in range(len(points)):seam_groups.setdefault(root(i),[]).append(i)
for group in seam_groups.values():
    if len(group)>1:weights[group]=weights[group].mean(axis=0)
keep=np.argsort(weights,axis=1)[:,-4:];trim=np.zeros_like(weights);rows=np.arange(len(points))[:,None];trim[rows,keep]=weights[rows,keep];weights=trim/trim.sum(axis=1)[:,None]
for j,name in enumerate(bone_names):
    group=body.vertex_groups.new(name=name)
    for i in np.flatnonzero(weights[:,j]>1e-7):group.add([int(i)],float(weights[i,j]),'REPLACE')
modifier=body.modifiers.new('Existing Toon Soldiers shared skeleton','ARMATURE');modifier.object=rig
body.parent=rig;body.matrix_parent_inverse=rig.matrix_world.inverted();body.matrix_world=Matrix.Identity(4)
scene.view_layers[0].update()
depsgraph=bpy.context.evaluated_depsgraph_get();evaluated=body.evaluated_get(depsgraph);mesh=evaluated.to_mesh()
try:rest=np.array([evaluated.matrix_world@v.co for v in mesh.vertices])
finally:evaluated.to_mesh_clear()
rest_error=float(np.max(np.abs(rest-points)));assert rest_error<1e-5,rest_error
assert len(body.data.vertices)==len(SOURCE.data.vertices)
assert [tuple(p.vertices) for p in body.data.polygons]==[tuple(p.vertices) for p in SOURCE.data.polygons]
for layer in body.data.uv_layers:
    original=SOURCE.data.uv_layers[layer.name]
    assert all(tuple(a.uv)==tuple(b.uv) for a,b in zip(layer.data,original.data))
bpy.ops.object.select_all(action='DESELECT');body.select_set(True);rig.select_set(True);bpy.context.view_layer.objects.active=body
bpy.ops.export_scene.fbx(filepath=str(OUT/'light-field-technician-shared-rig.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,path_mode='STRIP')
bpy.ops.export_scene.gltf(filepath=str(OUT/'light-field-technician-shared-rig.glb'),export_format='GLB',use_selection=True,use_active_scene=True,export_animations=False)
bpy.data.libraries.write(str(OUT/'Light-Field-Technician-Shared-Rig.blend'),{scene},path_remap='RELATIVE',fake_user=True,compress=True)
report={'status':'Skinned fitting pilot; Unity deformation review pending','scene':scene.name,'body':body.name,'rig':rig.name,'source':'generated-outfit-01','vertices':len(points),'triangles':len(body.data.polygons),'bones':bone_names,'max_influences':int(np.max(np.sum(weights>1e-7,axis=1))),'unweighted_vertices':int(np.sum(weights.sum(axis=1)==0)),'weight_sum_max_error':float(np.max(np.abs(weights.sum(axis=1)-1))),'rest_max_position_error_m':rest_error,'source_uvs_and_topology_preserved':True,'fit':{'arm_abs_x_from':oldx.tolist(),'arm_abs_x_to':newx.tolist(),'arm_depth':arm_centers,'lower_body_center_correction':float(center),'max_vertex_displacement_m':float(np.max(np.linalg.norm(points-native_points,axis=1)))},'weight_transfer':'Nearest source triangle barycentric interpolation, side constraints, 80 local weight-smoothing passes, normalized top four influences','transfer_distance_m':{'median':float(np.median(distances)),'maximum':float(np.max(distances))},'native_bounds':[native_points.min(axis=0).tolist(),native_points.max(axis=0).tolist()],'fitted_bounds':[points.min(axis=0).tolist(),points.max(axis=0).tolist()]}
(OUT/'blender-rig-validation.json').write_text(json.dumps(report,indent=2))
print(json.dumps({k:report[k] for k in ['vertices','triangles','max_influences','unweighted_vertices','rest_max_position_error_m','fit','transfer_distance_m']}))
