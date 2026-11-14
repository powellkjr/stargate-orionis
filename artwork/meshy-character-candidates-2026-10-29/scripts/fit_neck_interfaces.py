"""Correct the physical modular neck interface using native skin surfaces.

Reads the previous fitted master and vendor FBX; writes a separate v2 study.
Original vendor/native Meshy geometry is never overwritten.
"""
import bpy,bmesh,json,colorsys
import numpy as np
from pathlib import Path
from mathutils import Vector,Matrix
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree
from mathutils.geometry import barycentric_transform
ROOT=Path(__file__).resolve().parents[1];PROJECT=ROOT.parents[1]
OUT=ROOT/'rigged-modular/neck-interface-v2';OUT.mkdir(exist_ok=True)
manifest=json.loads((ROOT/'rigged-modular/manifest.json').read_text())
source_scene=bpy.data.scenes.new('Native shared neck interface reference');bpy.context.window.scene=source_scene
bpy.ops.import_scene.fbx(filepath=str(PROJECT/'unity/OrionisArtLab/Assets/Toon_Soldiers/ToonSoldiers_2/models/ToonSoldiers_customizable.FBX'),use_anim=False)
bpy.context.view_layer.update()
native_body=next(o for o in source_scene.objects if o.type=='MESH' and o.name.startswith('TS_Body_07_unequipped'))
native_head=next(o for o in source_scene.objects if o.type=='MESH' and o.name.startswith('TS_Head_00_unequipped'))
smooth=lambda x:np.clip(x,0,1)**2*(3-2*np.clip(x,0,1))
def base_pixels(obj,native=False):
    image=next(n.image for m in obj.data.materials if m and m.node_tree for n in m.node_tree.nodes if n.type=='TEX_IMAGE' and n.image and n.image.colorspace_settings.name=='sRGB')
    if image.size[0]==0:image=bpy.data.images.load(str(PROJECT/'unity/OrionisArtLab/Assets/Toon_Soldiers/ToonSoldiers_2/models/Materials/textures/ToonSoldiers_texture_blue.tga'),check_existing=False)
    return np.array(image.pixels[:]).reshape((image.size[1],image.size[0],4))
def skin_faces(obj,points):
    pixels=base_pixels(obj);height,width=pixels.shape[:2];uv=obj.data.uv_layers.active.data
    obj.data.calc_loop_triangles();faces=[]
    for tri in obj.data.loop_triangles:
        center=points[list(tri.vertices)].mean(axis=0)
        if center[2]<1.95 or abs(center[0])>.22:continue
        coord=np.mean([uv[i].uv[:] for i in tri.loops],axis=0)
        colour=pixels[np.clip(int(coord[1]*height),0,height-1),np.clip(int(coord[0]*width),0,width-1),:3]
        h,s,v=colorsys.rgb_to_hsv(*map(float,colour))
        if .015<h<.105 and s>.12 and v>.12:faces.append((tuple(tri.vertices),tri.polygon_index))
    return faces
body_points=np.array([native_body.matrix_world@v.co for v in native_body.data.vertices])
native_skin=skin_faces(native_body,body_points)
assert len(native_skin)>0
skin_bvh=BVHTree.FromPolygons([Vector(p) for p in body_points],[t for t,_ in native_skin],all_triangles=True)
native_head.data.calc_loop_triangles();head_triangles=[tuple(t.vertices) for t in native_head.data.loop_triangles]
head_points=[native_head.matrix_world@v.co for v in native_head.data.vertices]
head_bvh=BVHTree.FromPolygons(head_points,head_triangles,all_triangles=True)
boundary=bmesh.new();boundary.from_mesh(native_head.data)
bmesh.ops.remove_doubles(boundary,verts=list(boundary.verts),dist=1e-5)
ring=np.array([native_head.matrix_world@v.co for v in boundary.verts if any(len(e.link_faces)==1 for e in v.link_edges)])
boundary.free();assert len(ring)==6,'Expected native six-point open neck boundary'
ring_center=ring[:,:2].mean(axis=0);ring=ring[np.argsort(np.arctan2(ring[:,1]-ring_center[1],ring[:,0]-ring_center[0]))]
def native_ring_point(point):
    direction=point[:2]-ring_center;direction/=max(np.linalg.norm(direction),1e-8)
    for a,b in zip(ring,np.roll(ring,-1,axis=0)):
        matrix=np.column_stack((direction,-(b-a)[:2]))
        if abs(np.linalg.det(matrix))<1e-8:continue
        distance,fraction=np.linalg.solve(matrix,a[:2]-ring_center)
        if distance>0 and -1e-6<=fraction<=1+1e-6:return a+(b-a)*fraction
    raise RuntimeError('No native ring intersection')
