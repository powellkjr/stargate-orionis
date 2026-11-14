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
OUT=ROOT/'rigged-modular';OUT.mkdir(exist_ok=True)
SOURCE=bpy.data.objects['generated-head-02']
REFERENCE=bpy.data.objects['TS_Head_00_unequipped_REFERENCE']
SOURCE_RIG=bpy.data.objects['ToonSoldiers_BodyReferenceRig']
SCENE='Fitted Modular head-02'
assert SCENE not in bpy.data.scenes,'Pilot already exists; inspect before replacing.'
scene=bpy.data.scenes.new(SCENE);bpy.context.window.scene=scene
rig=SOURCE_RIG.copy();rig.data=SOURCE_RIG.data.copy();rig.name='FittedRig_head-02';scene.collection.objects.link(rig)
rig.animation_data_clear()
for bone in rig.pose.bones:bone.matrix_basis=Matrix.Identity(4)
body=SOURCE.copy();body.data=SOURCE.data.copy();body.name='Generated_Head_02_Female';scene.collection.objects.link(body)
body.hide_set(False);body.animation_data_clear();body.vertex_groups.clear();body.modifiers.clear()
native_points=np.array([SOURCE.matrix_world@v.co for v in SOURCE.data.vertices],dtype=np.float64)
points=native_points.copy()
smooth=lambda x:np.clip(x,0,1)**2*(3-2*np.clip(x,0,1))

lower=native_points[native_points[:,2]<native_points[:,2].min()+.06]
old_center=(lower[:,:2].min(axis=0)+lower[:,:2].max(axis=0))/2
old_half=np.maximum((lower[:,:2].max(axis=0)-lower[:,:2].min(axis=0))/2,.03)
target_center=np.array(ANCHOR);target_half=np.minimum(old_half,np.array([.085,.10]))
# Align the whole head's neck axis, then fit only the lower neck to the native
# sloping cut. Facial geometry remains unchanged apart from the small translation.
points[:,:2]+=target_center-old_center
mix=1-smooth((native_points[:,2]-2.025)/.115)
relative=(native_points[:,:2]-old_center)/old_half
# The narrow neck envelope must not extrapolate the chin/face forward or down.
# Only vertices inside the neck cross-section participate in this fitting.
mix*=1-smooth((np.linalg.norm(relative,axis=1)-1.05)/.35)
target_xy=target_center+np.clip(relative,-1,1)*target_half
points[:,:2]=points[:,:2]*(1-mix[:,None])+target_xy*mix[:,None]
cut=2.0454+.3864*target_xy[:,1]-.011*np.clip(np.abs(relative[:,0]),0,1)
desired_z=cut+(native_points[:,2]-native_points[:,2].min())
points[:,2]=native_points[:,2]*(1-mix)+desired_z*mix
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
    if weights[i].sum()==0:weights[i,bone_names.index('Bip001 Pelvis')]=1
    weights[i]/=weights[i].sum()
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
weights[:]=0
head_blend=np.maximum(smooth((points[:,2]-2.035)/.085),smooth((-points[:,1]-.10)/.04))
weights[:,bone_names.index('Bip001 Head')]=head_blend
weights[:,bone_names.index('Bip001 Neck')]=1-head_blend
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
bpy.ops.export_scene.fbx(filepath=str(OUT/'head-02.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,path_mode='STRIP')
bpy.ops.export_scene.gltf(filepath=str(OUT/'head-02.glb'),export_format='GLB',use_selection=True,use_active_scene=True,export_animations=False)