head_weights=np.zeros(len(head_points))
for v in native_head.data.vertices:
    head_weights[v.index]=sum(g.weight for g in v.groups if native_head.vertex_groups[g.group].name=='Bip001 Head')
def native_head_weight(point):
    closest,_,index,_=head_bvh.find_nearest(Vector(point));tri=head_triangles[index]
    bary=barycentric_transform(closest,*[head_points[i] for i in tri],Vector((1,0,0)),Vector((0,1,0)),Vector((0,0,1)))
    return float(np.array(bary)@head_weights[list(tri)])
def seam_weights(obj,points,weights):
    tree=KDTree(len(points));parents=list(range(len(points)))
    for i,p in enumerate(points):tree.insert(Vector(p),i)
    tree.balance()
    def root(i):
        while parents[i]!=i:parents[i]=parents[parents[i]];i=parents[i]
        return i
    for i,p in enumerate(points):
        for _,j,d in tree.find_range(Vector(p),1e-5):
            a,b=root(i),root(j)
            if a!=b:parents[b]=a
    groups={}
    for i in range(len(points)):groups.setdefault(root(i),[]).append(i)
    for ids in groups.values():
        if len(ids)>1:weights[ids]=weights[ids].mean(axis=0)
    keep=np.argsort(weights,axis=1)[:,-4:];out=np.zeros_like(weights);rows=np.arange(len(points))[:,None];out[rows,keep]=weights[rows,keep]
    assert np.all(out.sum(axis=1)>0);return out/out.sum(axis=1)[:,None]
scenes=[];report=[]
for entry in manifest['assets']:
    scene=bpy.data.scenes[entry['scene']];bpy.context.window.scene=scene;bpy.context.view_layer.update();scenes.append(scene)
    obj=next(o for o in scene.objects if o.type=='MESH');rig=next(o for o in scene.objects if o.type=='ARMATURE')
    obj.data=obj.data.copy();before_vertices=len(obj.data.vertices);before_triangles=len(obj.data.polygons)
    names=[g.name for g in obj.vertex_groups];points=np.array([obj.matrix_world@v.co for v in obj.data.vertices],dtype=float)
    weights=np.zeros((len(points),len(names)))
    for v in obj.data.vertices:
        for g in v.groups:weights[v.index,g.group]=g.weight
    details={}
    if entry['kind']=='body':
        selected=skin_faces(obj,points);assert selected,'Missing neck skin '+entry['name']
        ids=sorted(set(i for t,_ in selected for i in t));cloud=points[ids];displacements=[];pre=[]
        for p in cloud:
            closest,normal,face,distance=skin_bvh.find_nearest(Vector(p))
            delta=np.array(closest)-p
            if np.linalg.norm(delta)>.10:delta*=.10/np.linalg.norm(delta)
            displacements.append(delta*.90);pre.append(distance)
        tree=KDTree(len(cloud))
        for i,p in enumerate(cloud):tree.insert(Vector(p),i)
        tree.balance();displacements=np.array(displacements);original=points.copy();influence=np.zeros(len(points))
        for i,p in enumerate(original):
            closest=tree.find_n(Vector(p),min(6,len(cloud)));distance=closest[0][2]
            strength=(1-smooth((distance-.008)/.085))*smooth((p[2]-1.92)/.10)*(1-smooth((abs(p[0])-.18)/.12))
            if strength==0:continue
            coeff=np.array([1/max(d,.001)**2 for _,_,d in closest]);coeff/=coeff.sum()
            points[i]+=strength*np.sum(displacements[[j for _,j,_ in closest]]*coeff[:,None],axis=0);influence[i]=strength
        for v,p in zip(obj.data.vertices,points):v.co=obj.matrix_world.inverted()@Vector(p)
        weights*=1-influence[:,None];weights[:,names.index('Bip001 Spine')]+=influence
        # Neck skin uses a matte material; the uniform keeps its source PBR appearance.
        skin_material=obj.data.materials[0].copy();skin_material.name='Generated neck skin · native roughness'
        bsdf=next(n for n in skin_material.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
        for input_name,value in [('Metallic',0),('Roughness',.85)]:
            socket=bsdf.inputs[input_name]
            for link in list(socket.links):skin_material.node_tree.links.remove(link)
            socket.default_value=value
        for node in skin_material.node_tree.nodes:
            if node.type=='NORMAL_MAP':node.inputs['Strength'].default_value=.35
        obj.data.materials.append(skin_material)
        for tri,polygon in selected:obj.data.polygons[polygon].material_index=1
        residual=[skin_bvh.find_nearest(Vector(p))[3] for p in points[ids]]
        details={'skin_vertices':len(ids),'skin_faces':len(selected),'projection_mean_before_m':float(np.mean(pre)),'projection_mean_after_m':float(np.mean(residual)),'projection_max_after_m':float(np.max(residual)),'max_displacement_m':float(np.max(np.linalg.norm(points-original,axis=1))),'skin_material_slot':1}
    else:
        # Open the lower neck at the native sloped interface instead of stacking
        # a closed cylinder on the body's existing neck. Keep all facial geometry.
        bm=bmesh.new();bm.from_mesh(obj.data)
        bmesh.ops.bisect_plane(bm,geom=list(bm.verts)+list(bm.edges)+list(bm.faces),dist=1e-6,plane_co=Vector((0,0,2.0604)),plane_no=Vector((0,-.3864,1)),clear_inner=True,clear_outer=False)
        bmesh.ops.triangulate(bm,faces=list(bm.faces));bm.to_mesh(obj.data);bm.free();obj.data.update()
        points=np.array([obj.matrix_world@v.co for v in obj.data.vertices]);weights=np.zeros((len(points),len(names)))
        # Map the sleeve continuously onto the original open six-point ring.
        # Independent nearest-surface projection can fold the front throat.
        for i,p in enumerate(points.copy()):
            height=max(0,p[2]-2.0604-.3864*p[1])
            strength=float((1-smooth(height/.16))*(1-smooth((-p[1]-.10)/.04)))
            if strength<=0:continue
            target=native_ring_point(p);target[2]+=height
            points[i]+=(target-p)*strength
        for v,p in zip(obj.data.vertices,points):v.co=obj.matrix_world.inverted()@Vector(p)
        for i,p in enumerate(points):
            # Continuous field avoids nearest-triangle weight jumps on the
            # much denser generated mesh. Native lower ring is Head0.3/Spine0.7.
            height=p[2]-2.0454-.3864*p[1]
            native=.3+.7*float(smooth((height+.015)/.14))
            face=max(float(smooth((p[2]-2.25)/.05)),float(smooth((-p[1]-.10)/.04)))
            blend=native+(1-native)*face
            weights[i,names.index('Bip001 Head')]=blend;weights[i,names.index('Bip001 Spine')]=1-blend
        details={'native_ownership':'Spine/Head, native lower-ring ratio with continuous sleeve transition','lower_neck_open':True,'lower_sleeve_fitted_to_native_ring':True,'native_ring_points':ring.tolist(),'cut_plane':[0,-.3864,1,2.0604],'vertices_before':before_vertices,'triangles_before':before_triangles}
        entry['topology_uvs_preserved']=False;entry['uvs_preserved']=True;entry['neck_only_topology_edit']=True
    weights=seam_weights(obj,points,weights);obj.vertex_groups.clear()
    for j,name in enumerate(names):
        group=obj.vertex_groups.new(name=name)
        for i in np.flatnonzero(weights[:,j]>1e-7):group.add([int(i)],float(weights[i,j]),'REPLACE')
    obj.data.update();bpy.context.view_layer.update()
    obj.data.calc_loop_triangles();entry['vertices']=len(obj.data.vertices);entry['triangles']=len(obj.data.loop_triangles)
    entry['fitted_minimum_blender']=points.min(axis=0).tolist();entry['fitted_maximum_blender']=points.max(axis=0).tolist();entry['neck_interface']=details
    bpy.ops.object.select_all(action='DESELECT');obj.select_set(True);rig.select_set(True);bpy.context.view_layer.objects.active=obj
    bpy.ops.export_scene.fbx(filepath=str(OUT/entry['fbx']),use_selection=True,object_types={'ARMATURE','MESH'},add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,path_mode='STRIP')
    bpy.ops.export_scene.gltf(filepath=str(OUT/entry['glb']),export_format='GLB',use_selection=True,use_active_scene=True,export_animations=False)
    report.append({'part':entry['name'],**details});print(json.dumps(report[-1]))
(OUT/'manifest.json').write_text(json.dumps(manifest,indent=2));(OUT/'neck-fit-report.json').write_text(json.dumps(report,indent=2))
bpy.data.libraries.write(str(OUT/'Modular-Neck-Interface-v2.blend'),set(scenes),path_remap='RELATIVE',fake_user=True,compress=True)
print('Completed separate neck-interface v2 study; source masters preserved.')
